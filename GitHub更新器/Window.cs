using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;

namespace LocalUpdate {
    static class Program {
        [DllImport("user32.dll")] static extern bool SetProcessDPIAware();

        [STAThread]
        static int Main(string[] args) {
            string dir=args.Length>1?args[1]:AppDomain.CurrentDomain.BaseDirectory;
            if(!Directory.Exists(dir)) return 3;
            string root=UpdateEngine.FindProject(dir);
            if(args.Length>0&&(args[0]=="--check"||args[0]=="--run"||args[0]=="--save-only")) {
                using(var output=new StreamWriter(Console.OpenStandardOutput(),new UTF8Encoding(false))) {
                    output.AutoFlush=true;
                    if(root==null) {output.WriteLine("请选择已克隆的项目目录。");return 3;}
                    var res=new UpdateEngine(root,args[0]=="--check",s=>{},s=>output.WriteLine(s),args[0]=="--save-only").Execute();
                    return res.Status==Outcome.Success?0:(int)res.Status;
                }
            }
            SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            using(var form=new UpdateForm(root)) Application.Run(form);
            return 0;
        }
    }

    sealed class UpdateForm : Form {
        const int W=636,H=409;
        static readonly Color Back=Color.FromArgb(15,22,32), Panel=Color.FromArgb(24,34,47),
            Line=Color.FromArgb(50,66,83), Ink=Color.FromArgb(239,245,249),
            Sub=Color.FromArgb(169,188,206), Teal=Color.FromArgb(91,232,198),
            Gold=Color.FromArgb(255,204,96), Coral=Color.FromArgb(255,139,129);
        readonly float scale;
        readonly Button folder, details, change, action, saves;
        readonly TextBox history;
        readonly Timer timer=new Timer{Interval=50};
        string root;
        int spin;
        bool busy, closeWhenDone;
        UpdateState frame=new UpdateState();

        public UpdateForm(string directory) {
            root=directory;
            Text="GitHub 一键更新"; BackColor=Back; ForeColor=Ink;
            AutoScaleMode=AutoScaleMode.None;
            StartPosition=FormStartPosition.CenterScreen;
            FormBorderStyle=FormBorderStyle.FixedSingle;
            MaximizeBox=false; DoubleBuffered=true;
            using(var g=CreateGraphics()) scale=g.DpiX/96f;
            ClientSize=new Size(U(W),U(H));
            Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            folder=MakeButton("打开目录",125,342,102,39,OpenFolder,false);
            change=MakeButton("切换项目",27,342,90,39,PickFolder,false);
            saves=MakeButton("公开存档",235,342,101,39,()=>{
                try{Process.Start(new ProcessStartInfo("https://github.com/GioGio258/Storm67/tree/saves/storm67"){UseShellExecute=true});}
                catch(Exception e){MessageBox.Show(this,e.Message,Text);}
            },false);
            saves.Visible=false;
            details=MakeButton("查看详情",345,342,111,39,ToggleDetails,false);
            action=MakeButton("检查更新",466,342,143,39,()=>{if(root==null)PickFolder();else BeginUpdate();},true);
            history=new TextBox {ReadOnly=true,Multiline=true,ScrollBars=ScrollBars.Vertical,
                BorderStyle=BorderStyle.None,BackColor=Panel,ForeColor=Ink,WordWrap=true,Visible=false,
                Font=FontAt(U(13),false),MaxLength=1000000};
            history.SetBounds(U(44),U(129),U(548),U(175));Controls.Add(history);
            AcceptButton=action;
            timer.Tick+=delegate{spin=(spin+15)%360;Invalidate(new Rectangle(U(45),U(135),U(76),U(75)));};
            Shown+=delegate {
                if(root!=null) BeginUpdate();
                else {
                    frame.Heading="选择已有的 Git 项目";
                    frame.Note="选择克隆自 GitHub 的文件夹，即可自动检查和更新。";
                    SetActive(false);
                }
            };
        }
        int U(float n) {return (int)Math.Round(n*scale);}
        static Font FontAt(float sz,bool bold) {
            return new Font("Microsoft YaHei UI",sz,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel);
        }
        Button MakeButton(string label,int x,int y,int w,int h,Action onClick,bool primary) {
            var b=new Button {Text=label,Font=FontAt(U(14),true),UseVisualStyleBackColor=false,
                FlatStyle=FlatStyle.Flat,Cursor=Cursors.Hand,BackColor=primary?Teal:Back,
                ForeColor=primary?Back:Ink,TabStop=true};
            b.SetBounds(U(x),U(y),U(w),U(h));
            b.FlatAppearance.BorderSize=primary?0:1;b.FlatAppearance.BorderColor=Line;
            b.FlatAppearance.MouseOverBackColor=primary?Color.FromArgb(127,247,222):Panel;
            b.FlatAppearance.MouseDownBackColor=primary?Color.FromArgb(57,202,172):Line;
            b.Click+=delegate{onClick();};
            Controls.Add(b);return b;
        }
        void OpenFolder() {
            if(root==null||!Directory.Exists(root))return;
            try {Process.Start(new ProcessStartInfo("explorer.exe","\""+root+"\""){UseShellExecute=true});}
            catch(Exception ex){MessageBox.Show(this,ex.Message,Text);}
        }
        void PickFolder() {
            if(busy)return;
            using(var f=new FolderBrowserDialog {Description="请选择已从 GitHub 克隆到本机的项目文件夹",ShowNewFolderButton=false}) {
                if(root!=null)f.SelectedPath=root;
                if(f.ShowDialog(this)!=DialogResult.OK)return;
                string selected=UpdateEngine.FindProject(f.SelectedPath);
                if(selected==null) {
                    MessageBox.Show(this,"这个目录中找不到 .git。请选择已经克隆的仓库，解压的源码包不能直接同步。",
                        Text,MessageBoxButtons.OK,MessageBoxIcon.Information);return;
                }
                root=selected;BeginUpdate();
            }
        }
        void ToggleDetails() {
            history.Visible=!history.Visible;
            details.Text=history.Visible?"返回概览":"查看详情";
            if(history.Visible){history.SelectionStart=0;history.ScrollToCaret();}
            Invalidate();
        }
        void SetActive(bool working) {
            busy=working;
            saves.Visible=frame.Storm&&!busy;
            folder.Enabled=root!=null;change.Enabled=!busy;action.Enabled=!busy;details.Enabled=root!=null;
            action.Text=busy?"更新中…":root==null?"选择项目":frame.Status==Outcome.Success?(frame.Storm?"再次更新":"重新检查"):"重试";
            action.BackColor=busy?Line:Teal;
            if(busy)timer.Start();else timer.Stop();
            Invalidate();
        }
        void BeginUpdate() {
            if(busy)return;
            history.Visible=false;history.Clear();details.Text="查看详情";
            frame=new UpdateState {Folder=root}; SetActive(true);
            history.Text="项目目录  "+root+"\r\n";
#if UPDATER_UI_TEST
            const bool preview=true;
#else
            const bool preview=false;
#endif
            var engine=new UpdateEngine(root,preview,
                s=>BeginInvoke(new Action(delegate{frame=s;Invalidate();})),
                line=>BeginInvoke(new Action(delegate{history.AppendText(line.Replace("\r\n","\n").Replace("\n","\r\n")+"\r\n");})));
            Task.Run(()=> {
                var result=engine.Execute();
                BeginInvoke(new Action(delegate{
                    frame=result;SetActive(false);Text="GitHub 一键更新   ·   "+frame.Heading;
#if UPDATER_UI_TEST
                    using(var b=new Bitmap(Width,Height)){
                        DrawToBitmap(b,new Rectangle(0,0,Width,Height));
                        b.Save(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"window.png"),System.Drawing.Imaging.ImageFormat.Png);
                    }
                    Close();
#endif
                    if(closeWhenDone)Close();
                }));
            });
        }
        protected override void OnFormClosing(FormClosingEventArgs e) {
            if(busy&&e.CloseReason==CloseReason.UserClosing) {
                e.Cancel=true;closeWhenDone=true;
                Text="完成本次操作后自动关闭";
                WindowState=FormWindowState.Minimized;
                return;
            }
            base.OnFormClosing(e);
        }
        protected override void Dispose(bool disposing){if(disposing)timer.Dispose();base.Dispose(disposing);}
        protected override bool ProcessCmdKey(ref Message msg,Keys keyData) {
            if(keyData==Keys.Escape) {if(history.Visible) ToggleDetails();else Close();return true;}
            return base.ProcessCmdKey(ref msg,keyData);
        }
        static void Box(Graphics g,Color c,float x,float y,float w,float h) {
            using(var br=new SolidBrush(c)) g.FillRectangle(br,x,y,w,h);
        }
        static void Dot(Graphics g,Color c,float x,float y,float r) {
            using(var br=new SolidBrush(c))g.FillEllipse(br,x-r,y-r,r*2,r*2);
        }
        static void Label(Graphics g,string text,float x,float y,float w,float h,float size,Color c,bool bold=false,bool center=false) {
            using(var f=FontAt(size,bold))using(var b=new SolidBrush(c))using(var sf=new StringFormat()){
                sf.Alignment=center?StringAlignment.Center:StringAlignment.Near;
                sf.LineAlignment=StringAlignment.Center;sf.Trimming=StringTrimming.EllipsisCharacter;
                sf.FormatFlags=StringFormatFlags.NoWrap;
                g.DrawString(text,f,b,new RectangleF(x,y,w,h),sf);
            }
        }
        static void Tick(Graphics g,Color color,float x,float y,float s) {
            using(var p=new Pen(color,2.5f*s){StartCap=LineCap.Round,EndCap=LineCap.Round,LineJoin=LineJoin.Round})
                g.DrawLines(p,new[]{new PointF(x-6*s,y),new PointF(x-1.5f*s,y+4*s),new PointF(x+6*s,y-5*s)});
        }
        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);Graphics g=e.Graphics;
            g.ScaleTransform(scale,scale);g.SmoothingMode=SmoothingMode.AntiAlias;
            g.TextRenderingHint=TextRenderingHint.ClearTypeGridFit;
            bool success=frame.Status==Outcome.Success, idle=root==null;
            Color accent=frame.Status==Outcome.Error?Coral:frame.Status==Outcome.Blocked?Gold:Teal;
            Label(g,String.IsNullOrEmpty(frame.Project)?"GitHub":frame.Project,25,16,430,37,23,Ink,true);
            Label(g,root??"未选择本地仓库",27,54,455,24,13,Sub);
            if(!String.IsNullOrEmpty(frame.Branch)){
                using(var p=new Pen(Teal,1.7f)){
                    g.DrawLine(p,497,31,497,45);
                    g.DrawBezier(p,497,42,497,37,507,41,507,33);
                    g.DrawEllipse(p,495,27,4,4);g.DrawEllipse(p,495,44,4,4);g.DrawEllipse(p,505,29,4,4);
                }
                Label(g,frame.Branch,518,19,94,33,15,Teal,true);
                Label(g,frame.Revision,492,53,121,24,13,Sub);
            }
            Box(g,Panel,27,100,582,219);Box(g,accent,27,100,3,219);
            if(history.Visible)return;
            Dot(g,Color.FromArgb(30,accent),83,172,33);
            if(success) Tick(g,accent,83,172,2.1f);
            else if(busy) {
                using(var p=new Pen(accent,3.2f){StartCap=LineCap.Round,EndCap=LineCap.Round})
                    g.DrawArc(p,67,156,32,32,spin,264);
            } else Label(g,idle?"+":"!",56,143,54,54,31,accent,true,true);
            Label(g,frame.Heading,134,120,464,41,23,Ink,true);
            var lines=frame.Note.Split('\n');
            Label(g,lines[0],135,163,465,25,14,Sub);
            if(lines.Length>1) Label(g,lines[1],135,190,457,23,13,accent);
            else Label(g,frame.Extra,135,190,455,23,13,accent);
            Box(g,Line,48,232,540,1);
            string[] labels=frame.Storm?new[]{"本地检查","存档备份","覆盖工程","校验资源"}:
                new[]{"本地检查","连接 GitHub","同步文件","校验资源"};
            for(int i=0;i<4;i++) {
                float x=64+i*137;
                bool done=success||i<frame.Stage, current=!idle&&i==frame.Stage;
                Color shade=done?Teal:current?accent:Line;
                Dot(g,shade,x,274,11);
                if(done)Tick(g,Back,x,274,.97f);
                else Label(g,(i+1).ToString(),x-11,263,22,21,12,current?Back:Sub,true,true);
                Label(g,labels[i],x+17,260,104,28,13,current||done?Ink:Sub,false);
            }
        }
    }
}
