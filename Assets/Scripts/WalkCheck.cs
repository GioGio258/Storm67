using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    IEnumerator WalkCheck(){
        if(loadStep!=0){
            checks=roundChecks;errors=roundErrors;
            Check(!walking&&!playing&&actors.Count==0&&page==Page.Lobby&&collapseCount==0&&bridges.TrueForAll(b=>!b.ruin),"free walk leaves a fresh arena");
            quickRestart=false;EnterRound();
            Check(page==Page.Deploy&&!walking&&actors.Count==teamSize*2,"match retains roster and rules");
            Deploy();yield return new WaitForSeconds(.64f);
            Check(active&&elapsed>.5f&&actors.FindAll(a=>a.Live).Count>5&&!PracticeSupply(player),"match simulates normally and no infinite supplies leak");
            yield break;
        }
        BeginSurvey(0);
        yield return Tap(px+279,52);
        yield return new WaitForSeconds(.43f);
        Check(walking&&active&&actors.Count==1&&player.score==0,"walk from tour with one player");
        if(walking){
            Check(!ui.front&&away==0,"no dark front overlay in trial");
            var old=player.Pos;var oldRide=Seat;
            if(oldRide==null){
                var outer=PracticeMapLimit(V(2100,old.y,old.z),false);
                Teleport(player,outer+XZ(6,0));BoundaryStep(42);
                Check(player.Live&&Focus==outer&&away==0&&boundaryLeft==0,"outer map edge prevents escape without recall or countdown");
                Teleport(player,old);
            }
        }
        if(!walking)yield break;
        var tag=SectorKey+"Walk"+(Assault?"Break":"");
        yield return Snap(tag+"Start");
        if(WreckFlag>=0){
            Check(Seat!=null&&walkIndex==cables.Count+SiteCount,"Wake starts in a vehicle");
            WalkJump(walkIndex-1);yield return new WaitForSeconds(.45f);
            Check(active&&Seat==null&&walkIndex==cables.Count+WreckFlag&&InFlag(sites[WreckFlag],Focus)&&
                  !player.swimming&&walkLabel.StartsWith(Letter(WreckFlag)+" "),"one step left to G");
            yield return Snap(tag+"Wreck");
        }
        if(arena==1)Check(cables.TrueForAll(c=>c.authored),"Vegas trial never uses a stock cable or lift");
        Check(!mast.ruin&&Abs(rain-WeatherCycle67.Sample(arena,climate,0).rain)<.02f,"free walk shows the map starting weather and keeps landmarks");
        for(int i=0;i<SiteCount;i++){
            PageTo(Page.Orders);OrderFromMap(i);yield return new WaitForSeconds(.47f);
            if(wakeCamp67.Count==3&&layout.points[i].id==(Assault?"2A":"B")){
                var b=wakeCamp67[0];
                Check(Distance(player.Pos,b.World(7.58f,0,b.bays[1]))<.2f&&
                    Vector3.Dot(LookDirection,Y(b.yaw)*Vector3.left)>.91f,"courtyard trial faces the west entrance");
                yield return Snap("CampArrival",true,1440,810);
            }
            Check(active&&Distance(player.Pos,SiteAt(i))<15.2f&&!player.swimming&&TraceGround(player.Pos,out _,.16f,.21f),"flag stop "+Letter(i)+" p="+player.Pos);
        }
        player.reserve[0]=0;player.rounds[0]=0;player.kit=0;Recharge(player);
        Check(PracticeSupply(player)&&player.recharge>Time.time,"zero carried reserve still begins an ordinary reload in free walk");
        player.recharge=Time.time+.001f;yield return null;yield return null;
        Check(player.Remaining>0&&player.reserve[0]==0,"practice replenishes the magazine without consuming reserves");
        player.tosses=0;player.orbAt=0;
        int count=bolts.Count;Orb(player,LookDirection);
        Check(bolts.Count==count+1&&player.tosses==0&&player.orbAt>Time.time,"unlimited throw keeps its cooldown");
        pitch=68;third=false;
        yield return new WaitForSeconds(.24f);
        Check(heroIndex>=0&&ShowingBody67,
            "free walk uses the same skinned first-person body as the match");
        for(int i=0;i<4;i++){
            int old=selected;WalkRole(1);
            Check(selected==(old+1)%4&&player.role==selected&&player.Live,"change class "+i);
        }
        for(int k=0;k<vehicles.Length;k++){
            WalkJump(cables.Count+SiteCount+k);yield return new WaitForSeconds(.23f);
            Check(Seat!=null&&Seat.type==k&&Seat.driver==player,"drive "+k);
        }
        WalkJump(cables.Count+SiteCount+WingIndex);
        var plane=Seat;
        if(plane!=null&&plane.Wing){
            yield return new WaitForSeconds(.55f);
            WalkJump(walkIndex);
            Check(Seat==plane&&player.Driver&&Vector3.Distance(Focus,plane.pad)<.33f,"retry returns to aircraft entry");
        }
        WalkJump(0);
        if(Seat!=null)Leave(player,true);
        yield return new WaitForSeconds(.43f);Hurt(player,null,500,player.Pos);
        yield return new WaitForSeconds(.32f);
        Check(active&&player.hp>=99&&player.score==0&&player.deaths==0&&winner<0,"auto return after fall");
        var span=bridges[1];Displace(span.origin+Up(.12f),7.2f*.842f,7.6f,false);
        yield return new WaitForSeconds(.43f);
        Check((arena==0?span.permanent&&!span.damaged:span.ruin)&&player.score==0&&winner<0&&totalCaptures==0,"damage without rank, captures or match result");
        Pause();yield return Snap(tag+"Pause");
        loadStep=1;roundChecks=checks;roundErrors=errors;
        yield return Tap(245,py-293+557);
        if(!transition&&loadStep==1)Check(false,"pause to deploy");
    }

}
