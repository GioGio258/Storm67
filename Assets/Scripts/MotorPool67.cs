using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // The numbered docks stay stable for saved UI selections and patrols. A team
    // owns a fixed supply airfield. Respawn plans follow the advancing battle line.
    readonly List<Vector3> filledPads=new List<Vector3>(12);
    readonly Vector3[] rotorBase=new Vector3[2];
    const float CrewDelay=10f;
    static Vector3 BoatDock(int t,bool escort){
        var p=t==0?(escort?XZ(-77,291):XZ(-49,276)):(escort?XZ(-269,-98):XZ(-295,-91));
        p.y=WaterY;return p;
    }
    Vector3 RearPad(int team,int bay,bool air,out float heading,FrontPlan plan=null,bool bike=false){
        Vector3 home=plan!=null?plan.bases[team]:air?InitialHQ(team):RoadBase(team);
        int first=plan?.first??FirstActive;
        Vector3 goal=SiteAt(Assault?first+bay%2:Middle(team));
        var forward=Flat(goal-home).normalized;
        var right=Y(90)*forward;
        Vector3 anchor=home+right*((bay%3-1)*10)+(air?-forward*13:forward*(bay>=5?5:-7));
        int cell=Cell(home),winner=-1;
        int cx=cell%NX,cz=cell/NX;
        float cost=1e8f;
        heading=Heading(forward);
        for(int pass=0;pass<(bike||plan!=null&&arena==1?5:3)&&winner<0;pass++){
            float reach=FrontRecovery67.SearchReach(pass);
            int grid=CeilToInt(reach*.5f);
            for(int x=Max(1,cx-grid);x<=Min(NX-2,cx+grid);x++)
            for(int z=Max(1,cz-grid);z<=Min(NZ-2,cz+grid);z++){
                int k=x+z*NX;
                if(carCost[k]==0||footCost[k]==0||footCost[k]>20)continue;
                var p=spot[k];
                float d=Flat(p-home).sqrMagnitude;
                if(d>reach*reach||d<(air?10*10:5*5)||OnDeck(p.x,p.z,out _))continue;
                bool open=plan==null?GroundZone(team,p):FrontRecovery67.LandSpawn(InTheatre(p,false),plan.mask[k],team,true,true);
                if(!air&&(!open||pass==0&&wheels[Assault?first+1:Middle(team)][k]>=INF))continue;
                float rank=Flat(anchor-p).sqrMagnitude+Max(0,Vector3.Dot(p-home,forward))*3+(RoadAt(p.x,p.z)?0:air?0:64);
                if(rank>=cost)continue;
                bool taken=false;
                foreach(var q in filledPads){
                    float radius=Distance(q,rotorBase[team])<.2f?10.6f:bike?3.6f:pass>=2?7.08f:8.54f;
                    if(Flat(q-p).sqrMagnitude<radius*radius){taken=true;break;}
                }
                if(taken)continue;
                var direction=forward;
                if(!air){
                    var next=NextTile(p,Assault?first+1:Middle(team),true,0,4);
                    if(Distance(next,p)>1&&(plan==null||StageAdmits(plan,next,team)))direction=Flat(next-p).normalized;
                }
                var rot=Y(Heading(direction));
                var ext=bike?V(.69f,.74f,1.42f):air?(pass==0?V(6.8f,3.8f,6.8f):V(3,3.4f,4.22f)):V(2.01f,1.26f,3.29f);
                if(Physics.CheckBox(p+Up(ext.y+.41f),ext,rot,Scenery,QueryTriggerInteraction.Ignore))continue;
                if(air&&Physics.CheckBox(p+Up(17),V(3,12.68f,3),rot,Scenery,QueryTriggerInteraction.Ignore))continue;
                if(!bike&&!air&&pass==0&&Physics.CheckBox(p+direction*4.74f+Up(1.66f),V(1.87f,1.02f,2.66f),rot,Scenery,QueryTriggerInteraction.Ignore))continue;
                float grade=0;
                for(int s=-1;s<=1;s+=2)for(int n=-1;n<=1;n+=2){
                    var corner=p+rot*XZ((bike?.56f:1.81f)*s,(bike?1.2f:2.78f)*n);
                    grade=Max(grade,Abs(Height(corner)-p.y));
                }
                if(grade>(pass==0?.42f:pass==1?.78f:1.4f))continue;
                winner=k;cost=rank;heading=Heading(direction);
            }
        }
        if(winner<0){
            if(plan!=null)return new Vector3(float.NaN,0,0);
            Debug.LogWarning($"S67_PAD_FALLBACK stage={stage} t={team} bay={bay} center={home}");
            winner=Nearest(anchor,true,13);
        }
        var where=spot[winner]+Up(air?.178f:.158f);
        filledPads.Add(where);
        return where;
    }
    void InitPads(int t){
        filledPads.Clear();
        if(Naval){rotorBase[t]=RotorBerth(t,false);return;}
        rotorBase[t]=RearPad(t,2,true,out _);
        var p=rotorBase[t];Pad(p.x,p.z,t);
        Physics.SyncTransforms();
    }
    float RotorCourse(Vector3 pad,int t){
        // Check the actual departure, not just the empty column over the pad.
        // Prefer a shallow turn away from a tower to moving the base itself.
        float basis=Heading(Flat(SiteAt(Middle(t))-pad)),best=basis,room=-1;
        for(int i=0;i<24;i++){
            float angle=basis+((i+1)/2)*(i%2==1?15:-15);
            var rot=Y(angle);
            var travel=rot*XZ(0,21)+Up(15.3f);
            var ext=V(2.69f,1.06f,3.85f);
            var origin=pad+Up(1.61f);
            if(Physics.CheckBox(origin,ext,rot,Scenery,QueryTriggerInteraction.Ignore))continue;
            if(!Physics.BoxCast(origin,ext,travel.normalized,out var hit,rot,travel.magnitude,Scenery,QueryTriggerInteraction.Ignore))
                return angle;
            if(hit.distance>room){room=hit.distance;best=angle;}
        }
        return best;
    }
    Vector3 FrontBoat(FrontPlan f,Rig r,out float direction){
        var home=f.bases[r.homeTeam];float best=1e8f;
        Vector3 answer=r.pad;direction=r.homeYaw;
        for(int x=-144;x<=144;x+=6)for(int z=-144;z<=144;z+=6){
            var p=V(home.x+x,WaterY,home.z+z);
            float distance=x*x+z*z;
            if(distance>=best||!InPlay(r.homeTeam,p,r)||!Sailable(p)||Soil(p.x,p.z)>WaterY-1.21f)continue;
            var aim=Flat(f.flags[1]-p).normalized;
            if(aim.sqrMagnitude<.1f)aim=Vector3.forward;
            bool busy=false;
            foreach(var previous in filledPads)if((p-previous).sqrMagnitude<14*14){busy=true;break;}
            if(busy||Physics.CheckBox(p+Up(.88f),V(2,1.15f,4.4f),Quaternion.LookRotation(aim),Scenery))continue;
            if(!Sailable(p+aim*7)||!Sailable(p-aim*6))continue;
            best=distance;answer=p;direction=Heading(aim);
        }
        filledPads.Add(answer);return answer;
    }
    Vector3 FrontAir(FrontPlan f,Rig r,out float heading){
        // Helicopters return to a real runway or flight deck across all sectors.
        if(Naval||r.Rotor){heading=r.homeYaw;return r.pad;}
        var home=f.bases[r.homeTeam];var target=f.flags[r.homeTeam];
        Vector3 forward=Flat(target-home).normalized;
        if(forward.sqrMagnitude<.1f)forward=Y(r.homeYaw)*Vector3.forward;
        heading=Heading(forward);
        // Fixed-wing aircraft use separate air lanes. Airfield service
        // remains at the original HQ; this is only the future insertion point.
        Vector3 pos=home-forward*13+Y(90)*forward*(r.automatic?-17:17);
        pos.y=Max(home.y+45,arena==0?45:82)+23+(r.automatic?21:0);
        if(TraceGround(pos,out var roof,112,176))pos.y=Max(pos.y,roof.point.y+24);
        return InTheatre(pos,true)?pos:r.pad;
    }
    IEnumerator PrepareMotorPools(){
        if(fronts==null)yield break;
        for(int phase=1;phase<fronts.Length;phase++){
            var f=fronts[phase];
            f.pads=new Vector3[fleet.Count];f.headings=new float[fleet.Count];
            for(int t=0;t<2;t++){
                filledPads.Clear();
                foreach(var r in fleet){
                    if(r.homeTeam!=t)continue;
                    float angle=r.homeYaw;
                    Vector3 place=r.Land?RearPad(t,r.id%10,false,out angle,f,r.Bike):
                        r.Boat?FrontBoat(f,r,out angle):FrontAir(f,r,out angle);
                    if(float.IsNaN(place.x)){
                        // A previous bay is only reusable if it is still in
                        // the *future* legal zone. NaN marks a deferred bay.
                        if(!r.Land||StageAdmits(f,r.pad,t)){
                            place=r.pad;angle=r.homeYaw;
                        }else if(exam)Debug.Log($"S67_PAD_DEFER stage={phase} t={t} rig={r.id}");
                    }
                    f.pads[r.id]=place;f.headings[r.id]=angle;
                    yield return null;
                }
            }
        }
    }
    void ShiftMotorPool(FrontPlan f){
        foreach(var r in fleet){
            r.searchBerthAt=0;
            if(r.id>=f.pads.Length){r.berthDeferred=r.Land;continue;}
            r.berthDeferred=float.IsNaN(f.pads[r.id].x);
            if(!r.berthDeferred){r.pad=f.pads[r.id];r.homeYaw=f.headings[r.id];}
            // An empty visible vehicle is still a vehicle in use by the world.
            // Never hide it or move its transform as a side effect of capture.
            // The next genuine respawn (or parked reserve launch) uses the plan.
        }
    }
    bool CanRestoreInFront(Rig r){
        if(!Assault||!r.Land||!frontsReady)return true;
        if(!r.berthDeferred&&GroundZone(r.homeTeam,r.pad)&&carCost[Cell(r.pad)]!=0)return true;
        // May run only on an actual respawn/deploy retry, never on the
        // capture frame. Do not spawn an alive hull until a legal bay exists.
        if(Time.time<r.searchBerthAt)return false;
        r.searchBerthAt=Time.time+2.4f+.17f*(r.id%4);
        filledPads.Clear();
        foreach(var other in fleet)if(other!=r&&other.Land&&!other.berthDeferred&&GroundZone(r.homeTeam,other.pad))
            filledPads.Add(other.pad);
        var next=RearPad(r.homeTeam,r.id%10,false,out var angle,liveFront,r.Bike);
        if(float.IsNaN(next.x)||!GroundZone(r.homeTeam,next))return false;
        r.pad=next;r.homeYaw=angle;r.berthDeferred=false;
        if(exam)Debug.Log($"S67_PAD_RECOVER stage={stage} team={r.homeTeam} rig={r.id} pos={next}");
        return true;
    }
    bool DeployReserve(Rig r)=>r.reserved||page==Page.Deploy&&r.team==side&&deployCar==r.type&&Available(r.type,side)==r;
    // A hidden launch has no hull to keep the pad clear. Wait for traffic
    // instead of materialising a piloted aircraft inside another vehicle.
    bool RotorApronClear(Rig r)=>!r.Rotor||!r.Parked||
        !Physics.CheckBox(r.pos+Up(1.63f),V(2.72f,1.54f,4.18f),Y(r.yaw),AllRigs|AllMen,QueryTriggerInteraction.Ignore);
    bool WaitingForCrew(Rig r,bool pilotAtPad=false)=>!r.blocked&&!DeployReserve(r)&&r.Empty&&r.hp>0&&r.Speed<3&&
        Distance(r.pad,r.pos)<=16&&Time.time>=r.crewReady&&(pilotAtPad||RotorApronClear(r));
    // Sea and air berths can be outside the active infantry sector. Their
    // pilots wait on the deployment roster, not on the road or in the water.
    bool QueuePilot(Unit u){
        int n=slot(u);
        int type=n==10?2:n==11?WingIndex:n==8&&arena==0?3:-1;
        if(type<0)return false;
        var craft=fleet.Find(v=>v.team==u.team&&v.type==type&&!v.reserved&&v.Empty&&!v.blocked);
        if(craft==null)return false;
        u.standby=craft;
        u.respawnAt=craft.crewReady;return true;
    }
    // During the initial grace period keep a small team beside the public
    // parking bays. They are regular soldiers, never extra units or passengers.
    // This avoids pulling defenders straight out of a visible firefight.
    void ArrangeDrivers(){
        foreach(var r in fleet){
            if(!r.Land||r.reserved||r.blocked||!r.Empty)continue;
            int index=r.id%10;
            if(index==3)index=8; // city only, keep the player's squad together
            Unit u=actors.Find(a=>a.team==r.team&&slot(a)==index&&a!=player);
            if(u!=null&&u.Live&&!u.glide&&u.ride==null&&u.standby==null&&PlaceDriver(u,r,false))continue;
            // Team sizes and bike quotas can leave the nominal slot in a
            // pilot queue. Select another active infantryman, never that pilot.
            foreach(var candidate in actors){
                if(candidate.team!=r.team||candidate==player||candidate==u||!candidate.Live||candidate.glide||
                    candidate.ride!=null||candidate.standby!=null||slot(candidate)<4)continue;
                if(PlaceDriver(candidate,r,false))break;
            }
        }
    }
    bool PlaceDriver(Unit u,Rig r,bool fresh){
        if(!r.Land||r.blocked||r.reserved||!r.Empty||!GroundZone(u.team,r.pos))return false;
        var axis=Y(r.homeYaw);
        for(int i=0;i<12;i++){
            float lateral=((i+u.id)%2==0?1:-1)*(r.width*.5f+1.36f);
            var near=r.pos+axis*XZ(lateral,(i/2%3-1)*1.9f);
            if(!GroundZone(u.team,near)||!SafeSpot(near,out var stand))continue;
            var start=stand+axis*XZ(0,(i<6?-1:1)*4.37f);
            if(!GroundZone(u.team,start)||!SafeSpot(start,out var join)||Abs(join.y-stand.y)>.85f||
               Physics.SphereCast(join+Up(1),.395f,(stand-join).normalized,out _,(stand-join).magnitude,Scenery|AllRigs,QueryTriggerInteraction.Ignore))
                join=stand;
            if(fresh)Spawn(u,join);
            else Teleport(u,join);
            u.home=u.previous=join;
            u.standby=r;u.rendezvous=stand;
            return true;
        }
        return false;
    }
    bool ApproachMotorPool(Unit u,float dt){
        Rig r=u.standby;
        if(r==null)return false;
        if(r.blocked||!r.Empty||r.team!=u.team||!GroundZone(u.team,r.pos)||Distance(u.Pos,r.pos)>12||
            Time.time>r.crewReady+.38f||u.swimming||u.glide){
            u.standby=null;u.planAt=0;return false;
        }
        if(u.target!=null&&u.target.Live)return false;
        var to=Flat(u.rendezvous-u.Pos);
        bool moving=to.sqrMagnitude>.19f;
        var look=moving?to:Flat(SiteAt(u.goal)-u.Pos);
        u.yaw=MoveTowardsAngle(u.yaw,Heading(look),dt*238);
        u.go.transform.rotation=Y(u.yaw);
        MoveMan(u,moving?Vector3.ClampMagnitude(to,1):Vector3.zero,1.64f,false,dt);
        Pose(u,dt);return true;
    }
    void DeployDriver(Unit u,Rig r){
        Spawn(u,r.pos+Up(1.3f));
        if(SendDriver(u,r,true))return;
        u.goal=CurrentFocus(u.team);
        Teleport(u,LegalReturn(Landing(HQ(u.team),u.team),u.team,u.goal));
    }
    bool JoinWaitingVehicle(Unit u){
        // Handle subsequent respawns at the vehicle itself, before choosing a
        // rally point, a squad seat or a glider. Keep the same team head count.
        foreach(var r in fleet){
            if(r.team!=u.team||!WaitingForCrew(r))continue;
            DeployDriver(u,r);return true;
        }
        if(slot(u)<4)return false;
        foreach(var r in fleet){
            if(r.team!=u.team||!r.Land||r.reserved||r.blocked||!r.Empty||r.Speed>=3||
                r.crewReady<=Time.time||r.crewReady-Time.time>3.25f||Distance(r.pos,r.pad)>9||
                actors.Exists(a=>a.Live&&a.standby==r)||ClosestFoe(r.pos,u.team,14)!=null)continue;
            if(!PlaceDriver(u,r,true))continue;
            u.goal=CurrentFocus(u.team);return true;
        }
        return false;
    }
    void FleetDispatch(){
        foreach(var u in actors){
            var r=u.standby;
            if(r==null||r.Land||u.Live||u.lives!=0||Time.time<u.respawnAt)continue;
            u.standby=null;
            // When a player already took it, normal deployment picks up the pilot.
            if(r.team!=u.team||!WaitingForCrew(r))continue;
            DeployDriver(u,r);
        }
        foreach(var r in fleet){
            if(!WaitingForCrew(r))continue;
            Unit candidate=null;float best=1e8f;
            foreach(var u in actors){
                if(u.team!=r.team||u==player||!u.Live||u.ride!=null||u.glide||u.cable!=null||u.down||u.swimming)continue;
                float d=Distance(u.Pos,r.pos);
                if(u.standby!=null&&u.standby.Empty&&!u.standby.blocked){
                    if(u.standby==r&&d<=12){candidate=u;break;}
                    if(Time.time<u.standby.crewReady+.38f)continue;
                }
                // Prefer the unit waiting at base. Never remove a visible soldier
                // from combat beside the local player to fill an empty vehicle.
                if(d>14&&(u.lastHurt>Time.time-2.5f||u.target!=null&&u.target.Live&&Distance(u.target.Pos,u.Pos)<12||
                   player.Live&&(Distance(Focus,u.Pos)<31||Distance(Focus,u.Pos)<115&&ScreenOf(u.Aim,out _)&&FreeLine(cam.transform.position,u.Aim))))continue;
                float score=d+(u.squad==player.squad&&u.team==side?100:0)+(u.assisting!=null?80:0);
                if(score<best){best=score;candidate=u;}
            }
            if(candidate!=null)SendDriver(candidate,r);
        }
    }
    bool SendDriver(Unit u,Rig r,bool pilotAtPad=false){
        if(!WaitingForCrew(r,pilotAtPad)||!Board(u,r))return false;
        botBoardings++;r.automatic=true;
        u.goal=Assault?FirstActive+(slot(u)%2):Middle(u.team);
        u.planAt=Time.time+Random.Range(3f,6f);
        u.target=null;u.stuck=u.outTime=0;
        if(exam&&botBoardings<=24)Debug.Log($"S67_CREW team={r.team} id={r.id} age={Time.time-r.crewReady+CrewDelay:F2} at={r.pos}");
        return true;
    }
}
