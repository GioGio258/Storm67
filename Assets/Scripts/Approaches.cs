using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Keep the common distance fields for reachability. Individual searches take
    // responsibility for the walk into the flag, including the final standing place.
    sealed class FootRoute {
        public readonly int[] cells=new int[212]; // ordered from destination back to the walker
        public int stage=-1,goal=-1,at=-1,lane,stop=-1,lastLife,revision,turns;
        public int held=-1,heldLife=-1,heldFront=-1;
        public float watchAt,bypassUntil;
        public int obstacle=-1;
        public float retry,refresh;
    }
    readonly byte[] congestion=new byte[Area*2];
    readonly int[] walkSeen=new int[Area],walkPrice=new int[Area],walkRank=new int[Area],walkParent=new int[Area];
    int walkSearch,walkBudget,walkNodes,walkPlanned,walkFailures;
    float resampleCrowd;
    void ReserveSpace(int i,int t,int amount){
        int p=i+t*Area;
        congestion[p]=(byte)Min(50,congestion[p]+amount*2);
        if(EdgeCell(i))return;
        for(int j=0;j<8;j++){
            int q=p+stride[j];
            congestion[q]=(byte)Min(45,congestion[q]+amount);
        }
    }
    Vector3 SplitStart(Unit u,int k,Vector3 start){
        var flag=SiteAt(k);
        int n=slot(u);
        if(Distance(start,flag)<17||Distance(HQ(u.team),start)<3||n<2)return start;
        // Start near a walkable side of the rally, clear of the objective and the opposing base.
        var toward=Flat(flag-start).normalized;
        int lane=((n/2)*3+u.team+k)%5-2;
        var spread=Vector3.Cross(Vector3.up,toward)*lane*6.8f*pathSpan+toward*((n%4)-1)*2.7f;
        for(int m=0;m<3;m++){
            int i=Nearest(start+spread,false,3);
            if(footCost[i]!=0&&footCost[i]<=25&&feet[k][i]<INF&&GroundZone(u.team,spot[i])&&
               Distance(spot[i],flag)>21&&Distance(spot[i],start)<20&&Abs(spot[i].y-start.y)<5)
                return spot[i];
            spread*=-.69f;
        }
        return start;
    }
    void TraceRoute(Unit u){
        var r=u.route;
        for(int n=r.at;n>=0&&n>=r.at-28;n-=2)ReserveSpace(r.cells[n],u.team,2);
        if(r.stop>0)ReserveSpace(r.stop,u.team,6);
    }
    void ObserveTraffic(){
        walkBudget=3;walkNodes=2800;
        if(Time.time<resampleCrowd)return;
        resampleCrowd=Time.time+.29f;
        System.Array.Clear(congestion,0,congestion.Length);
        foreach(var u in actors){
            if(!u.Live||u.glide||u.cable!=null)continue;
            if(u.ride!=null&&(!u.Driver||!u.ride.Land))continue;
            ReserveSpace(Cell(u.Pos),u.team,u.ride==null?5:10);
            if(u.ride==null&&u.route.goal==u.goal&&u.route.lastLife==u.lives)TraceRoute(u);
        }
    }
    // Prefer a separate, accessible part of the actual footprint. This also
    // works for a small custom radius, an irregular hangar and the lower tunnel.
    int ChooseStandingCell(Unit u,int goal){
        var flag=sites[goal];
        int home=Cell(flag.pos),pick=-1;
        float top=float.PositiveInfinity;
        float angle=(slot(u)*137.508f+31*goal+u.lives*28+u.team*117);
        var approach=Flat(u.Pos-flag.pos);
        bool wide=flag.walkExtent>20;
        var bias=wide?Vector3.ClampMagnitude(approach,flag.walkExtent*.56f):Vector3.zero;
        var preferred=flag.pos+bias+Y(angle)*XZ(0,Min(14,flag.radius)*(.34f+.115f*(u.id%5)));
        int range=Clamp(CeilToInt(Max(flag.radius*.54f,flag.walkExtent*.5f)),3,22);
        int cx=home%NX,cz=home/NX;
        for(int z=Max(1,cz-range);z<=Min(NZ-2,cz+range);z++)
        for(int x=Max(1,cx-range);x<=Min(NX-2,cx+range);x++){
            int i=z*NX+x;
            if(footCost[i]==0||footCost[i]>25||feet[goal][i]>=INF||!GroundZone(u.team,spot[i]))continue;
            var p=spot[i];
            if(!InFlag(flag,p))continue;
            float score=Flat(p-preferred).sqrMagnitude+congestion[u.team*Area+i]*5.7f+(footCost[i]>10?8:0);
            if(passages[i]==0)continue;
            if(score<top){pick=i;top=score;}
        }
        return pick;
    }
    bool MayWalk(int i,int j,int k){
        return (passages[i]&(1<<j))!=0&&footCost[k]!=0&&
            (j<4||footCost[i+(j%2==0?1:-1)]!=0&&footCost[i+(j<6?NX:-NX)]!=0);
    }
    int WalkEstimate(int i,int goal,int target,bool shallows){
        int x=Abs(i%NX-target%NX),z=Abs(i/NX-target/NX);
        int compass=Max(x,z)*9+Min(x,z)*4;
        int field=feet[goal][i]-feet[goal][target];
        return shallows?compass:Max(compass,field);
    }
    bool LayRoute(Unit u){
        int k=u.goal,t=u.team;
        var plan=u.route;
        var pos=u.Pos;
        int first=Cell(pos);
        if(footCost[first]==0||feet[k][first]>=INF){
            int swim=u.swimming?SwimCell(pos,first,feet[k]):-1;
            first=swim>=0?swim:Nearest(pos,false,3);
        }
        if(footCost[first]==0||feet[k][first]>=INF||!GroundZone(t,spot[first]))return false;
        // Assign pairs to different arcs. Rotate only on a new life or a failed route.
        if(plan.lastLife!=u.lives||plan.goal!=k)plan.turns=0;
        int branch=((slot(u)/2)*3+u.lives+k+t*2+plan.turns*2)%5-2;
        if((slot(u)&1)==1&&slot(u)%4==1)branch=-branch;
        int target=ChooseStandingCell(u,k);
        if(target<0)return false;
        var chord=Flat(spot[target]-spot[first]);
        float distance=chord.magnitude;
        var axis=chord/Max(.01f,distance);
        var right=Vector3.Cross(Vector3.up,axis);
        float width=branch*Min(12.5f,distance*.148f)*pathSpan;
        // Weighted A* is bounded per frame. On long trips take a useful prefix
        // of the route, then query again after reaching its end.
        int stamp=++walkSearch;
        bool shallows=arena==0&&(footCost[first]==56||u.swimming||feet[k][first]-feet[k][target]>distance*7.1f);
        bool seekShore=shallows&&!InFlag(sites[k],spot[first]);
        if(seekShore&&distance<91){
            // Where a wall or a steep bank forces the approach round one side,
            // spread the arcs along the usable water instead of mirroring into the wall.
            int coast=0;
            for(int j=1;j<=4;j++){
                var probe=spot[first]+chord*(.15f*j);
                float gap=Min(18,distance*.43f);
                if(footCost[Cell(probe+right*gap)]==56)coast++;
                if(footCost[Cell(probe-right*gap)]==56)coast--;
            }
            if(Abs(coast)>=2)width=Mathf.Sign(coast)*(branch+2)*Min(7.35f,distance*.21f)*pathSpan;
        }
        bool bypass=plan.obstacle>=0&&Time.time<plan.bypassUntil;
        int low=first,left=WalkEstimate(first,k,target,shallows);
        queueCount=0;
        walkSeen[first]=stamp;walkParent[first]=-1;walkPrice[first]=0;walkRank[first]=left;
        Upsert(first,walkRank);
        int remaining=Min(walkNodes,1480);
        int startWork=remaining;
        while(queueCount>0&&remaining>0){
            int i=TakeMin(walkRank);
            remaining--;
            if(i==target){low=i;break;}
            int h=WalkEstimate(i,k,target,shallows);
            // Large bays extend well past the marker. A clear landing inside the
            // footprint avoids swimming round a peninsula to the centre.
            if(seekShore&&i!=first&&footCost[i]!=56&&h<=188&&InFlag(sites[k],spot[i])&&congestion[i+Area*t]<24){
                low=i;break;
            }
            if(h<left){left=h;low=i;}
            if(distance>128&&Distance(spot[i],spot[first])>88&&left<WalkEstimate(first,k,target,shallows)-196)break;
            for(int j=0;j<8;j++){
                int next=i+stride[j];
                if(!MayWalk(i,j,next)||feet[k][next]>=INF||!GroundZone(t,spot[next]))continue;
                var d=Flat(spot[next]-spot[first]);
                float f=Clamp01(Vector3.Dot(d,axis)/Max(distance,.01f));
                float deviation=Abs(Vector3.Dot(d,right)-width*4*f*(1-f));
                int lanePrice=RoundToInt(Min(13,Max(0,deviation-2.3f)*.85f));
                int traffic=Min(20,(int)congestion[next+Area*t]);
                if(bypass){
                    int slip=Abs(plan.obstacle%NX-next%NX)+Abs(plan.obstacle/NX-next/NX);
                    if(slip<3)lanePrice+=slip==0?115:slip==1?42:12;
                }
                // Taper crowd pressure at the two ends, so a narrow gate remains passable.
                int expense=shallows&&footCost[next]==56?(seekShore?14:17):footCost[next];
                int price=walkPrice[i]+expense*(j<4?10:14)/10+lanePrice+
                    (f<.12f||f>.88f?traffic/3:traffic);
                if(walkSeen[next]==stamp&&price>=walkPrice[next])continue;
                walkSeen[next]=stamp;walkPrice[next]=price;walkParent[next]=i;
                walkRank[next]=price+WalkEstimate(next,k,target,shallows)*13/10;
                Upsert(next,walkRank);
            }
        }
        // Flood() borrows the same scratch arrays outside these non-yielding searches.
        while(queueCount>0)positionInHeap[heap[queueCount--]]=0;
        walkNodes-=startWork-remaining;
        if(low==first&&first!=target)return false;
        int count=0;
        for(int i=low;i!=first;i=walkParent[i]){
            if(count>=plan.cells.Length)return false;
            plan.cells[count++]=i;
        }
        plan.at=count-1;plan.lane=branch;plan.goal=k;plan.stage=frontRevision;
        plan.stop=target;plan.lastLife=u.lives;plan.revision=changes;
        plan.refresh=Time.time+Max(2.6f,Min(13,count*.39f+2.64f))+.09f*(u.id%7);
        plan.retry=Time.time+.66f;
        TraceRoute(u);walkPlanned++;
        return true;
    }
    bool SeparateApproach(Unit u,bool inside,out Vector3 step){
        step=default;
        if(u.glide||u.ride!=null||u.cable!=null||u.standby!=null||exam&&referenceRoute)return false;
        var r=u.route;var p=u.Pos;
        bool valid=r.goal==u.goal&&r.stage==frontRevision&&r.lastLife==u.lives&&r.stop>=0;
        bool refresh=!valid;
        if(valid){
            while(r.at>=0&&Flat(spot[r.cells[r.at]]-p).sqrMagnitude<.83f)r.at--;
            if(footCost[r.stop]==0)refresh=true;
            if(r.at<0){
                var off=spot[r.stop]-p;
                if(inside&&Abs(off.y)<2.3f&&off.sqrMagnitude<17&&FreeLine(u.Aim,spot[r.stop]+Up(.93f))){
                    if(Flat(off).sqrMagnitude>1.48f)step=Flat(off).normalized;
                    return true;
                }
                refresh=true;
            }else{
                int i=r.cells[r.at];
                if((spot[i]-p).sqrMagnitude>28||footCost[i]==0||!GroundZone(u.team,spot[i]))refresh=true;
                if(r.revision!=changes){
                    r.revision=changes;
                    for(int j=r.at;j>=0&&j>=r.at-12;j--){
                        if(footCost[r.cells[j]]==0){refresh=true;break;}
                        if(j<r.at){
                            int before=r.cells[j+1],after=r.cells[j];
                            int direction=System.Array.IndexOf(stride,after-before);
                            if(direction<0||!MayWalk(before,direction,after)){refresh=true;break;}
                        }
                    }
                }
            }
            if(!inside&&Time.time>=r.refresh)refresh=true;
        }
        if(refresh&&walkBudget>0&&walkNodes>320&&Time.time>=r.retry){
            walkBudget--;
            if(!LayRoute(u)){
                walkFailures++;r.goal=-1;r.at=-1;r.stop=-1;r.retry=Time.time+1.14f;
                return false;
            }
            valid=true;
        }
        if(!valid||r.at<0)return false;
        var next=spot[r.cells[r.at]];
        var delta=next-p;
        if(footCost[r.cells[r.at]]==0||delta.sqrMagnitude>28)return false;
        if(u.swimming){
            var origin=V(p.x,WaterY+.124f,p.z);
            if(footCost[r.cells[r.at]]==56&&Physics.SphereCast(origin,.345f,Flat(delta).normalized,out _,Flat(delta).magnitude,Scenery,QueryTriggerInteraction.Ignore)){
                int now=Cell(p);
                if(footCost[now]==56&&Flat(spot[now]-p).sqrMagnitude>.16f)delta=spot[now]-p;
                else r.refresh=0;
            }
        }else if(Flat(delta).sqrMagnitude>.77f&&
           Physics.SphereCast(p+Up(.802f),.331f,delta.normalized,out _,delta.magnitude,Scenery,QueryTriggerInteraction.Ignore)){
            int tile=Cell(p);
            if(footCost[tile]!=0&&Flat(spot[tile]-p).sqrMagnitude>.2f)delta=spot[tile]-p;
            if(u.stuck>.63f)r.refresh=0;
        }
        step=Flat(delta).normalized;
        return true;
    }
}
