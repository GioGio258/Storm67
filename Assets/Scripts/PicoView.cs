using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{

    // A tracked stereo camera draws the actual battlefield. The normal game camera
    // also serves as a scope, TV link and spectator camera on a stationary surface.
    const int VrLayer=29;
    const float VrW=1366,VrH=768,VrAspect=VrW/VrH,PanelDistance=1.96f,HalfPanel=1.61f;
    const float VisorFov=48f;
    Camera visorCam;
    Transform panelRoot,vrSlate,vrVideo,vrDot;
    RenderTexture viewFeed;
    Mesh vrQuad;
    Material vrInk,vrScreen,vrAimMark;
    bool vrRecenter=true,vrSeated,vrPanelActive=true,vrInside,vrHaveOrigin,vrHeadLost;
    float vrOffset,vrAnchor,vrDeckYaw,vrMoveYaw;
    Vector3 vrHome,vrLeanOrigin,vrImpact,vrHandPoint,vrOrigin;
    bool vrLoggedTracking;
    Quaternion vrHandRot=Quaternion.identity,vrPanel=Quaternion.identity,vrWorld=Quaternion.identity;
    Vector2 vrPointer=new Vector2(-1000,-1000);
    bool VrFoot=>vr&&active&&Seat==null;
    bool VrWalk=>VrFoot&&!third&&!GlassView;
    bool VrCabin=>vr&&active&&Seat!=null&&cockpit&&!MountZoom&&!InLink&&!aiming;
    bool VrNative=>VrWalk||VrCabin;
    bool VrPointing=>VrFoot&&tracking.right;
    static float LevelAngle(Quaternion q)=>Heading(q*Vector3.forward);
    static Transform VrSurface(string label,Mesh mesh,Material material,Transform parent){
        var go=Node(label);go.layer=VrLayer;
        go.transform.SetParent(parent,false);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        var screen=go.AddComponent<MeshRenderer>();
        screen.sharedMaterial=material;screen.receiveShadows=false;
        screen.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        screen.lightProbeUsage=UnityEngine.Rendering.LightProbeUsage.Off;
        screen.reflectionProbeUsage=UnityEngine.Rendering.ReflectionProbeUsage.Off;
        screen.allowOcclusionWhenDynamic=false;
        return go.transform;
    }
    void BeginPico(){
        tracking.gaze=tracking.point=Quaternion.identity;
#if !UNITY_ANDROID || UNITY_EDITOR
        tracking.head=tracking.right=tracking.left=true;tracking.hand=V(.22f,-.18f,.42f);
#endif
        Shader.EnableKeyword("STORM_XR");
        cam.tag="Untagged";
        cam.stereoTargetEye=StereoTargetEyeMask.None;
        cam.cullingMask&=~(1<<VrLayer);
        cam.aspect=VrAspect;cam.depth=-5;lens.enabled=false;
        cam.allowMSAA=false;
        visorCam=Node("PICO   /   双眼").AddComponent<Camera>();
        visorCam.tag="MainCamera";
        visorCam.nearClipPlane=.042f;visorCam.farClipPlane=cam.farClipPlane;
        visorCam.stereoTargetEye=StereoTargetEyeMask.Both;visorCam.allowHDR=false;
        visorCam.fieldOfView=65;visorCam.allowMSAA=true;
        visorCam.backgroundColor=C(0x061018);
        viewFeed=new RenderTexture(1536,864,24,RenderTextureFormat.ARGB32){
            name="67  /  Monitor",antiAliasing=1,filterMode=FilterMode.Bilinear,
            wrapMode=TextureWrapMode.Clamp,useMipMap=false
        };
        viewFeed.Create();cam.targetTexture=viewFeed;cam.aspect=VrAspect;cam.enabled=false;
        panelRoot=Node("67  /  视野").transform;
        vrQuad=new Mesh{name="Vision pane"};
        vrQuad.vertices=new[]{V(-.5f,-.5f,0),V(-.5f,.5f,0),V(.5f,.5f,0),V(.5f,-.5f,0)};
        vrQuad.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
        vrQuad.triangles=new[]{0,1,2,0,2,3};
        vrScreen=new Material(Mat("PicoPanel")){mainTexture=viewFeed,renderQueue=3000};
        vrInk=new Material(Mat("PicoSlate")){renderQueue=3990};
        vrAimMark=new Material(Mat("PicoMark")){renderQueue=4000};
        vrVideo=VrSurface("影像",vrQuad,vrScreen,panelRoot);
        vrSlate=VrSurface("面板",ui.PanelMesh,vrInk,panelRoot);
        vrDot=VrSurface("着弹点",vrQuad,vrAimMark,null);
        vrDot.gameObject.SetActive(false);
#if STORM_PCVR
        if(pcLinked){
            UnityEngine.XR.XRDevice.DisableAutoXRCameraTracking(visorCam,true);
            PicoScale();
        }
#elif UNITY_ANDROID && !UNITY_EDITOR
        UnityEngine.XR.XRDevice.DisableAutoXRCameraTracking(visorCam,true);
        PicoScale();
        Screen.sleepTimeout=SleepTimeout.NeverSleep;
        Debug.Log("S67_PICO_OPENXR active="+UnityEngine.XR.XRSettings.isDeviceActive+" eyes="+UnityEngine.XR.XRSettings.eyeTextureWidth+"x"+UnityEngine.XR.XRSettings.eyeTextureHeight+" mode="+UnityEngine.XR.XRSettings.stereoRenderingMode);
#endif
        Application.onBeforeRender+=BeforePico;
    }
    void PicoScale(){
        if(!visorCam)return;
#if STORM_PCVR
        if(pcLinked)UnityEngine.XR.XRSettings.eyeTextureResolutionScale=detail==0?.8f:detail==1?1f:1.12f;
#elif UNITY_ANDROID && !UNITY_EDITOR
        UnityEngine.XR.XRSettings.eyeTextureResolutionScale=detail==0?.76f:detail==1?.84f:.93f;
#endif
        vrPressure=0;vrSampleSeconds=0;vrSamples=0;vrRelief=0;
    }
    float vrSampleSeconds;
    int vrSamples,vrPressure,vrRelief;
    void PicoBudget(float delta){
        if(!VrNative||delta<=0||delta>.12f)return;
        vrSampleSeconds+=delta;vrSamples++;
        if(vrSampleSeconds<1.25f)return;
        float average=vrSampleSeconds/vrSamples;
        int old=vrPressure;
        if(average>.0176f){vrPressure=Min(2,vrPressure+1);vrRelief=0;}
        else if(average<.0151f&&++vrRelief>=4){vrRelief=0;vrPressure=Max(0,vrPressure-1);}
        else if(average>=.0151f)vrRelief=0;
        if(old!=vrPressure)nextView=0;
        vrSampleSeconds=0;vrSamples=0;
    }
    void EndPico(){
        Shader.DisableKeyword("STORM_XR");
        Application.onBeforeRender-=BeforePico;
        if(cam)cam.targetTexture=null;
        if(viewFeed){viewFeed.Release();Destroy(viewFeed);}
        if(vrQuad)Destroy(vrQuad);
        if(vrScreen)Destroy(vrScreen);
        if(vrInk)Destroy(vrInk);
        if(vrAimMark)Destroy(vrAimMark);
        ui?.Release();
    }
    void CalibratePico(){
        vrAnchor=LevelAngle(tracking.gaze);
        vrHome=vrLeanOrigin=tracking.eyes;vrHaveOrigin=true;
        vrOffset=yaw-vrAnchor;
        vrPanel=Y(vrAnchor);
        vrDeckYaw=vrAnchor;
        vrRecenter=false;
        vrPointer=new Vector2(-1000,-1000);
    }
    void UpdateTracking(){
        if(!tracking.head||!picoFocus){
            if(!vrHeadLost&&ready&&simulating)Pause();
            vrInside=false;vrPointer=new Vector2(-1000,-1000);
            vrHeadLost=true;return;
        }
        if(!vrLoggedTracking&&tracking.left&&tracking.right){
            vrLoggedTracking=true;
            Debug.Log("S67_PICO_TRACKED head+left+right");
        }
        if(vrRecenter||!vrHaveOrigin||vrHeadLost)CalibratePico();
        vrHeadLost=false;
        vrInside=false;
        if(VrMenu&&tracking.right){
            var inverse=Quaternion.Inverse(vrPanel);
            var ray=new Ray(inverse*(tracking.hand-vrHome),inverse*(tracking.point*Vector3.forward));
            Vector2 spot=VrIntersection(ray);
            vrInside=spot.x>=0&&spot.x<=VrW&&spot.y>=0&&spot.y<=VrH;
            if(vrInside){
                float lag=1-Exp(-Time.unscaledDeltaTime*52);
                vrPointer=Vector2.Distance(vrPointer,spot)>105?spot:Vector2.Lerp(vrPointer,spot,lag);
                if(VrDown(FireKey))Haptic(.12f,.022f);
            }
        }
        if(!vrInside)vrPointer=new Vector2(-1000,-1000);
    }
    static Vector2 VrIntersection(Ray ray){
        if(ray.direction.z<=.002f||ray.origin.z>=PanelDistance)return new Vector2(-1000,-1000);
        Vector3 hit=ray.GetPoint((PanelDistance-ray.origin.z)/ray.direction.z);
        return new Vector2(VrW*(.5f+.5f*hit.x/HalfPanel),VrH*.5f-VrW*.5f*hit.y/HalfPanel);
    }
    void PicoFacing(){
        if(!VrFoot||!tracking.head)return;
        if(!VrShift){
            float turn=VrDown(TurnLeft)?-30:VrDown(TurnRight)?30:0;
            if(turn!=0){
                // Rotate around the user's eyes, even when leaning sideways.
                var lean=Vector3.ClampMagnitude(tracking.eyes-vrLeanOrigin,.55f);
                vrLeanOrigin=tracking.eyes-Y(-turn)*lean;
                vrOffset+=turn;
            }
        }
        vrMoveYaw=vrOffset+LevelAngle(tracking.gaze);
        yaw=vrMoveYaw;pitch=-Asin(Clamp((tracking.gaze*Vector3.forward).y,-1,1))*Rad2Deg;
        PicoAim();
    }
    Vector3 VrLook=Vector3.forward;
    void PicoAim(){
        var q=Y(vrOffset);
        Vector3 eye=player.Eye;
        var head=Chase(eye,eye+q*Vector3.ClampMagnitude(tracking.eyes-vrLeanOrigin,.55f));
        vrHandRot=q*(tracking.right?tracking.point:tracking.gaze);
        var vector=vrHandRot*Vector3.forward;
        vrHandPoint=tracking.right?Chase(head,head+q*Vector3.ClampMagnitude(tracking.hand-tracking.eyes,1.04f)):head;
        Vector3 start=tracking.right?vrHandPoint:head;
        var ray=new Ray(start,vector);
        Vector3 point=Physics.Raycast(ray,out var hit,350,Scenery|Versus(side),QueryTriggerInteraction.Ignore)?hit.point:ray.GetPoint(350);
        // Keep the same launch origin and cover rules as NPCs and the desktop game.
        Vector3 delta=point-eye;
        VrLook=Vector3.Dot(delta,vector)>.08f?delta.normalized:vector;
        if(Physics.Raycast(eye,VrLook,out var obstacle,delta.magnitude+.03f,Scenery|Versus(side),QueryTriggerInteraction.Ignore))
            point=obstacle.point;
        vrImpact=point;
    }
    void PicoHand(float cycling,float start,float kick){
        if(!VrWalk||!tracking.right||Reviewing||throwEnd>Time.time||knifeEnd>Time.time||useEnd>Time.time)return;
        var pose=vrHandRot*Quaternion.Euler(36*start-17*cycling-3*kick,-14*cycling,-35*cycling);
        var offset=V(-.022f,.076f-.14f*cycling-.26f*start,.058f-.04f*kick);
        hand.SetPositionAndRotation(vrHandPoint+pose*offset,pose);
    }
    void PicoCamera(ref Vector3 p,ref Quaternion rot,ref float fov){
        if(VrFoot){
            PicoAim();
            if(GlassView||third){
                rot=Quaternion.LookRotation(player.Eye+VrLook*Max(8,Vector3.Distance(player.Eye,vrImpact))-p);
                if(GlassView)p=player.Eye;
            }else{
                p=Chase(player.Eye,player.Eye+Y(vrOffset)*Vector3.ClampMagnitude(tracking.eyes-vrLeanOrigin,.55f));
                rot=Y(vrOffset)*tracking.gaze;fov=VisorFov;
            }
        }else if(VrCabin)fov=VisorFov;
    }

    void BeforePico(){
        if(!vr||!visorCam||transition)return;
        var latest=tracking;
#if STORM_PCVR
        if(pcLinked&&picoFocus&&!ReadHead(ref latest))latest=tracking;
#elif UNITY_ANDROID && !UNITY_EDITOR
        if(!ReadHead(ref latest))latest=tracking;
#endif
        Vector3 relative=latest.eyes-vrHome;
        if(vrPanelActive)visorCam.transform.SetPositionAndRotation(relative,latest.gaze);
        else if(vrSeated){
            visorCam.transform.SetPositionAndRotation(vrOrigin+vrWorld*Vector3.ClampMagnitude(relative,.32f),vrWorld*latest.gaze);
        }else{
            // Only the small late pose delta is applied after the collision-checked Update pose.
            Vector3 late=Vector3.ClampMagnitude(latest.eyes-tracking.eyes,.04f);
            visorCam.transform.SetPositionAndRotation(vrOrigin+vrWorld*late,vrWorld*latest.gaze);
        }
#if STORM_PCVR
        if(pcSim)DesktopEyes();
#endif
    }
    void PicoPresent(){
        bool pane=!VrNative;
        if(!exam)PicoBudget(Time.unscaledDeltaTime);
        if(pane&&!vrPanelActive||VrCabin&&!vrSeated){
            vrDeckYaw=LevelAngle(tracking.gaze);
            vrPanel=Y(vrDeckYaw);vrPointer=new Vector2(-1000,-1000);
        }
        vrPanelActive=pane;vrSeated=VrCabin;
        if(pane){
            // Compose once, before either eye. The eye pass can also be reprojected
            // without replaying camera effects or drawing the battlefield twice.
            if(!viewFeed.IsCreated())viewFeed.Create();
            cam.Render();
            vrScreen.SetTexture("_MainTex",viewFeed);
        }
        visorCam.cullingMask=pane?1<<VrLayer:cam.cullingMask|(1<<VrLayer);
        visorCam.clearFlags=pane?CameraClearFlags.SolidColor:cam.clearFlags;
        vrVideo.gameObject.SetActive(pane);
        float halfWidth;
        if(pane){
            halfWidth=HalfPanel;
            panelRoot.SetPositionAndRotation(vrPanel*V(0,0,PanelDistance),vrPanel);
            vrVideo.localScale=V(2*halfWidth,2*halfWidth/VrAspect,1);
        }else{
            vrOrigin=cam.transform.position;
            vrWorld=vrSeated?cam.transform.rotation*Y(-vrDeckYaw):Y(vrOffset);
            const float depth=3.2f;
            halfWidth=depth*VrAspect*Tan(cam.fieldOfView*Deg2Rad*.5f);
            panelRoot.SetPositionAndRotation(vrOrigin+cam.transform.forward*depth,cam.transform.rotation);
        }
        vrSlate.localScale=V(2*halfWidth,2*halfWidth/VrAspect,1);
        ui.BindPanel(vrInk);
        bool visible=VrWalk&&tracking.right&&!hideHud&&!player.swimming&&!player.glide&&player.cable==null&&!Reviewing&&!VrShift;
        vrDot.gameObject.SetActive(visible);
        if(visible){
            Vector3 diff=vrImpact-vrOrigin;
            float dist=Clamp(diff.magnitude,.55f,122);
            vrDot.SetPositionAndRotation(vrOrigin+diff.normalized*dist,cam.transform.rotation);
            vrDot.localScale=Vector3.one*dist*.012f;
            vrAimMark.SetColor("_Color",C(Time.time<killMarker?coral:Time.time<hitMarker?white:gold));
        }
        BeforePico();
    }
    void PicoOverlay(){
        if(!ready)return;
#if STORM_PCVR
        if(pcSim)DesktopHints();
#endif
        if((!tracking.head||!tracking.right||!tracking.left)&&page!=Page.Down){
            Box(px-248,H-100,496,44,ink,.96f);
            string waiting=!tracking.head?"等待头显定位    /    请戴好头显并检查追踪区域":
                !tracking.right?"等待右手柄    /    按一下手柄按钮唤醒":"等待左手柄    /    按一下手柄按钮唤醒";
            Bold(waiting,px,H-78,18,gold,1);
        }else if(VrShift&&active&&!VrHeld(RunKey)){
            Box(px-335,H-170,670,116,ink,.99f);
            Box(px-335,H-170,4,116,teal);
            Bold(Seat==null?"A   主武器       B   副武器       X   装备一       Y   装备二":
                Seat.Wing?"A   机炮       B   制导导弹       X   航弹":"A   武器一       B   武器二",px,H-143,21,teal,1);
            Bold("右扳机   标记      左扳机   地图      右握把   视角      按右摇杆   检视",px,H-106,17,paper,1);
            Bold(walking?"右摇杆    左右切换位置       上下切换兵种":"右摇杆    ← 暂停         ↑ 支援         ↓ 卧倒          按左摇杆   战绩",px,H-76,16,muted,1);
        }
        if(VrMenu&&vrInside){
            Ring(vrPointer.x,vrPointer.y,10,3,ink);
            Ring(vrPointer.x,vrPointer.y,8,2.8f,VrHeld(FireKey)?teal:white);
            Box(vrPointer.x-2,vrPointer.y-2,4,4,gold);
        }
    }
}
