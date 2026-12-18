using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    int brains,botShots,botShifts,botGrounds,aidActs,botBoardings,stuckCount;
    int slot(Unit a)=>a.id%teamSize;
    void FirstWave(){
        foreach(var u in actors){
            if(u==player||QueuePilot(u))continue;
            int k=slot(u);
            int mid=Middle(u.team);
            // The wreck is an independent fifth objective. Stagger a small island detachment
            // from opposite sides and let it travel in the same canopies as the player.
            if(WreckFlag>=0&&k>=9&&k%6==3){
                int pointId=WreckFlag;
                var wreck=SiteAt(pointId);
                var approach=wreck+XZ(-30+6*(k/6),Sign(u.team)*(74+2*(k/6)));
                bool clear=SkyApproach(u,pointId,approach,out var pad);
                GliderSpawn(u,approach,clear?pad:wreck);u.goal=pointId;
                if(exam)Debug.Log($"S67_ARRIVAL team={u.team} id={u.id} clear={clear} from={approach} to={u.touchdown}");
                u.planAt=Time.time+14.68f;
                continue;
            }
            int goal=Assault?k%2:arena==0?(k%3==0?HomeFlag(u.team):mid):k%3==0?1:k%3==1?2:3;
            Vector3 point=Assault&&u.team==1&&k%3!=0?SiteAt(goal):Entry(goal,u.team);
            if(NavalHome(u.team)&&(k==1||k==2||k%5==0))point=HQ(u.team);
            point=SplitStart(u,goal,point);
            Spawn(u,Landing(point,u.team,.86f,6.38f,false));
            u.goal=goal;
            u.planAt=Time.time+(Assault?Random.Range(.7f,3):Random.Range(6f,12.5f));
        }
        ArrangeDrivers();
    }
    // Large waves take reachable side streets near their marked rally.
    // Avoid spawning in a closed sector, under a ramp or inside the capture radius.
    Vector3 SpreadJoin(Unit u,int target,Vector3 pad){
        if(!Assault||teamSize<=12||slot(u)<4)return pad;
        var dest=SiteAt(target);
        Vector3 inward=Flat(dest-pad).normalized;
        float offset=slot(u)%3==0?0:((slot(u)+u.lives)%2==0?1:-1)*Min(teamSize,24);
        if(offset==0)return pad;
        for(int step=0;step<3;step++){
            var at=pad+Vector3.Cross(Vector3.up,inward)*offset+inward*(u.team==0?8:0);
            at.y=Height(at);
            int i=Nearest(at,false,5);
            var p=spot[i];
            if(footCost[i]!=0&&footCost[i]<=25&&feet[target][i]<INF&&GroundZone(u.team,p)&&
               Distance(p,dest)>25&&Distance(p,pad)<30&&!Wet(p)&&ClosestFoe(p,u.team,17.4f)==null)
                return p;
            offset*=-.71f;
        }
        return pad;
    }
    void BotReturn(Unit u){
        int k=slot(u);
        if(JoinWaitingVehicle(u)||SquadRide(u))return;
        int target=Plan(u);
        var dest=SiteAt(target);
        Vector3 spawn=HQ(u.team);float best=Distance(spawn,dest);
        foreach(var a in sites){
            if(a.owner!=u.team||a.Hot||Abs(a.balance)<.84f)continue;
            if(Assault)continue;
            float d=Distance(a.pos,dest)+Random.Range(1.74f,12.47f);
            if(d<best){best=d;spawn=a.pos;}
        }
        if(ForwardPoint(target,u.team,out var forward)&&Distance(forward,dest)<best+6){
            spawn=SpreadJoin(u,target,forward);best=Distance(spawn,dest);frontJoins++;
        }
        if(k<4)foreach(var other in actors){
            if(other==u||other.team!=u.team||other.squad!=u.squad||!other.Live||other.swimming||other.ride!=null||other.lastHurt+4.4f>Time.time||other.Pos.y>Height(other.Pos)+.619f)continue;
            float d=Distance(other.Pos,dest);
            if(d<best&&GroundZone(u.team,other.Pos)&&ClosestFoe(other.Pos,u.team,14.74f)==null){spawn=other.Pos;best=d;}
        }
        var relay=SquadRelay(u);
        if(relay!=null&&Distance(KitPoint(relay),dest)<best+4)spawn=KitPoint(relay);
        var landing=LegalReturn(RegisteredLanding(spawn,u.team),u.team,target);
        if(!SendGlider(u,landing,target))Spawn(u,landing);
        u.goal=target;u.planAt=Time.time+4;
    }
    int Plan(Unit a){
        if(a.team==side&&a.squad==player.squad&&order>=0&&Time.time<orderTime&&!sites[order].closed)return order;
        int chosen=CurrentFocus(a.team);
        float top=-1e9f;
        bool pilot=a.ride!=null&&a.ride.Air;
        int team=a.team;
        if(a.ride!=null&&a.ride.Boat)return Assault?chosen:WreckFlag;
        if(WreckFlag>=0&&a.ride==null&&slot(a)>=9&&slot(a)%6==3){
            var wreck=sites[WreckFlag];
            if(wreck.owner!=team||wreck.Hot||wreck.bodies[team]<=1)return WreckFlag;
        }
        foreach(var s in sites){
            if(s.closed)continue;
            int k=s.id;
            int due=0;
            foreach(var u in actors)if(u!=a&&u.team==team&&u.Live&&u.goal==k)due++;
            float dist=Distance(a.Pos,s.pos);
            bool mine=s.owner==team;
            float none=Max(0,due-teamSize*.258f);
            float score=(mine?(s.Hot?76:12):s.owner<0?88:82)-dist*.264f+Random.Range(-6f,7f)-due*3.48f-none*5.31f;
            if(mine&&!s.Hot&&s.bodies[team]>=2)score-=23;
            if(s.Hot)score+=17;
            if(pilot)score+=s.bodies[1-team]*13;
            if(k==Middle(team)&&!Assault)score+=9;
            if(k==a.goal)score+=9;
            if(a.id%4==k%4)score+=6;
            if(a.ride!=null&&a.ride.Land&&wheels[k][Nearest(a.Pos,true,3)]>=INF)score-=80;
            if(dist<8&&s.owner!=team)score+=34;
            if(score>top){top=score;chosen=k;}
        }
        return chosen;
    }
    void FindEnemy(Unit a){
        brains++;
        float alert=challenge==0?1.26f:challenge==2?.774f:1;
        a.thinkAt=Time.time+Random.Range(.13f,.256f)*alert;
        bool motor=a.ride!=null;
        float range=motor?a.ride.Wing?158:104:a.role==3?91:68;
        range*=Lerp(1,.79f,seaMist);
        float closest=range*range;
        Vector3 origin=motor?a.Pos+Up(a.ride.Air?1.42f:a.ride.height*.96f):a.Eye;
        var forward=Y(a.yaw)*Vector3.forward;
        Unit pick=null;
        foreach(var u in actors){
            if(u.team==a.team||!u.Live||Time.time<u.invulnerable||u.ride!=null&&!u.Driver&&u.ride.driver!=null)continue;
            if(u.ride!=null&&!u.ride.Air&&!motor&&((a.role!=0&&a.role!=2)||a.tools<=0||Time.time<a.toolAt))continue;
            var delta=u.Aim-origin;
            float d=delta.sqrMagnitude;
            if(d>range*range||d<.11f)continue;
            if(motor&&a.ride.Wing&&Vector3.Dot(delta.normalized,forward)<.24f)continue;
            bool exposed=u.spotted>Time.time||u==a.target||a.lastEnemy==u&&Time.time-a.lastHurt<2.8f;
            if(!exposed&&!motor&&d>21*21&&Vector3.Dot(delta.normalized,forward)<-.17f)continue;
            if(u.ride!=null&&!motor&&a.role!=2)d*=1.68f;
            if(u==a.target)d*=.69f;
            if(u==a.lastEnemy)d*=.71f;
            if(d>=closest||!ClearSight(origin,u.Aim))continue;
            closest=d;pick=u;
        }
        RadioContact(a,pick,origin);
        if(pick!=a.target){
            a.target=pick;
            a.aimAt=Time.time+Random.Range(.194f,.614f)*alert;
            a.nextDodge=Time.time+Random.Range(.251f,1.58f);
            a.sideStep=Random.value>.5f?1:-1;
            a.bracing=Random.value<.32f;
        }
    }
    readonly ActorCells67 actorCells=new ActorCells67();
    bool actorFrame;
    void UpdateActorCell(Unit a){
        if(!actorFrame)return;
        var p=a.Live?a.Pos:default;
        actorCells.Put(a.id,p.x,p.z,a.Live);
    }
    void BrainFrame(float dt){
        if(exam&&freezeAI)return;
        FleetDispatch();
        ObserveTraffic();
        actorFrame=actors.Count>=32&&actors.Count<=ActorCells67.Limit;
        if(actorFrame){
            actorCells.Clear();
            foreach(var a in actors)UpdateActorCell(a);
        }
        try{
            foreach(var a in actors)if(a!=player){
                StepBrain(a,dt);
                // Earlier units have already moved this frame. Later queries
                // see their live position exactly as in the original scan.
                UpdateActorCell(a);
            }
        }finally {actorFrame=false;}
        botFrames++;
    }
    void StepBrain(Unit a,float dt){
        if(!a.Live){
            if(!a.down&&Time.time>=a.respawnAt)BotReturn(a);
            return;
        }
        if(BotBoundary(a,dt))return;
        if(a.cable!=null){StepCable(a,dt);return;}
        if(BotEmbark(a,dt))return;
        if(Time.time>=a.planAt||a.goal<0||sites[a.goal].closed){
            a.planAt=Time.time+Random.Range(3.43f,6.53f);
            int old=a.goal;a.goal=Plan(a);
            if(a.goal!=old){a.path=default;a.stuck=0;botShifts++;}
        }
        if(Time.time>=a.thinkAt||a.target!=null&&!a.target.Live)FindEnemy(a);
        if(a.ride!=null){
            if(!a.Driver&&a.ride.driver!=player&&a.ride.Land&&a.ride.Speed<4.2f&&Distance(a.Pos,SiteAt(a.goal))<15.7f)
                Leave(a,true);
            return;
        }
        if(!ApproachMotorPool(a,dt))BotMarch(a,dt);
    }
    Vector3 Separation(Unit a,Vector3 desired){
        Vector3 away=default;
        var here=a.Pos;
        var lateral=Vector3.Cross(Vector3.up,desired);
        void Add(Unit other){
            if(other==a||!other.Live)return;
            var d=other.Pos-here;
            if(Abs(d.y)>2.05f)return;
            d.y=0;float sq=d.sqrMagnitude;
            if(sq>18)return;
            bool nearFriend=a.team==other.team&&other.ride==null;
            float r=other.ride!=null?3.71f:other==player?2.25f:nearFriend?2.5f:1.7f;
            if(sq<r*r){
                if(sq<.000001f)away+=Y(a.id*137.51f)*XZ(1,0);
                else away-=d.normalized*(r-Sqrt(sq))*(nearFriend?.82f:.88f);
            }
            // Predict a queue before reaching it. Use a consistent side when exactly aligned.
            if(nearFriend&&sq>1.9f&&Vector3.Dot(d,desired)>1.34f){
                float cross=Vector3.Dot(d,lateral);
                if(Abs(cross)<1.5f)away+=lateral*(Abs(cross)<.08f?(a.id%2==0?1:-1):-Mathf.Sign(cross))*
                    (.45f-.29f*Abs(cross))*Clamp01((18-sq)/8);
            }
        }
        if(actorFrame){
            ulong mask=actorCells.Nearby(here.x,here.z,4.243f);
            while(mask!=0)Add(actors[ActorCells67.Pop(ref mask)]);
        }else foreach(var other in actors)Add(other);
        return Vector3.ClampMagnitude(desired+Vector3.ClampMagnitude(away,.92f),1);
    }
    void BotMarch(Unit a,float dt){
        if(a.cable!=null){StepCable(a,dt);return;}
        bool muster=MusterSteer(a,out var musterDirection);
        if(!muster&&RouteByCable(a,dt))return;
        int k=a.goal;
        Vector3 p=a.Pos;
        var site=sites[k];
        float dist=Distance(p,site.pos);
        
        bool contest=CountsAt(site,a);
        var toZone=Flat(site.pos-p);
        var patrol=a.route;
        bool arrived=patrol.held==k&&patrol.heldLife==a.lives&&patrol.heldFront==frontRevision;
        if(!arrived&&contest){
            patrol.held=k;patrol.heldLife=a.lives;patrol.heldFront=frontRevision;
            patrol.watchAt=Time.time+1.5f+.27f*(a.id%5);
        }
        bool watching=!muster&&Assault&&teamSize>12&&a.team==1&&slot(a)%3==2&&site.owner==1&&
            arrived&&Time.time>=patrol.watchAt&&site.bodies[1]>Max(5,site.bodies[0]+2)&&
            dist<20.5f&&dist>1&&Abs(site.pos.y-p.y)<3.15f;
        Vector3 dir=musterDirection;
        bool recover=WakeFrontRoutes&&!contest&&!muster&&Time.time<a.sectorSteerUntil;
        bool planned=muster||watching||recover&&FrontWalk(a,k,out dir)||SeparateApproach(a,contest,out dir);
        if(!planned&&!(WakeFrontRoutes&&!contest&&FrontWalk(a,k,out dir))){
            Vector3 flank=Y(a.id*137.56f)*XZ(2+a.id%6,0);
            var end=site.pos+flank;
            var next=NextTile(p,k,false,Sin(a.id)*2.817f,1);
            dir=WakeFrontRoutes&&!GroundZone(a.team,next)&&GroundZone(a.team,p)?Vector3.zero:Flat(next-p).normalized;
            if(dist<11&&InFlag(site,end)&&FreeLine(a.Aim,end+Up(1)))dir=Flat(end-p).normalized;
            if(contest&&Distance(p,end)<1.86f)dir=Vector3.zero;
        }
        float desired=muster?5.1f:a.swimming?4.7f:contest?3.7f:6.14f+Sin(a.id*31.4f)*.38f;
        bool leap=false;
        Unit aid=null;
        if(!a.swimming&&!a.glide&&a.role==1){
            aid=FindDown(a,a.role==1?12.476f:4.7f);
            if(aid!=null){
                if(a.assisting!=aid)a.helpTime=0;
                a.assisting=aid;
                dir=Flat(aid.Pos-p).normalized;desired=6.57f;
                if(Distance(aid.Pos,p)<2.57f){
                    dir=default;a.helpTime+=dt;
                    if(a.helpTime>(a.role==1?.819f:1.591f)){aidActs++;Revive(aid,a,a.role==1?50:79);a.helpTime=0;}
                }else a.helpTime=0;
            }else a.helpTime=0;
        }
        Vector3 facing=dir.sqrMagnitude>.061f?dir:toZone.normalized;
        a.duck=false;
        if(!a.swimming&&!a.glide&&a.target!=null&&a.target.Live){
            var v=a.target.Aim-a.Eye;float range=v.magnitude;
            facing=Flat(v).normalized;
            a.pitch=-Asin(Clamp(v.normalized.y,-1,1))*Rad2Deg;
            if(aid==null&&(!muster||range<22)){
                if(Time.time>a.nextDodge){
                    a.nextDodge=Time.time+Random.Range(.71f,2.38f);
                    a.sideStep=-a.sideStep;a.bracing=Random.value<.285f;
                }
                var cross=Vector3.Cross(Vector3.up,facing)*a.sideStep;
                bool pressing=Assault&&a.team==0&&!contest&&dist<24;
                if((range<19&&!pressing)||contest){
                    dir=Vector3.ClampMagnitude(dir*.32f+cross*.82f+(range<7?-facing*.652f:default),1);
                    if(!muster&&contest&&dist>site.radius-2)dir=toZone.normalized;
                    desired=3.138f;
                }else dir=Vector3.ClampMagnitude(dir+cross*.324f,1);
                if(a.bracing&&range>14&&Time.time>=a.boost&&(contest||a.hp<42)){a.duck=true;desired=2.721f;}
            }
            if(Time.time>=a.aimAt&&Time.time>=a.fireAt&&a.recharge==0&&range>0&&ClearSight(a.Eye,a.target.Aim)){
                float err=(a.role==3?.0172f:a.role==2?.043f:.0346f);
                err*=challenge==0?1.295f:challenge==2?.743f:1;
                float miss=Clamp(.256f+range*err,.21f,4.782f);
                if(a.target.ride!=null)miss*=1.381f;
                var aim=(v+Random.insideUnitSphere*miss).normalized;
                if(a.target.ride!=null&&(a.role==2||a.role==0)&&a.tools>0&&Time.time>=a.toolAt)UseHeavy(a,aim);
                else CastPulse(a,aim);
                botShots++;
                if(range>9&&range<41&&a.tosses>0&&Time.time>a.orbAt&&Random.value<.116f){
                    Orb(a,(v+Up(range*(range*.0098f-.144f))+Random.insideUnitSphere*2.9f).normalized);
                }
            }
        }else a.pitch=Lerp(a.pitch,0,dt*6.7f);
        // Keep a perimeter when defenders outnumber visitors at a single open flag.
        // Fall back to the flag immediately if the garrison thins out.
        if(watching&&aid==null&&WakeFrontRoutes){
            // An oversized Wake garrison holds distinct approach pads. A
            // forced tangential patrol used to pile up at the same rail.
            dir=default;
            if(a.route.stop>0&&a.route.stage==frontRevision&&GroundZone(a.team,spot[a.route.stop])){
                var pad=spot[a.route.stop];var to=Flat(pad-p);
                if(to.sqrMagnitude>2.4f&&to.sqrMagnitude<82&&FreeLine(a.Eye,pad+Up(.84f)))dir=to.normalized;
            }
            desired=2.6f;
            if(a.target==null&&toZone.sqrMagnitude>.5f)facing=-toZone.normalized;
        }else if(watching&&aid==null){
            if(dist<15.71f)dir=-toZone.normalized;
            else if(dist>19.11f)dir=toZone.normalized;
            else dir=Vector3.Cross(Vector3.up,toZone.normalized)*(slot(a)%2==0?.33f:-.33f);
            desired=3.63f;
            if(a.target==null)facing=-toZone.normalized;
        }else if(!muster&&aid==null)RestAtWall(a,k,dist,ref dir,ref desired);
        if(Time.time>=a.gadgetAt&&a.role!=2&&!a.swimming&&!a.glide){
            if(a.role==1&&(a.hp<57||aid!=null)||a.role==3&&dist<38||a.role==0&&a.target!=null&&dist>13&&dist<44&&Land(p+dir*6))
                Talent(a);
        }
        if(a.role==2)BotGameMine(a);
        if(a.role==2&&a.target!=null&&a.hp<48&&Time.time>=a.gadgetAt&&contest){
            Talent(a);if(a.gadgetAt<Time.time)a.gadgetAt=Time.time+2;
        }
        if(a.role==2&&a.target==null&&Time.time>a.gadgetAt&&Time.time>=nextEngineerLook[a.team]){
            nextEngineerLook[a.team]=Time.time+.143f;
            var span=ForRepair(a,false);
            if(span!=null&&span.ruin){RepairWay(a,span);nextEngineerLook[a.team]=Time.time+23;}
        }
        if(Time.time>=a.progressAt){
            bool traveling=WakeFrontRoutes&&!muster&&!contest&&!watching&&!a.glide&&aid==null&&
                (a.target==null||!a.target.Live)&&dir.sqrMagnitude>.24f;
            if(a.frontProgress.Circling(k,frontRevision,a.lives,Time.time,p.x,p.z,traveling)){
                a.sectorSteerUntil=Time.time+4.3f+.15f*(a.id%5);
                a.detour=a.route.refresh=a.route.retry=0;a.route.at=-1;a.route.goal=-1;
                a.stuck=0;frontRecoveries++;
            }
            a.progressAt=Time.time+.571f;
            float progress=Distance(p,a.previous);
            if(!watching&&progress<.477f&&dir.sqrMagnitude>.24f&&!contest&&!a.glide&&aid==null)a.stuck+=.572f;else a.stuck=0;
            if(a.stuck>.97f){
                a.avoid=Y(a.id%2==0?77:-77)*dir;a.detour=Time.time+.517f;leap=true;
                if(a.route.at>=0&&a.stuck<1.48f){
                    // Give the next search a concrete point to bypass instead of
                    // repeating the same failed corner with another side step.
                    a.route.obstacle=a.route.cells[a.route.at];a.route.bypassUntil=Time.time+6.6f;
                    a.route.refresh=0;a.route.retry=0;a.route.turns++;
                }
                if(a.stuck>3.97f){
                    stuckCount++;a.route.turns++;a.route.refresh=0;a.route.retry=0;
                    if(a.route.turns>=4||sites[k].closed)a.goal=Plan(a);
                    a.stuck=0;a.detour=Time.time+1.267f;
                    a.avoid=Flat(spot[Nearest(p+Y(a.id)*XZ(4,0))]-p).normalized;
                }
            }
            a.previous=p;
        }
        if(Time.time<a.detour&&(!recover||!planned))dir=a.avoid;
        if(!contest&&a.target==null&&dir.sqrMagnitude>.31f&&Time.time>a.boost&&Physics.Raycast(p+Up(.624f),dir,1.19f,Scenery)){
            leap=!Physics.Raycast(p+Up(1.734f),dir,1.28f,Scenery);
        }
        // Scoring on the boulevard does not end an assigned trip down to the tunnel.
        if(!muster&&a.target==null&&aid==null&&arena==1){
            if(SeekDrainCable(a,k,ref dir)){
                if(a.cable!=null)return;
                desired=6.21f;facing=dir;leap=false;
            }else if(!contest&&ToDrain(a,k,ref dir,ref leap)){desired=6.43f;facing=dir;}
        }
        if(!a.glide){
            if(!a.swimming)dir=recover&&planned?Vector3.Lerp(dir,Separation(a,dir),.45f):Separation(a,dir);
            else if(!exam||!referenceRoute)dir=Vector3.Lerp(dir,Separation(a,dir),.56f);
        }
        if(a.glide){
            var target=a.hasExit?a.touchdown:site.pos;
            dir=Vector3.ClampMagnitude(Flat(target-p)*.308f,1);
            facing=dir;
        }else if(!muster&&!contest&&(!recover||!planned)&&StepOffRoof(a,k,ref dir,ref desired,ref leap))facing=dir;
        float targetYaw=facing.sqrMagnitude>.01f?Heading(facing):a.yaw;
        a.yaw=MoveTowardsAngle(a.yaw,targetYaw,dt*396);
        a.go.transform.rotation=Y(a.yaw);
        MoveMan(a,dir,desired,leap,dt);
        float d2=(p-Focus).sqrMagnitude;
        bool vanish=a.team==side&&d2<.96f&&player.Live;
        if(a.rig.gameObject.activeSelf==vanish)a.rig.gameObject.SetActive(!vanish);
        if(d2<74*74||Time.time>a.animAt){
            Pose(a,d2<74*74?dt:dt*3);
            a.animAt=Time.time+(d2<74*74?0:.074f);
        }
    }
    void DriveAI(Rig r,ref float gas,ref float turn,ref float up,ref bool brake){
        var a=r.driver;
        if(a==null||a.goal<0)return;
        Vector3 dst=SiteAt(a.goal);
        float dist=Distance(r.pos,dst);
        if(r.Wing){
            WingPatrol(r,dst,ref gas,ref turn,ref up);return;
        }
        if(r.Rotor){
            float t=Time.time*.129f+r.id;
            dst+=XZ(29*Cos(t),29*Sin(t));
            RotorPilot(r,dst,t,ref gas,ref turn,ref up,ref brake);return;
        }else if(r.Boat){
            Patrol(r,ref gas,ref turn,ref brake);a.yaw=r.yaw;return;
        }else{
            dst=NextTile(r.pos,a.goal,true,Sin(a.id)*1.49f,3);
            bool overDrain=Drain(a.goal)&&UpperLane(r.pos)&&dist<11.38f;
            bool endOfRoad=dist<15.73f&&dist>7.93f&&Distance(dst,r.pos)<1.86f;
            if(overDrain||endOfRoad){
                brake=true;
                if(r.Speed<1.6f&&a.target==null&&sites[a.goal].owner!=a.team){
                    // Continue on foot if the roadway ends at a covered objective.
                    if(Leave(a)){a.planAt=Time.time+7.13f;a.progressAt=0;r.automatic=false;return;}
                }
            }
            if(dist<8.441f){
                brake=true;
                if(dist<6.12f&&a.target==null&&sites[a.goal].owner==a.team){
                    a.planAt=0;
                }
            }
        }
        Vector3 dir=Flat(dst-r.pos);
        float diff=DeltaAngle(r.yaw,Heading(dir));
        a.yaw=r.yaw;
        turn=Clamp(diff/(r.Land?32:44),-1,1);
        gas=Abs(diff)>82?0:Abs(diff)>41?.249f:r.Heavy?.791f:.594f;
        if(r.Land&&!brake&&dir.magnitude<1.6f)gas=.238f;
        if(Abs(diff)>43&&r.Speed>6)brake=true;
        if(Time.time<r.reverse&&r.Land){gas=-.581f;turn=diff>=0?-1:1;brake=false;}
        if(!r.Land||brake||dist<9)return;
        if(Time.time>a.progressAt){
            a.progressAt=Time.time+1.236f;
            if(Distance(r.pos,a.previous)<1.17f)a.stuck+=1.24f;else a.stuck=0;
            a.previous=r.pos;
            if(a.stuck>2.3f)r.reverse=Time.time+.833f;
            if(a.stuck>=6){
                botGrounds++;a.stuck=0;r.automatic=false;Leave(a,true);
            }
        }
    }
    readonly Vector3[][] seaTrack={
        new[]{XZ(5,262),XZ(71,254),XZ(133,265),XZ(210,280),XZ(270,215),XZ(293,110),XZ(322,36),XZ(333,-87),XZ(349,-207),XZ(360,-323),XZ(327,-364),XZ(229,-344),XZ(118,-305),XZ(20,-268),XZ(-110,-226),XZ(-236,-195),XZ(-344,-125),XZ(-430,-20),XZ(-459,80),XZ(-441,162),XZ(-330,163),XZ(-298,99),XZ(-225,73),XZ(-141,71),XZ(-56,81),XZ(-32,53),XZ(-105,29),XZ(-166,36),XZ(-230,102),XZ(-218,204),XZ(-246,313),XZ(-215,350),XZ(-129,348)},
        new[]{XZ(-351,-75),XZ(-437,7),XZ(-460,117),XZ(-413,167),XZ(-330,161),XZ(-306,96),XZ(-226,77),XZ(-141,72),XZ(-56,81),XZ(-32,53),XZ(-105,29),XZ(-166,36),XZ(-234,86),XZ(-306,143),XZ(-386,181),XZ(-443,140),XZ(-461,42),XZ(-432,-38),XZ(-369,-76),XZ(-311,-97)}
    };
    void Patrol(Rig r,ref float gas,ref float turn,ref bool brake){
        var path=seaTrack[r.team];
        if(Time.time<r.reverse){gas=-.38f;turn=.49f;return;}
        Vector3 delta=path[r.route]-Flat(r.pos);
        if(delta.sqrMagnitude<38){
            r.route=(r.route+1)%path.Length;
            delta=path[r.route]-Flat(r.pos);
        }
        // Slow for hairpins, and lead the helm by the inertia of the hull.
        float angle=DeltaAngle(r.yaw,Heading(delta));
        turn=Clamp((angle-r.turnSpeed*.22f)/23,-1,1);
        float speed=Min(21,5.6f+delta.magnitude*.28f);
        if(Abs(angle)>32)speed=Abs(angle)>64?2.16f:5.86f;
        gas=speed/throttle[r.type];brake=r.speed>speed+1.42f;
        if(Time.time<r.reverse){gas=-.263f;turn=-turn;brake=false;}
    }
}
