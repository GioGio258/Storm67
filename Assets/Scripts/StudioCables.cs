using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Positions use decimetres. Height is saved so stacked city floors do not
    // turn a rooftop link into a street link when the saved profile loads.
    const int CableSlots=24;
    [System.Serializable] sealed class StudioCable {
        public int id,map,game,ax,ay,az,bx,by,bz;
        public bool hidden,vertical;
        public Vector3 A=>V(ax*.1f,ay*.1f,az*.1f);
        public Vector3 B=>V(bx*.1f,by*.1f,bz*.1f);
    }
    static bool CableProfileValid(List<StudioCable> records){
        if(records==null||records.Count>4*CableSlots)return false;
        var seen=new HashSet<int>();var perMap=new int[2];
        foreach(var c in records){
            if(c==null||(uint)c.map>1||(uint)c.game>1||(uint)c.id>=CableSlots||
                ++perMap[c.map]>CableSlots||!seen.Add((c.map*2+c.game)*CableSlots+c.id))return false;
            // Accept legacy Wake stock tombstones without spawning lines.
            // Non-hidden edits in those two slots remain custom lines.
            if(c.hidden){if(c.id>=(c.map==0?2:3))return false;continue;}
            if(c.ax< -3040||c.ax>3040||c.bx< -3040||c.bx>3040||
               c.az< -2380||c.az>2380||c.bz< -2380||c.bz>2380||
               c.ay< -460||c.ay>1700||c.by< -460||c.by>1700)return false;
            float length=Flat(c.A-c.B).sqrMagnitude;
            if(c.vertical){
                if(length<.55f*.55f||length>MaxLanding67*MaxLanding67||Abs(c.ay-c.by)<23)return false;
            }else if(length<12*12||length>420*420)return false;
        }
        return true;
    }
    // Version 1 stored twelve slots per game. Keep both sets on one
    // physical map. Reuse duplicate routes and move conflicting IDs into
    // the spare twelve slots, without modifying a file just by opening it.
    static void ShareCableSlots67(StudioRules rules){
        if(!rules.cables.Exists(c=>c.game!=0||c.hidden))return;
        var merged=new List<StudioCable>();
        for(int game=0;game<2;game++)foreach(var c in rules.cables){
            if(c.game!=game||c.hidden)continue;
            if(merged.Exists(other=>other.map==c.map&&SameCable(c,other)))continue;
            if(merged.Exists(other=>other.map==c.map&&other.id==c.id)){
                int slot=0;
                while(slot<CableSlots&&merged.Exists(other=>other.map==c.map&&other.id==slot))slot++;
                c.id=slot;
            }
            c.game=0;merged.Add(c);
        }
        rules.cables=merged;
    }
    static StudioCable CableChange(StudioRules rules,int id)=>
        rules.cables.Find(c=>c.map==arena&&c.id==id);
    string CableName(int id)=>"自定义滑索 "+(id+1);
    bool TryCustomSpan(StudioCable route,out Cable line){
        if(route.vertical)return TryLift67(route,out line);
        string label=CableName(route.id);
        if(!PickSpan(label,route.id,route.A,route.B,out line)){
            if(!Naval||Distance(route.A,route.B)<60)return false;
            // Newly placed structures can block a saved landing. Resolve the
            // nearest clear approach on the same level without changing the save.
            for(int ring=1;ring<=4&&line==null;ring++)
            for(int i=0;i<12&&line==null;i++){
                var offset=Y(i*30)*XZ(0,ring*.92f);
                if(PickSpan(label,route.id,route.A+offset,route.B,out line)||
                    PickSpan(label,route.id,route.A,route.B+offset,out line))break;
            }
            if(line==null)return false;
        }
        line.authored=true;return true;
    }
    int labCable,labCablePick;
    bool labLift;
    Vector3? labCableA,labCableB;
    readonly Cable[] studioSpans=new Cable[CableSlots];
    readonly Cable[] studioDrawn=new Cable[CableSlots];
    readonly StudioCable[] drawnRecords=new StudioCable[CableSlots];
    static bool SameCable(StudioCable a,StudioCable b)=>a==b||a!=null&&b!=null&&
        a.hidden==b.hidden&&a.vertical==b.vertical&&a.ax==b.ax&&a.ay==b.ay&&a.az==b.az&&a.bx==b.bx&&a.by==b.by&&a.bz==b.bz;
    void RefreshCableStudio(bool resurvey=false){
        foreach(var c in cables)if(c.authored&&c.visual)c.visual.SetActive(false);
        for(int i=0;i<CableSlots;i++){
            var edit=CableChange(working,i);
            if(!resurvey&&studioDrawn[i]!=null&&studioDrawn[i].visual&&SameCable(edit,drawnRecords[i])){
                studioSpans[i]=studioDrawn[i];continue;
            }
            DisposeSpan(studioDrawn[i]);studioDrawn[i]=studioSpans[i]=null;
            drawnRecords[i]=edit;
            if(edit?.hidden==true)continue;
            if(edit!=null){
                Cable live=resurvey?null:cables.Find(c=>c.crossing!=edit.vertical&&c.slot==i&&c.authored&&
                    (c.a-edit.A).sqrMagnitude<.025f&&(c.b-edit.B).sqrMagnitude<.025f);
                if(live!=null){
                    live.visual.SetActive(true);studioSpans[i]=live;continue;
                }
                if(TryCustomSpan(edit,out var modified))studioDrawn[i]=modified;
            }
            studioSpans[i]=studioDrawn[i];
            if(studioDrawn[i]!=null)DrawSpan(studioDrawn[i],studioDrawn[i].authored);
        }
    }
    void CloseCableStudio(){
        for(int i=0;i<studioDrawn.Length;i++){
            DisposeSpan(studioDrawn[i]);
            studioDrawn[i]=studioSpans[i]=null;drawnRecords[i]=null;
        }
        foreach(var c in cables)if(c.authored&&c.visual)c.visual.SetActive(true);
    }
    bool SelectVisibleCable(){
        int slot=-1;
        float best=16*16;
        foreach(var line in studioSpans){
            if(line==null)continue;
            Vector3 prior=LabPoint(line.GripAt(0));
            for(int j=1;j<=12;j++){
                var next=LabPoint(line.GripAt(j/12f));
                if(prior.z>.1f&&next.z>.1f){
                    var a=new Vector2(prior.x,prior.y);
                    var edge=new Vector2(next.x-prior.x,next.y-prior.y);
                    float t=Clamp01(Vector2.Dot(pointer-a,edge)/Max(.01f,edge.sqrMagnitude));
                    float d=(pointer-(a+edge*t)).sqrMagnitude;
                    if(d<best){slot=line.slot;best=d;}
                }
                prior=next;
            }
        }
        if(slot<0)return false;
        pressed=false;FrameCable(slot-labCable);
        return true;
    }
    void ReadCableEnds(){
        labCablePick=0;
        var edit=CableChange(working,labCable);
        labLift=edit?.vertical==true;
        labCableA=edit!=null&&!edit.hidden?edit.A:(Vector3?)null;
        labCableB=edit!=null&&!edit.hidden?edit.B:(Vector3?)null;
    }
    void FrameCable(int direction=0){
        labCable=(labCable+CableSlots+direction)%CableSlots;
        ReadCableEnds();FocusCable();
    }
    void FocusCable(){
        if(labCableA.HasValue&&labCableB.HasValue){
            labCenter=(labCableA.Value+labCableB.Value)*.5f;
            float length=Vector3.Distance(labCableA.Value,labCableB.Value);
            labRange=labLift?Clamp(length*1.91f,12,355):Clamp(length*.95f,39,326);
            if(labLift)labYaw=Heading(Flat(labCableB.Value-labCableA.Value))+55;
            labPitch=labLift?19:60;StudioMotion(0);
        }
    }
    void CableStudioInput(bool scene){
        bool place=scene&&labCablePick>0;
        if(scene&&!place&&MayPress&&SelectVisibleCable())return;
        // Re-evaluate the hit only on a deliberate click; a point on a blocked
        // roof or a water surface never silently becomes a valid endpoint.
        if(scene&&labCablePick>0&&MayPress){
            pressed=false;
            if(Physics.Raycast(LabRay,out var found,650,Scenery,QueryTriggerInteraction.Ignore)&&
                CableFooting(found.point,out var at)&&at.y<=170){
                if(labCablePick==1)labCableA=at;else labCableB=at;
                if(labLift&&labCableA?.y>labCableB?.y)(labCableA,labCableB)=(labCableB,labCableA);
                labCablePick=0;LabInfo("端点已选中，应用后纳入方案");
            }else LabInfo("请选择干燥、平坦、有站立空间的位置");
        }
        if(place&&Physics.Raycast(LabRay,out var hovering,650,Scenery,QueryTriggerInteraction.Ignore)){
            var pt=LabPoint(hovering.point+Up(.24f));if(pt.z>0)Ring(pt.x,pt.y,13,2,teal);
        }
        if(labCableA.HasValue&&labCableB.HasValue){
            var lower=labCableA.Value+Up(labLift?1.376f:2.35f);
            var upper=labCableB.Value+Up(labLift?1.376f:2.35f);
            if(labLift){
                var elbow=lower;elbow.y=upper.y+.12f;
                LabLine(elbow,upper,2.7f,gold,.91f);upper=elbow;
            }
            var a=LabPoint(lower);var b=LabPoint(upper);
            if(a.z>0&&b.z>0){
                for(int i=0;i<20;i+=2){
                    var u=Vector3.Lerp(a,b,i/20f);var v=Vector3.Lerp(a,b,(i+1)/20f);
                    if(u.x>228&&v.x>228&&u.x<InspectorX&&v.x<InspectorX&&u.y>84&&v.y>84&&u.y<H-150&&v.y<H-150)
                        Line(u.x,u.y,v.x,v.y,2.3f,gold,.86f);
                }
            }
        }
        for(int i=0;i<2;i++){
            var a=i==0?labCableA:labCableB;if(!a.HasValue)continue;
            var p=LabPoint(a.Value+Up(1.8f));
            if(p.z<0||p.x<243||p.x>InspectorX-15||p.y<99||p.y>H-164)continue;
            Ring(p.x,p.y,14,2.1f,teal);Bold(labLift?(i==0?"下":"上"):i==0?"A":"B",p.x,p.y,16,gold,1);
        }
    }
    StudioCable DraftCable(Vector3? lower=null){
        var a=lower??labCableA??default;var b=labCableB??default;
        return new StudioCable { id=labCable,map=arena,game=0,vertical=labLift,hidden=false,
            ax=RoundToInt(a.x*10),ay=RoundToInt(a.y*10),az=RoundToInt(a.z*10),
            bx=RoundToInt(b.x*10),by=RoundToInt(b.y*10),bz=RoundToInt(b.z*10) };
    }
    void SaveCableEdit(StudioCable record,string title){
        EditRules(title,()=>{
            working.cables.RemoveAll(e=>e.map==arena&&e.id==labCable);
            if(record!=null)working.cables.Add(record);
        });
        RefreshCableStudio();
        LabInfo(title+" · 可撤销");
    }
    void CableInspector(){
        float x=InspectorX+22;
        var edit=CableChange(working,labCable);
        Bold("滑索 "+(labCable+1).ToString("00")+"  /  "+CableSlots,x,177,18,paper);
        Text(edit==null||edit.hidden?"未设置":edit.vertical?"已设升降":"已设横渡",x+282,178,14,muted,true,2);
        if(LabButton("上一条",x,200,138,34))FrameCable(-1);
        if(LabButton("下一条",x+146,200,138,34))FrameCable(1);
        if(LabButton("横向滑索",x,247,138,37,!labLift)){labLift=false;labCablePick=0;}
        if(LabButton("垂直滑索",x+146,247,138,37,labLift)){labLift=true;labCablePick=0;}
        string aLabel=labLift?"下端":"A 端",bLabel=labLift?"上端":"B 端";
        if(LabButton((labCablePick==1?"请点":"放置")+aLabel,x,294,138,37,labCablePick==1))labCablePick=labCablePick==1?0:1;
        if(LabButton((labCablePick==2?"请点":"放置")+bLabel,x+146,294,138,37,labCablePick==2))labCablePick=labCablePick==2?0:2;
        string Anchor(Vector3? at)=>at.HasValue?
            "X "+at.Value.x.ToString("0.0")+"   Y "+at.Value.y.ToString("0.0")+"   Z "+at.Value.z.ToString("0.0"):"未放置";
        Text(aLabel+"    "+Anchor(labCableA),x,351,14,teal);
        Text(bLabel+"    "+Anchor(labCableB),x,375,14,teal);
        if(LabButton(labLift?"应用垂直滑索":"应用横向滑索",x,396,283,42,false,true)){
            var draft=DraftCable();
            if(labCableA.HasValue&&labCableB.HasValue&&
                CableProfileValid(new List<StudioCable>{draft})&&TryCustomSpan(draft,out var line)){
                labCableA=line.a;labCableB=line.b;
                SaveCableEdit(DraftCable(),labLift?"已应用升降索":"已应用横向滑索");
            }else LabInfo(labLift?"选上下两层的净空边缘，水平间距 0.6–6 m":"两端应相距 12–420 m 且中途无遮挡",4);
        }
        if(LabButton("删除整条滑索（含两端）",x,448,283,40,false,false,edit!=null&&!edit.hidden)){
            SaveCableEdit(null,"已删除整条滑索");ReadCableEnds();
        }
        if(labLift&&LabButton("从上端自动寻找下端",x,499,283,34,false,false,labCableB.HasValue))
            LabInfo(FindLiftBase67()?"下端已定位，确认后应用":"没找到净空的下端，请将上端靠近边缘");
        Text(labLift?"上端选平台边缘，下端选外侧地面":"点索选中    ·    F 定位到两端",x,554,14,muted);
        Text(labLift?"净高至少 2.4 m    ·    E 上下或换向":"两端须有可站立的平整地面",x,576,14,muted);
        Text("两种玩法共用    ·    保存并试玩生效",x,604,14,muted);
    }
}
