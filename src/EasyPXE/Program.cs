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
    private readonly Label status = new();
    private readonly Button start = new();
    private readonly Button stop = new();
    private Process? server;

    public MainForm()
    {
        Text = "Easy PXE 0.01";
        MinimumSize = new Size(520, 330);
        Size = new Size(620, 390);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.FromArgb(246, 248, 251);
        Font = new Font("Malgun Gothic", 10F);

        var heading = new Label { Text = "Easy PXE", Font = new Font("Malgun Gothic", 22F, FontStyle.Bold),
            AutoSize = true, Location = new Point(28, 22), ForeColor = Color.FromArgb(28, 52, 84) };
        var subtitle = new Label { Text = "간편 네트워크 부팅 서버", AutoSize = true,
            Location = new Point(31, 68), ForeColor = Color.DimGray };
        var info = new Label { Text = "Tiny PXE Server 엔진 기반\r\n부팅 서버를 실행한 뒤 클라이언트 PC에서 네트워크 부팅을 선택하세요.",
            AutoSize = false, Size = new Size(540, 70), Location = new Point(32, 112) };
        start.Text = "서버 실행";
        start.Size = new Size(150, 46);
        start.Location = new Point(32, 210);
        start.BackColor = Color.FromArgb(35, 105, 175);
        start.ForeColor = Color.White;
        start.FlatStyle = FlatStyle.Flat;
        start.Click += (_, _) => StartServer();
        stop.Text = "서버 중지";
        stop.Size = new Size(150, 46);
        stop.Location = new Point(196, 210);
        stop.Enabled = false;
        stop.Click += (_, _) => StopServer();
        status.AutoSize = false;
        status.Size = new Size(540, 28);
        status.Location = new Point(32, 275);
        status.Text = "상태: 대기 중";
        var footer = new Label { Text = "Ryoo Jaesang & 최피디", AutoSize = true,
            Location = new Point(32, 315), ForeColor = Color.Gray, Font = new Font("Malgun Gothic", 8F) };
        Controls.AddRange([heading, subtitle, info, start, stop, status, footer]);
        FormClosing += (_, _) => StopServer();
    }

    private void StartServer()
    {
        var exe = Path.Combine(AppContext.BaseDirectory, "Server", "pxesrv.exe");
        if (!File.Exists(exe))
        {
            MessageBox.Show("Server 폴더에서 pxesrv.exe를 찾을 수 없습니다.", "Easy PXE",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        try
        {
            server = Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = Path.GetDirectoryName(exe)! });
            status.Text = server is null ? "상태: 실행 실패" : "상태: PXE 서버 실행 중";
            start.Enabled = server is null;
            stop.Enabled = server is not null;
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
        status.Text = "상태: 대기 중";
        start.Enabled = true;
        stop.Enabled = false;
    }
}