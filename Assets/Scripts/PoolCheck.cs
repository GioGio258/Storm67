using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    void CheckBases(){
        for(int t=0;t<2;t++){
            var home=HQ(t);
            Check(GroundZone(t,home)&&Land(home),"playable HQ "+t+" stage="+stage+" pos="+home);
            if(Assault){
                Check(!GroundZone(t,HQ(1-t)),"enemy HQ excluded "+t);
                for(int i=FirstActive;i<=FirstActive+1;i++){
                    Check(GroundZone(t,SiteAt(i))&&GroundZone(t,Entry(i,t)),"current objective and approach "+i+" team "+t);
                }
                int locked=0;
                foreach(var site in sites)if(site.id/2!=stage&&!GroundZone(t,site.pos))locked++;
                Check(locked>=SiteCount-3,"distant sectors excluded "+locked);
            }
            foreach(var r in fleet)if(r.team==t&&!r.mapOff){
                if(r.Air){
                    Check(Naval?AtSea(r.pad.x,r.pad.z)==t:stage==0||r.Rotor?Distance(r.pad,InitialHQ(t))<AirServiceRadius:
                        InTheatre(r.pad,true)&&Flat(r.pad-HQ(t)).sqrMagnitude<42*42,"safe air reserve "+r.id);
                    Check(InPlay(t,HQ(1-t),r)&&InPlay(t,XZ(-499,456),r),"aircraft full range "+r.id);
                }else if(r.Land){
                    Check(r.berthDeferred?r.Land&&Assault:GroundZone(t,r.pad)&&
                        Distance(r.pad,RoadBase(t))<(Assault&&arena==1&&stage>0?93:BaseRadius)&&Land(r.pad),
                        "ground berth legal or explicitly deferred "+r.id+" "+r.pad);
                    bool clear=true;
                    foreach(var other in fleet)if(!r.berthDeferred&&!other.berthDeferred&&other!=r&&other.team==t&&!other.mapOff&&
                        (other.Land||other.Rotor)&&Distance(other.pad,r.pad)<(r.Bike||other.Bike?3.58f:6.71f))clear=false;
                    Check(clear,"separate parking "+r.id);
                }else Check(InPlay(t,r.pad,r)&&Sailable(r.pad)&&
                    (stage>0||(t==0?r.pad.z>255:r.pad.z< -70)),"valid shore berth "+r.id);
            }
        }
    }
    IEnumerator PoolTrial(){
        Time.captureDeltaTime=1f/25;
        EnterRound(true);player.invulnerable=Time.time+80;
        CheckBases();
        int prepared=actors.FindAll(u=>u.standby!=null&&u.Live).Count;
        int onMap=fleet.FindAll(r=>r.Land&&!r.mapOff&&!r.reserved).Count;
        Check(prepared>=Min(6,onMap)&&actors.TrueForAll(u=>u.standby==null||
            !u.standby.reserved&&u.standby.team==u.team&&(u.standby.Land?GroundZone(u.team,u.Pos):!u.Live&&u.lives==0)),
            "drivers near public parking "+prepared);
        Check(actors.FindAll(u=>u.standby!=null&&!u.standby.Land).Count==(arena==0?6:4),"air and sea crew awaiting deployment");
        yield return new WaitForSeconds(9.3f);
        Check(botBoardings==0&&fleet.TrueForAll(r=>r.Empty),"players have the first ten seconds");
        Rig claimed=null;
        if(Command("-claim")){
            claimed=fleet.Find(r=>r.team==side&&!r.reserved&&(arena==0?r.Boat:r.Land));
            Check(claimed!=null&&Board(player,claimed),"player takes public slot before timer");
        }
        yield return new WaitForSeconds(1.79f);
        if(claimed!=null)Check(Seat==claimed&&claimed.driver==player&&player.Live,
            "crew never takes the player's public vehicle");
        for(int t=0;t<2;t++){
            int driving=fleet.FindAll(r=>r.team==t&&!r.reserved&&r.driver!=null).Count;
            int publicCount=fleet.FindAll(r=>r.team==t&&!r.reserved&&!r.mapOff).Count;
            Check(driving>=publicCount-1,"AI dispatch "+t+" drivers="+driving+"/"+publicCount);
            Check(fleet.TrueForAll(r=>r.team!=t||r.reserved||r.Land||r.driver!=null),"pilot assigned "+t);
            Check(fleet.TrueForAll(r=>r.team!=t||!r.reserved||r.Empty),"reserve left to deployment "+t);
            for(int j=0;j<vehicles.Length;j++){
                if(IsBike(j)){Check(Available(j,t)==null,"bikes are map-only");continue;}
                var one=fleet.Find(r=>r.team==t&&r.type==j&&r.reserved);
                Check(Available(j,t)==one&&one!=null,"ready on deployment "+t+" type="+j);
            }
        }
        var car=fleet.Find(r=>r.team==side&&!r.reserved&&r.Land&&r.driver!=null&&r.driver!=player);
        freezeAI=true;
        if(car!=null){
            var who=car.driver;Leave(who,true);
            LocateTestRig(car,car.pad,car.homeYaw);
            car.crewReady=Time.time+CrewDelay;
            Check(!WaitingForCrew(car),"new vacancy protected");
            car.crewReady=Time.time-.03f;
            Check(SendDriver(who,car),"AI redeploys into a refreshed vehicle");
        }
        if(Assault){
            foreach(var u in actors)if(u!=player)Retire(u);
            foreach(var r in fleet)if(!r.reserved){r.blocked=true;r.go.SetActive(false);r.respawn=1e6f;}
            if(Seat!=null)Leave(player,true);
            for(int n=1;n<SectorTotal;n++){
                var before=HQ(0);var rear=HQ(1);
                var oldCamp=Landing(HQ(side),side,1,4);
                Teleport(player,oldCamp);
                var empty=fleet.Find(r=>r.team==side&&r.Land&&r.reserved&&r.Empty&&!r.blocked);
                Vector3 emptyPos=empty!=null?empty.pos:default,emptyPad=empty!=null?empty.pad:default;
                for(int j=FirstActive;j<FirstActive+2;j++){sites[j].closed=true;sites[j].owner=0;}
                NextStage();
                Check(stage==n&&Distance(HQ(0),before)>24&&Distance(HQ(1),rear)>24,"both HQs move with phase "+n);
                CheckBases();
                if(empty!=null){
                    Check(empty.Empty&&!empty.blocked&&empty.pos==emptyPos,"empty vehicle stays physically parked");
                    Check(empty.berthDeferred||GroundZone(side,empty.pad)&&(Distance(empty.pad,emptyPad)>6||GroundZone(side,emptyPad)),
                        "future ground berth follows the active phase");
                    if(arena==1&&!GroundZone(side,emptyPos)){
                        bool deferred=empty.berthDeferred;float retry=empty.searchBerthAt;
                        empty.berthDeferred=true;empty.searchBerthAt=Time.time+3;
                        Check(!StageReserve(empty)&&empty.pos==emptyPos,"no legal bay does not move a parked reserve");
                        empty.berthDeferred=deferred;empty.searchBerthAt=retry;
                        var test=fleet.Find(r=>r!=empty&&r.Land&&r.homeTeam==side&&!r.reserved);
                        if(test!=null){
                            test.pad=emptyPos;test.berthDeferred=false;test.searchBerthAt=0;
                            test.blocked=true;test.go.SetActive(false);RestoreRig(test);
                            Check(test.blocked||GroundZone(side,test.pos),"restore path never deploys into the old closed zone");
                            test.blocked=true;test.go.SetActive(false);test.respawn=1e6f;
                        }
                    }
                }
                if(!GroundZone(side,oldCamp)){
                    Check(player.evacUntil-Time.time>29.96f,"full 30 second transition allowance");
                    if(n==1){
                        yield return new WaitForSeconds(10.7f);
                        Check(player.Live&&away>10&&boundaryLeft>18&&evacuationWarning,"old front remains escapable after normal timeout");
                    }
                }
                yield return new WaitForSeconds(.37f);
                Teleport(player,Landing(HQ(side),side,1,4));
                yield return null;
                Check(away==0,"current HQ legal");
            }
            Teleport(player,Landing(HQ(1-side),1-side,1,4));yield return new WaitForSeconds(1.8f);
            Check(away>=1.5f&&away<3,"enemy base starts ten second timeout");
            yield return Snap(SectorKey+"Restricted");
            yield return new WaitForSeconds(8.66f);
            Check(page==Page.Deploy&&!player.Live,"ten seconds force a redeployment");
        }
        Debug.Log($"S67_POOL {Location} stage={stage} crew={botBoardings} botRecalls={botRecalls}");
    }
}
