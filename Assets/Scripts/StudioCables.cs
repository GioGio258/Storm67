using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Positions use decimetres. Height is saved so stacked city floors do not
    // turn a rooftop link into a street link when the saved profile loads.
    const int CableSlots=12;
    [System.Serializable] sealed class StudioCable {
        public int id,map,game,ax,ay,az,bx,by,bz;
        public bool hidden;
        public Vector3 A=>V(ax*.1f,ay*.1f,az*.1f);
        public Vector3 B=>V(bx*.1f,by*.1f,bz*.1f);
    }
    static bool CableProfileValid(List<StudioCable> records){
        if(records==null||records.Count>4*CableSlots)return false;
        var seen=new HashSet<int>();
        foreach(var c in records){
            if(c==null||(uint)c.map>1||(uint)c.game>1||(uint)c.id>=CableSlots||
                !seen.Add((c.map*2+c.game)*CableSlots+c.id))return false;
            // Accept legacy Wake stock tombstones without spawning lines.
            // Non-hidden edits in those two slots remain custom lines.
            if(c.hidden){if(c.id>=(c.map==0?2:3))return false;continue;}
            if(c.ax< -3040||c.ax>3040||c.bx< -3040||c.bx>3040||
               c.az< -2380||c.az>2380||c.bz< -2380||c.bz>2380||
               c.ay< -460||c.ay>1700||c.by< -460||c.by>1700)return false;
            float length=Flat(c.A-c.B).sqrMagnitude;
            if(length<12*12||length>420*420)return false;
        }
        return true;
    }
    static StudioCable CableChange(StudioRules rules,int id)=>
        rules.cables.Find(c=>c.map==arena&&c.game==(int)mode&&c.id==id);
    string CableName(int id)=>id<StockCableSlots?
        stockLines[id]?.label??"楼间滑索 "+(id+1):
        "自定义滑索 "+(id-StockCableSlots+1);
    bool TryCustomSpan(StudioCable route,out Cable line){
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
    Vector3? labCableA,labCableB;
    readonly Cable[] studioSpans=new Cable[CableSlots];
    readonly Cable[] studioDrawn=new Cable[CableSlots];
    readonly StudioCable[] drawnRecords=new StudioCable[CableSlots];
    static bool SameCable(StudioCable a,StudioCable b)=>a==b||a!=null&&b!=null&&
        a.hidden==b.hidden&&a.ax==b.ax&&a.ay==b.ay&&a.az==b.az&&a.bx==b.bx&&a.by==b.by&&a.bz==b.bz;
    void RefreshCableStudio(bool resurvey=false){
        foreach(var c in cables)if(c.crossing&&c.visual)c.visual.SetActive(false);
        for(int i=0;i<CableSlots;i++){
            var edit=CableChange(working,i);
            if(!resurvey&&studioDrawn[i]!=null&&studioDrawn[i].visual&&SameCable(edit,drawnRecords[i])){
                studioSpans[i]=studioDrawn[i];continue;
            }
            DisposeSpan(studioDrawn[i]);studioDrawn[i]=studioSpans[i]=null;
            drawnRecords[i]=edit;
            if(edit?.hidden==true)continue;
            var original=i<StockCableSlots?stockLines[i]:null;
            if(edit!=null){
                Cable live=cables.Find(c=>c.crossing&&c.slot==i&&c.authored&&
                    (c.a-edit.A).sqrMagnitude<.025f&&(c.b-edit.B).sqrMagnitude<.025f);
                if(live!=null){
                    live.visual.SetActive(true);studioSpans[i]=live;continue;
                }
                if(TryCustomSpan(edit,out var modified))studioDrawn[i]=modified;
            }else if(original!=null){
                Cable live=cables.Find(c=>c==original);
                if(live!=null){
                    live.visual.SetActive(true);studioSpans[i]=live;continue;
                }
                var copy=NewSpan(original.label,i,original.a,original.b);
                copy.clearance=original.clearance;copy.linear=original.linear;studioDrawn[i]=copy;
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
        foreach(var c in cables)if(c.crossing&&c.visual)c.visual.SetActive(true);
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
    void FrameCable(int direction=0){
        labCable=(labCable+CableSlots+direction)%CableSlots;
        labCablePick=0;
        var edit=CableChange(working,labCable);
        var stock=labCable<StockCableSlots?stockLines[labCable]:null;
        labCableA=edit!=null&&!edit.hidden?edit.A:stock?.a;
        labCableB=edit!=null&&!edit.hidden?edit.B:stock?.b;
        if(labCableA.HasValue&&labCableB.HasValue){
            labCenter=(labCableA.Value+labCableB.Value)*.5f;
            labRange=Clamp(Vector3.Distance(labCableA.Value,labCableB.Value)*.95f,39,326);
        }else{
            labCenter=arena==0?AtGround(35,11):AtGround(54,52);
            labRange=126;
        }
        labPitch=60;StudioMotion(0);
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
                labCablePick=0;LabInfo("端点已选中，应用后纳入方案");
            }else LabInfo("请选择干燥、平坦、有站立空间的位置");
        }
        if(place&&Physics.Raycast(LabRay,out var hovering,650,Scenery,QueryTriggerInteraction.Ignore)){
            var pt=LabPoint(hovering.point+Up(.24f));if(pt.z>0)Ring(pt.x,pt.y,13,2,teal);
        }
        if(labCableA.HasValue&&labCableB.HasValue){
            var a=LabPoint(labCableA.Value+Up(2.35f));var b=LabPoint(labCableB.Value+Up(2.35f));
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
            Ring(p.x,p.y,14,2.1f,teal);Bold(i==0?"A":"B",p.x,p.y,16,gold,1);
        }
    }
    StudioCable DraftCable(bool hidden=false){
        var a=labCableA??default;var b=labCableB??default;
        return new StudioCable { id=labCable,map=arena,game=(int)mode,hidden=hidden,
            ax=RoundToInt(a.x*10),ay=RoundToInt(a.y*10),az=RoundToInt(a.z*10),
            bx=RoundToInt(b.x*10),by=RoundToInt(b.y*10),bz=RoundToInt(b.z*10) };
    }
    void SaveCableEdit(StudioCable record,string title){
        EditRules(title,()=>{
            working.cables.RemoveAll(e=>e.map==arena&&e.game==(int)mode&&e.id==labCable);
            if(record!=null)working.cables.Add(record);
        });
        RefreshCableStudio();
        LabInfo(title+" · 可撤销");
    }
    void CableInspector(){
        float x=InspectorX+22;
        var edit=CableChange(working,labCable);
        Bold(CableName(labCable),x,181,18,paper);
        Text("路线 "+(labCable+1)+"/"+CableSlots+"   ·   "+(edit?.hidden==true?"已关闭":
            edit!=null?"已修改":labCable<StockCableSlots?"内置":"未设置"),x,211,14,muted);
        if(LabButton("上一条",x,231,138,37))FrameCable(-1);
        if(LabButton("下一条",x+146,231,138,37))FrameCable(1);
        if(LabButton(labCablePick==1?"请点 A 端":"放置 A 端",x,287,138,40,labCablePick==1))labCablePick=labCablePick==1?0:1;
        if(LabButton(labCablePick==2?"请点 B 端":"放置 B 端",x+146,287,138,40,labCablePick==2))labCablePick=labCablePick==2?0:2;
        string Anchor(Vector3? at)=>at.HasValue?
            "X "+RoundToInt(at.Value.x)+"   Y "+RoundToInt(at.Value.y)+"   Z "+RoundToInt(at.Value.z):"未放置";
        Text("A    "+Anchor(labCableA),x,350,15,teal);
        Text("B    "+Anchor(labCableB),x,374,15,teal);
        if(LabButton("应用这条滑索",x,396,283,42,false,true)){
            var draft=DraftCable();
            if(labCableA.HasValue&&labCableB.HasValue&&
                CableProfileValid(new List<StudioCable>{draft})&&TryCustomSpan(draft,out var line)){
                labCableA=line.a;labCableB=line.b;
                SaveCableEdit(DraftCable(),"已应用滑索");
            }else LabInfo("两端应相距 12–420 且中途没有墙面阻挡",4);
        }
        bool stock=labCable<StockCableSlots;
        bool removable=stock?edit?.hidden!=true:edit!=null&&!edit.hidden;
        if(LabButton("删除整条滑索（含两端）",x,448,283,40,false,false,removable)){
            SaveCableEdit(stock?DraftCable(true):null,"已删除整条滑索");
            FrameCable();
        }
        if(stock&&edit!=null&&LabButton("恢复内置路线",x,499,283,36)){
            SaveCableEdit(null,"已恢复");FrameCable();
        }
        Text("点索选中 · 删除可撤销",x,540,14,muted);
        Text("保存并试玩后更新正式对局",x,563,14,muted);
    }
}
