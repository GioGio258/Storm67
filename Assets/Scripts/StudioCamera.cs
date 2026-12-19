using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    int labClicks,labZone,labItem,labStructure;
    float labClickUntil,labYaw,labPitch,labRange,labModelTurn,labModelTilt,labModelSize=1;
    Vector3 labCenter,labOrbitPivot;
    bool labOrbit;
    bool StudioCtrl=>Held(KeyCode.LeftControl)||Held(KeyCode.RightControl);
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
        StartDesign();BeginMarkerPreview();build=BuildMode.Select;studioSelect=StudioSelect.Point;ClearStudioSelection();
        designBuildings.Clear();
        foreach(var h in blocks)if(!h.pavement&&!h.ruin&&!h.rubble)designBuildings.Add(h);
        foreach(var h in barriers)if(!h.pavement&&!h.ruin&&!h.rubble&&!designBuildings.Contains(h))designBuildings.Add(h);
        labStructure=Max(0,designBuildings.FindIndex(h=>!h.permanent&&!h.span&&!h.landmark&&h.gameFrame&&h.floors>=1));
        labItem=0;labType=0;labVehicle=false;labZone=Min(LabSites.Length-1,openedBreach?0:2);sectionKey=null;
        labCenter=StartingLand();
        labYaw=arena==0?158:27;labPitch=49;labRange=52;
        RefreshCableStudio(true);ReadCableEnds();SelectLab((LabTab)tab);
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
    Camera labPreviewCamera;
    RenderTexture labPreviewTexture;
    void ReleaseLabPreview(){
        if(labPreviewCamera){labPreviewCamera.targetTexture=null;Destroy(labPreviewCamera.gameObject);}
        if(labPreviewTexture){
            if(ui!=null&&ui.sightPreview==labPreviewTexture)ui.sightPreview=null;
            labPreviewTexture.Release();Destroy(labPreviewTexture);
        }
        labPreviewTexture=null;labPreviewCamera=null;
    }
    void CloseLabModel(){
        if(!focusedBody)return;
        HideExhibit();tourTab=savedTour;exhibits[5]=oldExhibit;exhibits[4]=savedRigIndex;focusedBody=false;
        ReleaseLabPreview();
    }
    void ModelInLab(){
        // Equipment is an optional, isolated preview. The map camera stays put
        // even while rotating a gun or zooming in on a vehicle.
        if(focusedBody)HideExhibit();
        tourTab=labVehicle?4:5;exhibits[tourTab]=labVehicle?labType:labItem;BuildExhibit();focusedBody=true;
        stagePanel.SetActive(false);
        const int layer=31;
        foreach(var t in exhibit.GetComponentsInChildren<Transform>(true))t.gameObject.layer=layer;
        if(!labPreviewCamera){
            labPreviewCamera=Node("装备检视",V(0,1024,0)).AddComponent<Camera>();
            labPreviewCamera.enabled=false;labPreviewCamera.cullingMask=1<<layer;
            labPreviewCamera.clearFlags=CameraClearFlags.SolidColor;
            labPreviewCamera.backgroundColor=C(studioCard);
            labPreviewCamera.nearClipPlane=.008f;labPreviewCamera.farClipPlane=180;labPreviewCamera.fieldOfView=27;
            labPreviewCamera.allowHDR=false;labPreviewCamera.useOcclusionCulling=false;
            labPreviewTexture=new RenderTexture(Min(Screen.width,1920),Min(Screen.height,1080),24,RenderTextureFormat.ARGB32){
                name="装备预览",antiAliasing=2,filterMode=FilterMode.Bilinear};
            labPreviewCamera.targetTexture=labPreviewTexture;
        }
        labModelSize=1;labModelTilt=labModelTurn=0;
    }
    Vector3 ModelPreviewPoint(Vector3 p){
        var uv=labPreviewCamera.WorldToViewportPoint(p);
        return V(uv.x*W,(1-uv.y)*H,uv.z);
    }
    void SelectLab(LabTab tab){
        CompleteGesture();CloseLabModel();lab=tab;labOrbit=false;CancelStudioSelection();
        showBrush=false;studioTipUntil=0;
        labCablePick=0;
        if(tab==LabTab.Cable)RefreshCableStudio(labReload);
        StudioMotion(0);
    }
    void CycleLab(int step){
        CompleteGesture();
        if(lab==LabTab.Structure){
            ClearStudioSelection();
            int n=designBuildings.Count;
            if(n==0)return;
            labStructure=(n+labStructure+step)%n;sectionKey=null;FrameLot();
        }else if(lab==LabTab.Zone){
            labZone=(LabSites.Length+labZone+step)%LabSites.Length;FrameZone();
        }else if(lab==LabTab.Item){
            if(labVehicle)labType=(labType+vehicles.Length+step)%vehicles.Length;
            else labItem=(FirearmCount+labItem+step)%FirearmCount;
            if(focusedBody)ModelInLab();
        }else if(lab==LabTab.Cable)FrameCable(step);
        else if(lab==LabTab.Terrain)brushType=(brushType+brushNames.Length+step)%brushNames.Length;
        StudioMotion(0);
    }
    void FrameLot(){
        var b=CurrentBox;
        labCenter=b.center;
        float startYaw=arena==0?-32:147;
        labPitch=33;labYaw=startYaw;
        labRange=Clamp(b.size.magnitude*1.74f,13,154);
        var house=LabShell;
        if(house==null||!house.gameFrame)return;
        // Surveyed rooms often sit inside a second imported facade. Find
        // an actual sight line before centering the editing reticle.
        var offset=V((.5f-SceneX/W)*2*Tan(24*Deg2Rad)*cam.aspect,.012f,-1);
        foreach(float distance in new[]{labRange,b.size.magnitude*.91f,b.size.magnitude*.62f})
        foreach(float pitchAngle in new[]{33f,14f,53f}){
            for(int k=0;k<16;k++){
                float direction=startYaw+(k%2==0?k:-k)*11.25f;
                var from=labCenter+Quaternion.Euler(pitchAngle,direction,0)*offset*distance;
                if(from.y<Height(from)+.44f||Physics.CheckSphere(from,.18f,Scenery,QueryTriggerInteraction.Ignore))continue;
                var aim=labCenter-from;
                if(!Physics.Raycast(from,aim.normalized,out var pick,aim.magnitude+b.extents.magnitude,
                    Scenery&~(1<<Detail),QueryTriggerInteraction.Ignore)||pick.collider.gameObject!=house.go)continue;
                labPitch=pitchAngle;labYaw=direction;labRange=distance;
                return;
            }
        }
    }
    float FittedZoneRange(){
        var source=LabBorder(labZone);var e=LabZoneEdit(labZone);
        float wx=1,wz=1;
        var anchor=LabSites[labZone].pos;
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
        labCenter=LabSites[labZone].pos;labPitch=73;labYaw=0;
        labRange=FittedZoneRange();
    }
    void RestoreLabView(){
        if(focusedBody){labModelTurn=labModelTilt=0;labModelSize=1;}
        else if(lab==LabTab.Structure)FrameLot();
        else if(lab==LabTab.Zone)FrameZone();
        else if(lab==LabTab.Cable&&labCableA.HasValue&&labCableB.HasValue)FocusCable();
        else{
            labCenter=StartingLand();labYaw=arena==0?158:27;labPitch=49;labRange=52;
        }
        StudioMotion(0);
    }
    void StudioKeys(){
        if(pendingLab!=LabAction.None){
            if(Key(KeyCode.Escape))pendingLab=LabAction.None;
            return;
        }
        if(Key(KeyCode.Escape)){if(!CancelStudioSelection())RequestDesign(LabAction.Lobby);return;}
        if(Held(KeyCode.LeftControl)||Held(KeyCode.RightControl)){
            if(Key(KeyCode.S))SaveDesign();
            if(Key(KeyCode.Z))ChangeHistory(Held(KeyCode.LeftShift)||Held(KeyCode.RightShift));
            else if(Key(KeyCode.Y))ChangeHistory(true);
            return;
        }
        if(!vr&&lab==LabTab.Structure&&build==BuildMode.Select){
            if(Key(KeyCode.B))studioSelect=StudioSelect.Box;
            if(Key(KeyCode.C))studioSelect=StudioSelect.Circle;
            if(Key(KeyCode.L))studioSelect=StudioSelect.Lasso;
        }
        for(int i=0;i<labNames.Length;i++)if(Key(KeyCode.Alpha1+i))SelectLab((LabTab)i);
        if(lab==LabTab.Structure&&Key(KeyCode.R)&&build!=BuildMode.Select)RotatePart();
        if(Key(KeyCode.F))RestoreLabView();
        if(Key(KeyCode.LeftBracket)||Key(KeyCode.LeftArrow))CycleLab(-1);
        if(Key(KeyCode.RightBracket)||Key(KeyCode.RightArrow))CycleLab(1);
    }
    void StudioMotion(float dt){
        if(pendingLab!=LabAction.None){labOrbit=false;CancelStudioSelection();return;}
        var ctrl=StudioCtrl;
        float wheel=OverScene&&!exam&&dt>0&&!studioSelecting?PointerScroll:0;
        if(!vr){
            if(!HeldClick(2))labOrbit=false;
            if(dt>0&&Click(2)&&!studioSelecting){
                var mouse=Input.mousePosition;
                float mx=W*mouse.x/Max(1,Screen.width),my=H*(1-mouse.y/Max(1,Screen.height));
                labOrbit=mx>228&&mx<InspectorX-10&&my>84&&my<H-66;
                if(labOrbit){
                    if(Physics.Raycast(cam.ScreenPointToRay(mouse),out var hit,740,Scenery,QueryTriggerInteraction.Ignore))
                        labOrbitPivot=hit.point;
                    else labOrbitPivot=labCenter;
                }
            }
        }
        bool pan=labOrbit&&AddSelection&&!focusedBody;
        bool turning=dt>0&&!studioSelecting&&(HeldClick(1)||labOrbit);
        float dx=turning?PointerDX:0,dy=turning?PointerDY:0;
        if(focusedBody){
            labModelTurn+=dx*3.6f;
            labModelTilt=Clamp(labModelTilt-dy*3.1f,-82,82);
            labModelSize=Clamp(labModelSize-wheel*.079f,.52f,1.72f);
            labPreviewCamera.aspect=cam.aspect;
            var at=labPreviewCamera.transform.position;
            var q=labVehicle?Quaternion.Euler(19+labModelTilt,137+labModelTurn,0):
                Quaternion.Euler(9+labModelTilt,-68+labModelTurn,-6);
            var local=LabModelFit(q)*labModelSize;
            exhibit.SetPositionAndRotation(at+local-q*exhibitPivot,q);
            if(dt==0||turning||Abs(wheel)>.001f||!labPreviewTexture.IsCreated())labPreviewCamera.Render();
            return;
        }
        labRange=Clamp(labRange*Pow(.886f,wheel),1.6f,373);
        if(!pan){
            labYaw=Repeat(labYaw+dx*2.7f,360);
            labPitch=Clamp(labPitch-2.46f*dy,!vr||lab==LabTab.Structure?-54:10,89.9f);
        }
        cam.fieldOfView=48;
        var rot=Quaternion.Euler(labPitch,labYaw,0);
        var offset=V((.5f-SceneX/W)*2*Tan(24*Deg2Rad)*cam.aspect,.012f,-1);
        if(labOrbit&&(Abs(dx)+Abs(dy)>.0001f)){
            if(pan){
                var shift=cam.transform.rotation*V(-dx,-dy,0)*Max(1,(labOrbitPivot-cam.transform.position).magnitude)*.023f;
                labCenter+=shift;labOrbitPivot+=shift;
            }else labCenter=StudioOrbitCenter(labOrbitPivot,cam.transform.position,cam.transform.rotation,rot,offset,labRange);
        }
        float x=ctrl?0:(Held(KeyCode.D)?1:0)-(Held(KeyCode.A)?1:0);
        float z=ctrl?0:(Held(KeyCode.W)?1:0)-(Held(KeyCode.S)?1:0);
        var dir=Vector3.ClampMagnitude(Y(labYaw)*XZ(x,z),1);
        if(!studioSelecting&&!labOrbit&&dir.sqrMagnitude>0&&dt>0){
            labCenter+=dir*dt*Max(7,labRange*.7f)*(Held(KeyCode.LeftShift)?2.6f:1);
            labCenter.x=Clamp(labCenter.x,-306,306);labCenter.z=Clamp(labCenter.z,-238,238);
            if(vr&&lab!=LabTab.Structure)labCenter.y=Height(labCenter);
        }
        if(!studioSelecting&&!labOrbit){
            int lift=vr?(lab==LabTab.Structure&&!ctrl?(Held(KeyCode.E)?1:0)-(Held(KeyCode.Q)?1:0):0):
                (Held(KeyCode.Space)?1:0)-(ctrl&&!Held(KeyCode.S)&&!Held(KeyCode.Z)&&!Held(KeyCode.Y)?1:0);
            labCenter.y=DesktopRules67.Lift(labCenter.y,lift,dt,labRange);
            if(vr&&lab==LabTab.Structure)labCenter.y=Clamp(labCenter.y,Height(labCenter)-.2f,205);
        }
        var pos=labCenter+rot*offset*labRange;
        float floor=Max(Height(pos)+(vr?1.37f:.43f),arena==0?WaterY+.4f:-20);
        float y=DesktopRules67.CameraHeight(pos.y,floor);
        if(!vr)labCenter.y+=y-pos.y;
        pos.y=y;
        cam.transform.SetPositionAndRotation(pos,rot);
    }
    // Rotate both the camera and its radius from the clicked point, then recover
    // the framing centre so releasing the button does not recenter the view.
    static Vector3 StudioOrbitCenter(Vector3 pivot,Vector3 position,Quaternion before,Quaternion after,Vector3 offset,float range)=>
        pivot+after*Quaternion.Inverse(before)*(position-pivot)-after*offset*range;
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
        ClearStudioSelection();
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
    void LotOutline()=>LotOutline(CurrentBox,LabReadOnly?gold:teal);
    void LotOutline(Bounds box,int col){
        var low=box.min;var top=box.max;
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
