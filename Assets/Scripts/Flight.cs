using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Initial fixed-wing berth. Later breakthrough phases may update the reserve pad.
    // Parked craft have no visible mesh, minimap marker or collision until deployed.
    Vector3 WingSpawn(int t,bool bot){
        if(Naval)return fleetDecks[t].At(bot?-6.25f:6.25f,-22,1.05f);
        Vector3 home=InitialHQ(t),inbound=Flat(InitialHQ(1-t)-home).normalized;
        Vector3 entry=home-inbound*11+Y(90)*inbound*(bot?-16:16);
        entry.y=Max(home.y+58,arena==0?68:102)+(bot?27:0);
        return entry;
    }
    void LaunchWing(Rig r,Unit rider){
        r.go.SetActive(true);
        r.groundRoll=MapFleetRules67.ManualDeckRoll(Naval,rider==player,vr);
        r.catapult=Naval&&!r.groundRoll?2.5f:0;
        r.speed=r.groundRoll?0:Naval?11:42;r.yVel=0;r.forward=Y(r.yaw)*Vector3.forward;
        r.v=r.forward*r.speed;
        r.bank=r.roll=r.turnSpeed=r.unmanned=0;
        ResetImpact(r);
        r.go.transform.SetPositionAndRotation(r.pos,Y(r.yaw));
    }
    void WingPatrol(Rig r,Vector3 objective,ref float gas,ref float steer,ref float rise){
        // Each team flies a moving oval around the selected area. The escort's
        // control inputs pass through the same bank and acceleration as the player.
        float angle=Time.time*.304f+r.phase+r.team*PI;
        var turnPoint=Flat(objective)+XZ(134*Sin(angle),117*Cos(angle));
        var delta=turnPoint-Flat(r.pos);
        float error=DeltaAngle(r.yaw,Heading(delta));
        steer=Clamp(error/40,-1,1);
        gas=Abs(error)>65?-.51f:delta.sqrMagnitude>194*194?.508f:-.167f;
        float altitude=(arena==0?56:88)+11*Sin(.67f*angle)+r.team*9;
        Vector3 ahead=r.pos+r.forward*42;
        if(TraceGround(ahead,out var deck,41,88))altitude=Max(altitude,deck.point.y+21);
        rise=Clamp((altitude-r.pos.y-r.yVel*.368f)*.108f,-.77f,1);
        r.driver.yaw=r.yaw;
    }
    void WingDeckInput(Rig r,float gas,float turn,float rise,float dt){
        float target=MapFleetRules67.RollTarget(gas,throttle[r.type]);
        r.speed=MoveTowards(r.speed,target,dt*(gas>0?22:31));
        float swivel=turn*Lerp(57,27,Clamp01(Abs(r.speed)/38))*dt;
        r.yaw+=swivel;if(r.driver==player)yaw+=swivel;
        r.forward=Y(r.yaw)*Vector3.forward;
        var old=r.pos;var ahead=old+r.forward*r.speed*dt;
        float climb=rise>0?rise:InverseLerp(9,35,-pitch);
        if(r.driver==player&&MapFleetRules67.FinishRoll(r.speed,climb)&&
            !Physics.CheckBox(r.pos+Up(3.2f),V(2.38f,.82f,4.07f),Y(r.yaw),Scenery,QueryTriggerInteraction.Ignore)){
            r.groundRoll=false;r.yVel=8;r.pos=old+r.forward*r.speed*dt+Up(r.yVel*dt);
            r.bank=-12;
        }else if(AtSea(ahead.x,ahead.z)==r.homeTeam&&!Obstacle(r,r.forward*Mathf.Sign(r.speed),Abs(r.speed)*dt+.03f,out _)){
            if(TraceGround(ahead,out var deck,.8f,2.15f)&&deck.normal.y>.72f)ahead.y=deck.point.y+.99f;
            r.pos=ahead;r.yVel=0;
        }else r.speed=MoveTowards(r.speed,0,dt*42);
        r.v=(r.pos-old)/Max(.001f,dt);
        SetPose(r);
    }
    void WingStep(Rig r,float gas,float turn,float rise,bool boost,float dt){
        bool local=player!=null&&r.driver==player;
        if(r.Empty&&(walking||Time.time-r.unmanned>3.1f||!InTheatre(r.pos,true))){
            r.blocked=true;r.go.SetActive(false);r.respawn=Time.time+(walking?0:6);return;
        }
        if(r.groundRoll){WingDeckInput(r,gas,turn,rise,dt);return;}
        var old=r.pos;
        float target=boost&&gas>=0?throttle[r.type]*1.24f:gas<0?Lerp(43,26,-gas):Lerp(43,throttle[r.type],gas);
        r.speed=MoveTowards(r.speed,target,dt*(r.speed>target?32:23));
        if(r.catapult>0&&!r.Empty){
            // Launch along the actual runway before the pilot can bank into the island tower.
            float u=2.5f-r.catapult;
            r.catapult=Max(0,r.catapult-dt);
            r.speed=Min(55,11+u*33);r.yaw=r.homeYaw;
            r.yVel=SmoothStep(0,21,InverseLerp(.61f,1.47f,u));
            r.forward=Y(r.yaw)*Vector3.forward;r.v=r.forward*r.speed+Up(r.yVel);
            r.pos+=r.v*dt;r.bank=-Atan2(r.yVel,r.speed)*Rad2Deg;
            r.go.transform.SetPositionAndRotation(r.pos,Quaternion.Euler(r.bank,r.yaw,0));
            if(local){yaw=r.yaw;pitch=4;}return;
        }
        float rate=Lerp(104,62,InverseLerp(26,79,r.speed));
        if(local){
            if(Click(2)){if(ScanView(r))r.bay.scan=Vector2.zero;else{yaw=r.yaw;pitch=4;}}
            yaw+=turn*rate*dt;
            float error=DeltaAngle(r.yaw,yaw);
            turn=Clamp(error*6.9f/rate,-1,1);
            if(Abs(rise)<.01f){
                // A small neutral band lets the pilot survey the horizon.
                rise=-Mathf.Sign(pitch)*InverseLerp(7,38,Abs(pitch));
            }
        }
        if(r.Empty)rise=-.39f;
        r.turnSpeed=MoveTowards(r.turnSpeed,turn*rate,dt*305);
        float arc=r.turnSpeed*dt;
        if(local){
            float error=DeltaAngle(r.yaw,yaw);
            if(arc*error<0){arc=0;r.turnSpeed=0;}
            else if(Abs(arc)>Abs(error)){arc=error;r.turnSpeed=0;}
        }
        r.yaw+=arc;
        Vector3 nose=r.forward=Y(r.yaw)*Vector3.forward;
        float floor=arena==0?Max(WaterY,Height(r.pos)):Height(r.pos);
        float clearance=r.pos.y-floor;
        if(!r.Empty&&clearance<12)rise=Max(rise,Clamp((9-clearance)*.213f,-1,1));
        float climb=rise*Min(32,r.speed*.621f);
        r.yVel=MoveTowards(r.yVel,climb,dt*49);
        float planar=Sqrt(Max(1,r.speed*r.speed-r.yVel*r.yVel));
        var delta=(nose*planar+Up(r.yVel))*dt;
        r.bank=Lerp(r.bank,-Atan2(r.yVel,planar)*Rad2Deg,1-Exp(-dt*5.7f));
        r.roll=Lerp(r.roll,-Clamp(r.turnSpeed/rate,-1,1)*53,1-Exp(-dt*4.357f));
        var pose=Quaternion.Euler(r.bank,r.yaw,r.roll);
        float limit=delta.magnitude;
        // Use the fuselage and swept wing sections, so flying next to a wall
        // cannot clip a wing through it. Glancing collisions deflect a surviving craft.
        RaycastHit collision=default;
        foreach(var box in r.bodies){
            if(Physics.BoxCast(old+pose*box.center,box.size*.486f,delta.normalized,out var hit,pose,
                limit+.055f,Scenery,QueryTriggerInteraction.Ignore)&&hit.distance<=limit+.055f){
                collision=hit;limit=Max(0,hit.distance-.071f);
            }
        }
        if(collision.collider!=null){
            var normal=collision.normal;
            var velocity=delta.normalized;
            float severity=Clamp01(-Vector3.Dot(normal,velocity));
            if(Time.time>=r.ram){
                r.ram=Time.time+.52f;
                Dent(r,null,Max(21,r.speed*(.93f+severity*6.1f)),collision.point==default?r.pos:collision.point,true,new Strike(null,"飞机撞击"));
                if(r.blocked)return;
                if(local){Jolt(r.pos,.34f);Sound("land",.58f);}
            }
            var escape=Vector3.Reflect(velocity,normal);
            if(Flat(escape).sqrMagnitude>.015f)r.yaw=Heading(escape);
            r.yVel=Max(9,escape.y*r.speed);r.speed=Max(18,r.speed*.68f);
            if(local){yaw=r.yaw;pitch=-9;}
            delta=velocity*limit+normal*.125f;
        }
        r.pos+=delta;
        if(r.pos.y<floor+.32f){
            r.pos.y=floor+.34f;
            if(r.Empty){r.blocked=true;r.go.SetActive(false);r.respawn=Time.time+6;return;}
            r.yVel=Max(7,r.yVel);
        }
        r.v=(r.pos-old)/Max(.001f,dt);
        r.go.transform.SetPositionAndRotation(r.pos,Quaternion.Euler(r.bank,r.yaw,r.roll));
        if((r.pos-Focus).sqrMagnitude<223*223&&Time.time>=r.sensor){
            r.sensor=Time.time+.026f;
            var root=r.go.transform;
            for(int s=-1;s<=1;s+=2){
                var at=root.TransformPoint(V(s*.685f,1.22f,-5.68f));
                Beam(at,at-root.forward*(boost?2.07f:.84f),boost?0x8BEAFF:0xE6FFDE,boost?.29f:.156f,.059f);
                if(boost||Abs(r.roll)>34){
                    var tip=root.TransformPoint(V(s*5.474f,1.108f,-2.73f));
                    Beam(tip,tip-r.v*.044f,0xC1DCE4,.033f,.16f);
                }
            }
        }
    }
}
