#nullable enable
using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace EasyPXE;

internal sealed class PxeHost : IDisposable
{
    private readonly string root, iso;
    private readonly IPAddress serverIp, mask;
    private readonly CancellationTokenSource stop = new();
    private UdpClient? dhcp, tftp;
    private HttpListener? http;
    public event Action<string>? Activity;
    public event Action<long,long>? TransferProgress;

    public PxeHost(string bootRoot, string image, IPAddress address, IPAddress subnetMask)
    { root=bootRoot; iso=image; serverIp=address; mask=subnetMask; }

    public void Start()
    {
        Directory.CreateDirectory(root);
        dhcp = new UdpClient(new IPEndPoint(IPAddress.Any,67)) { EnableBroadcast=true };
        tftp = new UdpClient(new IPEndPoint(IPAddress.Any,69));
        http = new HttpListener();
        http.Prefixes.Add("http://+:8080/");
        http.Start();
        Activity?.Invoke("DHCP(UDP 67), TFTP(UDP 69), HTTP(TCP 8080) 대기 시작");
        _ = DhcpLoop(stop.Token); _ = TftpLoop(stop.Token); _ = HttpLoop(stop.Token);
    }

    private async Task DhcpLoop(CancellationToken ct)
    {
        while(!ct.IsCancellationRequested)
        {
            UdpReceiveResult packet;
            try { packet=await dhcp!.ReceiveAsync(ct); } catch { break; }
            var req=packet.Buffer;
            if(req.Length<240 || req[0]!=1 || req[1]!=1 || req[2]<6) continue;
            var options=ReadOptions(req);
            if(!options.TryGetValue(53,out var type) || type.Length==0) continue;
            byte msg=type[0]==1?(byte)2:type[0]==3?(byte)5:(byte)0;
            if(msg==0) continue;
            var mac=BitConverter.ToString(req,28,6).Replace("-",":");
            int arch=options.TryGetValue(93,out var a)&&a.Length>=2?(a[0]<<8)|a[1]:0;
            bool isIpxe=options.TryGetValue(77,out var u)&&Encoding.ASCII.GetString(u).Contains("iPXE",StringComparison.OrdinalIgnoreCase);
            string boot=isIpxe?"boot.ipxe":(arch==7||arch==9?"ipxe.efi":"undionly.kpxe");
            var offer=new byte[300]; offer[0]=2;offer[1]=1;offer[2]=6;
            Buffer.BlockCopy(req,4,offer,4,4);Buffer.BlockCopy(req,10,offer,10,6);Buffer.BlockCopy(req,28,offer,28,16);
            var client=LeaseAddress();Buffer.BlockCopy(client.GetAddressBytes(),0,offer,16,4);Buffer.BlockCopy(serverIp.GetAddressBytes(),0,offer,20,4);
            offer[236]=99;offer[237]=130;offer[238]=83;offer[239]=99;int p=240;
            Add(offer,ref p,53,new[]{msg});Add(offer,ref p,54,serverIp.GetAddressBytes());
            Add(offer,ref p,51,new byte[]{0,1,0x51,0x80});Add(offer,ref p,1,mask.GetAddressBytes());
            Add(offer,ref p,3,serverIp.GetAddressBytes());Add(offer,ref p,66,Encoding.ASCII.GetBytes(serverIp.ToString()));
            Add(offer,ref p,67,Encoding.ASCII.GetBytes(boot));offer[p]=255;
            try { await dhcp!.SendAsync(offer.AsMemory(0,p+1),new IPEndPoint(IPAddress.Broadcast,68),ct); Activity?.Invoke($"PXE 요청 수신 · {mac} · {(arch==7||arch==9?"UEFI":"BIOS")} · {boot} 응답"); } catch(Exception ex){Activity?.Invoke("DHCP 응답 오류: "+ex.Message);}
        }
    }

    private IPAddress LeaseAddress()
    {
        var s=serverIp.GetAddressBytes();var m=mask.GetAddressBytes();
        for(int i=0;i<4;i++)s[i]=(byte)((s[i]&m[i])|(~m[i]&255));
        s[3]=(byte)Math.Max(2,Math.Min(250,s[3]-1));return new IPAddress(s);
    }
    private static System.Collections.Generic.Dictionary<byte,byte[]> ReadOptions(byte[] b)
    {
        var d=new System.Collections.Generic.Dictionary<byte,byte[]>();int p=240;
        while(p<b.Length){byte code=b[p++];if(code==255)break;if(code==0)continue;if(p>=b.Length)break;int len=b[p++];if(p+len>b.Length)break;d[code]=b.AsSpan(p,len).ToArray();p+=len;}return d;
    }
    private static void Add(byte[] b,ref int p,byte code,byte[] value)
    {b[p++]=code;b[p++]=(byte)value.Length;Buffer.BlockCopy(value,0,b,p,value.Length);p+=value.Length;}

    private async Task TftpLoop(CancellationToken ct)
    {
        while(!ct.IsCancellationRequested)
        {
            UdpReceiveResult r;try{r=await tftp!.ReceiveAsync(ct);}catch{break;}
            var data=r.Buffer;if(data.Length<4||data[1]!=1)continue;
            int end=Array.IndexOf(data,(byte)0,2);if(end<0)continue;
            var name=Encoding.ASCII.GetString(data,2,end-2);var path=Path.Combine(root,Path.GetFileName(name));
            if(!File.Exists(path)){Activity?.Invoke("TFTP 파일 없음: "+name);continue;}
            Activity?.Invoke($"TFTP 전송 시작 · {name} · {r.RemoteEndPoint.Address}");
            _=SendTftp(path,r.RemoteEndPoint,ct);
        }
    }
    private async Task SendTftp(string path,IPEndPoint peer,CancellationToken ct)
    {
        try
        {
            using var client=new UdpClient(0);await using var file=File.OpenRead(path);ushort block=1;var buffer=new byte[512];long sent=0;
            while(!ct.IsCancellationRequested)
            {
                int n=await file.ReadAsync(buffer.AsMemory(0,512),ct);var packet=new byte[n+4];packet[1]=3;packet[2]=(byte)(block>>8);packet[3]=(byte)block;
                Buffer.BlockCopy(buffer,0,packet,4,n);await client.SendAsync(packet,peer,ct);
                var ack=await client.ReceiveAsync(ct);if(ack.Buffer.Length<4||ack.Buffer[1]!=4||ack.Buffer[2]!=packet[2]||ack.Buffer[3]!=packet[3])throw new IOException("TFTP ACK 불일치");
                sent+=n;TransferProgress?.Invoke(sent,file.Length);
                if(n<512)break;block++;
            }
            Activity?.Invoke("TFTP 전송 완료 · "+Path.GetFileName(path));
        }
        catch(OperationCanceledException){}catch(Exception ex){Activity?.Invoke("TFTP 전송 오류: "+ex.Message);}
    }

    private async Task HttpLoop(CancellationToken ct)
    {
        while(!ct.IsCancellationRequested)
        {
            HttpListenerContext c;try{c=await http!.GetContextAsync().WaitAsync(ct);}catch{break;}
            try
            {
                if(c.Request.Url?.AbsolutePath=="/boot.ipxe")
                {
                    Activity?.Invoke("iPXE 스크립트 요청 · "+c.Request.RemoteEndPoint?.Address);
                    var bytes=Encoding.UTF8.GetBytes($"#!ipxe\\nsanboot --no-describe http://{serverIp}:8080/boot.iso || shell\\n");
                    c.Response.ContentLength64=bytes.Length;await c.Response.OutputStream.WriteAsync(bytes,ct);
                }
                else if(c.Request.Url?.AbsolutePath=="/boot.iso")
                {
                    var total=new FileInfo(iso).Length;Activity?.Invoke($"ISO 전송 시작 · {Path.GetFileName(iso)} · {total:N0} bytes");
                    c.Response.ContentType="application/octet-stream";c.Response.ContentLength64=total;
                    await using var f=File.OpenRead(iso);var buffer=new byte[1024*1024];long sent=0;int n;
                    while((n=await f.ReadAsync(buffer.AsMemory(0,buffer.Length),ct))>0)
                    {await c.Response.OutputStream.WriteAsync(buffer.AsMemory(0,n),ct);sent+=n;TransferProgress?.Invoke(sent,total);}
                    Activity?.Invoke("ISO 전송 완료 · "+Path.GetFileName(iso));
                }
                else c.Response.StatusCode=404;
            }
            catch(Exception ex){Activity?.Invoke("HTTP 전송 오류: "+ex.Message);try{c.Response.StatusCode=500;}catch{}}
            finally{try{c.Response.Close();}catch{}}
        }
    }
    public void Dispose()
    {
        stop.Cancel();try{dhcp?.Close();tftp?.Close();http?.Close();}catch{}stop.Dispose();
    }
}