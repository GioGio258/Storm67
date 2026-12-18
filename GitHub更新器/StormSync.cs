using System;
using System.IO;
using System.Linq;

namespace LocalUpdate {
    internal sealed partial class UpdateEngine {
        const string Policy="public-save-and-replace";
        static readonly string[] UnitySources={"Assets","Packages","ProjectSettings"};

        // The opt-in lives in .git/config, not in the public repository.
        // Switching to somebody else's project must never upload this user's data.
        bool StormSyncEnabled() {
            if(Exec("config","--local","--get","storm67.updateMode").Text!=Policy)return false;
#if UPDATER_TEST
            if(!Directory.Exists(remoteUrl))throw Stop("测试仅允许本地仓库","不能向网络发送测试存档。");
#else
            if(!String.Equals(state.Project,"GioGio258/Storm67",StringComparison.OrdinalIgnoreCase))
                throw Stop("项目与存档配置不匹配","请核对《67风云》的上游地址。");
#endif
            if(state.Branch!="main"||sourceRef!="refs/heads/main"||remote!="origin"||tracking!="refs/remotes/origin/main")
                throw Stop("当前分支不是 main","存档和覆盖更新仅用于跟踪 origin/main 的 main 分支。");
            CheckDestination();
            return true;
        }
        void CheckDestination() {
            string pushes=Must("remote","get-url","--push","--all",remote);
            if(pushes!=remoteUrl||Must("remote","get-url","--all",remote)!=remoteUrl||
               Exec("config","--bool","--get","remote."+remote+".mirror").Text=="true")
                throw Stop("请检查更新地址","存档要求 origin 只有一个地址，推送和拉取地址必须相同。");
            if(Exec("config","--local","--get","storm67.updateMode").Text!=Policy)
                throw Stop("更新配置已改变","请重新打开更新器。");
        }
        void CheckUnityRoot() {
            var top=Path.GetFullPath(Must("rev-parse","--show-toplevel")).TrimEnd('\\');
            if(!Paths.Equals(top,root.TrimEnd('\\'))||Paths.Equals(top,Path.GetPathRoot(top).TrimEnd('\\')))
                throw Stop("项目路径异常","请从《67风云》的工程根目录运行。");
            foreach(string folder in UnitySources.Concat(new[]{""})) {
                string p=Path.GetFullPath(Path.Combine(root,folder)).TrimEnd('\\');
                if(folder!=""&&!Paths.Equals(Path.GetDirectoryName(p),top))
                    throw Stop("目录超出项目范围",folder);
                if(Directory.Exists(p)&&(File.GetAttributes(p)&FileAttributes.ReparsePoint)!=0)
                    throw Stop("工程目录存在重定向","请检查 "+p);
            }
            foreach(string f in new[]{"ProjectSettings/ProjectVersion.txt","Assets/Editor/StormBuild.cs","Packages/manifest.json"})
                if(Exec("cat-file","-e",target+":"+f).Code!=0)
                    throw Stop("远端工程不完整","缺少 "+f+"，未覆盖本地工程。");
        }
        void SyncStorm(int ahead,int behind) {
            CheckBranch(before);
            CheckUnityRoot();
            CheckDestination();
            if(saveOnly){
                Step(1,"正在公开备份存档","只上传游戏存档，不覆盖工程");
                state.Extra=BackupGame();
                state.Status=Outcome.Success;
                state.Heading="存档检查完成";state.Note="本次未覆盖本地文件。";
                return;
            }
            var files=LargeFiles(target);
            var paths=Must("diff","--no-renames","--name-only","-z",before,target,"--")
                      .Split(new[]{'\0'},StringSplitOptions.RemoveEmptyEntries);
            state.Count=paths.Length;
            log("本机已启用存档备份和远端覆盖。同步后不保留本地提交、已跟踪修改和 Unity 源目录中的未跟踪文件。");
            if(checkOnly) {
                string studio=ReadStudioSave(),prefs=ReadPreferences();
                log("存档预检（未上传）  方案 "+(studio==null?"无":"可读")+"  战绩、配装和设置 "+(prefs==null?"无":"可读"));
                state.Status=Outcome.Success;
                state.Heading="检查完成 · 未执行更新";
                state.Note="更新将先公开存档，再覆盖为 "+Short(target)+"。";
                state.Extra="本地领先 "+ahead+"，落后 "+behind+"，工作区 "+state.Dirty+" 项变动。";
                return;
            }
            if(files.Any(x=>!x.downloaded)) {
                Step(1,"下载地图资源","准备远端版本所需的 Git LFS 文件");
                Must("lfs","fetch","--include=","--exclude=",remote,target);
            }
            Step(1,"正在公开备份存档","开发者方案、战绩、配装和设置 · saves/storm67");
            string saved=BackupGame();
            log(saved);
            CheckBranch(before);
            CheckDestination();
            CheckUnityRoot();
            Step(2,"正在覆盖本地工程","使用 GitHub 的 "+Short(target)+"，不合并本地修改");
            mergeStarted=true;
            // No stash, no merge and no push of the working branch. Git handles
            // files that change type or collide with incoming tracked paths.
            Must("reset","--hard","--no-recurse-submodules",target);
            CheckBranch(target);
            CheckUnityRoot();
            Must(new[]{"clean","-f","-d","--"}.Concat(UnitySources).ToArray());
            state.Revision=Short(target);
            changes.Clear();
            state.Extra=saved;
            Step(3,"校验项目和存档","核对版本、工作区和 Git LFS 资源");
            CheckLargeFiles(files,target);
            CheckBranch(target);
            if(Must("status","--porcelain=v1","--untracked-files=no").Length!=0||
               Must(new[]{"ls-files","--others","--exclude-standard","-z","--"}.Concat(UnitySources).ToArray()).Length!=0)
                throw Stop("部分文件仍有改动","请关闭正在写入工程的程序后重试。");
            state.Heading="更新完成";
            state.Note="工程与 origin/main 一致，当前版本 "+Short(target)+"。";
            state.Status=Outcome.Success;
        }
    }
}
