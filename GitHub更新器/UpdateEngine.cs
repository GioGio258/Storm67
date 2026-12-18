using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;

namespace LocalUpdate {
    internal enum Outcome { Running, Success, Blocked, Error }
    internal sealed class UpdateState {
        internal string Folder, Project = "", Branch = "", Revision = "", Heading = "正在检查项目", Note = "", Extra = "";
        internal int Stage, Dirty, Count;
        internal bool Storm;
        internal Outcome Status;
        internal UpdateState Copy() { return (UpdateState)MemberwiseClone(); }
    }

    internal sealed partial class UpdateEngine {
        static readonly StringComparer Paths = StringComparer.OrdinalIgnoreCase;
        static readonly Encoding Utf8 = new UTF8Encoding(false);
        readonly UpdateState state = new UpdateState();
        readonly Action<UpdateState> report;
        readonly Action<string> log;
        readonly bool checkOnly, saveOnly;
        readonly string root;
        string git, remote, sourceRef, tracking, proxy, gitDir;
        string before, target, remoteUrl;
        bool stormSync;
        bool mergeStarted;
        bool canMatchSnapshot;
        HashSet<string> changes = new HashSet<string>(Paths);
        readonly HashSet<string> incoming = new HashSet<string>(Paths);
        sealed class Problem : Exception {
            internal readonly string Tip;
            internal readonly bool Blocked;
            internal Problem(string heading, string tip, bool blocked) : base(heading) { Tip=tip; Blocked=blocked; }
        }
        static Problem Stop(string title, string tip) { return new Problem(title, tip, true); }
        static Problem Error(string title, string tip) { return new Problem(title, tip, false); }

        public UpdateEngine(string directory, bool preview, Action<UpdateState> progress, Action<string> output, bool onlySave=false) {
            root=state.Folder=Path.GetFullPath(directory);
            checkOnly=preview; saveOnly=onlySave; report=progress; log=output;
        }
        internal static string FindProject(string path) {
            for(var d=new DirectoryInfo(path); d!=null; d=d.Parent) {
                string marker=Path.Combine(d.FullName,".git");
                if(File.Exists(marker)||Directory.Exists(marker)) return d.FullName;
            }
            return null;
        }
        static string FindGit() {
            var bases=new[] { Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs") };
            foreach(string dir in bases) {
                if(String.IsNullOrWhiteSpace(dir)) continue;
                string exe=Path.Combine(dir,"Git","cmd","git.exe");
                if(File.Exists(exe)) return exe;
            }
            foreach(string item in (Environment.GetEnvironmentVariable("PATH")??"").Split(';')) {
                string dir=item.Trim().Trim('"');
                if(!Path.IsPathRooted(dir)) continue;
                string exe=Path.Combine(dir,"git.exe");
                if(File.Exists(exe)) return exe;
            }
            throw Error("找不到 Git","请安装 Git for Windows 和 Git LFS，然后重新打开更新器。");
        }
        void Step(int stage,string title,string note) {
            state.Stage=stage; state.Heading=title; state.Note=note;
            report(state.Copy()); log(title+"  "+note);
        }
        static string Short(string id) { return id.Length>8?id.Substring(0,8):id; }
        static string Clean(string text) {
            string clean=Regex.Replace(text,@"(?i)https?://[^\s'""<>]+","[远程地址]");
            clean=Regex.Replace(clean,@"(?i)(gh[pousr]_[A-Za-z0-9_]+|github_pat_[A-Za-z0-9_]+)","[凭据]");
            return clean.Length>2400?clean.Substring(clean.Length-2400):clean;
        }
        static string Quote(string arg) {
            var b=new StringBuilder("\""); int slash=0;
            foreach(char c in arg) {
                if(c=='\\') { slash++; continue; }
                b.Append('\\',c=='"'?2*slash+1:slash).Append(c); slash=0;
            }
            return b.Append('\\',2*slash).Append('"').ToString();
        }
        sealed class Command {
            internal string Text, Detail;
            internal int Code;
        }
        Command Exec(params string[] args) { return WithInput(null,args); }
        Command WithInput(string input, params string[] args) {
            var psi=new ProcessStartInfo {
                FileName=git, WorkingDirectory=root, UseShellExecute=false, CreateNoWindow=true,
                RedirectStandardOutput=true, RedirectStandardError=true, RedirectStandardInput=true,
                StandardOutputEncoding=Utf8, StandardErrorEncoding=Utf8,
                Arguments="-c core.quotepath=false -c http.lowSpeedLimit=64 -c http.lowSpeedTime=60 "+
                    "-c lfs.activitytimeout=120 -c lfs.transfer.maxretries=2 "+
                    (proxy!=null?"-c http.version=HTTP/1.1 ":"")+String.Join(" ",args.Select(Quote))
            };
            // Never let a surrounding shell redirect an update to a different index or work tree.
            foreach(string key in new[]{"GIT_DIR","GIT_WORK_TREE","GIT_INDEX_FILE","GIT_COMMON_DIR",
                    "GIT_OBJECT_DIRECTORY","GIT_ALTERNATE_OBJECT_DIRECTORIES","GIT_LFS_SKIP_SMUDGE","GIT_LFS_SKIP_DOWNLOAD_ERRORS"})
                psi.EnvironmentVariables.Remove(key);
            psi.EnvironmentVariables["GIT_TERMINAL_PROMPT"]="0";
            psi.EnvironmentVariables["GCM_INTERACTIVE"]="never";
            psi.EnvironmentVariables["LC_ALL"]="C";
            if(proxy!=null) psi.EnvironmentVariables["HTTPS_PROXY"]=proxy;
            using(var p=Process.Start(psi)) {
                var stdout=p.StandardOutput.ReadToEndAsync();
                var stderr=p.StandardError.ReadToEndAsync();
                using(var pipe=p.StandardInput.BaseStream) {
                    if(input!=null) {
                        byte[] bytes=Utf8.GetBytes(input);
                        pipe.Write(bytes,0,bytes.Length);
                    }
                }
                p.WaitForExit();
                return new Command { Text=stdout.Result.TrimEnd('\n','\r'), Code=p.ExitCode, Detail=stderr.Result.Trim() };
            }
        }
        string Must(params string[] args) {
            Command result=Exec(args);
            if(result.Code==0) return result.Text;
            log("Git "+args[0]+"  ·  "+result.Code+Environment.NewLine+Clean(result.Detail+"\n"+result.Text));
            if(args[0]=="fetch") throw Error("没有连上远程分支","请检查网络、GitHub 登录状态和分支名称，再点重试。");
            if(args[0]=="lfs") throw Error("大文件同步未完成","请确认 Git LFS 已安装、网络可用。详情中有 Git 返回的原因。");
            if(args[0]=="reset"||args[0]=="clean") throw Stop("本地覆盖未完成","请关闭占用项目文件的程序后重试。");
            if(args[0]=="merge") throw Stop("Git 未能完成更新","可能有文件被占用或与本地内容重叠。请查看详情并处理后重试。");
            throw Error("Git 操作未完成","请查看详情，确认目录权限、仓库状态及 Git 版本。");
        }
        void CheckBusy() {
            // REBASE_HEAD can outlive a completed rebase. The state directories identify a live one.
            foreach(string name in new[]{"index.lock","MERGE_HEAD","CHERRY_PICK_HEAD","REVERT_HEAD",
                        "rebase-merge","rebase-apply","BISECT_START","sequencer"}) {
                string f=Path.Combine(gitDir,name);
                if(!File.Exists(f)&&!Directory.Exists(f)) continue;
                log("检测到 Git 操作标记  "+name);
                if(name=="index.lock") throw Stop("Git 索引已锁定","请等待其他 Git 操作结束后重试。");
                if(name=="rebase-merge"||name=="rebase-apply")
                    throw Stop("Git 操作尚未结束","请用 git status 查看变基或补丁进度，处理完成后重试。");
                throw Stop("仓库有操作尚未结束","请用 git status 查看进度，处理完成后重试。");
            }
            if(Must("ls-files","--unmerged","-z").Length!=0)
                throw Stop("存在未解决的文件冲突","请用 git status 查看冲突文件，解决后重试。");
        }
        void ConfigureRemote() {
            var branch=Exec("symbolic-ref","--quiet","HEAD");
            if(branch.Code!=0||!branch.Text.StartsWith("refs/heads/",StringComparison.Ordinal))
                throw Stop("未切换到本地分支","请先在 Git 中切换到要更新的分支。");
            state.Branch=branch.Text.Substring(11);
            var fields=Must("for-each-ref","--format=%(refname)%09%(upstream:remotename)%09%(upstream:remoteref)%09%(upstream)",branch.Text)
                .Split('\n').Select(x=>x.TrimEnd('\r').Split('\t')).FirstOrDefault(x=>x[0]==branch.Text);
            if(fields==null||fields.Length!=4||!Regex.IsMatch(fields[1],@"^[\w.][\w./-]*$")||
               !fields[2].StartsWith("refs/heads/")||!fields[3].StartsWith("refs/remotes/"))
                throw Stop("分支没有关联远端","先用 Git 设置当前分支要跟踪的远端分支，再重新检查。");
            remote=fields[1];sourceRef=fields[2];tracking=fields[3];
            string url=remoteUrl=Must("remote","get-url",remote);
            var match=Regex.Match(url,@"^(?:https://github\.com/|git@github\.com:|ssh://git@github\.com/)([\w.-]+/[\w.-]+?)(?:\.git)?/?$",RegexOptions.IgnoreCase);
            if(!match.Success) {
#if UPDATER_TEST
                if(!Directory.Exists(url)) throw Stop("测试远端不可用","请检查测试目录。");
                state.Project="测试 / 本地仓库";
#else
                throw Stop("当前远端不是常规 GitHub 地址","请检查关联仓库。支持 github.com 的 HTTPS 和 SSH 地址。");
#endif
            } else state.Project=match.Groups[1].Value;
            log(state.Project+"   "+state.Branch+"  →  "+remote+"/"+sourceRef.Substring(11));
            if(url.StartsWith("https://",StringComparison.OrdinalIgnoreCase)&&
               String.IsNullOrEmpty(Environment.GetEnvironmentVariable("HTTPS_PROXY"))&&
               String.IsNullOrEmpty(Environment.GetEnvironmentVariable("ALL_PROXY"))&&
               Exec("config","--get-urlmatch","http.proxy",url).Code!=0&&
               Exec("config","--get","remote."+remote+".proxy").Code!=0) {
                try {
                    var dest=new Uri(url); var route=WebRequest.GetSystemWebProxy();
                    if(route!=null&&!route.IsBypassed(dest)) {
                        var server=route.GetProxy(dest);
                        if(server!=null&&server!=dest&&server.UserInfo.Length==0&&
                           (server.Scheme=="http"||server.Scheme=="https")) {
                            proxy=server.AbsoluteUri;log("本次连接沿用 Windows 系统代理。");
                        }
                    }
                } catch(WebException){ log("无法读取系统代理，使用 Git 默认网络设置。"); }
            }
        }
        void ReadChanges() {
            var list=Must("status","--porcelain=v1","-z","--untracked-files=all","--no-renames");
            var entries=list.Split(new[]{'\0'},StringSplitOptions.RemoveEmptyEntries);
            changes=new HashSet<string>(entries.Select(s=>s.Substring(3)),Paths);
            // Only plain unstaged edits and untracked additions can represent a copied snapshot.
            canMatchSnapshot=changes.Count==entries.Length && entries.All(s=>
                s.StartsWith("?? ",StringComparison.Ordinal) ||
                (s.StartsWith(" M ",StringComparison.Ordinal)&&incoming.Contains(s.Substring(3))));
            state.Dirty=changes.Count;
            state.Extra=state.Dirty==0?"工作区干净":(stormSync?"检测到 ":"保留 ")+state.Dirty+" 项本地改动";
        }
        static HashSet<string> ParentPaths(IEnumerable<string> names) {
            var set=new HashSet<string>(Paths);
            foreach(var name in names) for(int i=name.IndexOf('/');i>0;i=name.IndexOf('/',i+1)) set.Add(name.Substring(0,i));
            return set;
        }
        void CheckBranch(string expected) {
            CheckBusy();
            if(Must("symbolic-ref","--quiet","HEAD")!="refs/heads/"+state.Branch||
                Must("rev-parse","--verify","HEAD")!=expected||Must("rev-parse","--verify",tracking)!=target)
                throw Stop("检查期间分支发生变化","请等待其他 Git 操作完成后重新检查。");
        }
        bool PlainIndex() {
            return Exec("diff","--cached","--quiet","--no-ext-diff","--ita-visible-in-index",before,"--").Code==0 &&
                Must("ls-files","-v","-z").Split(new[]{'\0'},StringSplitOptions.RemoveEmptyEntries)
                    .All(s=>s.StartsWith("H ",StringComparison.Ordinal));
        }
        string MatchingSnapshot(List<string> paths) {
            if(!canMatchSnapshot || paths.Any(p=>!incoming.Contains(p)||!changes.Contains(p)) || !PlainIndex()) return null;
            foreach(string path in paths) {
                string file=Path.Combine(root,path);
                if(!File.Exists(file)||(File.GetAttributes(file)&FileAttributes.ReparsePoint)!=0) return null;
            }
            // Hash with Git's clean filters (including line endings). No -w, no git add.
            var ids=new Dictionary<string,string>(StringComparer.Ordinal);
            for(int i=0;i<paths.Count;) {
                var args=new List<string>{"hash-object","--"};
                int n=0;
                while(i<paths.Count && n<12000) { n+=paths[i].Length+3; args.Add(paths[i++]); }
                var result=Exec(args.ToArray());
                var hashes=result.Text.Split('\n');
                if(result.Code!=0||hashes.Length!=args.Count-2) return null;
                for(int k=0;k<hashes.Length;k++) ids.Add(args[k+2],hashes[k].TrimEnd('\r'));
            }
            // Require one full, reachable snapshot. Never mix files from different revisions.
            var history=Must("rev-list","--first-parent","--ancestry-path","--max-count=32",before+".."+target);
            foreach(string line in history.Split(new[]{'\n'},StringSplitOptions.RemoveEmptyEntries)) {
                string revision=line.TrimEnd('\r');
                var diff=Must("diff","--raw","--no-abbrev","--no-renames","--no-ext-diff","-z",before,revision,"--")
                    .Split(new[]{'\0'},StringSplitOptions.RemoveEmptyEntries);
                if(diff.Length!=2*ids.Count) continue;
                bool equal=true;
                for(int i=0;i<diff.Length;i+=2) {
                    var info=diff[i].Split(' ');
                    string id;
                    if(info.Length!=5||info[1]!="100644"||
                       !((info[0]==":100644"&&info[4]=="M")||(info[0]==":000000"&&info[4]=="A"))||
                       !ids.TryGetValue(diff[i+1],out id)||info[3]!=id) {equal=false;break;}
                }
                if(equal && Exec("merge-base","--is-ancestor",before,revision).Code==0) return revision;
            }
            return null;
        }
        string Preflight(string expected, bool allowSnapshot) {
            CheckBranch(expected);
            ReadChanges();
            var parents=ParentPaths(incoming);
            var hit=changes.Where(p=>incoming.Contains(p)||parents.Contains(p)).Concat(
                ParentPaths(changes).Where(incoming.Contains)).Distinct(Paths).OrderBy(p=>p).ToList();
            if(hit.Count!=0) {
                if(allowSnapshot) {
                    var match=MatchingSnapshot(hit);
                    if(match!=null) {
                        log(hit.Count+" 个重叠文件均与远端提交 "+Short(match)+" 一致，已核对路径和内容。");
                        return match;
                    }
                }
                log("与远端重叠的路径\n"+String.Join("\n",hit.Select(p=>"  "+p)));
                throw Stop("已暂停，保留本地修改",hit.Count+" 处改动与更新重叠。点「查看详情」核对，保留或合并后重试。\n"+hit[0]);
            }
            return null;
        }
        void FastForward(string revision) {
            Must("merge","--ff-only","--no-autostash","--no-overwrite-ignore","--no-edit","--no-stat",revision);
        }
        void AlignSnapshot(string revision) {
            CheckBranch(before);
            if(!PlainIndex()) throw Stop("暂存区已变化","已停止对齐，请检查本地改动。");
            // Two-tree index merge only. -i, without -u, never checks out or removes working files.
            Must("read-tree","-i","-m",before,revision);
            try {
                CheckBranch(before);
                FastForward(revision);
            } catch {
                // Undo only our own index preparation if the fast-forward did not move HEAD.
                if(Exec("symbolic-ref","--quiet","HEAD").Text=="refs/heads/"+state.Branch &&
                   Exec("rev-parse","HEAD").Text==before &&
                   Exec("diff","--cached","--quiet","--no-ext-diff",revision,"--").Code==0)
                    Must("read-tree","-i","-m",revision,before);
                throw;
            }
            state.Revision=Short(revision);
            log("已对齐已有文件的版本记录  "+revision);
            Preflight(revision,false);
        }
        sealed class LargeFile {
            public string name {get;set;}
            public string oid {get;set;}
            public long size {get;set;}
            public bool downloaded {get;set;}
        }
        sealed class LfsIndex { public LargeFile[] files {get;set;} }
        LargeFile[] LargeFiles(string revision) {
            if(Exec("lfs","version").Code!=0) {
                var attributes=Exec("grep","-Il","filter=lfs",revision,"--",".gitattributes","**/.gitattributes");
                if(attributes.Code==1) return new LargeFile[0];
                throw Error("需要 Git LFS","请安装 Git LFS 后重新运行，确保下载完整的大文件。");
            }
            var json=Must("lfs","ls-files","--json","--include=","--exclude=",revision);
            var list=new JavaScriptSerializer{MaxJsonLength=Int32.MaxValue}.Deserialize<LfsIndex>(json);
            if(list==null) throw Error("无法读取大文件清单","请检查 Git LFS 版本。");
            return list.files??new LargeFile[0];
        }
        string SafeFile(LargeFile file) {
            string path=Path.GetFullPath(Path.Combine(root,file.name));
            if(!path.StartsWith(root.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase)||
               file.name.Split('/').Any(s=>s==".."||s=="."||s.Contains(":"))||
               !Regex.IsMatch(file.oid,@"^[a-f0-9]{64}$")) throw Error("大文件路径或校验值无效","请检查 Git LFS 清单。");
            return path;
        }
        static bool Pointer(string path,LargeFile file) {
            if(!File.Exists(path)||new FileInfo(path).Length>1024) return false;
            var text=File.ReadAllText(path).Replace("\r\n","\n").TrimEnd('\n');
            return text=="version https://git-lfs.github.com/spec/v1\noid sha256:"+file.oid+"\nsize "+file.size;
        }
        void CheckLargeFiles(LargeFile[] files, string revision) {
            int verified=0, skipped=0, stubs=0;
            foreach(var file in files) {
                if(changes.Contains(file.name)) {log("保留本地变更  "+file.name);skipped++;continue;}
                string path=SafeFile(file);
                if(Pointer(path,file)) {
                    if(checkOnly) {stubs++; log("需要还原  "+file.name);continue;}
                    if(file.name.IndexOfAny(new[]{'*','?','[',']','!','#','\\'})>=0)
                        throw Stop("大文件名包含特殊字符","请手动检查 Git LFS 文件。");
                    if(!file.downloaded) Must("lfs","fetch","--include=","--exclude=",remote,revision);
                    if(Must("rev-parse","HEAD")!=revision) throw Stop("版本发生变化","请重新检查。");
                    Must("lfs","checkout","--",file.name);
                }
                using(var sha=SHA256.Create()) using(var stream=File.OpenRead(path)) {
                    var actual=BitConverter.ToString(sha.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
                    if(file.size!=stream.Length||actual!=file.oid)
                        throw Error("大文件校验未通过","未覆盖文件，请检查本地内容后重试。\n"+file.name);
                    log("SHA-256 通过  "+file.name+"  ·  "+file.size.ToString("N0")+" 字节");
                }
                verified++;
            }
            if(verified>0) state.Extra+="    ·    "+verified+" 个大文件已验证";
            if(skipped>0) state.Extra+="    ·    跳过 "+skipped+" 个本地改动";
            if(stubs>0) state.Extra+="    ·    "+stubs+" 个文件待还原";
        }
        void Run() {
            Step(0,"检查本地项目","核对分支和工作区状态");
            git=FindGit();
            if(FindProject(root)!=root) throw Stop("请选择已克隆的项目","请定位到包含 .git 的项目根目录。解压的源码包没有 Git 历史。");
            gitDir=Must("rev-parse","--absolute-git-dir");
            CheckBusy();
            ConfigureRemote();
            stormSync=StormSyncEnabled();
            if(saveOnly&&!stormSync)throw Stop("未启用公开存档","请先在指定的 Storm67 工程启用此功能。");
            state.Storm=stormSync;
            before=Must("rev-parse","--verify","HEAD");
            state.Revision=Short(before);
            ReadChanges();
            log("本地版本  "+before+"  ·  "+state.Extra);
            Step(1,"正在连接 GitHub","检查 "+remote+"/"+sourceRef.Substring(11)+" 的最新提交");
            Must("fetch","--no-tags","--no-recurse-submodules","--no-auto-maintenance","--no-write-fetch-head",remote,sourceRef+":"+tracking);
            target=Must("rev-parse","--verify",tracking);
            log("远端版本  "+target);
            string[] counts=Must("rev-list","--left-right","--count",before+"..."+target).Split('\t');
            int ahead=Int32.Parse(counts[0]),behind=Int32.Parse(counts[1]);
            log("本地领先 "+ahead+" 个提交，落后 "+behind+" 个提交。");
            if(stormSync){SyncStorm(ahead,behind);return;}
            state.Stage=2;
            if(ahead>0&&behind>0)
                throw Stop("本地与远端各有新提交","已保留两边的历史。请先在 Git 中处理分叉，再重新检查。");
            bool update=behind>0;
            if(update) {
                foreach(var path in Must("diff","--no-renames","--name-only","-z",before,target,"--")
                    .Split(new[]{'\0'},StringSplitOptions.RemoveEmptyEntries)) incoming.Add(path);
                Preflight(before,true);
                state.Count=incoming.Count;
            }
            Step(2,update?"准备更新 "+behind+" 个提交":"已核对提交记录",
                update?incoming.Count+" 个文件有变化，检查本地内容与大文件依赖":"检查大文件是否完整");
            var revision=update?target:before;
            var assets=LargeFiles(revision);
            if(update&&checkOnly) {
                state.Status=Outcome.Success;state.Heading="有 "+behind+" 个新提交";
                state.Note="可快进至 "+Short(target)+"，涉及 "+incoming.Count+" 个文件。本次仅检查。";
                return;
            }
            if(update) {
                if(assets.Any(f=>!f.downloaded)) {
                    Step(2,"正在下载大文件","下载完成后再更新项目");
                    Must("lfs","fetch","--include=","--exclude=",remote,revision);
                }
                var snapshot=Preflight(before,true);
                mergeStarted=true;
                if(snapshot!=null) {
                    Step(2,"正在对齐版本记录","本地内容与远端提交 "+Short(snapshot)+" 一致");
                    AlignSnapshot(snapshot);
                }
                if(snapshot!=target) {
                    Step(2,"正在更新项目",Short(snapshot??before)+"  →  "+Short(target)+"    ·    "+incoming.Count+" 个文件");
                    FastForward(target);
                }
            }
            if(Must("rev-parse","HEAD")!=revision||Must("symbolic-ref","--quiet","HEAD")!="refs/heads/"+state.Branch)
                throw Stop("版本已变化","有其他操作修改了仓库，请重新检查。");
            state.Revision=Short(revision);
            Step(3,"校验项目文件",assets.Length>0?"逐个核对 "+assets.Length+" 个 Git LFS 文件的 SHA-256":"核对当前提交");
            CheckLargeFiles(assets,revision);
            state.Heading=update?"更新完成":ahead>0?"本地版本领先":"已是最新版本";
            state.Note=update?"已同步 "+behind+" 个提交，共 "+incoming.Count+" 个文件。":
                ahead>0?"有 "+ahead+" 个本地提交未推送，已保留全部本地历史。":"当前提交与 GitHub 一致。";
            state.Status=Outcome.Success;
        }
        internal UpdateState Execute() {
            try {
                string id;
                using(var sha=SHA256.Create()) id=BitConverter.ToString(sha.ComputeHash(Utf8.GetBytes(root.ToUpperInvariant()))).Replace("-","");
                using(var guard=new Mutex(false,@"Local\UpdateGitHub_"+id)) {
                    bool owns;
                    try {owns=guard.WaitOne(0);} catch(AbandonedMutexException){owns=true;}
                    if(!owns) throw Stop("项目正在更新","请查看已经打开的更新窗口。");
                    try {Run();}finally{guard.ReleaseMutex();}
                }
            } catch(Problem ex) {
                state.Heading=ex.Message; state.Note=ex.Tip;
                state.Status=ex.Blocked?Outcome.Blocked:Outcome.Error;
            } catch(Exception ex) {
                log(Clean(ex.Message));state.Status=Outcome.Error;
                state.Heading="更新未完成"; state.Note="请查看详情，检查 Git 及文件访问权限后重试。";
            }
            if(state.Status!=Outcome.Success&&mergeStarted) {
                try {
                    string actual=Must("rev-parse","HEAD");
                    state.Revision=Short(actual);
                    if(actual!=before) state.Note="版本已变为 "+Short(actual)+"，请查看详情并重新校验。";
                    log("操作后版本  "+actual);
                } catch(Exception){log("无法确认当前版本，请检查 git status。");}
            }
            log(state.Heading+"  "+state.Note+"\n"+state.Extra);
            report(state.Copy());return state;
        }
    }
}
