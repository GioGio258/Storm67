using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Logical team 0 always attacks. Display colours always belong to the viewer.
    const int foeRed=0xFF494F;
    static int Coat(int t)=>t==side?0:1;
    // Each pad and depot has its own baked mesh. Only its painted marks
    // follow a change of side; its material and the glowing alpha stay intact.
    readonly List<(Mesh mesh,int team)> paintedSites=new List<(Mesh,int)>();
    void TeamSurface(GameObject obj,int team){
        if(team==0||team==1)paintedSites.Add((obj.GetComponent<MeshFilter>().sharedMesh,team));
    }
    void ChangePerspective(){
        foreach(var site in paintedSites){
            Color32 old=C(TintOf(1-site.team)),tone=C(TintOf(site.team));
            var colours=site.mesh.colors32;
            for(int i=0;i<colours.Length;i++){
                var c=colours[i];
                if(c.r==old.r&&c.g==old.g&&c.b==old.b)colours[i]=new Color32(tone.r,tone.g,tone.b,c.a);
            }
            site.mesh.colors32=colours;
        }
        ShowFrontMask();
        foreach(var r in fleet){
            Paint(r.go,chassis[r.type],Coat(r.team));
            r.source=r.go.GetComponent<MeshFilter>().sharedMesh;
        }
    }
    readonly RaycastHit[] recognitionHits=new RaycastHit[32];
    Unit underSight;
    Rig hullSight;
    int manualReports,scoutReports,fieldReports;
    bool HullOnMap(Rig r)=>!r.blocked&&!r.Parked&&(r.team==side||!r.Empty&&Time.time<r.spotted);
    void ReadSight(){
        underSight=null;hullSight=null;
        if(!active||walking||!cam)return;
        var ray=VrPointing?new Ray(player.Eye,VrLook):cam.ViewportPointToRay(new Vector3(.5f,.5f));
        float limit=Physics.Raycast(ray,out var cover,430,Scenery,QueryTriggerInteraction.Ignore)?cover.distance:430;
        // First use the nearest actual contact, including passengers' shared hull.
        int count=Physics.RaycastNonAlloc(ray,recognitionHits,limit,AllMen|AllRigs,QueryTriggerInteraction.Ignore);
        float best=limit+.001f;
        for(int i=0;i<count;i++){
            var h=recognitionHits[i];
            if(h.distance>=best)continue;
            if(people.TryGetValue(h.collider,out var u)&&u!=player&&u.ride==null&&(u.Live||u.Rescue&&u.team==side)){
                best=h.distance;underSight=u;hullSight=null;
            }else if(motors.TryGetValue(h.collider,out var r)&&r!=Seat&&!r.blocked&&!r.Parked){
                best=h.distance;hullSight=r;underSight=null;
            }
        }
        // Helmets, raised arms and prone legs can extend beyond the movement capsule.
        if(underSight==null&&hullSight==null){
            float bestAngle=1;
            foreach(var u in actors){
                if(u==player||!u.Live||u.ride!=null)continue;
                Vector3 a=u.Aim;
                float depth=Vector3.Dot(a-ray.origin,ray.direction);
                if(depth<.05f||depth>limit+.3f)continue;
                var diff=ray.GetPoint(depth)-a;
                float padding=Min(.92f,depth*.0065f);
                float horiz=u.prone?1.03f:.47f;
                float scale=Max(.32f,u.prone?.46f:u.duck?.79f:1.06f);
                float score=Max(Flat(diff).magnitude/(horiz+padding),Abs(diff.y)/(scale+padding));
                if(score>=bestAngle||!FreeLine(ray.origin,a))continue;
                bestAngle=score;underSight=u;
            }
        }
    }
    static void Broadcast(Unit u,float duration){
        float end=Time.time+duration;
        u.spotted=Max(u.spotted,end);
        if(u.ride!=null)u.ride.spotted=Max(u.ride.spotted,end);
    }
    bool MarkContact(){
        ReadSight();
        Unit u=underSight;
        if(hullSight!=null)u=hullSight.driver??hullSight.passenger??hullSight.crew[2];
        if(u==null||!u.Live||u.team==side||Occluded(cam.transform.position,u.Aim))return false;
        Broadcast(u,8);
        manualReports++;
        Sound("mark",.49f);
        Notify(u.ride==null?"已标记敌兵    /    小队共享":"已标记敌方"+vehicles[u.ride.type]+"    /    小队共享",1.2f);
        return true;
    }
    void RadioContact(Unit a,Unit contact,Vector3 origin){
        if(a==player||a.ride!=null&&!a.Driver||Time.time<a.reportAt)return;
        bool scout=a.role==3&&a.ride==null;
        a.reportAt=Time.time+(scout?1.62f:4.7f)+.057f*(a.squad%6);
        // Scouts report exposed vehicles even if the unit would not engage them.
        if(scout){
            float best=127*127;
            var dir=Y(a.yaw)*Vector3.forward;
            foreach(var u in actors){
                if(!u.Live||u.team==a.team||u.ride!=null&&!u.Driver||u.spotted>Time.time+2.4f||Time.time<u.invulnerable)continue;
                var delta=u.Aim-origin;
                float d=delta.sqrMagnitude;
                if(d>best||Vector3.Dot(dir,delta.normalized)<.06f||!ClearSight(origin,u.Aim))continue;
                best=d;contact=u;
            }
        }
        if(contact==null||!contact.Live)return;
        Broadcast(contact,scout?7.2f:3.65f);
        if(a.team==side){if(scout)scoutReports++;else fieldReports++;}
    }
    Vector2 OverHead(Vector3 at,float offset){
        var v=cam.WorldToViewportPoint(at);
        // Keep the highlighted badge visible even when a nearby head leaves the frame.
        float x=v.z<=0?px:Clamp(v.x*W,55,W-55);
        float y=v.z<=0?py-48:Clamp((1-v.y)*H-offset,115,H-55);
        if(Abs(x-px)<63)y=Clamp(y,Seat!=null&&Seat.Air?208:154,py-(Seat==null?31:83));
        return new Vector2(x,y);
    }
    void FriendlyBadge(Vector2 q,string call,bool focus){
        float x=q.x,y=q.y;
        if(focus){
            float width=Max(76,call.Length*15+22);
            Box(x-width*.5f,y-32,width,23,ink,.9f);
            Box(x-width*.5f,y-10,width,2,blue);
            Bold(call,x,y-21,14,blue,1);
        }
        Tri(x,y,focus?10.4f:7,180,ink,.98f);Tri(x,y,focus?7.7f:5,180,blue);
    }
    void EnemyBadge(Vector2 q,bool focus){
        float x=q.x,y=q.y;
        Diamond(x,y,focus?10:7,ink,.96f);
        Diamond(x,y,focus?7.6f:5.2f,foeRed);
        if(focus)Diamond(x,y,2.9f,ink);
    }
    static Vector3 EnemyHeadTop(Unit u){
        // Match the rendered pose rather than the capsule or the current crosshair state.
        if(!u.headSource||!u.headSource.sharedMesh)return u.Eye+Up(.46f);
        var b=u.headSource.sharedMesh.bounds;
        var m=u.headSource.transform.localToWorldMatrix;
        var half=b.extents;
        float top=Abs(m.m10)*half.x+Abs(m.m11)*half.y+Abs(m.m12)*half.z;
        return m.MultiplyPoint3x4(b.center)+Up(top+.22f);
    }
    bool EnemyHeadBadge(Unit u,out Vector2 point,out bool focus){
        focus=u==underSight;
        // Focus changes size and trim only. The same projection and clipping
        // apply to reported enemies whether aimed at, off aim, or in a scope.
        return ScreenOf(EnemyHeadTop(u),out point)&&point.y>=107;
    }
    static Vector3 EnemyHullTop(Rig r)=>r.pos+Up(r.height+1.21f);
    bool EnemyHullBadge(Rig r,out Vector2 point,out bool focus){
        focus=r==hullSight;
        return ScreenOf(EnemyHullTop(r),out point)&&point.y>=109;
    }
    // The directly targeted friendly is the last world marker drawn. Effects,
    // nearby supply labels and other soldiers cannot cover the call sign.
    void FocusFriend(){
        if(underSight!=null&&underSight.team==side){
            var u=underSight;
            var q=OverHead(u.Eye+Up(u.down?-.45f:.46f),7);
            if(u.down)Cross(q.x,q.y,11,blue);
            else FriendlyBadge(q,u.call,true);
        }
        if(hullSight!=null&&hullSight.team==side){
            var r=hullSight;
            var q=OverHead(r.pos+Up(r.height+1.21f),8);
            FriendlyBadge(q,r.driver!=null?r.driver.call+" · "+vehicles[r.type]:vehicles[r.type],true);
            Box(q.x-13,q.y+9,26,6,ink,.89f);Box(q.x-11,q.y+10,22*r.hp/r.max,4,blue);
        }
    }
    void IffMarks(){
        foreach(var u in actors){
            if(u==player||u.ride!=null||!u.Live&&!u.Rescue)continue;
            bool ally=u.team==side,focus=u==underSight,squad=ally&&u.squad==player.squad;
            bool reported=!ally&&u.Live&&Time.time<u.spotted;
            if(!ally){
                if(!reported||!EnemyHeadBadge(u,out var enemyPoint,out var highlighted))continue;
                EnemyBadge(enemyPoint,highlighted);
                if(sight==u&&Time.time<peekAt){
                    Box(enemyPoint.x-21,enemyPoint.y-15,42,4,ink);
                    Box(enemyPoint.x-21,enemyPoint.y-15,42*u.hp/100f,4,foeRed);
                }
                continue;
            }
            if(focus)continue;
            float dist=(u.Pos-Focus).magnitude;
            if(dist>(squad?117:64))continue;
            var at=u.Eye+Up(u.down?-.45f:.46f);
            if(!ScreenOf(at,out var q)||q.y<107)continue;
            if(!squad&&!u.down&&!FreeLine(cam.transform.position,u.Aim))continue;
            if(Abs(q.x-px)<25&&Abs(q.y-py)<26)q.y=py-32;
            if(CoversVehicleSight(q,15,13))continue;
            if(u.down){Cross(q.x,q.y,8,blue);continue;}
            FriendlyBadge(q,u.call,false);
            if(squad&&dist<31){
                Box(q.x-24,q.y-24,48,17,ink,.65f);
                Bold(u.call,q.x,q.y-16,12,blue,1);
            }
        }
        foreach(var r in fleet){
            if(r.blocked||r.Parked||r==Seat)continue;
            bool ally=r.team==side,focus=hullSight==r;
            bool reported=!ally&&!r.Empty&&Time.time<r.spotted;
            if(!ally&&!reported||ally&&focus||!focus&&!reported&&Distance(Focus,r.pos)>(r.Empty?24:126))continue;
            Vector2 q;
            if(ally){
                if(!ScreenOf(EnemyHullTop(r),out q)||q.y<109||CoversVehicleSight(q,18,20))continue;
                FriendlyBadge(q,r.driver!=null?r.driver.call+" · "+vehicles[r.type]:vehicles[r.type],false);
            }else{
                if(!EnemyHullBadge(r,out q,out bool highlighted))continue;
                EnemyBadge(q,highlighted);
            }
            Box(q.x-13,q.y+9,26,6,ink,.89f);Box(q.x-11,q.y+10,22*r.hp/r.max,4,TintOf(r.team));
        }
    }
}
