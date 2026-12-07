#nullable enable
using System;
using System.IO;
using System.Linq;
using DiscUtils.Iso9660;

namespace EasyPXE;

internal static class IsoBootFiles
{
    public static void Prepare(string isoPath,string bootRoot,Action<string> report)
    {
        if(!File.Exists(isoPath))throw new FileNotFoundException("선택한 ISO 파일을 찾을 수 없습니다.",isoPath);
        string casper=Path.Combine(bootRoot,"casper");
        Directory.CreateDirectory(casper);
        string fullIsoPath=Path.GetFullPath(isoPath);
        var sourceInfo=new FileInfo(fullIsoPath);
        report("원본 ISO 직접 열기 · "+fullIsoPath+" · "+sourceInfo.Length.ToString("N0")+" bytes");
        using var source=new FileStream(fullIsoPath,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete);
        using var cd=new CDReader(source,true);
        report("ISO 파일시스템 분석 중 · Casper 디렉터리 검색");
        var files=cd.GetFiles(@"\casper");
        string? kernel=files.FirstOrDefault(x=>Path.GetFileName(x).Equals("vmlinuz",StringComparison.OrdinalIgnoreCase));
        string? initrd=files.FirstOrDefault(x=>Path.GetFileName(x).StartsWith("initrd",StringComparison.OrdinalIgnoreCase));
        if(kernel is null)throw new InvalidDataException("ISO 안에서 casper/vmlinuz 커널을 찾지 못했습니다. Ubuntu/Casper 기반 Linux 라이브 ISO인지 확인해 주세요.");
        if(initrd is null)throw new InvalidDataException("ISO 안에서 casper/initrd 초기 RAM 디스크를 찾지 못했습니다.");
        CopyFromIso(cd,kernel,Path.Combine(casper,"vmlinuz"),report,"Linux 커널");
        CopyFromIso(cd,initrd,Path.Combine(casper,"initrd"),report,"초기 RAM 디스크");
        var k=new FileInfo(Path.Combine(casper,"vmlinuz"));var i=new FileInfo(Path.Combine(casper,"initrd"));
        if(k.Length<1024*1024||i.Length<1024*1024)throw new InvalidDataException("추출된 커널 또는 initrd 파일 크기가 비정상적으로 작습니다.");
        report("부팅 이미지 원본 위치 · "+fullIsoPath);
        report("부트 파일 저장 위치 · "+Path.GetFullPath(casper));
        report($"부트 파일 준비 완료 · 커널 {k.Length:N0} bytes · initrd {i.Length:N0} bytes · 원본 ISO는 이동/복사하지 않음");
    }

    private static void CopyFromIso(CDReader cd,string isoPath,string output,Action<string> report,string label)
    {
        report("ISO에서 "+label+" 추출 중");
        using var input=cd.OpenFile(isoPath,FileMode.Open);
        using var target=new FileStream(output,FileMode.Create,FileAccess.Write,FileShare.None);
        input.CopyTo(target);
        target.Flush(true);
        report(label+" 추출 완료 · "+new FileInfo(output).Length.ToString("N0")+" bytes");
    }
}