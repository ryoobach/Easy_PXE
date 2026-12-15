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
    private readonly FlowLayoutPanel clientStack = new();
    private readonly List<ClientCard> clientCards = new();
    private readonly Button addClientButton = new();
    private readonly TextBox logBox = new();
    private readonly Label serverStatus = new();
    private readonly Label adapterStatus = new();
    private readonly Label recentLog = new();
    private readonly Label selectedClientInfo = new();
    private ClientCard? selectedCard;
    private string currentLog = "";

    public MainForm()
    {
        Text = "Easy PXE";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(870, 635);
        MinimumSize = new Size(886, 674);
        BackColor = Color.FromArgb(247, 248, 251);
        Font = new Font("맑은 고딕", 9F);
        BuildInterface();
        addClientButton.Click += AddClientButtonClick;
        AddClientCard();
        if (UserSettings.Load().RecentMacs.FirstOrDefault() is string savedMac && !string.IsNullOrWhiteSpace(savedMac))
            clientCards[0].MacInput.SetMac(savedMac);
        RefreshAdapterStatus();
        Log("Easy PXE 0.19 시작");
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
        header.Controls.Add(new Label { Text = "NETWORK MULTIBOOT", ForeColor = Color.FromArgb(208, 221, 239), Font = new Font("맑은 고딕", 8, FontStyle.Bold), AutoSize = true, Location = new Point(270, 37) });
        var info = MakeButton("ⓘ", new Point(800, 22), new Size(48, 34), Color.FromArgb(44, 65, 91));
        info.Font = new Font("맑은 고딕", 14, FontStyle.Bold);
        info.Click += (_, _) => ShowInfo();
        header.Controls.Add(info);

        // Left: vertically stacked, complete client cards. The plus control adds a whole card.
        clientStack.Location = new Point(22, 112);
        clientStack.Size = new Size(570, 326);
        clientStack.FlowDirection = FlowDirection.TopDown;
        clientStack.WrapContents = false;
        clientStack.AutoScroll = true;
        clientStack.BackColor = Color.FromArgb(247, 248, 251);
        Controls.Add(clientStack);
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
        selectedClientInfo.Text = "선택된 클라이언트: 없음\nMAC: -  |  이미지: -\n상태: 대기 중";
        selectedClientInfo.ForeColor = Color.FromArgb(87, 120, 165);
        selectedClientInfo.Location = new Point(18, 150);
        selectedClientInfo.Size = new Size(210, 45);
        server.Controls.Add(selectedClientInfo);
        var progress = new ProgressBar { Location = new Point(16, 198), Size = new Size(211, 10), Style = ProgressBarStyle.Continuous };
        server.Controls.Add(progress);

        var steps = new Panel { Location = new Point(619, 342), Size = new Size(243, 91), BackColor = Color.FromArgb(231, 239, 250) };
        steps.Controls.Add(new Label { Text = "사용 순서\n\n1. 이미지 폴더 선택\n2. 부팅 이미지 선택\n3. 서버 실행\n4. 전송 상태 확인",
            Location = new Point(18, 7), AutoSize = true, ForeColor = Color.FromArgb(51, 84, 128) });
        Controls.Add(steps);

        // Bottom diagnostic log strip.
        var logs = MakePanel(new Point(18, 455), new Size(850, 160));
        Controls.Add(logs);
        logs.Controls.Add(new Label { Text = "실시간 진단 로그", Location = new Point(18, 8), AutoSize = true, ForeColor = Navy });
        recentLog.Text = "최근 로그: 미전송";
        recentLog.ForeColor = Color.FromArgb(111, 139, 180);
        // Filename stays in a fixed right-aligned area ending before the send button.
        recentLog.Location = new Point(430, 6);
        recentLog.Size = new Size(290, 30);
        recentLog.AutoSize = false;
        recentLog.AutoEllipsis = true;
        recentLog.TextAlign = ContentAlignment.MiddleRight;
        recentLog.Anchor = AnchorStyles.Top | AnchorStyles.Right;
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

    private void AddClientCard()
    {
        var card = new ClientCard();
        card.BrowseButton.Click += (_, _) => ChooseImageFile(card);
        card.FindButton.Click += (_, _) => MacSearchClick(card.MacInput);
        card.MacInput.MacChanged += mac => { if (mac.Length == 12) UserSettings.AddMac(mac); };
        card.SearchButton.Click += (_, _) => StartServer(card);
        card.Images.SelectedIndexChanged += (_, _) =>
        {
            if (card.Images.SelectedItem is ImageEntry entry)
            {
                card.SelectedImage = entry.FullPath;
                card.SearchButton.Text = "서버 실행";
                card.SearchButton.Enabled = true;
                UpdateSelectedClientInfo(card);
                Log($"클라이언트 {clientCards.IndexOf(card) + 1} 부팅 이미지 선택: {entry.Name}");
            }
        };
        clientCards.Add(card);
        card.SearchButton.Text = "서버 실행";
        card.SearchButton.Enabled = false;
        card.Container.Click += (_, _) => SelectClientCard(card);
        AttachCardSelectionHandlers(card.Container, card);
        clientStack.Controls.Add(card.Container);
        SelectClientCard(card);
        addClientButton.Text = "";
        addClientButton.Size = new Size(38, 34);
        addClientButton.BackColor = Color.FromArgb(38, 190, 105);
        addClientButton.ForeColor = Color.White;
        addClientButton.FlatStyle = FlatStyle.Flat;
        addClientButton.FlatAppearance.BorderSize = 0;
        addClientButton.Font = new Font("맑은 고딕", 17F, FontStyle.Bold);
        addClientButton.Paint -= PaintAddClientButton;
        addClientButton.Paint += PaintAddClientButton;
        addClientButton.Cursor = Cursors.Hand;
        addClientButton.Margin = new Padding(264, 5, 0, 8);
        clientStack.Controls.Add(addClientButton);
        Log($"클라이언트 설정 박스 {clientCards.Count}개");
    }

    private void PaintAddClientButton(object? sender, PaintEventArgs e)
    {
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Color.White, 3.2F) { StartCap = LineCap.Round, EndCap = LineCap.Round };
        float cx = addClientButton.ClientSize.Width / 2f;
        float cy = addClientButton.ClientSize.Height / 2f;
        e.Graphics.DrawLine(pen, cx - 7, cy, cx + 7, cy);
        e.Graphics.DrawLine(pen, cx, cy - 7, cx, cy + 7);
    }

    private void AddClientButtonClick(object? sender, EventArgs e)
    {
        clientStack.Controls.Remove(addClientButton);
        AddClientCard();
        clientStack.ScrollControlIntoView(clientCards[^1].Container);
    }

    private void ChooseImageFile(ClientCard card)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "부팅에 사용할 ISO 또는 WIM 파일 선택",
            Filter = "부팅 이미지 (*.iso;*.wim)|*.iso;*.wim|ISO 파일 (*.iso)|*.iso|WIM 파일 (*.wim)|*.wim|모든 파일 (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;

        card.Folder.Text = dialog.FileName;
        card.Images.Items.Clear();
        card.Images.Items.Add(new ImageEntry(dialog.FileName));
        card.Images.SelectedIndex = 0;
        card.Images.Visible = true;
        card.Container.Height = ClientCard.ExpandedHeight;
        card.SearchDone = true;
        card.SelectedImage = dialog.FileName;
        UserSettings.AddImage(dialog.FileName);
        card.SearchButton.Text = "서버 실행";
        card.SearchButton.Enabled = true;
        UpdateSelectedClientInfo(card);
        Log($"클라이언트 {clientCards.IndexOf(card) + 1} 부팅 이미지 파일 선택: {dialog.FileName}");

        var extension = Path.GetExtension(dialog.FileName);
        if (extension.Equals(".iso", StringComparison.OrdinalIgnoreCase))
            InspectWindowsIso(dialog.FileName);
        else
            Log("WIM 파일은 단독 PXE 부팅 구성이 아닌, Windows 부팅 구성(BCD/boot.sdi 등)과 함께 제공되어야 합니다.");
    }

    private void InspectWindowsIso(string isoPath)
    {
        try
        {
            var escaped = isoPath.Replace("'", "''");
            var script = "$img=Mount-DiskImage -ImagePath '" + escaped + "' -PassThru; " +
                         "$vol=$img | Get-Volume | Where-Object DriveLetter | Select-Object -First 1; " +
                         "if($vol){$vol.DriveLetter + ':'}";
            var encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            var psi = new ProcessStartInfo("powershell.exe", "-NoProfile -NonInteractive -ExecutionPolicy Bypass -EncodedCommand " + encoded)
            {
                UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true
            };
            using var process = Process.Start(psi);
            if (process == null) throw new InvalidOperationException("ISO 마운트 프로세스를 시작하지 못했습니다.");
            var output = process.StandardOutput.ReadToEnd().Trim();
            var error = process.StandardError.ReadToEnd().Trim();
            if (!process.WaitForExit(30000)) { process.Kill(true); throw new TimeoutException("ISO 마운트 확인 시간이 초과되었습니다."); }
            if (process.ExitCode != 0 || !Regex.IsMatch(output, @"^[A-Z]:$", RegexOptions.IgnoreCase))
                throw new InvalidOperationException(string.IsNullOrWhiteSpace(error) ? "Windows에서 ISO 드라이브를 확인하지 못했습니다." : error);
            var root = output + Path.DirectorySeparatorChar;
            var bootWim = Path.Combine(root, "sources", "boot.wim");
            var bcdBios = Path.Combine(root, "boot", "bcd");
            var bcdUefi = Path.Combine(root, "efi", "microsoft", "boot", "bcd");
            var bootSdi = Path.Combine(root, "boot", "boot.sdi");
            var hasBootWim = File.Exists(bootWim);
            var hasBcd = File.Exists(bcdBios) || File.Exists(bcdUefi);
            var hasSdi = File.Exists(bootSdi);
            Log($"Windows ISO 구조 검사: 드라이브 {output}, sources\\boot.wim={(hasBootWim ? "있음" : "없음")}, BCD={(hasBcd ? "있음" : "없음")}, boot.sdi={(hasSdi ? "있음" : "없음")}");
            MessageBox.Show(this,
                $"ISO 파일을 열어 Windows 부팅 구조를 확인했습니다.\n\nboot.wim: {(hasBootWim ? "확인" : "없음")}\nBCD: {(hasBcd ? "확인" : "없음")}\nboot.sdi: {(hasSdi ? "확인" : "없음")}\n\n이 검사는 파일 구조 확인이며 PXE 부팅 가능 판정이나 서버 연결을 의미하지 않습니다.",
                "ISO 구조 검사", MessageBoxButtons.OK, hasBootWim && hasBcd && hasSdi ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        }
        catch (Exception ex)
        {
            Log("ISO 구조 검사 실패: " + ex.Message);
            MessageBox.Show(this, "ISO 파일은 선택했지만 내부 부팅 구조를 검사하지 못했습니다.\n" + ex.Message,
                "ISO 구조 검사", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    private void StartServer(ClientCard card)
    {
        SelectClientCard(card);
        if (string.IsNullOrWhiteSpace(card.SelectedImage))
        {
            MessageBox.Show(this, "먼저 부팅 이미지 파일을 선택하세요.", "Easy PXE", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        Log($"클라이언트 {clientCards.IndexOf(card) + 1} 서버 실행 요청: {card.SelectedImage}");
        MessageBox.Show(this, "현재 빌드에는 DHCP/TFTP 및 PXE 전송 엔진이 아직 연결되지 않았습니다. 실제 서버가 실행되기 전에는 '서버 중지' 또는 '전송 완료'로 표시하지 않습니다.", "PXE 엔진 미연결", MessageBoxButtons.OK, MessageBoxIcon.Information);
        UpdateSelectedClientInfo(card);
    }

    private void AttachCardSelectionHandlers(Control parent, ClientCard card)
    {
        foreach (Control child in parent.Controls)
        {
            child.Click += (_, _) => SelectClientCard(card);
            if (child.HasChildren) AttachCardSelectionHandlers(child, card);
        }
    }

    private void SelectClientCard(ClientCard card)
    {
        selectedCard = card;
        foreach (var item in clientCards)
            item.Container.BackColor = ReferenceEquals(item, card) ? Color.FromArgb(235, 244, 255) : Color.White;
        UpdateSelectedClientInfo(card);
    }

    private void UpdateSelectedClientInfo(ClientCard card)
    {
        if (!ReferenceEquals(selectedCard, card)) return;
        var index = clientCards.IndexOf(card) + 1;
        var mac = string.IsNullOrWhiteSpace(card.MacInput.Mac) ? "미입력" : FormatMac(card.MacInput.Mac);
        var image = string.IsNullOrWhiteSpace(card.SelectedImage) ? "미선택" : Path.GetFileName(card.SelectedImage);
        var state = card.TransferComplete ? "전송 완료" : card.ServerActive ? "서버 실행 중" : "대기 중";
        selectedClientInfo.Text = $"선택된 클라이언트: {index}\nMAC: {mac}\n이미지: {image}\n상태: {state}";
    }

    private void SetClientTransferState(ClientCard card, bool serverActive, bool transferComplete)
    {
        card.ServerActive = serverActive;
        card.TransferComplete = transferComplete;
        card.SearchButton.Text = transferComplete ? "전송 완료" : serverActive ? "서버 중지" : "서버 실행";
        card.SearchButton.Enabled = !transferComplete || serverActive;
        UpdateSelectedClientInfo(card);
    }

    private void MacSearchClick(MacRow row)
    {
        var saved = UserSettings.Load().RecentMacs.Select(mac => new ArpEntry("저장된 MAC", FormatMac(mac)));
        var candidates = saved.Concat(ReadArpEntries()).GroupBy(x => x.Mac, StringComparer.OrdinalIgnoreCase).Select(g => g.First()).ToList();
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
            client.DefaultRequestHeaders.UserAgent.ParseAdd("EasyPXE/0.19");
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
                recentLog.Text = fileName;
                recentLog.AutoEllipsis = true;
                recentLog.Tag = fileName;
                recentLog.Click -= RecentLogClick;
                recentLog.Click += RecentLogClick;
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

    private void RecentLogClick(object? sender, EventArgs e)
    {
        if (recentLog.Tag is string name) MessageBox.Show(this, name, "전송한 로그 파일명", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void ShowInfo()
    {
        using var dialog = new InfoForm(LoadLogo());
        dialog.ShowDialog(this);
    }
}

internal sealed class ClientCard
{
    public const int CompactHeight = 84;
    public const int ExpandedHeight = 146;
    public Panel Container { get; } = new() { Size = new Size(548, CompactHeight), Margin = new Padding(0, 0, 0, 7), BackColor = Color.White, BorderStyle = BorderStyle.FixedSingle };
    public TextBox Folder { get; } = new() { Location = new Point(108, 10), Size = new Size(360, 24), ReadOnly = true };
    public Button BrowseButton { get; } = new() { Text = "", Location = new Point(478, 8), Size = new Size(36, 29), BackColor = Color.FromArgb(43, 126, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
    public Button FindButton { get; } = new() { Location = new Point(110, 49), Size = new Size(30, 29), BackColor = Color.FromArgb(43,126,235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
    public MacRow MacInput { get; } = new();
    public Button SearchButton { get; } = new() { Text = "서버 실행", Location = new Point(410, 49), Size = new Size(104, 29), BackColor = Color.FromArgb(43,126,235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
    public ListBox Images { get; } = new() { Location = new Point(108, 84), Size = new Size(406, 52), Visible = false };
    public string SelectedImage { get; set; } = "";
    public bool SearchDone { get; set; }
    public bool ServerActive { get; set; }
    public bool TransferComplete { get; set; }

    public ClientCard()
    {
        Container.Controls.Add(new Label { Text = "부팅 이미지", Location = new Point(12, 14), AutoSize = true });
        Container.Controls.Add(Folder);
        BrowseButton.FlatAppearance.BorderSize = 0;
        BrowseButton.Paint += (_, e) =>
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using var pen = new Pen(Color.White, 2F);
            e.Graphics.DrawRectangle(pen, 8, 12, 19, 12);
            e.Graphics.DrawLine(pen, 8, 12, 13, 7);
            e.Graphics.DrawLine(pen, 13, 7, 21, 7);
            e.Graphics.DrawLine(pen, 21, 7, 25, 12);
        };
        Container.Controls.Add(BrowseButton);
        Container.Controls.Add(new Label { Text = "클라이언트 MAC", Location = new Point(12, 56), AutoSize = true });
        FindButton.FlatAppearance.BorderSize = 0;
        FindButton.Paint += (_, e) =>
        {
            using var pen = new Pen(Color.White, 2.2F);
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            e.Graphics.DrawEllipse(pen, 7, 5, 10, 10);
            e.Graphics.DrawLine(pen, 16, 14, 23, 21);
        };
        Container.Controls.Add(FindButton);
        MacInput.Container.Location = new Point(145, 47);
        MacInput.Container.Size = new Size(260, 34);
        MacInput.FindButton.Visible = false;
        Container.Controls.Add(MacInput.Container);
        SearchButton.FlatAppearance.BorderSize = 0;
        Container.Controls.Add(SearchButton);
        Container.Controls.Add(Images);
    }
}

internal sealed class MacRow
{
    public Panel Container { get; } = new() { Size = new Size(330, 34), Margin = new Padding(0, 1, 0, 1), BackColor = Color.FromArgb(248, 250, 253) };
    public Button FindButton { get; } = new() { Text = "", Size = new Size(30, 29), Location = new Point(0, 2), BackColor = Color.FromArgb(43, 126, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Cursor = Cursors.Hand };
    public Button AddButton { get; } = new() { Text = "+", Size = new Size(30, 29), Location = new Point(34, 2), BackColor = Color.FromArgb(43, 126, 235), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("맑은 고딕", 15F, FontStyle.Bold), Cursor = Cursors.Hand };
    private readonly TextBox[] parts = new TextBox[6];
    public string Mac => string.Concat(parts.Select(p => p.Text.ToUpperInvariant()));
    public event Action<string>? MacChanged;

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
        for (int i = 0; i < 6; i++)
        {
            var box = new TextBox { Location = new Point(4 + i * 39, 3), Size = new Size(34, 25), MaxLength = 2, TextAlign = HorizontalAlignment.Center, CharacterCasing = CharacterCasing.Upper, BorderStyle = BorderStyle.FixedSingle };
            box.KeyPress += (_, e) => { if (!Uri.IsHexDigit(e.KeyChar) && !char.IsControl(e.KeyChar)) e.Handled = true; };
            var index = i;
            box.TextChanged += (_, _) =>
            {
                MacChanged?.Invoke(Mac);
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
        Controls.Add(new Label { Text = "버전   0.19", ForeColor = Color.FromArgb(73, 106, 151), Location = new Point(125, 106), AutoSize = true });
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


internal sealed class EasyPxeUserSettings
{
    public List<string> RecentMacs { get; set; } = new();
    public List<string> RecentImages { get; set; } = new();
}

internal static class UserSettings
{
    private static readonly string FilePath = Path.Combine(Application.LocalUserAppDataPath, "settings.json");
    private static readonly object Gate = new();
    public static EasyPxeUserSettings Load()
    {
        lock (Gate)
        {
            try
            {
                if (!File.Exists(FilePath)) return new EasyPxeUserSettings();
                return JsonSerializer.Deserialize<EasyPxeUserSettings>(File.ReadAllText(FilePath)) ?? new EasyPxeUserSettings();
            }
            catch { return new EasyPxeUserSettings(); }
        }
    }
    public static void AddMac(string mac)
    {
        var clean = Regex.Replace(mac, "[^0-9A-Fa-f]", "").ToUpperInvariant();
        if (clean.Length != 12) return;
        var data = Load();
        data.RecentMacs.RemoveAll(x => string.Equals(x, clean, StringComparison.OrdinalIgnoreCase));
        data.RecentMacs.Insert(0, clean);
        data.RecentMacs = data.RecentMacs.Take(30).ToList();
        Save(data);
    }
    public static void AddImage(string path)
    {
        var data = Load();
        data.RecentImages.RemoveAll(x => string.Equals(x, path, StringComparison.OrdinalIgnoreCase));
        data.RecentImages.Insert(0, path);
        data.RecentImages = data.RecentImages.Take(30).ToList();
        Save(data);
    }
    private static void Save(EasyPxeUserSettings data)
    {
        lock (Gate)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
                var temp = FilePath + ".tmp";
                File.WriteAllText(temp, JsonSerializer.Serialize(data, new JsonSerializerOptions { WriteIndented = true }));
                File.Move(temp, FilePath, true);
            }
            catch { }
        }
    }
}
