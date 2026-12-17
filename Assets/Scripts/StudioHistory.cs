using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    enum LabTab { Terrain, Structure, Zone, Item, Rules, Cable }
    enum LabAction { None, Lobby, ChangeMap, ChangeMode, Reset, Replace, Play }
    sealed class StudioStep {
        public string before,after;
        public int[] corners;
        public PartEdit[] oldPlan,newPlan;
        public short[] oldHeights,newHeights;
        public int label;
        public string title;
    }
    readonly List<StudioStep> past=new List<StudioStep>(64),future=new List<StudioStep>();
    readonly Dictionary<int,short> painted=new Dictionary<int,short>();
    readonly Dictionary<int,short> stroke=new Dictionary<int,short>();
    int actionNumber,savedAction,currentAction,firstAction;
    static int reopenLab=-1;
    LabAction pendingLab;
    LabTab lab;
    string startingRule,ruleTag,studioTip;
    bool labReload;
    float studioTipUntil;
    bool ChangesPending=>partBefore!=null||currentAction!=savedAction||stroke.Count>0||startingRule!=null;
    void LabInfo(string text,float seconds=2.3f){
        studioTip=text;studioTipUntil=Time.unscaledTime+seconds;
    }
    void StartDesign(){
        working=CopyStudio(profile.rules);
        past.Clear();future.Clear();stroke.Clear();painted.Clear();
        if(baseHeight==null)baseHeight=(short[])elevations.Clone();
        actionNumber=currentAction=savedAction=firstAction=0;
        pendingLab=LabAction.None;startingRule=null;labReload=false;
        var raw=arena==0?profile.wake:profile.strip;
        for(int i=0;i<raw.Length;i+=2){
            int k=raw[i];painted[k]=(short)raw[i+1];
            if(!Applied)PutHeight(k,(short)(baseHeight[k]+raw[i+1]));
        }
        if(!Applied&&raw.Length>0)RefreshLand();
        LoadDisabledParts();
    }
    void Remember(StudioStep s){
        future.Clear();
        if(past.Count>=64){firstAction=past[0].label;past.RemoveAt(0);}
        currentAction=s.label=++actionNumber;
        past.Add(s);
    }
    void RecordSetting(string title){
        if(startingRule!=null)return;
        startingRule=JsonUtility.ToJson(working);
        ruleTag=title;
    }
    void EndSetting(){
        if(startingRule==null)return;
        var after=JsonUtility.ToJson(working);
        if(startingRule!=after)Remember(new StudioStep{before=startingRule,after=after,title=ruleTag});
        startingRule=null;
    }
    void EditRules(string title,System.Action edit){
        EndStroke();RecordSetting(title);edit();EndSetting();
    }
    void EndStroke(){
        EndConstruction();
        painting=false;
        if(stroke.Count==0)return;
        var s=new StudioStep{title="地形笔刷",corners=new int[stroke.Count],
            oldHeights=new short[stroke.Count],newHeights=new short[stroke.Count]};
        int j=0;bool changed=false;
        foreach(var pair in stroke){
            s.corners[j]=pair.Key;s.oldHeights[j]=pair.Value;s.newHeights[j]=elevations[pair.Key];
            if(pair.Value!=s.newHeights[j++])changed=true;
        }
        stroke.Clear();if(changed)Remember(s);
    }
    void CompleteGesture(){
        EndStroke();EndSetting();dragField=0;
    }
    void ChangeHistory(bool forward){
        CompleteGesture();
        var a=forward?future:past;var b=forward?past:future;
        if(a.Count==0)return;
        var s=a[a.Count-1];a.RemoveAt(a.Count-1);b.Add(s);
        if(s.before!=null)working=JsonUtility.FromJson<StudioRules>(forward?s.after:s.before);
        if(s.oldPlan!=null)SwapPlan(forward?s.newPlan:s.oldPlan);
        if(s.corners!=null){
            var heights=forward?s.newHeights:s.oldHeights;
            for(int j=0;j<s.corners.Length;j++)PutHeight(s.corners[j],heights[j]);
            RefreshLand();
        }
        if(s.before!=null)RefreshCableStudio();
        if(lab==LabTab.Cable)FrameCable();
        currentAction=past.Count==0?firstAction:past[past.Count-1].label;
        LabInfo((forward?"已重做  /  ":"已撤销  /  ")+s.title);
    }
    void ClearLand(){
        CompleteGesture();
        var keys=new List<int>(painted.Keys);
        foreach(int k in keys){
            stroke[k]=elevations[k];PutHeight(k,baseHeight[k]);
        }
        RefreshLand();EndStroke();
    }
    int[] StudioHeights(){
        var keys=new List<int>(painted.Keys);keys.Sort();
        int[] result=new int[keys.Count*2];
        for(int j=0;j<keys.Count;j++){
            result[2*j]=keys[j];result[2*j+1]=painted[keys[j]];
        }
        return result;
    }
    bool SaveDesign(bool replace=false){
        CompleteGesture();
        if(profileUnreadable&&!replace){pendingLab=LabAction.Replace;return false;}
        var doc=new StudioFile{version=1,rules=working,parts=new List<PartEdit>(plan),wake=profile.wake,strip=profile.strip};
        if(arena==0)doc.wake=StudioHeights();else doc.strip=StudioHeights();
        if(!WriteStudio(doc)){LabInfo(fileProblem,5);return false;}
        savedAction=currentAction;labReload=true;
        LabInfo(working.enabled?"已保存    ·    进入对局后生效":"已保存    ·    对局将使用默认规则",3);
        return true;
    }
    void RequestDesign(LabAction action){
        CompleteGesture();
        if(action==LabAction.Reset||action==LabAction.Play&&!working.enabled||
           action!=LabAction.Play&&ChangesPending){
            pendingLab=action;return;
        }
        if(action==LabAction.Play&&!SaveDesign())return;
        FinishDesign(action);
    }
    void FinishDesign(LabAction action){
        pendingLab=LabAction.None;
        CloseLabModel();CloseCableStudio();
        studioTipUntil=0;dragField=0;showBrush=false;
        if(action==LabAction.ChangeMap||action==LabAction.ChangeMode){
            if(action==LabAction.ChangeMap)arena=1-arena;
            else mode=Assault?Battle.Conquest:Battle.Breach;
            reopenLab=(int)lab;Restart(false);return;
        }
        if(action==LabAction.Play){Restart(true);return;}
        if(labReload){Restart(false);return;}
        exhibition.SetActive(true);MenuCamera();PageTo(Page.Lobby);
    }
    void ConfirmDesign(bool save){
        var go=pendingLab;
        pendingLab=LabAction.None;
        if(go==LabAction.Reset){
            if(lab==LabTab.Terrain)ClearLand();
            else if(lab==LabTab.Structure)ResetParts(true);
            else EditRules("恢复本页",()=>{
                if(lab==LabTab.Zone)working.zones.RemoveAll(z=>z.map==arena&&z.game==(int)mode);
                if(lab==LabTab.Item){if(labVehicle)working.rides.Clear();else working.items.Clear();}
                if(lab==LabTab.Cable)working.cables.RemoveAll(c=>c.map==arena&&c.game==(int)mode);
                if(lab==LabTab.Rules)working.tickets=working.spacing=working.endurance=working.haze=100;
            });
            if(lab==LabTab.Cable){RefreshCableStudio();FrameCable();}
            LabInfo("本页已恢复默认    ·    可撤销");return;
        }
        if(go==LabAction.Replace){SaveDesign(true);return;}
        if(go==LabAction.Play&&!working.enabled)EditRules("方案开关",()=>working.enabled=true);
        if(save&&!SaveDesign())return;
        FinishDesign(go);
    }
}
