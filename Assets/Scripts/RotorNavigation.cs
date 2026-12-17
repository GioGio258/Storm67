using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Keep a stopping margin for the raised deck and for the rotor disc, not
    // just the fuselage pivot. A downward ray from under a roof misses its top.
    float RotorEnvelope(Rig r,Vector3 course,ref float gas,ref bool brake){
        float deck=Height(r.pos)+6;
        Vector3 nose=Y(r.yaw)*Vector3.forward;
        var ray=Vector3.Lerp(course,nose,InverseLerp(2,15,r.speed)).normalized;
        int steps=arena==0?3:5;
        for(int k=0;k<steps;k++){
            float ahead=k*10;
            Vector3 p=r.pos+ray*ahead;
            // Start above even the top floor of the Vegas towers. Keep a
            // fixed lookahead while braking so a tower never leaves the scan.
            p.y=Max(r.pos.y+16,arena==0?88:210);
            if(Physics.SphereCast(p,4.8f,Vector3.down,out var roof,p.y+10,Scenery,QueryTriggerInteraction.Ignore)){
                float top=p.y-roof.distance-4.8f;
                deck=Max(deck,top+8.8f);
                float rise=top+4-r.pos.y;
                if(rise>0&&k>0){
                    float ceiling=Max(0,ahead-8)*10/(rise+4);
                    if(r.speed>ceiling+1)brake=true;
                    gas=Min(gas,ceiling/throttle[r.type]);
                }
            }
        }
        if(mast!=null&&mast.go&&mast.go.activeSelf){
            float d=Distance(mast.origin,r.pos);
            // Enter above the rotating antenna, retain clearance until the tail
            // has passed it. Start the climb ahead of the point of no return.
            float plateau=arena==0?22:20;
            float safe=mast.origin.y+(arena==0?38:39);
            float delta=Max(0,safe-r.pos.y);
            if(d<plateau+50){
                float gap=Max(0,d-plateau);
                deck=Max(deck,safe-.46f*gap);
                if(delta>1&&Vector3.Dot(Flat(mast.origin-r.pos),ray)>0){
                    float cruise=throttle[r.type]*gas;
                    float maxApproach=gap*10/(delta+4);
                    if(r.speed>maxApproach+1)brake=true;
                    gas=Min(cruise,maxApproach)/throttle[r.type];
                    if(maxApproach<cruise)deck=Max(deck,safe);
                }
            }
        }
        return deck;
    }
    void RotorPilot(Rig r,Vector3 destination,float t,ref float gas,ref float turn,ref float up,ref bool brake){
        float altitude=Height(r.pos)+24.18f+5.33f*Sin(t*2.7f);
        var course=Flat(destination-r.pos).normalized;
        float diff=DeltaAngle(r.yaw,Heading(course));
        r.driver.yaw=r.yaw;
        turn=Clamp(diff/44,-1,1);
        gas=Abs(diff)>82?0:Abs(diff)>41?.249f:.552f;
        if(Abs(diff)>43&&r.Speed>6)brake=true;
        float deck=RotorEnvelope(r,course,ref gas,ref brake);
        altitude=Max(altitude,deck);
        if(r.freeLift>0){
            gas=0;brake=true;
            altitude=Max(altitude,r.pos.y+8);
        }
        up=Clamp((altitude-r.pos.y-r.yVel*.242f)*.211f,-1,1);
    }
}
