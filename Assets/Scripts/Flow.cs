using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Reverse shortest-path fields share path work among all members of both teams.
    const int NX=305,NZ=239,Area=NX*NZ,INF=1<<27;
    static readonly int[] stride={1,-1,NX,-NX,NX+1,NX-1,1-NX,-1-NX};
    static readonly Vector3[] around={XZ(1,0),XZ(-1,0),XZ(0,1),XZ(0,-1),XZ(.707f,.707f),XZ(-.707f,.707f),XZ(.707f,-.707f),XZ(-.707f,-.707f)};
    readonly byte[] footCost=new byte[Area],carCost=new byte[Area];
    readonly Vector3[] spot=new Vector3[Area];
    int[][] feet,wheels;
    readonly int[] heap=new int[Area+1],positionInHeap=new int[Area];
    readonly HashSet<int> dirtyGrid=new HashSet<int>();
    int queueCount,rebuildFields,nextField;
    CostBuckets67 floodQueue;
    bool navReady,chartDirty;
    float nextNav;
    int changes;
    static int Cell(Vector3 p)=>Clamp(RoundToInt(p.x*.5f)+NX/2,1,NX-2)+NX*Clamp(RoundToInt(p.z*.5f)+NZ/2,1,NZ-2);
    static bool EdgeCell(int i)=>i<NX||i>=Area-NX||i%NX==0||i%NX==NX-1;
    static bool TraceGround(Vector3 p,out RaycastHit hit,float above=.5f,float below=1.1f){
        return Physics.Raycast(p+Up(above),Vector3.down,out hit,above+below,Scenery,QueryTriggerInteraction.Ignore);
    }
    void Sample(int i){
        if(EdgeCell(i))return;
        int x=(i%NX-NX/2)*2,z=(i/NX-NZ/2)*2;
        Vector3 p=AtGround(x,z);
        byte step=0,tire=0;
        if(Land(p)&&TraceGround(p,out var hit,.63f,1f)&&hit.normal.y>.65f){
            p.y=hit.point.y;
            // The clearance sphere needs its radius measured along the ramp normal.
            // With a flat-ground offset the slope itself blocks the north end of the drain.
            float heel=arena==1?Max(.469f,.415f/hit.normal.y+.054f):.469f;
            bool clear=!Physics.CheckCapsule(p+Up(heel),p+Up(1.48f),.415f,Scenery,QueryTriggerInteraction.Ignore);
            if(clear){
                bool lane=RoadAt(x,z);
                step=(byte)(lane?9:10);
                if(!Physics.CheckBox(p+Up(1.403f),V(1.66f,.793f,1.66f),Quaternion.identity,Scenery,QueryTriggerInteraction.Ignore))
                    tire=(byte)(lane?8:13);
            }
        }else if(Wet(p)){
            // The sea contains solid hulls, pilings and cargo. Treat them as obstacles at swim height.
            p.y=WaterY;
            float low=Max(WaterY-.461f,Soil(x,z)+.43f);
            if(!Physics.CheckCapsule(V(x,low,z),p+Up(.69f),.361f,Scenery,QueryTriggerInteraction.Ignore))step=56;
        }
        spot[i]=p;footCost[i]=step;carCost[i]=RoadCost(p,tire);
    }
    // A clear grid cell can still have a thin wall between it and the next cell.
    // Test the intervening space once per undirected edge. Damaged chunks refresh both ends.
    readonly byte[] passages=new byte[Area];
    bool SurveyEdges(int i,bool all){
        bool changed=false;
        for(int d=0;d<8;d++){
            if(!all&&(d==1||d==3||d>5))continue;
            int k=i+stride[d];if(k<0||k>=Area)continue;
            int reverse=d<4?(d^1):11-d;
            bool available=footCost[i]!=0&&footCost[k]!=0;
            if(available&&footCost[i]==56&&footCost[k]==56){
                var delta=spot[k]-spot[i];
                available=!Physics.SphereCast(spot[i]+Up(.124f),.348f,delta.normalized,out _,delta.magnitude,Scenery,QueryTriggerInteraction.Ignore);
            }else if(available){
                Vector3 ray=spot[k]-spot[i];bool bank=footCost[i]==56||footCost[k]==56;
                available=Abs(ray.y)<(bank?3.11f:1.75f)&&
                    !Physics.SphereCast(spot[i]+Up(.839f),.342f,ray.normalized,out _,ray.magnitude,Scenery,QueryTriggerInteraction.Ignore);
            }
            int bit=1<<d,opposite=1<<reverse;
            if(((passages[i]&bit)!=0)==available)continue;
            changed=true;
            if(available){passages[i]|=(byte)bit;passages[k]|=(byte)opposite;}
            else{passages[i]&=(byte)~bit;passages[k]&=(byte)~opposite;}
        }
        return changed;
    }
    // On the original street network select a stopping lane reachable by
    // vehicles. A hotel lobby or a small island may have no valid tire cell
    // at the flag itself. Keep these goals fixed when a bridge is destroyed.
    readonly int[] roadRegions67=new int[Area];
    int throughRoad67;
    float[] vehicleReach67;
    void FindApproaches67(){
        vehicleReach67=new float[SiteCount];
        int largest=0,regionId=0;
        for(int i=0;i<Area;i++){
            if(carCost[i]==0||roadRegions67[i]!=0)continue;
            roadRegions67[i]=++regionId;
            int head=0,tail=1;heap[0]=i;
            while(head<tail){
                int p=heap[head++];
                for(int j=0;j<8;j++){
                    int a=p+stride[j];
                    if(carCost[a]==0||roadRegions67[a]!=0||!LinkedTile(p,a,j,true))continue;
                    if(j>=4&&(carCost[p+(j%2==0?1:-1)]==0||carCost[p+(j<6?NX:-NX)]==0))continue;
                    heap[tail++]=a;roadRegions67[a]=regionId;
                }
            }
            if(tail>largest){largest=tail;throughRoad67=regionId;}
        }
        for(int k=0;k<SiteCount;k++){
            var flag=SiteAt(k);
            float nearest=170;
            for(int i=0;i<Area;i++){
                if(roadRegions67[i]!=throughRoad67||carCost[i]==0||carCost[i]>25)continue;
                nearest=Min(nearest,Distance(spot[i],flag));
            }
            // A seaward objective takes fire from the shore. Include
            // both banks where the wreck is separated by deep water.
            vehicleReach67[k]=Clamp(nearest+(nearest>55?21:3.4f),14.45f,175);
            if(exam)Debug.Log($"S67_PULLOUT {Letter(k)} reach={vehicleReach67[k]:F1} through={largest}");
        }
    }
    IEnumerator BakeNavigation(){
        for(int i=0;i<Area;i++){
            Sample(i);
            if(i%2048==0){progress=.56f+.104f*i/Area;yield return null;}
        }
        for(int i=NX+1;i<Area-NX-1;i++){
            if(footCost[i]!=0)SurveyEdges(i,false);
            if(i%4096==0)yield return null;
        }
        FindApproaches67();
        for(int k=0;k<SiteCount;k++){
            feet[k]=new int[Area];wheels[k]=new int[Area];
            Flood(k,false);Flood(k,true);progress=.69f+.11f*k/SiteCount;
            yield return null;
        }
        navReady=true;
    }
    void Upsert(int i,int[] field){
        int n=positionInHeap[i];
        if(n==0)n=++queueCount;
        int v=field[i];
        while(n>1&&field[heap[n/2]]>v){
            heap[n]=heap[n/2];positionInHeap[heap[n]]=n;n/=2;
        }
        heap[n]=i;positionInHeap[i]=n;
    }
    int TakeMin(int[] field){
        int ret=heap[1],top=heap[queueCount--];positionInHeap[ret]=0;
        if(queueCount==0)return ret;
        int n=1;
        while(2*n<=queueCount){
            int k=n*2;
            if(k<queueCount&&field[heap[k+1]]<field[heap[k]])k++;
            if(field[heap[k]]>=field[top])break;
            heap[n]=heap[k];positionInHeap[heap[n]]=n;n=k;
        }
        heap[n]=top;positionInHeap[top]=n;return ret;
    }
    void Flood(int goal,bool motor){
        var field=motor?wheels[goal]:feet[goal];
        var cost=motor?carCost:footCost;
        floodQueue??=new CostBuckets67(heap,positionInHeap,INF);
        for(int i=0;i<Area;i++)field[i]=INF;
        // A vehicle needs a staging lane around a covered flag, not a lane through the building.
        Vector3 target=SiteAt(goal);
        float stop=motor?vehicleReach67[goal]:0;
        int origin=Cell(target),reach=motor?CeilToInt(stop*.5f):3;
        int cx=origin%NX,cz=origin/NX;
        for(int x=Max(1,cx-reach);x<=Min(NX-2,cx+reach);x++)
        for(int z=Max(1,cz-reach);z<=Min(NZ-2,cz+reach);z++){
            int i=z*NX+x;
            if(cost[i]==0||cost[i]>25)continue;
            float d=Distance(spot[i],target);
            if(motor&&d>stop)continue;
            if(motor&&d>14.45f&&roadRegions67[i]!=throughRoad67)continue;
            if(motor&&d>8.5f&&feet[goal][i]>=INF&&!(UpperLane(spot[i])&&Drain(goal)))continue;
            floodQueue.Lower(i,RoundToInt(11*d),field);
        }
        while(floodQueue.TryTake(out int p)){
            for(int j=0;j<8;j++){
                int a=p+stride[j];if(cost[a]==0||!LinkedTile(p,a,j,motor))continue;
                if(j>=4&&(cost[p+(j%2==0?1:-1)]==0||cost[p+(j<6?NX:-NX)]==0))continue;
                int next=field[p]+cost[a]*(j<4?10:14)/10;
                if(next>=field[a])continue;
                floodQueue.Lower(a,next,field);
            }
        }
    }
    void FlagNavigation(Vector3 p,float radius){
        if(!navReady)return;
        int k=Cell(p),n=CeilToInt((radius+2.7f)*.5f);
        int cx=k%NX,cz=k/NX;
        for(int z=Max(1,cz-n);z<=Min(NZ-2,cz+n);z++)
        for(int x=Max(1,cx-n);x<=Min(NX-2,cx+n);x++)dirtyGrid.Add(z*NX+x);
    }
    void ChangedGround(Shell h){
        if(h.pavement)return;
        FlagNavigation(h.origin,.6f*Max(h.width,h.depth));
        chartDirty|=h.ruin||h.span;
        if(h.span&&(h.ruin||scarCount>0))UpdateTornEdges();
    }
    void NavigationUpdate(){
        RefreshCableNavigation();
        if(Time.time>=nextNav&&dirtyGrid.Count>0){
            nextNav=Time.time+.58f;
            Physics.SyncTransforms();
            bool changed=false;
            foreach(int i in dirtyGrid){
                byte f=footCost[i],m=carCost[i];Sample(i);
                changed|=f!=footCost[i]||m!=carCost[i];
            }
            foreach(int i in dirtyGrid)changed|=SurveyEdges(i,true);
            dirtyGrid.Clear();
            if(changed){
                // Continue the round robin even if more terrain changes arrive
                // before this pass finishes. An odd start needs one extra motor
                // update after its matching foot field has been refreshed.
                rebuildFields=2*SiteCount+(nextField&1);changes++;
            }
            if(chartDirty){RefreshCharts();chartDirty=false;}
        }
        if(rebuildFields>0){
            int j=nextField;
            nextField=(nextField+1)%(2*SiteCount);rebuildFields--;
            Flood(j/2,(j&1)!=0);
        }
    }
    int Nearest(Vector3 p,bool heavy=false,int range=5){
        int k=Cell(p),best=k;
        var cost=heavy?carCost:footCost;
        float score=1e6f;
        int cx=k%NX,cz=k/NX;
        for(int x=Max(1,cx-range);x<=Min(NX-2,cx+range);x++)
        for(int z=Max(1,cz-range);z<=Min(NZ-2,cz+range);z++){
            int i=z*NX+x;
            if(cost[i]==0||cost[i]>25)continue;
            float w=(spot[i]-p).sqrMagnitude;
            // Do not select a little parking recess inside a compound when
            // the closest lane leading out of it is also within range.
            if(heavy&&range>=10&&roadRegions67[i]!=throughRoad67)w+=2500;
            if(w<score){score=w;best=i;}
        }
        return best;
    }
    Vector3 NextTile(Vector3 p,int goal,bool motor,float bias,int lookahead=1){
        int[] dist=motor?wheels[goal]:feet[goal];
        byte[] price=motor?carCost:footCost;
        int k=Cell(p);
        if(price[k]==0||dist[k]>=INF){
            // A swimmer pushed against a hull may be outside the sampled cells.
            // Rejoin a nearby open water cell instead of steering at a dry tile through the ship.
            if(!motor&&arena==0&&p.y<WaterY+.16f&&Wet(p)){
                int exit=SwimCell(p,k,dist);
                if(exit>=0)return spot[exit];
            }
            k=Nearest(p,motor,5);
        }
        if(price[k]==0||dist[k]>=INF)return SiteAt(goal);
        int start=k;
        for(int j=0;j<lookahead;j++){
            int pick=-1;float score=1e8f;
            for(int t=0;t<8;t++){
                int a=k+stride[t];
                if(price[a]==0||!LinkedTile(k,a,t,motor)||dist[a]>=dist[k])continue;
                if(t>=4&&(price[k+(t%2==0?1:-1)]==0||price[k+(t<6?NX:-NX)]==0))continue;
                float s=dist[a]+price[a]*(t<4?0:.37f)+bias*(around[t].z+.546f*around[t].x);
                if(s<score){pick=a;score=s;}
            }
            if(pick<0)break;
            k=pick;
        }
        if(!motor&&k==start&&Distance(p,SiteAt(goal))<9)return SiteAt(goal);
        if(!motor&&k!=start&&footCost[start]==56&&footCost[k]==56&&Flat(spot[start]-p).sqrMagnitude>.25f){
            Vector3 swim=Flat(spot[k]-p);
            if(Physics.SphereCast(V(p.x,WaterY+.124f,p.z),.348f,swim.normalized,out _,swim.magnitude,Scenery,QueryTriggerInteraction.Ignore))
                return spot[start];
        }
        if(!motor&&k!=start&&footCost[start]<25&&(Flat(spot[start]-p)).sqrMagnitude>.26f){
            // Round corners through the current tile's centre when the direct shortcut is blocked.
            var ray=spot[k]-p;
            if(Physics.SphereCast(p+Up(.736f),.337f,ray.normalized,out _,ray.magnitude,Scenery,QueryTriggerInteraction.Ignore))
                return spot[start];
        }
        return spot[k];
    }
    bool SafeSpot(Vector3 at,out Vector3 p,float radius=.39f,bool checkMen=true){
        p=at;
        if(!TraceGround(at,out var hit,1,1.7f)||hit.normal.y<.67f)return false;
        p=hit.point+Up(.072f);
        if(Land(p)?p.y<Height(p)-.14f:p.y<WaterY+.135f)return false;
        if(Physics.CheckCapsule(p+Up(.473f),p+Up(1.475f),radius,Scenery|AllRigs|(checkMen?AllMen:0)))return false;
        return true;
    }
    Vector3 Landing(Vector3 center,int team,float near=2.3f,float far=13.7f,bool safe=true){
        var best=center;float top=-1e9f;
        float phase=Random.Range(0f,360f);
        for(int j=0;j<42;j++){
            var raw=center+Y(phase+j*137.5f)*XZ(Lerp(near,far,j/42f),0);
            if(Offshore(center)){
                if(AtSea(raw.x,raw.z)<0)continue;
            }else if(Abs(raw.x)>limitX-1||Abs(raw.z)>limitZ-1)continue;
            raw.y=Height(raw);
            if(!SafeSpot(raw,out var p))continue;
            float score=86-j;
            if(safe)foreach(var other in actors){
                if(other.team==team||!other.Live)continue;
                float d=(other.Pos-p).sqrMagnitude;
                if(d<1225)score-=Clamp(255-d*.26f,0,254);
            }
            if(score>top){top=score;best=p;}
            if(score>62)break;
        }
        if(top> -1e8f)return best;
        return Offshore(center)?center:spot[Nearest(center,false,12)]+Up(.1f);
    }
}
