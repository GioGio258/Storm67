using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    const float BladeInspection67=261f/60f;
    float InspectSpan67=>player.Spell==Knife&&blade67!=null?BladeInspection67:2.74f;
    float InspectionAge67=>InspectSpan67-(examineEnd-Time.time);
    BladeLibrary67 blade67;
    BladeGrip67 bladeLeft67,bladeRight67;
    Transform bladeArms67;
    AudioSource bladeVoice67;
    bool bladeReview67,alternateCut67;
    int turnCue67;
    float cancelCut67;
    Vector3 lastBlade67;
    Quaternion lastTurn67;
    readonly Vector3[] bladePose67=new Vector3[BladeLibrary67.Landmarks],cancelPose67=new Vector3[BladeLibrary67.Landmarks];

    void HideBlade67(){
        if(bladeArms67&&bladeArms67.gameObject.activeSelf)bladeArms67.gameObject.SetActive(false);
        if(bladeVoice67&&bladeVoice67.isPlaying)bladeVoice67.Stop();
        bladeReview67=false;turnCue67=0;cancelCut67=0;
    }
    void ReleaseBladeRig67(){
        HideBlade67();
        if(bladeArms67)Destroy(bladeArms67.gameObject);
        bladeArms67=null;bladeLeft67=bladeRight67=null;
    }
    void BuildBladeRig67(){
        var names=new Dictionary<string,Transform>();
        var rest=new Dictionary<string,(Vector3 p,Quaternion q)>();
        bladeArms67=ArmLibrary67.Node("Karambit · Hands",cam.transform);
        bladeArms67.gameObject.layer=PersonalLayer;
        Characters.Model("Arms"+Characters.actor,bladeArms67,names,true,true,rest);
        var props=new MaterialPropertyBlock();props.SetFloat("_View",3);
        foreach(var renderer in bladeArms67.GetComponentsInChildren<Renderer>())renderer.SetPropertyBlock(props);
        bladeLeft67=new BladeGrip67(0,names,rest);
        bladeRight67=new BladeGrip67(22,names,rest);
    }
    void BladeSound67(string key){
        if(!fx.TryGetValue(key,out var clip)){Sound("equip",.33f);return;}
        if(!bladeVoice67){
            bladeVoice67=gameObject.AddComponent<AudioSource>();
            bladeVoice67.playOnAwake=false;bladeVoice67.spatialBlend=0;
        }
        if(filmCursor>=0)RecordSound(key,.56f);
        bladeVoice67.clip=clip;bladeVoice67.volume=.56f;bladeVoice67.Play();
    }
    float BladeFrame67(){
        if(Reviewing)return Clamp(14+InspectionAge67*60,14,274);
        if(knifeEnd<=Time.time)return 1;
        // Give the contact portion of both attacks more frames than recovery,
        // without changing hit timing or the interval between consecutive cuts.
        float t=Clamp01(1-(knifeEnd-Time.time)/.401f);
        float swing=t<.52f?t*(.36f/.52f):.36f+(t-.52f)*(.64f/.48f);
        return alternateCut67?366+87*swing:275+90*swing;
    }
    void FingerView67(){
        ShowToolSkin(false);
        if(!bladeArms67)BuildBladeRig67();
        if(!bladeArms67.gameObject.activeSelf)bladeArms67.gameObject.SetActive(true);
    }
    void PoseBlade67(float dt,float amount){
        if(Characters!=null&&heroIndex>=0)FingerView67();
        bool cutting=knifeEnd>Time.time;
        float frame=BladeFrame67();
        if(Reviewing){
            if(!bladeReview67){turnCue67=0;cancelCut67=0;}
            int cue=frame>=130?2:frame>=81?1:0;
            if(cue>turnCue67){
                turnCue67=cue;
                BladeSound67(cue==1?"bladeTurn":"bladeReturn");
            }
        }else if(bladeReview67){
            if(bladeVoice67)bladeVoice67.Stop();
            // Preserve the last actual pose for an early I toggle. Normal
            // completion already ends in the idle pose and needs no snap.
            cancelCut67=Time.time+.17f;
            System.Array.Copy(bladePose67,cancelPose67,bladePose67.Length);
            lastBlade67=hand.localPosition;lastTurn67=hand.localRotation;
        }
        bladeReview67=Reviewing;
        if(cutting)cancelCut67=0;
        blade67.Sample(frame,out var pos,out var q,bladePose67);
        float inspect=Reviewing?InspectPulse():0;
        float raise=SmoothStep(1,0,Clamp01((Time.time-equipTime)/.214f));
        float damp=1-Exp(-dt*13);
        leanLead=Lerp(leanLead,Clamp(DeltaAngle(previousYaw,yaw)/Max(.001f,dt)*-.012f,-4,4),damp);
        leanLift=Lerp(leanLift,Clamp(DeltaAngle(previousPitch,pitch)/Max(.001f,dt)*.014f,-3,3),damp);
        previousYaw=yaw;previousPitch=pitch;
        sprintBlend=MoveTowards(sprintBlend,player.sprinting?1:0,dt*6.5f);
        float stride=Sin(moveBob*.5f)*amount;
        float lean=1-.86f*inspect;
        float lift=Cos(moveBob)*amount*.009f+Sin(Time.time*1.86f)*.0021f;
        var movement=V(.016f*stride+.0023f*leanLead,lift-.002f*leanLift-Clamp(player.vy*.0017f,-.021f,.021f),.008f*stride)*lean;
        movement+=V(-.012f,-.027f,-.012f)*sprintBlend+Up(.037f*inspect-.218f*raise);
        var tilt=Quaternion.Euler(leanLift*lean+raise*19,leanLead*lean-9*sprintBlend,2.4f*stride*lean);
        var anchor=V(0,0,.3f);
        var offset=anchor-tilt*anchor+movement;
        pos=offset+tilt*pos;q=tilt*q;
        float fade=SmoothStep(0,1,Clamp01((cancelCut67-Time.time)/.17f));
        if(fade>0){pos=Vector3.Lerp(pos,lastBlade67,fade);q=Quaternion.Slerp(q,lastTurn67,fade);}
        for(int i=0;i<bladePose67.Length;i++){
            var p=offset+tilt*bladePose67[i];
            bladePose67[i]=fade>0?Vector3.Lerp(p,cancelPose67[i],fade):p;
        }
        hand.SetLocalPositionAndRotation(pos,q);
        bladeLeft67?.Pose(bladePose67,glove,pos,q);
        bladeRight67?.Pose(bladePose67,hold,pos,q);
    }
}
