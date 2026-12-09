#nullable enable
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.Text.Json;

namespace EasyPXE;

internal sealed record ImageAnalysisResult(
    string OsName,
    string Version,
    string Architecture,
    string BootFamily,
    string? KernelRelativePath,
    string? InitrdRelativePath,
    string? SquashfsRelativePath,
    string PreparedRoot,
    string ImageKind)
{
    public string DisplayName => string.IsNullOrWhiteSpace(Version) ? OsName : OsName + " " + Version;
    public bool IsLinuxLive => (BootFamily == "casper" || BootFamily == "live") &&
                               !string.IsNullOrWhiteSpace(KernelRelativePath) &&
                               !string.IsNullOrWhiteSpace(InitrdRelativePath) &&
                               !string.IsNullOrWhiteSpace(SquashfsRelativePath);
    public bool IsWindowsPe => BootFamily == "windows-wim" &&
                               File.Exists(Path.Combine(PreparedRoot,"sources","boot.wim")) &&
                               File.Exists(Path.Combine(PreparedRoot,"boot","BCD")) &&
                               File.Exists(Path.Combine(PreparedRoot,"boot","boot.sdi"));
}

internal static class ImageAnalyzer
{
    private sealed record PreparedFileIntegrity(string RelativePath,long Length,string Sha256);
    private sealed record PreparedManifest(string SourcePath,long SourceLength,long SourceLastWriteUtcTicks,ImageAnalysisResult Result,PreparedFileIntegrity[]? Integrity);
    private const string ManifestName=".easypxe-prepared.json";
    private static PreparedFileIntegrity[] CreateIntegrityRecords(string root,ImageAnalysisResult result)
    {
        string[] required=result.IsLinuxLive
            ? new[]{result.KernelRelativePath!,result.InitrdRelativePath!,result.SquashfsRelativePath!}
            : result.IsWindowsPe
                ? new[]{"boot/BCD","boot/boot.sdi","sources/boot.wim"}
                : Directory.EnumerateFiles(root,"*",SearchOption.AllDirectories).Select(x=>Path.GetRelativePath(root,x).Replace('\\','/')).ToArray();
        return required.Select(relative=>
        {
            string full=Path.GetFullPath(Path.Combine(root,relative.Replace('/',Path.DirectorySeparatorChar)));
            string prefix=Path.GetFullPath(root).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            if(!full.StartsWith(prefix,StringComparison.OrdinalIgnoreCase) || !File.Exists(full))
                throw new InvalidDataException("이미지 필수 파일이 누락되었습니다: "+relative);
            var info=new FileInfo(full);
            return new PreparedFileIntegrity(relative,info.Length,HashFile(full));
        }).ToArray();
    }
    private static string HashFile(string path)
    {
        using var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,1024*1024,FileOptions.SequentialScan);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    // ISO9660 media commonly marks files/directories read-only. File.Copy can carry
    // that attribute into the writable cache, which later prevents overwrite/delete.
    public static void CopyFileNormalized(string source, string destination)
    {
        string? parent = Path.GetDirectoryName(destination);
        if (!string.IsNullOrWhiteSpace(parent)) Directory.CreateDirectory(parent);
        if (File.Exists(destination)) File.SetAttributes(destination, FileAttributes.Normal);
        File.Copy(source, destination, true);
        File.SetAttributes(destination, FileAttributes.Normal);
    }

    private static void DeletePreparedDirectory(string path)
    {
        if (!Directory.Exists(path)) return;
        // Clear attributes bottom-up before recursive deletion. In particular,
        // read-only files copied from ISO9660 can make Directory.Delete fail with
        // UnauthorizedAccessException on Windows.
        foreach (string file in Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories))
            File.SetAttributes(file, FileAttributes.Normal);
        foreach (string directory in Directory.EnumerateDirectories(path, "*", SearchOption.AllDirectories)
                     .OrderByDescending(x => x.Length))
            File.SetAttributes(directory, FileAttributes.Normal);
        File.SetAttributes(path, FileAttributes.Normal);
        Directory.Delete(path, true);
    }


    public static string GetPreparedRoot(string imagePath)
    {
        string full=Path.GetFullPath(imagePath);
        var info=new FileInfo(full);
        string identity=full+"|"+info.Length+"|"+info.LastWriteTimeUtc.Ticks;
        string key=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity))).ToLowerInvariant();
        return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EasyPXE","PreparedImages",key);
    }

    public static ImageAnalysisResult? TryLoadPrepared(string imagePath,string preparedRoot,string bootRoot,Action<string>? report=null)
    {
        try
        {
            string full=Path.GetFullPath(imagePath);
            if(!File.Exists(full))return null;
            var source=new FileInfo(full);
            string manifestPath=Path.Combine(preparedRoot,ManifestName);
            if(!File.Exists(manifestPath))return null;
            var manifest=JsonSerializer.Deserialize<PreparedManifest>(File.ReadAllText(manifestPath));
            if(manifest is null ||
               !string.Equals(manifest.SourcePath,full,StringComparison.OrdinalIgnoreCase) ||
               manifest.SourceLength!=source.Length ||
               manifest.SourceLastWriteUtcTicks!=source.LastWriteTimeUtc.Ticks ||
               !Directory.Exists(preparedRoot))return null;
            var result=manifest.Result;
            if(!string.Equals(Path.GetFullPath(result.PreparedRoot),Path.GetFullPath(preparedRoot),StringComparison.OrdinalIgnoreCase))return null;
            if(result.IsLinuxLive)
            {
                if(string.IsNullOrWhiteSpace(result.KernelRelativePath) || string.IsNullOrWhiteSpace(result.InitrdRelativePath) || string.IsNullOrWhiteSpace(result.SquashfsRelativePath))return null;
                string bootDir=Path.Combine(bootRoot,"casper");Directory.CreateDirectory(bootDir);
            }
            else if(!Directory.EnumerateFiles(preparedRoot,"*",SearchOption.AllDirectories).Any())return null;
            if(manifest.Integrity is null || manifest.Integrity.Length==0)return null;
            foreach(var item in manifest.Integrity)
            {
                string candidate=Path.GetFullPath(Path.Combine(preparedRoot,item.RelativePath.Replace('/',Path.DirectorySeparatorChar)));
                string prefix=Path.GetFullPath(preparedRoot).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
                if(!candidate.StartsWith(prefix,StringComparison.OrdinalIgnoreCase) || !File.Exists(candidate))return null;
                var info=new FileInfo(candidate);
                if(info.Length!=item.Length || !string.Equals(HashFile(candidate),item.Sha256,StringComparison.OrdinalIgnoreCase))
                {
                    report?.Invoke("이미지 캐시 무결성 불일치 · "+item.RelativePath+" · 새로 압축 해제 예정");
                    return null;
                }
            }
            if(result.IsLinuxLive)
            {
                string kernel=Path.Combine(preparedRoot,result.KernelRelativePath!.Replace('/',Path.DirectorySeparatorChar));
                string initrd=Path.Combine(preparedRoot,result.InitrdRelativePath!.Replace('/',Path.DirectorySeparatorChar));
                CopyFileNormalized(kernel,Path.Combine(bootRoot,"casper","vmlinuz"));
                CopyFileNormalized(initrd,Path.Combine(bootRoot,"casper","initrd"));
            }
            if(result.BootFamily=="windows-wim")PrepareWindowsBootFiles(preparedRoot,bootRoot,report??(_=>{}));
            report?.Invoke("기존 이미지 필수 파일 SHA-256 검증 완료 · "+manifest.Integrity.Length+"개 · "+result.DisplayName);
            return result;
        }
        catch(Exception ex){report?.Invoke("기존 이미지 캐시 확인 실패 · 새로 압축 해제 예정 · "+ex.Message);return null;}
    }

    public static ImageAnalysisResult AnalyzeAndPrepare(string imagePath, string preparedRoot, string bootRoot, Action<string> report, Action<string,int>? progress = null)
    {
        if (!File.Exists(imagePath)) throw new FileNotFoundException("선택한 이미지 파일을 찾을 수 없습니다.", imagePath);
        string full = Path.GetFullPath(imagePath);
        var sourceInfo=new FileInfo(full);
        Directory.CreateDirectory(bootRoot);
        var cached=TryLoadPrepared(full,preparedRoot,bootRoot,report);
        if(cached is not null)
        {
            report("기존 압축 해제본 재사용 · 전체 추출 생략");
            progress?.Invoke("기존 이미지 준비 기록 확인 · 재사용",100);
            return cached;
        }
        string ext = Path.GetExtension(full);
        if (!ext.Equals(".iso", StringComparison.OrdinalIgnoreCase) &&
            !ext.Equals(".wim", StringComparison.OrdinalIgnoreCase) &&
            !ext.Equals(".esd", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("지원하는 입력 형식은 ISO, WIM, ESD입니다.");

        if (Directory.Exists(preparedRoot))
        {
            report("기존 이미지 캐시 정리 · 읽기 전용 속성 해제 후 삭제");
            DeletePreparedDirectory(preparedRoot);
        }
        Directory.CreateDirectory(preparedRoot);
        Directory.CreateDirectory(bootRoot);
        report("이미지 자동 분석 시작 · 파일명 대신 내부 구조 검사 · " + Path.GetFileName(full));

        if (ext.Equals(".iso", StringComparison.OrdinalIgnoreCase))
        {
            var mounted = MountIso(full, report);
            try
            {
                string sourceRoot = mounted.Drive + @":\";
                if (mounted.Size <= 0 || mounted.Size > sourceInfo.Length * 2)
                    throw new InvalidDataException("마운트된 드라이브 크기(" + mounted.Size.ToString("N0") + " bytes)가 원본 ISO 크기(" + sourceInfo.Length.ToString("N0") + " bytes)와 맞지 않습니다. 다른 드라이브는 추출하지 않았습니다.");
                report("ISO 파일 목록 및 전체 용량 계산 중 · " + mounted.Label + " · 볼륨 " + mounted.Size.ToString("N0") + " bytes");
                string[] imageFiles = EnumerateAccessibleFiles(sourceRoot);
                long totalBytes=imageFiles.Sum(path=>new FileInfo(path).Length);
                if (totalBytes > sourceInfo.Length * 2)
                    throw new InvalidDataException("ISO 내부 파일 합계(" + totalBytes.ToString("N0") + " bytes)가 원본 ISO 크기(" + sourceInfo.Length.ToString("N0") + " bytes)의 2배를 초과하여 잘못된 드라이브로 판단했습니다. 파일 복사를 시작하지 않았습니다.");
                long copiedBytes=0;
                CopyImageFiles(sourceRoot,preparedRoot,imageFiles,percent=>progress?.Invoke("ISO 내부 파일 추출 중 · "+copiedBytes.ToString("N0")+" / "+totalBytes.ToString("N0")+" bytes",percent),ref copiedBytes,totalBytes);
            }
            finally
            {
                DismountIso(full, report);
            }
        }
        else
        {
            string wimDir = Path.Combine(preparedRoot, "sources");
            Directory.CreateDirectory(wimDir);
            string target = Path.Combine(wimDir, Path.GetFileName(full));
            CopyFileWithProgress(full,target,(copied,total)=>progress?.Invoke("WIM/ESD 임시폴더 복사 중 · "+copied.ToString("N0")+" / "+total.ToString("N0")+" bytes",total<=0?100:(int)Math.Clamp(copied*100/total,0,100)));
            report("WIM/ESD 이미지 임시폴더 복사 완료 · " + new FileInfo(target).Length.ToString("N0") + " bytes");
        }

        var result = Detect(preparedRoot, ext, report);
        if (result.IsLinuxLive)
        {
            string bootDir = Path.Combine(bootRoot, "casper");
            Directory.CreateDirectory(bootDir);
            CopyPreparedFile(preparedRoot, result.KernelRelativePath!, Path.Combine(bootDir, "vmlinuz"));
            CopyPreparedFile(preparedRoot, result.InitrdRelativePath!, Path.Combine(bootDir, "initrd"));
            report("Linux 커널/initrd 부팅 캐시 준비 완료");
        }
        else if (result.ImageKind == "Windows ISO" || result.ImageKind == "Windows WIM")
        {
            PrepareWindowsBootFiles(preparedRoot, bootRoot, report);
        }

        report("OS 자동 식별 결과 · " + result.DisplayName + " · " + result.Architecture + " · " + result.ImageKind);
        report("이미지 임시폴더 준비 완료 · " + Path.GetFullPath(preparedRoot));
        var integrity=CreateIntegrityRecords(preparedRoot,result);
        if(integrity.Length==0)throw new InvalidDataException("이미지 준비 필수 파일 무결성 기록을 만들지 못했습니다.");
        var manifest=new PreparedManifest(full,sourceInfo.Length,sourceInfo.LastWriteTimeUtc.Ticks,result,integrity);
        report("이미지 필수 파일 SHA-256 무결성 기록 생성 · "+integrity.Length+"개");
        string manifestTemp=Path.Combine(preparedRoot,ManifestName+".tmp");
        File.WriteAllText(manifestTemp,JsonSerializer.Serialize(manifest),new UTF8Encoding(false));
        File.Move(manifestTemp,Path.Combine(preparedRoot,ManifestName),true);
        report("이미지 준비 완료 기록 저장 · 다음 실행부터 재압축 해제 생략");
        progress?.Invoke("이미지 분석 및 부팅 파일 준비 완료",100);
        return result;
    }

    private static (string Drive,long Size,string Label) MountIso(string path, Action<string> report)
    {
        report("Windows 이미지 마운트 · ISO 전체를 클라이언트로 보내지 않고 서버에서 파일 추출");
        string escaped = path.Replace("'", "''");
        string script = "$ErrorActionPreference='Stop'; $p='" + escaped + "'; " +
            "$null=Mount-DiskImage -ImagePath $p -PassThru; " +
            "$image=Get-DiskImage -ImagePath $p; " +
            "$v=$image | Get-Volume | Where-Object { $_.DriveLetter } | Select-Object -First 1; " +
            "if($null -eq $v){throw 'Mounted ISO volume letter was not found'}; " +
            "[Console]::WriteLine('EASYPXE_VOLUME|' + $v.DriveLetter + '|' + [Int64]$v.Size + '|' + [string]$v.FileSystemLabel)";
        string output = RunProcess("powershell.exe", new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-Command", script });
        string line = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault(x => x.StartsWith("EASYPXE_VOLUME|", StringComparison.Ordinal)) ?? "";
        string[] fields = line.Split('|',4);
        if (fields.Length != 4 || fields[1].Length != 1 || !char.IsLetter(fields[1][0]) ||
            !long.TryParse(fields[2], System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out long size))
            throw new InvalidOperationException("마운트한 ISO의 드라이브/볼륨 크기를 확인하지 못했습니다. " + output);
        string drive=fields[1].ToUpperInvariant();
        report("ISO 마운트 확인 · " + drive + @":\ · 볼륨 " + size.ToString("N0") + " bytes · " + fields[3]);
        return (drive,size,fields[3]);
    }

    private static void DismountIso(string path, Action<string> report)
    {
        try
        {
            string escaped = path.Replace("'", "''");
            RunProcess("powershell.exe", new[] { "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-Command",
                "$ErrorActionPreference='Stop'; Dismount-DiskImage -ImagePath '" + escaped + "'" });
            report("ISO 마운트 해제 완료 · 원본 이미지 보존");
        }
        catch (Exception ex) { report("ISO 마운트 해제 경고 · " + ex.Message); }
    }

    private static string RunProcess(string file, string[] args)
    {
        var psi = new ProcessStartInfo(file) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true, StandardOutputEncoding = Encoding.UTF8, StandardErrorEncoding = Encoding.UTF8 };
        foreach (string arg in args) psi.ArgumentList.Add(arg);
        using var p = Process.Start(psi) ?? throw new InvalidOperationException(file + " 실행에 실패했습니다.");
        string stdout = p.StandardOutput.ReadToEnd();
        string stderr = p.StandardError.ReadToEnd();
        p.WaitForExit();
        if (p.ExitCode != 0) throw new InvalidOperationException(file + " 실패 · " + (string.IsNullOrWhiteSpace(stderr) ? stdout : stderr).Trim());
        return stdout;
    }

    private static void CopyImageFiles(string sourceRoot,string targetRoot,string[] files,Action<int> progress,ref long copiedBytes,long totalBytes)
    {
        string prefix=Path.GetFullPath(sourceRoot).TrimEnd(Path.DirectorySeparatorChar,Path.AltDirectorySeparatorChar)+Path.DirectorySeparatorChar;
        foreach(string file in files)
        {
            string full=Path.GetFullPath(file);
            if(!full.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("ISO 외부 경로가 추출 목록에 포함되어 작업을 중단했습니다: "+full);
            string relative=Path.GetRelativePath(sourceRoot,full);
            if(relative==".." || relative.StartsWith(".."+Path.DirectorySeparatorChar,StringComparison.Ordinal))
                throw new InvalidDataException("ISO 내부 상대 경로가 올바르지 않습니다: "+relative);
            string dest=Path.Combine(targetRoot,relative);
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            CopyFileNormalized(full,dest);
            copiedBytes+=new FileInfo(full).Length;
            progress(totalBytes<=0?100:(int)Math.Clamp(copiedBytes*100/totalBytes,0,100));
        }
    }

    private static void CopyFileWithProgress(string source,string destination,Action<long,long> progress)
    {
        const int bufferSize=1024*1024;long total=new FileInfo(source).Length,copied=0;
        using var input=new FileStream(source,FileMode.Open,FileAccess.Read,FileShare.Read,bufferSize,FileOptions.SequentialScan);
        using var output=new FileStream(destination,FileMode.Create,FileAccess.Write,FileShare.None,bufferSize,FileOptions.SequentialScan);
        byte[] buffer=new byte[bufferSize];int read;
        while((read=input.Read(buffer,0,buffer.Length))>0){output.Write(buffer,0,read);copied+=read;progress(copied,total);}
        output.Flush(true);
    }

    private static ImageAnalysisResult Detect(string root, string extension, Action<string> report)
    {
        string[] allFiles = EnumerateAccessibleFiles(root);
        string Find(string relative) => Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar));
        string? linuxInfo = ReadFirst(Find(".disk/info"), Find("README.diskdefines"), Find("etc/os-release"), Find("etc/lsb-release"));
        string? osRelease = File.Exists(Find("etc/os-release")) ? File.ReadAllText(Find("etc/os-release")) : null;
        string? distroName = ParseValue(osRelease, "PRETTY_NAME") ?? ParseValue(osRelease, "NAME");
        string? distroVersion = ParseValue(osRelease, "VERSION_ID");
        if (!string.IsNullOrWhiteSpace(distroName) || !string.IsNullOrWhiteSpace(linuxInfo))
        {
            string description = !string.IsNullOrWhiteSpace(distroName) ? distroName! : FirstUsefulLine(linuxInfo!) ?? "Linux 배포판";
            if (description.Contains("Zorin", StringComparison.OrdinalIgnoreCase)) distroName = "Zorin OS";
            else if (description.Contains("HamoniKR", StringComparison.OrdinalIgnoreCase) || description.Contains("하모니카", StringComparison.OrdinalIgnoreCase)) distroName = "HamoniKR";
            else if (description.Contains("Bodhi", StringComparison.OrdinalIgnoreCase)) distroName = "Bodhi Linux";
            else if (description.Contains("Ubuntu", StringComparison.OrdinalIgnoreCase)) distroName = "Ubuntu";
            else if (description.Contains("Debian", StringComparison.OrdinalIgnoreCase)) distroName = "Debian";
            else if (description.Contains("Linux Mint", StringComparison.OrdinalIgnoreCase)) distroName = "Linux Mint";
            else if (description.Contains("MX Linux", StringComparison.OrdinalIgnoreCase)) distroName = "MX Linux";
            else if (string.IsNullOrWhiteSpace(distroName)) distroName = description;

            if (string.IsNullOrWhiteSpace(distroVersion))
            {
                var match = Regex.Match(description, @"(?<!\d)(\d{1,2}(?:\.\d+){0,2})(?!\d)");
                if (match.Success) distroVersion = match.Groups[1].Value;
            }

            string? kernel = FindRelative(allFiles, root, "casper/vmlinuz", "live/vmlinuz", "casper/vmlinuz.efi", "live/vmlinuz1");
            string? initrd = FindRelative(allFiles, root, "casper/initrd", "casper/initrd.lz", "casper/initrd.gz", "live/initrd.img", "live/initrd", "live/initrd.lz");
            string? squash = FindRelative(allFiles, root, "casper/filesystem.squashfs", "live/filesystem.squashfs");
            string family = kernel?.StartsWith("live/", StringComparison.OrdinalIgnoreCase) == true ? "live" : "casper";
            string manifest = ReadFirst(Find("casper/filesystem.manifest"), Find("live/filesystem.manifest")) ?? "";
            string architectureEvidence = description + " " + manifest;
            string arch = Regex.IsMatch(architectureEvidence, @"(?i)(amd64|x86_64|64[- ]bit)") ? "x64" :
                          Regex.IsMatch(architectureEvidence, @"(?i)(i386|i686|32[- ]bit)") ? "x86" : "이미지 메타데이터 확인 필요";
            report("Linux 배포판 식별 · " + distroName + " · " + (distroVersion ?? "세부 버전 미확인"));
            return new ImageAnalysisResult(distroName ?? "Linux", distroVersion ?? "", arch, family, kernel, initrd, squash, root, "Linux ISO");
        }

        string? wim = FindRelative(allFiles, root, "sources/install.wim", "sources/install.esd", "install.wim", "install.esd");
        string? bootWim = FindRelative(allFiles, root, "sources/boot.wim", "boot.wim");
        if (wim is not null || bootWim is not null || extension.Equals(".wim", StringComparison.OrdinalIgnoreCase) || extension.Equals(".esd", StringComparison.OrdinalIgnoreCase))
        {
            string metadataPath = wim is not null ? Find(wim) : bootWim is not null ? Find(bootWim) : allFiles.FirstOrDefault(x => x.EndsWith(".wim", StringComparison.OrdinalIgnoreCase) || x.EndsWith(".esd", StringComparison.OrdinalIgnoreCase)) ?? "";
            if (metadataPath.Length > 0)
            {
                string metadata = ReadWimInfo(metadataPath);
                string name = Regex.Match(metadata, @"(?im)^\s*Name\s*:\s*(.+)$").Groups[1].Value.Trim();
                string version = Regex.Match(metadata, @"(?im)^\s*Version\s*:\s*(.+)$").Groups[1].Value.Trim();
                string arch = Regex.Match(metadata, @"(?im)^\s*Architecture\s*:\s*(.+)$").Groups[1].Value.Trim();
                string family = version.StartsWith("10.", StringComparison.OrdinalIgnoreCase) && TryBuild(version, out int build) && build >= 22000 ? "Windows 11" :
                                version.StartsWith("10.", StringComparison.OrdinalIgnoreCase) ? "Windows 10" :
                                version.StartsWith("6.1", StringComparison.OrdinalIgnoreCase) ? "Windows 7" :
                                version.StartsWith("6.0", StringComparison.OrdinalIgnoreCase) ? "Windows Vista" :
                                version.StartsWith("6.2", StringComparison.OrdinalIgnoreCase) || version.StartsWith("6.3", StringComparison.OrdinalIgnoreCase) ? "Windows 8" : "Windows";
                string label = string.IsNullOrWhiteSpace(name) ? family : name;
                report("Windows WIM 메타데이터 분석 · " + label + " · " + version + " · " + arch);
                return new ImageAnalysisResult(label, version, NormalizeArch(arch), "windows-wim", null, null, null, root, "Windows " + (extension.Equals(".wim", StringComparison.OrdinalIgnoreCase) ? "WIM" : "ISO"));
            }
        }

        if (allFiles.Any(x => x.EndsWith("WIN51IP.SP3", StringComparison.OrdinalIgnoreCase)) ||
            allFiles.Any(x => x.EndsWith("WIN51IP", StringComparison.OrdinalIgnoreCase)) ||
            Directory.Exists(Find("I386")))
            return new ImageAnalysisResult("Windows XP", allFiles.Any(x => x.EndsWith("WIN51IP.SP3", StringComparison.OrdinalIgnoreCase)) ? "SP3" : "설치 미디어", "x86", "windows-legacy", null, null, null, root, "Windows ISO");

        if (Directory.Exists(Find("WIN98")) || allFiles.Any(x => Path.GetFileName(x).Equals("PRECOPY1.CAB", StringComparison.OrdinalIgnoreCase)))
            return new ImageAnalysisResult("Windows 98", "Second Edition (SE) 후보", "x86", "windows-legacy", null, null, null, root, "Windows ISO");

        if (allFiles.Any(x => Path.GetFileName(x).Equals("bootmgr", StringComparison.OrdinalIgnoreCase)) ||
            allFiles.Any(x => x.EndsWith("boot.wim", StringComparison.OrdinalIgnoreCase)))
            return new ImageAnalysisResult("Windows 설치 미디어", "버전 메타데이터 미확인", "미확인", "windows-wim", null, null, null, root, "Windows ISO");

        throw new InvalidDataException("이미지 내부에서 지원 가능한 Linux 배포판 또는 Windows 설치 구조를 식별하지 못했습니다.");
    }

    // Enumerate image contents without descending into Windows-managed folders that are
    // intentionally protected on mounted media. Other access failures are surfaced with
    // the exact directory so the user can identify the blocked path.
    private static string[] EnumerateAccessibleFiles(string root)
    {
        var files = new System.Collections.Generic.List<string>();
        void Walk(string directory)
        {
            string[] directories;
            try { directories = Directory.GetDirectories(directory); }
            catch (UnauthorizedAccessException ex)
            { throw new UnauthorizedAccessException("이미지 내부 폴더에 접근할 수 없습니다: " + directory, ex); }
            foreach (string child in directories)
            {
                string name = Path.GetFileName(child);
                if (name.Equals("System Volume Information", StringComparison.OrdinalIgnoreCase) ||
                    name.Equals("$RECYCLE.BIN", StringComparison.OrdinalIgnoreCase)) continue;
                Walk(child);
            }
            try { files.AddRange(Directory.GetFiles(directory)); }
            catch (UnauthorizedAccessException ex)
            { throw new UnauthorizedAccessException("이미지 내부 파일 목록을 읽을 수 없습니다: " + directory, ex); }
        }
        Walk(root);
        return files.ToArray();
    }

    private static string ReadWimInfo(string path)
    {
        string output = RunProcess("dism.exe", new[] { "/English", "/Get-WimInfo", "/WimFile:" + path, "/Index:1" });
        return output;
    }

    private static bool TryBuild(string version, out int build)
    {
        build = 0;
        var parts = version.Split('.');
        return parts.Length >= 3 && int.TryParse(parts[2], out build);
    }

    private static string NormalizeArch(string arch) =>
        arch.Equals("x64", StringComparison.OrdinalIgnoreCase) || arch.Equals("9", StringComparison.OrdinalIgnoreCase) ? "x64" :
        arch.Equals("x86", StringComparison.OrdinalIgnoreCase) || arch.Equals("0", StringComparison.OrdinalIgnoreCase) ? "x86" : arch;

    private static string? ParseValue(string? text, string key)
    {
        if (string.IsNullOrWhiteSpace(text)) return null;
        var match = Regex.Match(text, @"(?im)^\s*" + Regex.Escape(key) + @"\s*=\s*[""']?([^""'\r\n]+)");
        return match.Success ? match.Groups[1].Value.Trim() : null;
    }

    private static string? FirstUsefulLine(string text) =>
        text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).Select(x => x.Trim()).FirstOrDefault(x => x.Length > 0 && !x.StartsWith("#"));

    private static string? ReadFirst(params string[] paths)
    {
        foreach (string path in paths) if (File.Exists(path)) return File.ReadAllText(path);
        return null;
    }

    private static string? FindRelative(string[] files, string root, params string[] candidates)
    {
        foreach (string candidate in candidates)
        {
            string full = Path.Combine(root, candidate.Replace('/', Path.DirectorySeparatorChar));
            string? found = files.FirstOrDefault(x => x.Equals(full, StringComparison.OrdinalIgnoreCase));
            if (found is not null) return candidate.Replace('\\', '/');
        }
        return null;
    }

    private static void CopyPreparedFile(string root, string relative, string target)
    {
        string source = Path.GetFullPath(Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar)));
        string prefix = Path.GetFullPath(root) + Path.DirectorySeparatorChar;
        if (!source.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || !File.Exists(source))
            throw new InvalidDataException("이미지 내부 부팅 파일 경로가 올바르지 않습니다: " + relative);
        CopyFileNormalized(source, target);
        if (new FileInfo(target).Length < 1024 * 1024) throw new InvalidDataException("추출된 Linux 부팅 파일 크기가 비정상적으로 작습니다: " + relative);
    }

    private static void PrepareWindowsBootFiles(string preparedRoot, string bootRoot, Action<string> report)
    {
        string target = Path.Combine(bootRoot, "windows");
        Directory.CreateDirectory(target);
        foreach (string relative in new[] { "bootmgr", "bootmgr.efi", "boot/BCD", "boot/boot.sdi", "efi/boot/bootx64.efi", "sources/boot.wim" })
        {
            string source = Path.Combine(preparedRoot, relative.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(source)) continue;
            string dest = Path.Combine(target, relative.Replace('/', Path.DirectorySeparatorChar));
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            CopyFileNormalized(source, dest);
            report("Windows 부팅 구성 파일 추출 · " + relative);
        }
    }
}
