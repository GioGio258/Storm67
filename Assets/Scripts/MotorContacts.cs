using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Vehicle motion is kinematic. Keep a set of solid boxes on the authored
    // pivots and solve contacts after all motors have advanced for this frame.
    // Chassis, wings and decks share the same colliders as the infantry layer.
    int trafficHits,runOvers;
    void FitHull(Rig r){
        var list=new List<BoxCollider>(6);
        void Hull(float x,float y,float z,float w,float h,float d){
            var c=Solid(r.go,V(x,y,z),V(w,h,d));
            list.Add(c);motors.Add(c,r);
        }
        if(r.Wing){
            Hull(0,1.22f,-1,2.57f,1.53f,8.89f);
            Hull(0,1.37f,3.97f,1.05f,1.03f,3.17f);
            Hull(0,1.26f,-1.4f,6.41f,.56f,3.48f);
            Hull(0,1.17f,-2.19f,10.97f,.33f,1.62f);
            Hull(0,1.36f,-4.63f,6.13f,.37f,1.82f);
            for(int s=-1;s<=1;s+=2)Hull(s*1.41f,2.37f,-4.39f,.44f,1.98f,1.46f);
        }else if(r.Rotor){
            Hull(0,1.57f,.71f,2.86f,2.61f,5.72f);
            Hull(0,1.03f,.49f,r.width,.68f,1.63f);
            Hull(0,1.99f,-4.1f,1.12f,1.23f,4.38f);
            Hull(0,3.16f,-6.87f,.71f,2.27f,1.48f);
        }else if(r.Boat){
            Hull(0,.354f,-.594f,r.width,1.16f,6.58f);
            Hull(0,.592f,2.939f,1.963f,1.036f,1.478f);
            Hull(0,.806f,3.733f,.801f,.641f,.613f);
            Hull(0,1.573f,-.28f,2.042f,1.422f,2.164f);
            Hull(0,1.277f,2.312f,1.138f,.932f,1.121f);
            Hull(0,1.38f,-2.241f,1.076f,1.163f,1.017f);
        }else if(r.Bike){
            Hull(0,.55f,0,.88f,1.04f,2.34f);
        }else if(r.Heavy){
            Hull(0,.95f,0,r.width,1.813f,r.length);
            Hull(0,2.085f,-.023f,2.642f,.852f,2.795f);
        }else{
            Hull(0,.983f,-.04f,r.width,1.871f,r.length);
            Hull(0,2.145f,-.254f,1.04f,.667f,1.102f);
        }
        r.hull=list[0];r.bodies=list.ToArray();
        ResetImpact(r);
    }
    static void ResetImpact(Rig r){
        r.shove=r.actual=Vector3.zero;
        r.kick=r.impactAt=0;r.motionStart=r.pos;r.motionRotation=Y(r.yaw);
    }
    static float Mass(Rig r)=>r.Bike?.62f:r.Heavy?3.95f:r.Land?1.87f:r.Boat?1.56f:r.Rotor?1.43f:1.17f;
    static float InverseMass(Rig r)=>(r.Empty?1.41f:1)/Mass(r);
    static bool SolidRig(Rig r)=>!r.blocked&&!r.Parked&&r.go.activeInHierarchy;
    static void SetPose(Rig r)=>r.go.transform.SetPositionAndRotation(r.pos,Quaternion.Euler(r.bank,r.yaw,r.roll));
    // A lateral impulse is also constrained by walls and the existing depth
    // and navigation rules. Return the amount actually travelled along the normal.
    float ShiftHull(Rig r,Vector3 offset){
        if(!r.Air)offset.y=0;
        float amount=offset.magnitude;
        if(amount<.00005f)return 0;
        Vector3 axis=offset/amount;
        if(Obstacle(r,axis,amount+.035f,out var wall))
            amount=Clamp(wall.distance-.039f,0,amount);
        if(amount<=.00005f)return 0;
        var old=r.pos;
        var next=old+axis*amount;
        if(r.Land){
            float deep=DepthAt(next);
            if(deep>(r.Heavy?1.32f:1.04f)&&deep>=DepthAt(old))return 0;
            if(TraceGround(next,out var hit,.94f,1.25f)&&hit.normal.y>.552f)
                next.y=MoveTowards(old.y,hit.point.y+.029f,amount*1.23f);
            else if(Height(next)>next.y+.86f)return 0;
            else r.yVel=Min(r.yVel,-.062f);
        }else if(r.Boat){
            if(!Sailable(next)||!Sailable(next+axis*(Abs(Vector3.Dot(axis,Y(r.yaw)*Vector3.forward))>.66f?2.36f:1.08f)))return 0;
        }else next.y=Max(next.y,Max(Height(next)+.083f,arena==0?WaterY+.181f:-900));
        r.pos=next;
        return Max(0,Vector3.Dot(r.pos-old,axis));
    }
    void CarryImpact(Rig r,float dt){
        if(r.shove.sqrMagnitude>.0036f){
            float damping=r.Air?1.64f:r.Boat?1.31f:r.Empty?1.58f:2.15f;
            float decay=Exp(-damping*dt);
            Vector3 drift=r.shove*((1-decay)/damping);
            float travelled=ShiftHull(r,drift);
            r.shove*=travelled+.002f<drift.magnitude*.6f?.16f:decay;
        }else r.shove=default;
        if(Abs(r.kick)>.071f){
            r.yaw+=r.kick*dt;
            r.kick*=Exp(-3.86f*dt);
        }else r.kick=0;
        r.actual=(r.pos-r.motionStart)/Max(.001f,dt);
        SetPose(r);
    }
    // Sample both poses along their relative motion. A swept pair is
    // constrained at first contact, even if its end boxes no longer intersect.
    bool PairContact(Rig a,Rig b,bool sweep,out Vector3 normal,out float depth){
        normal=default;depth=0;
        Vector3 relative=(a.pos-a.motionStart)-(b.pos-b.motionStart);
        float travel=sweep?relative.magnitude:0;
        float reach=.68f*(a.length+b.length)+1.11f+travel;
        if((a.pos-b.pos).sqrMagnitude>reach*reach)return false;
        if(!a.Air&&!b.Air&&Abs(a.pos.y-b.pos.y)>3.43f)return false;
        int steps=Clamp(CeilToInt(travel/(a.Air||b.Air?.38f:1.22f)),1,144);
        var qa=a.go.transform.rotation;var qb=b.go.transform.rotation;
        for(int i=1;i<=steps;i++){
            float t=(float)i/steps;
            var pa=Vector3.Lerp(a.motionStart,a.pos,t);var pb=Vector3.Lerp(b.motionStart,b.pos,t);
            var ra=i==steps?qa:Quaternion.Slerp(a.motionRotation,qa,t);
            var rb=i==steps?qb:Quaternion.Slerp(b.motionRotation,qb,t);
            foreach(var left in a.bodies)foreach(var right in b.bodies){
                if(!Physics.ComputePenetration(left,pa,ra,right,pb,rb,out var axis,out float amount))continue;
                if(amount<.0002f)continue;
                float touchTime=t;
                if(sweep&&travel>.13f){
                    // At the end of a long step the shallowest axis may already
                    // be the thin edge of a wing. Refine the first overlap before
                    // computing how far the two hulls actually travelled into it.
                    float clear=(float)(i-1)/steps;
                    for(int n=0;n<8;n++){
                        float u=(clear+touchTime)*.5f;
                        var ap=Vector3.Lerp(a.motionStart,a.pos,u);
                        var bp=Vector3.Lerp(b.motionStart,b.pos,u);
                        var ar=Quaternion.Slerp(a.motionRotation,qa,u);
                        var br=Quaternion.Slerp(b.motionRotation,qb,u);
                        if(Physics.ComputePenetration(left,ap,ar,right,bp,br,out var first,out float distance)&&distance>.0001f){
                            touchTime=u;axis=first;amount=distance;
                        }else clear=u;
                    }
                }
                if(!a.Air&&!b.Air){
                    axis.y=0;
                    if(axis.sqrMagnitude<.017f){
                        axis=Flat(pa-pb);
                        if(axis.sqrMagnitude<.001f)axis=Vector3.right;
                    }
                    axis.Normalize();
                }
                float required=amount-Vector3.Dot(relative,axis)*(1-touchTime);
                if(required>depth){depth=required;normal=axis;}
            }
            if(depth>.0002f)return true;
        }
        return false;
    }
    static void Impart(Rig r,Vector3 change,Vector3 contact){
        if(!r.Air)change.y=0;
        var front=Y(r.yaw)*Vector3.forward;
        float longitudinal=Vector3.Dot(front,change);
        // Only remove existing drive momentum; external motion stays free to
        // push even a parked vehicle sideways or backwards.
        float loss=r.speed*longitudinal<0?Mathf.Sign(longitudinal)*Min(Abs(r.speed),Abs(longitudinal)):0;
        r.speed+=loss;
        r.shove=Vector3.ClampMagnitude(r.shove+change-front*loss,r.Air?28:21);
        r.actual+=change;
        var arm=Vector3.ClampMagnitude(Flat(contact-r.pos),r.length*.48f);
        float yawDelta=Vector3.Cross(arm,Flat(change)).y*2.36f;
        r.kick=Clamp(r.kick+yawDelta,-67,67);
    }
    void ResolveHit(Rig a,Rig b,Vector3 normal,float amount,bool first){
        float ma=InverseMass(a),mb=InverseMass(b);
        if(Abs(normal.y)>.66f){
            if(!a.Air)ma=0;
            if(!b.Air)mb=0;
        }
        float total=Max(.00001f,ma+mb);
        float depth=amount+.007f;
        float da=depth*ma/total,db=depth-da;
        float va=ShiftHull(a,normal*da),vb=ShiftHull(b,-normal*db);
        if(va+.001f<da&&mb>0)ShiftHull(b,-normal*(da-va));
        if(vb+.001f<db&&ma>0)ShiftHull(a,normal*(db-vb));
        SetPose(a);SetPose(b);
        float incomingA=-Vector3.Dot(a.actual,normal),incomingB=Vector3.Dot(b.actual,normal);
        float closing=incomingA+incomingB;
        if(closing<=.035f)return;
        Vector3 contact=(a.pos+b.pos)*.5f+Up(.91f);
        float impulse=closing*(closing>3?1.17f:1.02f)/total;
        Impart(a,normal*(impulse*ma),contact);Impart(b,-normal*(impulse*mb),contact);
        if(!first||closing<2.83f||Time.time<a.impactAt||Time.time<b.impactAt)return;
        trafficHits++;a.impactAt=b.impactAt=Time.time+.325f;
        if((Focus-contact).sqrMagnitude<89*89){
            At(fx.ContainsKey("hullHit")?"hullHit":"land",contact,.65f);
            Burst(contact,C(0xFFD393),Min(18,CeilToInt(closing)),4.03f,.034f,.109f);
            if(Seat==a||Seat==b)Jolt(contact,Clamp(closing*.011f,.073f,.312f));
        }
        if(a.team!=b.team&&closing>7){
            var lead=incomingA>=incomingB?a:b;var other=lead==a?b:a;
            if(lead.driver!=null)Dent(other,lead.driver,Min(36,closing)*(lead.Heavy?5.4f:2.86f),contact,false,new Strike(lead.driver,"载具撞击",lead));
        }
    }
    static bool SweepAxis(float p,float delta,float half,ref float start,ref float end){
        if(Abs(delta)<.00001f)return Abs(p)<=half;
        float a=(-half-p)/delta,b=(half-p)/delta;
        start=Max(start,Min(a,b));end=Min(end,Max(a,b));
        return start<=end;
    }
    void RunOver(Rig r,float dt){
        var delta=Flat(r.pos-r.motionStart);
        float speed=delta.magnitude/Max(.001f,dt);
        if(speed<5.56f||r.driver==null||!r.driver.Live)return;
        float margin=delta.magnitude+Max(r.width,r.length)+1;
        var inverse=Quaternion.Inverse(Y(r.yaw));
        var travel=-(inverse*delta);
        foreach(var u in actors){
            if(!u.Live||u.ride!=null||u.team==r.team||Time.time<u.invulnerable)continue;
            var p=u.Pos;
            if((p-r.pos).sqrMagnitude>margin*margin)continue;
            float feet=p.y,top=p.y+u.cc.height;
            var local=inverse*Flat(p-r.motionStart);
            bool touch=false;
            foreach(var box in r.bodies){
                var half=box.size*.5f;
                var c=box.center;
                if(feet>Max(r.motionStart.y,r.pos.y)+c.y+half.y-.061f||
                    top<Min(r.motionStart.y,r.pos.y)+c.y-half.y+.017f)continue;
                float enter=0,exit=1;
                if(!SweepAxis(local.x-c.x,travel.x,half.x+.301f,ref enter,ref exit)||
                   !SweepAxis(local.z-c.z,travel.z,half.z+.301f,ref enter,ref exit))continue;
                if(enter<=0&&Vector3.Dot(local-c,travel)>0)continue;
                touch=true;break;
            }
            if(!touch)continue;
            u.dash=delta.normalized*13;
            Hurt(u,r.driver,Max(u.hp,120)*2.52f,r.pos,false,new Strike(r.driver,"载具碾压",r));
            if(!u.Live){runOvers++;if(r.driver==player){contact="碾压  ·  "+u.call;contactUntil=Time.time+.96f;}}
        }
    }
    void ResolveFleet(float dt){
        for(int pass=0;pass<4;pass++){
            bool settled=true;
            for(int i=0;i<fleet.Count;i++){
                Rig a=fleet[i];if(!SolidRig(a))continue;
                for(int j=i+1;j<fleet.Count;j++){
                    Rig b=fleet[j];if(!SolidRig(b))continue;
                    if(!PairContact(a,b,pass==0,out var axis,out var depth))continue;
                    ResolveHit(a,b,axis,depth,pass==0);settled=false;
                    if(a.blocked)break;
                }
            }
            if(settled)break;
        }
        foreach(var r in fleet)if(SolidRig(r)){
            r.v=(r.pos-r.motionStart)/Max(dt,.001f);
            RunOver(r,dt);
        }
        Physics.SyncTransforms();
    }
}
