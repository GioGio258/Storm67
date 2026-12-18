using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // The survey uses the live map before the round. No soldiers, tickets or awards
    // are created here. A changed map is reloaded before the first deployment.
    static int nextSurvey=-1,nextSubject;
    static readonly string[] tourTabs={"全景","桥梁","据点","地标","载具","装备","试走"};
    readonly int[] exhibits={0,0,2,0,0,0};
    int tourTab,tourParts;
    bool tourDirty,cleanView;
    float showStart,turntable,pitchTable,inspectZoom=1;
    readonly float[] touchedAt={-100,-100,-100,-100,-100,-100};
    Transform exhibit,displayRotor,displayTail;
    GameObject stagePanel;
    Vector3 exhibitPivot,displayAt;
    float showcaseWidth;
    // Cached local block centres and half-sizes. They are shared by all angles of one exhibit.
    Vector3[] displayCenters,displayHalf;
    int ExhibitIndex=>exhibits[tourTab];
    int ExhibitCount=>CountExhibits(tourTab);
    int CountExhibits(int tab)=>tab==0?3:tab==1?SurveyBridgeCount:tab==2?SiteCount:tab==4?vehicles.Length:tab==5?equipment.Length+1:1;
    bool TourTabAvailable(int tab)=>tab>=0&&tab<exhibits.Length&&CountExhibits(tab)>0;
    int SurveyBridgeCount=>Remade?RemadeSurveyBridges.Count:bridges.Count/4;
    Shell SurveyBridge=>!Remade&&exhibits[1]>=0&&exhibits[1]<SurveyBridgeCount?bridges[exhibits[1]*4+1]:null;
    (string name,RemadeDeck67 deck) SurveyRemadeBridge=>RemadeSurveyBridges[exhibits[1]];
    List<(string name,RemadeDeck67 deck)> remadeSurveyBridges;
    List<(string name,RemadeDeck67 deck)> RemadeSurveyBridges{
        get{
            if(remadeSurveyBridges!=null)return remadeSurveyBridges;
            remadeSurveyBridges=new List<(string,RemadeDeck67)>();
            if(!Remade)return remadeSurveyBridges;
            // Each marker must resolve to an existing named deck position in the
            // asset manifest. Do not render, damage or create bridge geometry here.
            foreach(var hint in TourSelection67.BridgeStops(arena)){
                foreach(var d in remadeMap.decks){
                    if(!TourSelection67.AtStop(d.x,d.z,hint.x,hint.z))continue;
                    remadeSurveyBridges.Add((hint.name,d));break;
                }
            }
            return remadeSurveyBridges;
        }
    }
    string SurveyLandmark=>!Remade?Landmark:arena==0?"雷达圆顶":"艺廊广场";
    Shell SurveyPost=>watchposts[exhibits[2]];
    void BeginSurvey(int tab){
        if(playing||transition)return;
        if(nextSurvey>=0){if(TourTabAvailable(tab))exhibits[tab]=nextSubject;nextSurvey=-1;}
        PageTo(Page.Survey);
        exhibition.SetActive(false);
        SelectExhibit(tab);
    }
    void ExitSurvey(bool deploy){
        HideExhibit();nextSurvey=-1;
        if(tourDirty){Restart(deploy);return;}
        exhibition.SetActive(true);
        MenuCamera();
        if(deploy)EnterRound();
        else PageTo(Page.Lobby);
    }
    void RefreshSurvey(bool switchArena){
        nextSurvey=tourTab;nextSubject=ExhibitIndex;
        if(switchArena)arena=1-arena;
        Restart(false);
    }
    void SurveyKeys(){
        if(Key(KeyCode.Escape)){if(cleanView)cleanView=false;else ExitSurvey(false);return;}
        if(Key(KeyCode.Return)||Key(KeyCode.KeypadEnter)){ExitSurvey(true);return;}
        if(Key(KeyCode.Tab)){RefreshSurvey(true);return;}
        if(Key(KeyCode.R)){if(tourDirty)RefreshSurvey(false);else SelectExhibit(tourTab);return;}
        if(Key(KeyCode.P))cleanView=!cleanView;
        if(Key(KeyCode.Alpha7)){EnterWalk();return;}
        if(Key(KeyCode.Space))TriggerExhibit();
        for(int i=0;i<6;i++)if(Key((KeyCode)((int)KeyCode.Alpha1+i))){SelectExhibit(i);break;}
        if(Key(KeyCode.Q)||Key(KeyCode.LeftArrow))CycleExhibit(-1);
        if(Key(KeyCode.E)||Key(KeyCode.RightArrow))CycleExhibit(1);
        inspectZoom=Clamp(inspectZoom*Exp(-PointerScroll*.093f),.54f,1.148f);
        if(HeldClick(1)){
            turntable+=PointerDX*3.1f;
            pitchTable-=PointerDY*1.63f;
            if(tourTab<4)turntable=Clamp(turntable,-22,22);
            pitchTable=Clamp(pitchTable,tourTab>=4?-11:-6,tourTab>=4?42:19);
        }
    }
    void CycleExhibit(int step){
        if(ExhibitCount<=1){
            SelectExhibit(TourSelection67.Adjacent(tourTab,step,exhibits.Length,TourTabAvailable));return;
        }
        exhibits[tourTab]=TourSelection67.Wrap(ExhibitIndex+step,ExhibitCount);
        SelectExhibit(tourTab);
    }
    void SelectExhibit(int tab){
        HideExhibit();
        if(!TourTabAvailable(tab))tab=0;
        tourTab=tab;exhibits[tab]=TourSelection67.Wrap(ExhibitIndex,ExhibitCount);
        showStart=Time.time;turntable=pitchTable=0;inspectZoom=1;
        if(tab>=4)BuildExhibit();
        SurveyMotion(0);
    }
    void HideExhibit(){
        if(tourTab==3){ApplyClimate();WeatherChange(0,true);SetTime();}
        if(exhibit){exhibit.gameObject.SetActive(false);Destroy(exhibit.gameObject);}
        exhibit=displayRotor=displayTail=null;
        if(stagePanel)stagePanel.SetActive(false);
        cam.nearClipPlane=.042f;
    }
    void BuildExhibit(){
        int k=ExhibitIndex;
        string asset=tourTab==4?chassis[k]:k==equipment.Length?"Depot":equipment[k];
        exhibit=Make(asset,default,0,null,Coat(side)).transform;
        if(tourTab==4)FitGunner(exhibit,k);
        tourParts=0;
        foreach(var joint in models[asset].joints)tourParts+=joint.blocks.Length;
        var list=exhibit.GetComponentsInChildren<Renderer>();
        var bounds=list[0].bounds;
        foreach(var r in list)bounds.Encapsulate(r.bounds);
        exhibitPivot=bounds.center;
        showcaseWidth=Max(bounds.size.x,Max(bounds.size.y,bounds.size.z));
        if(tourTab==4&&page!=Page.Studio){
            displayAt=ShowParking(k);
            displayRotor=exhibit.Find("rotorMain");displayTail=exhibit.Find("tailFan");
        }else{
            // A softly lit workbench behind the actual game asset, independent of weather.
            if(!stagePanel){
                stagePanel=Node("陈列台",Vector3.forward*5,cam.transform);
                stagePanel.transform.localScale=V(35,12,.035f);
                RenderMesh(stagePanel,cube,false,Mat("Display"));
            }
            displayCenters=new Vector3[tourParts];displayHalf=new Vector3[tourParts];
            int i=0;
            foreach(var joint in models[asset].joints)foreach(var part in joint.blocks){
                displayCenters[i]=part.Pos-exhibitPivot;displayHalf[i++]=part.Size*.5f;
            }
            stagePanel.transform.localPosition=Vector3.forward*Max(5,showcaseWidth*6);
            float back=stagePanel.transform.localPosition.z;
            stagePanel.transform.localScale=V(Max(65,back*cam.aspect),Max(20,back),.035f);
            stagePanel.SetActive(true);
            var light=new MaterialPropertyBlock();light.SetFloat("_Portrait",2);
            foreach(var r in list){r.SetPropertyBlock(light);r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
        }
    }
    // For each edge of the free viewport project the farthest block corner on that
    // plane's normal. Fit actual geometry rather than a fixed distance for a given class.
    float DisplayExtent(Vector3 n){
        var m=V(Abs(n.x),Abs(n.y),Abs(n.z));
        float peak=-1e6f;
        for(int i=0;i<displayCenters.Length;i++)
            peak=Max(peak,Vector3.Dot(n,displayCenters[i])+Vector3.Dot(m,displayHalf[i]));
        return peak;
    }
    Vector3 FrameDisplay(Quaternion modelRotation){
        var inverse=Quaternion.Inverse(modelRotation)*cam.transform.rotation;
        float slope=Tan(13.5f*Deg2Rad);
        float sideSpace=.711f*slope*cam.aspect,above=.697f*slope,below=.456f*slope;
        float right=DisplayExtent(inverse*V(1,0,-sideSpace));
        float left=DisplayExtent(inverse*V(-1,0,-sideSpace));
        float top=DisplayExtent(inverse*V(0,1,-above));
        float bottom=DisplayExtent(inverse*V(0,-1,-below));
        float d=Max(showcaseWidth*1.52f,Max((right+left)/(2*sideSpace),(top+bottom)/(above+below)));
        return cam.transform.TransformPoint(V((left-right)/2,(bottom-top+(above-below)*d)/2,d));
    }
    static Vector3 ShowParking(int k){
        if(IsWing(k))return arena==0?V(27,65,123):V(83,87,41);
        if(k==2)return arena==0?V(11,24,107):V(79,35,47);
        if(k==3&&arena==0)return V(19,WaterY,92);
        return arena==0?AtGround(18,156.15f,.129f):AtGround(87,86,.157f);
    }
    bool TourBusy=>Time.time-touchedAt[tourTab]<(tourTab==3?.65f:1.55f)||tourTab==1&&mending.Count>0;
    void TriggerExhibit(){
        if(transition||TourBusy)return;
        if(tourTab==0){SelectExhibit(TourTabAvailable(1)?1:2);return;}
        if(tourTab==1&&Remade){CycleExhibit(1);return;}
        if(tourTab==1&&SurveyBridge==null){SelectExhibit(0);return;}
        if(tourTab==2&&SurveyPost==null)return;
        if(tourTab>=4){CycleExhibit(1);return;}
        if(tourTab==2&&(SurveyPost.damaged||RemoveWakePost(ExhibitIndex)&&!shelters.Exists(s=>s.site==ExhibitIndex&&s.Standing))){RefreshSurvey(false);return;}
        touchedAt[tourTab]=Time.time;tourDirty=true;
        if(tourTab==1&&SurveyBridge.ruin){RepairWay(null,SurveyBridge);return;}
        if(tourTab==3){WeatherChange(weather==0?3:weather==3?2:weather==2?1:0);return;}
        var p=tourTab==1?SurveyBridge.origin+Up(.12f):SurveyPost.origin+Up(1.08f);
        if(tourTab==2&&RemoveWakePost(ExhibitIndex)){
            foreach(var wall in shelters)if(wall.site==ExhibitIndex)Displace(wall.point+Up(.81f),3.7f,6.1f,false);
        }else Displace(p,7.2f*.842f,7.6f,false);
        ImpactFx(p,7.2f,skyLite,true);
    }
    void OrbitExhibit(Vector3 focus,Vector3 offset,float angle){
        var direction=Y(turntable)*offset;
        var right=Vector3.Cross(Vector3.up,direction).normalized;
        direction=Quaternion.AngleAxis(-pitchTable,right)*direction;
        cam.transform.position=focus+direction;cam.transform.LookAt(focus);
        cam.fieldOfView=angle*inspectZoom;
    }
    void SurveyMotion(float dt){
        float t=Time.time-showStart;
        int k=ExhibitIndex;
        if(tourTab==0){
            var aim=arena==0?V(-51,7,169):V(124,14,46);
            var p=arena==0?V(1,38,77):V(39,44,129);
            if(k==1){
                p=arena==0?V(-63,224,-229):V(-121,161,-149);
                aim=arena==0?V(2,-4,-1):V(26,3,14);
            }else if(k==2){
                p=arena==0?V(-9,8.36f,153.4f):AtGround(35,52,2.1f);
                aim=arena==0?V(40,6.51f,158):V(109,12,76);
            }
            float sway=k==2?.019f:1;
            OrbitExhibit(aim,p-aim+XZ(Sin(t*.13f)*11,Sin(t*.19f)*4.7f)*sway,k==1?67:k==2?58:60);
        }else if(tourTab==1){
            if(Remade){
                var d=SurveyRemadeBridge.deck;
                var aim=V(d.x,d.top,d.z);
                var offset=d.width>=d.depth?V(5,12,-24):V(-23,13,6);
                OrbitExhibit(aim,offset,54);
            }else if(SurveyBridge!=null){
                var aim=SurveyBridge.origin+Up(.12f);
                OrbitExhibit(aim,arena==1?V(-22,13,7):k==0?V(7,11,-24):k<=2?V(6,10,19):V(-4,10,-22),54);
            }
        }else if(tourTab==2){
            ZoneView(k,out var look,out var offset);
            OrbitExhibit(look,offset,61);
            cam.nearClipPlane=Drain(k)?.12f:8;
        }else if(tourTab==3){
            var pos=arena==0?V(-45,20,-21):V(-42,18,32);
            var aim=Up(14.5f);
            if(Remade){
                aim=arena==0?AtGround(-64,203,10.2f):AtGround(209,201,1.15f);
                OrbitExhibit(aim,arena==0?V(-36,16,-29):V(-16,8,19),51);
            }else if(mast!=null)OrbitExhibit(mast.origin+aim,pos-aim,51);
            else OrbitExhibit(SiteAt(0)+Up(2),V(-24,16,-20),51);
        }else if(tourTab==4){
            bool boat=arena==0&&k==3;
            float bob=Sin(t*2.15f)*(boat?.068f:k==2?.21f:IsWing(k)?.35f:0);
            exhibit.SetPositionAndRotation(displayAt+Up(bob),Quaternion.Euler(boat?1.31f*Sin(t*1.42f):0,90,boat?1.63f*Sin(t):0));
            if(displayRotor)displayRotor.Rotate(0,860*dt,0);
            if(displayTail)displayTail.Rotate(-1280*dt,0,0);
            float d=IsWing(k)?18.7f:k==2?17.4f:k==0?9.35f:boat?11.15f:9.6f;
            OrbitExhibit(displayAt+Up(k==2?1.72f:IsWing(k)?1.44f:1.28f),
                Y(12*Sin(t*.21f))*V(.76f,.316f,-.73f)*d,37);
        }else{
            var at=V(-64,232,0);
            var backdrop=at+Vector3.forward;
            cam.transform.position=at;cam.transform.LookAt(backdrop);
            cam.fieldOfView=27*inspectZoom;
            var rotation=cam.transform.rotation*Quaternion.Euler(10.2f+pitchTable,-62+turntable+15*Sin(t*.317f),-7);
            var center=FrameDisplay(rotation);
            exhibit.SetPositionAndRotation(center-rotation*exhibitPivot,rotation);
        }
    }
    void ZoneView(int k,out Vector3 aim,out Vector3 offset){
        if(Drain(k)){
            aim=SiteAt(k)+Up(1.094f)+XZ(-1.7f,0);
            offset=V(3.1f,1.49f,-12.43f);return;
        }
        Vector3 direction=Flat(watchposts[k].origin-SiteAt(k)).normalized;
        aim=SiteAt(k)+Up(1.32f);
        offset=-direction*16.59f+Up(9.78f)+Y(90)*direction*5.61f;
        if(WakeConquest&&k==1||arena==0&&Assault&&k==0)offset=V(3.2f,14.7f,15.2f);
        if(WakeConquest&&k==2||arena==0&&Assault&&k==1)offset=V(16.6f,12.9f,-7.2f);
        if(arena==0&&(k==WreckFlag||Assault&&k==4))offset=V(18.9f,15.8f,-13.7f);
        if(arena==1&&k==3)offset=V(-17.1f,11.66f,-3.04f);
    }
}
