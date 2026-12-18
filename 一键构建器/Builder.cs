using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.8")]

namespace StormPlayer {
    internal sealed partial class Builder {
        public const string Player=@"Windows\67风云.exe", Archive="67风云-Windows-x64.zip";
        static readonly string[] Sources={"Assets","ProjectSettings","Packages"};
        static readonly string[] Maps={"Wake.v67","Strip.v67"};
        const string Guide=@"Production\游玩说明.txt";
        readonly Action<int,string,string> show;
        readonly string root, logs;
        readonly Stopwatch watch=new Stopwatch();
        string job,unity;
        public string Version="", Summary="", Info="", Notice="";
        public int Stage;
        public string Report {get;private set;}
        public string EditorLog {get;private set;}
        public Builder(string path,Action<int,string,string> progress) {
            root=Path.GetFullPath(path).TrimEnd('\\');
            logs=Path.Combine(root,@"Logs\Build67");
            Report=Path.Combine(logs,"Build.log");
            EditorLog=Path.Combine(logs,"Unity.log");
            show=progress;
        }
        static string Digest(Stream stream) {
            using(var s=SHA256.Create()) return BitConverter.ToString(s.ComputeHash(stream)).Replace("-","");
        }
        static string Hash(string path) { using(var f=File.OpenRead(path)) return Digest(f); }
        static void Require(bool ok,string message) { if(!ok) throw new InvalidOperationException(message); }
        static void Plain(string path) {
            if((File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0)
                throw new IOException("检测到重定向路径，请检查 "+path);
        }
        static IEnumerable<string> Files(string directory) {
            Plain(directory);
            foreach(var f in Directory.GetFiles(directory)) {Plain(f); yield return f;}
            foreach(var d in Directory.GetDirectories(directory)) foreach(var f in Files(d)) yield return f;
        }
        static void EnsureFolder(string path) {
            Directory.CreateDirectory(path);
            Plain(path);
        }
        void Log(string line) {
            File.AppendAllText(Report,DateTime.Now.ToString("HH:mm:ss")+"  "+line+Environment.NewLine,Encoding.UTF8);
        }
        void Step(int n,string title,string detail) {
            Stage=n; Log(title+"  "+detail); show(n,title,detail);
        }
        string FindUnity() {
            string pf=Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            foreach(var p in new[]{Environment.GetEnvironmentVariable("STORM67_UNITY"),
                Path.Combine(pf,"Unity "+Version,@"Editor\Unity.exe"),
                Path.Combine(pf,@"Unity\Hub\Editor",Version,@"Editor\Unity.exe"),
                Path.Combine(pf,@"Unity\Editor\Unity.exe")}) {
                if(String.IsNullOrWhiteSpace(p)||!Path.IsPathRooted(p)||!File.Exists(p)) continue;
                if((FileVersionInfo.GetVersionInfo(p).ProductVersion??"").Split('_')[0]!=Version) continue;
                if(Directory.Exists(Path.Combine(Path.GetDirectoryName(p),@"Data\PlaybackEngines\WindowsStandaloneSupport"))) return p;
            }
            throw new InvalidOperationException("需要 Unity "+Version+" 和 Windows 构建模块。可用 STORM67_UNITY 指定 Unity.exe。");
        }
        void PlayerClosed() {
            foreach(var p in Process.GetProcessesByName("67风云")) using(p) {
                if(p.HasExited) continue;
                Require(!String.Equals(p.MainModule.FileName,Path.Combine(root,Player),StringComparison.OrdinalIgnoreCase),
                    "请先退出正在运行的 Windows 版《67风云》，再点重试。");
            }
        }
        void Check() {
            Step(0,"检查工程和编辑器","查找匹配的 Unity 版本及两张地图");
            foreach(string file in new[]{@"ProjectSettings\ProjectVersion.txt",@"Packages\manifest.json",
                @"Assets\Editor\StormBuild.cs",@"Assets\Scenes\67风云.unity",Guide})
                Require(File.Exists(Path.Combine(root,file)),"缺少 "+file+"，请检查工程目录或重新同步。");
            Version=Regex.Match(File.ReadAllText(Path.Combine(root,@"ProjectSettings\ProjectVersion.txt")),
                @"(?m)^m_EditorVersion:\s*([\w.]+)").Groups[1].Value;
            Require(Version!="","无法读取工程的 Unity 版本。");
            unity=FindUnity(); Log(unity);
            PlayerClosed();
            for(int i=0;i<Maps.Length;i++) {
                string file=Path.Combine(root,@"Assets\StreamingAssets",Maps[i]);
                string reason=Maps[i]+" 缺失或不完整，请先用一键更新器同步 Git LFS 地图。";
                Require(File.Exists(file)&&new FileInfo(file).Length>10000000,reason);
                using(var r=new BinaryReader(File.OpenRead(file))) {
                    Require(Encoding.ASCII.GetString(r.ReadBytes(4))=="V677" && r.ReadInt32()==i && r.ReadInt32()==1089,reason);
                    r.BaseStream.Seek(-655368,SeekOrigin.End);
                    Require(r.ReadInt32()==-1 && r.ReadInt32()==655360,reason);
                }
            }
            long available=new DriveInfo(Path.GetPathRoot(root)).AvailableFreeSpace;
            Require(available>1200L*1024*1024,"工程所在磁盘空间不足，请腾出至少 1.2 GB 再试。");
        }
        // Work only on saved files. The editor may rewrite icons, scenes and project settings.
        Dictionary<string,string> Snapshot(bool copy) {
            var result=new Dictionary<string,string>(StringComparer.Ordinal);
            foreach(string file in Sources.SelectMany(p=>Files(Path.Combine(root,p))).Concat(new[]{Path.Combine(root,Guide)})) {
                string rel=file.Substring(root.Length+1);
                if(copy) {
                    string dest=Path.Combine(job,rel);
                    Directory.CreateDirectory(Path.GetDirectoryName(dest));
                    File.Copy(file,dest);
                    File.SetAttributes(dest,FileAttributes.Normal);
                    result.Add(rel,Hash(dest));
                } else result.Add(rel,Hash(file));
            }
            return result;
        }
        static string ReadEditorLog(string path,bool final) {
            // Unity's shader workers may keep a write handle briefly after the editor exits.
            for(int retry=0;;retry++) {
                try {
                    using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)) {
                        if(!final) f.Position=Math.Max(0,f.Length-65536);
                        using(var r=new StreamReader(f)) return r.ReadToEnd();
                    }
                } catch(IOException) {
                    if(!final)return "";
                    if(retry==30)throw;
                    Thread.Sleep(200);
                }
            }
        }
        void Compile() {
            Step(1,"启动 Unity "+Version,"在独立目录导入工程，不会改写源文件");
            var psi=new ProcessStartInfo(unity,"-batchmode -nographics -quit -buildTarget Win64 -projectPath \""+job+
                "\" -executeMethod StormBuild.Build -logFile \""+EditorLog+"\"") {
                WorkingDirectory=job,UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden
            };
            int phase=0, code;
            using(var p=Process.Start(psi)) {
                while(!p.WaitForExit(750)) {
                    var tail=ReadEditorLog(EditorLog,false);
                    if(phase<1 && Regex.IsMatch(tail,"[Cc]ompil|ScriptCompilation|[Aa]sset [Pp]ipeline|bee_backend")) {
                        phase=1;Step(1,"正在编译游戏","Unity 正在导入资源并编译 C# 脚本");
                    }
                    if(phase<2 && Regex.IsMatch(tail,"Compiling shader|BuildPlayer|Building Player|PlayerScriptAssemblies")) {
                        phase=2;Step(1,"正在生成 Windows 版本","处理场景、着色器和运行库");
                    }
                }
                code=p.ExitCode;
            }
            var text=ReadEditorLog(EditorLog,true);
            // Asset import can fail before a downstream script reports CS0246.
            var ignored=Regex.Match(text,@"(?im)^The \.meta file (.+?\.meta) does not have a valid GUID\b");
            if(ignored.Success)throw new InvalidOperationException("Unity 跳过了资源，请检查 "+ignored.Groups[1].Value+" 的 GUID。");
            if(code!=0||!Regex.IsMatch(text,@"(?m)^S67_BUILD_OK \d+")) {
                var lines=text.Split(new[]{'\r','\n'},StringSplitOptions.RemoveEmptyEntries);
                string reason=lines.FirstOrDefault(x=>Regex.IsMatch(x,@"error (CS|BC)\d+|Shader error|Unhandled exception",RegexOptions.IgnoreCase))
                    ??lines.FirstOrDefault(x=>Regex.IsMatch(x,"No valid Unity Editor license|license is not active|error executing method|build failed|fatal error|Scripts have compiler errors|not a valid project",RegexOptions.IgnoreCase));
                throw new InvalidOperationException(reason??("Unity 未完成构建，退出码 "+code+"。请查看 Unity 日志。"));
            }
            Log("S67_BUILD_OK   Unity exit="+code);
        }
        string[] Verify(string player) {
            Step(2,"校验游戏文件","检查 x64 程序、运行库、脚本和两张地图");
            var required=new[]{@"67风云.exe","UnityPlayer.dll","UnityCrashHandler64.exe",
                @"67风云_Data\Managed\Assembly-CSharp.dll",@"67风云_Data\globalgamemanagers",
                @"67风云_Data\level0",@"MonoBleedingEdge\EmbedRuntime\mono-2.0-bdwgc.dll"};
            foreach(string rel in required) {
                string file=Path.Combine(player,rel);
                Require(File.Exists(file)&&new FileInfo(file).Length>0,"生成文件缺失或为空  "+rel);
            }
            using(var r=new BinaryReader(File.OpenRead(Path.Combine(player,"67风云.exe")))) {
                r.BaseStream.Position=60;
                r.BaseStream.Position=r.ReadInt32();
                Require(r.ReadUInt32()==0x4550 && r.ReadUInt16()==0x8664,"输出程序不是 Windows x64。");
            }
            foreach(string map in Maps) {
                string h=Hash(Path.Combine(player,@"67风云_Data\StreamingAssets",map));
                Require(h==Hash(Path.Combine(job,@"Assets\StreamingAssets",map)),"地图内容不匹配  "+map);
                Log("SHA-256  "+map+"  "+h);
            }
            File.WriteAllText(Path.Combine(player,"游玩说明.txt"),Regex.Replace(File.ReadAllText(Path.Combine(job,Guide)),@"\r?\n","\r\n"),Encoding.UTF8);
            return Files(player).Select(f=>f.Substring(player.Length+1)).OrderBy(f=>f).ToArray();
        }
        long Package(string dir,string[] files) {
            Step(3,"正在打包分享版","生成包含游戏、地图和游玩说明的 ZIP");
            var ids=new Dictionary<string,string>();
            string path=Path.Combine(job,Archive);
            using(var zip=ZipFile.Open(path,ZipArchiveMode.Create,Encoding.UTF8)) {
                foreach(var rel in files) {
                    string file=Path.Combine(dir,rel), key="67风云/"+rel.Replace('\\','/');
                    if(new FileInfo(file).Length>10000000)
                        Step(3,"正在打包分享版","正在压缩 "+Path.GetFileName(file)+"    ·    "+(ids.Count+1)+" / "+files.Length);
                    ids.Add(key,Hash(file));
                    zip.CreateEntryFromFile(file,key,CompressionLevel.Fastest);
                }
            }
            Step(3,"正在核对压缩包","逐个校验 "+files.Length+" 个文件，确认分享版可以完整解压");
            using(var zip=ZipFile.OpenRead(path)) {
                foreach(var item in zip.Entries) using(var f=item.Open()) {
                    Require(ids[item.FullName]==Digest(f),"ZIP 文件校验失败  "+item.FullName);
                    ids.Remove(item.FullName);
                }
            }
            Require(ids.Count==0,"压缩包缺少文件。");
            return new FileInfo(path).Length;
        }
        // A scene can stop producing a .resS sidecar or a managed dependency.
        // Retire it only if it is byte-for-byte the one shipped in the previous package.
        void RetireOldAssets(string[] files,string backup,Stack<Action> undo) {
            string prev=Path.Combine(root,Archive), folder=Path.Combine(root,"Windows");
            if(!File.Exists(prev)||!Directory.Exists(folder))return;
            Plain(prev);
            var current=new HashSet<string>(files,StringComparer.OrdinalIgnoreCase);
            var obsolete=new List<string>();
            try {
                using(var zip=ZipFile.OpenRead(prev)) {
                    foreach(string file in Files(folder)) {
                        string rel=file.Substring(folder.Length+1);
                        if(current.Contains(rel)||!Regex.IsMatch(rel,@"^67风云_Data\\(Managed\\[^\\]+\.dll|[^\\]+\.(resS|assets|resource))$"))continue;
                        var item=zip.GetEntry("67风云/"+rel.Replace('\\','/'));
                        if(item==null||item.Length!=new FileInfo(file).Length)continue;
                        using(var s=item.Open()) if(Digest(s)==Hash(file)) obsolete.Add(rel);
                    }
                }
            } catch(InvalidDataException) {return;}
            foreach(var rel in obsolete) {
                string file=Path.Combine(folder,rel), old=Path.Combine(backup,"retired",rel);
                Directory.CreateDirectory(Path.GetDirectoryName(old));
                File.Move(file,old);
                undo.Push(delegate{File.Move(old,file);});
                Log("移除已停用的构建资源  "+rel);
            }
        }
        // Swap generated files only. Leave unrelated local files in place. Roll back on a locked file.
        void Publish(string[] files) {
            PlayerClosed();
            var undo=new Stack<Action>();
            string backup=Path.Combine(job,"rollback");
            try {
                RetireOldAssets(files,backup,undo);
                foreach(string rel in files.Select(f=>Path.Combine("Windows",f)).Concat(new[]{Archive})) {
                    string src=Path.Combine(job,rel), dst=Path.Combine(root,rel), old=Path.Combine(backup,rel);
                    var dir=root;
                    foreach(string sub in Path.GetDirectoryName(rel).Split('\\')) {
                        if(sub=="")continue;
                        dir=Path.Combine(dir,sub);EnsureFolder(dir);
                    }
                    if(File.Exists(dst)) {
                        Plain(dst);
                        Directory.CreateDirectory(Path.GetDirectoryName(old));
                        File.Replace(src,dst,old);
                        undo.Push(delegate{File.Replace(old,dst,null);});
                    } else {
                        File.Move(src,dst);
                        undo.Push(delegate{File.Move(dst,src);});
                    }
                }
            } catch(Exception ex) {
                bool failed=false;
                while(undo.Count>0) {
                    try { undo.Pop()(); } catch { failed=true; }
                }
                if(failed) {
                    job=null; // Leave recovery data intact.
                    throw new IOException("还原未完成。原文件保留在 "+backup,ex);
                }
                throw new IOException("无法替换成品，已回退。请关闭游戏和占用文件的程序。"+ex.Message,ex);
            }
        }
        void Build() {
            Check();
            Step(0,"正在准备工程副本","只使用已保存的资源、脚本和项目设置");
            job=Path.Combine(logs,"job-"+Guid.NewGuid().ToString("N"));
            EnsureFolder(job);
            var saved=Snapshot(true);
            // Keep the source digests unchanged for the pre-publish comparison.
            int corrected=InspectMetadata(job,true);
            Compile();
            string dir=Path.Combine(job,"Windows");
            string[] files=Verify(dir);
            long bytes=Package(dir,files);
            var current=Snapshot(false);
            Require(saved.Count==current.Count&&saved.All(k=>current.ContainsKey(k.Key)&&current[k.Key]==k.Value),
                "构建期间工程内容有变动。请保存修改后重新构建。");
            Step(3,"正在发布成品","更新 Windows 目录和 "+Archive);
            Publish(files);
            Summary=corrected==0?"构建完成":"构建完成 · 已修复副本";
            if(corrected>0)Notice="副本修正 "+corrected+" 个 GUID，原工程未改写。详见日志。";
            Info=String.Format("Windows x64    ·    {0} 个文件    ·    ZIP {1:F1} MB",files.Length,bytes/1048576.0);
        }
        void Cleanup() {
            if(job==null||!Directory.Exists(job))return;
            try {
                if(Path.GetDirectoryName(Path.GetFullPath(job))==logs&&Regex.IsMatch(Path.GetFileName(job),@"^job-[a-f0-9]{32}$")) {
                    // After a failed compilation Unity workers can briefly hold
                    // the working directory open even when it is already empty.
                    for(int attempt=0;Directory.Exists(job);attempt++) {
                        try {
                            Plain(logs);Files(job).Count();
                            Directory.Delete(job,true);
                            break;
                        } catch(IOException) {
                            if(attempt>=8)throw;
                            Thread.Sleep(100*(attempt+1));
                        }
                    }
                }
            } catch(Exception e) {Log("临时目录未能移除  "+e.Message);}
        }
        public bool Run(bool checkOnly) {
            bool owns=false,logging=false;
            string key=Digest(new MemoryStream(Encoding.UTF8.GetBytes(root.ToUpperInvariant())));
            // Same project mutex as GitHub一键更新, so sync and build never race.
            using(var mutex=new Mutex(false,@"Local\UpdateGitHub_"+key)) {
                try {
                    try {owns=mutex.WaitOne(0);}catch(AbandonedMutexException){owns=true;}
                    Require(owns,"项目正在更新或构建，请等待另一个窗口完成。");
                    Require(Directory.Exists(root)&&File.Exists(Path.Combine(root,@"Assets\Editor\StormBuild.cs")),"请选择《67风云》工程根目录。");
                    EnsureFolder(Path.Combine(root,"Logs"));EnsureFolder(logs);
                    if(File.Exists(Report))Plain(Report);
                    if(File.Exists(EditorLog))Plain(EditorLog);
                    if(checkOnly) Report=Path.Combine(logs,"Check.log");
                    if(File.Exists(Report))Plain(Report);
                    File.WriteAllText(Report,root+Environment.NewLine,Encoding.UTF8);
                    logging=true;watch.Start();
                    if(checkOnly){
                        Check();
                        int count=InspectMetadata(root,false);
                        Summary="检查通过";
                        Info=count==0?"Unity "+Version+"  ·  Windows x64":"构建时将在副本中修正 "+count+" 个脚本 GUID，详见 Check.log。";
                    }
                    else {File.WriteAllText(EditorLog,"");Build();}
                    if(Notice!="")Log(Notice);
                    Log(Summary+"  "+Info+"  "+watch.Elapsed.ToString(@"mm\:ss"));
                    return true;
                } catch(Exception ex) {
                    Summary="构建未完成";Info=ex.Message;
                    if(logging)try{Log(ex.ToString());}catch(IOException){}
                    return false;
                } finally {
                    if(owns)try{Cleanup();}finally{mutex.ReleaseMutex();}
                }
            }
        }
    }
}
