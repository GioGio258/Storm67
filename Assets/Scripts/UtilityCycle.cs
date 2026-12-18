using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    const float FreeFall=14,PodFall=.35f,CastLife=3.46f,TouchRadius=.171f;
    static Vector3 ArcStart(Unit u,Vector3 d){
        Vector3 launch=Quaternion.LookRotation(d)*V(.229f,-.213f,.533f);
        return Physics.SphereCast(u.Eye,TouchRadius,launch.normalized,out var wall,launch.magnitude,Scenery)?
            u.Eye+launch.normalized*Max(0,wall.distance-.034f):u.Eye+launch;
    }
    static Vector3 ArcMotion(Vector3 d)=>d*33f+Up(4.93f);
    static Vector3 ArcTravel(ref Vector3 velocity,float dt,float gravity){
        var delta=velocity*dt-Up(.5f*gravity*dt*dt);
        velocity-=Up(gravity*dt);
        return delta;
    }
    static bool TouchWorld(Vector3 p,Vector3 delta,int team,out RaycastHit contact,bool props=false){
        contact=default;
        return delta.sqrMagnitude>1e-10f&&Physics.SphereCast(p,TouchRadius,delta.normalized,
            out contact,delta.magnitude,Scenery|Versus(team)|(props?EnemyKits(team):0),QueryTriggerInteraction.Ignore);
    }
    int lobPreview,ricochets;
    Vector3 arcEnd,lastLob;
    bool mortarArc;
    // Only share a confirmed HUD point with the minimap for this draw.
    int dropPreviewFrame=-1;
    Vector3 dropPreviewPoint;
    bool DropView=>active&&aiming&&Seat!=null&&Seat.Wing&&Seat.driver==player&&
        Seat.bay.drop>0&&Mounted(Seat,player.seat)==MountMode.WingDrop;
    bool ShowDropCue=>dropPreviewFrame==Time.frameCount&&DropView;
    bool MortarSeat=>active&&Seat!=null&&player.seat==1&&Seat.passenger==player&&Mounted(Seat,1)==MountMode.Mortar;
    void PreviewArc(Unit u){
        mortarArc=false;dropPreviewFrame=-1;
        if(MortarSeat){PreviewMountedArc(Seat,false);return;}
        lobPreview=0;
        if(DropView){PreviewMountedArc(Seat,true);return;}
        if(!active||Seat!=null||u.Spell!=Lob||aiming||zoom>.09f||Reviewing||u.recharge>0||u.tools<1||
            !u.chamber||throwEnd>Time.time||u.swimming||u.glide)return;
        Vector3 p=ArcStart(u,LookDirection),v=ArcMotion(LookDirection);
        bool show=ScreenOf(p,out var prior);
        int drawn=0;
        float age=0;
        for(int i=1;i<=72;i++){
            // Keep the first metre of travel legible in first person.
            float step=CastLife*Pow(i/72f,2);
            Vector3 d=ArcTravel(ref v,step-age,FreeFall);
            age=step;
            bool line=TouchWorld(p,d,u.team,out var hit);
            p=line?hit.point:p+d;
            if(arena==0&&p.y<WaterY){line=true;p.y=WaterY;}
            bool now=ScreenOf(p,out var at);
            if(now&&show){
                var edge=Vector2.Lerp(prior,at,.695f);
                if((prior-at).sqrMagnitude>15){
                    Line(prior.x,prior.y,edge.x,edge.y,4.24f,ink,.813f);
                    Line(prior.x,prior.y,edge.x,edge.y,2.24f,gold,.987f);
                }else if(i%2==0){
                    Box(at.x-2,at.y-2,4,4,ink);Box(at.x-1.25f,at.y-1.25f,2.5f,2.5f,gold);
                }
                drawn++;
            }
            show=now;prior=at;
            if(line||i==72){
                arcEnd=p;
                if(now&&line){
                    float size=Clamp(520/Max(1,Vector3.Distance(cam.transform.position,p)),8,18);
                    Ring(at.x,at.y,size+1.6f,4.7f,ink,1,.95f);
                    Ring(at.x,at.y,size,1.9f,gold);
                    Diamond(at.x,at.y,3.8f,gold);
                }
                break;
            }
        }
        lobPreview=drawn;
    }
    void PreviewMountedArc(Rig r,bool drop){
        // Reuse the game's existing arc preview. The third slot only needs its
        // endpoint, so skip all intermediate HUD projections and dotted lines.
        Vector3 p=drop?BellyPoint(r):r.gunner.position;
        Vector3 v=drop?WingDropMotion(r):VehicleAim(r,p)*39f+Up(11.6f);
        float dt=drop?.1f:Clamp(Time.deltaTime,.002f,.05f);
        float life=drop?WingDropLife:6f,total=0;
        Vector2 prior=default;
        bool show=!drop&&ScreenOf(p,out prior);
        int drawn=0,limit=CeilToInt(life/dt)+2;
        for(int i=0;i<limit;i++){
            Vector3 d=ArcTravel(ref v,dt,FreeFall);
            bool hit=TouchWorld(p,d,player.team,out var h);
            p=hit?h.point:p+d;
            total+=dt;
            bool water=arena==0&&p.y<WaterY;
            if(drop){
                if(hit||water){
                    if(water)p.y=WaterY;
                    dropPreviewPoint=p;dropPreviewFrame=Time.frameCount;
                    return;
                }
                if(total>=life)return;
                continue;
            }
            bool now=ScreenOf(p,out var at);
            if(now&&show){
                var edge=Vector2.Lerp(prior,at,.695f);
                if((prior-at).sqrMagnitude>15){
                    Line(prior.x,prior.y,edge.x,edge.y,4.24f,ink,.813f);
                    Line(prior.x,prior.y,edge.x,edge.y,2.24f,gold,.987f);
                }else if(i%2==0){
                    Box(at.x-2,at.y-2,4,4,ink);Box(at.x-1.25f,at.y-1.25f,2.5f,2.5f,gold);
                }
                drawn++;
            }
            show=now;prior=at;
            if(hit||water||total>=life||i==limit-1){
                if(water)p.y=WaterY;
                arcEnd=p;
                if(now&&(hit||water)){
                    float size=Clamp(520/Max(1,Vector3.Distance(cam.transform.position,p)),8,18);
                    Ring(at.x,at.y,size+1.6f,4.7f,ink,1,.95f);
                    Ring(at.x,at.y,size,1.9f,gold);
                    Diamond(at.x,at.y,3.8f,gold);
                }
                break;
            }
        }
        lobPreview=drawn;mortarArc=true;
    }
    void ReloadTube(Unit a){
        if(!Launcher(a.Spell)||a.recharge>0||a.chamber||!PracticeSupply(a)&&a.tools<=0)return;
        a.recharge=Time.time+cycleTime[a.Spell];a.toolAt=a.recharge;a.chain=0;
        if(a==player){Sound("flux",.471f);aiming=false;examineEnd=0;}
    }
    bool SupplyTools(Unit a){
        if(Time.time<a.nextGear)return false;
        int limit=allocations[a.role];
        if(a.role==3)limit=Max(0,limit-Placed(a));
        bool received=false;
        if(a.tools<limit){
            a.tools++;received=true;
            if(a==player&&Launcher(a.Spell)&&!a.chamber)ReloadTube(a);
        }
        if(a.tosses<throws[a.role]&&Time.time>=a.orbAt){a.tosses++;received=true;}
        if(a.gadgetAt>Time.time&&a.role!=2){
            a.gadgetAt=Max(Time.time,a.gadgetAt-3.1f);received=true;
        }
        if(received)a.nextGear=Time.time+2.6f;
        return received;
    }
    // A thrown item has an independent fuse. A collision can redirect or settle it,
    // but does not advance its timer. Placed charges keep their own control path.
    void TossContact(ref Bolt o,bool water,bool hit,RaycastHit point,Vector3 start){
        if(o.rest)return;
        if(water){
            o.pos.y=WaterY+.018f;o.v=default;o.rest=true;
            Ripple(o.pos,1.31f);return;
        }
        if(!hit)return;
        Vector3 normal=point.normal;
        o.pos=point.distance<=.0001f?start+normal*.011f:point.point+normal*(TouchRadius+.017f);
        float speed=o.v.magnitude;
        o.v=Vector3.Reflect(o.v,normal)*.423f;ricochets++;o.bounces++;
        if(speed<2.77f&&normal.y>.54f||o.bounces>7){
            o.v=default;o.rest=true;
        }else if(o.bounces<4)At("snap",o.pos,.173f);
    }
}
