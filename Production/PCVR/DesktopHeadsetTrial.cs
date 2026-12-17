#if STORM_XR_CHECK && STORM_PCVR
using System;
using System.Collections;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.XR.OpenXR;
using CA=UnityEngine.XR.OpenXR.Features.ConformanceAutomation.ConformanceAutomationFeature;
using static UnityEngine.Mathf;
using static Clay;

// This class is excluded from the distributable. The development player uses
// Unity's private OpenXR mock runtime with XR_EXT_conformance_automation.
public partial class Frontline {
    const string PadLeft="/user/hand/left",PadRight="/user/hand/right";
    const string TouchProfile="/interaction_profiles/oculus/touch_controller";
    [DllImport("mock_api",EntryPoint="MockRuntime_TransitionToState")]
    [return:MarshalAs(UnmanagedType.I1)]
    static extern bool MockSessionState(int to,[MarshalAs(UnmanagedType.I1)] bool force);

    [DllImport("mock_api",EntryPoint="MockRuntime_SetReferenceSpace")]
    static extern void MockReference(int referenceSpace,Vector3 at,Quaternion pose,ulong flags);
    [DllImport("mock_api",EntryPoint="MockRuntime_SetView")]
    static extern void MockEye(int configuration,int index,Vector3 at,Quaternion pose,Vector4 angles);
    [DllImport("mock_api",EntryPoint="MockRuntime_GetEndFrameStats")]
    static extern void MockLayers(out int primary,out int secondary);
    static void SetHead(Vector3 at,Quaternion pose){
        // VIEW space with all four location flags, two PRIMARY_STEREO views.
        MockReference(1,at,pose,15);
        var fov=new Vector4(-.8f,.8f,.85f,-.85f);
        for(int eye=0;eye<2;eye++)
            MockEye(2,eye,at+pose*V(eye==0?-.032f:.032f,0,0),pose,fov);
    }
    IEnumerator ReadHeadsetFrame(XRDisplaySubsystem display,string key){
        yield return new WaitForEndOfFrame();
        MockLayers(out int primary,out int secondary);
        Check(primary>0,"OpenXR primary layer submitted "+key+" layers="+primary);
        display.GetRenderPass(0,out var pass);
        pass.GetRenderParameter(visorCam,0,out var left);
        pass.GetRenderParameter(visorCam,1,out var right);
        var eyeGap=Vector3.Distance(left.view.inverse.GetColumn(3),right.view.inverse.GetColumn(3));
        Check(Abs(eyeGap-.064f)<.002f,"OpenXR eye pose "+key+" gap="+eyeGap);
        var layers=display.GetRenderTextureForRenderPass(0);
        if(!layers){Check(false,"OpenXR texture available");yield break;}
        int w=layers.width,h=layers.height;
        Debug.Log($"S67_PC_TEXTURE {key} {w}x{h} depth={layers.volumeDepth} format={layers.graphicsFormat} samples={layers.antiAliasing}");
        Check(layers.volumeDepth==2&&w>800&&h>800,"OpenXR texture array "+key);
        if(layers.volumeDepth!=2)yield break;
        // With no visible window the built-in renderer skips automatic camera
        // draws. Render each view using the live OpenXR render parameters.
        // This is a GPU image check, not a read of a headset compositor.
        var image=new Texture2D(2*w,h,TextureFormat.RGB24,false);
        var saved=RenderTexture.active;
        var surface=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
        var cameraObject=new GameObject("Test / OpenXR eye proof");
        var unit=cameraObject.AddComponent<Camera>();
        unit.CopyFrom(visorCam);
        unit.enabled=false;unit.stereoTargetEye=StereoTargetEyeMask.None;
        unit.targetTexture=surface;
        try{
            for(int eye=0;eye<2;eye++){
                var p=eye==0?left:right;
                Matrix4x4 basis=p.view.inverse;
                Vector3 at=basis.GetColumn(3);
                var pose=Quaternion.LookRotation(-basis.GetColumn(2),basis.GetColumn(1));
                Debug.Log($"S67_PC_EYE {eye} view={at} yaw={pose.eulerAngles.y} center={visorCam.transform.position} yaw={visorCam.transform.eulerAngles.y} fov={p.projection.m11}");
                Check(Abs(Vector3.Distance(at,visorCam.transform.position)-.032f)<.007f&&Quaternion.Angle(visorCam.transform.rotation,pose)<1,"OpenXR viewpoint in scene "+key+" eye="+eye);
                unit.transform.SetPositionAndRotation(at,pose);
                unit.worldToCameraMatrix=p.view;unit.projectionMatrix=p.projection;
                unit.cullingMatrix=p.projection*p.view;
                unit.Render();
                RenderTexture.active=surface;
                image.ReadPixels(new Rect(0,0,w,h),eye*w,0,false);
            }
            image.Apply(false);
        }finally{
            unit.targetTexture=null;Destroy(cameraObject);
            RenderTexture.active=saved;RenderTexture.ReleaseTemporary(surface);
        }
        var raw=image.GetPixels32();
        int litLeft=0,litRight=0,disparity=0,bad=0,probes=0;
        for(int i=0;i<w*h;i+=41){
            int j=(i/w)*(2*w)+i%w;
            Color32 a=raw[j],b=raw[j+w];
            if(a.r+a.g+a.b>185)litLeft++;
            if(b.r+b.g+b.b>185)litRight++;
            if(Abs(a.r-b.r)+Abs(a.g-b.g)+Abs(a.b-b.b)>42)disparity++;
            if(a.r>249&&a.g<4&&a.b>249||b.r>249&&b.g<4&&b.b>249)bad++;
            probes++;
        }
        Check(Min(litLeft,litRight)>probes/40&&bad<probes/250,"OpenXR two rendered layers "+key+" lit="+litLeft+"/"+litRight+" err="+bad);
        Check(disparity>probes/300,"OpenXR images differ "+key+" samples="+disparity+"/"+probes);
        if(SaveTestPhoto(key)){
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(CapturePath,key+".png"),image.EncodeToPNG());
        }
        Destroy(image);
    }

    static IEnumerator InputFrames(int n=5){while(n-->0)yield return null;}
    static void PadPose(string path,Vector3 point,Quaternion orientation){
        CA.ConformanceAutomationSetPose(path,path+"/input/grip/pose",point,orientation);
        CA.ConformanceAutomationSetPose(path,path+"/input/aim/pose",point,orientation);
    }
    static IEnumerator PadCommand(string hand,string key){
        CA.ConformanceAutomationSetBool(hand,hand+"/input/"+key+"/click",true);
        yield return InputFrames();
        CA.ConformanceAutomationSetBool(hand,hand+"/input/"+key+"/click",false);
        yield return InputFrames();
    }
    IEnumerator DesktopHeadsetTrial(){
        var display=DesktopManager.activeLoader.GetLoadedSubsystem<XRDisplaySubsystem>();
        yield return InputFrames(8);
        Check(pcLinked&&vr&&!pcSim&&display.running,"OpenXR display running");
        Check(SteamFocus67.Focused,"OpenXR session focused state="+SteamFocus67.State);
        Check(visorCam.stereoEnabled&&XRSettings.eyeTextureWidth>0,"stereo camera bound to OpenXR swapchain");
        SetHead(Vector3.zero,Quaternion.identity);
        var ll=CA.ConformanceAutomationSetActive(TouchProfile,PadLeft,true);
        var rr=CA.ConformanceAutomationSetActive(TouchProfile,PadRight,true);
        Debug.Log("S67_PC_MOCK_INPUT left="+ll+" right="+rr+" extension="+OpenXRRuntime.IsExtensionEnabled("XR_EXT_conformance_automation"));
        var handAt=tracking.eyes+V(.21f,-.2f,.35f);
        PadPose(PadLeft,tracking.eyes+V(-.21f,-.2f,.35f),Quaternion.identity);
        PadPose(PadRight,handAt,Quaternion.identity);
        yield return InputFrames(12);
        int views=0;
        for(int n=0;n<display.GetRenderPassCount();n++){
            display.GetRenderPass(n,out var pass);
            views+=pass.GetRenderParameterCount();
        }
        Debug.Log($"S67_PC_MOCK_DISPLAY views={views} passes={display.GetRenderPassCount()} head={tracking.head} gaze={tracking.gaze} eyes={tracking.eyes} right={tracking.right} left={tracking.left} hand={tracking.hand}");
        Check(views==2,"two OpenXR views");
        Check(tracking.head&&vrHaveOrigin&&visor!=null,"OpenXR HMD tracked via Input System");
        Check(tracking.left&&tracking.right&&vrLoggedTracking,"OpenXR controllers available");
        Check(Vector3.Distance(handAt,tracking.hand)<.025f,"aim pose reaches controller ray");
        if(!tracking.left||!tracking.right||!tracking.head)yield break;
        yield return ReadHeadsetFrame(display,SectorKey+"OpenLobby");
        Vector3 target=vrHome+vrPanel*V((247/VrW-.5f)*HalfPanel*2,(VrH*.5f-543)*HalfPanel*2/VrW,PanelDistance);
        PadPose(PadRight,handAt,Quaternion.LookRotation(target-handAt));
        yield return InputFrames(10);
        while(Time.unscaledTime-lastChange<.22f)yield return null;
        Check(vrInside&&Vector2.Distance(pointer,new Vector2(247,543))<2,"OpenXR aim lands on guide "+pointer);
        CA.ConformanceAutomationSetFloat(PadRight,PadRight+"/input/trigger/value",1);
        yield return InputFrames();
        CA.ConformanceAutomationSetFloat(PadRight,PadRight+"/input/trigger/value",0);
        yield return InputFrames();
        Check(page==Page.Guide,"OpenXR trigger activates guide");
        yield return PadCommand(PadRight,"b");
        Check(page==Page.Lobby,"B returns from guide");
        if(page!=Page.Lobby)yield break;
        yield return PadCommand(PadRight,"a");
        if(page==Page.Deploy)yield return PadCommand(PadRight,"a");
        Check(active&&VrWalk,"A deploys in OpenXR");
        if(!active)yield break;
        QuietTest();
        yield return Dress(0,TestRoad(),TestRoad(12));
        PadPose(PadRight,handAt,Quaternion.Euler(9,-12,1));
        yield return InputFrames();
        Check(visorCam.stereoEnabled&&!vrPanelActive&&Vector3.Angle(LookDirection,visorCam.transform.forward)>6,"tracked aim independent of head");
        var rotation=Quaternion.Euler(-6f,18f,3f);
        var position=V(-.085f,.065f,.042f);
        SetHead(position,rotation);
        yield return InputFrames(10);
        Debug.Log($"S67_PC_MOVED head={tracking.head} eyes={tracking.eyes} gaze={tracking.gaze.eulerAngles} camera={visorCam.transform.eulerAngles}");
        Check(Quaternion.Angle(rotation,tracking.gaze)<1&&Vector3.Distance(position,tracking.eyes)<.01f,"OpenXR HMD six degree pose");
        Check(Quaternion.Angle(visorCam.transform.rotation,vrWorld*rotation)<1,"OpenXR head drives view");
        SetHead(Vector3.zero,Quaternion.identity);
        yield return InputFrames(8);
        yield return ReadHeadsetFrame(display,SectorKey+"OpenEyes");
        var start=player.Pos;
        CA.ConformanceAutomationSetVec2(PadLeft,PadLeft+"/input/thumbstick",new Vector2(0,.92f));
        yield return InputFrames(14);
        CA.ConformanceAutomationSetVec2(PadLeft,PadLeft+"/input/thumbstick",Vector2.zero);
        yield return InputFrames();
        Check(Distance(player.Pos,start)>.35f,"OpenXR left stick moves infantry");
        int fired=shots;
        CA.ConformanceAutomationSetFloat(PadRight,PadRight+"/input/trigger/value",.95f);
        yield return InputFrames(13);
        CA.ConformanceAutomationSetFloat(PadRight,PadRight+"/input/trigger/value",0);
        yield return InputFrames();
        Check(shots>fired,"OpenXR right trigger fires");
        CA.ConformanceAutomationSetFloat(PadLeft,PadLeft+"/input/trigger/value",1);
        yield return InputFrames(12);
        Check(aiming&&vrPanelActive&&GlassView,"left trigger opens sight");
        CA.ConformanceAutomationSetFloat(PadLeft,PadLeft+"/input/trigger/value",0);
        yield return InputFrames(13);
        Check(!vrPanelActive&&!aiming,"sight closes");
        Check(MockSessionState(4,false),"OpenXR dashboard event");
        yield return InputFrames(10);
        Check(!picoWindow&&page==Page.Pause&&Time.timeScale==0,"dashboard pauses play");
        Check(MockSessionState(5,false),"OpenXR dashboard dismissed");
        yield return InputFrames(12);
        Check(picoWindow&&page==Page.Pause,"player chooses when to resume");
        yield return PadCommand(PadRight,"b");
        Check(active&&Time.timeScale==1,"controller resumes after focus loss");
        Debug.Log((errors==0?"S67_PC_MOCK_OK ":"S67_PC_MOCK_FAILED ")+SectorKey+" checks="+checks+" errors="+errors);
    }
}
#endif
