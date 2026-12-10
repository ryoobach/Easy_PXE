#nullable enable
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace EasyPXE;

internal sealed class PxeHost : IDisposable
{
    private readonly string root, iso, imageRoot;
    private readonly ImageAnalysisResult analysis;
    private readonly ImageCatalog? catalog;
    private readonly IPAddress serverIp, mask;
    private readonly HashSet<string> allowedMacs;
    private readonly CancellationTokenSource stop = new();
    private UdpClient? dhcp, tftp;
    private HttpListener? http;
    private Process? nfsServer;
    private long nfsReadOperations,nfsGetAttrOperations,nfsAccessOperations,nfsOtherOperations;
    private long squashfsReadOperations,squashfsGetAttrOperations,lastNfsSummaryTick;
    private string lastNfsPath="";
    public event Action<string>? Activity;
    public event Action<long,long>? TransferProgress;

    public PxeHost(string bootRoot, string image, string preparedImageRoot, ImageAnalysisResult imageAnalysis, IPAddress address, IPAddress subnetMask, IEnumerable<string>? allowedMacAddresses = null)
    {
        root=bootRoot; iso=image; imageRoot=preparedImageRoot; analysis=imageAnalysis; serverIp=address; mask=subnetMask;
        allowedMacs=new HashSet<string>(allowedMacAddresses??Array.Empty<string>(),StringComparer.OrdinalIgnoreCase);
    }

    public PxeHost(string bootRoot, ImageCatalog imageCatalog, IPAddress address, IPAddress subnetMask, IEnumerable<string>? allowedMacAddresses = null)
    {
        root=bootRoot; catalog=imageCatalog; imageRoot=imageCatalog.Root; iso="";
        analysis=new ImageAnalysisResult("Easy PXE","2.06","x64","",null,null,null,imageCatalog.Root,"multiboot");
        serverIp=address; mask=subnetMask;
        allowedMacs=new HashSet<string>(allowedMacAddresses??Array.Empty<string>(),StringComparer.OrdinalIgnoreCase);
    }

    public async Task StartAsync()
    {
        Directory.CreateDirectory(root);
        dhcp = new UdpClient(new IPEndPoint(IPAddress.Any,67)) { EnableBroadcast=true };
        Activity?.Invoke("DHCP 수신 소켓 바인딩 확인 · "+dhcp.Client.LocalEndPoint+" · 브로드캐스트 허용="+dhcp.EnableBroadcast);
        tftp = new UdpClient(new IPEndPoint(IPAddress.Any,69));
        http = new HttpListener();
        http.Prefixes.Add("http://+:8080/");
        http.Start();
        Activity?.Invoke("DHCP UDP 67 시작 · 클라이언트 주소 할당 대기 · 0.0.0.0:67 전체 IPv4 인터페이스 수신");
        Activity?.Invoke("TFTP UDP 69 시작 · BIOS/UEFI 부트 파일 대기");
        Activity?.Invoke("HTTP TCP 8080 시작 · 커널/initrd 및 요청된 추출 파일 제공 대기");
        if(catalog is not null)
        {
            Activity?.Invoke("Easy PXE 2.0 멀티부팅 카탈로그 · "+catalog.Entries.Count+"개 이미지");
            foreach(var entry in catalog.Entries)
                Activity?.Invoke("카탈로그 항목 · "+entry.Kind+" · "+entry.RelativePath+" · "+entry.Length.ToString("N0")+" bytes · ID="+entry.Id);
            Activity?.Invoke("원본 ISO 직접 제공 · HTTP Range 지원 · ISO 전체 압축 해제 없음");
        }
        else
        {
            Activity?.Invoke("선택한 원본 이미지 · "+Path.GetFullPath(iso)+" · "+new FileInfo(iso).Length.ToString("N0")+" bytes · 원본 ISO 전체는 HTTP로 제공하지 않음");
            Activity?.Invoke("서버 추출 이미지 루트 · "+Path.GetFullPath(imageRoot));
        }
        Activity?.Invoke("TFTP/커널 캐시 경로 · "+Path.GetFullPath(root));
        if(catalog is null && analysis.IsLinuxLive)
        {
            string nfsPath=Path.Combine(AppContext.BaseDirectory,"BootFiles","WinNFSd.exe");
            if(!File.Exists(nfsPath))throw new FileNotFoundException("Linux 네트워크 파일시스템 서버가 패키지에 없습니다.",nfsPath);
            Activity?.Invoke("NFS 바인딩 대상 IP · "+serverIp);
            LogNfsBindPreflight();
            // WinNFSd runs an interactive stdin command loop after starting its RPC services.
            // If stdin is left unattached, fgets() receives EOF and the server exits immediately.
            var psi=new ProcessStartInfo(nfsPath)
            {
                UseShellExecute=false,CreateNoWindow=true,WorkingDirectory=AppContext.BaseDirectory,
                RedirectStandardInput=true,RedirectStandardOutput=true,RedirectStandardError=true
            };
            psi.ArgumentList.Add("-addr");psi.ArgumentList.Add(serverIp.ToString());psi.ArgumentList.Add("-log");psi.ArgumentList.Add("on");
            psi.ArgumentList.Add(imageRoot);psi.ArgumentList.Add("/images");
            nfsServer=new Process { StartInfo=psi, EnableRaisingEvents=true };
            var nfsProcess=nfsServer;
            nfsProcess.Exited+=(_,_) =>
            {
                if(stop.IsCancellationRequested)return;
                try{Activity?.Invoke("NFS 서버 프로세스 비정상 종료 감지 · PID="+nfsProcess.Id+" · 종료 코드="+nfsProcess.ExitCode);}
                catch(Exception ex){Activity?.Invoke("NFS 서버 종료 상태 기록 실패 · "+ex.Message);}
            };
            nfsProcess.OutputDataReceived+=(_,e)=>
            {
                if(string.IsNullOrWhiteSpace(e.Data))return;
                if(TryAggregateNfsOperation(e.Data))return;
                Activity?.Invoke("WinNFSd · "+e.Data);
                if(e.Data.Contains("Portmap daemon starts failed",StringComparison.OrdinalIgnoreCase))
                {
                    LogNfsPortOwners();
                    LogNfsPortEnvironment();
                }
            };
            nfsProcess.ErrorDataReceived+=(_,e)=>{if(!string.IsNullOrWhiteSpace(e.Data))Activity?.Invoke("WinNFSd 오류 · "+e.Data);};
            if(!nfsProcess.Start())throw new InvalidOperationException("NFS 서버 프로세스를 시작하지 못했습니다.");
            // Keep StandardInput open for the lifetime of the server process.
            nfsProcess.BeginOutputReadLine();
            nfsProcess.BeginErrorReadLine();

            // Do not use a disposable stdout-signalled event here: redirected output
            // can arrive after StartAsync returns. Poll the process-owned RPC sockets.
            Interlocked.Exchange(ref lastNfsSummaryTick,Environment.TickCount64);
            bool listening=false;
            var startupTimer=Stopwatch.StartNew();
            while(startupTimer.Elapsed<TimeSpan.FromSeconds(15))
            {
                if(nfsProcess.HasExited)
                    throw new InvalidOperationException("NFS 서버가 시작 중 종료되었습니다. 종료 코드: "+nfsProcess.ExitCode);
                if(IsNfsProcessListening(nfsProcess.Id))
                {
                    listening=true;
                    break;
                }
                await Task.Delay(250);
            }
            if(!listening)
            {
                LogNfsProcessPorts(nfsServer.Id);
                if(nfsServer.HasExited)throw new InvalidOperationException("NFS 서버가 시작 직후 종료되었습니다. 종료 코드: "+nfsServer.ExitCode);
                throw new TimeoutException("NFS 서버 준비 시간 초과 · WinNFSd 프로세스는 실행 중이나 RPC 포트 111/2049/1058의 실제 수신 상태를 확인하지 못했습니다. PID="+nfsServer.Id);
            }
            if(nfsServer.HasExited)throw new InvalidOperationException("NFS 서버 준비 직후 종료되었습니다. 종료 코드: "+nfsServer.ExitCode);
            Activity?.Invoke("NFSv3 서버 준비 완료 · "+serverIp+":/images · NFS RPC 포트 실제 수신 확인 · ISO 추출 디렉터리 실시간 공유");
        }
        if(Directory.Exists(root))
        {
            foreach(string file in Directory.GetFiles(root,"*",SearchOption.TopDirectoryOnly))
                Activity?.Invoke("TFTP 준비 파일 · "+Path.GetFileName(file)+" · "+new FileInfo(file).Length.ToString("N0")+" bytes");
            string casperRoot=Path.Combine(root,"casper");
            if(Directory.Exists(casperRoot))
                foreach(string file in Directory.GetFiles(casperRoot,"*",SearchOption.TopDirectoryOnly))
                    Activity?.Invoke("Casper 준비 파일 · "+Path.GetFileName(file)+" · "+new FileInfo(file).Length.ToString("N0")+" bytes");
        }
        _ = DhcpLoop(stop.Token); _ = TftpLoop(stop.Token); _ = HttpLoop(stop.Token);
    }

    private bool TryAggregateNfsOperation(string line)
    {
        string operation=line.Contains("NFS READ",StringComparison.OrdinalIgnoreCase)?"READ":
            line.Contains("NFS GETATTR",StringComparison.OrdinalIgnoreCase)?"GETATTR":
            line.Contains("NFS ACCESS",StringComparison.OrdinalIgnoreCase)?"ACCESS":
            line.Contains("NFS ",StringComparison.OrdinalIgnoreCase)?"OTHER":"";
        if(operation.Length==0)return false;
        if(operation=="READ")Interlocked.Increment(ref nfsReadOperations);
        else if(operation=="GETATTR")Interlocked.Increment(ref nfsGetAttrOperations);
        else if(operation=="ACCESS")Interlocked.Increment(ref nfsAccessOperations);
        else Interlocked.Increment(ref nfsOtherOperations);

        if(line.Contains("filesystem.squashfs",StringComparison.OrdinalIgnoreCase))
        {
            if(operation=="READ")Interlocked.Increment(ref squashfsReadOperations);
            if(operation=="GETATTR")Interlocked.Increment(ref squashfsGetAttrOperations);
        }
        int marker=line.IndexOf("NFS ",StringComparison.OrdinalIgnoreCase);
        Interlocked.Exchange(ref lastNfsPath,marker>=0?line[(marker+4)..].Trim():line.Trim());

        long now=Environment.TickCount64;
        long previous=Interlocked.Read(ref lastNfsSummaryTick);
        if(now-previous>=5000 && Interlocked.CompareExchange(ref lastNfsSummaryTick,now,previous)==previous)
        {
            Activity?.Invoke("NFS 요청 집계 · READ="+Interlocked.Read(ref nfsReadOperations)+
                " · GETATTR="+Interlocked.Read(ref nfsGetAttrOperations)+
                " · ACCESS="+Interlocked.Read(ref nfsAccessOperations)+
                " · 기타="+Interlocked.Read(ref nfsOtherOperations)+
                " · filesystem.squashfs READ="+Interlocked.Read(ref squashfsReadOperations)+
                " GETATTR="+Interlocked.Read(ref squashfsGetAttrOperations)+
                " · 마지막 요청="+Volatile.Read(ref lastNfsPath));
        }
        return true;
    }

    private bool IsNfsProcessListening(int processId)
    {
        try
        {
            using var probe=new Process
            {
                StartInfo=new ProcessStartInfo("netstat.exe","-ano")
                {
                    UseShellExecute=false,CreateNoWindow=true,
                    RedirectStandardOutput=true,RedirectStandardError=true
                }
            };
            probe.Start();
            string output=probe.StandardOutput.ReadToEnd();
            if(!probe.WaitForExit(3000))return false;
            var found=new HashSet<string>(StringComparer.Ordinal);
            foreach(string line in output.Split(new[]{(char)13,(char)10},StringSplitOptions.RemoveEmptyEntries))
            {
                string[] columns=line.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
                if(columns.Length<4||!int.TryParse(columns[^1],out int pid)||pid!=processId)continue;
                string protocol=columns[0].ToUpperInvariant();
                if(protocol!="TCP"&&protocol!="UDP")continue;
                string local=columns[1];
                if(!local.StartsWith(serverIp.ToString()+":",StringComparison.OrdinalIgnoreCase)&&
                   !local.StartsWith("0.0.0.0:",StringComparison.OrdinalIgnoreCase)&&
                   !local.StartsWith("[::]:",StringComparison.OrdinalIgnoreCase))continue;
                int port=new[]{111,2049,1058}.FirstOrDefault(p=>local.EndsWith(":"+p,StringComparison.Ordinal));
                if(port==0)continue;
                if(protocol=="TCP"&&(columns.Length<5||!columns[^2].Equals("LISTENING",StringComparison.OrdinalIgnoreCase)))continue;
                found.Add(protocol+":"+port);
            }
            return new[]{"TCP:111","UDP:111","TCP:2049","UDP:2049","TCP:1058","UDP:1058"}.All(found.Contains);
        }
        catch(Exception ex)
        {
            Activity?.Invoke("NFS 프로세스 포트 확인 오류 · "+ex.GetType().Name+": "+ex.Message);
            return false;
        }
    }

    private void LogNfsProcessPorts(int processId)
    {
        try
        {
            using var probe=new Process
            {
                StartInfo=new ProcessStartInfo("netstat.exe","-ano")
                {
                    UseShellExecute=false,CreateNoWindow=true,
                    RedirectStandardOutput=true,RedirectStandardError=true
                }
            };
            probe.Start();
            string output=probe.StandardOutput.ReadToEnd();
            probe.WaitForExit(3000);
            foreach(string line in output.Split(new[]{(char)13,(char)10},StringSplitOptions.RemoveEmptyEntries))
            {
                string[] columns=line.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries);
                if(columns.Length>=4&&int.TryParse(columns[^1],out int pid)&&pid==processId)
                    Activity?.Invoke("WinNFSd 프로세스 포트 · "+line.Trim());
            }
            Activity?.Invoke("WinNFSd 프로세스 상태 · PID="+processId+" · 실제 RPC 포트 점검 실패");
        }
        catch(Exception ex){Activity?.Invoke("WinNFSd 포트 진단 실패 · "+ex.Message);}
    }

    private void LogNfsBindPreflight()
    {
        foreach (int port in new[] { 111, 2049, 1058 })
        {
            foreach (bool tcp in new[] { true, false })
            {
                try
                {
                    using var probe = new Socket(
                        AddressFamily.InterNetwork,
                        tcp ? SocketType.Stream : SocketType.Dgram,
                        tcp ? ProtocolType.Tcp : ProtocolType.Udp);
                    probe.Bind(new IPEndPoint(serverIp, port));
                    if (tcp) probe.Listen(1);
                    Activity?.Invoke("NFS 바인딩 사전 점검 · " + (tcp ? "TCP" : "UDP") + " " + port + " · " + serverIp + " · 성공");
                }
                catch (SocketException ex)
                {
                    Activity?.Invoke("NFS 바인딩 사전 점검 실패 · " + (tcp ? "TCP" : "UDP") + " " + port + " · " + serverIp +
                        " · SocketError=" + ex.SocketErrorCode + " · NativeError=" + ex.NativeErrorCode + " · " + ex.Message);
                }
                catch (Exception ex)
                {
                    Activity?.Invoke("NFS 바인딩 사전 점검 오류 · " + (tcp ? "TCP" : "UDP") + " " + port + " · " + ex.GetType().Name + ": " + ex.Message);
                }
            }
        }
    }

    private void LogNfsPortOwners()
    {
        try
        {
            using var probe = new Process
            {
                StartInfo = new ProcessStartInfo("netstat.exe", "-ano")
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true
                }
            };
            probe.Start();
            string output = probe.StandardOutput.ReadToEnd();
            probe.WaitForExit(3000);
            bool found = false;
            foreach (string line in output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] columns = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                if (columns.Length < 4 || !(columns[0].Equals("TCP", StringComparison.OrdinalIgnoreCase) || columns[0].Equals("UDP", StringComparison.OrdinalIgnoreCase)))
                    continue;
                string local = columns[1];
                int port = new[] { 111, 2049, 1058 }.FirstOrDefault(p => local.EndsWith(":" + p, StringComparison.Ordinal));
                if (port == 0 || !int.TryParse(columns[^1], out int pid) || pid == 0)
                    continue;
                found = true;
                string owner = "프로세스 정보 확인 불가";
                try
                {
                    using Process process = Process.GetProcessById(pid);
                    owner = process.ProcessName;
                    try
                    {
                        string? executable = process.MainModule?.FileName;
                        if (!string.IsNullOrWhiteSpace(executable)) owner += " · " + executable;
                    }
                    catch { }
                }
                catch { owner = "종료된 프로세스 또는 접근 불가"; }
                Activity?.Invoke("NFS 포트 사용 진단 · " + columns[0] + " " + local + " · PID " + pid + " · " + owner);
            }
            if (!found) Activity?.Invoke("NFS 포트 사용 진단 · netstat에서 111/2049/1058 포트 점유 프로세스를 찾지 못함");
        }
        catch (Exception ex)
        {
            Activity?.Invoke("NFS 포트 사용 진단 실패 · " + ex.Message);
        }
    }

    private void LogNfsPortEnvironment()
    {
        // netstat cannot show ports that Windows has reserved/excluded without a listening process.
        // HNS/Hyper-V/WinNAT can reserve ports invisibly, so capture both IPv4/IPv6 ranges
        // and the relevant service states when WinNFSd reports a Portmap startup failure.
        string[] commands =
        {
            "netsh interface ipv4 show addresses",
            "netsh interface ipv4 show excludedportrange protocol=tcp",
            "netsh interface ipv4 show excludedportrange protocol=udp",
            "netsh interface ipv6 show excludedportrange protocol=tcp",
            "netsh interface ipv6 show excludedportrange protocol=udp",
            "sc.exe query hns",
            "sc.exe query winnat",
            "sc.exe query vmcompute",
            "sc.exe query vmms"
        };
        foreach (string command in commands)
        {
            try
            {
                int split = command.IndexOf(' ');
                string executable = command.Substring(0, split);
                string arguments = command.Substring(split + 1);
                using var probe = new Process
                {
                    StartInfo = new ProcessStartInfo(executable, arguments)
                    {
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    }
                };
                probe.Start();
                string output = probe.StandardOutput.ReadToEnd();
                string error = probe.StandardError.ReadToEnd();
                probe.WaitForExit(5000);
                string details = string.Join(" | ", (output + " " + error)
                    .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
                    .Select(line => line.Trim()).Where(line => line.Length > 0));
                Activity?.Invoke("NFS 환경 진단 · " + command + " · " +
                    (details.Length == 0 ? "출력 없음" : details));
                if (command.Contains("excludedportrange", StringComparison.OrdinalIgnoreCase))
                {
                    foreach (string line in (output + " " + error).Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string[] columns = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
                        if (columns.Length >= 2 && int.TryParse(columns[0], out int first) &&
                            int.TryParse(columns[1], out int last))
                        {
                            foreach (int port in new[] { 111, 2049, 1058 })
                                if (port >= first && port <= last)
                                    Activity?.Invoke("NFS 포트 예약 감지 · " + command + " · " + port + "번 포트가 Windows 제외 범위 " + first + "-" + last + "에 포함됨");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Activity?.Invoke("NFS 환경 진단 실패 · " + command + " · " + ex.Message);
            }
        }
    }

    private async Task DhcpLoop(CancellationToken ct)
    {
        while(!ct.IsCancellationRequested)
        {
            UdpReceiveResult packet;
            try { packet=await dhcp!.ReceiveAsync(ct); } catch { break; }
            var req=packet.Buffer;
            string source=packet.RemoteEndPoint.ToString();
            if(req.Length<240)
            {
                Activity?.Invoke("DHCP 패킷 수신 · 길이 부족 · "+req.Length+" bytes · 출발지 "+source);
                continue;
            }
            string xid=BitConverter.ToString(req,4,4);
            string packetMac=req.Length>=34?BitConverter.ToString(req,28,6).Replace("-",":"):"MAC 미확인";
            Activity?.Invoke("DHCP UDP 패킷 수신 · "+req.Length+" bytes · 출발지 "+source+" · BOOTP op="+req[0]+" htype="+req[1]+" hlen="+req[2]+" · XID="+xid+" · MAC="+packetMac);
            if(allowedMacs.Count>0&&!allowedMacs.Contains(packetMac))
            {
                Activity?.Invoke("DHCP 요청 제외 · 허용 MAC 목록에 없음 · MAC="+packetMac+" · XID="+xid);
                continue;
            }
            if(req[0]!=1 || req[1]!=1 || req[2]<6)
            {
                Activity?.Invoke("DHCP 패킷 제외 · BOOTP 요청 형식 불일치 · XID="+xid);
                continue;
            }
            var options=ReadOptions(req);
            if(!options.TryGetValue(53,out var type) || type.Length==0)
            {
                Activity?.Invoke("DHCP 패킷 제외 · Option 53 메시지 유형 없음 · XID="+xid);
                continue;
            }
            string dhcpType=type[0] switch {1=>"DISCOVER",3=>"REQUEST",4=>"DECLINE",7=>"RELEASE",8=>"INFORM",_=>"UNKNOWN("+type[0]+")"};
            Activity?.Invoke("DHCP 메시지 해석 · "+dhcpType+" · XID="+xid+" · MAC="+packetMac);
            byte msg=type[0]==1?(byte)2:type[0]==3?(byte)5:(byte)0;
            if(msg==0)
            {
                Activity?.Invoke("DHCP 메시지 수신했으나 응답 미지원 · "+dhcpType+" · XID="+xid);
                continue;
            }
            var mac=BitConverter.ToString(req,28,6).Replace("-",":");
            bool hasArch=options.TryGetValue(93,out var a)&&a.Length>=2;
            int arch=hasArch?(a[0]<<8)|a[1]:0;
            string archName=arch switch
            {
                0=>"Legacy BIOS x86",
                6=>"UEFI IA32",
                7=>"UEFI EFI Byte Code",
                9=>"UEFI x64",
                11=>"UEFI ARM64",
                _=>"알 수 없는 아키텍처"
            };
            string vendor=options.TryGetValue(60,out var v)?Encoding.ASCII.GetString(v):"";
            string user=options.TryGetValue(77,out var u)?Encoding.ASCII.GetString(u):"";
            bool isIpxe=vendor.Contains("iPXE",StringComparison.OrdinalIgnoreCase)||user.Contains("iPXE",StringComparison.OrdinalIgnoreCase);
            string boot=isIpxe?"boot.ipxe":arch switch
            {
                0=>"undionly.kpxe",
                7 or 9=>"ipxe.efi",
                6=>"unsupported-uefi-ia32",
                11=>"unsupported-uefi-arm64",
                _=>"undionly.kpxe"
            };
            var offer=new byte[576]; offer[0]=2;offer[1]=1;offer[2]=6;
            Buffer.BlockCopy(req,4,offer,4,4);
            Buffer.BlockCopy(req,10,offer,10,6); // flags + ciaddr
            Buffer.BlockCopy(req,24,offer,24,4); // relay-agent address
            Buffer.BlockCopy(req,28,offer,28,16); // client hardware address
            var client=LeaseAddress();Buffer.BlockCopy(client.GetAddressBytes(),0,offer,16,4);
            Buffer.BlockCopy(serverIp.GetAddressBytes(),0,offer,20,4);
            // Populate legacy BOOTP fields as well as DHCP options for firmware compatibility.
            var serverName=Encoding.ASCII.GetBytes(serverIp.ToString());
            Buffer.BlockCopy(serverName,0,offer,44,Math.Min(serverName.Length,63));
            var bootName=Encoding.ASCII.GetBytes(boot);
            Buffer.BlockCopy(bootName,0,offer,108,Math.Min(bootName.Length,127));
            offer[236]=99;offer[237]=130;offer[238]=83;offer[239]=99;int p=240;
            Add(offer,ref p,53,new[]{msg});Add(offer,ref p,54,serverIp.GetAddressBytes());
            Add(offer,ref p,51,new byte[]{0,1,0x51,0x80});Add(offer,ref p,1,mask.GetAddressBytes());
            Add(offer,ref p,58,new byte[]{0,0,0,0xA8});Add(offer,ref p,59,new byte[]{0,0,1,0x2C});
            Add(offer,ref p,66,Encoding.ASCII.GetBytes(serverIp.ToString()));
            Add(offer,ref p,67,Encoding.ASCII.GetBytes(boot));offer[p]=255;
            try
            {
                await dhcp!.SendAsync(offer.AsMemory(0,p+1),new IPEndPoint(IPAddress.Broadcast,68),ct);
                Activity?.Invoke($"DHCP 응답 송신 · {(msg==2?"OFFER":"ACK")} · 목적지 255.255.255.255:68 · XID={xid} · MAC={mac} · 할당={client} · 부트파일={boot}");
                Activity?.Invoke($"PXE 요청 처리 · DHCP {dhcpType} · {mac} · {archName} · Option 93 {(hasArch?arch.ToString():"미전달")} · {client} · {boot}");
                if(!isIpxe&&(arch==6||arch==11))Activity?.Invoke("지원하지 않는 펌웨어 아키텍처 · 현재 패키지는 BIOS x86 및 UEFI x64 부트 파일만 포함합니다.");
                if(isIpxe)Activity?.Invoke("iPXE 클라이언트 확인 · 부팅 스크립트 boot.ipxe 지정");
            }
            catch(Exception ex){Activity?.Invoke("DHCP 응답 오류: "+ex.Message);}
        }
    }

    private IPAddress LeaseAddress()
    {
        var s=serverIp.GetAddressBytes();var m=mask.GetAddressBytes();
        for(int i=0;i<4;i++)s[i]=(byte)(s[i]&m[i]);
        int host=(s[3]&255)+100;
        if(host>250)host=Math.Max(2,(s[3]&255)+10);
        s[3]=(byte)host;
        return new IPAddress(s);
    }

    private static Dictionary<byte,byte[]> ReadOptions(byte[] b)
    {
        var d=new Dictionary<byte,byte[]>();int p=240;
        while(p<b.Length){byte code=b[p++];if(code==255)break;if(code==0)continue;if(p>=b.Length)break;int len=b[p++];if(p+len>b.Length)break;d[code]=b.AsSpan(p,len).ToArray();p+=len;}return d;
    }
    private static void Add(byte[] b,ref int p,byte code,byte[] value)
    {b[p++]=code;b[p++]=(byte)value.Length;Buffer.BlockCopy(value,0,b,p,value.Length);p+=value.Length;}

    private async Task TftpLoop(CancellationToken ct)
    {
        while(!ct.IsCancellationRequested)
        {
            UdpReceiveResult r;try{r=await tftp!.ReceiveAsync(ct);}catch{break;}
            var data=r.Buffer;
            if(data.Length<4||data[0]!=0||data[1]!=1)continue;
            try
            {
                int p=2;
                string ReadZ()
                {
                    int z=Array.IndexOf(data,(byte)0,p);
                    if(z<0)throw new InvalidDataException("잘못된 TFTP RRQ 문자열");
                    string value=Encoding.ASCII.GetString(data,p,z-p);p=z+1;return value;
                }
                string name=ReadZ();string mode=ReadZ();
                var options=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
                while(p<data.Length)
                {
                    string key=ReadZ();if(p>=data.Length)throw new InvalidDataException("잘못된 TFTP 옵션");
                    string value=ReadZ();options[key]=value;
                }
                if(!mode.Equals("octet",StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("지원하지 않는 TFTP 전송 모드: "+mode);
                // Some legacy BIOS PXE ROMs append a bare '?' or query suffix to RRQ filenames.
                // It is a URI query delimiter, not part of the TFTP file name.
                string normalizedName=name.Split('?', '#')[0];
                try{normalizedName=Uri.UnescapeDataString(normalizedName);}catch{}
                string safeName=Path.GetFileName(normalizedName.Replace('\\','/'));
                Activity?.Invoke("TFTP RRQ 수신 · 요청="+name+" · 정규화="+safeName+" · 모드="+mode+" · 클라이언트="+r.RemoteEndPoint+" · 옵션="+(options.Count==0?"없음":string.Join(", ",options.Select(x=>x.Key+"="+x.Value))));
                string path=ResolveTftpFile(normalizedName,safeName);
                if(path is null)
                {
                    Activity?.Invoke("TFTP 파일 없음 · 요청="+name+" · 검색 위치="+root+" · 요청 PC "+r.RemoteEndPoint.Address);
                    // Return a protocol-level file-not-found response instead of leaving PXE firmware waiting.
                    var message=Encoding.ASCII.GetBytes("File not found: "+safeName);
                    var error=new byte[message.Length+5];error[1]=5;error[3]=1;
                    Buffer.BlockCopy(message,0,error,4,message.Length);
                    error[^1]=0;
                    try{using var reply=new UdpClient(0);await reply.SendAsync(error,r.RemoteEndPoint,ct);}catch{}
                    continue;
                }
                var info=new FileInfo(path);
                if(name.Equals("boot.ipxe",StringComparison.OrdinalIgnoreCase))Activity?.Invoke("iPXE 스크립트 요청 · "+r.RemoteEndPoint.Address);
                Activity?.Invoke($"TFTP 요청 수신 · {safeName} · 파일 {info.Length:N0} bytes · {r.RemoteEndPoint.Address}");
                _=SendTftp(path,r.RemoteEndPoint,options,ct);
            }
            catch(Exception ex){Activity?.Invoke("TFTP 요청 해석 오류 · "+ex.Message);}
        }
    }

    private string? ResolveTftpFile(string requestedName,string safeName)
    {
        // Firmware may include a leading slash or directory prefix. Resolve only
        // within the configured boot root, matching file names case-insensitively.
        // Some UEFI firmware requests the standard removable-media filename
        // even though DHCP supplied ipxe.efi. Keep the x64 payload mapping explicit.
        string lookupName=safeName.Equals("BOOTX64.EFI",StringComparison.OrdinalIgnoreCase)?"ipxe.efi":safeName;
        string[] candidates =
        {
            Path.Combine(root,lookupName),
            Path.Combine(root,"casper",lookupName),
            Path.Combine(AppContext.BaseDirectory,"BootFiles",lookupName),
            Path.Combine(AppContext.BaseDirectory,"BootFiles","casper",lookupName)
        };
        foreach(string candidate in candidates)
            if(File.Exists(candidate))return Path.GetFullPath(candidate);
        try
        {
            if(Directory.Exists(root))
            {
                string? found=Directory.EnumerateFiles(root,"*",SearchOption.AllDirectories)
                    .FirstOrDefault(p=>Path.GetFileName(p).Equals(lookupName,StringComparison.OrdinalIgnoreCase));
                if(found is not null)return Path.GetFullPath(found);
            }
        }
        catch(Exception ex){Activity?.Invoke("TFTP 파일 검색 오류 · "+ex.Message);}
        return null;
    }

    private async Task SendTftp(string path,IPEndPoint peer,Dictionary<string,string> requested,CancellationToken ct)
    {
        try
        {
            using var client=new UdpClient(new IPEndPoint(serverIp,0));
            await using var file=File.OpenRead(path);
            Activity?.Invoke($"TFTP 세션 시작 · {Path.GetFileName(path)} · 클라이언트={peer} · 서버 TID={client.Client.LocalEndPoint} · 옵션={string.Join(", ",requested.Select(x=>x.Key+"="+x.Value))}");
            int blockSize=512;
            if(requested.TryGetValue("blksize",out var requestedBlock)&&int.TryParse(requestedBlock,out var parsedBlock))
                blockSize=Math.Clamp(parsedBlock,8,1468);
            int timeoutSeconds=3;
            if(requested.TryGetValue("timeout",out var requestedTimeout)&&int.TryParse(requestedTimeout,out var parsedTimeout))
                timeoutSeconds=Math.Clamp(parsedTimeout,1,5);
            // Some legacy PXE ROMs issue a standalone RRQ with only tsize=0
            // as a file-size probe, then issue a second RRQ for the actual transfer.
            // They may not send ACK(0) for this metadata-only OACK. Answer the probe
            // and close it without treating the missing ACK as a failed file transfer.
            if(requested.Count==1 && requested.TryGetValue("tsize",out var sizeProbe) && sizeProbe=="0")
            {
                using var sizeReply=new MemoryStream();
                var key=Encoding.ASCII.GetBytes("tsize");
                var value=Encoding.ASCII.GetBytes(file.Length.ToString());
                sizeReply.Write(key);sizeReply.WriteByte(0);sizeReply.Write(value);sizeReply.WriteByte(0);
                var body=sizeReply.ToArray();var response=new byte[body.Length+2];response[1]=6;
                Buffer.BlockCopy(body,0,response,2,body.Length);
                await client.SendAsync(response,peer,ct);
                Activity?.Invoke($"TFTP 파일 크기 조회 응답 · {Path.GetFileName(path)} · {file.Length:N0} bytes · 후속 RRQ 대기");
                return;
            }
            bool negotiated=requested.ContainsKey("blksize")||requested.ContainsKey("tsize")||requested.ContainsKey("timeout");
            if(negotiated)
            {
                using var ms=new MemoryStream();
                void AddOption(string key,string value)
                {
                    var k=Encoding.ASCII.GetBytes(key);var v=Encoding.ASCII.GetBytes(value);
                    ms.Write(k);ms.WriteByte(0);ms.Write(v);ms.WriteByte(0);
                }
                if(requested.ContainsKey("blksize"))AddOption("blksize",blockSize.ToString());
                if(requested.ContainsKey("timeout"))AddOption("timeout",timeoutSeconds.ToString());
                if(requested.ContainsKey("tsize"))AddOption("tsize",file.Length.ToString());
                var body=ms.ToArray();var oack=new byte[body.Length+2];oack[1]=6;Buffer.BlockCopy(body,0,oack,2,body.Length);
                bool gotAck=false;
                for(int retry=0;retry<5&&!gotAck;retry++)
                {
                    await client.SendAsync(oack,peer,ct);
                    Activity?.Invoke($"TFTP OACK 송신 · {Path.GetFileName(path)} · 서버 TID={client.Client.LocalEndPoint} · 대상={peer} · 재시도={retry+1}");
                    try
                    {
                        var ack=await client.ReceiveAsync(ct).AsTask().WaitAsync(TimeSpan.FromSeconds(timeoutSeconds),ct);
                        Activity?.Invoke($"TFTP 옵션 응답 수신 · {Path.GetFileName(path)} · 출발지={ack.RemoteEndPoint} · 길이={ack.Buffer.Length} · 데이터={Convert.ToHexString(ack.Buffer)}");
                        gotAck=ack.RemoteEndPoint.Equals(peer)&&ack.Buffer.Length>=4&&ack.Buffer[0]==0&&ack.Buffer[1]==4&&ack.Buffer[2]==0&&ack.Buffer[3]==0;
                    }
                    catch(TimeoutException){Activity?.Invoke($"TFTP 옵션 응답 대기 · {Path.GetFileName(path)} · 재시도 {retry+1}/5");}
                }
                if(!gotAck)throw new IOException("TFTP 옵션 확인(ACK 0) 시간 초과");
            }
            Activity?.Invoke($"TFTP 전송 시작 · {Path.GetFileName(path)} · {file.Length:N0} bytes · 블록 {blockSize} bytes");
            ushort block=1;long sent=0;bool finished=false;var buffer=new byte[blockSize];
            while(!ct.IsCancellationRequested&&!finished)
            {
                int n=await file.ReadAsync(buffer.AsMemory(0,blockSize),ct);
                var packet=new byte[n+4];packet[1]=3;packet[2]=(byte)(block>>8);packet[3]=(byte)block;
                Buffer.BlockCopy(buffer,0,packet,4,n);
                bool acked=false;
                for(int retry=0;retry<5&&!acked;retry++)
                {
                    await client.SendAsync(packet,peer,ct);
                    try
                    {
                        var ack=await client.ReceiveAsync(ct).AsTask().WaitAsync(TimeSpan.FromSeconds(timeoutSeconds),ct);
                        acked=ack.RemoteEndPoint.Equals(peer)&&ack.Buffer.Length>=4&&ack.Buffer[0]==0&&ack.Buffer[1]==4&&ack.Buffer[2]==packet[2]&&ack.Buffer[3]==packet[3];
                    }
                    catch(TimeoutException){Activity?.Invoke($"TFTP ACK 대기 · {Path.GetFileName(path)} · 블록 {block} · 재시도 {retry+1}/5");}
                }
                if(!acked)throw new IOException("TFTP ACK 시간 초과 · 블록 "+block);
                sent+=n;TransferProgress?.Invoke(sent,file.Length);
                if(n<blockSize)finished=true;else block++;
            }
            Activity?.Invoke($"TFTP 전송 완료 · {Path.GetFileName(path)} · {sent:N0}/{file.Length:N0} bytes");
        }
        catch(OperationCanceledException){}catch(Exception ex){Activity?.Invoke("TFTP 전송 오류 · "+Path.GetFileName(path)+" · "+ex.Message);}
    }

    private async Task HttpLoop(CancellationToken ct)
    {
        while(!ct.IsCancellationRequested)
        {
            HttpListenerContext c;try{c=await http!.GetContextAsync().WaitAsync(ct);}catch{break;}
            _=HandleHttp(c,ct);
        }
    }

    private async Task HandleHttp(HttpListenerContext c,CancellationToken ct)
    {
        try
        {
            string path=c.Request.Url?.AbsolutePath??"/";
            if(path=="/boot.ipxe")
            {
                Activity?.Invoke("iPXE HTTP 스크립트 요청 · "+c.Request.HttpMethod+" · "+c.Request.RemoteEndPoint?.Address+" · User-Agent="+(c.Request.UserAgent??"없음"));
                if(catalog is not null)
                {
                    string menu=catalog.BuildIpxeMenu(serverIp.ToString());
                    byte[] menuBytes=Encoding.UTF8.GetBytes(menu);
                    c.Response.ContentType="text/plain; charset=utf-8";
                    c.Response.ContentLength64=menuBytes.Length;
                    if(c.Request.HttpMethod!="HEAD")await c.Response.OutputStream.WriteAsync(menuBytes,ct);
                    Activity?.Invoke("Easy PXE 동적 멀티부팅 메뉴 전달 완료 · "+menuBytes.Length+" bytes · HTTP "+c.Response.StatusCode+" · ISO "+catalog.Entries.Count(x=>x.IsIso)+"개 · WIM "+catalog.Entries.Count(x=>x.IsWim)+"개");
                    return;
                }
                string script;
                if(analysis.IsWindowsPe)
                    script=$"#!ipxe\necho Easy PXE - Windows PE via wimboot\ndhcp\nkernel http://{serverIp}:8080/windows/wimboot\ninitrd http://{serverIp}:8080/image/boot/BCD BCD\ninitrd http://{serverIp}:8080/image/boot/boot.sdi boot.sdi\ninitrd http://{serverIp}:8080/image/sources/boot.wim boot.wim\nboot\n";
                else
                {
                    string kernelArgs=BuildNetworkKernelArguments();
                    script=$"#!ipxe\necho Easy PXE - Linux NFS network boot\ndhcp\necho Loading Linux kernel...\nkernel http://{serverIp}:8080/casper/vmlinuz {kernelArgs}\necho Loading initrd...\ninitrd http://{serverIp}:8080/casper/initrd\necho Starting live system...\nboot\n";
                }
                var bytes=Encoding.UTF8.GetBytes(script);c.Response.ContentType="text/plain";c.Response.ContentLength64=bytes.Length;
                if(c.Request.HttpMethod!="HEAD")await c.Response.OutputStream.WriteAsync(bytes,ct);
                return;
            }
            if(catalog is not null && path.StartsWith("/iso/",StringComparison.OrdinalIgnoreCase))
            {
                string id=path.Substring("/iso/".Length);
                if(!catalog.TryGet(id,out var entry)||entry is null||!entry.IsIso)
                {
                    c.Response.StatusCode=404;
                    Activity?.Invoke("카탈로그 ISO ID 없음 · "+id);
                    return;
                }
                string? isoPath=catalog.Resolve(id);
                if(isoPath is null){c.Response.StatusCode=404;Activity?.Invoke("원본 ISO를 찾을 수 없음 · "+entry.RelativePath);return;}
                Activity?.Invoke("클라이언트 ISO 접근 · "+entry.RelativePath+" · "+c.Request.RemoteEndPoint?.Address);
                await ServeFile(c,isoPath,ct);
                return;
            }
            string? file=path switch
            {
                "/casper/vmlinuz"=>Path.Combine(root,"casper","vmlinuz"),
                "/casper/initrd"=>Path.Combine(root,"casper","initrd"),
                "/windows/wimboot"=>Path.Combine(root,"wimboot"),
                _=>ResolveImagePath(path)
            };
            if(file is null||!File.Exists(file)){c.Response.StatusCode=404;Activity?.Invoke("HTTP 파일 없음 · "+path);return;}
            await ServeFile(c,file,ct);
        }
        catch(Exception ex)
        {
            Activity?.Invoke("HTTP 요청 처리 실패 · "+(c.Request.RemoteEndPoint?.Address.ToString()??"알 수 없는 클라이언트")+" · "+(c.Request.Url?.AbsolutePath??"/")+" · "+ex.GetType().Name+": "+ex.Message);
            try{c.Response.StatusCode=500;}catch{}
        }
        finally{try{c.Response.Close();}catch{}}
    }

    private string BuildNetworkKernelArguments()
    {
        string bootMode=analysis.BootFamily=="live"?"boot=live":"boot=casper";
        string special=analysis.OsName.Contains("Bodhi",StringComparison.OrdinalIgnoreCase)?" nomodeset":"";
        string nfsRoot=serverIp+":/images";
        Activity?.Invoke("Linux NFS 네트워크 부팅 · "+analysis.DisplayName+" · "+bootMode+" · netboot=nfs · nfsroot="+nfsRoot+" · NFSv3");
        return "ip=dhcp "+bootMode+" netboot=nfs nfsroot="+nfsRoot+" nfsopts=vers=3,tcp"+special+" ---";
    }

    private string? ResolveImagePath(string requestPath)
    {
        const string prefix="/image/";
        if(!requestPath.StartsWith(prefix,StringComparison.OrdinalIgnoreCase))return null;
        try
        {
            string relative=Uri.UnescapeDataString(requestPath.Substring(prefix.Length)).Replace('/',Path.DirectorySeparatorChar);
            if(string.IsNullOrWhiteSpace(relative))return null;
            string full=Path.GetFullPath(Path.Combine(imageRoot,relative));
            string rootPrefix=Path.GetFullPath(imageRoot).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar;
            if(!full.StartsWith(rootPrefix,StringComparison.OrdinalIgnoreCase))return null;
            return full;
        }
        catch{return null;}
    }

    private async Task ServeFile(HttpListenerContext c,string path,CancellationToken ct)
    {
        var info=new FileInfo(path);long start=0,length=info.Length;int code=200;
        string? range=c.Request.Headers["Range"];
        if(!string.IsNullOrWhiteSpace(range)&&range.StartsWith("bytes=",StringComparison.OrdinalIgnoreCase))
        {
            var parts=range[6..].Split('-',2);
            bool valid=false;
            if(parts.Length==2)
            {
                if(parts[0].Length==0&&long.TryParse(parts[1],out var suffix)&&suffix>0)
                {
                    length=Math.Min(suffix,info.Length);start=info.Length-length;valid=true;
                }
                else if(long.TryParse(parts[0],out var s)&&s>=0&&s<info.Length)
                {
                    start=s;
                    if(parts[1].Length==0)length=info.Length-start;
                    else if(long.TryParse(parts[1],out var e)&&e>=s)length=Math.Min(info.Length-start,e-s+1);
                    else length=-1;
                    valid=length>0;
                }
            }
            if(!valid)
            {
                c.Response.StatusCode=416;
                c.Response.AddHeader("Content-Range","bytes */"+info.Length);
                Activity?.Invoke("HTTP 범위 요청 오류 · "+c.Request.RemoteEndPoint?.Address+" · "+range+" · 전체 "+info.Length.ToString("N0")+" bytes");
                return;
            }
            code=206;
        }
        string client=c.Request.RemoteEndPoint?.Address.ToString()??"알 수 없는 클라이언트";
        bool isIso=path.EndsWith(".iso",StringComparison.OrdinalIgnoreCase);
        bool isHead=c.Request.HttpMethod=="HEAD";
        // Casper's initramfs wget clients can be sensitive to very large fixed
        // Content-Length responses. Use HTTP/1.1 chunked framing for a full ISO
        // transfer; keep byte ranges length-delimited for clients that request them.
        bool chunkedIso=isIso&&code==200&&!isHead;
        c.Response.StatusCode=code;
        c.Response.ContentType="application/octet-stream";
        c.Response.KeepAlive=false;
        c.Response.SendChunked=chunkedIso;
        if(!chunkedIso)c.Response.ContentLength64=length;
        c.Response.AddHeader("Accept-Ranges","bytes");
        c.Response.AddHeader("Last-Modified",info.LastWriteTimeUtc.ToString("R"));
        if(code==206)c.Response.AddHeader("Content-Range",$"bytes {start}-{start+length-1}/{info.Length}");
        if(isHead)
        {
            Activity?.Invoke("HTTP 파일 정보 요청 · "+Path.GetFileName(path)+" · 클라이언트 "+client+" · 전체 "+info.Length.ToString("N0")+" bytes");
            return;
        }
        string transferMode=chunkedIso?"HTTP/1.1 Chunked":"Content-Length";
        Activity?.Invoke((isIso?"ISO":"HTTP 부트 파일")+" 전송 시작 · "+Path.GetFileName(path)+" · 클라이언트 "+client+" · 전송 대상 "+length.ToString("N0")+" / 파일 전체 "+info.Length.ToString("N0")+" bytes · 시작 위치 "+start.ToString("N0")+" · HTTP "+code+" · "+transferMode+" · User-Agent "+(c.Request.UserAgent??"없음"));
        int bufferSize=chunkedIso?256*1024:1024*1024;
        await using var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read,bufferSize,FileOptions.Asynchronous|FileOptions.SequentialScan);
        f.Position=start;var buffer=new byte[bufferSize];long sent=0;int n;int lastLoggedPercent=-1;
        long started=Environment.TickCount64;
        try
        {
            while(sent<length&&(n=await f.ReadAsync(buffer.AsMemory(0,(int)Math.Min(buffer.Length,length-sent)),ct))>0)
            {
                await c.Response.OutputStream.WriteAsync(buffer.AsMemory(0,n),ct);
                sent+=n;
                TransferProgress?.Invoke(sent,length);
                int pct=length<=0?100:(int)(sent*100/length);
                if(pct==100||pct>=lastLoggedPercent+5)
                {
                    lastLoggedPercent=pct;
                    Activity?.Invoke("HTTP 전송 진행 · "+Path.GetFileName(path)+" · 클라이언트 "+client+" · "+sent.ToString("N0")+" / "+length.ToString("N0")+" bytes · "+pct+"% · 파일 전체 "+info.Length.ToString("N0")+" bytes");
                }
            }
            if(sent==length)
            {
                await c.Response.OutputStream.FlushAsync(ct);
                double seconds=Math.Max(0.001,(Environment.TickCount64-started)/1000.0);
                double mbps=sent/seconds/1024/1024;
                Activity?.Invoke("HTTP 전송 완료 · "+Path.GetFileName(path)+" · 클라이언트 "+client+" · "+sent.ToString("N0")+" / "+length.ToString("N0")+" bytes · 100% · "+transferMode+" · 평균 "+mbps.ToString("N1")+" MiB/s");
            }
            else
                Activity?.Invoke("HTTP 전송 중단 · "+Path.GetFileName(path)+" · 클라이언트 "+client+" · "+sent.ToString("N0")+" / "+length.ToString("N0")+" bytes · "+(length<=0?0:(int)(sent*100/length))+"%");
        }
        catch(Exception ex)
        {
            int pct=length<=0?0:(int)(sent*100/length);
            double seconds=Math.Max(0.001,(Environment.TickCount64-started)/1000.0);
            double mbps=sent/seconds/1024/1024;
            Activity?.Invoke("HTTP 클라이언트 연결 종료/전송 실패 · "+Path.GetFileName(path)+" · 클라이언트 "+client+" · "+sent.ToString("N0")+" / "+length.ToString("N0")+" bytes · "+pct+"% · 파일 전체 "+info.Length.ToString("N0")+" bytes · Range "+(range??"없음")+" · "+transferMode+" · 경과 "+seconds.ToString("N1")+"초 · 평균 "+mbps.ToString("N1")+" MiB/s · "+ex.GetType().Name+": "+ex.Message);
        }
    }

    public void Dispose()
    {
        stop.Cancel();try{dhcp?.Close();tftp?.Close();http?.Close();}catch{}
        try{if(nfsServer is { HasExited:false })nfsServer.Kill(true);}catch{}nfsServer?.Dispose();stop.Dispose();
    }
}