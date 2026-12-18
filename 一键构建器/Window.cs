using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace StormPlayer {
    internal static class Program {
        [DllImport("user32.dll")]static extern bool SetProcessDPIAware();
        [STAThread]static int Main(string[] args) {
            bool cli=args.Length>0&&(args[0]=="--check"||args[0]=="--run");
            string root=args.Length>1?args[1]:null;
            if(root==null) {
                for(var d=new DirectoryInfo(AppDomain.CurrentDomain.BaseDirectory);d!=null;d=d.Parent)
                    if(File.Exists(Path.Combine(d.FullName,@"Assets\Editor\StormBuild.cs"))) {root=d.FullName;break;}
            }
            if(cli) {
                using(var w=new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false))) {
                    w.AutoFlush=true;
                    if(root==null){w.WriteLine("请指定工程根目录。");return 2;}
                    var b=new Builder(root,(n,t,s)=>w.WriteLine("[{0}/4]  {1}    {2}",n+1,t,s));
                    bool ok=b.Run(args[0]=="--check");
                    w.WriteLine(b.Summary+"    "+b.Info);
                    if(b.Notice!="")w.WriteLine(b.Notice);
                    return ok?0:1;
                }
            }
            SetProcessDPIAware();Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
            if(root==null||!Directory.Exists(root)) {
                using(var picker=new FolderBrowserDialog{Description="选择《67风云》工程根目录，确定后开始构建 Windows 版。",ShowNewFolderButton=false}) {
                    if(picker.ShowDialog()!=DialogResult.OK)return 2;
                    root=picker.SelectedPath;
                }
            }
            using(var form=new BuildForm(Path.GetFullPath(root))) Application.Run(form);
            return 0;
        }
    }
    internal sealed class BuildForm : Form {
        static readonly Color Back=Color.FromArgb(15,22,32), Panel=Color.FromArgb(24,34,47),
            Line=Color.FromArgb(50,66,83), Ink=Color.FromArgb(239,245,249), Sub=Color.FromArgb(169,188,206),
            Mint=Color.FromArgb(91,232,198), Gold=Color.FromArgb(255,211,74), Red=Color.FromArgb(255,146,124);
        readonly string root;
        readonly float scale;
        readonly Button folder,zip,log,again,play;
        readonly Timer timer=new Timer{Interval=80};
        readonly Stopwatch elapsed=new Stopwatch();
        string title="正在准备构建",detail="",version="";
        int step;
        bool busy,ok,exitAtEnd;
        Builder builder;
        int U(int n){return (int)Math.Round(n*scale);}
        static Font Face(float size,bool bold){return new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);}
        public BuildForm(string path) {
            root=path;Text="67风云  ·  一键构建";
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            StartPosition=FormStartPosition.CenterScreen;FormBorderStyle=FormBorderStyle.FixedSingle;
            BackColor=Back;MaximizeBox=false;DoubleBuffered=true;AutoScaleMode=AutoScaleMode.None;
            using(var g=CreateGraphics())scale=g.DpiX/96f;
            ClientSize=new Size(U(668),U(413));
            folder=Make("打开目录",26,96,()=>Open("explorer.exe","/select,\""+Path.Combine(root,Builder.Player)+"\""));
            zip=Make("定位 ZIP",131,94,()=>Open("explorer.exe","/select,\""+Path.Combine(root,Builder.Archive)+"\""));
            log=Make("查看日志",234,96,()=>OpenLog());
            again=Make("重新构建",391,108,StartBuild);
            play=Make("启动游戏",509,133,()=>Open(Path.Combine(root,Builder.Player),""));
            timer.Tick+=delegate{Invalidate(new Rectangle(U(26),U(99),U(616),U(225)));};
            Shown+=delegate{StartBuild();};
        }
        Button Make(string label,int x,int width,Action action) {
            var b=new Button{FlatStyle=FlatStyle.Flat,Text=label,Cursor=Cursors.Hand,Font=Face(U(14),true),
                ForeColor=Ink,BackColor=Back,UseVisualStyleBackColor=false};
            b.FlatAppearance.BorderColor=Line;b.FlatAppearance.MouseOverBackColor=Panel;
            b.SetBounds(U(x),U(346),U(width),U(41));b.Click+=delegate{action();};Controls.Add(b);return b;
        }
        void Open(string file,string args) {
            try{Process.Start(new ProcessStartInfo(file,args){UseShellExecute=true,WorkingDirectory=root});}
            catch(Exception e){MessageBox.Show(this,e.Message,"打开失败",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        }
        void OpenLog() {
            if(File.Exists(builder.Report))Open("notepad.exe","\""+builder.Report+"\"");
            if((busy||!ok)&&File.Exists(builder.EditorLog)&&new FileInfo(builder.EditorLog).Length>0)
                Open("notepad.exe","\""+builder.EditorLog+"\"");
        }
        void ControlsForState() {
            folder.Enabled=!busy&&File.Exists(Path.Combine(root,Builder.Player));
            zip.Enabled=!busy&&File.Exists(Path.Combine(root,Builder.Archive));
            log.Enabled=File.Exists(builder.Report);
            again.Visible=ok;play.Enabled=!busy;
            play.Text=busy?"构建中…":ok?"启动游戏":"重试";
            play.BackColor=busy?Line:Gold;play.ForeColor=Back;play.FlatAppearance.BorderSize=0;
            play.FlatAppearance.MouseOverBackColor=busy?Line:Color.FromArgb(255,225,126);
            Text="67风云  ·  "+(busy?"正在构建":title);
            Invalidate();
        }
        void StartBuild() {
            if(busy)return;
            busy=true;ok=false;step=0;title="正在准备构建";detail="读取工程目录";version="";
            builder=new Builder(root,(n,t,s)=>BeginInvoke(new Action(delegate{
                step=n;title=t;detail=s;version=builder.Version;log.Enabled=true;Invalidate();
            })));
            ControlsForState();elapsed.Restart();timer.Start();
            Task.Run(delegate{
                bool success=false;
                try{success=builder.Run(false);}
                catch(Exception e){builder.Summary="构建未完成";builder.Info=e.Message;}
                BeginInvoke(new Action(delegate{
                    elapsed.Stop();timer.Stop();
                    busy=false;ok=success;title=builder.Summary;detail=builder.Info;version=builder.Version;
                    ControlsForState();
#if BUILD_UI_TEST
                    using(var bmp=new Bitmap(Width,Height)) {
                        DrawToBitmap(bmp,new Rectangle(Point.Empty,Size));
                        bmp.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"window.png"),System.Drawing.Imaging.ImageFormat.Png);
                    }
                    Close();
#endif
                    if(exitAtEnd)Close();
                }));
            });
        }
        protected override void OnFormClosing(FormClosingEventArgs e) {
            if(busy&&e.CloseReason==CloseReason.UserClosing) {
                e.Cancel=true;exitAtEnd=true;Text="构建完成后自动关闭";WindowState=FormWindowState.Minimized;return;
            }
            base.OnFormClosing(e);
        }
        protected override void Dispose(bool disposing){if(disposing)timer.Dispose();base.Dispose(disposing);}
        static void Label(Graphics g,string s,int x,int y,int w,int h,float size,Color color,bool bold=false,bool center=false,bool wrap=false) {
            using(var font=Face(size,bold))using(var b=new SolidBrush(color))
            using(var fmt=new StringFormat{LineAlignment=StringAlignment.Center,Alignment=center?StringAlignment.Center:StringAlignment.Near,
                FormatFlags=wrap?StringFormatFlags.LineLimit:StringFormatFlags.NoWrap,Trimming=StringTrimming.EllipsisCharacter})
                g.DrawString(s,font,b,new RectangleF(x,y,w,h),fmt);
        }
        static void Box(Graphics g,Color c,int x,int y,int w,int h){using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);}
        static void Circle(Graphics g,Color c,int x,int y,int r){using(var b=new SolidBrush(c))g.FillEllipse(b,x-r,y-r,r*2,r*2);}
        static void Tick(Graphics g,Color c,int x,int y,float size){
            using(var p=new Pen(c,2*size){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
                g.DrawLines(p,new[]{new PointF(x-5*size,y),new PointF(x-size,y+4*size),new PointF(x+6*size,y-4*size)});
        }
        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            var g=e.Graphics;g.ScaleTransform(scale,scale);
            g.SmoothingMode=SmoothingMode.AntiAlias;g.TextRenderingHint=TextRenderingHint.ClearTypeGridFit;
            Color accent=busy?Gold:ok?Mint:Red;
            using(var icon=Icon.ToBitmap())g.DrawImage(icon,new Rectangle(23,20,36,36));
            Label(g,"67风云",67,15,101,45,24,Ink,true);
            Box(g,Line,170,27,1,23);
            Label(g,"一键构建",183,19,190,39,19,Ink,true);
            Label(g,root,26,57,433,24,13,Sub);
            Label(g,"Windows x64",499,20,148,33,16,Mint,true,true);
            Label(g,version==""?"Unity":"Unity "+version,489,55,165,25,12.5f,Sub,false,true);
            Box(g,Panel,26,99,616,225);Box(g,accent,26,99,3,225);
            Circle(g,Color.FromArgb(29,accent),82,168,32);
            if(busy) {
                using(var p=new Pen(accent,3.3f){StartCap=LineCap.Round,EndCap=LineCap.Round})
                    g.DrawArc(p,66,152,32,32,(int)(elapsed.ElapsedMilliseconds/4%360),262);
            } else if(ok)Tick(g,accent,82,168,2.3f);
            else Label(g,"!",55,141,54,54,30,accent,true,true);
            Label(g,title,129,117,412,42,22,Ink,true);
            Label(g,elapsed.Elapsed.ToString(@"mm\:ss"),543,119,81,40,16,accent,true,true);
            if(!busy&&!ok) Label(g,detail,130,158,481,68,13.5f,Sub,false,false,true);
            else {
                Label(g,detail,130,162,485,27,14,Sub);
                Label(g,ok?(builder.Notice==""?Builder.Player:builder.Notice):"完成后可直接启动游戏",130,191,485,25,13,accent);
            }
            Box(g,Line,48,236,571,1);
            string[] names={"检查工程","Unity 编译","校验成品","打包发布"};
            for(int i=0;i<4;i++) {
                int x=61+i*145;bool done=ok||i<step,active=i==step;
                Circle(g,done?Mint:active?accent:Line,x,279,11);
                if(done)Tick(g,Back,x,279,1);
                else Label(g,(i+1).ToString(),x-11,268,22,21,12,active?Back:Sub,true,true);
                Label(g,names[i],x+17,265,116,28,13.5f,active||done?Ink:Sub);
            }
        }
    }
}
