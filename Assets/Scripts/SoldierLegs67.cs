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
    void LandLegs67(Unit u,float low){
        bool sliding=u==player&&!vr&&Time.time<u.slideUntil;
        float crouch=Clamp01(low),speed=Clamp(u.speed,0,9);
        float running=SmoothStep(0,1,InverseLerp(3.2f,8.25f,speed));
        float sink=Time.time<u.legLand?Sin(PI*Clamp01((u.legLand-Time.time)/.23f))*.09f:0;
        float slide=sliding?Clamp01((u.slideUntil-Time.time)*16):0;
        u.rig.localRotation=Quaternion.Euler(Lerp(running*8+crouch*12,-12,slide)-4*u.legAir,0,0);
        var hip=(u.thighL.localPosition+u.thighR.localPosition)*.5f;
        u.rig.localPosition=hip-u.rig.localRotation*hip+V(0,-.075f-.067f*running-.31f*crouch-sink-.125f*slide,
            -.05f*crouch-.04f*slide);
        var travel=u.go.transform.InverseTransformDirection(u.legDir);
        var normal=u.legNormal.sqrMagnitude>.01f?u.legNormal:Vector3.up;
        var flatNormal=Vector3.Slerp(normal,Vector3.up,u.legAir);
        var localNormal=u.rig.InverseTransformDirection(flatNormal);
        float half=LegMotion67.StepHalf(running,crouch),share=LegMotion67.Share(running,crouch);
        var facing=u.go.transform.rotation;
        void Shape(Transform thigh,Transform shin,Transform foot,int side,float phase){
            LegMotion67.Foot(phase,half,share,Lerp(.12f,.25f,running)*(1-.37f*crouch),out var stride,out var lift);
            var footRoot=V(side*(.128f+.044f*crouch),Ankle67,.027f)+travel*(stride*u.legAmount);
            var offset=facing*footRoot;
            float support=Clamp(u.legFloor-(normal.x*offset.x+normal.z*offset.z)/Max(.6f,normal.y),-.15f,.21f);
            footRoot.y+=support+lift*u.legAmount;
            footRoot=Vector3.Lerp(footRoot,V(side*.163f,.30f+side*.053f,.10f+side*.092f),u.legAir);
            footRoot=Vector3.Lerp(footRoot,V(side*.19f,Ankle67+support,.37f+side*.12f),slide);
            var world=u.go.transform.TransformPoint(footRoot);
            FootAngles67(thigh,shin,foot,u.rig.InverseTransformPoint(world),localNormal);
        }
        Shape(u.thighL,u.shinL,u.footL,-1,u.legCycle);
        Shape(u.thighR,u.shinR,u.footR,1,u.legCycle+.5f);
    }
    void LegContact67(Unit u,bool grounded,float dt){
        if(!vr&&grounded&&Time.time>=u.legProbe){
            u.legProbe=Time.time+.085f+(u.id%5)*.007f;
            if(TraceGround(u.Pos,out var feet,.23f,.31f)&&feet.normal.y>=.65f){
                u.legNormal=feet.normal;
                u.legFloor=Clamp(feet.point.y-u.Pos.y,-.12f,.16f);
            }else{u.legFloor=0;u.legNormal=Vector3.up;}
        }
        if(grounded&&!u.legGround&&u.legAir>.53f){u.legLand=Time.time+.23f;u.legProbe=0;}
        u.legGround=grounded;
        float speed=Clamp(u.speed,0,9),run=SmoothStep(0,1,InverseLerp(3.2f,8.25f,speed));
        bool sliding=u==player&&Time.time<u.slideUntil;
        u.legAir=LegMotion67.Damp(u.legAir,grounded?0:1,dt,grounded?16:9);
        var dir=Flat(u.v);
        u.legDir=Vector3.Lerp(u.legDir,dir.sqrMagnitude>.001f?dir.normalized:Vector3.zero,1-Exp(-dt*15));
        u.legAmount=LegMotion67.Damp(u.legAmount,Clamp01(speed/.95f),dt,17);
        if(grounded&&!sliding)u.legCycle=LegMotion67.Cycle(u.legCycle,dt,LegMotion67.VisualSpeed(speed),
            LegMotion67.StepHalf(run,u.low),LegMotion67.Share(run,u.low));
    }
}
