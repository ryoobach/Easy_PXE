using System.Diagnostics;
using System.Drawing.Drawing2D;
using System.Net;
using System.Net.Http.Headers;
using System.Net.NetworkInformation;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;

namespace EasyPXE;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

internal sealed class MainForm : Form
{
    private static readonly Color Navy = Color.FromArgb(22, 43, 67);
    private static readonly Color Blue = Color.FromArgb(43, 126, 235);
    private static readonly Color Pale = Color.FromArgb(242, 247, 253);
    private readonly TextBox folderBox = new();
    private readonly FlowLayoutPanel macRows = new();
    private readonly ListBox imageList = new();
    private readonly TextBox logBox = new();
    private readonly Label serverStatus = new();
    private readonly Label adapterStatus = new();
    private readonly Label recentLog = new();
    private readonly Button imageAction = new();
    private readonly List<MacRow> rows = new();
    private string selectedImage = "";
    private string currentLog = "";
    private bool imageSearchDone;

    public MainForm()
    {
        Text = "Easy PXE";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(870, 635);
        MinimumSize = new Size(886, 674);
        BackColor = Color.FromArgb(247, 248, 251);
        Font = new Font("맑은 고딕", 9F);
        BuildInterface();
        AddMacRow();
        RefreshAdapterStatus();
        Log("Easy PXE 0.12 시작");
        Log("현재 빌드는 인터페이스 및 ISO/WIM 목록 확인 단계입니다.");
    }

    private void BuildInterface()
    {
        // Layout follows the repository's interface.png reference (client-area coordinates).
        var header = new Panel { Location = new Point(18, 12), Size = new Size(850, 72), BackColor = Navy };
        Controls.Add(header);
        var logo = LoadLogo();
        if (logo != null)
            header.Controls.Add(new PictureBox { Image = logo, Location = new Point(24, 17), Size = new Size(44, 40), SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent });
        header.Controls.Add(new Label { Text = "Easy PXE", ForeColor = Color.White, Font = new Font("맑은 고딕", 22, FontStyle.Bold), AutoSize = true, Location = new Point(101, 14) });
        header.Controls.Add(new Label { Text = "NETWORK MULTIBOOT", ForeColor = Color.FromArgb(208, 221, 239), Font = new Font("맑은 고딕", 8, FontStyle.Bold), AutoSize = true, Location = new Point(205, 37) });
        var info = MakeButton("ⓘ", new Point(800, 22), new Size(48, 34), Color.FromArgb(44, 65, 91));
        info.Font = new Font("맑은 고딕", 14, FontStyle.Bold);
        info.Click += (_, _) => ShowInfo();
        header.Controls.Add(info);

        // Left: image folder and one MAC row, matching the reference proportions.
        var setup = MakePanel(new Point(24, 112), new Size(570, 94));
        Controls.Add(setup);
        setup.Controls.Add(new Label { Text = "이미지 위치", Location = new Point(16, 10), AutoSize = true, ForeColor = Color.FromArgb(20, 35, 54) });
        folderBox.Location = new Point(126, 10);
        folderBox.Size = new Size(310, 24);
        folderBox.ReadOnly = true;
        setup.Controls.Add(folderBox);
        var browse = MakeButton("폴더 선택", new Point(467, 10), new Size(96, 33), Color.FromArgb(232, 240, 250), Navy);
        browse.Click += (_, _) => ChooseFolder();
        setup.Controls.Add(browse);

        setup.Controls.Add(new Label { Text = "클라이언트 MAC", Location = new Point(16, 57), AutoSize = true, ForeColor = Color.FromArgb(20, 35, 54) });
        macRows.Location = new Point(122, 47);
        macRows.Size = new Size(335, 39);
        macRows.AutoScroll = true;
        macRows.WrapContents = false;
        macRows.FlowDirection = FlowDirection.TopDown;
        macRows.BackColor = Color.FromArgb(248, 250, 253);
        setup.Controls.Add(macRows);

        imageAction.Text = "이미지 검색";
        imageAction.Location = new Point(471, 49);
        imageAction.Size = new Size(78, 28);
        imageAction.BackColor = Blue;
        imageAction.ForeColor = Color.White;
        imageAction.FlatStyle = FlatStyle.Flat;
        imageAction.FlatAppearance.BorderSize = 0;
        imageAction.Click += (_, _) => ImageActionClick();
        setup.Controls.Add(imageAction);

        // Green plus sits between the setup row and the client-image card as in interface.png.
        var addClient = new Button { Text = "+", Location = new Point(244, 210), Size = new Size(32, 30),
            BackColor = Color.FromArgb(38, 190, 105), ForeColor = Color.White, FlatStyle = FlatStyle.Flat,
            Font = new Font("맑은 고딕", 16F, FontStyle.Bold), Cursor = Cursors.Hand };
        addClient.FlatAppearance.BorderSize = 0;
        addClient.Click += (_, _) => { AddMacRow(); Log("추가 클라이언트 MAC 입력 행 추가"); };
        Controls.Add(addClient);

        // Client image selection area: starts with the same guidance shown in the supplied mock-up.
        var clientArea = MakePanel(new Point(22, 233), new Size(570, 86));
        Controls.Add(clientArea);
        var hint = new Label {
            Text = "\"+\" 버튼을 눌러서 또 하나의 클라이언트에서 다른 부팅이미지로\n부팅을 할 수 있게 위와 똑같은 형태의 박스가 생성이 된다.",
            Location = new Point(16, 12), Size = new Size(536, 58), TextAlign = ContentAlignment.MiddleCenter,
            BackColor = Color.FromArgb(248, 250, 253), ForeColor = Color.FromArgb(20, 35, 54),
            Font = new Font("맑은 고딕", 9F)
        };
        clientArea.Controls.Add(hint);
        imageList.Location = new Point(16, 12);
        imageList.Size = new Size(536, 58);
        imageList.BorderStyle = BorderStyle.None;
        imageList.BackColor = Color.FromArgb(248, 250, 253);
        imageList.SelectedIndexChanged += (_, _) => ImageSelected();
        imageList.Visible = false;
        clientArea.Controls.Add(imageList);

        // Right: network server state and usage steps, matching the reference image.
        var server = MakePanel(new Point(619, 112), new Size(243, 224));
        Controls.Add(server);
        server.Controls.Add(new Label { Text = "네트워크 서버", Font = new Font("맑은 고딕", 14, FontStyle.Bold), Location = new Point(20, 14), AutoSize = true });
        serverStatus.Text = "■  서버 대기 중";
        serverStatus.ForeColor = Color.FromArgb(87, 120, 165);
        serverStatus.Location = new Point(18, 52);
        serverStatus.AutoSize = true;
        server.Controls.Add(serverStatus);
        var adapterCard = new Panel { Location = new Point(16, 88), Size = new Size(211, 54), BackColor = Pale };
        adapterStatus.Text = "이더넷\n확인 중";
        adapterStatus.TextAlign = ContentAlignment.MiddleCenter;
        adapterStatus.Dock = DockStyle.Fill;
        adapterStatus.ForeColor = Navy;
        adapterCard.Controls.Add(adapterStatus);
        server.Controls.Add(adapterCard);
        server.Controls.Add(new Label { Text = "클라이언트 PXE 접속 대기", ForeColor = Color.FromArgb(111, 139, 180), Location = new Point(20, 158), AutoSize = true });
        var progress = new ProgressBar { Location = new Point(16, 191), Size = new Size(211, 13), Style = ProgressBarStyle.Continuous };
        server.Controls.Add(progress);

        var steps = new Panel { Location = new Point(619, 342), Size = new Size(243, 91), BackColor = Color.FromArgb(231, 239, 250) };
        steps.Controls.Add(new Label { Text = "사용 순서\n\n1. ISO 폴더 선택\n2. 이미지 검색\n3. 부팅 이미지 선택\n4. 서버 실행",
            Location = new Point(18, 7), AutoSize = true, ForeColor = Color.FromArgb(51, 84, 128) });
        Controls.Add(steps);

        // Bottom diagnostic log strip.
        var logs = MakePanel(new Point(18, 455), new Size(850, 160));
        Controls.Add(logs);
        logs.Controls.Add(new Label { Text = "실시간 진단 로그", Location = new Point(18, 8), AutoSize = true, ForeColor = Navy });
        recentLog.Text = "최근 로그: 미전송";
        recentLog.ForeColor = Color.FromArgb(111, 139, 180);
        recentLog.Location = new Point(630, 11);
        recentLog.AutoSize = true;
        logs.Controls.Add(recentLog);
        var send = MakeButton("로그 전송", new Point(735, 6), new Size(100, 30), Blue);
        send.Click += async (_, _) => await SendLogAsync();
        logs.Controls.Add(send);
        logBox.Location = new Point(14, 40);
        logBox.Size = new Size(820, 106);
        logBox.Multiline = true;
        logBox.ReadOnly = true;
        logBox.ScrollBars = ScrollBars.Both;
        logBox.WordWrap = false;
        logBox.BorderStyle = BorderStyle.None;
        logBox.BackColor = Color.FromArgb(248, 250, 253);
        logs.Controls.Add(logBox);
    }

    private static Panel MakePanel(Point location, Size size) => new() { Location = location, Size = size, BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
    private static Button MakeButton(string text, Point location, Size size, Color back, Color? fore = null)
    {
        var b = new Button { Text = text, Location = location, Size = size, BackColor = back, ForeColor = fore ?? Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
        b.FlatAppearance.BorderSize = 0;
        return b;
    }

    private Image? LoadLogo()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("EasyPXE.interface.png");
        if (stream == null) return null;
        using var original = new Bitmap(stream);
        return original.Clone(new Rectangle(42, 67, 43, 39), original.PixelFormat);
    }

    private void ChooseFolder()
    {
        using var dialog = new FolderBrowserDialog { Description = "ISO 및 WIM 이미지가 저장된 폴더를 선택하세요." };
        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            folderBox.Text = dialog.SelectedPath;
            imageList.Items.Clear();
            imageList.Visible = false;
            selectedImage = "";
            imageSearchDone = false;
            imageAction.Text = "이미지 검색";
            Log("이미지 폴더 선택: " + dialog.SelectedPath);
        }
    }

    private void ImageActionClick()
    {
        if (!imageSearchDone)
        {
            if (string.IsNullOrWhiteSpace(folderBox.Text) || !Directory.Exists(folderBox.Text))
            {
                MessageBox.Show(this, "먼저 ISO/WIM 폴더를 선택하세요.", "Easy PXE", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            imageList.Items.Clear();
            var files = Directory.EnumerateFiles(folderBox.Text, "*.*", SearchOption.TopDirectoryOnly)
                .Where(p => new[] { ".iso", ".wim" }.Contains(Path.GetExtension(p), StringComparer.OrdinalIgnoreCase))
                .OrderBy(Path.GetFileName, StringComparer.CurrentCultureIgnoreCase).ToList();
            foreach (var file in files) imageList.Items.Add(new ImageEntry(file));
            imageList.Visible = files.Count > 0;
            imageSearchDone = true;
            Log($"이미지 검색 완료: ISO/WIM 후보 {files.Count}개");
            if (files.Count == 0)
                MessageBox.Show(this, "선택한 폴더에서 ISO 또는 WIM 파일을 찾지 못했습니다.", "Easy PXE", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        if (string.IsNullOrWhiteSpace(selectedImage))
        {
            MessageBox.Show(this, "아래 목록에서 부팅 이미지를 먼저 선택하세요.", "Easy PXE", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        Log("서버 실행 요청: " + selectedImage);
        MessageBox.Show(this,
            "Easy PXE 0.12은 인터페이스, ISO/WIM 검색, MAC 입력 및 로그 전송 흐름을 확인하는 단계입니다.\n현재 DHCP/TFTP 및 Windows 네트워크 부팅 엔진은 아직 연결되지 않아 클라이언트 PXE 부팅은 지원하지 않습니다. 기존 WinPE ISO는 부팅 엔진 구현 및 호환성 검증 후 지원 대상으로 확인할 예정입니다.",
            "PXE 엔진 준비 중", MessageBoxButtons.OK, MessageBoxIcon.Information);
        Log("PXE 엔진 미연결: 클라이언트 부팅 서비스는 시작되지 않았습니다.");
    }

    private void ImageSelected()
    {
        if (imageList.SelectedItem is ImageEntry entry)
        {
            selectedImage = entry.FullPath;
            imageAction.Text = "서버 실행...";
            Log("부팅 이미지 선택: " + entry.Name);
        }
    }

    private void AddMacRow()
    {
        var row = new MacRow();
        row.FindButton.Click += (_, _) => MacSearchClick(row);
        row.AddButton.Click += (_, _) => { AddMacRow(); Log("새 클라이언트 MAC 입력 행 추가"); };
        rows.Add(row);
        macRows.Controls.Add(row.Container);
        if (rows.Count > 1) macRows.Height = Math.Min(132, rows.Count * 38);
    }

    private void MacSearchClick(MacRow row)
    {
        var candidates = ReadArpEntries();
        if (candidates.Count == 0)
        {
            MessageBox.Show(this, "현재 ARP 테이블에서 유선 클라이언트를 찾지 못했습니다. 클라이언트가 네트워크에 연결되어 통신한 뒤 다시 검색하거나 MAC 주소를 직접 입력하세요.", "클라이언트 검색", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var picker = new MacPickerForm(candidates);
        if (picker.ShowDialog(this) == DialogResult.OK && picker.SelectedEntry != null)
        {
            row.SetMac(picker.SelectedEntry.Mac);
            Log($"클라이언트 검색 결과 선택: {picker.SelectedEntry.Ip} / {picker.SelectedEntry.Mac}");
        }
    }

    private static string FormatMac(string value) => string.Join("-", Enumerable.Range(0, 6).Select(i => value.Substring(i * 2, 2))).ToUpperInvariant();

    private static List<ArpEntry> ReadArpEntries()
    {
        var list = new List<ArpEntry>();
        try
        {
            var psi = new ProcessStartInfo("arp", "-a") { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
            using var process = Process.Start(psi);
            if (process == null) return list;
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit(1500);
            foreach (Match m in Regex.Matches(output, @"(?<ip>\d{1,3}(?:\.\d{1,3}){3})\s+(?<mac>(?:[0-9a-fA-F]{2}[-:]){5}[0-9a-fA-F]{2})"))
            {
                var ip = m.Groups["ip"].Value;
                var mac = m.Groups["mac"].Value.Replace(':', '-').ToUpperInvariant();
                if (mac != "FF-FF-FF-FF-FF-FF" && !mac.StartsWith("01-00-5E", StringComparison.OrdinalIgnoreCase))
                    list.Add(new ArpEntry(ip, mac));
            }
        }
        catch { }
        return list.GroupBy(x => x.Mac, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToList();
    }

    private void RefreshAdapterStatus()
    {
        var adapters = NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.NetworkInterfaceType == NetworkInterfaceType.Ethernet && n.OperationalStatus == OperationalStatus.Up)
            .Select(n => n.Name).ToList();
        adapterStatus.Text = adapters.Count == 0 ? "유선 네트워크 어댑터\n연결 전" : string.Join("\n", adapters.Take(2));
        Log(adapters.Count == 0 ? "활성 유선 어댑터 없음" : "활성 유선 어댑터: " + string.Join(", ", adapters));
    }

    private void Log(string message)
    {
        var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";
        if (logBox.IsHandleCreated)
        {
            if (InvokeRequired) { BeginInvoke(new Action(() => Log(message))); return; }
            logBox.AppendText(line + Environment.NewLine);
        }
        currentLog += line + Environment.NewLine;
    }

    private async Task SendLogAsync()
    {
        var kst = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(DateTimeOffset.UtcNow, "Korea Standard Time");
        var fileName = $"EasyPXE_{kst:yyyyMMdd_HHmmss_fff}.log";
        var token = Environment.GetEnvironmentVariable("EASYPXE_GITHUB_TOKEN");
        if (string.IsNullOrWhiteSpace(token))
            token = GitHubCredentialStore.Read();

        if (string.IsNullOrWhiteSpace(token))
        {
            using var tokenDialog = new TokenEntryForm();
            if (tokenDialog.ShowDialog(this) != DialogResult.OK || string.IsNullOrWhiteSpace(tokenDialog.Token))
            {
                Log("로그 전송 취소: GitHub 인증정보가 입력되지 않았습니다.");
                return;
            }
            token = tokenDialog.Token;
            if (!GitHubCredentialStore.Save(token))
            {
                Log("로그 전송 실패: Windows 자격 증명 관리자에 인증정보를 저장하지 못했습니다.");
                MessageBox.Show(this, "인증정보를 안전하게 저장하지 못했습니다. Windows 자격 증명 관리자 상태를 확인하세요.", "로그 전송", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
        }

        Log("GitHub 로그 업로드 시작: " + fileName);
        try
        {
            using var client = new HttpClient();
            client.DefaultRequestHeaders.UserAgent.ParseAdd("EasyPXE/0.12");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/vnd.github+json"));
            var payload = new
            {
                message = "Add Easy PXE diagnostic log " + fileName,
                content = Convert.ToBase64String(Encoding.UTF8.GetBytes(currentLog)),
                branch = "main"
            };
            var json = JsonSerializer.Serialize(payload);
            using var response = await client.PutAsync("https://api.github.com/repos/ryoobach/Easy_PXE/contents/Logs/" + fileName,
                new StringContent(json, Encoding.UTF8, "application/json"));
            if (response.IsSuccessStatusCode)
            {
                recentLog.Text = "최근 로그: 전송 완료";
                Log("GitHub 로그 업로드 완료: " + fileName);
                MessageBox.Show(this, "로그 전송이 완료되었습니다.\n" + fileName, "로그 전송", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                Log($"GitHub 로그 업로드 실패: HTTP {(int)response.StatusCode}");
                MessageBox.Show(this, "로그 전송에 실패했습니다. 인증 권한과 네트워크를 확인하세요.", "로그 전송", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
        catch (Exception ex)
        {
            Log("로그 업로드 예외: " + ex.Message);
            MessageBox.Show(this, "로그 전송 중 오류가 발생했습니다.\n" + ex.Message, "로그 전송", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ShowInfo()
    {
        using var dialog = new InfoForm(LoadLogo());
        dialog.ShowDialog(this);
    }
}

internal sealed class MacRow
{
    public Panel Container { get; } = new() { Size = new Size(412, 34), Margin = new Padding(0, 1, 0, 1), BackColor = Color.FromArgb(248, 250, 253) };
    public Button FindButton { get; } = new() { Text = "", Size = new Size(30, 29), Location = new Point(0, 2), BackColor = Color.FromArgb(43, 126, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
    public Button AddButton { get; } = new() { Text = "+", Size = new Size(30, 29), Location = new Point(34, 2), BackColor = Color.FromArgb(43, 126, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("맑은 고딕", 15F, FontStyle.Bold), Cursor = Cursors.Hand };
    private readonly TextBox[] parts = new TextBox[6];
    public string Mac => string.Concat(parts.Select(p => p.Text.ToUpperInvariant()));

    public MacRow()
    {
        FindButton.FlatAppearance.BorderSize = 0;
        FindButton.Paint += (_, e) =>
        {
            using var pen = new Pen(Color.White, 2.4F);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.DrawEllipse(pen, 8, 6, 10, 10);
            e.Graphics.DrawLine(pen, 17, 15, 23, 21);
        };
        AddButton.FlatAppearance.BorderSize = 0;
        Container.Controls.Add(FindButton);
        Container.Controls.Add(AddButton);
        for (int i = 0; i < 6; i++)
        {
            var box = new TextBox { Location = new Point(70 + i * 44, 3), Size = new Size(38, 25), MaxLength = 2, TextAlign = HorizontalAlignment.Center, CharacterCasing = CharacterCasing.Upper, BorderStyle = BorderStyle.FixedSingle };
            box.KeyPress += (_, e) => { if (!Uri.IsHexDigit(e.KeyChar) && !char.IsControl(e.KeyChar)) e.Handled = true; };
            var index = i;
            box.TextChanged += (_, _) =>
            {
                if (box.Focused && box.TextLength == 2 && index < parts.Length - 1)
                {
                    box.BeginInvoke(new Action(() =>
                    {
                        parts[index + 1].Focus();
                        parts[index + 1].SelectAll();
                    }));
                }
            };
            box.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Back && box.SelectionLength == 0 && box.SelectionStart == 0 && index > 0 && box.TextLength == 0)
                {
                    parts[index - 1].Focus();
                    parts[index - 1].SelectionStart = parts[index - 1].TextLength;
                    e.SuppressKeyPress = true;
                }
            };
            parts[i] = box;
            Container.Controls.Add(box);
        }
    }

    public void SetMac(string mac)
    {
        var clean = Regex.Replace(mac, "[^0-9A-Fa-f]", "").ToUpperInvariant();
        if (clean.Length != 12) return;
        for (int i = 0; i < 6; i++) parts[i].Text = clean.Substring(i * 2, 2);
    }
}

internal sealed record ImageEntry(string FullPath)
{
    public string Name => Path.GetFileName(FullPath);
    public override string ToString() => Name;
}

internal sealed record ArpEntry(string Ip, string Mac)
{
    public override string ToString() => Ip + "     " + Mac;
}

internal sealed class MacPickerForm : Form
{
    private readonly ListBox list = new() { Dock = DockStyle.Fill };
    public ArpEntry? SelectedEntry => list.SelectedItem as ArpEntry;

    public MacPickerForm(List<ArpEntry> entries)
    {
        Text = "유선 클라이언트 검색";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(360, 280);
        list.Items.AddRange(entries.Cast<object>().ToArray());
        if (list.Items.Count > 0) list.SelectedIndex = 0;
        var choose = new Button { Text = "선택", Dock = DockStyle.Bottom, Height = 38, DialogResult = DialogResult.OK };
        Controls.Add(list);
        Controls.Add(choose);
        AcceptButton = choose;
    }
}

internal sealed class InfoForm : Form
{
    public InfoForm(Image? logo)
    {
        Text = "Easy PXE 정보";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(410, 300);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.White;
        if (logo != null) Controls.Add(new PictureBox { Image = logo, Location = new Point(38, 184), Size = new Size(70, 65), SizeMode = PictureBoxSizeMode.Zoom });
        Controls.Add(new Label { Text = "Easy PXE", Font = new Font("맑은 고딕", 18, FontStyle.Bold), Location = new Point(125, 66), AutoSize = true });
        Controls.Add(new Label { Text = "버전   0.12", ForeColor = Color.FromArgb(73, 106, 151), Location = new Point(125, 106), AutoSize = true });
        Controls.Add(new Label { Text = "개발일   " + DateTime.Now.ToString("yyyy년 MM월 dd일"), ForeColor = Color.FromArgb(73, 106, 151), Location = new Point(125, 132), AutoSize = true });
        Controls.Add(new Label { Text = "Ryoo Jaesang & 최피디", Font = new Font("맑은 고딕", 13, FontStyle.Bold), Location = new Point(126, 207), AutoSize = true });
        Controls.Add(new Panel { Location = new Point(24, 164), Size = new Size(360, 1), BackColor = Color.FromArgb(214, 226, 242) });
        var close = new Button { Text = "닫기", Location = new Point(308, 266), Size = new Size(78, 29), BackColor = Color.FromArgb(43, 126, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, DialogResult = DialogResult.OK };
        close.FlatAppearance.BorderSize = 0;
        Controls.Add(close);
        AcceptButton = close;
    }
}


internal static class GitHubCredentialStore
{
    private const string Target = "EasyPXE/GitHub/ryoobach/Easy_PXE";

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct NativeCredential
    {
        public uint Flags;
        public uint Type;
        public IntPtr TargetName;
        public IntPtr Comment;
        public long LastWritten;
        public uint CredentialBlobSize;
        public IntPtr CredentialBlob;
        public uint Persist;
        public uint AttributeCount;
        public IntPtr Attributes;
        public IntPtr TargetAlias;
        public IntPtr UserName;
    }

    [DllImport("Advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredRead(string target, uint type, uint flags, out IntPtr credential);
    [DllImport("Advapi32.dll", EntryPoint = "CredWriteW", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool CredWrite(ref NativeCredential credential, uint flags);
    [DllImport("Advapi32.dll", SetLastError = false)]
    private static extern void CredFree(IntPtr buffer);

    public static string? Read()
    {
        if (!OperatingSystem.IsWindows() || !CredRead(Target, 1, 0, out var pointer)) return null;
        try
        {
            var credential = Marshal.PtrToStructure<NativeCredential>(pointer);
            if (credential.CredentialBlob == IntPtr.Zero || credential.CredentialBlobSize < 2) return null;
            return Marshal.PtrToStringUni(credential.CredentialBlob, checked((int)credential.CredentialBlobSize / 2));
        }
        finally { CredFree(pointer); }
    }

    public static bool Save(string token)
    {
        if (!OperatingSystem.IsWindows() || string.IsNullOrWhiteSpace(token)) return false;
        var target = Marshal.StringToCoTaskMemUni(Target);
        var username = Marshal.StringToCoTaskMemUni("GitHub fine-grained token");
        var blob = Encoding.Unicode.GetBytes(token);
        var secret = Marshal.AllocCoTaskMem(blob.Length);
        Marshal.Copy(blob, 0, secret, blob.Length);
        try
        {
            var credential = new NativeCredential
            {
                Type = 1, TargetName = target, UserName = username,
                CredentialBlob = secret, CredentialBlobSize = (uint)blob.Length, Persist = 2
            };
            return CredWrite(ref credential, 0);
        }
        finally
        {
            Marshal.FreeCoTaskMem(target);
            Marshal.FreeCoTaskMem(username);
            Array.Clear(blob);
            Marshal.FreeCoTaskMem(secret);
        }
    }
}

internal sealed class TokenEntryForm : Form
{
    private readonly TextBox tokenBox = new() { Location = new Point(18, 62), Size = new Size(424, 27), UseSystemPasswordChar = true };
    public string Token => tokenBox.Text.Trim();

    public TokenEntryForm()
    {
        Text = "GitHub 로그 전송 인증";
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(460, 164);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        BackColor = Color.White;
        Controls.Add(new Label { Text = "GitHub Fine-grained token을 입력하세요.\n저장하면 이 Windows 사용자 계정의 자격 증명 관리자에 보관됩니다.", Location = new Point(18, 16), Size = new Size(424, 40) });
        Controls.Add(tokenBox);
        var save = new Button { Text = "안전하게 저장", Location = new Point(330, 112), Size = new Size(112, 32), DialogResult = DialogResult.OK, BackColor = Color.FromArgb(43, 126, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
        save.FlatAppearance.BorderSize = 0;
        var cancel = new Button { Text = "취소", Location = new Point(242, 112), Size = new Size(78, 32), DialogResult = DialogResult.Cancel };
        Controls.Add(save);
        Controls.Add(cancel);
        AcceptButton = save;
        CancelButton = cancel;
    }
}
