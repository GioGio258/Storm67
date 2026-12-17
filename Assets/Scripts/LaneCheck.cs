using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    bool referenceRoute,routeOverlay;
    Vector3[,] laneSample;
    int laneTicks,laneGoal;
    float laneWatch;
    static readonly int[] laneInks={0x63DFFF,0xFFD74F,0x62FFC8,0xFF997D,0xDCACFF};
    void TrailPanel(){
        var data=layout.points[laneGoal].outline;
        for(int i=0,j=data.Length-2;i<data.Length;j=i,i+=2){
            var a=AtGround(data[j],data[j+1],.14f);var b=AtGround(data[i],data[i+1],.14f);
            LabLine(a,b,2.35f,teal,.91f);
        }
        int count=laneSample.GetLength(0);
        for(int i=0;i<count;i++){
            int color=laneInks[(i/2)%laneInks.Length];
            for(int j=1;j<laneTicks;j++){
                var a=laneSample[i,j-1];var b=laneSample[i,j];
                LabLine(a,b,2.34f,color,Lerp(.33f,.84f,(float)j/laneTicks));
            }
        }
        for(int i=0;i<count;i++){
            int color=laneInks[(i/2)%laneInks.Length];
            var p=LabPoint(laneSample[i,laneTicks-1]);
            if(p.z<=0)continue;
            Ring(p.x,p.y,6.4f,3.95f,ink);
            Ring(p.x,p.y,6.5f,2.3f,color);
        }
        var point=LabPoint(SiteAt(laneGoal));
        Diamond(point.x,point.y,22,ink,.94f);Diamond(point.x,point.y,18,teal);
        Bold(Letter(laneGoal),point.x,point.y,15,ink,1);
        Box(37,36,311,83,ink,.93f);Box(37,36,4,83,referenceRoute?muted:teal);
        Bold(Location+"    /    "+Letter(laneGoal)+"  "+sites[laneGoal].name,57,59,15,muted);
        Bold(referenceRoute?"共用路线":"分路进点",57,92,24,paper);
        Bold(laneWatch.ToString("0.0")+" 秒",329,91,18,gold,2);
        Box(37,H-86,398,47,ink,.93f);
        for(int i=0;i<5;i++)Box(55+i*13,H-70,6,16,laneInks[i]);
        Text("16 人实测    ·    同一起点    ·    圆环标出当前位置",132,H-62,14,paper,true);
    }
    IEnumerator LaneTest(){
        Time.captureDeltaTime=1f/25;
        QuietTest();
        var group=actors.FindAll(u=>u!=player&&u.team==side);
        int count=Min(16,group.Count);
        int k=Assault?0:arena==0?2:1;
        int m=Command("-alternate")?1:0;
        if(m>0)k=Assault?1:arena==0?0:3;
        var flag=SiteAt(k);
        if(Command("-navtrace")){
            var data=new System.Text.StringBuilder();
            for(int z=204;z>=90;z-=2){
                data.Append(z.ToString("000")+" ");
                for(int x=-180;x<=-20;x+=2){
                    int tile=Cell(XZ(x,z));
                    data.Append(!GroundZone(side,spot[tile])?'!':footCost[tile]==0?'#':feet[k][tile]>=INF?'X':footCost[tile]==56?'~':InFlag(sites[k],spot[tile])?'O':footCost[tile]==9?'=':'.');
                }
                data.AppendLine();
            }
            Debug.Log(data.ToString());
        }
        var from=Entry(k,side);
        var start=spot[Nearest(from,false,8)];
        // The outer ring must precede capture even on the extended beaches.
        float ring=Min(Max(24,sites[k].walkExtent*1.09f),Distance(start,flag)-6);
        var lateral=Vector3.Cross(Vector3.up,Flat(flag-start).normalized);
        var saved=new Vector3[count];
        var least=new float[count];
        int[] nPassed=new int[2];float[] width=new float[2],crowded=new float[2];
        var allStops=new HashSet<int>();
        Teleport(player,Landing(HQ(side),side,2,7));
        var center=Vector3.Lerp(flag,start,.48f);
        float span=Distance(start,flag);
        Observe(center+Up(Max(66,span*1.29f))+Flat(start-flag).normalized*18,center,61);
        string trip=SectorKey+(Assault?(k==0?"Front":"Bay"):m>0?"Side":"");
        if(side==1&&Assault)trip+="Rear";
        bool trace=SaveTestPhoto(trip+"Routes")||SaveTestPhoto(trip+"Common");
        int tick=Clamp(RoundToInt(span*3.14f),122,229);
        if(trace){laneSample=new Vector3[count,tick/4+3];laneGoal=k;}
        for(int pass=0;pass<2;pass++){
            referenceRoute=pass==0;laneTicks=0;
            int joined=0,inside=0;float low=1e3f,high=-1e3f;
            var occupied=new HashSet<int>();
            var crossed=new bool[count];var madeIt=new bool[count];
            System.Array.Clear(congestion,0,congestion.Length);
            resampleCrowd=0;
            for(int i=0;i<count;i++){
                var a=group[i];
                if(pass==0)saved[i]=Landing(start,side,1.4f,7,false);
                Spawn(a,saved[i]);least[i]=10000;
                a.lives=2;a.goal=k;a.gadgetAt=a.orbAt=a.planAt=Time.time+50;
                Physics.SyncTransforms();
            }
            int illegal=0,nearPairs=0,pairs=0;
            for(int n=0;n<25*24;n++){
                ObserveTraffic();
                for(int i=0;i<count;i++){
                    var a=group[i];
                    BotMarch(a,Time.deltaTime);
                    if(pass>0&&a.route.stop>0)allStops.Add(a.route.stop);
                    if(!GroundZone(side,a.Pos))illegal++;
                    if(pass==1&&Command("-navtrace")&&i<3&&n%25==0){
                        var r=a.route;
                        Debug.Log($"S67_NAVTR {i} {n/25}s {a.Pos} w={a.swimming} k={a.goal} at={r.at} turns={r.turns} next={(r.at>=0?spot[r.cells[r.at]]:default)} dest={(r.stop>=0?spot[r.stop]:default)}");
                    }
                    float dist=Distance(a.Pos,flag);least[i]=Min(dist,least[i]);
                    if(!crossed[i]&&dist<ring){
                        crossed[i]=true;
                        float offset=Vector3.Dot(lateral,a.Pos-flag);
                        joined++;
                        occupied.Add(RoundToInt(offset/4));
                        low=Min(low,offset);high=Max(high,offset);
                    }
                    if(!madeIt[i]&&CountsAt(sites[k],a)){madeIt[i]=true;inside++;}
                    if(n%5==0&&dist>18&&dist<39)for(int j=0;j<i;j++){
                        if(Distance(group[j].Pos,flag)>39||Distance(group[j].Pos,flag)<18)continue;
                        pairs++;if(Distance(a.Pos,group[j].Pos)<4.5f)nearPairs++;
                    }
                }
                if(trace&&n<=tick&&(n%4==0||n==tick)){
                    for(int i=0;i<count;i++)laneSample[i,laneTicks]=group[i].Pos+Up(.48f);
                    laneTicks++;
                }
                if(n==tick){
                    routeOverlay=trace;laneWatch=(n+1)/25f;
                    yield return Snap(trip+(pass>0?"Routes":"Common"),true);
                    routeOverlay=false;
                }
                if(inside==count&&n>=tick)break;
                yield return null;
            }
            width[pass]=Max(0,high-low);nPassed[pass]=inside;
            crowded[pass]=(float)nearPairs/Max(1,pairs);
            Debug.Log($"S67_LANES {SectorKey} team={side} goal={Letter(k)} reference={referenceRoute} total={count} reached={inside} crossed={joined} radius={ring:F1} width={width[pass]:F2} bins={occupied.Count} close={crowded[pass]:F3} outside={illegal} stops={allStops.Count} paths={walkPlanned} failures={walkFailures}");
            for(int i=0;i<count;i++)if(!madeIt[i]){
                var a=group[i];var route=a.route;var cell=Cell(a.Pos);
                Debug.Log($"S67_TRAIL a={a.id} goal={a.goal} min={least[i]:F1} d={Distance(a.Pos,flag):F1} stuck={a.stuck:F2} pos={a.Pos} c={cell} ground={spot[cell]} remaining={route.at+1} cell={(route.at>=0?spot[route.cells[route.at]]:default)} stop={(route.stop>=0?spot[route.stop]:default)} turns={route.turns} people={sites[k].bodies[1]}");
            }
            if(pass>0){
                Check(allStops.Count>=Min(7,count-1),"distinct walkable locations "+allStops.Count);
                Check(occupied.Count>=3&&width[pass]>8,"independent paths into capture area "+width[pass]);
                Check(inside>=CeilToInt(count*.6875f),"walkers reach the flag "+inside+"/"+count);
                Check(illegal==0,"no excursions out of the active sector");
            }
            for(int i=0;i<count;i++)Retire(group[i]);
        }
        laneSample=null;referenceRoute=false;
    }
}
