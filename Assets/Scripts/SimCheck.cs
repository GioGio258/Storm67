using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    bool freezeAI;
    void BotReport(){
        foreach(var u in actors){
            string vehicle=u.ride==null?"foot":vehicles[u.ride.type];
            Debug.Log($"S67_UNIT t={u.team} id={u.id} {vehicle} {u.Pos:F1} aim={u.goal} speed={u.speed:F1} low={u.swimming} live={u.Live} hp={u.hp:F1} kills={u.kills} deaths={u.deaths} revives={u.revives} caps={u.caps} stuck={u.stuck:F1}");
        }
    }
    IEnumerator Simulation(){
        Time.captureDeltaTime=1f/21;
        EnterRound(true);
        var start=Time.realtimeSinceStartup;
        int n=0,stages=0;
        int wreck=WreckFlag,owner=-1,captures=0;
        int drain=!Assault&&arena==1?2:-1;
        int[] firstBelow={-1,-1};
        int underContest=0;
        int[] first={-1,-1},peak={0,0};int contested=0;
        int[] firstDry={-1,-1};
        float report=0;
        int heldBefore=0,activeTime=0;
        int invalidFeet=0;float measuredAt=0,stalled=0;Vector3 previous=Focus;
        int frameLimit=CeilToInt((duration+86*SectorTotal+30)*21);
        while(winner<0&&elapsed<duration+26&&n<frameLimit){
            if(n%7==2)foreach(var a in actors)if(a.Live&&a.ride==null&&Soil(a.Pos.x,a.Pos.z)>WaterY-.27f&&a.Pos.y<Soil(a.Pos.x,a.Pos.z)-.34f){
                if(invalidFeet<4)Debug.Log("S67_TERRAIN "+a.Pos+" floor "+Soil(a.Pos.x,a.Pos.z));
                invalidFeet++;
            }
            if(wreck>=0){
                var point=sites[wreck];
                for(int t=0;t<2;t++){
                    if(point.bodies[t]>0&&first[t]<0)first[t]=n;
                    peak[t]=Max(peak[t],point.bodies[t]);
                }
                if(n%4==0&&(firstDry[0]<0||firstDry[1]<0))
                    foreach(var u in actors)if(u!=player&&firstDry[u.team]<0&&u.Live&&u.ride==null&&
                        !u.swimming&&!u.glide&&InFlag(point,u.Pos)&&Land(u.Pos))firstDry[u.team]=n;
                if(point.Contested)contested++;
                if(owner!=point.owner){owner=point.owner;if(owner>=0)captures++;}
            }
            if(drain>=0){
                var below=sites[drain];
                if(below.Contested)underContest++;
                if(firstBelow[0]<0||firstBelow[1]<0)foreach(var a in actors){
                    if(a!=player&&firstBelow[a.team]<0&&a.ride==null&&CountsAt(below,a))
                        firstBelow[a.team]=n;
                }
            }
            if(elapsed>=report){
                ProgressLog();
                if(Command("-verbose")&&(n==0||report%60<1))BotReport();
                report+=15;
            }
            if(stage>stages){stages=stage;Debug.Log("S67_STAGE "+stage+" at "+elapsed.ToString("F1"));}
            if(page==Page.Down)player.downUntil=Time.time;
            if(page==Page.Deploy)Deploy();
            if(player.Live&&player.ride==null){
                int point=CurrentFocus(side);
                var p=player.Pos;
                float d=Distance(p,SiteAt(point));
                var desired=NextTile(p,point,false,0);
                testMove=d<8?default:Flat(desired-p).normalized;
                testRun=true;testJump=player.swimming;
                if(elapsed>measuredAt){
                    measuredAt=elapsed+.53f;
                    if(testMove.sqrMagnitude>.02f&&Distance(p,previous)<.424f){stalled+=.53f;testJump=true;}
                    else stalled=0;
                    if(stalled>1.5f&&Command("-verbose"))Debug.Log("S67_STALLED "+p+" toward "+desired+" goal "+point+" next "+feet[point][Cell(p)]);
                    previous=p;
                }
                if(stalled>.82f)testMove=Y(72*(FloorToInt(stalled)%2==0?1:-1))*testMove;

                var foe=ClosestFoe(player.Eye,side,47);
                bool shot=foe!=null&&ClearSight(player.Eye,foe.Aim);
                Vector3 aim=shot?foe.Aim-player.Eye:SiteAt(point)-p;
                yaw=Heading(aim);pitch=shot?-Asin(Clamp(aim.normalized.y,-1,1))*Rad2Deg:1;
                testFire=shot&&n%4==0;
                if(d<9)activeTime++;
                heldBefore=Max(heldBefore,playerCaptures);
                if(n%641==0)CallOrder();
            }
            n++;yield return null;
        }
        ProgressLog();BotReport();
        Debug.Log($"S67_PROFILE frames={n} time={Time.realtimeSinceStartup-start:F2} score={player.score} steps={activeTime} retreats={restTrips} sheltered={restVisits} crews={botBoardings} passengers={passengers} drops={airJumps} fixes={bridgeFixes} grounded={botGrounds} playerCaps={heldBefore} rally={frontJoins} simMode={ModeName}");
        if(wreck>=0){
            Debug.Log($"S67_WRECK_PLAY n={teamSize*2} entry={first[0]/21f:F1}/{first[1]/21f:F1} dry={firstDry[0]/21f:F1}/{firstDry[1]/21f:F1} peak={peak[0]}/{peak[1]} captures={captures} contested={contested/21f:F1}");
            Check(firstDry[0]>=0&&firstDry[1]>=0,"both teams landed on E during a live match");
        }
        if(drain>=0){
            Debug.Log($"S67_CITY_PLAY n={teamSize*2} entry={firstBelow[0]/21f:F2}/{firstBelow[1]/21f:F2} contested={underContest/21f:F2}");
            Check(firstBelow[0]>=0&&firstBelow[1]>=0,"both teams reached the lower capture zone during the match");
        }
        Check(winner>=0&&page==Page.Results,"match decided");
        if(Assault)Check(frontJoins>0,"reinforcement pads in use "+frontJoins);
        Check(invalidFeet==0,"no participants below terrain count="+invalidFeet+" prevented="+floorCorrections);
        Check(actors.Count==teamSize*2&&botBoardings>=4,"both sides deploy with vehicles");
        Check(botShots>=50&&losses>3,"engaged opposing team "+botShots);
        Check(totalCaptures>0,"point changed hands "+totalCaptures);
        Check(!mast.ruin&&mast.floors==mast.baseline.Length&&mast.permanent,"landmark persists through entire match");
        Check(heldBefore>0||player.kills>0,"player contributed");
        Check(elapsed>31,"time to act "+elapsed);
        yield return Snap("End"+(Assault?"B":"C")+(arena==1?"2":"1")+(teamSize==32?"64":""));
    }

}
