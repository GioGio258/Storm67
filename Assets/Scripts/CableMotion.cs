using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    sealed class CableRun {
        public Cable line;
        public Transform trolley;
        public float cursor,sign,delay,block,noise,entry;
        public bool joining;
        // The same suspended grip works in either direction, without swivelling the rider on reversal.
        public Vector3 facing;
        public float Fraction=>sign>0?cursor:1-cursor;
    }
    Cable nearbyCable;
    bool nearbyTop;
    int cableJourneys,botJourneys;
    Cable CableNear(Vector3 p,out bool top,float range=2.41f,bool bot=false){
        top=false;
        if(cables.Count==0)return null;
        Cable result=null;
        float best=range*range;
        foreach(var c in cables){
            if(bot&&!c.drain)continue;
            for(int j=0;j<2;j++){
                var end=c.Landing(j==1);
                var delta=end-p;
                if(Abs(delta.y)>1.21f||delta.sqrMagnitude>best)continue;
                if(!FreeLine(p+Up(.977f),end+Up(.977f)))continue;
                if(delta.sqrMagnitude==best&&result!=null)continue;
                top=j==1;result=c;best=delta.sqrMagnitude;
            }
        }
        return result;
    }
    bool StartCable(Unit u,Cable c,bool top){
        if(!u.Live||u.cable!=null||u.ride!=null||u.swimming||u.glide||c==null||Time.time<u.cableAfter)return false;
        if((u.Pos-c.Landing(top)).sqrMagnitude>7.11f)return false;
        if(u.cc.height<1.84f){
            if(Physics.CheckCapsule(u.Pos+Up(.39f),u.Pos+Up(1.528f),.307f,Scenery|AllRigs))return false;
            u.cc.height=1.872f;u.cc.center=Up(.953f);
        }
        foreach(var other in c.riders)Physics.IgnoreCollision(u.cc,other.cc,true);
        c.riders.Add(u);
        var ride=u.cable=new CableRun{line=c,cursor=top?1:0,sign=top?-1:1,facing=top&&c.crossing?-c.look:c.look,joining=true,delay=Time.time+.157f,entry=Time.time};
        ride.trolley=Instantiate(c.trolley,c.trolley.parent);
        ride.trolley.position=c.GripAt(ride.cursor);ride.trolley.gameObject.SetActive(true);
        u.prone=u.duck=u.sprinting=false;
        u.v=u.dash=default;u.slideUntil=0;u.speed=u.low=u.vy=0;
        if(!c.crossing||u.kit>1||vr)u.recharge=0;
        u.go.transform.rotation=Quaternion.LookRotation(ride.facing);
        if(u==player){
            ClearFootSprint();if(quickSlot>=0)u.kit=quickSlot;
            if(c.crossing&&u.kit>1){u.kit=0;u.fireAt=Max(u.fireAt,Time.time+.213f);}
            examineEnd=throwEnd=knifeEnd=0;quickSlot=-1;knifeSince=-1;
            aiming=toggleDuck=false;nearby=null;nearbyCable=null;aiding=null;HelpFraction=zoom=0;
            yaw=Heading(ride.facing);pitch=top&&!c.crossing?21:c.crossing?8:-13;
            u.yaw=yaw;u.pitch=pitch;HideGloves();noticeEnd=0;
            Sound("board",.58f);
        }
        return true;
    }
    void DetachCable(Unit u){
        var ride=u.cable;
        u.cable=null;ride.line.riders.Remove(u);
        foreach(var other in ride.line.riders)if(u.cc&&other.cc)Physics.IgnoreCollision(u.cc,other.cc,false);
        if(ride.trolley){
            ride.trolley.gameObject.SetActive(false);
            ride.trolley.SetParent(null,true);Destroy(ride.trolley.gameObject);
        }
    }
    void StopCable(Unit u,bool jump=false,bool finished=false){
        if(u==null||u.cable==null)return;
        var ride=u.cable;DetachCable(u);
        u.cableAfter=Time.time+.326f;u.stuck=0;u.detour=0;
        u.previous=u.Pos;u.progressAt=Time.time+.75f;
        u.v=jump?(u==player?Flat(LookDirection).normalized:ride.facing)*4.7f:default;
        u.vy=jump?3.77f:0;
        u.grounded=Time.time-.361f;u.fireAt=Max(u.fireAt,Time.time+.211f);
        if(u!=player){u.lastCable=ride.line;u.reboardAt=Time.time+5.5f;}
        if(finished){
            cableJourneys++;
            if(u!=player){botJourneys++;if(ride.line.authored)cableFinished++;}
        }
        if(u==player){
            nearbyCable=null;aiming=false;zoom=0;u.bufferUntil=0;
            if(u.Live){SetGloves();Sound(jump?"hop":"tap",.58f);landTime=Time.time+.136f;}
        }
    }
    void StepCable(Unit u,float dt,bool reverse=false,bool jump=false){
        var ride=u.cable;var line=ride.line;
        if(jump){StopCable(u,true);return;}
        if(reverse&&!ride.joining&&Time.time>=ride.delay){
            ride.sign=-ride.sign;ride.delay=Time.time+.221f;
            if(u==player)Sound("equip",.44f);
        }
        float end=ride.sign>0?1:0;
        if(!ride.joining){
            float rate=Clamp01(Min(ride.cursor,1-ride.cursor)*7.5f);
            ride.cursor=MoveTowards(ride.cursor,end,dt/line.time*(.643f+.43f*rate));
        }
        Vector3 dst=line.Foot(ride.cursor);
        Vector3 from=u.Pos;var motion=dst-from;
        // Move the real capsule so other occupants and changing scenery can block a landing.
        u.cc.Move(Vector3.ClampMagnitude(motion,dt*(ride.joining?7.77f:line.crossing?32f:13.8f)));
        var delta=u.Pos-from;
        float error=Vector3.Distance(dst,u.Pos);
        if(ride.joining&&error<.132f)ride.joining=false;
        bool stuck=error>.247f&&(delta.magnitude<.11f*Min(motion.magnitude,8*dt)||error>1.17f&&!ride.joining);
        ride.block=stuck?ride.block+dt:0;
        if(ride.block>.34f||Time.time-ride.entry>1.34f&&ride.joining){
            if(u==player)Notify("缆绳出口被挡，请稍后再试",1.58f);
            StopCable(u);return;
        }
        ride.trolley.position=line.GripAt(ride.cursor);
        u.go.transform.rotation=Quaternion.LookRotation(ride.facing);
        if(u==player){u.yaw=yaw;u.pitch=pitch;if(vr||!line.crossing)aiming=false;u.rig.gameObject.SetActive(third&&!GlassView);}
        else u.yaw=Heading(ride.facing);
        u.v=default;u.vy=u.speed=0;
        if(Time.time>=ride.noise){
            ride.noise=Time.time+(line.crossing?.165f:.221f);
            if(u==player)Sound("winch",.31f);
            else if((Focus-u.Pos).sqrMagnitude<24*24)At("winch",u.Eye,.18f);
        }
        if(!ride.joining&&ride.cursor==end&&error<.249f){
            StopCable(u,false,true);
        }else Pose(u,dt);
    }
    void SuspendedPose(Unit u){
        var run=u.cable;bool gliding=run.line.crossing;
        bool armed=gliding&&u.kit<2;
        var weapon=armed?Presented(u):null;
        u.mainGear.gameObject.SetActive(armed&&u.kit==0);u.backupGear.gameObject.SetActive(armed&&u.kit==1);
        var h=run.trolley.position;
        if(gliding)h-=Up(.38f);
        u.rig.localRotation=Quaternion.Euler(gliding?-11:-6,0,Sin(run.cursor*PI*8)*2.8f);
        u.rig.localPosition=V(0,0,-.061f);u.head.localRotation=Quaternion.Euler(u.pitch*.4f,0,0);
        Vector3 center=u.rig.InverseTransformPoint(h);
        float swing=Sin(PI*run.cursor*4.77f);
        FindGrip(u.armL,u.handL,center-XZ(gliding?.243f:.154f,0),-1);
        if(armed){
            float look=Clamp(DeltaAngle(Heading(run.facing),u.yaw),-76,76);
            weapon.localPosition=V(.238f,1.36f,.308f);
            weapon.localRotation=Quaternion.Euler(u.pitch+9,look,-18);
            FindGrip(u.armR,u.handR,weapon.localPosition+weapon.localRotation*V(.022f,-.087f,-.035f),1);
        }else FindGrip(u.armR,u.handR,center+XZ(gliding?.243f:.154f,0),1);
        u.thighL.localRotation=Quaternion.Euler(-33+12*swing,0,-5);
        u.thighR.localRotation=Quaternion.Euler(-48-13*swing,0,7);
        u.shinL.localRotation=Quaternion.Euler(55-7*swing,0,0);
        u.shinR.localRotation=Quaternion.Euler(65+9*swing,0,0);
    }
    void ClimbingHands(bool offHand=false){
        bool visible=active&&!third&&player.cable!=null;
        if(!offHand){hand.gameObject.SetActive(false);hold.SetActive(visible);}
        glove.SetActive(visible);
        if(!visible)return;
        var ride=player.cable;
        var right=Vector3.Cross(Vector3.up,ride.facing);
        bool cross=ride.line.crossing;
        var contact=ride.trolley.position-(cross?Up(.375f):ride.facing*.05f);
        var rot=Quaternion.LookRotation(ride.facing);
        float fade=Clamp01(Min(ride.cursor,1-ride.cursor)*16);
        bool near=Vector3.Dot(contact-cam.transform.position,cam.transform.forward)>.095f||
            cross&&Vector3.Dot(ride.facing,cam.transform.forward)>.56f;
        if(!near||fade<.21f||(contact-player.Eye).sqrMagnitude>1.11f){
            glove.SetActive(false);if(!offHand)hold.SetActive(false);return;
        }
        for(int s=-1;s<=(offHand?-1:1);s+=2){
            var obj=(s==1?hold:glove).transform;
            obj.localScale=Vector3.one;
            // The held-gear sleeves have unequal lengths. Aim each elbow back to its shoulder.
            Vector3 elbow=V(s*.225f,-.202f,s<0?-.48f:-.30f);
            var grip=cross?Quaternion.FromToRotation(elbow,V(s*.312f,-.548f,-.781f)):Quaternion.Euler(12,-s*21,s*58);
            obj.SetPositionAndRotation(contact+right*s*(cross?.239f:.165f)-ride.facing*(cross?0:.043f),rot*grip);
        }
    }
    bool SeekDrainCable(Unit u,int k,ref Vector3 dir){
        if(arena!=1||!Drain(k)||u.glide||u.Pos.y<-.31f||Time.time<u.cableAfter)return false;
        var p=u.Pos;
        if(!UpperLane(p))return false;
        int n=(Quaternion.Inverse(laneHeading)*(p-arcade)).z<0?0:1;
        var c=cables[n];
        var v=Flat(c.b-p);
        if(v.sqrMagnitude>17*17)return false;
        if(v.sqrMagnitude<2.32f&&StartCable(u,c,true))return true;
        dir=v.normalized;return true;
    }

}
