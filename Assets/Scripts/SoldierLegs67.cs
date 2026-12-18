using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    const float Ankle67=.155f, BootPlane67=.163f;
    static readonly Dictionary<string,(Mesh calf,Mesh foot)> gaitMeshes67=new Dictionary<string,(Mesh calf,Mesh foot)>();
    static Transform FootJoint67(string model,Transform shin,int coat){
        string id=model+"."+shin.name+"."+coat;
        var ankle=V(0,Ankle67-shin.localPosition.y,.022f-shin.localPosition.z);
        if(!gaitMeshes67.TryGetValue(id,out var skin)||!skin.foot){
            var j=System.Array.Find(models[model].joints,item=>item.key==shin.name);
            var upper=new Batch();var lower=new Batch();
            foreach(var p in j.blocks){
                // Keep the original geometry and colours on both sides of the ankle cut.
                var pos=p.Pos;var size=p.Size;
                float bottom=pos.y-size.y*.5f,top=pos.y+size.y*.5f;
                void Slice(Batch batch,float lo,float hi,Vector3 offset){
                    if(hi-lo<.0001f)return;
                    batch.Box(V(pos.x,(lo+hi)*.5f,pos.z)-offset,V(size.x,hi-lo,size.z),p.Paint(coat));
                }
                Slice(upper,Max(bottom,BootPlane67),top,j.Offset);
                Slice(lower,bottom,Min(top,BootPlane67),j.Offset+ankle);
            }
            skin=(upper.Bake(),lower.Bake());
            skin.calf.name=id+".calf";skin.foot.name=id+".boot";gaitMeshes67[id]=skin;
        }
        shin.GetComponent<MeshFilter>().sharedMesh=skin.calf;
        var boot=Node(shin.name+" boot",ankle,shin);
        RenderMesh(boot,skin.foot);
        return boot.transform;
    }
    static void FootAngles67(Transform thigh,Transform shin,Transform foot,Vector3 target,Vector3 normal){
        var diff=target-thigh.localPosition;
        var dir=diff.sqrMagnitude>.0001f?diff.normalized:Vector3.down;
        LegMotion67.Joint(shin.localPosition.magnitude,foot.localPosition.magnitude,diff.magnitude,
            out var reach,out var along,out var away);
        var bend=Vector3.ProjectOnPlane(Vector3.forward,dir);
        if(bend.sqrMagnitude<.001f)bend=Vector3.ProjectOnPlane(Vector3.up,dir);
        var knee=dir*along+bend.normalized*away;
        thigh.localRotation=Quaternion.FromToRotation(shin.localPosition,knee);
        var lower=Quaternion.FromToRotation(foot.localPosition,dir*reach-knee);
        shin.localRotation=Quaternion.Inverse(thigh.localRotation)*lower;
        foot.localRotation=Quaternion.Inverse(lower)*Quaternion.FromToRotation(Vector3.up,normal);
    }
    void LandLegs67(Unit u){
        var blend=u.legBlend;
        float crouch=Clamp01(blend.Crouch);
        float run=LegMotion67.Run(blend.Speed);
        float slide=LegMotion67.Soft(blend.Slide),air=LegMotion67.Soft(blend.Air);
        float gait=blend.Travel;
        float sink=.08f*blend.Impact*(1-slide);
        u.rig.localRotation=Quaternion.Euler(Lerp(run*7+crouch*9,-9,slide)-4*air,0,0);
        var hip=(u.thighL.localPosition+u.thighR.localPosition)*.5f;
        u.rig.localPosition=hip-u.rig.localRotation*hip+V(0,-LegMotion67.PelvisDrop(run,crouch,sink,slide,blend.Travel),
            -.048f*crouch-.035f*slide);
        var travel=u.go.transform.InverseTransformDirection(u.legDir);
        var slideDir=u.go.transform.InverseTransformDirection(u.legSlideDir);
        var normal=u.legNormal.sqrMagnitude>.01f?u.legNormal:Vector3.up;
        var localNormal=u.rig.InverseTransformDirection(Vector3.Slerp(normal,Vector3.up,air));
        float half=LegMotion67.StepHalf(run,crouch),share=LegMotion67.Share(run,crouch);
        var facing=u.go.transform.rotation;
        void Shape(Transform thigh,Transform shin,Transform foot,int side,float phase){
            LegMotion67.Foot(phase,half,share,LegMotion67.FootLift(run,crouch),out var stride,out var lift);
            var floor=V(side*(.13f+.028f*crouch),Ankle67,.027f)+travel*(stride*gait);
            var skating=V(side*.173f,Ankle67,0)+slideDir*LegMotion67.SlideReach(side);
            var planted=Vector3.Lerp(floor,skating,slide);
            var offset=facing*planted;
            float support=Clamp(u.legFloor-(normal.x*offset.x+normal.z*offset.z)/Max(.6f,normal.y),-.145f,.18f);
            planted.y+=support+lift*gait*(1-slide);
            // A short, low tuck into the jump instead of both knees snapping high.
            var target=Vector3.Lerp(planted,V(side*.155f,.246f+side*.04f,.092f+side*.064f),air);
            FootAngles67(thigh,shin,foot,u.rig.InverseTransformPoint(u.go.transform.TransformPoint(target)),localNormal);
        }
        Shape(u.thighL,u.shinL,u.footL,-1,u.legCycle);
        Shape(u.thighR,u.shinR,u.footR,1,u.legCycle+.5f);
    }
    void LegContact67(Unit u,bool touching,Vector3 moved,float fall,float dt){
        bool sliding=u==player&&Time.time<u.slideUntil;
        bool rising=fall>.27f&&!u.swimming&&!u.glide;
        float speed=moved.magnitude/Max(dt,.001f);
        bool was=u.legBlend.Grounded;
        u.legBlend.Step(touching,rising,sliding,speed,u.low,fall,dt);
        if(touching&&(!was||Time.time>=u.legProbe)){
            u.legProbe=Time.time+.071f+(u.id%5)*.006f;
            if(TraceGround(u.Pos,out var feet,.23f,.31f)&&feet.normal.y>=.65f){
                u.legNormalAim=feet.normal;
                u.legFloorAim=Clamp(feet.point.y-u.Pos.y,-.12f,.16f);
            }else{u.legFloorAim=0;u.legNormalAim=Vector3.up;}
        }
        float rate=1-Exp(-dt*13);
        u.legNormal=Vector3.Slerp(u.legNormal,u.legNormalAim,rate);
        u.legFloor=Lerp(u.legFloor,u.legFloorAim,rate);
        if(speed>.12f)u.legDir=Vector3.Lerp(u.legDir,moved.normalized,rate);
        if(sliding&&u.slideHeading!=Vector3.zero)u.legSlideDir=u.slideHeading;
        float run=LegMotion67.Run(u.legBlend.Speed);
        if(u.legBlend.Grounded)
            u.legCycle=LegMotion67.Cycle(u.legCycle,dt,LegMotion67.VisualSpeed(u.legBlend.Speed)*(1-u.legBlend.Slide),
                LegMotion67.StepHalf(run,u.legBlend.Crouch),LegMotion67.Share(run,u.legBlend.Crouch));
    }
}
