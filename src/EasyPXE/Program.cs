#nullable enable
using System;
using System.Drawing;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Windows.Forms;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;
using System.Threading;

namespace EasyPXE;

internal static class Program
{
    [STAThread] private static void Main(){ApplicationConfiguration.Initialize();Application.Run(new MainForm());}
}

// 1.55 rebuild: compact header and validated prepared-image cache.
internal sealed class MainForm : Form
{
    private readonly Color navy=Color.FromArgb(21,39,62),blue=Color.FromArgb(43,126,235),pale=Color.FromArgb(235,243,255);
    private readonly TextBox imagePath=new();
    private readonly FlowLayoutPanel macAddressRows=new();
    private readonly System.Collections.Generic.List<TextBox[]> macAddressInputs=new();
    private bool loadingMacRows;
    private readonly Label imageInfo=new();
    private readonly Label status=new(),networkId=new(),serverState=new(),activityTitle=new(),transferText=new(),flowArrow=new(),lastLogUploadStatus=new();
    private readonly Button connect=new(),logsButton=new(),browse=new();
    private Button? directModeButton,routerModeButton;
    private long lastProgressUiUpdate;
    private readonly Panel directPanel=new(),routerPanel=new(),stateDot=new();
    private readonly ListBox activity=new();
    private readonly ListBox catalogView=new();
    private readonly Label catalogSummary=new();
    private readonly ProgressBar transfer=new();
    private readonly System.Windows.Forms.Timer pulse=new();
    private PxeHost? host;
    private int pulseFrame;
    private bool routerSelected;
    private string? adapterToRestore;
    private bool firewallRulesInstalled;
    private ImageAnalysisResult? preparedAnalysis;
    private string? preparedImagePath;
    private string? preparedRootPath;
    private ImageCatalog? catalog;
    private string? catalogFolder;

    public MainForm()
    {
        Text="Easy PXE 2.08";
        MinimumSize=new Size(760,560);Size=new Size(900,650);
        StartPosition=FormStartPosition.CenterScreen;
        BackColor=Color.FromArgb(244,247,252);
        Font=new Font("Malgun Gothic",9.5F);ForeColor=navy;
        LoadSavedImagePath();
        LoadSavedMacAddresses();
        LoadLastLogUploadStatus();

        var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,BackColor=BackColor,Padding=new Padding(14,12,14,12)};
        root.RowStyles.Add(new RowStyle(SizeType.Absolute,76));
        root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute,150));

        var header=new Panel{Dock=DockStyle.Fill,BackColor=navy,Padding=new Padding(18,12,20,12)};
        var logo=new PictureBox{Location=new Point(18,14),Size=new Size(56,56),SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.Transparent};
        var logoPath=Path.Combine(AppContext.BaseDirectory,"Resources","js_choipd_icon.png");
        if(File.Exists(logoPath)){using var src=Image.FromFile(logoPath);logo.Image=new Bitmap(src);}
        var heading=new Label{Text="Easy PXE",Location=new Point(88,13),AutoSize=true,Font=new Font("Malgun Gothic",21,FontStyle.Bold),ForeColor=Color.White};
        var subtitle=new Label{Text="NETWORK MULTIBOOT  ·  ISO LIBRARY",Location=new Point(91,49),AutoSize=true,ForeColor=Color.FromArgb(181,203,231),Font=new Font("Segoe UI",8.5F,FontStyle.Bold)};
        var about=MakeButton("ⓘ 정보",84,34,0,25,Color.FromArgb(43,62,87),Color.White);
        about.Anchor=AnchorStyles.Top|AnchorStyles.Right;about.Location=new Point(header.Width-104,24);about.FlatAppearance.BorderColor=Color.FromArgb(74,96,124);about.Click+=(_,_)=>ShowAbout();
        header.Controls.AddRange([logo,heading,subtitle,about]);
        header.Resize+=(_,_)=>about.Location=new Point(header.ClientSize.Width-104,24);

        var body=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Padding=new Padding(0,12,0,10),BackColor=BackColor};
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,70));
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,30));

        var left=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,BackColor=BackColor,Padding=new Padding(0,0,14,0)};
        left.RowStyles.Add(new RowStyle(SizeType.Absolute,154));
        left.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        var sourceCard=new Panel{Dock=DockStyle.Fill,BackColor=Color.White,Padding=new Padding(16),BorderStyle=BorderStyle.FixedSingle};
        var sourceLabel=new Label{Text="이미지 라이브러리 위치",Location=new Point(15,9),AutoSize=true,ForeColor=navy,Font=new Font(Font.FontFamily,9,FontStyle.Bold)};
        imagePath.SetBounds(16,34,sourceCard.Width-230,32);imagePath.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
        imagePath.ReadOnly=true;imagePath.BorderStyle=BorderStyle.FixedSingle;imagePath.BackColor=Color.FromArgb(249,251,254);
        browse=MakeButton("폴더 선택",96,32,sourceCard.Width-204,34,Color.FromArgb(235,241,249),navy);browse.Anchor=AnchorStyles.Top|AnchorStyles.Right;browse.Click+=(_,_)=>ChooseImage();
        connect.Text="이미지 검색";connect.Size=new Size(104,32);connect.Location=new Point(sourceCard.Width-100,34);connect.Anchor=AnchorStyles.Top|AnchorStyles.Right;connect.BackColor=blue;connect.ForeColor=Color.White;connect.FlatStyle=FlatStyle.Flat;connect.FlatAppearance.BorderSize=0;connect.Font=new Font(Font.FontFamily,9,FontStyle.Bold);connect.Cursor=Cursors.Hand;connect.Enabled=!string.IsNullOrWhiteSpace(imagePath.Text);connect.Click+=async (_,_)=>await HandleMainActionAsync();
        var macLabel=new Label{Text="허용할 클라이언트 MAC 주소 (두 자리씩 여섯 칸 · 여러 개 등록 가능)",Location=new Point(16,70),AutoSize=true,ForeColor=navy,Font=new Font(Font.FontFamily,9.5F,FontStyle.Bold)};
        macAddressRows.SetBounds(16,92,sourceCard.Width-32,52);macAddressRows.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
        macAddressRows.FlowDirection=FlowDirection.TopDown;macAddressRows.WrapContents=false;macAddressRows.AutoScroll=true;
        macAddressRows.BackColor=Color.FromArgb(249,251,254);macAddressRows.Padding=new Padding(0,0,0,2);
        sourceCard.Controls.AddRange([sourceLabel,imagePath,browse,connect,macLabel,macAddressRows]);
        AddMacAddressRow();
        sourceCard.Resize+=(_,_)=>{imagePath.Width=Math.Max(120,sourceCard.ClientSize.Width-232);browse.Left=sourceCard.ClientSize.Width-216;connect.Left=sourceCard.ClientSize.Width-112;macAddressRows.Width=sourceCard.ClientSize.Width-32;};

        var libraryCard=new Panel{Dock=DockStyle.Fill,BackColor=Color.White,BorderStyle=BorderStyle.FixedSingle,Padding=new Padding(16)};
        var libHeading=new Label{Text="부팅 이미지",Location=new Point(16,13),AutoSize=true,Font=new Font(Font.FontFamily,13,FontStyle.Bold),ForeColor=navy};
        catalogSummary.SetBounds(16,43,libraryCard.Width-32,24);catalogSummary.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;catalogSummary.Text="ISO와 WIM을 담은 폴더를 선택해 검색하세요.";catalogSummary.ForeColor=Color.FromArgb(105,121,143);
        catalogView.SetBounds(16,76,libraryCard.Width-32,libraryCard.Height-92);catalogView.Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
        catalogView.BorderStyle=BorderStyle.None;catalogView.BackColor=Color.FromArgb(250,252,255);catalogView.ForeColor=navy;catalogView.Font=new Font("Malgun Gothic",10.5F);catalogView.IntegralHeight=false;
        libraryCard.Controls.AddRange([libHeading,catalogSummary,catalogView]);
        libraryCard.Resize+=(_,_)=>{catalogSummary.Width=libraryCard.ClientSize.Width-32;catalogView.Width=libraryCard.ClientSize.Width-32;catalogView.Height=Math.Max(60,libraryCard.ClientSize.Height-92);};
        left.Controls.Add(sourceCard,0,0);left.Controls.Add(libraryCard,0,1);

        var right=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,BackColor=BackColor};
        right.RowStyles.Add(new RowStyle(SizeType.Absolute,230));
        right.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        var serverCard=new Panel{Dock=DockStyle.Fill,BackColor=Color.White,BorderStyle=BorderStyle.FixedSingle,Padding=new Padding(16)};
        var serverHeading=new Label{Text="네트워크 서버",Location=new Point(16,14),AutoSize=true,Font=new Font(Font.FontFamily,13,FontStyle.Bold),ForeColor=navy};
        stateDot.SetBounds(18,57,12,12);stateDot.BackColor=Color.DarkGray;
        serverState.SetBounds(40,50,240,26);serverState.Text="서버 대기 중";serverState.Font=new Font(Font.FontFamily,10,FontStyle.Bold);serverState.ForeColor=Color.FromArgb(91,112,143);
        networkId.SetBounds(16,88,serverCard.Width-32,54);networkId.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;networkId.Text="네트워크 어댑터\r\n연결 전";networkId.TextAlign=ContentAlignment.MiddleCenter;networkId.BackColor=Color.FromArgb(242,246,251);networkId.ForeColor=navy;networkId.Font=new Font(Font.FontFamily,9,FontStyle.Bold);
        transferText.SetBounds(16,153,serverCard.Width-32,30);transferText.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;transferText.Text="클라이언트 PXE 접속 대기";transferText.ForeColor=Color.FromArgb(91,112,143);
        transfer.SetBounds(16,190,serverCard.Width-32,12);transfer.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;transfer.Minimum=0;transfer.Maximum=100;transfer.Value=0;
        serverCard.Controls.AddRange([serverHeading,stateDot,serverState,networkId,transferText,transfer]);
        var hintCard=new Panel{Dock=DockStyle.Fill,BackColor=Color.FromArgb(231,239,250),Padding=new Padding(18)};
        var hintTitle=new Label{Text="사용 순서",Location=new Point(16,18),AutoSize=true,Font=new Font(Font.FontFamily,11,FontStyle.Bold),ForeColor=navy};
        var hintText=new Label{Text="1. ISO 폴더 선택\r\n2. 이미지 검색\r\n3. 서버 연결\r\n4. 클라이언트에서 네트워크 부팅",Location=new Point(18,54),AutoSize=true,ForeColor=Color.FromArgb(67,87,115),Font=new Font(Font.FontFamily,9.5F)};
        flowArrow.SetBounds(16,160,260,28);flowArrow.Text="SERVER   →   PXE CLIENT";flowArrow.Font=new Font("Segoe UI",9,FontStyle.Bold);flowArrow.ForeColor=blue;
        hintCard.Controls.AddRange([hintTitle,hintText,flowArrow]);
        right.Controls.Add(serverCard,0,0);right.Controls.Add(hintCard,0,1);
        serverCard.Resize+=(_,_)=>{networkId.Width=serverCard.ClientSize.Width-32;transferText.Width=serverCard.ClientSize.Width-32;transfer.Width=serverCard.ClientSize.Width-32;};

        body.Controls.Add(left,0,0);body.Controls.Add(right,1,0);
        var logCard=new Panel{Dock=DockStyle.Fill,BackColor=Color.White,BorderStyle=BorderStyle.FixedSingle,Padding=new Padding(12)};
        activityTitle.SetBounds(14,8,300,24);activityTitle.Text="실시간 진단 로그";activityTitle.Font=new Font(Font.FontFamily,9.5F,FontStyle.Bold);activityTitle.ForeColor=navy;
        logsButton.Text="로그 전송";logsButton.SetBounds(0,6,100,28);logsButton.Anchor=AnchorStyles.Top|AnchorStyles.Right;logsButton.BackColor=blue;logsButton.ForeColor=Color.White;logsButton.FlatStyle=FlatStyle.Flat;logsButton.FlatAppearance.BorderSize=0;logsButton.Font=new Font(Font.FontFamily,8.5F,FontStyle.Bold);logsButton.Cursor=Cursors.Hand;logsButton.Click+=async (_,_)=>await UploadLogsToGitHubAsync();
        lastLogUploadStatus.SetBounds(0,8,320,24);lastLogUploadStatus.Anchor=AnchorStyles.Top|AnchorStyles.Right;lastLogUploadStatus.TextAlign=ContentAlignment.MiddleRight;lastLogUploadStatus.AutoEllipsis=true;lastLogUploadStatus.ForeColor=Color.FromArgb(91,112,143);lastLogUploadStatus.Font=new Font(Font.FontFamily,8.2F);
        activity.SetBounds(14,38,logCard.Width-28,logCard.Height-48);activity.Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
        activity.BorderStyle=BorderStyle.None;activity.BackColor=Color.FromArgb(250,252,255);activity.ForeColor=navy;activity.HorizontalScrollbar=true;
        logCard.Controls.AddRange([activityTitle,lastLogUploadStatus,logsButton,activity]);
        logCard.Resize+=(_,_)=>{activity.Width=logCard.ClientSize.Width-28;activity.Height=Math.Max(55,logCard.ClientSize.Height-48);logsButton.Left=logCard.ClientSize.Width-114;lastLogUploadStatus.Left=Math.Max(320,logsButton.Left-330);lastLogUploadStatus.Width=Math.Max(0,logsButton.Left-lastLogUploadStatus.Left-10);};
        status.Text="Easy PXE 2.08  ·  Ryoo Jaesang & 최피디";
        root.Controls.Add(header,0,0);root.Controls.Add(body,0,1);root.Controls.Add(logCard,0,2);
        Controls.Add(root);

        pulse.Interval=420;pulse.Tick+=(_,_)=>{pulseFrame=(pulseFrame+1)%4;flowArrow.Text="SERVER   "+new string('─',5)+" "+new string('›',pulseFrame+1)+"  PXE CLIENT";};
        FormClosing+=(_,_)=>StopServer();
    }

    private void ShowAbout()
    {
        using var dialog=new Form
        {
            Text="Easy PXE 정보",
            FormBorderStyle=FormBorderStyle.FixedDialog,
            StartPosition=FormStartPosition.CenterParent,
            ClientSize=new Size(430,300),
            MaximizeBox=false,
            MinimizeBox=false,
            ShowInTaskbar=false,
            BackColor=Color.White,
            Font=new Font("Malgun Gothic",9.5F)
        };
        if(Icon is not null)dialog.Icon=Icon;
        var appIcon=new PictureBox{Location=new Point(28,24),Size=new Size(72,72),SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.Transparent};
        if(Icon is not null)appIcon.Image=Icon.ToBitmap();
        var appName=new Label{Text="Easy PXE",Location=new Point(120,28),Size=new Size(270,34),Font=new Font("Malgun Gothic",19,FontStyle.Bold),ForeColor=navy};
        var version=new Label{Text="버전  2.08",Location=new Point(122,68),Size=new Size(250,22),ForeColor=navy};
        var date=new Label{Text="개발일  2026년 12월 9일",Location=new Point(122,94),Size=new Size(270,22),ForeColor=Color.FromArgb(91,112,143)};
        var line=new Panel{Location=new Point(28,124),Size=new Size(374,1),BackColor=Color.FromArgb(220,230,243)};
        var teamLogo=new PictureBox{Location=new Point(32,148),Size=new Size(104,104),SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.Transparent};
        var teamPath=Path.Combine(AppContext.BaseDirectory,"Resources","js_choiPD_icon.png");
        if(File.Exists(teamPath)){using var src=Image.FromFile(teamPath);teamLogo.Image=new Bitmap(src);}
        var names=new Label{Text="Ryoo Jaesang  &  최피디",Location=new Point(154,174),Size=new Size(240,34),Font=new Font("Malgun Gothic",13,FontStyle.Bold),ForeColor=navy};
        var close=MakeButton("닫기",86,32,316,252,blue,Color.White);
        close.Click+=(_,_)=>dialog.Close();
        dialog.Controls.AddRange([appIcon,appName,version,date,line,teamLogo,names,close]);
        dialog.AcceptButton=close;
        dialog.ShowDialog(this);
    }

    private static string ImageSettingPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EasyPXE","selected-image.txt");
    private void LoadSavedImagePath()
    {
        try
        {
            if(!File.Exists(CatalogSettingPath))return;
            string saved=File.ReadAllText(CatalogSettingPath).Trim();
            if(!Directory.Exists(saved)){AddActivity("이전 이미지 폴더를 찾을 수 없음 · "+saved);return;}
            catalogFolder=Path.GetFullPath(saved);imagePath.Text=catalogFolder;
            imageInfo.Text="이전 이미지 폴더 복원 · 이미지 검색을 눌러 카탈로그를 갱신합니다.";
            connect.Text="이미지 검색";connect.Enabled=true;
            AddActivity("이전 멀티부팅 이미지 폴더 복원 · "+catalogFolder);
        }
        catch(Exception ex){AddActivity("저장된 이미지 폴더 읽기 실패 · "+ex.Message);}
    }
    private void SaveSelectedImagePath(string path)
    {
        try
        {
            string setting=ImageSettingPath;
            Directory.CreateDirectory(Path.GetDirectoryName(setting)!);
            File.WriteAllText(setting,path,new System.Text.UTF8Encoding(false));
        }
        catch(Exception ex){AddActivity("이미지 경로 기억 실패 · "+ex.Message);}
    }

    private Button MakeButton(string text,int width,int height,int x,int y,Color back,Color fore)=>new()
    {Text=text,Size=new Size(width,height),Location=new Point(x,y),BackColor=back,ForeColor=fore,FlatStyle=FlatStyle.Flat,
     FlatAppearance={BorderColor=Color.FromArgb(220,230,243),BorderSize=1},Font=new Font("Malgun Gothic",9.5F,FontStyle.Bold),Cursor=Cursors.Hand};

    private void SelectMode(bool router,Button direct,Button net)
    {
        if(host is not null)return;
        routerSelected=router;direct.BackColor=router?Color.White:pale;net.BackColor=router?pale:Color.White;
        direct.FlatAppearance.BorderColor=router?Color.FromArgb(220,230,243):blue;net.FlatAppearance.BorderColor=router?blue:Color.FromArgb(220,230,243);
        directPanel.Visible=!router;routerPanel.Visible=router;
        if(host is null)status.Text=router?"상태: 공유기 연결 기능은 다음 단계에서 제공됩니다.":"상태: 대기 중";
    }

    private static string CatalogSettingPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EasyPXE","image-folder.txt");
    private static string AllowedMacSettingPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EasyPXE","allowed-macs.txt");

    private void LoadSavedMacAddresses()
    {
        try
        {
            if(!File.Exists(AllowedMacSettingPath))return;
            string saved=File.ReadAllText(AllowedMacSettingPath,Encoding.UTF8);
            var addresses=ParseAllowedMacAddresses(saved);
            loadingMacRows=true;
            macAddressRows.Controls.Clear();macAddressInputs.Clear();
            foreach(string address in addresses)AddMacAddressRow(address);
            if(addresses.Length==0)AddMacAddressRow();
            loadingMacRows=false;
        }
        catch(Exception ex){loadingMacRows=false;AddActivity("저장된 MAC 주소 읽기 실패 · "+ex.Message);}
    }

    private void AddMacAddressRow(string? address=null)
    {
        var row=new Panel{Width=470,Height=38,Margin=new Padding(0,0,0,3)};
        var boxes=new TextBox[6];
        int x=0;
        for(int i=0;i<6;i++)
        {
            var box=new TextBox{Location=new Point(x,2),Size=new Size(39,32),MaxLength=2,TextAlign=HorizontalAlignment.Center,
                BorderStyle=BorderStyle.FixedSingle,BackColor=Color.White,ForeColor=navy,
                Font=new Font("Consolas",12.5F,FontStyle.Bold),CharacterCasing=CharacterCasing.Upper};
            box.KeyPress+=(_,e)=>{if(!char.IsControl(e.KeyChar)&&!Uri.IsHexDigit(e.KeyChar))e.Handled=true;};
            int index=i;
            box.TextChanged+=(_,_)=>{if(box.Text.Length==2&&index<5&&boxes[index+1] is TextBox next)next.Focus();};
            boxes[i]=box;row.Controls.Add(box);x+=39;
            if(i<5)
            {
                row.Controls.Add(new Label{Text=":",Location=new Point(x,7),Size=new Size(9,22),TextAlign=ContentAlignment.MiddleCenter,
                    ForeColor=Color.FromArgb(91,112,143),Font=new Font("Consolas",11,FontStyle.Bold)});
                x+=9;
            }
            if(address is not null&&address.Length>=12)box.Text=address.Substring(i*2,2);
        }
        var add=MakeButton("+",34,30,x+7,3,blue,Color.White);
        add.Font=new Font("Malgun Gothic",12,FontStyle.Bold);
        add.Click+=(_,_)=>AddMacAddressRow();
        row.Controls.Add(add);
        if(macAddressInputs.Count>0)
        {
            var remove=MakeButton("−",34,30,x+45,3,Color.FromArgb(235,241,249),navy);
            remove.Font=new Font("Malgun Gothic",12,FontStyle.Bold);
            remove.Click+=(_,_)=>{macAddressRows.Controls.Remove(row);macAddressInputs.Remove(boxes);row.Dispose();};
            row.Controls.Add(remove);
        }
        macAddressInputs.Add(boxes);macAddressRows.Controls.Add(row);
    }

    private string ReadMacAddressRows()
    {
        return string.Join(Environment.NewLine,macAddressInputs.Select(row=>string.Concat(row.Select(box=>box.Text.Trim()))));
    }

    private static string[] ParseAllowedMacAddresses(string text)
    {
        var result=new System.Collections.Generic.HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(string raw in text.Split(new[]{',',';',' ','\t','\r','\n'},StringSplitOptions.RemoveEmptyEntries))
        {
            string value=raw.Trim().Replace(":","").Replace("-","").Replace(".","");
            if(value.Length!=12||value.Any(ch=>!Uri.IsHexDigit(ch)))
                throw new FormatException("잘못된 MAC 주소입니다: "+raw+Environment.NewLine+"예: 00:13:77:5B:7A:52");
            result.Add(string.Join(":",Enumerable.Range(0,6).Select(i=>value.Substring(i*2,2).ToUpperInvariant())));
        }
        return result.OrderBy(x=>x,StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private void SaveAllowedMacAddresses(string[] addresses)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(AllowedMacSettingPath)!);
        File.WriteAllText(AllowedMacSettingPath,string.Join(Environment.NewLine,addresses),new UTF8Encoding(false));
    }

    private void ChooseImage()
    {
        using var d=new FolderBrowserDialog{Description="ISO/WIM 이미지가 들어 있는 폴더를 선택하세요. 하위 폴더도 자동 검색합니다.",UseDescriptionForTitle=true,ShowNewFolderButton=true};
        if(d.ShowDialog(this)==DialogResult.OK)
        {
            string fullPath=Path.GetFullPath(d.SelectedPath);
            imagePath.Text=fullPath;
            catalogFolder=fullPath;catalog=null;
            preparedAnalysis=null;preparedImagePath=null;preparedRootPath=null;
            try{Directory.CreateDirectory(Path.GetDirectoryName(CatalogSettingPath)!);File.WriteAllText(CatalogSettingPath,fullPath,new System.Text.UTF8Encoding(false));}catch(Exception ex){AddActivity("이미지 폴더 경로 저장 실패 · "+ex.Message);}
            catalogView.Items.Clear();catalogSummary.Text="이미지 검색 대기 중";
            imageInfo.Text="카탈로그 검색 대기 · "+fullPath;
            connect.Text="이미지 검색";connect.Enabled=true;
            AddActivity("멀티부팅 이미지 폴더 선택 · "+fullPath);
        }
    }

    private async System.Threading.Tasks.Task HandleMainActionAsync()
    {
        if(host is not null){StopServer();return;}
        if(catalog is not null && !string.IsNullOrWhiteSpace(catalogFolder) && Directory.Exists(catalogFolder))
        {
            await StartServerAsync();
            return;
        }
        if(string.IsNullOrWhiteSpace(imagePath.Text)||!Directory.Exists(imagePath.Text))
        {
            MessageBox.Show("먼저 ISO/WIM 이미지 폴더를 선택해 주세요.","Easy PXE",MessageBoxButtons.OK,MessageBoxIcon.Information);return;
        }
        try
        {
            connect.Enabled=false;browse.Enabled=false;
            string selectedFolder=Path.GetFullPath(imagePath.Text);
            AddActivity("ISO/WIM 자동 검색 시작 · "+selectedFolder);
            catalog=await System.Threading.Tasks.Task.Run(()=>ImageCatalog.Scan(selectedFolder));
            catalogView.Items.Clear();
            foreach(var entry in catalog.Entries)
            {
                string row=(entry.IsIso?"[ISO] ":"[WIM] ")+entry.RelativePath+"    ·    "+(entry.Length/1024d/1024d).ToString("N1")+" MB";
                catalogView.Items.Add(row);
                AddActivity("카탈로그 항목 · "+entry.Kind+" · "+entry.RelativePath+" · "+entry.Length.ToString("N0")+" bytes");
            }
            catalogSummary.Text="총 "+catalog.Entries.Count+"개  ·  ISO "+catalog.Entries.Count(x=>x.IsIso)+"개  ·  WIM "+catalog.Entries.Count(x=>x.IsWim)+"개";
            catalogFolder=selectedFolder;
            if(catalog.Entries.Count==0)throw new InvalidDataException("선택한 폴더와 하위 폴더에서 ISO/WIM 파일을 찾지 못했습니다.");
            imageInfo.Text="이미지 "+catalog.Entries.Count+"개 검색 · ISO "+catalog.Entries.Count(x=>x.IsIso)+"개 · WIM "+catalog.Entries.Count(x=>x.IsWim)+"개";
            connect.Text="서버 연결";connect.Enabled=true;browse.Enabled=true;
            serverState.Text="이미지 카탈로그 준비 완료 · 서버 연결 대기";serverState.ForeColor=Color.FromArgb(24,132,76);stateDot.BackColor=Color.FromArgb(24,175,95);
            transferText.Text="원본 이미지를 압축 해제하지 않고 네트워크 부팅 메뉴로 제공합니다.";
            status.Text="상태: 이미지 카탈로그 준비 완료 · 서버 연결 대기";
        }
        catch(Exception ex)
        {
            catalog=null;connect.Enabled=true;connect.Text="이미지 검색";browse.Enabled=true;
            AddActivity("이미지 카탈로그 검색 실패 · "+ex.Message);
            MessageBox.Show(ex.Message,"Easy PXE 이미지 검색 실패",MessageBoxButtons.OK,MessageBoxIcon.Error);
        }
    }

    private async System.Threading.Tasks.Task PrepareImageAsync()
    {
        if(routerSelected||host is not null)return;
        if(string.IsNullOrWhiteSpace(imagePath.Text)||!File.Exists(imagePath.Text)){MessageBox.Show("먼저 부팅 이미지를 찾아 선택해 주세요.","Easy PXE",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}
        string selectedIsoPath=Path.GetFullPath(imagePath.Text.Trim());
        try
        {
            using(var probe=new FileStream(selectedIsoPath,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete))
                if(probe.Length<2048)throw new InvalidDataException("선택한 부팅 이미지의 크기가 너무 작습니다.");
            var selectedInfo=new FileInfo(selectedIsoPath);
            AddActivity("이미지 준비 시작 · "+selectedIsoPath);
            AddActivity("원본 이미지 크기 · "+selectedInfo.Length.ToString("N0")+" bytes · 원본은 변경하지 않음");
            browse.Enabled=false;imagePath.Enabled=false;connect.Enabled=false;
            if(directModeButton is not null)directModeButton.Enabled=false;
            if(routerModeButton is not null)routerModeButton.Enabled=false;
            using var progressDialog=new ImagePreparationDialog();
            progressDialog.Show(this);progressDialog.Activate();
            try
            {
                var packagedRoot=Path.Combine(AppContext.BaseDirectory,"BootFiles");
                var root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EasyPXE","BootFiles");
                var preparedRoot=ImageAnalyzer.GetPreparedRoot(selectedIsoPath);
                Directory.CreateDirectory(root);
                foreach(var name in new[]{"ipxe.efi","undionly.kpxe","wimboot"})
                {
                    var source=Path.Combine(packagedRoot,name);
                    if(!File.Exists(source))throw new FileNotFoundException("패키지에 PXE 부트 파일이 없습니다: "+source);
                    var target=Path.Combine(root,name);
                    if(!File.Exists(target)||new FileInfo(target).Length!=new FileInfo(source).Length)ImageAnalyzer.CopyFileNormalized(source,target);
                    AddActivity("PXE 펌웨어 파일 준비 · "+name+" · "+new FileInfo(target).Length.ToString("N0")+" bytes");
                }
                AddActivity("PXE 부팅 파일 캐시 위치 · "+root);
                progressDialog.SetStage("이미지 분석 시작","파일명 대신 ISO/WIM 내부 구조를 검사합니다.");
                long lastPreparationProgress=0;
                var analysis=await System.Threading.Tasks.Task.Run(()=>ImageAnalyzer.AnalyzeAndPrepare(
                    selectedIsoPath,preparedRoot,root,
                    message=>{if(!IsDisposed&&IsHandleCreated)BeginInvoke(new Action(()=>{AddActivity(message);progressDialog.SetStage("이미지 처리 중",message);}));},
                    (message,percent)=>
                    {
                        long now=Environment.TickCount64;
                        if(percent<100&&now-Interlocked.Read(ref lastPreparationProgress)<200)return;
                        Interlocked.Exchange(ref lastPreparationProgress,now);
                        if(!IsDisposed&&IsHandleCreated)BeginInvoke(new Action(()=>progressDialog.SetProgress(message,percent)));
                    }));
                preparedAnalysis=analysis;preparedImagePath=selectedIsoPath;preparedRootPath=preparedRoot;
                imageInfo.Text="OS: "+analysis.DisplayName+" · "+analysis.Architecture+" · "+analysis.ImageKind;
                AddActivity("이미지 분석 및 서버 준비 완료 · "+analysis.DisplayName+" · "+analysis.Architecture);
                progressDialog.SetProgress("준비 완료",100);
            }
            finally
            {
                if(!progressDialog.IsDisposed)progressDialog.Close();
            }
            connect.Text="서버 연결";connect.Enabled=true;
            browse.Enabled=true;imagePath.Enabled=true;
            if(directModeButton is not null)directModeButton.Enabled=true;
            if(routerModeButton is not null)routerModeButton.Enabled=true;
            serverState.Text="이미지 준비완료 · 서버 연결 대기";serverState.ForeColor=Color.FromArgb(24,132,76);stateDot.BackColor=Color.FromArgb(24,175,95);
            transferText.Text="현재 작업: "+preparedAnalysis!.DisplayName+" 분석 및 서버 파일 준비 완료";
            status.Text="상태: 이미지 준비완료 · 서버 연결 대기";
        }
        catch(Exception ex)
        {
            preparedAnalysis=null;preparedImagePath=null;preparedRootPath=null;
            browse.Enabled=true;imagePath.Enabled=true;connect.Enabled=true;connect.Text="서버 준비";
            if(directModeButton is not null)directModeButton.Enabled=true;
            if(routerModeButton is not null)routerModeButton.Enabled=true;
            serverState.Text="이미지 준비 실패";serverState.ForeColor=Color.Firebrick;stateDot.BackColor=Color.Firebrick;
            status.Text="상태: 이미지 준비 실패";AddActivity("이미지 준비 실패 · "+ex.Message);AddActivity("진단 상세 · "+ex.ToString());
            MessageBox.Show(ex.Message,"이미지 준비 실패",MessageBoxButtons.OK,MessageBoxIcon.Error);
        }
    }

    private async System.Threading.Tasks.Task StartServerAsync()
    {
        if(routerSelected||host is not null)return;
        if(catalog is null && (preparedAnalysis is null||preparedRootPath is null||!Directory.Exists(preparedRootPath)))
        {
            MessageBox.Show("먼저 ISO/WIM 이미지 폴더를 선택하고 이미지 검색을 완료해 주세요.","Easy PXE",MessageBoxButtons.OK,MessageBoxIcon.Information);
            connect.Text="이미지 검색";return;
        }
        if(catalog is null && preparedAnalysis is not null && !preparedAnalysis.IsLinuxLive && !preparedAnalysis.IsWindowsPe)
        {
            MessageBox.Show("현재 단일 이미지 방식에서 지원하지 않는 부팅 구조입니다.","Easy PXE",MessageBoxButtons.OK,MessageBoxIcon.Information);
            return;
        }
        string selectedIsoPath=preparedImagePath??"";
        string[] allowedMacs;
        try
        {
            allowedMacs=ParseAllowedMacAddresses(ReadMacAddressRows());
            SaveAllowedMacAddresses(allowedMacs);
            AddActivity(allowedMacs.Length==0?"DHCP MAC 필터 없음 · 모든 클라이언트 허용":"DHCP MAC 허용 목록 저장 · "+allowedMacs.Length+"개 · "+string.Join(", ",allowedMacs));
        }
        catch(Exception ex)
        {
            MessageBox.Show(ex.Message,"MAC 주소 확인",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            return;
        }
        try
        {
            browse.Enabled=false;imagePath.Enabled=false;
            if(directModeButton is not null)directModeButton.Enabled=false;
            if(routerModeButton is not null)routerModeButton.Enabled=false;
            connect.Enabled=false;
            ShowStage("1/5 · 네트워크 어댑터 확인 중","이 PC의 유선 랜 연결과 서버 IP를 확인하고 있습니다.",true);Application.DoEvents();
            var nic=NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n=>n.NetworkInterfaceType==NetworkInterfaceType.Ethernet&&n.OperationalStatus==OperationalStatus.Up&&n.GetIPProperties().UnicastAddresses.Any(a=>a.Address.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork&&!IPAddress.IsLoopback(a.Address)));
            if(nic is null)throw new InvalidOperationException("연결된 유선 네트워크 어댑터와 IPv4 주소를 찾지 못했습니다.");
            var addr=nic.GetIPProperties().UnicastAddresses.First(a=>a.Address.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork&&!IPAddress.IsLoopback(a.Address));
            if(addr.IPv4Mask is null)throw new InvalidOperationException("선택한 어댑터의 IPv4 서브넷 마스크를 확인할 수 없습니다.");
            IPAddress serverAddress=addr.Address;IPAddress subnetMask=addr.IPv4Mask;
            var octets=serverAddress.GetAddressBytes();bool apipa=octets[0]==169&&octets[1]==254;
            if(apipa)
            {
                if(!nic.GetIPProperties().GetIPv4Properties().IsDhcpEnabled)throw new InvalidOperationException("유선 랜이 169.254.x.x 고정 주소입니다. 자동 복구 가능한 DHCP 어댑터가 아니므로 네트워크 설정을 변경하지 않았습니다.");
                ShowStage("1/5 · 다이렉트 서버 IP 설정 중","클라이언트 통신용 192.168.77.1 주소를 유선 랜에 설정합니다.",true);Application.DoEvents();
                adapterToRestore=nic.Name;
                string setAddressOutput=RunNetsh("interface ipv4 set address name="+Quote(nic.Name)+" source=static address=192.168.77.1 mask=255.255.255.0 gateway=none");
                AddActivity("다이렉트 IP 설정 명령 완료 · "+(string.IsNullOrWhiteSpace(setAddressOutput)?"netsh 출력 없음":setAddressOutput.Trim()));
                RunNetsh("interface ipv4 set dnsservers name="+Quote(nic.Name)+" source=dhcp");
                serverAddress=IPAddress.Parse("192.168.77.1");subnetMask=IPAddress.Parse("255.255.255.0");
                await EnsureAdapterAddressAsync(nic.Name,nic.Id,serverAddress);
                AddActivity("다이렉트 서버 IP 적용 확인 완료 · "+nic.Name+" · "+serverAddress+"/24");
            }
            var root=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EasyPXE","BootFiles");
            var preparedRoot=preparedRootPath??catalog?.Root??"";
            var analysis=preparedAnalysis??new ImageAnalysisResult("Easy PXE","2.06","x64","",null,null,null,preparedRoot,"multiboot");
            if(catalog is not null)
            {
                foreach(var name in new[]{"ipxe.efi","undionly.kpxe"})
                {
                    string source=Path.Combine(AppContext.BaseDirectory,"BootFiles",name);
                    if(!File.Exists(source))throw new FileNotFoundException("PXE 부트 파일이 없습니다.",source);
                    string target=Path.Combine(root,name);
                    if(!File.Exists(target)||new FileInfo(target).Length!=new FileInfo(source).Length)ImageAnalyzer.CopyFileNormalized(source,target);
                }
                AddActivity("ISO/WIM 카탈로그 기반 네트워크 부팅 구성 · 원본 파일 유지 · 전체 압축 해제 없음");
            }
            ShowStage("2/5 · 네트워크 부팅 구성 생성 중","분석된 운영체제에 맞는 부팅 스크립트를 구성합니다.",true);Application.DoEvents();
            string bootScript;
            if(catalog is not null)
            {
                bootScript="#!ipxe\necho Easy PXE 2.08 - Loading network multiboot menu...\nchain --replace http://"+serverAddress+":8080/boot.ipxe || goto boot_error\n:boot_error\necho Easy PXE could not load the menu script. Check the server connection.\nprompt Press any key to retry...\ngoto boot_error\n";
                AddActivity("동적 Easy PXE 멀티부팅 메뉴 구성 · HTTP Range ISO 직접 연결");
            }
            else if(analysis.IsWindowsPe)
            {
                string wimboot=Path.Combine(root,"wimboot");
                if(!File.Exists(wimboot))throw new FileNotFoundException("Windows PE용 wimboot 파일이 없습니다.",wimboot);
                bootScript="#!ipxe\necho Easy PXE - Windows PE via wimboot\ndhcp\nkernel http://"+serverAddress+":8080/windows/wimboot\ninitrd http://"+serverAddress+":8080/image/boot/BCD BCD\ninitrd http://"+serverAddress+":8080/image/boot/boot.sdi boot.sdi\ninitrd http://"+serverAddress+":8080/image/sources/boot.wim boot.wim\nboot\n";
                AddActivity("Windows PE 부팅 프로파일 · wimboot + BCD + boot.sdi + boot.wim · HTTP 전송");
            }
            else
            {
                string bootMode=analysis.BootFamily=="live"?"boot=live":"boot=casper";
                string specialArgs=analysis.OsName.Contains("Bodhi",StringComparison.OrdinalIgnoreCase)?" nomodeset":"";
                string kernelArgs="ip=dhcp "+bootMode+" netboot=nfs nfsroot="+serverAddress+":/images nfsopts=vers=3,tcp"+specialArgs+" ---";
                AddActivity("Linux NFS 네트워크 부팅 프로파일 · "+analysis.DisplayName+" · "+bootMode+" · NFSv3 · "+serverAddress+":/images");
                AddActivity("filesystem.squashfs 개별 RAM 다운로드 중단 · ISO 추출 폴더를 NFS로 직접 읽음");
                AddActivity("TFTP boot.ipxe 커널 인자 적용 · "+kernelArgs);
                bootScript="#!ipxe\necho Easy PXE - Linux NFS network boot\ndhcp\necho Loading Linux kernel...\nkernel http://"+serverAddress+":8080/casper/vmlinuz "+kernelArgs+"\necho Loading initrd...\ninitrd http://"+serverAddress+":8080/casper/initrd\necho Starting live system...\nboot\n";
            }
            File.WriteAllText(Path.Combine(root,"boot.ipxe"),bootScript,new System.Text.UTF8Encoding(false));
            AddActivity("iPXE 부팅 스크립트 준비 완료 · TFTP boot.ipxe");
            ShowStage("3/5 · Windows 방화벽 규칙 설정 중","PXE 클라이언트가 DHCP, TFTP, HTTP 포트에 접근할 수 있도록 허용합니다.",true);Application.DoEvents();
            InstallFirewallRules();
            LogNetworkDiagnostics(nic.Name,serverAddress);
            ShowStage("4/5 · PXE 서버 시작 중","DHCP, TFTP, HTTP 서비스를 열고 부트 경로를 준비합니다.",true);Application.DoEvents();
            AddActivity("준비된 이미지 참조 · "+selectedIsoPath+" · 클라이언트 요청 파일은 서버 임시폴더에서 제공");
            if(!string.IsNullOrWhiteSpace(adapterToRestore))
            {
                await EnsureAdapterAddressAsync(nic.Name,nic.Id,serverAddress);
                AddActivity("NFS 시작 직전 서버 IP 재확인 완료 · "+nic.Name+" · "+serverAddress);
            }
            host=catalog is not null ? new PxeHost(root,catalog,serverAddress,subnetMask,allowedMacs) : new PxeHost(root,selectedIsoPath,preparedRoot,analysis,serverAddress,subnetMask,allowedMacs);
            host.Activity+=OnHostActivity;host.TransferProgress+=OnTransferProgress;await host.StartAsync();
            networkId.Text="다이렉트 서버 IP\r\n"+serverAddress;networkId.BackColor=Color.FromArgb(225,246,235);
            transfer.Style=ProgressBarStyle.Blocks;transfer.MarqueeAnimationSpeed=0;transfer.Value=0;
            serverState.Text="5/5 · PXE 서버 실행 완료 · 클라이언트 요청 대기";serverState.ForeColor=Color.FromArgb(174,112,20);stateDot.BackColor=Color.FromArgb(232,166,48);
            status.Text="상태: PXE 서버 실행 · 클라이언트 요청 대기 · "+nic.Name;connect.Enabled=true;connect.Text="서버 해제";
            flowArrow.ForeColor=Color.FromArgb(150,160,175);flowArrow.Text="서버  ───────────────  클라이언트 (요청 대기)";transferText.Text="전송 대기 · 현재 클라이언트 접속/요청이 확인되지 않았습니다.";
            AddActivity("서버 프로세스 시작 · "+nic.Name+" / 서버 IP "+serverAddress);AddActivity("DHCP 요청 수신 전 · 클라이언트 PXE 부팅 대기");transferText.Text="현재 작업: 클라이언트가 네트워크 부팅을 시작하기를 기다리는 중입니다. 다운로드는 아직 시작되지 않았습니다.";
        }
        catch(Exception ex){host?.Dispose();host=null;RemoveFirewallRules();RestoreAdapter();if(directModeButton is not null)directModeButton.Enabled=true;if(routerModeButton is not null)routerModeButton.Enabled=true;connect.Enabled=true;connect.Text="서버 연결";browse.Enabled=true;imagePath.Enabled=true;serverState.Text="서버 시작 실패";serverState.ForeColor=Color.Firebrick;stateDot.BackColor=Color.Firebrick;status.Text="상태: 서버 시작 실패";AddActivity("시작 실패 · "+ex.Message);MessageBox.Show(ex.Message,"PXE 서버 시작 실패",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }

    private void ShowStage(string title,string detail,bool busy)
    {
        serverState.Text=title;serverState.ForeColor=Color.FromArgb(43,100,170);
        status.Text=detail;stateDot.BackColor=Color.FromArgb(43,126,235);
        transferText.Text="현재 작업: "+detail;
        transfer.Style=busy?ProgressBarStyle.Marquee:ProgressBarStyle.Blocks;
        transfer.MarqueeAnimationSpeed=busy?24:0;
        AddActivity(title+" · "+detail);
    }

    private void OnHostActivity(string message)
    {
        if(IsDisposed||!IsHandleCreated)return;
        BeginInvoke(new Action(()=>
        {
            AddActivity(message);
            if(message.Contains("PXE 요청 수신"))
            {
                pulse.Start();serverState.Text="클라이언트 요청 수신 · 부트 파일 전달 단계";
                serverState.ForeColor=Color.FromArgb(24,132,76);stateDot.BackColor=Color.FromArgb(24,175,95);
                flowArrow.ForeColor=blue;flowArrow.Text="서버  ──────── ››› ────────  클라이언트";
                transfer.Style=ProgressBarStyle.Marquee;transfer.MarqueeAnimationSpeed=24;
                transferText.Text="현재 작업: 클라이언트가 PXE 부팅을 요청했습니다. 부트 파일을 준비하고 전달합니다.";
                status.Text="상태: 클라이언트 PXE 요청 확인";
            }
            else if(message.Contains("NFS 서버 프로세스 비정상 종료 감지"))
            {
                serverState.Text="NFS 서버 중단";serverState.ForeColor=Color.Firebrick;stateDot.BackColor=Color.Firebrick;
                transferText.Text=message;status.Text="상태: NFS 서버 프로세스가 종료되었습니다. 로그를 확인해 주세요.";
            }
            else if(message.Contains("TFTP 전송 시작"))
            {
                transfer.Style=ProgressBarStyle.Marquee;transfer.MarqueeAnimationSpeed=24;
                transferText.Text="현재 작업: BIOS/UEFI 부트 파일 전송 중 · "+message;
                serverState.Text="부트 파일 전송 중";
            }
            else if(message.Contains("iPXE 스크립트 요청"))
            {
                transfer.Style=ProgressBarStyle.Marquee;transfer.MarqueeAnimationSpeed=24;
                transferText.Text="현재 작업: 다음 부팅 단계를 안내하는 iPXE 스크립트 전달 중";
                serverState.Text="부팅 스크립트 전달 중";
            }
            else if(message.Contains("이미지 파일 전송 시작")||message.Contains("ISO 전송 시작"))
            {
                transfer.Style=ProgressBarStyle.Marquee;transfer.MarqueeAnimationSpeed=24;
                transferText.Text="현재 작업: 운영체제 파일 전송 준비 · 실제 전송량을 측정하고 있습니다.";
                serverState.Text="운영체제 ISO 전송 중";
            }
            else if(message.Contains("전송 완료"))
            {
                transfer.Style=ProgressBarStyle.Blocks;transfer.MarqueeAnimationSpeed=0;transfer.Value=100;
                transferText.Text="현재 작업: "+message;
                serverState.Text="파일 전송 완료 · 다음 부팅 단계 대기";
            }
            else if(message.Contains("오류")||message.Contains("실패")||message.Contains("연결 종료")||message.Contains("파일 없음"))
            {
                transfer.Style=ProgressBarStyle.Blocks;transfer.MarqueeAnimationSpeed=0;
                transferText.Text=message;
                serverState.Text="PXE 작업 오류";serverState.ForeColor=Color.Firebrick;
                status.Text="상태: "+message;
            }
        }));
    }
    private void OnTransferProgress(long sent,long total)
    {
        if(IsDisposed||!IsHandleCreated)return;
        long now=Environment.TickCount64;
        if(now-Interlocked.Read(ref lastProgressUiUpdate)<250)return;
        Interlocked.Exchange(ref lastProgressUiUpdate,now);
        BeginInvoke(new Action(()=>{int pct=total<=0?0:(int)Math.Clamp(sent*100/total,0,100);transfer.Style=ProgressBarStyle.Blocks;transfer.MarqueeAnimationSpeed=0;transfer.Value=pct;transferText.Text=$"현재 작업: 클라이언트로 파일 전송 중 · {sent:N0} / {total:N0} bytes · {pct}%";serverState.Text="클라이언트로 데이터 전송 중 · "+pct+"%";status.Text="상태: 실제 전송 데이터량을 측정 중";}));
    }
    private void AddActivity(string message)
    {
        if(IsDisposed)return;
        activity.Items.Insert(0,DateTime.Now.ToString("HH:mm:ss")+"  "+message);
        while(activity.Items.Count>100)activity.Items.RemoveAt(activity.Items.Count-1);
        int extent=TextRenderer.MeasureText(message,activity.Font).Width+SystemInformation.VerticalScrollBarWidth+12;
        if(extent>activity.HorizontalExtent)activity.HorizontalExtent=extent;
    }


    private static string LogDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EasyPXE","Logs");
    private static string TokenFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EasyPXE","github-token.dat");
    private static string LastLogUploadFile => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"EasyPXE","last-log-upload.txt");
    private static readonly HttpClient GitHubHttp = new();

    private string? ReadGitHubToken()
    {
        try
        {
            if(!File.Exists(TokenFile))return null;
            return Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(TokenFile),null,DataProtectionScope.CurrentUser));
        }
        catch(Exception ex){AddActivity("GitHub 인증 정보 복호화 실패 · "+ex.Message);return null;}
    }

    private void LoadLastLogUploadStatus()
    {
        try
        {
            string? fileName=File.Exists(LastLogUploadFile)?File.ReadAllText(LastLogUploadFile,Encoding.UTF8).Trim():null;
            if(!string.IsNullOrWhiteSpace(fileName)&&Path.GetFileName(fileName)==fileName)
                lastLogUploadStatus.Text="최근 로그: "+fileName;
            else lastLogUploadStatus.Text="최근 로그: 미전송";
        }
        catch{lastLogUploadStatus.Text="최근 로그: 미전송";}
    }

    private void SetLastLogUploadStatus(string fileName)
    {
        lastLogUploadStatus.Text="최근 로그: "+fileName;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LastLogUploadFile)!);
            File.WriteAllText(LastLogUploadFile,fileName,Encoding.UTF8);
        }
        catch(Exception ex){AddActivity("최근 로그 전송 기록 저장 실패 · "+ex.Message);}
    }

    private void SaveGitHubToken(string token)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(TokenFile)!);
        File.WriteAllBytes(TokenFile,ProtectedData.Protect(Encoding.UTF8.GetBytes(token),null,DataProtectionScope.CurrentUser));
    }

    private string? PromptGitHubToken()
    {
        using var dialog=new Form{Text="GitHub 로그 전송 설정",FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(520,190),MaximizeBox=false,MinimizeBox=false,ShowInTaskbar=false,BackColor=Color.White,Font=new Font("Malgun Gothic",9.5F)};
        var info=new Label{Text="최초 1회 GitHub 인증이 필요합니다. Fine-grained PAT를 만들고\r\n저장소 ryoobach/Easy_PXE에 Contents: Read and write 권한만 부여하세요.\r\n토큰은 이 Windows 계정의 DPAPI로 암호화해 PC 안에 보관합니다.",Location=new Point(18,16),Size=new Size(484,64)};
        var tokenBox=new TextBox{Location=new Point(18,88),Size=new Size(484,28),UseSystemPasswordChar=true};
        var save=MakeButton("저장하고 전송",130,34,238,138,blue,Color.White);
        var cancel=MakeButton("취소",90,34,382,138,Color.FromArgb(235,240,248),navy);
        string? token=null;
        save.Click+=(_,_)=>{if(string.IsNullOrWhiteSpace(tokenBox.Text)){MessageBox.Show(dialog,"GitHub 토큰을 입력해 주세요.","Easy PXE",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}token=tokenBox.Text.Trim();dialog.DialogResult=DialogResult.OK;dialog.Close();};
        cancel.Click+=(_,_)=>{dialog.DialogResult=DialogResult.Cancel;dialog.Close();};
        dialog.Controls.AddRange([info,tokenBox,save,cancel]);dialog.AcceptButton=save;dialog.CancelButton=cancel;
        return dialog.ShowDialog(this)==DialogResult.OK?token:null;
    }

    private async System.Threading.Tasks.Task UploadLogsToGitHubAsync()
    {
        logsButton.Enabled=false;logsButton.Text="전송 중...";
        string localPath="";
        try
        {
            AddActivity("GitHub 로그 전송 시작");
            string stamp=DateTime.UtcNow.ToString("yyyyMMdd_HHmmss_fff");
            string fileName=$"EasyPXE_{stamp}_{Guid.NewGuid().ToString("N")[..8]}.txt";
            Directory.CreateDirectory(LogDirectory);
            var lines=new System.Collections.Generic.List<string>
            {
                "Easy PXE diagnostic log",
                "App version: 2.06",
                "Captured UTC: "+DateTime.UtcNow.ToString("O"),
                "OS: "+Environment.OSVersion,
                "Runtime: "+Environment.Version,
                "Selected image: "+(string.IsNullOrWhiteSpace(imagePath.Text)?"(none)":Path.GetFileName(imagePath.Text)),
                "Current status: "+status.Text,
                "",
                "Activity (newest first):"
            };
            foreach(var item in activity.Items)lines.Add(item?.ToString()??string.Empty);
            string logText=string.Join(Environment.NewLine,lines);
            localPath=Path.Combine(LogDirectory,fileName);
            await File.WriteAllTextAsync(localPath,logText,new UTF8Encoding(false));

            string? token=ReadGitHubToken();
            if(string.IsNullOrWhiteSpace(token))
            {
                token=PromptGitHubToken();
                if(string.IsNullOrWhiteSpace(token)){AddActivity("GitHub 로그 전송 취소 · 로컬 로그 보존: "+localPath);return;}
            }

            string apiUrl="https://api.github.com/repos/ryoobach/Easy_PXE/contents/logs/"+Uri.EscapeDataString(fileName);
            using var request=new HttpRequestMessage(HttpMethod.Put,apiUrl);
            request.Headers.Authorization=new AuthenticationHeaderValue("Bearer",token);
            request.Headers.UserAgent.ParseAdd("EasyPXE-Diagnostic-Uploader/1.0");
            request.Headers.Accept.ParseAdd("application/vnd.github+json");
            request.Headers.TryAddWithoutValidation("X-GitHub-Api-Version","2022-11-28");
            string payload=JsonSerializer.Serialize(new{message="Add Easy PXE diagnostic log "+fileName,content=Convert.ToBase64String(Encoding.UTF8.GetBytes(logText)),branch="main"});
            request.Content=new StringContent(payload,Encoding.UTF8,"application/json");
            using var response=await GitHubHttp.SendAsync(request);
            string responseBody=await response.Content.ReadAsStringAsync();
            if(!response.IsSuccessStatusCode)
            {
                if(response.StatusCode==System.Net.HttpStatusCode.Unauthorized||response.StatusCode==System.Net.HttpStatusCode.Forbidden)
                {
                    try{if(File.Exists(TokenFile))File.Delete(TokenFile);}catch{}
                    string detail=string.IsNullOrWhiteSpace(responseBody)?"GitHub가 인증 또는 쓰기 권한을 거부했습니다.":responseBody;
                    throw new InvalidOperationException("GitHub가 업로드를 거부했습니다 (HTTP "+(int)response.StatusCode+"). 다음 전송 때 토큰을 다시 입력할 수 있도록 저장된 토큰을 초기화했습니다.\r\nGitHub 응답: "+detail);
                }
                throw new InvalidOperationException("GitHub 업로드 실패 · HTTP "+(int)response.StatusCode+" · "+responseBody);
            }
            SaveGitHubToken(token);
            SetLastLogUploadStatus(fileName);
            AddActivity("GitHub 로그 저장 성공 · logs/"+fileName);
            MessageBox.Show(this,"로그를 GitHub 저장소의 logs 폴더에 저장했습니다.\r\n파일: "+fileName+"\r\n\r\n로컬 원본도 보관했습니다.","로그 전송 완료",MessageBoxButtons.OK,MessageBoxIcon.Information);
        }
        catch(Exception ex)
        {
            AddActivity("GitHub 로그 전송 실패 · "+ex.Message+" · 로컬 로그: "+localPath);
            MessageBox.Show(this,"GitHub 로그 전송에 실패했습니다.\r\n로컬 로그는 보존했습니다.\r\n\r\n"+ex.Message,"로그 전송 실패",MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }
        finally{logsButton.Enabled=true;logsButton.Text="GitHub 로그 전송";}
    }

    private void InstallFirewallRules()
    {
        RemoveFirewallRules();
        firewallRulesInstalled=true;
        string udp=RunNetsh("advfirewall firewall add rule name=EasyPXE-Direct-UDP dir=in action=allow protocol=UDP localport=67,69 profile=any");
        AddActivity("방화벽 DHCP/TFTP 규칙 명령 결과 · "+udp.Trim().Replace("\r"," ").Replace("\n"," "));
        string http=RunNetsh("advfirewall firewall add rule name=EasyPXE-Direct-HTTP dir=in action=allow protocol=TCP localport=8080 profile=any");
        AddActivity("방화벽 HTTP 규칙 명령 결과 · "+http.Trim().Replace("\r"," ").Replace("\n"," "));
        string nfsPath=Path.Combine(AppContext.BaseDirectory,"BootFiles","WinNFSd.exe");
        if(File.Exists(nfsPath))
        {
            string nfs=RunNetsh("advfirewall firewall add rule name=EasyPXE-NFS dir=in action=allow program="+Quote(nfsPath)+" enable=yes profile=any");
            AddActivity("방화벽 NFS 규칙 명령 결과 · "+nfs.Trim().Replace("\r"," ").Replace("\n"," "));
        }
        AddActivity("Windows 방화벽 허용 규칙 적용 · DHCP/TFTP/HTTP 및 NFS 서버 프로세스");
    }

    private void LogNetworkDiagnostics(string adapterName,IPAddress serverAddress)
    {
        try
        {
            var nic=NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n=>string.Equals(n.Name,adapterName,StringComparison.OrdinalIgnoreCase));
            if(nic is null){AddActivity("네트워크 진단 · 선택 어댑터를 다시 찾지 못함 · "+adapterName);return;}
            var props=nic.GetIPProperties();
            int index=-1;try{index=props.GetIPv4Properties()?.Index??-1;}catch{}
            AddActivity("네트워크 진단 · 어댑터="+nic.Name+" · ID="+nic.Id+" · 상태="+nic.OperationalStatus+" · 유형="+nic.NetworkInterfaceType+" · IPv4 인덱스="+index+" · 속도="+nic.Speed);
            AddActivity("네트워크 진단 · MAC="+nic.GetPhysicalAddress()+" · DHCP="+(props.GetIPv4Properties()?.IsDhcpEnabled.ToString()??"확인 불가")+" · 서버 IP="+serverAddress);
            foreach(var address in props.UnicastAddresses.Where(a=>a.Address.AddressFamily==AddressFamily.InterNetwork))
                AddActivity("네트워크 진단 · IPv4="+address.Address+" · 마스크="+(address.IPv4Mask?.ToString()??"없음")+" · 어댑터="+nic.Name);
            foreach(var gateway in props.GatewayAddresses.Where(g=>g.Address.AddressFamily==AddressFamily.InterNetwork))
                AddActivity("네트워크 진단 · 기본 게이트웨이="+gateway.Address);
            string profiles=RunNetsh("advfirewall show allprofiles");
            AddActivity("방화벽 프로필 상태 · "+profiles.Trim().Replace("\r"," ").Replace("\n"," | "));
            foreach(string rule in new[]{"EasyPXE-Direct-UDP","EasyPXE-Direct-HTTP"})
            {
                string detail=RunNetsh("advfirewall firewall show rule name="+rule+" verbose");
                AddActivity("방화벽 규칙 확인 · "+rule+" · "+detail.Trim().Replace("\r"," ").Replace("\n"," | "));
            }
        }
        catch(Exception ex){AddActivity("네트워크/방화벽 진단 수집 실패 · "+ex.GetType().Name+": "+ex.Message);}
    }

    private void RemoveFirewallRules()
    {
        if(!firewallRulesInstalled)return;
        try{RunNetsh("advfirewall firewall delete rule name=EasyPXE-Direct-UDP");RunNetsh("advfirewall firewall delete rule name=EasyPXE-Direct-HTTP");RunNetsh("advfirewall firewall delete rule name=EasyPXE-NFS");AddActivity("Windows 방화벽 임시 허용 규칙 제거");}
        catch(Exception ex){AddActivity("주의 · 방화벽 규칙 정리 실패 · "+ex.Message);}
        firewallRulesInstalled=false;
    }

    private static string Quote(string value)=>"\""+value.Replace("\"","\\\"")+"\"";
    private static string RunNetsh(string arguments)
    {
        using var p=Process.Start(new ProcessStartInfo("netsh",arguments){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true})??throw new InvalidOperationException("Windows 네트워크 설정 도구를 실행하지 못했습니다.");
        string output=p.StandardOutput.ReadToEnd();string error=p.StandardError.ReadToEnd();p.WaitForExit();
        if(p.ExitCode!=0)throw new InvalidOperationException("유선 랜 IP 설정 실패: "+error+" "+output);
        return output;
    }
    private static async System.Threading.Tasks.Task<bool> WaitForAdapterAddressAsync(string adapterId,IPAddress expected,int timeoutMs)
    {
        var timer=System.Diagnostics.Stopwatch.StartNew();
        while(timer.ElapsedMilliseconds<timeoutMs)
        {
            try
            {
                var adapter=NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n=>string.Equals(n.Id,adapterId,StringComparison.OrdinalIgnoreCase));
                if(adapter is not null && adapter.OperationalStatus==OperationalStatus.Up &&
                   adapter.GetIPProperties().UnicastAddresses.Any(a=>a.Address.Equals(expected)))
                    return true;
            }
            catch { }
            await System.Threading.Tasks.Task.Delay(250);
        }
        return false;
    }
    private async System.Threading.Tasks.Task EnsureAdapterAddressAsync(string adapterName,string adapterId,IPAddress expected)
    {
        async System.Threading.Tasks.Task<(bool Ready,string State)> CheckAsync()
        {
            var timer=System.Diagnostics.Stopwatch.StartNew();
            string state="";
            while(timer.ElapsedMilliseconds<10000)
            {
                state=RunNetsh("interface ipv4 show addresses name="+Quote(adapterName));
                bool listed=state.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries)
                    .Any(line=>line.Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries).Any(token=>token.Trim()==expected.ToString()));
                if(listed)
                {
                    try
                    {
                        using var probe=new Socket(AddressFamily.InterNetwork,SocketType.Dgram,ProtocolType.Udp);
                        probe.Bind(new IPEndPoint(expected,0));
                        return (true,state);
                    }
                    catch(SocketException ex)
                    {
                        AddActivity("서버 IP 소켓 확인 대기 · "+expected+" · "+ex.SocketErrorCode+" · "+ex.NativeErrorCode);
                    }
                }
                await System.Threading.Tasks.Task.Delay(250);
            }
            return (false,state);
        }

        var check=await CheckAsync();
        if(!check.Ready)
        {
            AddActivity("netsh IP 확인 실패 · "+adapterName+" · "+check.State.Replace("\r"," ").Replace("\n"," | "));
            string addOutput=RunNetsh("interface ipv4 add address name="+Quote(adapterName)+" address="+expected+" mask=255.255.255.0");
            AddActivity("다이렉트 서버 IP 재등록 명령 · "+(string.IsNullOrWhiteSpace(addOutput)?"netsh 출력 없음":addOutput.Trim()));
            check=await CheckAsync();
        }
        if(!check.Ready)
            throw new InvalidOperationException("유선 랜의 실제 IP 주소 또는 소켓 바인딩을 확인하지 못했습니다. 어댑터="+adapterName+" · 기대 주소="+expected+" · 현재 상태="+check.State);
        AddActivity("Windows netsh 및 실제 소켓 바인딩 확인 · "+adapterName+" · "+expected);
    }

    private void RestoreAdapter()
    {
        if(string.IsNullOrWhiteSpace(adapterToRestore))return;
        string name=adapterToRestore;adapterToRestore=null;
        try{RunNetsh("interface ipv4 set address name="+Quote(name)+" source=dhcp");RunNetsh("interface ipv4 set dnsservers name="+Quote(name)+" source=dhcp");AddActivity("기존 유선 랜 자동 IP 설정 복구 완료 · "+name);}
        catch(Exception ex){AddActivity("주의 · 기존 유선 랜 설정 자동 복구 실패 · "+ex.Message);}
    }

    private void StopServer()
    {
        pulse.Stop();host?.Dispose();host=null;RemoveFirewallRules();RestoreAdapter();
        if(directModeButton is not null)directModeButton.Enabled=true;
        if(routerModeButton is not null)routerModeButton.Enabled=true;
        if(IsDisposed)return;
        networkId.Text="네트워크 ID\r\n연결 전";networkId.BackColor=pale;serverState.Text="서버 대기 중";serverState.ForeColor=Color.FromArgb(91,112,143);
        stateDot.BackColor=Color.DarkGray;flowArrow.ForeColor=Color.FromArgb(150,160,175);flowArrow.Text="서버  ───────────────  클라이언트";
        transfer.Value=0;transfer.Style=ProgressBarStyle.Blocks;transfer.MarqueeAnimationSpeed=0;transferText.Text="현재 작업: 서버가 중지되어 전송이 없습니다.";status.Text="상태: 대기 중";
        connect.Enabled=true;connect.Text=preparedAnalysis is null?"서버 준비":"서버 연결";browse.Enabled=true;imagePath.Enabled=true;AddActivity("서버 해제");
    }
}

internal sealed class ImagePreparationDialog : Form
{
    private readonly Label stage;
    private readonly Label detail;
    private readonly ProgressBar progress;
    public ImagePreparationDialog()
    {
        Text="이미지 분석 및 서버 준비";
        FormBorderStyle=FormBorderStyle.FixedDialog;StartPosition=FormStartPosition.CenterParent;
        ClientSize=new Size(520,170);MinimizeBox=false;MaximizeBox=false;ControlBox=false;ShowInTaskbar=false;
        BackColor=Color.White;Font=new Font("Malgun Gothic",9.5F);
        stage=new Label{Text="이미지 준비 중",Location=new Point(22,20),Size=new Size(476,26),Font=new Font("Malgun Gothic",11,FontStyle.Bold),ForeColor=Color.FromArgb(21,39,62)};
        detail=new Label{Text="이미지 내부 구조를 확인하고 있습니다.",Location=new Point(22,54),Size=new Size(476,38),ForeColor=Color.FromArgb(91,112,143),AutoEllipsis=true};
        progress=new ProgressBar{Location=new Point(22,108),Size=new Size(476,22),Minimum=0,Maximum=100,Style=ProgressBarStyle.Marquee,MarqueeAnimationSpeed=24};
        Controls.AddRange([stage,detail,progress]);
    }
    public void SetStage(string title,string message)
    {
        if(IsDisposed)return;stage.Text=title;detail.Text=message;progress.Style=ProgressBarStyle.Marquee;progress.MarqueeAnimationSpeed=24;
    }
    public void SetProgress(string message,int percent)
    {
        if(IsDisposed)return;stage.Text="서버 준비 진행 · "+Math.Clamp(percent,0,100)+"%";detail.Text=message;
        progress.Style=ProgressBarStyle.Blocks;progress.MarqueeAnimationSpeed=0;progress.Value=Math.Clamp(percent,0,100);
    }
}
