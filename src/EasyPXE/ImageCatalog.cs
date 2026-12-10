#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace EasyPXE;

internal sealed record BootImageEntry(string Id, string FullPath, string RelativePath, long Length, DateTime LastWriteUtc, string Kind)
{
    public string DisplayName => Path.GetFileName(FullPath);
    public bool IsIso => Kind == "ISO";
    public bool IsWim => Kind == "WIM";
}

internal sealed class ImageCatalog
{
    private readonly string root;
    private readonly Dictionary<string, BootImageEntry> byId;

    private ImageCatalog(string directory, List<BootImageEntry> entries)
    {
        root = Path.GetFullPath(directory).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        Entries = entries.OrderBy(x => x.RelativePath, StringComparer.OrdinalIgnoreCase).ToArray();
        byId = Entries.ToDictionary(x => x.Id, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<BootImageEntry> Entries { get; }
    public string Root => root;

    public static ImageCatalog Scan(string directory, Action<string>? log = null)
    {
        if (string.IsNullOrWhiteSpace(directory)) throw new ArgumentException("이미지 폴더를 지정해야 합니다.", nameof(directory));
        string fullRoot = Path.GetFullPath(directory);
        if (!Directory.Exists(fullRoot)) throw new DirectoryNotFoundException("이미지 폴더를 찾을 수 없습니다: " + fullRoot);

        var entries = new List<BootImageEntry>();
        foreach (string file in Directory.EnumerateFiles(fullRoot, "*", SearchOption.AllDirectories))
        {
            string extension = Path.GetExtension(file);
            string kind = extension.Equals(".iso", StringComparison.OrdinalIgnoreCase) ? "ISO" :
                extension.Equals(".wim", StringComparison.OrdinalIgnoreCase) ? "WIM" : "";
            if (kind.Length == 0) continue;
            try
            {
                var info = new FileInfo(file);
                if (!info.Exists || info.Length == 0) { log?.Invoke("이미지 제외 · 빈 파일 또는 접근 불가 · " + file); continue; }
                string relative = Path.GetRelativePath(fullRoot, file).Replace(Path.DirectorySeparatorChar, '/');
                string identity = relative + "|" + info.Length + "|" + info.LastWriteTimeUtc.Ticks;
                string id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity))).Substring(0, 16).ToLowerInvariant();
                entries.Add(new BootImageEntry(id, info.FullName, relative, info.Length, info.LastWriteTimeUtc, kind));
            }
            catch (Exception ex) { log?.Invoke("이미지 검색 건너뜀 · " + file + " · " + ex.Message); }
        }
        log?.Invoke("이미지 카탈로그 검색 완료 · " + entries.Count + "개 · ISO " + entries.Count(x => x.IsIso) + "개 · WIM " + entries.Count(x => x.IsWim) + "개");
        return new ImageCatalog(fullRoot, entries);
    }

    public bool TryGet(string id, out BootImageEntry? entry) => byId.TryGetValue(id, out entry);

    public string? Resolve(string id)
    {
        if (!byId.TryGetValue(id, out var entry)) return null;
        string full = Path.GetFullPath(entry.FullPath);
        return full.StartsWith(root, StringComparison.OrdinalIgnoreCase) && File.Exists(full) ? full : null;
    }

    public string BuildIpxeMenu(string serverAddress, int port = 8080)
    {
        var sb = new StringBuilder();
        sb.AppendLine("#!ipxe");
        sb.AppendLine("echo Easy PXE: Network address already configured. Loading menu...");
        sb.AppendLine("set base http://" + serverAddress + ":" + port);
        // Keep the network boot menu open until the user explicitly chooses an image or Exit.
        sb.AppendLine(":menu");
        sb.AppendLine("menu Easy PXE - Network Multiboot");
        sb.AppendLine("item --gap -- ---------------- ISO IMAGES ----------------");
        foreach (var entry in Entries.Where(x => x.IsIso))
        {
            string label = SanitizeMenuLabel(entry.RelativePath);
            sb.Append("item ").Append(entry.Id).Append(' ').AppendLine(label);
        }
        sb.AppendLine("item --gap -- ---------------- WIM IMAGES ----------------");
        foreach (var entry in Entries.Where(x => x.IsWim))
            sb.Append("item wim_").Append(entry.Id).Append(' ').Append(SanitizeMenuLabel(entry.RelativePath)).AppendLine(" (Windows PE boot setup required)");
        sb.AppendLine("item --key x exit Exit");
        sb.AppendLine("echo Easy PXE: Select an image with the arrow keys, then press ENTER.");
        sb.AppendLine("choose selected || goto menu_error");
        sb.AppendLine("isset ${selected} || goto menu_error");
        sb.AppendLine("iseq ${selected} exit && goto exit");
        foreach (var entry in Entries.Where(x => x.IsWim))
        {
            sb.Append("iseq ${selected} wim_").Append(entry.Id).Append(" && goto wim_").AppendLine(entry.Id);
        }
        sb.AppendLine("echo Easy PXE: Selected image ID ${selected}");
        sb.AppendLine("echo Easy PXE: Requesting the selected ISO from the server...");
        sb.AppendLine("sanboot --no-describe ${base}/iso/${selected} || goto failed");
        foreach (var entry in Entries.Where(x => x.IsWim))
        {
            sb.Append(":wim_").AppendLine(entry.Id);
            sb.AppendLine("echo Windows PE boot requires additional files such as BCD and boot.sdi.");
            sb.AppendLine("sleep 4");
            sb.AppendLine("goto menu");
        }
        sb.AppendLine(":failed");
        sb.AppendLine("echo Easy PXE: ISO network boot failed. iPXE error ${errno}.");
        sb.AppendLine("imgstat");
        sb.AppendLine("echo Direct network boot is not supported for this ISO or the attempt failed.");
        sb.AppendLine("echo This ISO may require a separate compatible boot method.");
        sb.AppendLine("sleep 5");
        sb.AppendLine("goto menu");
        sb.AppendLine(":menu_error");
        sb.AppendLine("echo Easy PXE: Menu selection failed. iPXE error ${errno}. Retrying...");
        sb.AppendLine("sleep 3");
        sb.AppendLine("goto menu");
        sb.AppendLine(":exit");
        sb.AppendLine("exit");
        return sb.ToString();
    }

    private static string SanitizeMenuLabel(string value)
    {
        var chars = value.Select(c => char.IsControl(c) ? ' ' : c == '\\' ? '/' : c).ToArray();
        return new string(chars).Replace("\"", "'").Trim();
    }
}
