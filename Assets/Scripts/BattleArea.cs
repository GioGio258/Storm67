using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Navigation retains the complete map. A separate team mask determines
    // where infantry and armour may deploy and remain during a breakthrough.
    const float SeaMaxX=888,SeaMaxZ=819;
    const float BaseRadius=56,RearRadius=25;
    sealed class FrontPlan {
        public readonly Vector3[] bases=new Vector3[2],approach=new Vector3[4],flags=new Vector3[2];
        public readonly byte[] mask=new byte[Area];
        public Vector3[] pads;
        public float[] headings;
        public Texture2D chart;
        public int first;
        public (float x,float z)[] innerBay;
    }
    FrontPlan[] fronts;
    FrontPlan liveFront;
    Vector3[] fieldBase=>liveFront.bases;
    byte[] groundMask=>liveFront?.mask;
    const float EvacuationSeconds=TraversalRules67.Evacuation;
    bool frontsReady;
    int frontRevision,botRecalls,frontRecoveries;
    // Approach groups follow the coast clockwise, then the boulevard uphill.
    // The first attacker base and final defender base are the original HQs.
    static readonly Vector3[][] muster={
        new[]{XZ(-112,217),XZ(-23,171), XZ(58,173),XZ(213,119),
              XZ(170,93),XZ(185,-114), XZ(231,-116),XZ(-43,-129),
              XZ(-74,-108),XZ(-270,-24)},
        new[]{XZ(-218,-127),XZ(48,-72), XZ(-37,-8),XZ(165,69),
              XZ(45,99),XZ(167,218)}
    };
    Vector3 DryMuster(Vector3 seed,int t,int first){
        // Select a reachable dry road cell in the indicated area. Reject steep
        // shoulders, covered alleys without headroom and the actual capture core.
        int c=Cell(seed);float best=1e7f;
        Vector3 result=seed;
        int cx=c%NX,cz=c/NX;
        for(int z=Max(1,cz-18);z<=Min(NZ-2,cz+18);z++)
        for(int x=Max(1,cx-18);x<=Min(NX-2,cx+18);x++){
            int i=z*NX+x;
            if(carCost[i]==0||footCost[i]==0||footCost[i]>20)continue;
            if(feet[first][i]>=INF||wheels[first+1][i]>=INF)continue;
            var p=spot[i];
            float d=Flat(p-seed).sqrMagnitude+(RoadAt(p.x,p.z)?0:53);
            if(d>=best||Distance(SiteAt(first),p)<34||Distance(SiteAt(first+1),p)<34||
                !SafeSpot(p,out _,.35f,false))continue;
            best=d;result=p;
        }
        if(best==1e7f)result=spot[Nearest(Entry(first,t),false,10)];
        return result;
    }
    static Vector3 ClosestFlat(Vector3 p,Vector3 a,Vector3 b){
        Vector3 step=Flat(b-a);
        return a+step*Clamp01(Vector3.Dot(Flat(p-a),step)/Max(.001f,step.sqrMagnitude));
    }
    static bool Corridor(Vector3 p,Vector3 a,Vector3 b,float radius)=>
        Flat(ClosestFlat(p,a,b)-p).sqrMagnitude<=radius*radius;
    static (float x,float z)[] FrontHull(FrontPlan f){
        var points=new List<(float x,float z)>(8);
        void Add(Vector3[] group){foreach(var p in group)points.Add((p.x,p.z));}
        Add(f.bases);Add(f.flags);Add(f.approach);
        return TraversalRules67.FrontHull(points);
    }
    static bool InFrontHull((float x,float z)[] hull,Vector3 p)=>TraversalRules67.InFrontHull(hull,(p.x,p.z));
    byte ZoneFor(FrontPlan f,Vector3 p){
        float da=Flat(p-f.flags[0]).sqrMagnitude,db=Flat(p-f.flags[1]).sqrMagnitude;
        bool shared=Min(da,db)<54*54||Corridor(p,f.flags[0],f.flags[1],46)||InFrontHull(f.innerBay,p);
        for(int i=0;i<2&&!shared;i++){
            if((i==0?da:db)<92*92&&InFootprint(sites[f.first+i],p))shared=true;
        }
        // Keep both ends of the hotel crossing and their stairs in the first sector.
        if(StripVenues&&f.first==0&&p.x<24&&LobbyCut(p.x,1,p.z))shared=true;
        if(Min(da,db)<27*27)return 3;
        byte zone=0;
        for(int t=0;t<2;t++){
            float d=Flat(p-f.bases[t]).sqrMagnitude;
            if(d<RearRadius*RearRadius)return (byte)(1<<t);
            bool ok=shared||d<=BaseRadius*BaseRadius;
            for(int i=0;i<2&&!ok;i++){
                var entry=f.approach[t*2+i];
                ok=Corridor(p,f.bases[t],entry,42)||Corridor(p,entry,f.flags[i],46);
            }
            if(ok)zone|=(byte)(1<<t);
        }
        return zone;
    }
    IEnumerator PrepareFronts(){
        if(!Assault)yield break;
        fronts=new FrontPlan[SectorTotal];
        // During loading, not on the capture frame. Use the same authored
        // footprints / physics and slice work above a small frame budget.
        var pixels=new Color32[Area];
        for(int phase=0;phase<fronts.Length;phase++){
            var f=fronts[phase]=new FrontPlan{first=phase*2};
            for(int t=0;t<2;t++){
                bool home=t==0?phase==0:phase==SectorTotal-1;
                f.bases[t]=home?ShoreHQ(t):DryMuster(muster[arena][f.first+t],t,f.first);
                for(int i=0;i<2;i++)f.approach[t*2+i]=Entry(f.first+i,t);
                f.flags[t]=SiteAt(f.first+t);
                yield return null;
            }
            if(arena==0&&layout.points[f.first+1].id=="3B")f.innerBay=FrontHull(f);
            float deadline=Time.realtimeSinceStartup+.0025f;
            for(int i=0;i<Area;i++){
                f.mask[i]=ZoneFor(f,XZ(((i%NX)-NX/2)*2,((i/NX)-NZ/2)*2));
                if((i&255)==255&&Time.realtimeSinceStartup>=deadline){yield return null;deadline=Time.realtimeSinceStartup+.0025f;}
            }
            for(int i=0;i<Area;i++){
                byte open=f.mask[i];
                byte joined=i<NX||i>=Area-NX?(byte)0:(byte)(f.mask[i-1+(i%NX==0?1:0)]&
                    f.mask[i+1-(i%NX==NX-1?1:0)]&f.mask[i-NX]&f.mask[i+NX]);
                pixels[i]=new Color32(TraversalRules67.TintZone(open,joined,1),TraversalRules67.TintZone(open,joined,2),0,255);
            }
            f.chart=new Texture2D(NX,NZ,TextureFormat.RGBA32,false,true){
                name="防区 "+(phase+1),filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp
            };
            f.chart.SetPixels32(pixels);f.chart.Apply(false,true);
            progress=.805f+.04f*(phase+1)/fronts.Length;
            yield return null;
        }
        MoveFront();
    }
    void MoveFront(){
        if(!Assault||fronts==null)return;
        liveFront=fronts[stage];
        frontsReady=true;frontRevision++;
        ShowFrontMask();
        if(liveFront.pads!=null)ShiftMotorPool(liveFront);
        if(exam)Debug.Log($"S67_SECTOR phase={stage+1} home={HQ(0)} rear={HQ(1)} air={InitialHQ(0)} / {InitialHQ(1)}");
    }
    bool InEvacuation(Unit u)=>u.evacUntil>0&&Assault&&!walking&&
        (u.ride==null||u.ride.Land)&&InTheatre(u.Pos,false);
    void ClearFronts(){
        if(fronts!=null)foreach(var plan in fronts)if(plan?.chart)Destroy(plan.chart);
    }
    bool GroundZone(int team,Vector3 p){
        if(walking)return PracticeMapLimit(p,false)==p&&p.y> -47;
        if(Naval&&p.y> -47&&p.y<247&&(Offshore(p)||Assault&&frontsReady&&SeaCorridor(p,team)))
            return SeaCorridor(p,team);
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
        foreach(var p in liveFront.flags)if(Distance(p,Focus)<Distance(back,Focus))back=p;
        for(int j=0;j<2;j++){
            var e=liveFront.approach[2*side+j];
            if(Distance(e,Focus)<Distance(back,Focus))back=e;
        }
        return back-Focus;
    }
    bool BotBoundary(Unit a,float dt){
        if(InPlay(a.team,a.Pos,a.ride)){a.outTime=a.evacUntil=0;return false;}
        if(InEvacuation(a)){
            if(Time.time<a.evacUntil)return false;
            a.evacUntil=0;a.outTime=10;
        }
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
