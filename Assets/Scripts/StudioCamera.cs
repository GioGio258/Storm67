using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    int labClicks,labZone,labItem,labStructure;
    float labClickUntil,labYaw,labPitch,labRange,labModelTurn,labModelTilt,labModelSize=1;
    Vector3 labCenter;
    bool focusedBody;
    int savedTour,oldExhibit;
    string sectionKey;
    Bounds sectionBox;
    readonly List<Shell> designBuildings=new List<Shell>();
    Shell LabShell=>sectionKey==null&&designBuildings.Count>0?designBuildings[labStructure]:null;
    string LabLotId=>sectionKey??StudioId(LabShell);
    string LabTitle=>sectionKey==null?LabShell.label:"街区外墙";
    bool LabReadOnly=>LabShell!=null&&LabShell.permanent&&!LabShell.customLock;
    Bounds CurrentBox=>sectionKey==null?LabShell.bounds:sectionBox;
    float InspectorX=>W-348;
    float SceneX=>(228+InspectorX)*.5f;
    Ray LabRay=>cam.ViewportPointToRay(V(pointer.x/W,1-pointer.y/H,0));
    Vector3 LabPoint(Vector3 p){
        var uv=cam.WorldToViewportPoint(p);
        return V(uv.x*W,(1-uv.y)*H,uv.z);
    }
    bool OverScene=>Over(228,84,InspectorX-238,H-150)&&pendingLab==LabAction.None;
    void StudioEntry(){
        if(Time.unscaledTime>labClickUntil)labClicks=0;
        float x=W-43,y=48;
        bool hot=Over(x-22,y-22,44,44);
        for(int j=0;j<3;j++)Slash(x-12+8*j,y-6,4,12,j<labClicks?gold:paper,.21f,hot||labClicks!=0?.93f:.34f);
        if(ModifiedGame||profileUnreadable)
            Bold(profileUnreadable?"本地方案读取失败":"自定义规则已启用",W-85,74,13,profileUnreadable?coral:teal,2);
        if(Clicked(x-22,y-22,44,44)){
            labClickUntil=Time.unscaledTime+1.6f;
            if(++labClicks>=3){labClicks=0;EnterLab(0);}
        }
    }
    void EnterLab(int tab){
        if(playing||transition)return;
        reopenLab=-1;
        exhibition.SetActive(false);PageTo(Page.Studio);
        savedTour=tourTab;oldExhibit=exhibits[5];savedRigIndex=exhibits[4];
        StartDesign();build=BuildMode.Select;
        designBuildings.Clear();
        foreach(var h in blocks)if(!h.pavement&&!h.ruin&&!h.rubble)designBuildings.Add(h);
        foreach(var h in barriers)if(!h.pavement&&!h.ruin&&!h.rubble&&!designBuildings.Contains(h))designBuildings.Add(h);
        labStructure=Max(0,designBuildings.FindIndex(h=>!h.span&&!h.landmark&&h.floors==3&&h.width>10));
        labItem=0;labType=0;labVehicle=false;labZone=Min(SiteCount-1,Assault?0:2);sectionKey=null;
        labCenter=StartingLand();
        labYaw=arena==0?158:27;labPitch=49;labRange=52;
        lab=(LabTab)tab;SelectLab(lab);
        if(fileProblem!=null)LabInfo(fileProblem,5);
        Debug.Log($"S67_LABOPEN {SectorKey} {mode} center={labCenter} lots={designBuildings.Count} edits={painted.Count}");
    }
    Vector3 StartingLand(){
        var aim=arena==0?V(-57,0,179):V(94,0,52);
        float best=-999;
        var pick=aim;
        for(int z=-40;z<=40;z+=4)for(int x=-46;x<=46;x+=4){
            int px=RoundToInt(aim.x)+x,pz=RoundToInt(aim.z)+z;
            if(Wet(XZ(px,pz))||GroundLocked(px,pz))continue;
            float score=-(x*x+z*z)*.0047f;
            var pos=AtGround(px,pz);
            // Prefer a visible patch on entry, clear of canopies and overhead decks.
            if(Physics.CheckBox(pos+Up(7.3f),V(3.16f,6.97f,3.16f),Quaternion.identity,Scenery&~(1<<15),QueryTriggerInteraction.Ignore))score-=9;
            for(int v=-6;v<=6;v+=3)for(int u=-6;u<=6;u+=3){
                if(!GroundLocked(px+u,pz+v)&&Land(XZ(px+u,pz+v)))score++;
            }
            if(score>best){best=score;pick=AtGround(px,pz);}
        }
        return pick;
    }
    void CloseLabModel(){
        if(!focusedBody)return;
        HideExhibit();tourTab=savedTour;exhibits[5]=oldExhibit;exhibits[4]=savedRigIndex;focusedBody=false;
    }
    void ModelInLab(){
        CloseLabModel();
        tourTab=labVehicle?4:5;exhibits[tourTab]=labVehicle?labType:labItem;BuildExhibit();focusedBody=true;
        labModelSize=1;labModelTilt=labModelTurn=0;
    }
    void SelectLab(LabTab tab){
        CompleteGesture();CloseLabModel();lab=tab;
        showBrush=false;studioTipUntil=0;
        if(tab==LabTab.Structure)FrameLot();
        if(tab==LabTab.Zone)FrameZone();
        if(tab==LabTab.Item)ModelInLab();
        if(tab==LabTab.Terrain){
            labCenter.y=Height(labCenter);labPitch=Max(49,labPitch);
            labRange=Clamp(labRange,34,90);
        }
        if(tab==LabTab.Cable){RefreshCableStudio(labReload);FrameCable();}
        if(tab==LabTab.Rules){
            labRange=123;labYaw=arena==0?177:32;labPitch=33;
            labCenter=arena==0?V(-58,6,169):V(98,5,40);
        }
        StudioMotion(0);
    }
    void CycleLab(int step){
        CompleteGesture();
        if(lab==LabTab.Structure){
            int n=designBuildings.Count;
            labStructure=(n+labStructure+step)%n;sectionKey=null;FrameLot();
        }else if(lab==LabTab.Zone){
            labZone=(SiteCount+labZone+step)%SiteCount;FrameZone();
        }else if(lab==LabTab.Item){
            if(labVehicle)labType=(labType+vehicles.Length+step)%vehicles.Length;
            else labItem=(FirearmCount+labItem+step)%FirearmCount;
            ModelInLab();
        }else if(lab==LabTab.Cable)FrameCable(step);
        else if(lab==LabTab.Terrain)brushType=(brushType+brushNames.Length+step)%brushNames.Length;
        StudioMotion(0);
    }
    void FrameLot(){
        var b=CurrentBox;
        labCenter=b.center;
        labPitch=33;labYaw=arena==0?-32:147;
        labRange=Clamp(b.size.magnitude*1.74f,13,154);
    }
    float FittedZoneRange(){
        var source=originalLines[labZone];var e=ZoneChange(working,labZone);
        float wx=1,wz=1;
        var anchor=SiteAt(labZone);
        for(int j=0;j<source.Length;j+=2){
            wx=Max(wx,Abs(source[j]-anchor.x));wz=Max(wz,Abs(source[j+1]-anchor.z));
        }
        if(e!=null){wx*=Max(1,e.wide*.01f);wz*=Max(1,e.deep*.01f);}
        float half=Tan(24*Deg2Rad);
        float spanX=(InspectorX-282)/H*half;
        float spanZ=(H-290)/H*half;
        return Clamp(Max(wx/spanX,wz/spanZ)+wz*.31f+4,48,324);
    }
    void FrameZone(){
        labCenter=SiteAt(labZone);labPitch=73;labYaw=0;
        labRange=FittedZoneRange();
    }
    void RestoreLabView(){
        if(lab==LabTab.Terrain){
            labCenter=StartingLand();labYaw=arena==0?158:27;labPitch=49;labRange=52;
        }else if(lab==LabTab.Item){labModelTurn=labModelTilt=0;labModelSize=1;}
        else SelectLab(lab);
        StudioMotion(0);
    }
    void StudioKeys(){
        if(pendingLab!=LabAction.None){
            if(Key(KeyCode.Escape))pendingLab=LabAction.None;
            return;
        }
        if(Key(KeyCode.Escape)){RequestDesign(LabAction.Lobby);return;}
        if(Held(KeyCode.LeftControl)||Held(KeyCode.RightControl)){
            if(Key(KeyCode.S))SaveDesign();
            if(Key(KeyCode.Z))ChangeHistory(Held(KeyCode.LeftShift)||Held(KeyCode.RightShift));
            else if(Key(KeyCode.Y))ChangeHistory(true);
            return;
        }
        for(int i=0;i<5;i++)if(Key(KeyCode.Alpha1+i))SelectLab((LabTab)i);
        if(lab==LabTab.Structure&&Key(KeyCode.R)&&build!=BuildMode.Select)RotatePart();
        if(Key(KeyCode.F))RestoreLabView();
        if(Key(KeyCode.LeftBracket)||Key(KeyCode.LeftArrow))CycleLab(-1);
        if(Key(KeyCode.RightBracket)||Key(KeyCode.RightArrow))CycleLab(1);
    }
    void StudioMotion(float dt){
        if(pendingLab!=LabAction.None)return;
        var ctrl=Held(KeyCode.LeftControl)||Held(KeyCode.RightControl);
        float wheel=OverScene&&!exam&&dt>0?PointerScroll:0;
        float dx=HeldClick(1)&&dt>0?PointerDX:0;
        float dy=HeldClick(1)&&dt>0?PointerDY:0;
        if(focusedBody){
            labModelTurn+=dx*3.6f;
            labModelTilt=Clamp(labModelTilt-dy*3.1f,-82,82);
            labModelSize=Clamp(labModelSize-wheel*.079f,.52f,1.72f);
            var at=V(-64,232,0);
            cam.transform.SetPositionAndRotation(at,Quaternion.identity);
            cam.fieldOfView=27;
            var q=labVehicle?Quaternion.Euler(19+labModelTilt,137+labModelTurn,0):
                Quaternion.Euler(9+labModelTilt,-68+labModelTurn,-6);
            var local=LabModelFit(q)*labModelSize;
            exhibit.SetPositionAndRotation(at+local-q*exhibitPivot,q);
            return;
        }
        labRange=Clamp(labRange*Pow(.886f,wheel),lab==LabTab.Structure?1.6f:7,373);
        labYaw=Repeat(labYaw+dx*2.7f,360);labPitch=Clamp(labPitch-2.46f*dy,lab==LabTab.Structure?-54:10,89.9f);
        float x=ctrl?0:(Held(KeyCode.D)?1:0)-(Held(KeyCode.A)?1:0);
        float z=ctrl?0:(Held(KeyCode.W)?1:0)-(Held(KeyCode.S)?1:0);
        var dir=Vector3.ClampMagnitude(Y(labYaw)*XZ(x,z),1);
        if(dir.sqrMagnitude>0&&dt>0){
            labCenter+=dir*dt*Max(7,labRange*.7f)*(Held(KeyCode.LeftShift)?2.6f:1);
            labCenter.x=Clamp(labCenter.x,-306,306);labCenter.z=Clamp(labCenter.z,-238,238);
            if(lab!=LabTab.Structure)labCenter.y=Height(labCenter);
        }
        if(lab==LabTab.Structure&&!ctrl){
            int lift=(Held(KeyCode.E)?1:0)-(Held(KeyCode.Q)?1:0);
            labCenter.y=Clamp(labCenter.y+lift*dt*Max(3,labRange*.47f),Height(labCenter)-.2f,205);
        }
        cam.fieldOfView=48;
        var rot=Quaternion.Euler(labPitch,labYaw,0);
        var offset=V((.5f-SceneX/W)*2*Tan(24*Deg2Rad)*cam.aspect,.012f,-1);
        var pos=labCenter+rot*offset*labRange;
        pos.y=Max(pos.y,Height(pos)+1.37f,arena==0?WaterY+.4f:-20);
        cam.transform.SetPositionAndRotation(pos,rot);
    }
    // Fit the model between the toolbars, not just inside the physical camera.
    // Each limit is a support plane of the actual block geometry.
    Vector3 LabModelFit(Quaternion q){
        var relative=Quaternion.Inverse(q);
        float slope=Tan(13.5f*Deg2Rad);
        float l=(2*252/W-1)*cam.aspect*slope,r=(2*(InspectorX-29)/W-1)*cam.aspect*slope;
        float t=(1-230/H)*slope,b=(264/H-1)*slope;
        float lo=DisplayExtent(relative*V(-1,0,l)),hi=DisplayExtent(relative*V(1,0,-r));
        float down=DisplayExtent(relative*V(0,-1,b)),up=DisplayExtent(relative*V(0,1,-t));
        float z=Max((lo+hi)/(r-l),(down+up)/(t-b));
        return V((lo-hi+(l+r)*z)*.5f,(down-up+(b+t)*z)*.5f,z);
    }
    void PointLot(){
        if(FindSurface(LabRay,out var face)&&!face.soil){
            FocusSurface(face);
            if(face.owner==null)LabInfo("已选中街区墙体    ·    可局部改建");
            else LabInfo("已选中    "+LabTitle);
            return;
        }
        if(Physics.Raycast(LabRay,out var hit,740,Scenery,QueryTriggerInteraction.Ignore)){
            int n=designBuildings.FindIndex(h=>h.go==hit.collider.gameObject);
            if(n>=0){
                labStructure=n;sectionKey=null;
                LabInfo(LabReadOnly?"固定结构    ·    保留承重与通行":"已选中    "+LabTitle);return;
            }
        }
        LabInfo("请点选建筑外墙，或用左右键切换目标");
    }
    void LabLine(Vector3 a,Vector3 b,float strokeWidth,int c,float opacity=1){
        var u=LabPoint(a);var v=LabPoint(b);
        if(u.z<=.1f||v.z<=.1f)return;
        if(u.x<0&&v.x<0||u.x>W&&v.x>W||u.y<0&&v.y<0||u.y>H&&v.y>H)return;
        if(strokeWidth>1.7f)Line(u.x,u.y,v.x,v.y,strokeWidth+1.7f,ink,opacity*.46f);
        Line(u.x,u.y,v.x,v.y,strokeWidth,c,opacity);
    }
    void LotOutline(){
        var box=CurrentBox;
        var low=box.min;var top=box.max;
        int col=LabReadOnly?gold:teal;
        var row=Up(top.y-low.y);
        for(int j=0;j<4;j++){
            Vector3 CornerPoint(int k)=>V((k&3)==0||(k&3)==3?low.x:top.x,low.y,(k&3)<2?low.z:top.z);
            var a=CornerPoint(j);var b=CornerPoint(j+1);
            LabLine(a,b,1.7f,col,.76f);LabLine(a+row,b+row,2.2f,col,.9f);
            LabLine(a,a+row,1.3f,col,.76f);
            LabLine(a+row,a+row+Vector3.ClampMagnitude(b-a,1.32f),3.5f,paper);
            LabLine(a+row,a+row*.86f,3.5f,paper);
        }
    }
}
