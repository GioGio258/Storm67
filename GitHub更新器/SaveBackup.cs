using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;

namespace LocalUpdate {
    internal sealed partial class UpdateEngine {
        const string SaveBranch="refs/heads/saves/storm67";
        const string SaveTracking="refs/remotes/origin/saves/storm67";
        const string StudioFile="67Studio.json", PrefsFile="PlayerPrefs.json";
        static readonly Regex PreferenceName=new Regex(
            @"^(?<key>wins|rounds|record|regions|honors|graphics|fpsLimit67|lockVehicle67|sensitivity|fov|master|music|shake|main67\.[0-3]|(?:sight67|stockSight67)\.[A-Za-z0-9_-]{1,48}(?:\.(?:size|mark|tint))?)_h[0-9]{1,10}$");
        static readonly UTF8Encoding StrictUtf8=new UTF8Encoding(false,true);
        static bool PlainValue(object data) {
            // The only strings in the studio schema are internal lot IDs.
            var obj=data as Dictionary<string,object>;
            if(obj!=null)return obj.All(k=>Regex.IsMatch(k.Key,@"^[a-zA-Z][a-zA-Z0-9]*$")&&PlainValue(k.Value));
            var list=data as object[];
            if(list!=null)return list.All(PlainValue);
            var text=data as string;
            return text==null||Regex.IsMatch(text,@"^(?:district|(?:lot|post|span|section)\.[0-9.-]+)$");
        }
        string ReadStudioSave() {
#if UPDATER_TEST
            var dir=Path.Combine(root,".git","fixture");
#else
            var dir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                                 @"AppData\LocalLow\Block World\67风云");
#endif
            var path=Path.Combine(dir,StudioFile);
            try {
                if(((File.GetAttributes(dir)|File.GetAttributes(path))&FileAttributes.ReparsePoint)!=0)
                    throw Stop("存档路径异常","开发者方案不能是链接，未上传。");
                string data;
                using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read)) {
                    if(stream.Length>12000000)throw Stop("开发者方案过大","请检查 67Studio.json。");
                    using(var reader=new StreamReader(stream,StrictUtf8,true))data=reader.ReadToEnd();
                }
                var json=new JavaScriptSerializer{MaxJsonLength=12000000,RecursionLimit=32};
                var obj=json.DeserializeObject(data) as Dictionary<string,object>;
                var keys=new[]{"version","rules","parts","wake","strip"};
                if(obj==null||!obj.ContainsKey("rules")||!obj.ContainsKey("version")||
                   obj.Keys.Except(keys).Any()||!Object.Equals(obj["version"],1)||
                   !(obj["rules"] is Dictionary<string,object>)||!PlainValue(obj))
                    throw Stop("开发者方案格式异常","无法确认 67Studio.json 的字段，未上传，未覆盖工程。");
                return data;
            } catch(FileNotFoundException){return null;}
              catch(DirectoryNotFoundException){return null;}
        }
        string ReadPreferences() {
            var json=new JavaScriptSerializer();
            var rows=new List<string>();
            Action<string,object> collect=(name,raw)=>{
                var match=PreferenceName.Match(name);
                if(!match.Success)return;
                string key=match.Groups["key"].Value;
                string kind;object value;
                if(Regex.IsMatch(key,@"^(sight67|stockSight67)\.[^.]+$")) {
                    kind="string";
                    if(!(raw is byte[])||((byte[])raw).Length>256)throw new InvalidDataException("瞄具记录无效");
                    string id=StrictUtf8.GetString((byte[])raw).TrimEnd('\0');
                    if(!Regex.IsMatch(id,@"\A[a-zA-Z0-9_.-]*\z"))throw new InvalidDataException("瞄具编号无效");
                    value=id;
                } else {
                    if(Regex.IsMatch(key,@"^(sensitivity|fov|master|music|shake)$")) {
                        kind="float";
                        // Unity Windows writes some REG_DWORD preferences with
                        // eight bytes. RegistryKey returns those as an Int64.
                        double n;
                        if(raw is long)n=BitConverter.Int64BitsToDouble((long)raw);
                        else if(raw is int)n=BitConverter.ToSingle(BitConverter.GetBytes((int)raw),0);
                        else throw new InvalidDataException("浮点设置格式无效 "+key);
                        if(double.IsInfinity(n)||double.IsNaN(n))throw new InvalidDataException("游戏设置无效 "+key);
                        value=n;
                    }else{
                        if(!(raw is int))throw new InvalidDataException("游戏数值格式无效 "+key);
                        kind="int";value=raw;
                    }
                }
                rows.Add("    "+json.Serialize(new{key,kind,value,registryName=name}));
            };
#if UPDATER_TEST
            string fixture=Path.Combine(root,".git","fixture","prefs.txt");
            if(File.Exists(fixture))foreach(string row in File.ReadAllLines(fixture)) {
                var item=row.Split('=');
                collect(item[0],item[1].StartsWith("#")?(object)Int32.Parse(item[1].Substring(1)):
                    item[1].StartsWith("@")?(object)Int64.Parse(item[1].Substring(1)):Utf8.GetBytes(item[1]));
            }
#else
            using(var prefs=Registry.CurrentUser.OpenSubKey(@"Software\Block World\67风云",false)){
                if(prefs!=null)foreach(string name in prefs.GetValueNames().Where(n=>PreferenceName.IsMatch(n)))
                    collect(name,prefs.GetValue(name,null,RegistryValueOptions.DoNotExpandEnvironmentNames));
            }
#endif
            if(rows.Count==0)return null;
            rows.Sort(StringComparer.Ordinal);
            return "{\n  \"version\": 1,\n  \"preferences\": [\n"+String.Join(",\n",rows)+"\n  ]\n}\n";
        }
        static string ObjectId(string value) {
            if(!Regex.IsMatch(value,@"\A(?:[0-9a-f]{40}|[0-9a-f]{64})\z"))
                throw Error("存档版本异常","未覆盖本地工程，请重试。");
            return value;
        }
        string SaveObject(string data,params string[] args) {
            var result=WithInput(data,args);
            if(result.Code!=0)throw Error("写入存档对象失败","请检查 Git 权限及磁盘空间。");
            return ObjectId(result.Text);
        }
        string RemoteSave() {
            var result=Exec("ls-remote","--heads",remote,SaveBranch);
            if(result.Code!=0)throw Error("无法检查存档分支","请检查 GitHub 连接和登录状态，工程未覆盖。");
            if(result.Text=="")return null;
            var fields=result.Text.Split('\t');
            if(fields.Length!=2||fields[1]!=SaveBranch)throw Error("存档分支异常","请检查远端存档分支后重试。");
            return ObjectId(fields[0]);
        }
        string BackupGame() {
            string studio,prefs;
            try {
                studio=ReadStudioSave();
                prefs=ReadPreferences();
            } catch(Problem){throw;}
              catch(Exception e) {
                log("读取游戏存档失败  "+e.GetType().Name);
                throw Stop("存档读取失败","请保存并退出游戏，检查方案和游戏设置后重试。工程未覆盖。");
            }
            log("存档内容  "+(studio!=null?"开发者方案 ":"")+(prefs!=null?"游戏偏好、配装及战绩":""));
            if(studio==null&&prefs==null)return "未找到本机存档，远端存档保持不变。";
            string prior=RemoteSave();
            var blobs=new SortedDictionary<string,string>(StringComparer.Ordinal);
            if(prior!=null) {
                if(Exec("cat-file","-e",prior+"^{commit}").Code!=0)
                    Must("fetch","--no-tags","--no-recurse-submodules","--no-write-fetch-head",remote,"+"+SaveBranch+":"+SaveTracking);
                // A missing local file must never erase an earlier remote save.
                foreach(var entry in Must("ls-tree","-z",prior).Split(new[]{'\0'},StringSplitOptions.RemoveEmptyEntries)){
                    var fields=entry.Split('\t');
                    if(fields.Length!=2||(fields[1]!=StudioFile&&fields[1]!=PrefsFile)||!fields[0].StartsWith("100644 blob "))
                        throw Stop("存档分支含其他文件","请检查 saves/storm67，未覆盖远端或本地工程。");
                    blobs.Add(fields[1],ObjectId(fields[0].Substring(12)));
                }
            }
            if(studio!=null)blobs[StudioFile]=SaveObject(studio,"hash-object","-w","--stdin");
            if(prefs!=null)blobs[PrefsFile]=SaveObject(prefs,"hash-object","-w","--stdin");
            // Create an isolated two-file tree, without staging or switching HEAD.
            string tree=SaveObject(String.Concat(blobs.Select(p=>"100644 blob "+p.Value+"\t"+p.Key+"\n")),"mktree");
            if(prior!=null&&Must("rev-parse",prior+"^{tree}")==tree)return "公开存档已是最新 · saves/storm67";
            var args=new List<string>{"-c","user.name=Storm67","-c","user.email=storm67@users.noreply.github.com",
                "-c","commit.gpgSign=false","commit-tree",tree};
            if(prior!=null){args.Add("-p");args.Add(prior);}
            string commit=SaveObject("Update public Storm67 game saves\n",args.ToArray());
            CheckDestination();
            var push=Exec("push","--porcelain","--no-follow-tags","--recurse-submodules=no",remote,commit+":"+SaveBranch);
            if(push.Code!=0) {
                log("存档推送失败  "+Clean(push.Detail));
                throw Error("存档上传失败","请检查 GitHub 写入权限或分支变化后重试。工程未覆盖。");
            }
            if(RemoteSave()!=commit)throw Stop("存档尚未确认","远端存档版本有变化，未覆盖工程，请重试。");
            log("已核对公开存档  "+commit+"  "+String.Join("、",blobs.Keys));
            return "存档已公开上传 · saves/storm67";
        }
    }
}
