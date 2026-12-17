using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Navigation retains the complete map. A separate team mask determines
    // where infantry and armour may deploy and remain during a breakthrough.
    const float SeaMaxX=488,SeaMaxZ=416;
    const float BaseRadius=42,RearRadius=25;
    readonly Vector3[] fieldBase=new Vector3[2];
    readonly byte[] groundMask=new byte[Area];
    bool frontsReady;
    int frontRevision,botRecalls;
    // Approach groups follow the coast clockwise, then the boulevard uphill.
    // The first attacker base and final defender base are the original HQs.
    static readonly Vector3[][] muster={
        new[]{XZ(-112,217),XZ(-23,171), XZ(58,173),XZ(213,119),
              XZ(170,93),XZ(185,-114), XZ(231,-116),XZ(-43,-129),
              XZ(-74,-108),XZ(-270,-24)},
        new[]{XZ(-218,-127),XZ(48,-72), XZ(-37,-8),XZ(165,69),
              XZ(45,99),XZ(167,218)}
    };
    Vector3 DryMuster(Vector3 seed,int t){
        // Select a reachable dry road cell in the indicated area. Reject steep
        // shoulders, covered alleys without headroom and the actual capture core.
        int c=Cell(seed);float best=1e7f;
        Vector3 result=seed;
        for(int j=-18;j<=18;j++)for(int k=-18;k<=18;k++){
            int i=c+j*NX+k;
            if(i<0||i>=Area||carCost[i]==0||footCost[i]==0||footCost[i]>20||EdgeCell(i))continue;
            if(feet[FirstActive][i]>=INF||wheels[FirstActive+1][i]>=INF)continue;
            var p=spot[i];
            float d=Flat(p-seed).sqrMagnitude+(RoadAt(p.x,p.z)?0:53);
            if(d>=best||Distance(SiteAt(FirstActive),p)<34||Distance(SiteAt(FirstActive+1),p)<34||
                !SafeSpot(p,out _,.35f,false))continue;
            best=d;result=p;
        }
        if(best==1e7f)result=spot[Nearest(Entry(FirstActive,t),false,10)];
        return result;
    }
    static Vector3 ClosestFlat(Vector3 p,Vector3 a,Vector3 b){
        Vector3 step=Flat(b-a);
        return a+step*Clamp01(Vector3.Dot(Flat(p-a),step)/Max(.001f,step.sqrMagnitude));
    }
    static bool Corridor(Vector3 p,Vector3 a,Vector3 b,float radius)=>
        Flat(ClosestFlat(p,a,b)-p).sqrMagnitude<=radius*radius;
    readonly Vector3[] liveApproaches=new Vector3[4],liveFlags=new Vector3[2];
    byte ZoneFor(Vector3 p){
        float da=Flat(p-liveFlags[0]).sqrMagnitude,db=Flat(p-liveFlags[1]).sqrMagnitude;
        bool shared=Min(da,db)<41*41||Corridor(p,liveFlags[0],liveFlags[1],32);
        for(int i=0;i<2&&!shared;i++){
            if((i==0?da:db)<92*92&&InFootprint(sites[FirstActive+i],p))shared=true;
        }
        if(Min(da,db)<27*27)return 3;
        byte zone=0;
        for(int t=0;t<2;t++){
            float d=Flat(p-fieldBase[t]).sqrMagnitude;
            if(d<RearRadius*RearRadius)return (byte)(1<<t);
            bool ok=shared||d<=BaseRadius*BaseRadius;
            for(int i=0;i<2&&!ok;i++){
                var entry=liveApproaches[t*2+i];
                ok=Corridor(p,fieldBase[t],entry,28)||Corridor(p,entry,liveFlags[i],32);
            }
            if(ok)zone|=(byte)(1<<t);
        }
        return zone;
    }
    void MoveFront(){
        if(!Assault)return;
        for(int t=0;t<2;t++){
            bool home=t==0?stage==0:stage==SectorTotal-1;
            fieldBase[t]=home?InitialHQ(t):DryMuster(muster[arena][FirstActive+t],t);
            for(int i=0;i<2;i++)liveApproaches[t*2+i]=Entry(FirstActive+i,t);
            liveFlags[t]=SiteAt(FirstActive+t);
        }
        frontsReady=true;frontRevision++;
        for(int i=0;i<Area;i++){
            var p=XZ(((i%NX)-NX/2)*2,((i/NX)-NZ/2)*2);
            groundMask[i]=ZoneFor(p);
        }
        if(fleet.Count>0)ShiftMotorPool();
        if(chartBase!=null){ShadeFront();RefreshCharts();}
        away=0;
        if(exam)Debug.Log($"S67_SECTOR phase={stage+1} home={HQ(0)} rear={HQ(1)} air={InitialHQ(0)} / {InitialHQ(1)}");
    }
    bool GroundZone(int team,Vector3 p){
        if(!InTheatre(p,false))return false;
        return !Assault||!frontsReady||walking||(groundMask[Cell(p)]&(1<<team))!=0;
    }
    bool InPlay(int team,Vector3 p,Rig r=null){
        if(r!=null&&r.Air)return InTheatre(p,true);
        if(r!=null&&r.Boat)return arena==0&&Abs(p.x)<=SeaMaxX&&Abs(p.z)<=SeaMaxZ&&p.y> -47&&p.y<247;
        return GroundZone(team,p);
    }
    Vector3 ReturnDirection(){
        if(Seat!=null&&Seat.Air)return InitialHQ(side)-Focus;
        if(Seat!=null&&Seat.Boat)return XZ(Clamp(Focus.x,-SeaMaxX+12,SeaMaxX-12),Clamp(Focus.z,-SeaMaxZ+12,SeaMaxZ-12))-Focus;
        if(!Assault||walking)return XZ(Clamp(Focus.x,-limitX+8,limitX-8),Clamp(Focus.z,-limitZ+8,limitZ-8))-Focus;
        var back=HQ(side);
        foreach(var p in liveFlags)if(Distance(p,Focus)<Distance(back,Focus))back=p;
        foreach(var e in new[]{liveApproaches[2*side],liveApproaches[2*side+1]})
            if(Distance(e,Focus)<Distance(back,Focus))back=e;
        return back-Focus;
    }
    bool BotBoundary(Unit a,float dt){
        if(InPlay(a.team,a.Pos,a.ride)){a.outTime=0;return false;}
        a.outTime+=dt;
        if(a.outTime<10)return false;
        a.outTime=0;botRecalls++;
        var r=a.ride;
        if(r!=null){
            Leave(a,true);
            if(r.Empty){r.blocked=true;r.respawn=Time.time+2;r.go.SetActive(false);}
        }
        StopCable(a);a.down=false;a.hp=0;a.go.SetActive(false);
        a.respawnAt=Time.time+2.4f;
        return true;
    }
    Vector3 LegalReturn(Vector3 raw,int t,int goal){
        if(GroundZone(t,raw))return raw;
        if(ForwardPoint(goal,t,out var pad))return Landing(pad,t,1.15f,6.24f);
        return Landing(HQ(t),t,1.7f,8);
    }
}
