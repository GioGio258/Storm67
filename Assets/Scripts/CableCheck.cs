using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    IEnumerator IslandRopesTrial(){
        foreach(var line in cables.FindAll(v=>v.authored)){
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
        Check(!HasOverrides(profile.rules)&&cables.Count==8,"preview-only exercise did not change the saved scheme");
    }
    IEnumerator CheckIslandBots(){
        if(WreckFlag<0)yield break;
        var bot=actors.Find(u=>u!=player&&u.team==side);
        foreach(var line in cables.FindAll(v=>v.authored)){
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
    IEnumerator CarrierTrial(){
        QuietTest();
        Time.captureDeltaTime=1/32f;
        Check(Naval&&launches.Length==4&&transfers.Length==4,"carrier fleet ready");
        Check(nativeNavalTrees.Count>0&&nativeNavalTrees.TrueForAll(tree=>tree.box.enabled&&!NavalTreeBlocksRoute(tree)),
            "only obstructing native tree meshes and colliders are cleared");
        Check(recordedCues==110,"only deployed weapon and vehicle cues");
        for(int slot=0;slot<FirearmCount;slot++)Check(fx.ContainsKey(shotSounds[slot])&&reloadClips[slot]!=null&&boltClips[slot]!=null,"recorded firearm and reload "+slot);
        foreach(var key in new[]{"tracks","engine","marine","rotor","turbine","towLaunch","wingFire","tankShot","mortarFire","podLaunch","boatGun","supply","hullHit"})
            Check(fx.ContainsKey(key)&&fx[key].samples>100,"available audio "+key);
        for(int t=0;t<2;t++){
            var ship=fleetDecks[t];
            Check(Distance(InitialHQ(t),ship.origin)<ship.radius&&Land(InitialHQ(t)),"HQ on deck "+t);
            for(int j=0;j<12;j++){
                Vector3 p=RegisteredLanding(InitialHQ(t),t);
                Check(AtSea(p.x,p.z)==t&&GroundZone(t,p)&&TraceGround(p,out _),"dry HQ spawn "+t);
            }
            var wing=fleet.Find(r=>r.homeTeam==t&&r.Wing&&r.reserved);
            var rotor=fleet.Find(r=>r.homeTeam==t&&r.Rotor&&r.reserved);
            foreach(var craft in fleet)if(craft.Air&&craft.homeTeam==t){
                var p=craft.pad;
                Check(AtSea(p.x,p.z)==t&&Abs(p.y-ship.origin.y)<1.6f&&TraceGround(p,out _,.4f,1.6f),"deck pad "+craft.id);
            }
            var old=rotor.pos;
            rotor.pos=ship.origin+XZ(AirRange(t)-.15f,0)+Up(115);
            Check(InGarage(rotor),"resupply inside circle");
            rotor.pos+=XZ(.3f,0);
            Check(!InGarage(rotor),"resupply stops at circle");
            rotor.pos=old;
            if(Command("-photos")){
                var camPos=ship.At(-103,-144,71);
                Observe(camPos,ship.origin);
                yield return Snap("Carrier"+t,false);autoView=false;
            }
            for(int j=2*t;j<2*t+2;j++){
                var drop=transfers[j];
                Check(drop!=null&&launches[j]!=null,"both stock segments are present "+j);
                if(drop==null||launches[j]==null)continue;
                var arrival=drop.Landing(true);
                var location=FrontRecovery67.CornerAnchor(j);
                float gap=(j&1)==0||transfers[j-1]==null?float.PositiveInfinity:Distance(arrival,transfers[j-1].Landing(true));
                Check(Distance(Flat(arrival),XZ(location.x,location.z))<FrontRecovery67.DockRadius(j)+17&&
                    Land(arrival)&&gap>=6.5f,"stock dismount is close to the screenshot shore and not on its sibling "+j+" "+arrival);
                Check(Abs(launches[j].Landing(true).y-drop.Landing(false).y)<.45f&&
                    FreeLine(launches[j].Landing(true)+Up(.86f),drop.Landing(false)+Up(.86f)),
                    "transfer platform is walkable between low docks "+j);
                foreach(var line in new[]{launches[j],transfers[j]}){
                    foreach(bool end in new[]{false,true}){
                        float u=end?1:0;
                        float step=line.Foot(u).y-line.Landing(end).y;
                        Check(step>=0&&step<=FrontRecovery67.MaxDockStep+.001f&&
                            line.GripAt(u).y-line.Landing(end).y<=2.64f,"hand-height grip at a low dock "+line.label+" "+end);
                    }
                    Check(CableCorridorClear(line)&&Land(line.Landing(false))&&Land(line.Landing(true)),"clear span "+line.label);
                    Check(line.linear&&(line.Foot(.5f)-Vector3.Lerp(line.a,line.b,.5f)).sqrMagnitude<.000001f,
                        "stock route is straight through the shared rider/renderer geometry "+line.label);
                    for(int k=0;k<=32;k++)Check(GroundZone(t,line.Foot(k/32f)),"route in zone "+j+" "+k);
                    foreach(bool back in new[]{false,true}){
                        var a=line.Landing(back);var b=line.Landing(!back);
                        yield return Dress(0,a+Up(.045f),b+Up(1.5f));
                        Check(CableNear(Focus,out var top)==line&&top==back,"can reach "+line.label+" "+back);
                        Check(StartCable(player,line,back),"attach "+line.label);
                        if(j==0&&!back&&line==launches[j]){
                            yield return new WaitForSeconds(.32f);
                            if(player.cable!=null){
                                testCableWheel=true;HumanControl(1f/32f);testCableWheel=false;
                                Check(player.cable!=null&&player.kit==1,"wheel selects the sidearm while riding");
                                testCablePick=0;HumanControl(1f/32f);testCablePick=-1;
                                testAim=true;yield return new WaitForSeconds(.32f);
                                Check(player.cable!=null&&player.kit==0&&aiming&&zoom>.75f,"ride shares normal primary selection and ADS");
                                testAim=false;yield return null;
                            }
                        }
                        int count=cableJourneys;
                        for(int k=0;k<1150&&player.cable!=null;k++)StepCable(player,1/32f);
                        Check(cableJourneys==count+1&&Distance(player.Pos,b)<.6f,"exit "+line.label+" "+back+" at "+player.Pos);
                        if(player.cable!=null)StopCable(player);
                    }
                }
            }
            for(int lane=t*2;lane<2*t+2;lane++){
                var bot=actors.Find(u=>u!=player&&u.team==t&&(u.id&1)==(lane&1));
                Spawn(bot,RegisteredLanding(InitialHQ(t),t));bot.goal=CurrentFocus(t);
                int completed=botJourneys;
                for(int k=0;k<1700&&botJourneys<completed+2;k++){
                    if(bot.cable!=null)StepCable(bot,1/32f);
                    else{
                        bot.cableAfter=0;
                        if(!BotEmbark(bot,1/32f))break;
                    }
                }
                var span=transfers[lane];
                Check(botJourneys==completed+2&&span!=null&&bot.lastCable==span&&Land(bot.Pos)&&
                    AtSea(bot.Pos.x,bot.Pos.z)<0&&Distance(bot.Pos,span.Landing(true))<.6f,
                    "AI leaves the second span at the actual shore "+lane+" "+bot.Pos);
                bool legal=GroundZone(t,bot.Pos);
                for(int k=0;k<480&&BotEmbark(bot,1/32f);k++)
                    legal&=GroundZone(t,bot.Pos)&&!bot.swimming;
                int cell=Cell(bot.Pos);
                Debug.Log($"S67_BEACH_EXIT lane={lane} end={bot.Pos} legal={legal} step={bot.shoreAt} cost={footCost[cell]}");
                Check(legal&&!Offshore(bot.Pos)&&Land(bot.Pos)&&footCost[cell]!=0&&footCost[cell]<=25&&
                    feet[bot.goal][cell]<INF&&span?.shoreWalk!=null&&span.shoreWalk.Length>0&&
                    Distance(bot.Pos,span.shoreWalk[span.shoreWalk.Length-1])<.65f,
                    "AI walks off the shore to a reachable dry grid cell "+lane+" "+bot.Pos);
                Retire(bot);
            }
            var left=transfers[t*2]?.shoreWalk;
            var right=transfers[t*2+1]?.shoreWalk;
            Check(left!=null&&right!=null&&left.Length>0&&right.Length>0&&
                Distance(left[left.Length-1],right[right.Length-1])>=3.9f,"distinct hand-offs into island routes "+t);
            if(t==side){
                OpenDeploy();deployCar=2;Deploy();testJump=true;
                yield return new WaitForSeconds(1.8f);testJump=false;
                Check(Seat==rotor&&rotor.pos.y>ship.origin.y+4,"rotor launch "+rotor.pos);
                if(Seat!=null)Leave(player,true);
                OpenDeploy();deployCar=WingIndex;Deploy();
                Check(Seat==wing&&wing.catapult==0&&wing.groundRoll,"player boards without the catapult");
                testGas=1;yield return new WaitForSeconds(1.5f);testJump=true;
                yield return new WaitForSeconds(1.9f);testGas=0;testJump=false;
                Check(Seat==wing&&!wing.blocked&&wing.pos.y>ship.origin.y+15&&Distance(wing.pos,wing.pad)>80,"takeoff "+wing.pos);
            }
        }
        Debug.Log("S67_CARRIER_TEST traversals="+cableJourneys);
    }
    IEnumerator TestLift67(){
        EnterLab((int)LabTab.Cable);yield return null;
        yield return Tap(InspectorX+224,265);
        Check(labLift&&labCable==0,"vertical option in the cable inspector");
        // Use the actual roof / balcony lip. Pick the top first to exercise
        // the automatic footing search, then override the base manually.
        var high=arena==0?wakeCamp67[0].World(4.4f,7.62f,0):Hotel(0,5.52f,-30.68f);
        var low=arena==0?wakeCamp67[0].World(8.4f,0,0):Hotel(0,.14f,-33.5f);
        Check(CableFooting(high,out var to)&&CableFooting(low,out _),"two valid ends "+low+" / "+high);
        labCableB=to;
        labCenter=(high+low)*.5f;labRange=18;labYaw=Heading(Flat(high-low))+48;labPitch=17;StudioMotion(0);
        yield return Tap(InspectorX+161,515);
        Check(labCableA.HasValue,"find a lower landing near a real roof edge");
        labCableA=low;labCableB=high;
        var draft=DraftCable();
        Check(CableProfileValid(new List<StudioCable>{draft})&&TryCustomSpan(draft,out _),"shaft and landing clear");
        var bad=CopyStudio(draft);bad.vertical=false;
        Check(!CableProfileValid(new List<StudioCable>{bad})&&!TryCustomSpan(bad,out _),"a short shaft is not a horizontal route");
        bad=CopyStudio(draft);bad.by=bad.ay+5;
        Check(!CableProfileValid(new List<StudioCable>{bad}),"minimum rise enforced");
        yield return Tap(InspectorX+151,415);
        var preview=studioSpans[0];var record=CableChange(working,0);
        Check(preview!=null&&preview.visual&&!preview.crossing&&record!=null&&record.vertical,"lift and both supports visible");
        if(preview==null)yield break;
        FocusCable();studioTipUntil=0;
        yield return Snap(SectorKey+"LiftEditor");
        var pos=cam.transform.position;
        yield return Tap(507,39);
        Check(studioSpans[0]==preview&&preview.visual&&cam.transform.position==pos,"lift shared while changing flags");
        yield return Tap(507,39);
        ChangeHistory(false);Check(studioSpans[0]==null,"undo lift");
        ChangeHistory(true);Check(studioSpans[0]?.visual&&labLift&&cam.transform.position==pos,"redo lift in place");
        var saved=CopyStudio(working);
        var other=CopyStudio(record);other.game=1;other.az+=1;
        var combined=CopyStudio(saved);combined.cables.Add(other);ShareCableSlots67(combined);
        Check(combined.cables.Count==2&&combined.cables[1].id!=combined.cables[0].id&&CableProfileValid(combined.cables),
              "conflicting legacy slots survive as two routes");
        FinishDesign(LabAction.Lobby);
        InstallSavedCables(saved);Physics.SyncTransforms();
        var line=cables.Find(c=>c.authored&&!c.crossing);
        Check(line!=null&&line.visual&&LiftClear67(line),"saved lift rebuilt");
        if(line==null)yield break;
        QuietTest();
        foreach(bool down in new[]{false,true}){
            var p=line.Landing(down);var q=line.Landing(!down);
            yield return Dress(0,p+Up(.025f),p+line.look*5+Up(1.64f));
            player.cableAfter=0;
            Check(CableNear(player.Pos,out bool fromTop)==line&&fromTop==down,"find landing "+down);
            int trips=cableJourneys;
            Check(StartCable(player,line,down),"board vertical lift");
            float expires=Time.time+line.time*2+1.5f,maxDrift=0;bool snap=false;
            while(player.cable!=null&&Time.time<expires){
                if(player.Pos.y<line.b.y-.18f)maxDrift=Max(maxDrift,Flat(player.Pos-line.a).magnitude);
                if(!snap&&!down&&player.cable.cursor>.27f){
                    snap=true;yield return Snap(SectorKey+"LiftRide");
                }
                yield return null;
            }
            Debug.Log($"S67_LIFT {SectorKey} down={down} low={line.a} high={line.b} drift={maxDrift:F3} finish={player.Pos}");
            Check(player.cable==null&&cableJourneys==trips+1&&Vector3.Distance(player.Pos,q)<.48f&&maxDrift<.18f,
                  "complete plumb travel "+down+" at "+player.Pos);
            if(player.cable!=null)StopCable(player);
        }
        player.cableAfter=0;
        Check(StartCable(player,line,false),"start for reversal");
        yield return new WaitForSeconds(.37f);
        if(player.cable!=null)StepCable(player,.013f,true);
        Check(player.cable?.sign<0,"switch direction in flight");
        if(player.cable!=null)StepCable(player,.016f,false,true);
        Check(player.cable==null&&!line.Occupied,"jump off lift");
    }
    IEnumerator CableTrial(){
        Time.captureDeltaTime=1f/(Command("-coarsetick")?21:Command("-fasttick")?60:32);
        Check(cables.Count==(arena==1?0:8),"Vegas has no built-in routes; Wake retains its carrier segments");
        if(Command("-vertical")){yield return TestLift67();yield break;}
        if(arena==0){
            if(Command("-carrier")){yield return CarrierTrial();yield break;}
            if(!Command("-customroutes"))yield break;
            var fixture=WakeCableFixture();
            Check(CableProfileValid(fixture.cables),"previous slot IDs 0 and 1 and legacy hidden record open normally");
            if(!Assault)yield return CheckCableEditor(fixture);
            InstallSavedCables(fixture);Physics.SyncTransforms();
            Check(cables.Count==10&&cables.FindAll(c=>c.authored).Count==2,"custom routes coexist with deck routes");
            yield return PrepareCableNavigation();
            QuietTest();
            yield return IslandRopesTrial();
            yield return CheckIslandBots();
            yield break;
        }
        QuietTest();
        Check(cables.Count==0&&!cableLayer&&nearbyCable==null,"Vegas has no default rope, post, or prompt");
        if(Command("-customroutes")){
            // Test in memory, preserving the same former-stock slot in the
            // player's saved record and keeping every hidden tombstone hidden.
            var saved=new StudioRules();
            StudioCable valid=null;
            for(int i=0;i<95&&valid==null;i++){
                var a=TestRoad(-25+i%7*7);
                var b=TestRoad(11+i%5*6);
                if(Vector3.Distance(a,b)<13||!CableFooting(a,out a)||!CableFooting(b,out b))continue;
                var item=new StudioCable{map=arena,game=(int)mode,id=0,
                    ax=RoundToInt(a.x*10),ay=RoundToInt(a.y*10),az=RoundToInt(a.z*10),
                    bx=RoundToInt(b.x*10),by=RoundToInt(b.y*10),bz=RoundToInt(b.z*10)};
                if(TryCustomSpan(item,out _))valid=item;
            }
            Check(valid!=null,"former stock slot can hold a valid custom route");
            if(valid==null)yield break;
            saved.cables.Add(valid);saved.cables.Add(new StudioCable{map=arena,game=(int)mode,id=1,hidden=true});
            Check(CableProfileValid(saved.cables),"old city custom route and tombstone remain valid");
            InstallSavedCables(saved);Physics.SyncTransforms();
            Check(cables.Count==1&&cables[0].authored&&cables[0].slot==0,"only the saved user-authored route was rebuilt");
            if(cables.Count==1){
                var line=cables[0];
                yield return Dress(0,line.a+Up(.035f),line.b);
                Check(StartCable(player,line,false),"saved city route is rideable from its previous slot");
                float expires=Time.time+line.time*1.9f+1.1f;
                while(player.cable!=null&&Time.time<expires)yield return null;
                Check(cableJourneys==1,"saved city route finishes");
            }
        }
        Debug.Log("S67_CITY_CABLES stock=0 custom="+cables.Count);
    }
}
