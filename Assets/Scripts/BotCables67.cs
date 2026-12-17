using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    sealed class CableField {
        public readonly byte[] entry=new byte[Area],step=new byte[Area];
        public int revision;
    }
    sealed class CableAccess {
        public Cable span;
        public int cell;
        public bool reverse;
        public Vector3 Start=>span.Landing(reverse);
        public Vector3 Away=>span.look*(reverse?1:-1);
    }
    readonly List<CableAccess> cableAccess=new List<CableAccess>(24);
    CableField[] cableFields;
    CableField spareCableField;
    CableFlow67 cableSolver;
    bool cableRebuild;
    int cableFieldFront,cableFieldChanges,cableBoarded,cableFinished;
    float checkCablesAt;

    int CableAccessCell(Vector3 p){
        int at=Cell(p),x=at%NX,z=at/NX,best=0;
        float score=4.35f*4.35f;
        for(int j=Max(1,z-3);j<=Min(NZ-2,z+3);j++)
        for(int i=Max(1,x-3);i<=Min(NX-2,x+3);i++){
            int k=j*NX+i;
            if(footCost[k]==0||footCost[k]>25||passages[k]==0)continue;
            var step=spot[k];
            float d=(step-p).sqrMagnitude;
            if(d>=score||Abs(step.y-p.y)>1.16f||!FreeLine(step+Up(.84f),p+Up(.84f)))continue;
            score=d;best=k;
        }
        return best;
    }
    void CablePortals(){
        cableAccess.Clear();
        foreach(var line in cables){
            if(!line.authored||!line.crossing)continue;
            int a=CableAccessCell(line.a),b=CableAccessCell(line.b);
            if(a==0||b==0||a==b)continue;
            cableAccess.Add(new CableAccess{span=line,cell=a});
            cableAccess.Add(new CableAccess{span=line,cell=b,reverse=true});
        }
    }
    bool StageAdmits(FrontPlan plan,Vector3 p,int team){
        if(plan==null)return GroundZone(team,p);
        return InTheatre(p,false)&&(plan.mask[Cell(p)]&(1<<team))!=0;
    }
    bool CablePassable(Cable span,int team,FrontPlan plan){
        if(!StageAdmits(plan,span.a,team)||!StageAdmits(plan,span.b,team))return false;
        if(!Assault)return true;
        // A short hop across a marked edge is allowed; an entire leg through
        // inactive sectors would outlast the usual exit warning.
        float outside=0;
        for(int j=1;j<=32;j++){
            if(StageAdmits(plan,span.Foot(j/32f),team))outside=0;
            else if((outside+=span.time/28)>7.9f)return false;
        }
        return true;
    }
    bool WakeFrontRoutes=>arena==0&&Assault;
    IEnumerator PrepareCableNavigation(){
        CablePortals();
        if(cableAccess.Count==0&&!WakeFrontRoutes)yield break;
        cableFields=new CableField[SiteCount*2];
        cableSolver=new CableFlow67(NX,footCost,passages);
        yield return RebuildCableFields(WakeFrontRoutes);
    }
    IEnumerator RebuildCableFields(bool precompute=false){
        cableRebuild=true;
        int generation=frontRevision,revision=changes;
        int first=Assault&&!precompute?stage:0,last=precompute?fronts.Length:first+1;
        var allowed=new byte[Area];
        for(int phase=first;phase<last;phase++){
            var plan=Assault?fronts[phase]:null;
            for(int i=0;i<Area;i++)
                allowed[i]=EdgeCell(i)?(byte)0:plan!=null?plan.mask[i]:(byte)3;
            for(int team=0;team<(Assault?2:1);team++){
                var arrivals=new Dictionary<int,List<CableFlow67.Link>>();
                for(int i=0;i<cableAccess.Count;i++){
                    var a=cableAccess[i];var b=cableAccess[i^1];
                    if(!CablePassable(a.span,team,plan))continue;
                    if(!arrivals.TryGetValue(b.cell,out var list))arrivals.Add(b.cell,list=new List<CableFlow67.Link>(1));
                    list.Add(new CableFlow67.Link(a.cell,b.cell,CableFlow67.RidePrice(a.span.time),(byte)(i+1)));
                }
                int begin=plan==null?0:plan.first,end=plan==null?SiteCount:begin+2;
                for(int goal=begin;goal<end;goal++){
                    var field=spareCableField??new CableField();spareCableField=null;
                    cableSolver.Begin(allowed,1<<team,arrivals,field.entry,field.step);
                    var at=SiteAt(goal);int cell=Cell(at),cx=cell%NX,cz=cell/NX;
                    for(int z=Max(1,cz-4);z<=Min(NZ-2,cz+4);z++)
                    for(int x=Max(1,cx-4);x<=Min(NX-2,cx+4);x++){
                        int i=z*NX+x;
                        if(footCost[i]>0&&footCost[i]<=25&&(!WakeFrontRoutes||Abs(spot[i].y-at.y)<2.8f))
                            cableSolver.Goal(i,RoundToInt(11*Distance(spot[i],at)));
                    }
                    float until=Time.realtimeSinceStartup+.002f;
                    while(!cableSolver.Advance(384))
                        if(Time.realtimeSinceStartup>=until){yield return null;until=Time.realtimeSinceStartup+.002f;}
                    if(generation!=frontRevision){spareCableField=field;cableRebuild=false;yield break;}
                    field.revision=revision;
                    int key=goal+team*SiteCount;
                    spareCableField=cableFields[key];cableFields[key]=field;
                    yield return null;
                }
            }
        }
        cableFieldFront=generation;cableFieldChanges=revision;cableRebuild=false;
        checkCablesAt=Time.time+2.35f;
    }
    void RefreshCableNavigation(){
        if(cableFields==null||cableRebuild||Time.time<checkCablesAt)return;
        if(cableFieldFront!=frontRevision&&WakeFrontRoutes){
            var field=cableFields[FirstActive];
            if(field!=null&&field.revision==changes){cableFieldFront=frontRevision;cableFieldChanges=changes;}
        }
        if(cableFieldFront!=frontRevision||cableFieldChanges!=changes)
            StartCoroutine(RebuildCableFields());
    }
    CableField ObjectiveField(Unit u,int goal){
        if(cableFields==null||goal<0||goal>=SiteCount||Assault&&goal/2!=stage)return null;
        return cableFields[goal+(Assault?u.team*SiteCount:0)];
    }
    bool FrontWalk(Unit u,int goal,out Vector3 dir){
        dir=default;
        if(!WakeFrontRoutes||u.glide||u.ride!=null)return false;
        var field=ObjectiveField(u,goal);
        if(field==null)return false;
        var p=u.Pos;int cell=Cell(p);
        int dirIndex=field.step[cell]-1;
        // Step zero is also used by goal seeds. Let the normal perimeter
        // behavior handle a unit actually inside the capture footprint.
        if(dirIndex<0||dirIndex>=8||Abs(spot[cell].y-p.y)>2.9f)return false;
        int next=cell+stride[dirIndex];
        if(!MayWalk(cell,dirIndex,next)||!GroundZone(u.team,spot[next]))return false;
        if(dirIndex>=4&&(!GroundZone(u.team,spot[cell+(dirIndex%2==0?1:-1)])||
                         !GroundZone(u.team,spot[cell+(dirIndex<6?NX:-NX)])))return false;
        dir=Flat(spot[next]-p).normalized;
        return true;
    }
    void ForgetCableApproach(Unit u){
        u.cableChoice=0;u.cableQueueAt=u.cableStall=u.cableWalkAt=0;
    }
    void AbortCableApproach(Unit u,float wait){
        ForgetCableApproach(u);u.cableRetry=Time.time+wait;
    }
    bool RouteByCable(Unit u,float dt){
        if(cableFields==null||u.goal<0||u.glide||u.standby!=null||u.ride!=null||
           Time.time<u.cableRetry||u.target!=null&&u.target.Live&&(u.target.Pos-u.Pos).sqrMagnitude<14*14){
            ForgetCableApproach(u);return false;
        }
        var field=ObjectiveField(u,u.goal);
        if(field==null){ForgetCableApproach(u);return false;}
        var pos=u.Pos;
        int cell=Cell(pos);
        if(footCost[cell]==0||Abs(spot[cell].y-pos.y)>1.8f){
            cell=Nearest(pos,false,3);
            if(Flat(spot[cell]-pos).sqrMagnitude>6.6f*6.6f){ForgetCableApproach(u);return false;}
        }
        byte key=field.entry[cell];
        if(key==0||key>cableAccess.Count||field.step[cell]==0){ForgetCableApproach(u);return false;}
        var pick=cableAccess[key-1];
        if(!GroundZone(u.team,pick.Start)||pick.span==u.lastCable&&Time.time<u.reboardAt){
            ForgetCableApproach(u);return false;
        }
        if(u.cableChoice!=key){ForgetCableApproach(u);u.cableChoice=key;}
        float range=Distance(pos,pick.Start);
        Vector3 to;
        if(range<6.4f&&!u.swimming&&FreeLine(u.Eye,pick.Start+Up(1.15f))){
            if(u.cableQueueAt==0)u.cableQueueAt=Time.time;
            int ahead=0;
            foreach(var other in actors){
                if(other==u||!other.Live||other.cableChoice==0||other.cableChoice>cableAccess.Count||other.cableQueueAt==0||other.cable!=null)continue;
                var gate=cableAccess[other.cableChoice-1];
                if(gate.span!=pick.span||Distance(other.Pos,gate.Start)>8)continue;
                if(other.cableQueueAt<u.cableQueueAt||other.cableQueueAt==u.cableQueueAt&&other.id<u.id)ahead++;
            }
            if(Time.time-u.cableQueueAt>Min(30,4.8f+(ahead+1)*(pick.span.time+2))){
                AbortCableApproach(u,5.7f);return false;
            }
            if(ahead==0&&pick.span.rider==null&&Time.time>=pick.span.accessAfter){
                if(range<2.30f&&StartCable(u,pick.span,pick.reverse)){
                    ForgetCableApproach(u);cableBoarded++;return true;
                }
                to=pick.Start;
            }else{
                // Keep the arrival capsule clear of both queues.
                var across=Vector3.Cross(Vector3.up,pick.Away)*((u.id&1)==0?1:-1);
                to=pick.Start+pick.Away*(3.25f+Min(3,ahead)*.61f)+across*1.32f;
                int stand=CableAccessCell(to);
                if(stand!=0&&GroundZone(u.team,spot[stand]))to=spot[stand];
                else to=range<2.4f?pos+pick.Away*1.77f:pos;
            }
        }else{
            if(range>8)u.cableQueueAt=0;
            byte dir=field.step[cell];
            int next=dir==CableFlow67.Here?cell:cell+stride[dir-1];
            if(footCost[next]==0||!GroundZone(u.team,spot[next])||next!=cell&&(passages[cell]&(1<<(dir-1)))==0){
                AbortCableApproach(u,1.76f);return false;
            }
            to=dir==CableFlow67.Here?pick.Start:spot[next];
        }
        if(Time.time>=u.cableWalkAt){
            if(u.cableWalkAt>0&&u.cableQueueAt<=0&&Flat(pos-u.cableProgress).sqrMagnitude<.19f)
                u.cableStall+=.65f;
            else u.cableStall=0;
            u.cableWalkAt=Time.time+.65f;u.cableProgress=pos;
            if(u.cableStall>1.89f){AbortCableApproach(u,2.55f);return false;}
        }
        var wish=Flat(to-pos);
        float distance=wish.magnitude;
        var heading=distance>.073f?wish/distance:Vector3.zero;
        if(distance>.073f)u.yaw=MoveTowardsAngle(u.yaw,Heading(heading),dt*396);
        u.aimAt=Max(u.aimAt,Time.time+.22f);u.duck=false;
        u.go.transform.rotation=Y(u.yaw);
        if(distance>.1f&&range>7&&!u.swimming)heading=Vector3.Lerp(heading,Separation(u,heading),.55f);
        MoveMan(u,heading,Min(5.61f,distance*7),u.swimming,dt);
        Pose(u,dt);
        return true;
    }
}
