using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    const float TurnToSource=1f;
    Unit killer;
    int killerLife;
    float fellAt,startFov,focusFov;
    Vector3 fallFrom,fallTo,focusPoint,initialTarget;
    Quaternion startLook,endLook;
    CommandBuffer silhouette;
    readonly List<MeshFilter> flashMeshes=new List<MeshFilter>(56);
    bool KillerPresent=>killer!=null&&killer.lives==killerLife&&
        (killer.Live||killer.down)&&killer.team!=side&&(killer.ride==null||!killer.ride.blocked);
    void StartFocus(Unit by,Strike hit){
        fellAt=Time.time;
        killer=by;
        killerLife=hit.method==null&&by!=null?by.lives:hit.life;
        fallFrom=cam.transform.position;startLook=cam.transform.rotation;startFov=cam.fieldOfView;
        var basePoint=player.Pos+Up(1.19f);
        if(by!=null){
            initialTarget=KillerPresent?by.Aim:hit.origin;
            var facing=Flat(initialTarget-basePoint);
            if(facing.sqrMagnitude<.01f)facing=Flat(cam.transform.forward);
            // A small retreat at the casualty, with no flight through walls.
            fallTo=Chase(basePoint,basePoint-facing.normalized*2.18f+Up(1.32f));
        }else{
            initialTarget=player.Pos+Up(.6f);
            fallTo=Chase(basePoint,basePoint+Y(yaw)*V(1.24f,2.63f,-3.8f));
        }
        focusPoint=initialTarget;
        var axis=initialTarget-fallTo;
        endLook=axis.sqrMagnitude>.01f?Quaternion.LookRotation(axis):startLook;
        focusFov=Framing(axis.magnitude);
        shake=blow=zoom=0;
    }
    float Framing(float distance){
        if(killer==null)return 61;
        var r=killer.ride;
        float width=r==null?3.65f:r.Wing?11:r.Air?9:7;
        return Clamp(2*Rad2Deg*Atan2(width,Max(1,distance)),r==null?5:9,76);
    }
    void FocusFrame(float dt){
        float blend=SmoothStep(0,1,(Time.time-fellAt)/TurnToSource);
        if(KillerPresent){
            // Most of the turn follows a fixed arc. A small correction tracks
            // motion without reversing the turn when a foe crosses 180 degrees.
            focusPoint=Vector3.Lerp(focusPoint,killer.Aim,1-Exp(-22*dt));
            focusFov=Lerp(focusFov,Framing((focusPoint-fallTo).magnitude),1-Exp(-9*dt));
        }
        var p=Vector3.Lerp(fallFrom,fallTo,blend);
        var rot=Quaternion.Slerp(startLook,endLook,blend);
        var to=focusPoint-fallTo;
        if(to.sqrMagnitude>.01f){
            var tracking=Quaternion.LookRotation(to)*Quaternion.Inverse(endLook);
            rot=Quaternion.Slerp(Quaternion.identity,tracking,blend)*rot;
        }
        cam.transform.SetPositionAndRotation(p,rot);
        cam.fieldOfView=Lerp(startFov,focusFov,SmoothStep(0,1,blend));
        inside=Physics.Raycast(p,Vector3.up,6.51f,Scenery);
        shake=blow=zoom=0;
    }
    // Render only this life of the killer and only into the player's view.
    // The scene depth buffer, original materials, team visibility, minimap
    // and the water reflection camera are deliberately left untouched.
    void DrawFocus(){
        if(page!=Page.Down||!KillerPresent||transition){ClearFocusPass();return;}
        if(silhouette==null){
            silhouette=new CommandBuffer{name="67  /  击杀者"};
            cam.AddCommandBuffer(CameraEvent.AfterForwardAlpha,silhouette);
        }
        silhouette.Clear();
        var target=killer.ride!=null?killer.ride.go:killer.rig.gameObject;
        target.GetComponentsInChildren(false,flashMeshes);
        var tint=Mat("Reveal");
        foreach(var mf in flashMeshes){
            if(!mf||!mf.sharedMesh||!mf.gameObject.activeInHierarchy||mf.gameObject.layer==Effect)continue;
            var mesh=mf.sharedMesh;
            for(int j=0;j<mesh.subMeshCount;j++)silhouette.DrawMesh(mesh,mf.transform.localToWorldMatrix,tint,j,0);
        }
    }
    void ClearFocusPass(){
        if(silhouette==null)return;
        if(cam)cam.RemoveCommandBuffer(CameraEvent.AfterForwardAlpha,silhouette);
        silhouette.Release();silhouette=null;flashMeshes.Clear();
    }
    void ResetReport(){
        ClearFocusPass();received.Clear();reportedHull=null;killer=null;
    }
    void KillViewHUD(){
        Gradient(0,H-257,W,257,ink,0,.946f,true);
        if(KillerPresent&&Time.time-fellAt>.5f){
            var point=killer.Aim+Up(killer.ride==null?(killer.down?.54f:killer.prone?.65f:1.17f):killer.ride.height*.57f);
            if(ScreenOf(point,out var at)){
                float x=Clamp(at.x,62,W-62),y=Clamp(at.y-34,146,H-244);
                Box(x-51,y-15,102,30,0x23151C,.92f);
                Box(x-51,y-15,3,30,foeRed);
                Bold(killer.call,x,y,17,0xFF6371,1);
                Tri(x,y+24,6,180,0xFF4453);
            }
        }
        Bold(player.Rescue?"等待救援":"返回部署",px,H-159,32,paper,1);
        float left=Max(0,player.downUntil-Time.time);
        Box(px-158,H-112,316,53,ink,.95f);
        Bold((vr?"A    重新部署     ":"空格    重新部署     ")+left.ToString("F1")+" s",px,H-86,18,gold,1);
        Bar(px-158,H-60,316,3,player.Rescue?teal:gold,left/Max(.01f,player.downUntil-fellAt));
        InjuryPanel();
    }
}
