using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    IEnumerator IslandRopesTrial(){
        foreach(var line in cables){
            Check(line.crossing&&line.run>120&&Land(line.a)&&Land(line.b),"long safe island link "+line.label);
            foreach(bool backwards in new[]{false,true}){
                var p=line.Landing(backwards);var q=line.Landing(!backwards);
                yield return Dress(0,p+Up(.035f),Vector3.Lerp(p,q,.04f)+Up(1.6f));
                int before=shots,trips=cableJourneys;
                Check(CableNear(Focus,out bool top)==line&&top==backwards,"found island rope end");
                Check(StartCable(player,line,backwards),"grab island rope");
                testFire=true;yield return new WaitForSeconds(1.4f);testFire=false;
                Check(shots>before,"firearm works while sliding");
                float until=Time.time+line.time*1.7f;
                while(player.cable!=null&&Time.time<until)yield return null;
                Check(player.cable==null&&cableJourneys==trips+1&&Vector3.Distance(Focus,q)<.85f,
                    "finished island route each way "+line.label);
                if(player.cable!=null)StopCable(player);
            }
        }
    }
    StudioRules WakeCableFixture(){
        // In-memory test data only. Keep the real profile file out of this QA.
        var rules=new StudioRules();
        int slot=0;
        foreach(var pair in new[]{(30f,11f,-101f,146f),(50f,9f,184f,7f)}){
            var a=AtGround(pair.Item1,pair.Item2);var b=AtGround(pair.Item3,pair.Item4);
            rules.cables.Add(new StudioCable{map=arena,game=(int)mode,id=slot++,
                ax=RoundToInt(a.x*10),ay=RoundToInt(a.y*10),az=RoundToInt(a.z*10),
                bx=RoundToInt(b.x*10),by=RoundToInt(b.y*10),bz=RoundToInt(b.z*10)});
        }
        rules.cables.Add(new StudioCable{map=arena,game=1-(int)mode,id=0,hidden=true});
        return rules;
    }
    IEnumerator CheckCableEditor(StudioRules fixture){
        EnterLab((int)LabTab.Cable);
        foreach(var row in fixture.cables)if(!row.hidden){
            FrameCable(row.id-labCable);
            SaveCableEdit(row,"测试滑索");
        }
        FrameCable(-labCable);
        Check(studioSpans[0]?.visual&&studioSpans[1]?.visual,"synthetic custom routes have both previews");
        var removed=studioSpans[0]?.visual;
        var retained=studioSpans[1]?.visual;
        yield return Tap(InspectorX+150,467);
        Check(CableChange(working,0)==null&&studioSpans[0]==null&&(!removed||!removed.activeSelf)&&
            CableChange(working,1)!=null&&retained&&studioSpans[1]?.visual==retained,"delete whole route and both ends; keep other mesh");
        ChangeHistory(false);
        Check(CableChange(working,0)!=null&&studioSpans[0]?.visual,"undo restores route and both ends");
        ChangeHistory(true);
        Check(CableChange(working,0)==null&&studioSpans[0]==null,"redo removes whole route");
        FinishDesign(LabAction.Lobby);
        Check(!HasOverrides(profile.rules)&&cables.Count==0,"preview-only exercise did not change the saved scheme");
    }
    IEnumerator CheckIslandBots(){
        if(WreckFlag<0)yield break;
        var bot=actors.Find(u=>u!=player&&u.team==side);
        foreach(var line in cables){
            var far=CableAccessCell(line.b);
            Check(far>0&&CableAccessCell(line.a)>0,"bot has dry navigation access to both ends "+line.label);
            if(far==0)continue;
            yield return Dress(0,AtGround(-57,179)+Up(.04f),SiteAt(WreckFlag));
            Spawn(bot,spot[far]+Up(.045f));bot.goal=WreckFlag;
            int joins=cableBoarded,done=cableFinished;
            bool wet=false,wrong=false;float until=Time.time+line.time*2+9;
            while(Time.time<until&&cableFinished==done){
                BotMarch(bot,Time.deltaTime);wet|=bot.swimming;
                if(bot.cable!=null)wrong|=bot.cable.line!=line;
                yield return null;
            }
            Check(cableBoarded==joins+1&&cableFinished==done+1&&!wet&&!wrong&&Vector3.Distance(bot.Pos,line.a)<1.35f,
                $"bot travels ashore using saved custom route {line.slot} boarded={cableBoarded-joins} arrived={cableFinished-done} wet={wet}");
            Retire(bot);
        }
        Debug.Log($"S67_BOTCABLE synthetic=true joined={cableBoarded} arrived={cableFinished}");
    }
    IEnumerator CableTrial(){
        Time.captureDeltaTime=1f/(Command("-coarsetick")?21:Command("-fasttick")?60:32);
        Check(cables.Count==(arena==1?15:0),"default route count by map");
        if(arena==0){
            if(!Command("-customroutes"))yield break;
            var fixture=WakeCableFixture();
            Check(CableProfileValid(fixture.cables),"previous slot IDs 0 and 1 and legacy hidden record open normally");
            if(!Assault)yield return CheckCableEditor(fixture);
            InstallSavedCables(fixture);Physics.SyncTransforms();
            Check(cables.Count==2&&cables.TrueForAll(c=>c.authored),"only saved custom routes spawn");
            yield return PrepareCableNavigation();
            QuietTest();
            yield return IslandRopesTrial();
            yield return CheckIslandBots();
            yield break;
        }
        QuietTest();
        bool photos=!Command("-quick");
        bool verbose=Command("-verbose");
        var first=cables[0];
        var post=sites[System.Array.FindIndex(layout.points,g=>g.alt< -3)];
        PageTo(Page.Orders);cableLayer=true;
        yield return Snap("StripRopes");yield return null;
        yield return Tap(cableButtons[0].x,cableButtons[0].y);
        Check(waypoint==first&&page==Page.Play,"click on transit map sets a marker");waypoint=null;cableLayer=false;
        if(!active)PageTo(Page.Play);
        var ally=actors.Find(u=>u!=player&&u.team==side);
        foreach(var c in cables){
            StopCable(player);third=false;
            var spot=c.a;
            var approach=c.look;
            yield return Dress(0,spot+Up(.031f),spot+Up(1.68f)+approach);
            if(Assault){
                Check(away<.58f,"deployment has its own boundary clock "+c.index+" at "+away);
                if(!GroundZone(side,Focus))Check(away>.3f,"inactive route still enforces the timeout "+c.index);
            }
            if(photos&&c.index<12){
                Vector3 f=c.look;var at=spot+Up(1.87f)-f*4.77f;
                Observe(Chase(spot+Up(1.37f),at),spot+Up(1.86f),73);yield return Snap("RopeBase"+c.index,false);
                autoView=false;
            }
            int stock=player.Remaining;
            bool lost=false;
            for(int trip=0;trip<2;trip++){
                bool top=trip==1;
                Vector3 start=c.Landing(top),goal=c.Landing(!top);
                // The long outbound/return pair does not fit a single out-of-zone
                // visit. Test each inactive leg from its own approach, then test
                // an actual out-of-zone interruption at the end of this trial.
                if(Assault&&top&&!GroundZone(side,start))yield return Dress(0,start+Up(.03f),start+Up(1.6f)-approach);
                float travelled=0,large=0;Vector3 prior=Focus;
                var closest=CableNear(Focus,out bool actualTop);
                Check(closest==c&&top==actualTop,"find "+c.index+"/"+trip+" "+c.label+" found="+closest?.index+" from="+Focus+" want="+start);
                if(c.index==0&&trip==0)yield return Snap("StripRopeUse");
                if(c.index==0&&trip==1)yield return Snap("StripRopeDown");
                bool ok=StartCable(player,c,top);
                Check(ok&&player.cable!=null&&c.rider==player,"attach "+c.index+"/"+trip);
                if(!ok){lost=true;break;}
                if(c.index==0&&!top){
                    Spawn(ally,c.a+c.look*1.38f);
                    Check(ally.Live&&!StartCable(ally,c,false)&&ally.cable==null&&c.rider==player,"cable is exclusive to its live rider");
                    Retire(ally);
                }
                float until=Time.time+c.time*1.6f+1;
                int finished=cableJourneys;
                bool photo=false;
                bool rode=false,scored=false;
                if(c.crossing)pitch=7;
                if(c.index==8&&top)pitch=38;
                testFire=true;
                while(player.cable!=null&&Time.time<until){
                    if(!photo&&player.cable.Fraction>.441f&&photos){
                        photo=true;
                        if(top&&c.index==0||!top&&c.index==2||!top&&c.index==8||!top&&c.index==14){
                            yield return Snap("RopeRide"+c.index);
                            prior=Focus;
                        }
                        if(!top&&(c.index==0||c.index==7||c.index==9||c.index==12||c.index==14)){
                            third=true;yield return Snap("RopeThird"+c.index);
                            prior=Focus;
                        }
                    }
                    if(c.drain&&player.cable!=null){rode=true;scored|=CountsAt(post,player);}
                    if(verbose&&Time.timeSinceLevelLoad*10%2<.41f)Debug.Log($"S67_LINE id={c.index} end={trip} t={player.cable?.cursor} p={Focus} expected={c.Foot(player.cable?.cursor??0)}");
                    yield return null;
                    float d=(Focus-prior).magnitude;
                    travelled+=d;large=Max(large,d);prior=Focus;
                }
                testFire=false;third=false;
                Check(player.cable==null&&c.rider==null&&finished+1==cableJourneys,"complete "+c.index+"/"+trip+" reached="+Focus+" goal="+goal);
                if(player.cable!=null)StopCable(player);
                yield return new WaitForSeconds(.47f);
                var error=(Focus-goal).magnitude;
                Check(error<.49f&&TraceGround(Focus,out _,.15f,.19f)&&!Physics.CheckCapsule(Focus+Up(.46f),Focus+Up(1.492f),.294f,Scenery),
                    "solid landing "+c.index+"/"+trip+" error="+error+" at="+Focus);
                Check(large<=Time.captureDeltaTime*33.8f+.13f,"continuous travel "+c.index+"/"+trip+" peak="+large);
                if(!c.crossing)Check(player.Remaining==stock,"vertical lift remains holstered "+c.index+"/"+trip);
                if(c.drain){
                    Check(rode&&!scored,"suspended rider excluded from capture "+c.index+"/"+trip);
                    bool valid=top&&InFootprint(post,Focus)&&Abs(Focus.y-post.pos.y)<=FloorTolerance;
                    Check(CountsAt(post,player)==valid&&(top?Focus.y< -1.05f:Focus.y>-.31f),"only lower landings inside objective count "+c.index+"/"+trip);
                }
                Debug.Log($"S67_TRANSIT {c.index} {trip} elapsed={c.time*1.6f+1+Time.time-until:F2} last={Focus} error={error:F3} moved={travelled:F2} largest={large:F3} trips={cableJourneys}");
                if(!top&&photos){
                    Face(c.a-c.look*10+Up(1));pitch=13;
                    yield return Snap("RopeView"+c.index);
                }
                if(error>.48f||finished+1!=cableJourneys){lost=true;break;}
            }
            if(lost)Debug.Log("S67_INTERRUPTED "+c.index+" "+c.label);
        }
        Check(cableJourneys==30,"both directions for every route "+cableJourneys);
        var test=cables[4];
        yield return Dress(0,test.a,test.a+test.look*2+Up(1.38f));
        StartCable(player,test,false);yield return new WaitForSeconds(1.31f);
        if(player.cable==null){Check(false,"reverse setup");yield break;}
        StepCable(player,Time.deltaTime,true);
        yield return new WaitForSeconds(2.12f);
        Check(player.cable==null&&(Focus-test.a).magnitude<.49f,"reverse reaches original endpoint "+Focus);
        StartCable(player,test,false);
        yield return new WaitForSeconds(1.91f);
        PageTo(Page.Orders);float current=player.cable?.cursor??-1;
        yield return null;yield return null;yield return null;
        Check(current>0&&player.cable?.cursor==current,"map freezes traversal");
        PageTo(Page.Play);
        if(player.cable!=null)StepCable(player,Time.deltaTime,false,true);
        yield return null;
        Check(player.cable==null&&test.rider==null&&player.vy>0,"jump detaches");
        Spawn(ally,first.a+Up(.031f));
        ally.invulnerable=0;
        bool started=StartCable(ally,first,false);
        for(int i=0;i<64&&ally.cable!=null&&ally.cable.cursor<.49f;i++)StepCable(ally,Time.captureDeltaTime);
        Check(started&&ally.cable!=null&&ally.Pos.y>first.a.y+1,"ally riding before interruption");
        Hurt(ally,null,999,first.a);
        Check(ally.down&&first.rider==null&&ally.cable==null&&TraceGround(ally.Pos,out _,.16f,.19f),"downed rider on solid ground frees cable");
        Retire(ally);
        yield return Dress(0,first.a,first.head);
        StartCable(player,first,false);yield return new WaitForSeconds(.39f);
        Check(player.cable!=null,"before recall");
        Recall();
        Check(first.rider==null&&player.cable==null&&page==Page.Deploy,"recall releases cable");
        if(Assault){
            var far=cables.Find(x=>!x.crossing&&x.time>3&&!GroundZone(side,x.a)&&!GroundZone(side,x.b));
            Check(far!=null,"inactive long lift available for the boundary test");
            if(far!=null){
                yield return Dress(0,far.a+Up(.032f),far.a+Up(1.61f)+far.look);
                yield return new WaitForSeconds(8.18f);
                Check(away>8&&away<9&&StartCable(player,far,false),"lift starts during the warning");
                yield return new WaitForSeconds(.62f);
                Check(player.cable!=null&&far.rider==player&&away>9&&away<10,"riding does not pause the boundary clock");
                yield return new WaitForSeconds(1.14f);
                Check(page==Page.Deploy&&!player.Live&&player.cable==null&&far.rider==null,"timeout recalls the rider and clears the lift");
            }
        }
        Debug.Log($"S67_HOIST completed={cableJourneys} lines={cables.Count} errors={errors} dt={Time.captureDeltaTime}");
    }

}
