#nullable enable
using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace EasyPXE;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new LauncherForm());
    }
}

internal sealed class LauncherForm : Form
{
    private const string IventoyVersion = "1.0.52";
    private const string DownloadUrl = "https://github.com/ventoy/PXE/releases/download/v1.0.52/iventoy-1.0.52-win64-free.zip";
    private const string ExpectedSha256 = "5e13c7097b01035346ec440de7da113238fa9ece392cc41c298df6c9f95d75c4";
    private const string WebUiUrl = "http://127.0.0.1:26000";
    private readonly string baseDirectory = @"C:\EasyPXE";
    private readonly string installDirectory = @"C:\EasyPXE\iVentoy-1.0.52";
    private readonly Label status = new();
    private readonly ProgressBar progress = new();
    private readonly Button launchButton = new();
    private readonly Button folderButton = new();
    private readonly Button webButton = new();
    private string? executablePath;
    private bool launching;

    public LauncherForm()
    {
        Text = "Easy PXE 2.15";
        ClientSize = new Size(560, 270);
        MinimumSize = new Size(560, 270);
        MaximumSize = new Size(560, 270);
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        BackColor = Color.FromArgb(244, 247, 252);
        Font = new Font("Malgun Gothic", 9.5F);

        var title = new Label
        {
            Text = "Easy PXE",
            Location = new Point(24, 18),
            AutoSize = true,
            Font = new Font("Malgun Gothic", 21, FontStyle.Bold),
            ForeColor = Color.FromArgb(21, 39, 62)
        };
        var subtitle = new Label
        {
            Text = "iVentoy Free 1.0.52  ·  Ryoo Jaesang & 최피디",
            Location = new Point(27, 58),
            AutoSize = true,
            ForeColor = Color.FromArgb(91, 112, 143)
        };
        status.SetBounds(28, 102, 500, 42);
        status.Text = "iVentoy 실행을 준비합니다.";
        status.ForeColor = Color.FromArgb(45, 63, 86);
        status.Font = new Font("Malgun Gothic", 10, FontStyle.Bold);

        progress.SetBounds(28, 150, 500, 14);
        progress.Style = ProgressBarStyle.Marquee;
        progress.MarqueeAnimationSpeed = 24;

        ConfigureButton(launchButton, "iVentoy 실행", 28, 190, 142, 36, true);
        launchButton.Click += async (_, _) => await LaunchIventoyAsync();
        ConfigureButton(folderButton, "ISO 폴더 열기", 184, 190, 142, 36, false);
        folderButton.Click += (_, _) => OpenIsoFolder();
        ConfigureButton(webButton, "관리 화면 열기", 340, 190, 142, 36, false);
        webButton.Click += (_, _) => OpenWebUi();

        var note = new Label
        {
            Text = "Free Edition: 개인·비상업용 / 최대 클라이언트 20대",
            Location = new Point(28, 238),
            AutoSize = true,
            ForeColor = Color.FromArgb(112, 126, 146),
            Font = new Font("Malgun Gothic", 8.2F)
        };

        Controls.AddRange([title, subtitle, status, progress, launchButton, folderButton, webButton, note]);
        Shown += async (_, _) => await LaunchIventoyAsync();
    }

    private static void ConfigureButton(Button button, string text, int x, int y, int width, int height, bool primary)
    {
        button.Text = text;
        button.SetBounds(x, y, width, height);
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 0;
        button.BackColor = primary ? Color.FromArgb(43, 126, 235) : Color.FromArgb(230, 237, 247);
        button.ForeColor = primary ? Color.White : Color.FromArgb(21, 39, 62);
        button.Font = new Font("Malgun Gothic", 9, FontStyle.Bold);
        button.Cursor = Cursors.Hand;
    }

    private async Task LaunchIventoyAsync()
    {
        if (launching) return;
        launching = true;
        launchButton.Enabled = false;
        try
        {
            Directory.CreateDirectory(baseDirectory);
            executablePath = FindIventoyExecutable();
            if (executablePath is null)
            {
                status.Text = "공식 iVentoy 1.0.52를 다운로드하고 무결성을 확인합니다.";
                string zipPath = Path.Combine(baseDirectory, "iventoy-1.0.52-win64-free.zip");
                if (!File.Exists(zipPath) || !await VerifyFileAsync(zipPath))
                {
                    if (File.Exists(zipPath)) File.Delete(zipPath);
                    await DownloadPackageAsync(zipPath);
                }

                status.Text = "공식 패키지의 압축을 풉니다.";
                if (Directory.Exists(installDirectory)) Directory.Delete(installDirectory, true);
                Directory.CreateDirectory(installDirectory);
                ZipFile.ExtractToDirectory(zipPath, installDirectory, true);
                executablePath = FindIventoyExecutable();
                if (executablePath is null)
                    throw new FileNotFoundException("공식 패키지에서 iVentoy.exe를 찾지 못했습니다.");
                TryLinkPreviousImageFolder();
            }

            status.Text = "iVentoy 엔진을 시작합니다.";
            var running = Process.GetProcessesByName(Path.GetFileNameWithoutExtension(executablePath)).FirstOrDefault();
            if (running is null)
            {
                var start = new ProcessStartInfo
                {
                    FileName = executablePath,
                    WorkingDirectory = Path.GetDirectoryName(executablePath)!,
                    UseShellExecute = true
                };
                Process.Start(start);
            }
            else
            {
                OpenWebUi();
            }

            status.Text = "iVentoy가 실행 요청을 받았습니다. 공식 관리 화면에서 서버 IP와 DHCP 범위를 설정하세요.";
            progress.Style = ProgressBarStyle.Blocks;
            progress.Value = 100;
            webButton.Enabled = true;
            folderButton.Enabled = true;
        }
        catch (Exception ex)
        {
            status.Text = "실행 준비 실패: " + ex.Message;
            progress.Style = ProgressBarStyle.Blocks;
            progress.Value = 0;
            MessageBox.Show(this, ex.ToString(), "Easy PXE - iVentoy 실행 오류", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            launching = false;
            launchButton.Enabled = true;
        }
    }

    private string? FindIventoyExecutable()
    {
        if (!Directory.Exists(installDirectory)) return null;
        return Directory.EnumerateFiles(installDirectory, "*.exe", SearchOption.AllDirectories)
            .FirstOrDefault(x => string.Equals(Path.GetFileName(x), "iVentoy.exe", StringComparison.OrdinalIgnoreCase))
            ?? Directory.EnumerateFiles(installDirectory, "*.exe", SearchOption.AllDirectories)
                .FirstOrDefault(x => Path.GetFileName(x).Contains("iventoy", StringComparison.OrdinalIgnoreCase));
    }

    private async Task DownloadPackageAsync(string zipPath)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromMinutes(8) };
        using var response = await client.GetAsync(DownloadUrl, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();
        await using var source = await response.Content.ReadAsStreamAsync();
        await using var destination = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None, 1024 * 128, true);
        await source.CopyToAsync(destination);
        await destination.FlushAsync();
        if (!await VerifyFileAsync(zipPath))
        {
            File.Delete(zipPath);
            throw new InvalidDataException("iVentoy 공식 다운로드 파일의 SHA-256 검증에 실패했습니다.");
        }
    }

    private static async Task<bool> VerifyFileAsync(string path)
    {
        if (!File.Exists(path) || new FileInfo(path).Length < 20_000_000) return false;
        await using var stream = File.OpenRead(path);
        byte[] hash = await SHA256.HashDataAsync(stream);
        return Convert.ToHexString(hash).Equals(ExpectedSha256, StringComparison.OrdinalIgnoreCase);
    }

    private void TryLinkPreviousImageFolder()
    {
        try
        {
            string setting = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EasyPXE", "image-folder.txt");
            if (!File.Exists(setting)) return;
            string source = File.ReadAllText(setting, Encoding.UTF8).Trim();
            if (!Directory.Exists(source) || source.Equals(Path.Combine(installDirectory, "iso"), StringComparison.OrdinalIgnoreCase)) return;
            if (source.Any(c => char.IsWhiteSpace(c) || c > 127)) return;
            foreach (string file in Directory.EnumerateFiles(source, "*", SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(source, file);
                if (relative.Any(c => char.IsWhiteSpace(c) || c > 127)) return;
            }

            string isoDirectory = Path.Combine(installDirectory, "iso");
            if (Directory.Exists(isoDirectory))
            {
                if (Directory.EnumerateFileSystemEntries(isoDirectory).Any()) return;
                Directory.Delete(isoDirectory);
            }
            var start = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = "/c mklink /J \"" + isoDirectory + "\" \"" + source + "\"",
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var process = Process.Start(start);
            process?.WaitForExit(10000);
            if (process?.ExitCode == 0)
                status.Text = "기존 이미지 폴더를 iVentoy ISO 폴더에 연결했습니다.";
        }
        catch { }
    }

    private void OpenIsoFolder()
    {
        try
        {
            if (executablePath is null) executablePath = FindIventoyExecutable();
            string folder = executablePath is null ? Path.Combine(installDirectory, "iso") : Path.Combine(Path.GetDirectoryName(executablePath)!, "iso");
            Directory.CreateDirectory(folder);
            Process.Start(new ProcessStartInfo { FileName = folder, UseShellExecute = true });
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "ISO 폴더 열기", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }

    private void OpenWebUi()
    {
        try { Process.Start(new ProcessStartInfo { FileName = WebUiUrl, UseShellExecute = true }); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "관리 화면 열기", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
    }
}
