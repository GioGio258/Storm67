using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Pan is relative to the flight heading, depression is relative to the horizon.
    // A continuous vertical arc keeps the old underbody view all the way past nadir.
    const float AirServiceRadius=92f;
    const float ScanPan=90,ScanDip=178;
    static Quaternion BellyPose(Rig r){
        var a=r.bay.scan;
        return Quaternion.Euler(a.y,r.yaw+a.x,0);
    }
    static Vector3 BellyPoint(Rig r)=>r.go.transform.TransformPoint(V(0,-.33f,1.28f));
    static void MoveBelly(Rig r,Vector2 input){
        var a=r.bay.scan;
        float sign=a.y>90?-1:1;
        r.bay.scan=new Vector2(Clamp(a.x+sign*input.x,-ScanPan,ScanPan),Clamp(a.y-input.y,0,ScanDip));
    }
    bool ScanView(Rig r)=>r!=null&&r.Wing&&r.driver==player&&r.bay.driverKit==1&&aiming;
    void FlightInput(Rig r,bool scope,float dx,float dy,bool scaled=false){
        var b=r.bay;
        if(scope&&b.driverKit==1){
            if(!b.scanning){
                b.scanning=true;
                b.scan=Vector2.zero;
                // Discard residual steering demand, keep flight inputs out of the camera.
                yaw=r.yaw;r.turnSpeed=0;
            }
            MoveBelly(r,new Vector2(dx,dy)*(scaled?1:.64f));
            return;
        }
        if(b.scanning){b.scanning=false;ClearLock(r);}
        yaw=r.yaw+Clamp(DeltaAngle(r.yaw,yaw)+dx,-54,54);
        pitch=Clamp(pitch-dy,-42,42);
    }
    static Vector3 WingRayPoint(Rig r){
        var dir=r.go.transform.forward;
        var p=DriverPoint(r);
        return Physics.Raycast(p,dir,out var hit,325,Scenery|Versus(r.team),QueryTriggerInteraction.Ignore)
            ?hit.point:p+dir*152;
    }
    void WingViewFrame(Rig r,ref Vector3 p,ref Quaternion rot,ref float fov,ref bool outside){
        var t=r.go.transform;
        if(ScanView(r)){
            outside=false;rot=BellyPose(r);p=BellyPoint(r);
            fov=Lerp(67,46,zoom);return;
        }
        if(r.bay.driverKit==2&&aiming){
            outside=false;p=BellyPoint(r);
            rot=Y(r.yaw)*Quaternion.Euler(59,0,0);
            fov=Lerp(73,65,zoom);return;
        }
        if(aiming||cockpit||MountZoom){
            outside=false;rot=t.rotation;p=DriverPoint(r);
            fov=Lerp(79,35,zoom);return;
        }
        outside=true;
        // Third-person camera looks at the actual forward line, including bank.
        var center=t.TransformPoint(V(0,1.88f,0));
        p=Chase(center,center+Quaternion.Euler(r.bank,r.yaw,r.roll*.22f)*V(0,5.43f,-19.9f));
        if((p-center).sqrMagnitude<2.77f)p=center+Up(1.2f);
        rot=Quaternion.LookRotation(WingRayPoint(r)-p)*Quaternion.Euler(0,0,r.roll*.14f);
        fov=76;
    }
    // The airborne pickup refreshes the single payload on entry. It cannot
    // refresh again until the craft has flown outside the service circle.
    void AirPickup(Rig r){
        var b=r.bay;
        if(!r.serviced){b.visited=false;return;}
        if(b.visited)return;
        b.visited=true;
        bool need=!StoresFull(r);
        r.shells=r.maxShells;b.seek=2;
        if(r.Rotor)b.tele=1;
        if(r.Wing)b.drop=1;
        r.supply=b.seekFill=b.teleFill=r.heat=0;
        if(need&&Seat==r){Sound("mark",.43f);Advice("补给完成");}
    }
    const float WingDropPower=260f,WingDropRadius=14f,WingDropLife=12f;
    static Vector3 WingDropMotion(Rig r)=>r.v*.61f-Up(5);
    int dropsReleased,dropsLanded;
    void WingDrop(Rig r,Unit who){
        var b=r.bay;
        if(b.drop<=0||b.dropLatch)return;
        b.drop=0;b.dropLatch=true;dropsReleased++;
        var p=BellyPoint(r);
        var prop=NewRoundLook(WingDropType,p,r.v,out var ribbon,out var body);
        bolts.Add(new Bolt{kind=WingDropType,from=who,cause=LaunchOrigin(who,r,WingDropType),orb=prop,ribbon=ribbon,body=body,color=TintOf(who.team),
            pos=p,v=WingDropMotion(r),end=Time.time+WingDropLife,amount=WingDropPower*r.auxScale,r=WingDropRadius,force=7.42f});
        At("dropRelease",p,.68f);
        if(who==player)Advice("500 磅炸弹已投放");
    }
}
