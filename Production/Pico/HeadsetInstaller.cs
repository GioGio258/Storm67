// Standalone Windows installer. No PowerShell, Unity or .NET SDK is needed to run it.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

internal static class Headset
{
    internal const string Id="com.blockworld.storm67.pico";
    internal static readonly string Folder=AppDomain.CurrentDomain.BaseDirectory;
    internal static readonly string Package=Path.Combine(Folder,"67风云-PICO4Ultra.apk");
    internal static string Adb,Target;
    internal sealed class Link {
        public string serial,name,notice;
        public bool verified;
        public bool Ready {get{return serial!=null&&verified;}}
    }
    internal static string Verify(){
        if(!File.Exists(Package)||!File.Exists(Package+".sha256"))
            throw new IOException("未找到完整的安装包。请把 APK、校验文件和安装程序放在同一目录。");
        var expected=File.ReadAllText(Package+".sha256",Encoding.UTF8).Trim().Split(' ')[0];
        using(var file=File.OpenRead(Package))
        using(var sha=SHA256.Create()){
            string actual=BitConverter.ToString(sha.ComputeHash(file)).Replace("-","");
            if(!String.Equals(actual,expected,StringComparison.OrdinalIgnoreCase))
                throw new IOException("安装包校验失败，请换回与校验文件配套的原版 APK。");
            return actual;
        }
    }
    static string FindBridge(){
        if(!String.IsNullOrEmpty(Adb)){
            if(!File.Exists(Adb))throw new IOException("指定的 ADB 不存在，请检查 Android SDK 路径。");
            return Path.GetFullPath(Adb);
        }
        foreach(string path in new[]{
            @"%ProgramFiles(x86)%\Android\android-sdk\platform-tools\adb.exe",
            @"%ANDROID_SDK_ROOT%\platform-tools\adb.exe", @"%ANDROID_HOME%\platform-tools\adb.exe",
            @"%LOCALAPPDATA%\Android\Sdk\platform-tools\adb.exe"}){
            string candidate=Environment.ExpandEnvironmentVariables(path);
            if(Path.IsPathRooted(candidate)&&File.Exists(candidate))return Adb=candidate;
        }
        throw new IOException("未找到 ADB，请安装 Android SDK Platform-Tools，或在电脑上设置 ANDROID_SDK_ROOT。");
    }
    static string Call(string args,int timeout=16000,bool optional=false){
        var start=new ProcessStartInfo(FindBridge(),args){
            WorkingDirectory=Folder,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,
            RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8
        };
        using(var child=Process.Start(start)){
            var stdout=child.StandardOutput.ReadToEndAsync();
            var stderr=child.StandardError.ReadToEndAsync();
            if(!child.WaitForExit(timeout))throw new TimeoutException("等待头显回应超时。请确认 USB 已连接，并在头显内允许调试。");
            // An ADB server just started by "devices" can inherit its parent's
            // pipes. Bound both reads independently of the client exit.
            if(!Task.WaitAll(new Task[]{stdout,stderr},3500))
                throw new TimeoutException("ADB 已启动，仍在等待设备回应。请稍后刷新设备。");
            string msg=(stdout.Result+"\n"+stderr.Result).Trim();
            if(child.ExitCode!=0&&!optional)throw Failure(msg);
            return msg;
        }
    }
    static Exception Failure(string msg){
        if(msg.Contains("UPDATE_INCOMPATIBLE")||msg.Contains("signatures do not match"))
            return new IOException("已有安装包签名不同，已保留原应用和存档。请使用同一签名的更新包。");
        if(msg.Contains("INSUFFICIENT_STORAGE"))return new IOException("头显可用空间不足，请先腾出约 1 GB 再试。");
        if(msg.Contains("VERSION_DOWNGRADE"))return new IOException("头显里的版本更高，已取消覆盖。");
        if(msg.Contains("unauthorized"))return new IOException("请戴上头显，允许这台电脑通过 USB 调试。");
        var why=Regex.Match(msg,"INSTALL_[A-Z0-9_]+");
        return new IOException(why.Success?"安装失败    "+why.Value:"无法与头显通信，请检查连接与 USB 调试授权。");
    }
    internal static Link Find(bool verify){
        var result=new Link();
        if(verify){Verify();result.verified=true;}
        string devices;
        try{devices=Call("devices -l");}
        catch(TimeoutException){devices=Call("devices -l");}
        string note="请用 USB 数据线连接头显，并在头显内允许 USB 调试。";
        int found=0;
        foreach(string line in devices.Split('\n')){
            var row=Regex.Match(line,@"^([a-zA-Z0-9_.:-]+)\s+(device|unauthorized|offline)\b");
            if(!row.Success)continue;
            string id=row.Groups[1].Value;
            if(id.StartsWith("-",StringComparison.Ordinal)||
                (!String.IsNullOrEmpty(Target)?id!=Target:id.Contains(":")))continue;
            if(row.Groups[2].Value=="unauthorized"){note="等待 USB 调试授权。请在头显内选中允许，然后刷新设备。";continue;}
            if(row.Groups[2].Value=="offline"){note="检测到离线设备，请唤醒头显并重新插拔数据线。";continue;}
            string prefix="-s "+id+" shell getprop ";
            var name=Call(prefix+"ro.product.model");
            var brand=Call(prefix+"ro.product.manufacturer")+" "+Call(prefix+"ro.product.brand")+" "+name;
            if(brand.IndexOf("pico",StringComparison.OrdinalIgnoreCase)<0){note="已忽略其他 Android 设备，请连接 PICO 头显。";continue;}
            int api;
            if(!Int32.TryParse(Call(prefix+"ro.build.version.sdk"),out api)||api<29||
               !Call(prefix+"ro.product.cpu.abilist").Contains("arm64-v8a")){
                note="检测到的设备不满足 Android API 29 和 ARM64 要求。";continue;
            }
            found++;result.serial=id;result.name=name;
        }
        if(found>1){result.serial=null;note="连接了多台 PICO。请仅保留需要安装的那一台，再刷新设备。";}
        result.notice=result.serial!=null?"已授权    /    "+result.name+"    /    可以安装":note;
        return result;
    }
    internal static string Install(Link chosen,Action<int,string> progress){
        if(chosen==null||!chosen.Ready)throw new IOException("请先连接并授权目标头显。");
        progress(1,"正在核对安装包与目标设备");
        var device=Find(true);
        if(!device.Ready||device.serial!=chosen.serial)throw new IOException("目标设备已变化，请刷新后重新确认。");
        string prefix="-s "+device.serial+" ";
        progress(2,"正在写入头显，请保持 USB 连接");
        // Some versions of the Windows Android tools do not accept Chinese
        // filenames. Pass a short ASCII name relative to our working directory.
        string name="Storm67-"+Guid.NewGuid().ToString("N")+".apk";
        string local=Path.Combine(Folder,name);
        string result;
        using(var source=File.OpenRead(Package)){
            var copy=new FileStream(local,FileMode.CreateNew,FileAccess.Write,FileShare.None,131072);
            try{
                using(copy)source.CopyTo(copy);
                result=Call(prefix+"install -r "+name,300000);
            }finally{File.Delete(local);}
        }
        if(!Regex.IsMatch(result,@"(?m)^Success\b"))throw Failure(result);
        if(!Call(prefix+"shell pm path "+Id).Contains("package:"))throw new IOException("未能确认安装结果，请在头显内查看应用库。");
        progress(3,"已安装，正在启动游戏并确认 OpenXR");
        result=Call(prefix+"shell am start -W -n "+Id+"/com.unity3d.player.UnityPlayerActivity",48000,true);
        if(result.Contains("Error")||result.Contains("Exception"))return "已安装。请在头显应用库中手动启动《67风云》。";
        bool active=false,scene=false,tracked=false;
        for(int i=0;i<50;i++){
            Thread.Sleep(2000);
            string pid=Call(prefix+"shell pidof "+Id,12000,true);
            if(!Regex.IsMatch(pid,@"^\d+$"))return "已安装，尚未确认游戏进程。请在头显中打开并检查提示。";
            string events=Call(prefix+"logcat -d --pid="+pid+" -s Unity:I",14000,true);
            active|=events.Contains("S67_PICO_OPENXR active=True");
            tracked|=events.Contains("S67_PICO_TRACKED head+left+right");
            scene|=events.Contains("S67_READY ");
            if(events.Contains("S67_MAP_OPEN "))return "游戏无法载入地图，请检查 APK 是否完整。";
            if(events.Contains("FATAL EXCEPTION")||events.Contains("E Unity")&&events.Contains("Exception:"))
                return "游戏启动时出现异常。请在头显内重新启动并检查画面。";
            if(scene&&tracked&&active)return "已确认地图、OpenXR 和双手追踪。用右手指向菜单并扣动扳机。";
            if(scene&&i>=9)break;
        }
        if(scene&&active)return "已确认 OpenXR 与地图载入。请戴好头显，唤醒并检查两只手柄。";
        if(scene&&tracked)return "已收到头显与手柄位置。请戴上头显检查双眼画面和操作。";
        return "已安装。请戴上头显检查游戏画面和手柄响应。";
    }
}

internal sealed class Launcher : Form
{
    readonly Color ink=Color.FromArgb(8,22,30),card=Color.FromArgb(17,38,49),
        grey=Color.FromArgb(162,190,200),cream=Color.FromArgb(246,247,240),
        mint=Color.FromArgb(91,240,203),sun=Color.FromArgb(255,214,67);
    Button refresh,install;
    bool busy;
    Headset.Link current;
    int step;
    string status="正在检查安装包和 USB 连接";
    string size="";
    const int W=854,H=496;
    float scale;
    readonly bool snapshot;
    public Launcher(bool snapshot){
        this.snapshot=snapshot;
        Text="67风云    /    PICO 安装助手";
        StartPosition=FormStartPosition.CenterScreen;
        BackColor=ink;ForeColor=cream;DoubleBuffered=true;MaximizeBox=false;
        FormBorderStyle=FormBorderStyle.FixedSingle;
        AutoScaleMode=AutoScaleMode.None;
        using(var g=CreateGraphics())scale=Math.Min(g.DpiX/96f,Math.Min(
            (Screen.PrimaryScreen.WorkingArea.Width-44f)/W,(Screen.PrimaryScreen.WorkingArea.Height-65f)/H));
        scale=Math.Max(.75f,scale);ClientSize=new Size(Pixel(W),Pixel(H));
        Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        refresh=ActionButton("刷新设备",389,411,160,Color.FromArgb(39,65,76),cream);
        install=ActionButton("安装并启动",561,411,254,sun,ink);
        refresh.Click+=async (o,e)=>await Check();
        install.Click+=async (o,e)=>await Send();
        KeyPreview=true;KeyDown+=async (o,e)=>{if(e.KeyCode==Keys.F5&&!busy)await Check();};
        Shown+=async (o,e)=>{if(!snapshot)await Check();};
        FormClosing+=(o,e)=>{if(busy&&step==2){
            e.Cancel=MessageBox.Show("正在传输安装包。现在关闭会停止进度检查，是否关闭？","67风云",MessageBoxButtons.YesNo)!=DialogResult.Yes;
        }};
        if(File.Exists(Headset.Package))size=String.Format("{0:F0} MB",new FileInfo(Headset.Package).Length/1000000d);
        if(snapshot)status="请用 USB 数据线连接头显，并在头显内允许 USB 调试。";
        UpdateButtons();
    }
    int Pixel(float v){return (int)Math.Round(v*scale);}
    Button ActionButton(string text,int x,int y,int w,Color bg,Color fg){
        var b=new Button{Text=text,Location=new Point(Pixel(x),Pixel(y)),Size=new Size(Pixel(w),Pixel(49)),
            BackColor=bg,ForeColor=fg,FlatStyle=FlatStyle.Flat,UseVisualStyleBackColor=false,
            Cursor=Cursors.Hand,TabStop=true,Font=new Font("Microsoft YaHei UI",16*scale,FontStyle.Bold,GraphicsUnit.Pixel)};
        b.FlatAppearance.BorderSize=0;
        Controls.Add(b);return b;
    }
    void UpdateButtons(){
        bool ready=!busy&&current!=null&&current.Ready;
        refresh.Enabled=!busy;
        install.Enabled=ready;
        install.BackColor=ready?sun:Color.FromArgb(90,106,107);
        install.Text=busy&&step>=2?step==2?"正在安装…":"正在启动…":"安装并启动";
        Invalidate();
    }
    async Task Check(){
        busy=true;current=null;step=0;
        status="正在检查安装包和 USB 连接";UpdateButtons();
        try{
            var link=await Task.Run(()=>Headset.Find(true));
            current=link;status=link.notice;step=link.Ready?1:0;
        }catch(Exception e){status=e.Message;}
        busy=false;UpdateButtons();
    }
    async Task Send(){
        if(current==null||!current.Ready||busy)return;
        busy=true;step=1;UpdateButtons();
        try{
            var msg=await Task.Run(()=>Headset.Install(current, (n,s)=>{
                if(!IsDisposed&&IsHandleCreated)BeginInvoke((Action)(()=>{step=n;status=s;UpdateButtons();}));
            }));
            step=4;status=msg;current=null;
        }catch(Exception e){status=e.Message;current=null;step=0;}
        busy=false;UpdateButtons();
    }
    void LabelAt(Graphics g,string s,int x,int y,int w,int h,float height,Color color,bool bold=false){
        using(var font=new Font("Microsoft YaHei UI",height,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))
        using(var brush=new SolidBrush(color))
        using(var layout=new StringFormat{LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter}){
            g.DrawString(s,font,brush,new RectangleF(x,y,w,h),layout);
        }
    }
    void Block(Graphics g,int x,int y,int w,int h,Color color){
        using(var pen=new SolidBrush(color))g.FillRectangle(pen,x,y,w,h);
    }
    void Badge(Graphics g){
        using(var shade=new LinearGradientBrush(new Rectangle(0,0,342,H),Color.FromArgb(18,56,67),Color.FromArgb(8,26,35),75f))
            g.FillRectangle(shade,0,0,342,H);
        using(var pen=new Pen(Color.FromArgb(22,142,209,203),1)){
            for(int x=0;x<342;x+=21)g.DrawLine(pen,x,0,x,H);
            for(int y=0;y<H;y+=21)g.DrawLine(pen,0,y,341,y);
        }
        using(var a=new SolidBrush(sun))g.FillEllipse(a,144,87,137,137);
        using(var dark=new SolidBrush(ink))using(var edge=new Pen(mint,3.8f))
        using(var light=new Pen(cream,6f)){
            g.DrawArc(edge,62,79,191,201,205,126);
            g.DrawArc(light,80,72,183,200,217,110);
            g.FillPolygon(dark,new Point[]{new Point(52,159),new Point(93,127),new Point(240,139),new Point(275,171),
                new Point(261,233),new Point(233,248),new Point(168,237),new Point(149,223),new Point(124,232),new Point(79,223),new Point(54,203)});
            g.DrawLines(light,new Point[]{new Point(54,186),new Point(52,159),new Point(93,127),new Point(240,139),new Point(275,171),
                new Point(261,233),new Point(233,248),new Point(168,237),new Point(149,223),new Point(124,232),new Point(79,223),new Point(54,203),new Point(54,186)});
            g.DrawLines(edge,new Point[]{new Point(275,171),new Point(116,158),new Point(93,127)});
            g.DrawLines(edge,new Point[]{new Point(116,158),new Point(104,227)});
            g.DrawEllipse(edge,131,174,19,19);g.DrawEllipse(edge,228,183,19,19);
            g.DrawLine(edge,178,188,198,190);
        }
        LabelAt(g,"P I C O     /     4   U L T R A",33,23,275,35,13,mint,true);
        for(int i=0;i<3;i++)Block(g,38+i*9,303,5,13,i==0?sun:cream);
        LabelAt(g,"67风云",33,315,287,72,52,cream,true);
        LabelAt(g,"威克岛    /    拉斯维加斯大道",36,391,276,30,16,mint,true);
        LabelAt(g,"0.11.0     ·     ARM64"+(size==""?"":"     ·     "+size),36,434,287,28,13,grey);
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);
        var g=e.Graphics;g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
        g.TextRenderingHint=TextRenderingHint.AntiAliasGridFit;
        Badge(g);
        LabelAt(g,"安装到头显",384,25,432,52,29,cream,true);
        LabelAt(g,"离线单机     /     更新保留存档",386,78,428,28,14,grey);
        string[] names={"连接并授权","安装《67风云》","戴上头显试玩"};
        string[] hints={"开启开发者模式与 USB 调试，连接电脑后刷新设备。","点击「安装并启动」，传输期间保持数据线连接。","右手指向，扳机确认。按 Y 查看手柄指南。"};
        for(int i=0;i<3;i++){
            int y=121+i*61;Color hi=(step<=1?0:step==2?1:2)==i?mint:grey;
            LabelAt(g,"0"+(i+1),386,y,48,23,15,hi,true);
            LabelAt(g,names[i],428,y-2,386,26,16,cream,true);
            LabelAt(g,hints[i],428,y+24,390,24,13.5f,grey);
        }
        Block(g,389,316,426,78,card);
        Block(g,389,316,4,78,step==0?sun:mint);
        LabelAt(g,status,407,320,393,69,14.5f,cream);
    }
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetProcessDPIAware();
    [STAThread]
    static int Main(string[] args){
        try{
            string action=args.Length==0?"":args[0];
            if(action=="--check"||action=="--devices"||action=="--install"){
                for(int i=1;i+1<args.Length;i+=2){
                    if(args[i]=="--adb")Headset.Adb=args[i+1];
                    if(args[i]=="--serial")Headset.Target=args[i+1];
                }
                
                Console.SetOut(new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false)){AutoFlush=true});
                Console.SetError(new StreamWriter(Console.OpenStandardError(),new UTF8Encoding(false)){AutoFlush=true});
                var d=Headset.Find(action!="--devices");
                Console.WriteLine("S67_DEVICE package="+d.verified+" device="+(d.serial!=null)+" "+d.notice);
                if(action=="--install")Console.WriteLine(Headset.Install(d,(n,s)=>Console.WriteLine(s)));
                return 0;
            }
            SetProcessDPIAware();
            Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            bool preview=action=="--preview"&&args.Length==2;
            using(var form=new Launcher(preview)){
                if(preview){
                    form.ShowInTaskbar=false;form.Opacity=0;form.Show();
                    using(var frame=new Bitmap(form.Width,form.Height)){
                        form.DrawToBitmap(frame,new Rectangle(Point.Empty,form.Size));
                        frame.Save(args[1],System.Drawing.Imaging.ImageFormat.Png);
                    }
                }else Application.Run(form);
            }
            return 0;
        }catch(Exception e){
            if(args.Length>0)Console.Error.WriteLine(e.Message);
            else MessageBox.Show(e.Message,"67风云");
            return 1;
        }
    }
}
