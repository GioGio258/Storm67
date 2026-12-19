using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    Vector3 KitTrialGround(){
        var basis=TestRoad(9);
        int center=Cell(basis),cx=center%NX,cz=center/NX;
        Vector3 pick=basis;float score=float.PositiveInfinity;
        for(int z=Max(1,cz-14);z<=Min(NZ-2,cz+14);z++)
        for(int x=Max(1,cx-14);x<=Min(NX-2,cx+14);x++){
            int i=x+z*NX;
            if(footCost[i]==0||footCost[i]>20||passages[i]!=255||Wet(spot[i])||!GroundZone(side,spot[i]))continue;
            var p=spot[i];float d=(p-basis).sqrMagnitude;
            if(d>=score)continue;
            var clean=true;
            for(int j=0;j<4;j++){
                var pos=p+Y(j*90)*XZ(0,2.6f);
                if(!TraceGround(pos,out var h,1.15f,2.1f)||Abs(h.point.y-p.y)>.42f||
                    Physics.CheckCapsule(h.point+Up(.34f),h.point+Up(1.38f),.31f,Scenery)){
                    clean=false;break;
                }
            }
            if(clean){score=d;pick=p;}
        }
        return pick;
    }
    IEnumerator FieldKitsTrial(){
        QuietTest();Time.captureDeltaTime=1/32f;
        var a=player;var ally=actors.Find(u=>u!=a&&u.team==side&&u.squad==a.squad);
        var foe=actors.Find(u=>u.team!=side);
        var p=KitTrialGround();var view=p+XZ(23,0)+Up(1.65f);
        void X(float seconds){
            UnitSpecial(a,false,0);
            int n=CeilToInt(seconds*32);
            for(int i=0;i<n;i++)UnitSpecial(a,true,1/32f);
        }
        yield return Dress(0,p+Up(.039f),view);
        a.hp=32;a.gadgetAt=0;
        X(.26f);Check(a.hp==32,"tap X does not consume class special");
        X(.66f);Check(a.hp>70&&a.stimEnd>Time.time&&specialUses==1,"held X injects assault stimulant once");
        for(int i=0;i<42;i++)UnitSpecial(a,true,1/32f);
        Check(specialUses==1,"continued hold cannot repeat");
        yield return new WaitForSeconds(.57f);
        SelectKit(a,3);yield return new WaitForSeconds(.267f);
        testFire=true;yield return new WaitForSeconds(.12f);testFire=false;
        var relay=FindOwnDevice(a,Relay);
        Check(relay!=null&&CanDeploy(-3)&&SquadRelay(ally)==relay&&SquadRelay(foe)==null,"actual slot 4 creates a squad-only spawn option");

        yield return Dress(1,p+Up(.04f),p+XZ(9,0)+Up(.14f));
        a.gadgetAt=0;X(.61f);
        Check(bolts.Exists(o=>o.from==a&&o.kind==Satchel),"medic X actually throws a pack");
        yield return new WaitForSeconds(1.18f);
        Check(FindOwnDevice(a,Satchel)!=null,"thrown pack lands on dry floor");
        SelectKit(a,3);yield return new WaitForSeconds(.26f);
        int oldTools=a.tools;
        testFire=true;yield return new WaitForSeconds(2.7f);testFire=false;
        Check(a.fourStock==0&&a.tools==oldTools&&FindOwnDevice(a,Smoke)!=null,"three independent smoke rounds create smoke, not a blast");

        yield return Dress(2,p+Up(.04f),view);
        X(.67f);Check(a.Spell==Torch&&a.kit==5,"engineer hold draws the hand welder");
        SelectKit(a,3);yield return new WaitForSeconds(.31f);
        Check(hand.GetComponent<MeshFilter>().sharedMesh.bounds.size.x<.22f&&hand.localPosition.y<-.19f&&
            HandKitModel(Rover)!=HandKitModel(ScoutToy),"different compact remotes sit below the HUD crosshair");
        testFire=true;yield return new WaitForSeconds(.10f);testFire=false;
        var rover=FindOwnDevice(a,Rover);
        Check(rover!=null&&InKitView&&rover.hp==50&&rover.stock==3,"engineering toy is controlled with 50 health and three separate placements");
        if(rover!=null){
            var before=KitPoint(rover);
            for(int i=0;i<18;i++)StepToy(rover,new Vector2(0,1),0,1/32f);
            Check(Distance(before,KitPoint(rover))>.35f,"playable vehicle moves with game collision");
            // Use fixture risers but drive the actual slot-4 Unity prop.
            var stairRoot=Node("S67 rover step fixture",KitPoint(rover)+Up(.049f));
            stairRoot.transform.rotation=Y(rover.heading);
            for(int i=0;i<3;i++){
                float h=(i+1)*.218f;
                Solid(stairRoot,V(0,h*.5f,.7f+i*.39f),V(1.12f,h,i==2?.8f:.39f));
            }
            Physics.SyncTransforms();
            float startY=KitPoint(rover).y;
            for(int k=0;k<3;k++){
                int hz=k==0?32:k==1?21:120;
                rover.go.transform.position=stairRoot.transform.position-Up(.049f);
                for(int i=0;i<CeilToInt(.53f*hz);i++)StepToy(rover,new Vector2(0,1),0,1f/hz);
                float ascent=KitPoint(rover).y-startY;
                Debug.Log($"S67_STEPS hz={hz} rise={ascent:F3} forward={stairRoot.transform.InverseTransformPoint(KitPoint(rover)).z:F3}");
                Check(ascent>.57f,"rover climbs three risers using game collision at "+hz);
                for(int i=0;i<CeilToInt(.33f*hz);i++)StepToy(rover,new Vector2(0,-1),0,1f/hz);
                var back=stairRoot.transform.InverseTransformPoint(KitPoint(rover));
                Check(back.z<.20f&&Abs(back.y)<.15f,"rover can reverse down the same steps at "+hz+" "+back);
            }
            Destroy(stairRoot);rover.go.transform.position=before;
            yield return new WaitForSeconds(.27f);
            var lead=Y(rover.heading)*Vector3.forward;
            var contact=before+lead*2.15f;
            Spawn(foe,AtGround(contact.x,contact.z,.035f));foe.invulnerable=0;
            var eye=before+Up(.49f)+lead*.388f;
            var delta=foe.Aim-eye;
            rover.look=-Asin(Clamp(delta.normalized.y,-1,1))*Rad2Deg;
            Physics.SyncTransforms();
            testFire=true;HumanControl(1f/32);testFire=false;
            Check(Abs(foe.hp-(100-SupportRules67.WeldPulse))<.1f,"the rover left button shares the enemy weld damage");
            Check(this.contact.Contains("12")&&this.contact.StartsWith("焊枪"),"remote overlay reports the actual deducted health");
            Retire(foe);
            LayGameMine(rover);
            Check(rover.stock==2&&FindOwnDevice(a,KitMine)!=null,"right action spends one mine");
            testKitExit=true;yield return null;yield return null;
            Check(kitView==null&&!InKitView&&rover.go&&cuff==a.Spell,"E exit restores the player view and leaves the rover in the scene");
            var parked=KitPoint(rover);rover.go.transform.position+=XZ(145,0);
            a.fourAt=0;FourthKit(a,LookDirection);
            Check(kitView==rover,"no player-distance lock for parked rover");rover.go.transform.position=parked;
            Check(kitView==rover&&rover.stock==2,"retaking control retains stock");
            KitHit(rover.hit,foe,51);Check(rover.gone&&kitView==null&&!InKitView&&cuff==a.Spell,
                "destroyed rover automatically restores the player view and hands");
        }

        yield return Dress(3,p+Up(.041f),view);a.gadgetAt=0;
        X(.60f);var sensor=FindOwnDevice(a,Probe);
        Check(sensor!=null&&sensor.hp==25&&Flat(KitPoint(sensor)-a.Pos).sqrMagnitude<.15f,"scout plants a 25-HP detector at feet");
        if(sensor!=null){
            KitHit(sensor.hit,foe,24);
            Check(sensor.hp==1&&!sensor.gone,"detector takes game damage");
            KitHit(sensor.hit,foe,1);Check(sensor.gone,"detector can be removed");
        }
        SelectKit(a,3);yield return new WaitForSeconds(.31f);
        Check(hand.GetComponent<MeshFilter>().sharedMesh.bounds.size.x<.22f&&hand.localPosition.y<-.19f&&
            HandKitModel(Rover)!=HandKitModel(ScoutToy),"different compact remotes sit below the HUD crosshair");
        // Planting the detector imposes the live equipment recovery. A
        // click in that interval must not spend the aircraft or start its view.
        if(a.fireAt>Time.time){
            testFire=true;yield return null;testFire=false;
            Check(!InKitView&&a.fourStock>0,"detector recovery preserves the scout aircraft");
            yield return new WaitForSeconds(Max(.04f,a.fireAt-Time.time+.04f));
        }
        testFire=true;yield return new WaitForSeconds(.10f);testFire=false;
        var drone=FindOwnDevice(a,ScoutToy);
        Check(drone!=null&&InKitView&&drone.hp==50,"scout slot launches a 50-HP observation toy");
        if(drone!=null){
            var parked=KitPoint(drone);float land=Max(WaterY,Height(parked));
            Check(parked.y<land+4.3f,"observer still deploys low");
            drone.go.transform.position=V(parked.x,land+18.9f,parked.z);
            StepToy(drone,Vector2.zero,1,1/32f);
            Check(KitPoint(drone).y>land+19,"drone can cross the old ceiling");
            drone.go.transform.position=V(parked.x,land+37.94f,parked.z);
            for(int i=0;i<8;i++)StepToy(drone,Vector2.zero,1,1/32f);
            Check(Abs(KitPoint(drone).y-land-38)<.001f,"drone stops at exactly twice the old ceiling");
            drone.go.transform.position=parked;
            var floor=p+XZ(1.58f,-1.4f);
            var mine=GroundKit(foe,KitMine,floor,20);Physics.SyncTransforms();
            var goal=KitPoint(mine)+Up(.14f);var eye=goal+Up(2.35f);
            int count=gameMinesTriggered;
            ScoutToyClick(drone,eye,(goal-eye).normalized);
            Check(mine.gone&&gameMinesTriggered==count+1,"observation toy remotely pops an enemy game mine through the common blast event");
            var device=GroundKit(foe,Relay,p+XZ(3,2),10);
            var sensorCopy=InstallTrialSensor(foe,p+XZ(-1.62f,-1.61f));
            yield return new WaitForSeconds(.34f);
            Physics.SyncTransforms();
            var center=KitPoint(sensorCopy)+Up(.034f);
            ScoutToyClick(drone,center+Up(2.43f),Vector3.down);
            Check(sensorCopy.gone&&!device.gone&&gameMinesTriggered==count+1,"enemy detector pops without a mine blast and a beacon is not a detonatable gadget");
            if(!Command("-skipshots"))yield return Snap("ScoutToyView");
            testKitExit=true;yield return null;yield return null;
            Check(kitView==null&&!InKitView&&drone.go&&cuff==a.Spell,"E exits observation view without despawning the toy");
            var spot=KitPoint(drone);drone.go.transform.position+=XZ(160,0);
            a.fourAt=0;FourthKit(a,LookDirection);
            Check(kitView==drone,"no player-distance lock for hovering drone");drone.go.transform.position=spot;
            LeaveKitView();
            SelectKit(a,0);yield return new WaitForSeconds(.34f);
            int fired=shots;
            testFire=true;yield return new WaitForSeconds(.18f);testFire=false;
            Check(shots>fired&&a.kit==0,"ordinary gear selection and player fire input resume");

            var subject=fleet.Find(r=>r.homeTeam==side&&r.Land&&r.reserved);
            Check(subject!=null,"a deployment vehicle exists for mine contact");
            if(subject!=null){
                var at=p+XZ(11,-7.4f);
                var driven=GroundKit(foe,KitMine,at,20);
                driven.born=Time.time-1;
                subject.pos=at+XZ(.14f,.19f);subject.motionStart=at+XZ(2.26f,0);
                // A reservation is not present on the battlefield. Test the
                // production filter both before deployment and after a driver exits.
                subject.blocked=false;subject.hp=subject.max;
                if(subject.Parked){
                    VehicleMineTest(driven);
                    Check(!driven.gone,"hidden deployment reserves cannot trigger a mine");
                }
                subject.unmanned=Time.time;
                subject.go.transform.SetPositionAndRotation(subject.pos,Y(0));subject.go.SetActive(true);
                Physics.SyncTransforms();
                float health=subject.hp;
                VehicleMineTest(driven);
                Check(driven.gone&&gameMinesTriggered==count+2&&subject.hp<health,"vehicle contact uses the same game blast event and deals damage");
            }
        }
        Debug.Log($"S67_KITS special={specialUses} mineEvents={gameMinesTriggered} arena={arena}");
    }
    FieldItem InstallTrialSensor(Unit u,Vector3 p){
        InstallSupport(u,Probe,p);
        return FindOwnDevice(u,Probe);
    }
    IEnumerator StudioWeatherTrial(){
        Check(page==Page.Lobby,"weather editor test starts from normal title screen");
        string legacy=JsonUtility.ToJson(profile).Replace(",\"wakeWeather\":0","").Replace(",\"stripWeather\":0","");
        var old=JsonUtility.FromJson<StudioFile>(legacy);
        Check(ValidStudio(old)&&old.rules.wakeWeather==0&&old.rules.stripWeather==0,"old saves keep both map defaults");
        var banner=notice;float bannerEnd=noticeEnd;
        EnterLab((int)LabTab.Rules);
        int map=arena;
        yield return Tap(InspectorX+22+2*72+27,495);
        Check(StudioWeather(working)==2&&ChangesPending,"editor selects and stages this map's storm preset");
        Check(map==0?working.stripWeather==0:working.wakeWeather==0,"other map remains unchanged");
        yield return new WaitForSeconds(4.2f);
        Check(rain>.93f&&seaMist>.51f,"preset smoothly changes live weather preview");
        Check(notice==banner&&noticeEnd==bannerEnd,"no round HUD message is posted for weather");
        ChangeHistory(false);Check(StudioWeather(working)==0,"weather undo");
        ChangeHistory(true);Check(StudioWeather(working)==2,"weather redo");
        FinishDesign(LabAction.Lobby);
        Check(StudioWeather(profile.rules)==0,"preview did not write the player's save");
        Debug.Log($"S67_WEATHER_EDITOR map={map} quiet=true");
    }
}
