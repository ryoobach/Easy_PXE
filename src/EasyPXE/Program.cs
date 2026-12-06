#nullable enable
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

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
    private readonly Color navy = Color.FromArgb(21, 39, 62);
    private readonly Color blue = Color.FromArgb(43, 126, 235);
    private readonly Color pale = Color.FromArgb(235, 243, 255);
    private readonly TextBox imagePath = new();
    private readonly Label status = new();
    private readonly Button directTab = new();
    private readonly Button routerTab = new();
    private readonly Panel directPanel = new();
    private readonly Panel routerPanel = new();
    private Process? server;
    private bool routerSelected;

    public MainForm()
    {
        Text = "Easy PXE Boot 0.02";
        MinimumSize = new Size(690, 510);
        Size = new Size(760, 560);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(244, 247, 251);
        Font = new Font("Malgun Gothic", 9.5F);
        ForeColor = navy;

        var logo = new PictureBox
        {
            Location = new Point(24, 20), Size = new Size(48, 48),
            SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent
        };
        var logoPath = Path.Combine(AppContext.BaseDirectory, "Resources", "js_choiPD_icon.png");
        if (File.Exists(logoPath))
        {
            using var source = Image.FromFile(logoPath);
            logo.Image = new Bitmap(source);
        }

        var heading = new Label
        {
            Text = "Easy PXE Boot", AutoSize = true,
            Font = new Font("Malgun Gothic", 19F, FontStyle.Bold),
            Location = new Point(84, 27), ForeColor = navy
        };
        var help = MakeButton("?", 44, 44, 0, 0, navy, Color.White);
        help.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        help.Location = new Point(ClientSize.Width - 68, 22);
        help.Click += (_, _) => MessageBox.Show(
            "다이렉트 연결: 서버 PC와 클라이언트 PC를 랜 케이블로 직접 연결합니다.\r\n공유기 연결: 공유기에 연결된 네트워크에서 PXE 부팅합니다.",
            "Easy PXE 도움말", MessageBoxButtons.OK, MessageBoxIcon.Information);

        directTab.Text = "  ↔  다이렉트 연결";
        directTab.Size = new Size(340, 58);
        directTab.Location = new Point(24, 88);
        directTab.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        directTab.Click += (_, _) => SelectMode(false);

        routerTab.Text = "  ▣  공유기 연결";
        routerTab.Size = new Size(340, 58);
        routerTab.Location = new Point(376, 88);
        routerTab.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        routerTab.Click += (_, _) => SelectMode(true);

        directPanel.SetBounds(24, 160, ClientSize.Width - 48, 235);
        directPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        directPanel.BackColor = Color.White;
        directPanel.BorderStyle = BorderStyle.FixedSingle;

        var serverBadge = MakeBadge("S1", 18, 18, 88, 58);
        var clientBadge = MakeBadge("C1", 120, 18, 58, 58);
        var imageLabel = new Label { Text = "부팅 이미지 선택", AutoSize = true, Location = new Point(194, 15), ForeColor = navy };
        imagePath.SetBounds(194, 38, 320, 38);
        imagePath.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        imagePath.ReadOnly = true;
        imagePath.BorderStyle = BorderStyle.FixedSingle;
        imagePath.BackColor = Color.White;
        var browse = MakeButton("찾기", 72, 38, 0, 0, Color.FromArgb(235, 240, 248), navy);
        browse.Location = new Point(524, 38);
        browse.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        browse.Click += (_, _) => ChooseImage();
        var connect = MakeButton("연결", 72, 38, 0, 0, blue, Color.White);
        connect.Location = new Point(604, 38);
        connect.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        connect.Click += (_, _) => StartServer();
        var disconnect = MakeButton("연결 해제", 88, 38, 0, 0, navy, Color.White);
        disconnect.Location = new Point(684, 38);
        disconnect.Anchor = AnchorStyles.Top | AnchorStyles.Right;
        disconnect.Click += (_, _) => StopServer();

        var helpPanel = new Panel
        {
            Location = new Point(18, 92), Size = new Size(700, 112),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
            BackColor = Color.FromArgb(241, 246, 253), BorderStyle = BorderStyle.FixedSingle
        };
        var helpTitle = new Label { Text = "다이렉트 연결 도움말", AutoSize = true, Font = new Font(Font, FontStyle.Bold), Location = new Point(14, 12) };
        var helpText = new Label
        {
            Text = "① 서버와 클라이언트를 랜 케이블로 직접 연결합니다.\r\n② ‘찾기’에서 부팅 이미지를 선택합니다.\r\n③ ‘연결’을 누르면 다이렉트 PXE 연결을 시작합니다.",
            AutoSize = true, Location = new Point(14, 38), ForeColor = Color.FromArgb(91, 112, 143)
        };
        helpPanel.Controls.AddRange([helpTitle, helpText]);
        directPanel.Controls.AddRange([serverBadge, clientBadge, imageLabel, imagePath, browse, connect, disconnect, helpPanel]);

        routerPanel.SetBounds(24, 160, ClientSize.Width - 48, 235);
        routerPanel.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        routerPanel.BackColor = Color.White;
        routerPanel.BorderStyle = BorderStyle.FixedSingle;
        var routerInfo = new Label
        {
            Text = "공유기 연결 방식은 다음 단계에서 구현합니다.\r\n이번 0.02에서는 다이렉트 연결 화면과 흐름을 먼저 정리합니다.",
            AutoSize = true, Location = new Point(28, 34), ForeColor = Color.FromArgb(91, 112, 143),
            Font = new Font(Font, FontStyle.Bold)
        };
        routerPanel.Controls.Add(routerInfo);

        status.SetBounds(24, 407, ClientSize.Width - 48, 28);
        status.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        status.Text = "상태: 대기 중";
        status.ForeColor = Color.FromArgb(91, 112, 143);

        var logs = MakeButton("오류 로그 GitHub 전송", 0, 48, 24, 0, navy, Color.White);
        logs.Location = new Point(24, 447);
        logs.Size = new Size(ClientSize.Width - 48, 48);
        logs.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
        logs.Click += (_, _) => MessageBox.Show("로그 전송 기능은 아직 연결되지 않았습니다.", "Easy PXE", MessageBoxButtons.OK, MessageBoxIcon.Information);

        Controls.AddRange([logo, heading, help, directTab, routerTab, directPanel, routerPanel, status, logs]);
        FormClosing += (_, _) => StopServer();
        SelectMode(false);
    }

    private Button MakeButton(string text, int width, int height, int x, int y, Color back, Color fore)
    {
        return new Button
        {
            Text = text, Size = new Size(width, height), Location = new Point(x, y),
            BackColor = back, ForeColor = fore, FlatStyle = FlatStyle.Flat,
            FlatAppearance = { BorderColor = Color.FromArgb(220, 230, 243), BorderSize = 1 },
            Font = new Font("Malgun Gothic", 9.5F, FontStyle.Bold), Cursor = Cursors.Hand
        };
    }

    private Label MakeBadge(string text, int x, int y, int width, int height)
    {
        return new Label
        {
            Text = text, Bounds = new Rectangle(x, y, width, height),
            TextAlign = ContentAlignment.MiddleCenter, BackColor = pale,
            ForeColor = navy, Font = new Font("Malgun Gothic", 11F, FontStyle.Bold)
        };
    }

    private void SelectMode(bool router)
    {
        routerSelected = router;
        directTab.BackColor = router ? Color.White : pale;
        directTab.ForeColor = navy;
        routerTab.BackColor = router ? pale : Color.White;
        routerTab.ForeColor = navy;
        directTab.FlatAppearance.BorderColor = router ? Color.FromArgb(220, 230, 243) : blue;
        routerTab.FlatAppearance.BorderColor = router ? blue : Color.FromArgb(220, 230, 243);
        directPanel.Visible = !router;
        routerPanel.Visible = router;
        status.Text = router ? "상태: 공유기 연결 기능은 다음 단계에서 제공됩니다." : "상태: 대기 중";
    }

    private void ChooseImage()
    {
        using var dialog = new OpenFileDialog
        {
            Title = "부팅 이미지 선택",
            Filter = "부팅 이미지 (*.iso;*.img;*.wim)|*.iso;*.img;*.wim|모든 파일 (*.*)|*.*",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) == DialogResult.OK)
            imagePath.Text = dialog.FileName;
    }

    private void StartServer()
    {
        if (routerSelected) return;
        if (string.IsNullOrWhiteSpace(imagePath.Text) || !File.Exists(imagePath.Text))
        {
            MessageBox.Show("먼저 부팅 이미지를 선택해 주세요.", "Easy PXE", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        var exe = Path.Combine(AppContext.BaseDirectory, "Server", "pxesrv.exe");
        if (!File.Exists(exe))
        {
            MessageBox.Show("Server 폴더에서 pxesrv.exe를 찾을 수 없습니다.", "Easy PXE", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        try
        {
            if (server is { HasExited: false })
            {
                status.Text = "상태: PXE 엔진이 이미 실행 중입니다.";
                return;
            }
            server = Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe)! });
            status.Text = server is null
                ? "상태: PXE 엔진 실행 실패"
                : "상태: PXE 엔진 실행 중 — 이미지 자동 부팅 연동은 검증 단계입니다.";
        }
        catch (Exception ex)
        {
            MessageBox.Show(ex.Message, "서버 실행 오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void StopServer()
    {
        try { if (server is { HasExited: false }) server.Kill(true); } catch { }
        server?.Dispose();
        server = null;
        if (!IsDisposed) status.Text = "상태: 대기 중";
    }
}
