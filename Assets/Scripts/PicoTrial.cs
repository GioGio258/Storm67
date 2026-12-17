using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{

    // Controller frames go through the same input, menu, aiming, and camera paths as
    // OpenXR. The desktop harness also draws two measured eye offsets to real targets.
    IEnumerator VrPress(int bits,int frames=1){
        tracking.buttons=bits;
        for(int i=0;i<frames;i++)yield return null;
        tracking.buttons=0;
        yield return null;
    }
    void VrHover(float x,float y){
        var at=V((x/VrW-.5f)*HalfPanel*2,(VrH*.5f-y)*HalfPanel*2/VrW,PanelDistance);
        tracking.point=Quaternion.LookRotation(vrHome+vrPanel*at-tracking.hand);
    }
    void VerifyPicoFeed(string key){
        var last=RenderTexture.active;RenderTexture.active=viewFeed;
        var sample=new Texture2D(52,52,TextureFormat.RGB24,false);
        sample.ReadPixels(new Rect(viewFeed.width/2-26,viewFeed.height/2-26,52,52),0,0);
        sample.Apply();
        int maximum=0;
        foreach(var pix in sample.GetPixels32())maximum=Max(maximum,Max(pix.r,Max(pix.g,pix.b)));
        Check(maximum>16&&vrScreen.mainTexture==viewFeed&&viewFeed.IsCreated(),key+" video rendered max="+maximum);
        RenderTexture.active=last;Destroy(sample);
    }
    IEnumerator StereoProof(string key,bool pair=false){
        yield return null;yield return new WaitForEndOfFrame();
        int w=pair?932:1536,h=pair?932:864;
        var old=RenderTexture.active;
        if(vrPanelActive)VerifyPicoFeed(key);
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
        var p=new Texture2D(pair?2*w:w,h,TextureFormat.RGB24,false);
        var eye=visorCam.transform.position;
        float f=visorCam.fieldOfView;
        visorCam.fieldOfView=pair?87:vrPanelActive?57:59;
        visorCam.targetTexture=rt;visorCam.aspect=(float)w/h;
        for(int j=0;j<(pair?2:1);j++){
            visorCam.transform.position=eye+visorCam.transform.right*(pair?(j==0?-.032f:.032f):0);
            visorCam.Render();RenderTexture.active=rt;
            p.ReadPixels(new Rect(0,0,w,h),w*j,0,false);
        }
        p.Apply();
        visorCam.targetTexture=null;visorCam.ResetAspect();visorCam.transform.position=eye;visorCam.fieldOfView=f;
        RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);
        int light=0,invalid=0,parallax=0;
        var pixels=p.GetPixels32();
        for(int y=0;y<h;y+=5)for(int x=0;x<w;x+=5){
            int i=y*p.width+x;var c=pixels[i];
            if(c.r>56||c.g>86||c.b>110)light++;
            if(c.r>250&&c.b>250&&c.g<8)invalid++;
            if(pair&&Abs(c.g-pixels[i+w].g)>23)parallax++;
        }
        Check(light>900&&invalid<40,key+" rendered light="+light+" invalid="+invalid);
        if(pair)Check(parallax>200,key+" different left and right samples="+parallax);
        if(SaveTestPhoto(key))System.IO.File.WriteAllBytes(System.IO.Path.Combine(CapturePath,key+".png"),p.EncodeToPNG());
        Destroy(p);
    }
    // Leave through the same controls used by a headset player. The new scene
    // must own just one tracked camera, one listener and a fresh panel.
    IEnumerator PicoMapCycle(){
        int first=Command("-strip")?1:0;
        if(loadStep!=0){checks=roundChecks;errors=roundErrors;}
        Check(vr&&vrHaveOrigin&&visorCam.enabled&&cam.targetTexture==viewFeed&&vrPanelActive,"XR rig after scene "+loadStep);
        Check(FindObjectsOfType<AudioListener>().Length==1&&Camera.main==visorCam,"single listener and tracked main camera");
        Check(arena==(loadStep==1?1-first:first)&&ready&&sectorProblem==null&&facePools.Count>0,"expected map "+SectorKey);
        if(loadStep==0){
            loadStep=1;roundChecks=checks;roundErrors=errors;
            yield return VrPress(GripKey);
            if(!transition)Check(false,"right grip switches map");
            yield break;
        }
        if(loadStep==1){
            Check(page==Page.Lobby&&!playing&&vrLoggedTracking,"map switch restores input");
            VerifyPicoFeed("second map");
            VrHover(188,428);yield return new WaitForSeconds(.18f);
            yield return VrPress(FireKey);
            Check(page==Page.Setup,"open setup on second map");
            VrHover(first==0?536:951,295);
            // Menu debounce uses real time even under accelerated simulation.
            while(Time.unscaledTime-lastChange<.18f)yield return null;
            yield return null;
            yield return VrPress(FireKey);
            Check(tempArena==first,$"select original map by ray {pointer} area {mx+217} {my+209} page={page} elapsed={Time.unscaledTime-lastChange:F4}");
            if(tempArena!=first)yield break;
            loadStep=2;roundChecks=checks;roundErrors=errors;
            yield return VrPress(AKey);
            if(!transition)Check(false,"configuration restarts map");
            yield break;
        }
        Check(page==Page.Deploy&&playing&&!quickRestart,"fresh deployment after map cycle");
        yield return VrPress(AKey);
        yield return null;
        Check(active&&player.Live&&VrNative&&vrDot.gameObject.activeSelf,"fresh player after map cycle");
        yield return VrPress(MenuKey);
        Check(page==Page.Pause&&Time.timeScale==0&&vrPanelActive,"pause after map cycle");
        yield return VrPress(BKey);
        Check(active&&Time.timeScale==1&&!vrPanelActive,"return to tracked game");
        Debug.Log("S67_PICO_SIMULATION map cycle "+SectorKey+" checks="+checks+" failed="+errors);
    }
    IEnumerator PicoTrial(){
        Time.captureDeltaTime=1f/72;
        if(Command("-pico-cycle")){yield return PicoMapCycle();yield break;}
        string id=SectorKey+"Pico";
        Check(vr&&vrHaveOrigin&&page==Page.Lobby&&cam.targetTexture==viewFeed&&visorCam.enabled,"PICO cameras ready");
        Check(!lens.enabled&&vrPanelActive&&visorCam.cullingMask==1<<VrLayer&&ui.PanelMesh.vertexCount>0,"layer isolation and world-space interface");
        Check(VrIntersection(new Ray(Vector3.zero,Vector3.back)).x<0,"no selection behind player");
        Check(Radial(new Vector2(.01f,.03f))==Vector2.zero&&Radial(Vector2.one).magnitude<=1.00001f,"analog deadzone");
        VrHover(247,543);
        yield return new WaitForSeconds(.18f);
        Check(vrInside&&Vector2.Distance(vrPointer,new Vector2(247,543))<1.5f,"hand ray to menu "+vrPointer);
        yield return StereoProof(id+"Home");
        yield return VrPress(FireKey);
        Check(page==Page.Guide,"trigger click opens guide");
        if(page!=Page.Guide)PageTo(Page.Guide);
        yield return StereoProof(id+"Guide");
        yield return VrPress(BKey);
        Check(page==Page.Lobby,"B back");
        VrHover(188,428);
        while(Time.unscaledTime-lastChange<.22f)yield return null;
        yield return null;
        Check(vrInside&&Vector2.Distance(pointer,new Vector2(188,428))<2,"custom button pointer "+pointer);
        yield return VrPress(FireKey);
        Check(page==Page.Setup,"click custom match page="+page);
        if(page!=Page.Setup)ShowSetup();
        yield return VrPress(AKey);
        Check(page==Page.Deploy,"A deployment");
        if(page!=Page.Deploy)yield break;
        yield return StereoProof(id+"Deploy");
        yield return VrPress(AKey);
        Check(active&&player.Live,"deploy infantry");
        if(!active)yield break;
        QuietTest();
        tracking.point=Quaternion.identity;
        var p=TestRoad();
        yield return Dress(0,p,TestRoad(15));
        Check(!vrPanelActive&&!cam.enabled&&vrDot.gameObject.activeSelf&&vrSlate.gameObject.activeSelf,"stereo foot HUD");
        var old=visorCam.transform.rotation;var start=visorCam.transform.position;
        tracking.gaze=Quaternion.Euler(-6,22,2);tracking.eyes=V(.06f,.02f,.013f);
        yield return null;yield return null;
        Check(Quaternion.Angle(old,visorCam.transform.rotation)>19&&Vector3.Distance(start,visorCam.transform.position)>.032f,"independent head translation and rotation");
        tracking.gaze=Quaternion.identity;tracking.eyes=default;tracking.point=Quaternion.Euler(16,-10,0);
        yield return new WaitForSeconds(.12f);
        Check(Vector3.Angle(LookDirection,visorCam.transform.forward)>9,"independent controller aim");
        Check(Vector3.Angle(hand.forward,vrHandRot*Vector3.forward)<1&&Vector3.Distance(hand.position,vrHandPoint)<.2f,"weapon follows controller");
        yield return StereoProof(id+"Eyes",true);
        Check(Shader.IsKeywordEnabled("STORM_XR")&&facePools.TrueForAll(b=>b.count*4<=4194304),"portable shading and GPU buffers");
        long visible=0;
        int sections=0;
        var planes=GeometryUtility.CalculateFrustumPlanes(visorCam);
        foreach(var tile in facades)if(tile.renderer.enabled&&GeometryUtility.TestPlanesAABB(planes,tile.renderer.bounds)){
            visible+=tile.lod==0?tile.full:tile.lod==1?tile.mid:tile.far;
            sections++;
        }
        Debug.Log($"S67_PICO_GEOMETRY sections={sections} quads={visible} buffers={facePools.Count}");
        for(int s=0;s<97;s++)PicoBudget(1f/36);
        Check(vrPressure==2,"sustained load reduces detail radius");
        for(int s=0;s<900;s++)PicoBudget(1f/72);
        Check(vrPressure==0,"detail radius recovers after sustained headroom");
        PicoScale();
        tracking.eyes=V(.18f,.03f,-.11f);
        yield return null;yield return null;
        var pivot=visorCam.transform.position-player.Eye;
        var oldYaw=yaw;tracking.turn=Vector2.right;
        yield return new WaitForSeconds(.155f);
        Check(Abs(DeltaAngle(oldYaw,yaw)-30)<.01f,"one snap per thumbstick deflection");
        Check(Vector3.Distance(pivot,visorCam.transform.position-player.Eye)<.012f,"snap pivots about the current eyes");
        tracking.turn=Vector2.zero;yield return null;
        tracking.turn=Vector2.left;yield return null;
        tracking.turn=Vector2.zero;tracking.eyes=default;
        yield return null;
        int n=shots;
        tracking.right=false;tracking.buttons=FireKey;yield return null;yield return null;
        Check(!Firing&&!vrDot.gameObject.activeSelf&&shots==n,"tracking loss blocks fire");
        tracking.right=true;tracking.turn=Vector2.right;
        yield return null;yield return null;
        Check(!Firing&&shots==n&&Abs(DeltaAngle(oldYaw,yaw))<.01f,"waking right pad cannot fire or turn");
        tracking.buttons=0;tracking.turn=default;yield return null;
        tracking.left=false;yield return null;
        tracking.left=true;tracking.buttons=SightKey;tracking.walk=Vector2.up;yield return null;
        Check(!aiming&&tracking.walk==Vector2.zero&&tracking.right,"left pad waits for neutral");
        tracking.buttons=0;tracking.walk=default;yield return null;
        tracking.head=false;yield return null;yield return null;
        Check(page==Page.Pause&&Time.timeScale==0&&!vrInside&&vrPanelActive,"headset loss pauses match");
        tracking.head=true;tracking.buttons=AKey|FireKey;yield return null;yield return null;
        Check(page==Page.Pause&&!Firing&&vrButtons==0,"resume buttons quarantined");
        tracking.buttons=0;yield return null;yield return VrPress(BKey);
        Check(active&&Time.timeScale==1,"resume by B after tracking recovery");
        picoWindow=false;PicoFocusChange();
        tracking.buttons=AKey|FireKey;yield return null;
        picoWindow=true;PicoFocusChange();yield return null;yield return null;
        Check(page==Page.Pause&&vrButtons==0&&shots==n,"switching apps isolates input");
        tracking.buttons=0;yield return null;
        yield return VrPress(BKey);
        Check(active&&Time.timeScale==1,"safe manual resume after switching apps");
        if(!active)yield break;
        tracking.buttons=ShiftKey|FireKey;yield return null;
        tracking.buttons=FireKey;yield return new WaitForSeconds(.1f);
        Check(shots==n&&!Firing,"release modifier cannot fire");
        tracking.buttons=0;yield return null;
        yield return VrPress(FireKey,7);
        Check(shots>n,"tracked trigger fired");
        tracking.point=Quaternion.identity;
        yield return VrPress(ShiftKey|BKey);
        Check(player.kit==1,"modifier B equips secondary");
        yield return VrPress(ShiftKey|XKey);
        Check(player.kit==2,"modifier X uses gadget one");
        yield return VrPress(ShiftKey|YKey);
        Check(player.kit==3,"modifier Y uses gadget two");
        yield return VrPress(ShiftKey|AKey);
        Check(player.kit==0,"modifier A equips primary");
        tracking.buttons=ShiftKey;yield return StereoProof(id+"Keys");
        tracking.buttons=SightKey;yield return new WaitForSeconds(.24f);
        Check(aiming&&GlassView&&vrPanelActive&&viewFeed.IsCreated(),"scope is stabilised");
        yield return StereoProof(id+"Scope");
        tracking.buttons=0;yield return new WaitForSeconds(.2f);
        Check(!aiming&&!vrPanelActive,"scope release restores binocular camera");
        yield return VrPress(ShiftKey|SightKey);
        Check(page==Page.Orders&&vrPanelActive,"tactical map");
        yield return VrPress(BKey);
        yield return VrPress(MenuKey);
        Check(page==Page.Pause&&Time.timeScale==0,"controller pause");
        yield return VrPress(BKey);
        Check(page==Page.Play&&Time.timeScale==1,"controller resume");
        Vector3 before=player.Pos;
        tracking.walk=new Vector2(0,.81f);yield return new WaitForSeconds(.28f);tracking.walk=Vector2.zero;
        Check(Distance(before,player.Pos)>.49f,"left stick movement");
        OpenDeploy();deployCar=0;Deploy();
        yield return new WaitForSeconds(.23f);
        Check(Seat!=null&&vrPanelActive,"external vehicle view");
        if(Seat!=null){
            yield return VrPress(ShiftKey|GripKey);
            Check(cockpit&&VrCabin&&!vrPanelActive,"cockpit is tracked");
            float beforeAim=yaw,beforeTurn=Time.time,beforeTurret=Seat.aim;
            tracking.turn=Vector2.right;
            yield return new WaitForSeconds(.09f);
            float turned=DeltaAngle(beforeAim,yaw),gunTurn=DeltaAngle(beforeTurret,Seat.aim);
            Check(Abs(turned-(Time.time-beforeTurn)*77*2.116f*sensitivity)<.2f&&gunTurn>5,
                $"right stick traverses turret rig={Seat.type} look={turned:F2} gun={gunTurn:F2} elapsed={Time.time-beforeTurn:F4}");
            tracking.turn=Vector2.zero;
            float hull=Seat.yaw;tracking.gaze=Y(29);yield return null;yield return null;
            Check(Abs(DeltaAngle(hull,Seat.yaw))<3&&Vector3.Angle(visorCam.transform.forward,cam.transform.forward)>25,"free look independent of hull");
            yield return StereoProof(id+"Seat",true);
            tracking.gaze=Quaternion.identity;
            yield return VrPress(ShiftKey|BKey);
            Check(Seat.bay.driverKit==1,"mounted weapon two");
            yield return VrPress(BKey);
            Check(Seat==null&&VrWalk,"dismount");
            if(Seat!=null)Leave(player,true);
        }
        yield return Dress(0,TestRoad(),TestRoad(-7)+XZ(0,11));
        var bot=actors.Find(u=>u.team!=side);
        Spawn(bot,TestRoad(16));bot.invulnerable=0;bot.primary=1;bot.kit=0;
        Hurt(player,bot,200,bot.Eye,false,new Strike(bot,ItemLabel(1)));
        yield return new WaitForSeconds(1.15f);
        Check(page==Page.Down&&vrPanelActive&&silhouette!=null&&received[0].method=="M250","stabilised kill view with damage");
        Check(Quaternion.Angle(visorCam.transform.rotation,tracking.gaze)<.01f,"death animation does not force headset rotation");
        yield return StereoProof(id+"Last");
        yield return VrPress(AKey);
        yield return new WaitForSeconds(.18f);
        Check(page==Page.Deploy&&silhouette==null,"deploy clears highlight");
        tracking.eyes=V(-.15f,.24f,-.06f);tracking.gaze=Y(31);
        tracking.buttons=RunKey|DuckKey;
        float pressedAt=Time.unscaledTime;
        while(Time.unscaledTime-pressedAt<.78f)yield return null;
        tracking.buttons=0;yield return null;
        Check(Vector3.Distance(vrHome,tracking.eyes)<.002f&&Abs(DeltaAngle(vrAnchor,31))<.1f,"recenter from both sticks "+vrAnchor+" at "+vrHome);
        Debug.Log("S67_PICO_SIMULATION "+id+" checks="+checks+" failed="+errors);
    }
}
