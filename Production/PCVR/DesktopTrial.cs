#if STORM_PCVR
using System.Collections;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline {
    // Windows may suppress swap-chain presentation for a hidden window.
    // Render each actual camera with its own viewport and check the result.
    Texture2D PcReadCameras(){
        Camera first=pcGate?cam:visorCam;
        bool pair=!pcGate&&otherEye&&otherEye.enabled;
        int count=pair?2:1,w=Screen.width/count,h=Screen.height;
        var captured=new Texture2D(w*count,h,TextureFormat.RGB24,false);
        var oldActive=RenderTexture.active;
        var target=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32);
        try{
            for(int i=0;i<count;i++){
                var unit=i==0?first:otherEye;
                var oldTarget=unit.targetTexture;
                var box=unit.rect;
                float ratio=unit.aspect;
                try{
                    unit.targetTexture=target;
                    unit.rect=new Rect(0,0,1,1);
                    unit.aspect=(float)w/h;
                    unit.Render();
                    RenderTexture.active=target;
                    captured.ReadPixels(new Rect(0,0,w,h),i*w,0,false);
                }finally{
                    unit.targetTexture=oldTarget;unit.rect=box;
                    unit.aspect=ratio;unit.ResetAspect();
                }
            }
            captured.Apply(false);
        }finally{
            RenderTexture.active=oldActive;
            RenderTexture.ReleaseTemporary(target);
        }
        return captured;
    }
    IEnumerator PcPicture(string key){
        yield return null;yield return new WaitForEndOfFrame();
        Texture2D tex=PcReadCameras();
        var pixels=tex.GetPixels32();
        int on=0,errors=0;
        for(int i=0;i<pixels.Length;i+=43){
            var c=pixels[i];
            if(c.r>70||c.g>88||c.b>116)on++;
            if(c.r>248&&c.g<8&&c.b>249)errors++;
        }
        Check(on>300&&errors<20,"PC output "+key+" lit="+on+" shader errors="+errors);
        if(SaveTestPhoto(key))File.WriteAllBytes(Path.Combine(CapturePath,key+".png"),tex.EncodeToPNG());
        Destroy(tex);
    }
    IEnumerator PcKeys(int keys,int frames=1){
        rehearsal.keys=keys;
        for(int i=0;i<frames;i++)yield return null;
        rehearsal.keys=0;yield return null;
    }
    void PcHover(float x,float y){
        var at=V((x/VrW-.5f)*HalfPanel*2,(VrH*.5f-y)*HalfPanel*2/VrW,PanelDistance);
        rehearsal.screen=visorCam.WorldToScreenPoint(vrPanel*at);
    }
    IEnumerator DesktopTrial(){
#if STORM_XR_CHECK
        if(pcLinked){yield return DesktopHeadsetTrial();yield break;}
#endif
        if(!pcSim){Check(false,"desktop simulation missing");yield break;}
        string id=SectorKey+"Pc";
        Check(vr&&ready&&page==Page.Lobby&&otherEye&&!otherEye.enabled,"standalone simulator ready");
        PcHover(247,543);
        while(Time.unscaledTime-lastChange<.2f)yield return null;
        yield return null;yield return null;
        Check(Vector2.Distance(vrPointer,new Vector2(247,543))<1.6f,"desktop ray to menu "+vrPointer);
        yield return PcPicture(id+"Lobby");
        yield return PcKeys(FireKey);
        Check(page==Page.Guide,"virtual mouse selects guide");
        yield return PcKeys(BKey);
        Check(page==Page.Lobby,"back from controller guide");
        PcHover(188,428);
        while(Time.unscaledTime-lastChange<.23f)yield return null;
        yield return PcKeys(FireKey);
        Check(page==Page.Setup,"opening match setup via desktop");
        if(page!=Page.Setup)yield break;
        yield return PcKeys(AKey);
        Check(page==Page.Deploy,"match to deployment");
        yield return PcPicture(id+"Deploy");
        yield return PcKeys(AKey);
        Check(active&&VrNative,"spawn in simulated VR");
        if(!active)yield break;
        QuietTest();
        yield return Dress(0,TestRoad(),TestRoad(15));
        while(Time.unscaledTime<pcCancelMotion+.15f)yield return null;
        rehearsal.keys=ShiftKey|TurnDown;yield return null;
        Check(VrHeld(TurnDown)&&VrShift,"desktop prone shortcut");
        rehearsal.keys=0;yield return null;
        rehearsal.keys=ShiftKey|TurnDown;yield return null;
        rehearsal.keys=0;yield return null;
        var facing=tracking.gaze;
        var starting=player.Pos;
        rehearsal.move=Vector2.up;yield return new WaitForSeconds(.23f);
        rehearsal.move=default;
        Check(Distance(player.Pos,starting)>.45f,"virtual movement");
        rehearsal.mouse=new Vector2(1.65f,.03f);yield return null;yield return null;
        rehearsal.mouse=default;
        Check(Quaternion.Angle(facing,tracking.gaze)>4,"mouse steers simulated HMD");
        var handAim=tracking.point;
        rehearsal.independent=true;rehearsal.mouse=V(-4.1f,.24f,0);
        yield return null;yield return null;
        Check(Quaternion.Angle(tracking.gaze,handAim)>10&&Quaternion.Angle(handAim,tracking.point)<1,"simulated free look preserves aim");
        rehearsal.independent=false;rehearsal.mouse=default;yield return new WaitForSeconds(.27f);
        rehearsal.dual=true;yield return null;rehearsal.dual=false;yield return null;
        float baseline=Vector3.Distance(otherEye.transform.position,visorCam.transform.position);
        Check(otherEye.enabled&&Abs(baseline-.064f)<.0005f&&otherEye.rect.x==.5f&&visorCam.rect.width==.5f,"simulated stereo baseline "+baseline);
        yield return PcPicture(id+"Pair");
        int fired=shots;
        yield return PcKeys(FireKey,9);
        Check(shots>fired,"desktop firing");
        rehearsal.keys=SightKey;yield return new WaitForSeconds(.26f);
        Check(vrPanelActive&&aiming&&!otherEye.enabled,"sight returns to stable screen");
        yield return PcPicture(id+"Optic");
        rehearsal.keys=0;yield return new WaitForSeconds(.27f);
        Check(otherEye.enabled&&active,"stereo after sight");
        rehearsal.dual=true;yield return null;rehearsal.dual=false;yield return null;
        Check(!otherEye.enabled&&visorCam.rect.width==1,"single preview restored");
        yield return PcPicture(id+"Play");
        yield return PcKeys(MenuKey);
        Check(page==Page.Pause&&Time.timeScale==0,"desktop pause");
        yield return PcKeys(MenuKey);
        Check(active&&Time.timeScale==1,"desktop resume");
        Debug.Log("S67_PC_SIMULATION "+SectorKey+" checks="+checks+" errors="+errors);
    }
}
#endif
