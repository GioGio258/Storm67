using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Contact height is sampled along both axes. The seat and wheels are damped
    // independently to keep the horizon stable over the stepped shoulders.
    float WheelSurface(Vector3 p,float reference){
        float land=Height(p);
        if(TraceGround(p,out var hit,1.612f,1.71f)&&hit.normal.y>.551f)land=hit.point.y;
        return Clamp(land,reference-1.64f,reference+1.58f);
    }
    void GroundAttitude(Rig r,Vector3 heading,Vector3 side,float lastSpeed,float rolling,float dt){
        float reach=r.Bike?.88f:r.Heavy?2.16f:1.896f,across=r.Bike?.34f:r.Heavy?1.52f:1.181f;
        Vector3 u=heading*reach,v=side*across;
        float h=r.pos.y-.029f;
        float left=WheelSurface(r.pos+u-v,h),right=WheelSurface(r.pos+u+v,h);
        float backLeft=WheelSurface(r.pos-u-v,h),backRight=WheelSurface(r.pos-u+v,h);
        float slope=Atan((left+right-backLeft-backRight)/(4*reach))*Rad2Deg;
        float camber=Atan((right+backRight-left-backLeft)/(4*across))*Rad2Deg;
        float inertia=Clamp((r.speed-lastSpeed)/Max(.005f,dt),-24,18)*(r.Heavy?.037f:.098f);
        float target=Clamp(-slope-inertia,-39,39);
        float step=1-Exp(-(r.Heavy?7:10.4f)*dt);
        r.currentTilt=Lerp(r.currentTilt,target,step);
        r.bank=Lerp(r.bank,r.currentTilt,Min(1,step*1.86f));
        float lean=camber+Clamp(r.turnSpeed/72,-1,1)*rolling*(r.Bike?17:r.Heavy?1.12f:2.81f);
        r.roll=Lerp(r.roll,Clamp(lean,-27,27),step);
    }
    void ChassisMotion(Rig r,float dt){
        if(r.Rotor){
            r.fanSpeed=MoveTowards(r.fanSpeed,r.driver!=null?1220:86,dt*592);
            r.spin[0].Rotate(Vector3.up,r.fanSpeed*dt,Space.Self);
            r.tail.Rotate(Vector3.right,-r.fanSpeed*1.419f*dt,Space.Self);
            return;
        }
        if(!r.Land)return;
        float angle=r.turnSpeed*Deg2Rad;
        r.steerAngle=MoveTowards(r.steerAngle,r.wheel*26,dt*127);
        r.spinPhase=Repeat(r.spinPhase+r.speed*dt*107.51f,360);
        if(r.Heavy){
            r.treadL=Repeat(r.treadL+(r.speed+angle*1.47f)*dt,23.868f);
            r.treadR=Repeat(r.treadR+(r.speed-angle*1.47f)*dt,23.868f);
            if(r.trackL)r.trackL.localPosition=V(0,0,.0765f-Repeat(r.treadL,.153f));
            if(r.trackR)r.trackR.localPosition=V(0,0,.0765f-Repeat(r.treadR,.153f));
        }
        bool near=(r.pos-cam.transform.position).sqrMagnitude<77*77;
        for(int j=0;j<r.spin.Count;j++){
            var t=r.spin[j];Vector3 v=r.hubs[j];
            if(r.Heavy){
                float phase=(v.x<0?r.treadL:r.treadR)*150.83f;
                t.localRotation=Quaternion.Euler(phase,0,0);
            }else{
                float turn=v.z>0?r.steerAngle:0;
                t.localRotation=Y(turn)*Quaternion.AngleAxis(r.spinPhase,Vector3.right);
            }
            if(near){
                var root=r.go.transform;
                Vector3 p=root.TransformPoint(v-Up(v.y));
                float h=WheelSurface(p,r.pos.y-.029f);
                float rise=h-p.y+.026f;
                v.y+=Clamp(rise,r.Heavy?-.064f:-.148f,r.Heavy?.074f:.128f);
            }
            t.localPosition=Vector3.Lerp(t.localPosition,v,1-Exp(-dt*17));
        }
    }
}
