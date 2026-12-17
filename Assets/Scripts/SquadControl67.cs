using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    SquadDirective67 directive;
    readonly int[] musterPads=new int[4];
    RallyField67 musterField;
    int musterCell,musterRevision,musterFront;
    float musterYaw;
    bool musterReady,musterRecorded;
    int squadCaps,musters;
    int order=>directive.Objective;
    float orderTime=>directive.EndsAt;
    bool SquadMate(Unit u)=>player!=null&&u!=player&&u.team==side&&u.squad==player.squad;
    static bool CanMuster(Unit u)=>u.Live&&!u.swimming&&!u.glide&&u.cable==null&&u.ride==null&&u.standby==null;
    bool CanCallMuster=>playing&&!walking&&player!=null&&CanMuster(player)&&
        !InLink&&GroundZone(side,player.Pos)&&Time.time-player.grounded<.39f;
    int SquadPosition(Unit u)=>slot(u)&3;
    bool IsMuster=>directive.Action==SquadAction67.Rally;
    bool MusterLive=>IsMuster&&!directive.Expired(Time.time);
    Vector3 MusterPoint=>spot[musterCell];
    bool MusterDry(int i)=>footCost[i]>0&&footCost[i]<=25&&GroundZone(side,spot[i]);
    void CallOrder(){
        if(!active||walking)return;
        var v=VrPointing?VrLook:LookDirection;var origin=player.Eye;
        float best=float.PositiveInfinity;int k=-1;
        foreach(var a in sites){
            if(a.closed)continue;
            var delta=a.pos+Up(3)-origin;
            float distance=delta.magnitude;
            float cost=SquadDirective67.AimRank(Vector3.Dot(v,delta/Max(.01f,distance)),distance);
            if(cost<best){best=cost;k=a.id;}
        }
        if(k>=0)MarkSite(k);
        else if(Time.time>=orderHintAt){
            orderHintAt=Time.time+2.3f;
            Notify(vr?"对准据点，或在地图中选择":"对准据点按 Q，或在 M 地图选择",1.7f);
        }
    }
    float orderHintAt;
    void MarkSite(int k){
        if(player==null||walking||k<0||k>=SiteCount||sites[k].closed)return;
        directive.SetSite(k,sites[k].owner==side,Time.time);
        foreach(var a in actors)if(SquadMate(a)){
            a.planAt=0;a.goal=k;
        }
        Sound("mark",.583f);Notify("小队指令    /    "+OrderName()+" "+Letter(k)+"  "+sites[k].name);
    }
    string OrderName()=>directive.Action==SquadAction67.Rally?"集结":
        directive.Action==SquadAction67.Defend?"固守":"夺取";
    void ClearSquadOrder(bool announced=false){
        if(!directive.Active)return;
        directive.Clear();musterReady=false;
        foreach(var a in actors)if(SquadMate(a))a.planAt=0;
        if(announced){Sound("tap",.31f);Notify("小队恢复自由行动",1.4f);}
    }
    bool ChangeSquadObjective(Site site,int owner){
        if(site.id!=order)return false;
        if(owner!=side){directive.Lost(Time.time);return false;}
        bool supported=false;
        foreach(var u in actors)if((u==player||SquadMate(u))&&CountsAt(site,u)){supported=true;break;}
        if(supported){
            squadCaps++;battleNotes.Add(BattleEvent67.SquadCapture,site.id,elapsed);
            Notify("小队已控制 "+Letter(site.id)+(Assault&&side==0?"":"，就地固守"),2.35f);
        }
        if(Assault&&side==0)ClearSquadOrder();
        else directive.Secured(Time.time,false);
        return supported;
    }
    bool MusterLine(Vector3 a,Vector3 b){
        var off=b-a;float dist=off.magnitude;
        if(dist<.12f)return true;
        if(Abs(off.y)>1.44f)return false;
        if(Physics.SphereCast(a+Up(.76f),.32f,off/dist,out _,dist,Scenery,QueryTriggerInteraction.Ignore))return false;
        for(int j=1,n=Max(1,CeilToInt(dist/1.55f));j<=n;j++){
            var point=Vector3.Lerp(a,b,j/(float)n);int i=Cell(point);
            if(!MusterDry(i)||Abs(spot[i].y-point.y)>1.08f)return false;
        }
        return true;
    }
    bool CallMuster(){
        if(!CanCallMuster){Notify("在可站立的干地上发起小队集结",1.85f);return false;}
        var p=player.Pos;
        int at=Nearest(p,false,2);
        if(!MusterDry(at)||Distance(spot[at],p)>3.8f||!MusterLine(p,spot[at])){
            Notify("这里没有安全的集结位置",1.85f);return false;
        }
        musterCell=at;musterYaw=yaw;musterRecorded=false;
        directive.SetRally(Time.time);LayMuster();
        Sound("mark",.52f);Notify("小队集结    /    就近到标记处",2.2f);
        return true;
    }
    void ToggleMuster(){
        if(MusterLive)ClearSquadOrder(true);
        else CallMuster();
    }
    void LayMuster(){
        musterField??=new RallyField67(NX,footCost,passages);
        musterField.Begin(musterCell,Assault?groundMask:null,side);
        musterFront=frontRevision;musterRevision=changes;musterReady=false;
    }
    void PickMusterPads(){
        for(int n=0;n<musterPads.Length;n++)musterPads[n]=-1;
        musterPads[0]=musterCell;
        var center=MusterPoint;
        int cx=musterCell%NX,cz=musterCell/NX;
        for(int n=1;n<musterPads.Length;n++){
            var desired=center+Y(musterYaw)*XZ((n-2)*4.9f,n==2?-5.2f:-3.5f);
            float best=float.PositiveInfinity;
            for(int z=Max(1,cz-4);z<=Min(NZ-2,cz+4);z++)
            for(int x=Max(1,cx-4);x<=Min(NX-2,cx+4);x++){
                int i=x+z*NX;
                if(!musterField.Reached(i)||!MusterDry(i))continue;
                var point=spot[i];
                bool used=false;
                for(int k=0;k<n;k++)if(musterPads[k]>=0&&Flat(point-spot[musterPads[k]]).sqrMagnitude<8.4f){used=true;break;}
                if(used||Flat(point-center).sqrMagnitude>53)continue;
                float score=(point-desired).sqrMagnitude;
                if(score>=best||!MusterLine(center,point))continue;
                best=score;musterPads[n]=i;
            }
        }
    }
    void SquadCommandFrame(){
        if(!directive.Active)return;
        if(directive.Expired(Time.time)||(order>=0&&sites[order].closed)){
            ClearSquadOrder();
            return;
        }
        if(!IsMuster)return;
        if(musterFront!=frontRevision||!MusterDry(musterCell)){ClearSquadOrder();return;}
        if(musterReady&&musterRevision!=changes)LayMuster();
        if(!musterReady&&musterField.Advance(384)){PickMusterPads();musterReady=true;}
        if(!musterReady||musterRecorded)return;
        int needed=0,near=0;
        foreach(var u in actors){
            if(!SquadMate(u)||!CanMuster(u)||!MusterCanRoute(u))continue;
            needed++;if(MusterInPlace(u))near++;
        }
        if(needed>0&&near==needed){
            musterRecorded=true;musters++;battleNotes.Add(BattleEvent67.Assembled,near,elapsed);
            Sound("ding",.35f);Notify("小队已集结    /    "+near+" 名队员就位",2.1f);
        }
    }
    bool MusterCanRoute(Unit u){
        if(!musterReady||musterPads[SquadPosition(u)]<0)return false;
        var p=u.Pos;int cell=Cell(p);
        return musterField.Reached(cell)&&Abs(spot[cell].y-p.y)<1.68f;
    }
    bool MusterInPlace(Unit u){
        int pick=musterPads[SquadPosition(u)];
        return musterReady&&pick>=0&&(spot[pick]-u.Pos).sqrMagnitude<=2.34f;
    }
    bool MusterSteer(Unit u,out Vector3 direction){
        direction=default;
        if(!MusterLive||!SquadMate(u)||!CanMuster(u)||!MusterCanRoute(u))return false;
        if(MusterInPlace(u))return true;
        var p=u.Pos;int i=Cell(p),next=musterField.Step(i);
        var pad=spot[musterPads[SquadPosition(u)]];
        if((pad-p).sqrMagnitude<88&&MusterLine(p,pad)){direction=Flat(pad-p).normalized;return true;}
        if(next==i||!MusterDry(next)||!MayWalk(i,musterField.Direction(i),next))return false;
        direction=Flat(spot[next]-p).normalized;return true;
    }
    string SquadStatus(Unit u){
        if(u.down)return "待救";
        if(!u.Live)return "部署";
        if(u.ride!=null||u.standby!=null)return "载具";
        if(u.cable!=null)return "乘索";
        if(u.swimming)return "涉水";
        if(u.glide)return "空降";
        if(IsMuster)return !musterReady?"规划":!MusterCanRoute(u)?"待命":MusterInPlace(u)?"到位":"集结";
        if(order>=0&&u.goal==order)return CountsAt(sites[order],u)?"到位":OrderName();
        return "行动";
    }
}
