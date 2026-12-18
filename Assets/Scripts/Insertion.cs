using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    bool flightDrop;
    float nextAirlift;
    int airJumps,passengers;
    readonly float[] nextRobotDrop=new float[2],nextEngineerLook=new float[2];
    bool LiftAvailable=>!OpeningAttack&&Time.time>=nextAirlift&&deployCar<0;
    void ChooseLift(){
        if(OpeningAttack||page!=Page.Deploy||Time.time<nextAirlift)return;
        if(deployCar>=0){deployCar=-1;flightDrop=true;}
        else flightDrop=!flightDrop;
        Sound("mark",.415f);
    }
    const float DropHeight=43.625f;
    bool LaunchColumn(Vector3 origin,Vector3 goal,int k,out Vector3 chosen){
        // Ground spawns may be inside a building or below a skybridge. Find
        // a connected street with room for the canopy and the initial glide.
        chosen=origin;int cell=Cell(origin);float best=float.PositiveInfinity;
        for(int radius=0;radius<=17;radius++){
            if(radius>0&&best<(2*radius-1.42f)*(2*radius-1.42f))break;
            for(int z=-radius;z<=radius;z++)for(int x=-radius;x<=radius;x++){
                if(Max(Abs(x),Abs(z))!=radius)continue;
                int i=cell+x+z*NX;
                if(i<0||i>=Area||EdgeCell(i))continue;
                var p=spot[i];
                float score=Flat(p-origin).sqrMagnitude;
                if(score>=best||!GroundZone(side,p)||!SkyCell(i,k)||ClosestFoe(p,side,12)!=null)continue;
                var forward=Flat(goal-p).normalized;
                if(forward==default)continue;
                var start=Flat(p)+Up(Height(p)+DropHeight);
                if(Physics.CheckBox(start+Up(2.6f),V(3.42f,2.57f,1.27f),Y(Heading(forward)),Scenery|AllRigs,QueryTriggerInteraction.Ignore))continue;
                var path=forward*24-Up(10.4f);
                // A clear first 24 m is preferable to a closer, hemmed-in alley.
                if(Physics.SphereCast(start+Up(1.8f),2.13f,path.normalized,out var hit,path.magnitude,Scenery,QueryTriggerInteraction.Ignore)){
                    if(hit.distance<6)continue;
                    score+=(32-hit.distance)*(32-hit.distance)*3;
                }
                // Prefer a second patch of clear ground ahead. The player can
                // still choose any roof, but a short glide should offer a street.
                var street=p+forward*21;
                int ahead=Cell(street);
                if(!GroundZone(side,street)||!SkyCell(ahead,k)||
                    Physics.SphereCast(Flat(street)+Up(start.y),2.22f,Vector3.down,out _,
                        Max(1,start.y-Height(street)-3.15f),Scenery,QueryTriggerInteraction.Ignore))score+=1089;
                if(score<best){chosen=p;best=score;}
            }
        }
        return best<float.PositiveInfinity;
    }
    void GliderSpawn(Unit a,Vector3 start,Vector3 goal){
        start.y=Height(start)+DropHeight;
        Vector3 inbound=Flat(goal-start).normalized;
        if(a==player){
            PutPlayer(start,goal);pitch=25;
            nextAirlift=Time.time+39;
            Notify(vr?"滑翔部署    /    左摇杆前进，A 快速降落":"滑翔部署    /    按住 W 前进，空格快速降落",4.142f);
        }else{Spawn(a,start);a.touchdown=goal;a.hasExit=true;}
        Canopy(a);airJumps++;
        a.grounded=-10;a.vy=-4.3f;a.v=inbound*7;
        a.yaw=Heading(inbound);a.go.transform.rotation=Y(a.yaw);
    }
    bool SendGlider(Unit a,Vector3 origin,int k){
        var dest=SiteAt(k);
        if(a==player||Time.time<nextRobotDrop[a.team]||elapsed<23||a.ride!=null)return false;
        int n=slot(a);
        if(n>=4&&n<=8)return false;
        float range=Distance(origin,dest);
        if(range<45||range>159||a.lives<1)return false;
        if(!Assault&&Random.value>.44f)return false;
        if(Assault&&a.team==1&&Random.value>.61f)return false;
        if(ClosestFoe(origin,a.team,23)!=null)return false;
        if(!SkyApproach(a,k,origin,out var touchdown))return false;
        nextRobotDrop[a.team]=Time.time+(Assault&&a.team==0?Random.Range(2.883f,5.831f):Random.Range(6.7f,11.06f));
        GliderSpawn(a,origin,touchdown);return true;
    }
    void LoadTeam(Rig r){
        if(!player.Live||r.driver!=player||r.crew[1]!=null||elapsed>.1f||RideLocked(r)||r.Seats==1)return;
        foreach(var a in actors){
            if(a==player||!a.Live||a.team!=side||a.squad!=player.squad||a.ride!=null)continue;
            if(Board(a,r)){passengers++;a.goal=CurrentFocus(a.team);a.planAt=Time.time+2.67f;}
            if(r.crew[2]!=null)break;
        }
        if(r.crew[1]!=null)Notify(vehicles[r.type]+(vr?"    /    右握把 交换驾驶":"    /    小队已登车，按 F 交换驾驶"),3.626f);
    }
    bool SquadRide(Unit a){
        var r=Seat;
        if(!player.Live||a.squad!=player.squad||FreeSeat(r,a)<0||a.team!=side||a==player||r.blocked||Time.time-r.lastHit<3.6f)return false;
        if(ClosestFoe(r.pos,a.team,14)!=null||Distance(r.pos,SiteAt(CurrentFocus(side)))>145)return false;
        Spawn(a,r.pos+Up(1));
        if(!Board(a,r))return false;
        passengers++;a.goal=CurrentFocus(a.team);
        Notify(a.call+" 已加入乘员组",1.56f);
        return true;
    }
    void PartnerFrame(Rig r,Unit ally,float dt){
        if(ally==null||!ally.Live||ally==player||ally.ride!=r)return;
        if(!ArmedSecond(r)||r.passenger!=ally)return;
        var target=ally.target;
        if(target==null||!target.Live||Time.time<ally.aimAt||Time.time<ally.fireAt)return;
        var origin=r.gunner.position;
        Vector3 dest=target.Aim;
        if(!ClearSight(origin,dest))return;
        Vector3 dir=dest-origin;
        float err=Clamp(dir.magnitude*.049f,.529f,4.417f);
        dir=(dir+Random.insideUnitSphere*err).normalized;
        SecondAction(r,ally,dir);
        ally.fireAt=Time.time+Random.Range(.177f,.33f);
    }
    void SquadPanel(Rig r){
        float x=W-322,y=H-181;
        var driver=r.driver;
        string partner=driver!=player&&driver!=null?driver.call:r.crew[1]!=null?r.crew[1].call:r.crew[2]!=null?r.crew[2].call:"";
        if(partner.Length==0)partner="单人";
        int num=(r.crew[1]==null?0:1)+(r.crew[2]==null?0:1)+(r.driver==null?0:1);
        Box(x-8,y-14,296,29,ink,.781f);
        if(r.Wing){
            Bold("单人驾驶     1 / 1",x,y,14,green);
            Bold(r.groundRoll?"W 加速  ·  空格抬升":"W / S  调速    A / D  转弯",x+281,y,14,paper,2);
            return;
        }
        string role=RideLocked(r)?"已锁定":driver==player?"乘员":"驾驶";
        Bold(role+"   "+partner+"   ·   "+num+" / "+r.Seats,x,y,14,RideLocked(r)?gold:green);
        Bold(vr?"右握把  换座":r.Bike?"F 换座   F1–F2":"F 换座   F1–F3",x+281,y,14,paper,2);
    }
}
