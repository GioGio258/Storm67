using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace StormPlayer {
    internal sealed partial class Builder {
        // Only a plain, two-line script sidecar is eligible for recovery. Never
        // synthesize importer settings, change non-script IDs, or edit the checkout.
        static readonly Regex Header=new Regex(@"(?m)^guid:[ \t]*([^\r\n \t#]*)[ \t]*(?:#[^\r\n]*)?\r?$");
        static readonly Regex SimpleScript=new Regex(
            @"\AfileFormatVersion:[ \t]*2[ \t]*\r?\nguid:[ \t]*([a-fA-F0-9]{31}|[a-fA-F0-9]{33})[ \t]*(?:\r?\n)*\z");
        static readonly Regex Id=new Regex(@"\A[a-fA-F0-9]{32}\z");
        static readonly Regex ReferenceFile=new Regex(
            @"\.(meta|unity|prefab|asset|mat|anim|controller|overridecontroller|playable|asmdef|asmref|spriteatlas|shadergraph|json|uxml|uss)$",
            RegexOptions.IgnoreCase);
        sealed class Repair {
            public string FileName, Before, After;
        }

        int InspectMetadata(string project,bool repair) {
            Step(0,"检查 Unity 资源编号","核对脚本、GUID 格式和重复引用");
            var files=Files(Path.Combine(project,"Assets")).ToArray();
            var names=new HashSet<string>(files,StringComparer.OrdinalIgnoreCase);
            var owners=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
            var errors=new List<string>();
            var fixes=new List<Repair>();
            Func<string,string> relative=p=>p.Substring(project.Length+1);
            foreach(string f in files) {
                if(f.EndsWith(".cs",StringComparison.OrdinalIgnoreCase)&&!names.Contains(f+".meta"))
                    errors.Add(relative(f)+" 缺少对应的 .meta 文件，请从版本库恢复。");
                if(!f.EndsWith(".meta",StringComparison.OrdinalIgnoreCase))continue;
                string text=File.ReadAllText(f);
                var fields=Header.Matches(text);
                string value=fields.Count==1?fields[0].Groups[1].Value:"";
                if(!Id.IsMatch(value)||value.Trim('0').Length==0) {
                    if(!f.EndsWith(".cs.meta",StringComparison.OrdinalIgnoreCase)||
                       !names.Contains(f.Substring(0,f.Length-5))||!SimpleScript.IsMatch(text)||value.Trim('0').Length==0) {
                        errors.Add(relative(f)+" 的 GUID 无效。应有一个 32 位十六进制编号。");
                        continue;
                    }
                    string candidate=(value+"0").Substring(0,32);
                    if(candidate.Trim('0').Length==0) {
                        errors.Add(relative(f)+" 的 GUID 不能为全零。");
                        continue;
                    }
                    fixes.Add(new Repair{FileName=f,Before=value,After=candidate});
                    value=candidate;
                }
                string owner;
                if(owners.TryGetValue(value,out owner))
                    errors.Add(relative(f)+" 与 "+relative(owner)+" 的 GUID 冲突，请核对原始编号。");
                else owners.Add(value,f);
            }
            // A scene/prefab may already know an ID. Don't quietly bind it to a
            // different script. Treat binary serialized assets as ambiguous too.
            if(fixes.Count>0) {
                var candidates=new HashSet<string>(fixes.Select(x=>x.FileName),StringComparer.OrdinalIgnoreCase);
                foreach(string f in files.Concat(Files(Path.Combine(project,"ProjectSettings")))) {
                    if(candidates.Contains(f)||!ReferenceFile.IsMatch(f))continue;
                    string data=File.ReadAllText(f);
                    if(data.IndexOf('\0')>=0) {
                        errors.Add(relative(f)+" 含二进制数据，无法确认脚本引用，请先修复原始 GUID。");
                        break;
                    }
                    foreach(var x in fixes) {
                        string prefix=x.Before.Substring(0,31);
                        if(data.IndexOf(prefix,StringComparison.OrdinalIgnoreCase)>=0)
                            errors.Add(relative(x.FileName)+" 可能被 "+relative(f)+" 引用，请恢复原始 GUID。");
                    }
                }
            }
            foreach(string issue in errors)Log("资源检查失败  "+issue);
            if(errors.Count!=0)
                throw new InvalidOperationException(errors[0]+(errors.Count==1?"":" 共 "+errors.Count+" 处，请查看日志。"));
            foreach(var x in fixes) {
                Log((repair?"修复构建副本  ":"可在构建副本修复  ")+relative(x.FileName)+"  "+x.Before+" -> "+x.After);
                if(repair) {
                    if(project!=job||project==root)throw new InvalidOperationException("仅允许修复构建副本。");
                    string text=File.ReadAllText(x.FileName);
                    File.WriteAllText(x.FileName,text.Replace(x.Before,x.After),new UTF8Encoding(false));
                }
            }
            Log("已核对 "+owners.Count+" 个 Unity 资源编号，副本修复项 "+fixes.Count+" 个");
            return fixes.Count;
        }
    }
}
