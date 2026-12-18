using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    int RateOfCheck=>Command("-slowtick")?15:Command("-coarsetick")?21:Command("-fasttick")?60:Command("-ultratick")?120:32;
    void LocateTestRig(Rig r,Vector3 p,float angle,float speed=0){
        r.pos=p;r.yaw=r.aim=angle;r.speed=speed;
        r.forward=Y(angle)*Vector3.forward;r.v=r.forward*speed;
        r.yVel=r.roll=r.bank=r.turnSpeed=r.tilt=r.currentTilt=r.slip=r.reverse=r.ram=0;
        r.go.SetActive(true);r.blocked=false;r.hp=r.max;r.go.transform.SetPositionAndRotation(p,Y(angle));
        ResetImpact(r);
        if(r.driver==player){yaw=angle;pitch=6;autoView=false;}
        Physics.SyncTransforms();
    }
    IEnumerator WingCheck(){
        int hz=RateOfCheck;Time.captureDeltaTime=1f/hz;
        QuietTest();
        Check(vehicles.Length==(arena==0?6:5)&&fleet.TrueForAll(m=>!m.Land||m.type==0||m.type==1||m.Bike),"two-seat bike is a separate road type");
        Check(fleet.FindAll(m=>m.Wing&&m.reserved).Count==2&&fleet.FindAll(m=>m.Wing&&m.automatic).Count==2,"each team has a reserved and an AI wing");
        foreach(int t in new[]{0,1})foreach(int k in new[]{0,1,BikeIndex})
            Check(fleet.FindAll(m=>m.homeTeam==t&&m.type==k&&m.mapOrdinal>=0&&!m.mapOff).Count==
                MapFleetRules67.MapStock(arena==1&&Assault,t,teamSize,k==BikeIndex?2:k),"map-only quota "+t+" "+k);
        var bike=fleet.Find(m=>m.team==side&&m.Bike&&!m.mapOff);
        var passenger=actors.Find(a=>a.team==side&&a!=player);
        var thirdRider=actors.Find(a=>a.team==side&&a!=player&&a!=passenger);
        LocateTestRig(bike,TestRoad(2),90);
        Spawn(passenger,TestRoad(5));Spawn(thirdRider,TestRoad(6));
        Check(Board(player,bike)&&Board(passenger,bike)&&bike.Seats==2&&!Board(thirdRider,bike)&&
            Mounted(bike,0)==MountMode.Transport,"one driver and one unarmed passenger; never a third seat");
        var bikeStart=bike.pos;
        for(int i=0;i<16;i++)VehicleStep(bike,1,0,0,false,false,1f/32);
        Check(Distance(bikeStart,bike.pos)>1&&Leave(passenger,true)&&bike.passenger==null&&player.Driver,
            "motorcycle drives with two and passenger exits independently");
        Leave(player,true);Retire(passenger);Retire(thirdRider);
        Check(Available(WingIndex,side).Parked&&!Available(WingIndex,side).go.activeInHierarchy,"air reserve is offstage");
        OpenDeploy();yield return null;
        var x=px-626+859+96+(WingIndex%2)*202;var y=py-354+(arena==0?556:511);
        yield return Tap(x,y);
        Check(deployCar==WingIndex,"select wing from deployment");
        yield return Snap(SectorKey+"AirDeploy");
        yield return Tap(px-626+1040,py-354+648);
        var wing=Seat;
        Check(wing!=null&&wing.Wing&&wing.driver==player&&wing.Seats==1&&wing.go.activeInHierarchy,"deploy directly into single-seater");
        if(wing==null||!wing.Wing)yield break;
        Check(CompassY+42+11<py-177&&CompassY-18>=117,"airfield guide, compass and boundary prompts have separate rows");
        if(Naval){
            var deckStart=wing.pos;yield return new WaitForSeconds(.34f);
            Check(wing.groundRoll&&wing.catapult==0&&Distance(deckStart,wing.pos)<.08f,"no automatic carrier departure");
            testGas=1;yield return new WaitForSeconds(1.47f);
            Check(wing.groundRoll&&wing.speed>25&&Distance(wing.pos,deckStart)>12,"pilot accelerates on deck");
            testJump=true;yield return new WaitForSeconds(1.9f);testGas=0;testJump=false;
            Check(!wing.groundRoll&&wing.pos.y>deckStart.y+4,"player input lifts the fixed wing");
        }
        float firstAltitude=wing.pos.y;
        var start=wing.pos;
        var ally=actors.Find(a=>a!=player&&a.team==side);
        Spawn(ally,TestRoad());SwitchSeat(1);SwitchSeat(2);SwitchSeat();
        Check(player.Driver&&wing.passenger==null&&!Board(ally,wing)&&Mounted(wing,1)==MountMode.Transport,"airframe rejects all other seats");
        Retire(ally);
        yield return new WaitForSeconds(.48f);
        Check(!wing.groundRoll&&Abs(wing.pos.y-firstAltitude)<6f&&Distance(start,wing.pos)>13,"launch and level cruise");
        float startSpeed=wing.speed,initial=yaw;
        testRun=true;testGas=1;testTurn=.53f;testJump=true;
        yield return new WaitForSeconds(.58f);
        Check(wing.speed>startSpeed+8&&wing.pos.y>firstAltitude+3&&Abs(wing.roll)>7&&DeltaAngle(initial,wing.yaw)>7,"accelerate / climb / bank");
        noticeEnd=0;yield return Snap(SectorKey+"Bank");
        CheckSightPixel(wing,DriverPoint(wing),"banked wing chase");
        testJump=testRun=false;testGas=-1;testTurn=0;
        yield return new WaitForSeconds(1.14f);
        Check(wing.speed>24&&wing.speed<34,"braking keeps aircraft in forward flight");
        cockpit=true;float secondYaw=wing.yaw;pitch=35;yaw-=48;
        yield return new WaitForSeconds(.93f);
        Check(wing.yVel< -7&&DeltaAngle(secondYaw,wing.yaw)< -39&&Vector3.Dot(Flat(wing.v).normalized,Y(wing.yaw)*Vector3.forward)>.975f,
            "cockpit steers actual course");
        CheckSightPixel(wing,DriverPoint(wing),"wing cockpit");
        Check(Vector3.Angle(cam.transform.forward,wing.go.transform.forward)<.12f,"cockpit is boresight even under turn input");
        yaw=wing.yaw+52;testAim=true;yield return null;
        Check(Vector3.Angle(cam.transform.forward,wing.go.transform.forward)<.12f&&
            Vector3.Angle(VehicleAim(wing,DriverPoint(wing)),wing.go.transform.forward)<.12f&&
            Abs(DeltaAngle(wing.yaw,yaw))>25,"ADS camera and shot wait for airframe rotation");
        testAim=false;pitch=5;cockpit=false;testGas=0;
        LocateTestRig(wing,TestRoad(-104)+Up(121),90,43);
        yield return new WaitForSeconds(.37f);
        int before=wingFired;testFire=true;
        for(int i=0;i<2*hz;i++)yield return null;
        testFire=false;int fired=wingFired-before;
        Check(fired==40&&wing.heat>.2f,"exact two-second burst "+fired+" rate="+hz);
        yield return new WaitForSeconds(.4f);
        Check(wingFired-before==40,"release does not build up shots");
        testFire=true;yield return null;testFire=false;
        Check(wingFired-before==41,"one shot on next tap");
        var target=fleet.Find(v=>v.Heavy&&v.reserved&&v.team!=side);
        var road=TestRoad(9,.04f);
        LocateTestRig(target,road,0);
        void ResetPass(){
            LocateTestRig(wing,road+V(-129,104,0),90,27);
            testGas=-1;
        }
        void Track(){
            var axis=(target.pos+Up(.52f*target.height)-BellyPoint(wing)).normalized;
            wing.bay.scan=new Vector2(DeltaAngle(wing.yaw,Heading(axis)),-Asin(axis.y)*Rad2Deg);
        }
        ChooseMount(1);ResetPass();testAim=true;yield return null;
        float course=wing.yaw,planePitch=pitch;
        // Verify the entire horizontal plane in the actual camera and reticle.
        bool level=true;
        for(int i=-3;i<=3;i++){
            FlightInput(wing,true,i==-3?-390:30/.64f,280);yield return null;
            var ray=Y(course+30*i)*Vector3.forward;
            level&=Vector3.Angle(cam.transform.forward,ray)<.15f&&Abs(cam.transform.up.y-1)<.0005f&&
                Vector3.Angle(VehicleAim(wing,BellyPoint(wing)),ray)<.15f;
            if(i==1)yield return Snap(SectorKey+"Horizon");
        }
        Check(level&&Abs(DeltaAngle(course,wing.yaw))<.05f&&pitch==planePitch,"level view from port to starboard covers 180 degrees");
        FlightInput(wing,true,-90/.64f,-90/.64f);yield return null;
        Check(Vector3.Angle(cam.transform.forward,Vector3.down)<.15f,"pan below aircraft after horizon scan");
        FlightInput(wing,true,0,-260);yield return null;
        Check(Vector3.Dot(cam.transform.forward,wing.forward)<-.99f&&cam.transform.forward.y<0,"rear underbody view retained");
        FlightInput(wing,true,0,300);FlightInput(wing,true,-410,-2);yield return null;var leftView=cam.transform.forward;
        FlightInput(wing,true,495,0);yield return null;
        Check(Vector3.Angle(leftView,cam.transform.forward)>165&&Vector3.Dot(cam.transform.forward,wing.go.transform.up)<0&&
            Abs(DeltaAngle(course,wing.yaw))<.05f&&Abs(DeltaAngle(course,yaw))<.05f&&pitch==planePitch,
            "underside sweep independent of steering");
        ResetPass();Track();testFire=true;
        for(int i=0;i<FloorToInt(.84f*hz);i++){Track();yield return null;}
        Check(wing.bay.target==target&&wing.bay.progress>.38f&&trackedFired==0,"early lock cannot fire "+wing.bay.progress);
        yield return Snap(SectorKey+"Tracking");
        FlightInput(wing,true,64,0);yield return new WaitForSeconds(.123f);
        Check(wing.bay.target==null&&wing.bay.progress==0,"leaving target cancels lock");
        testFire=false;ResetPass();
        for(int i=0;i<FloorToInt(1.41f*hz);i++){Track();yield return null;}
        Check(wing.bay.progress<1&&wing.bay.progress>.827f&&trackedFired==0,"lock duration gate "+wing.bay.progress);
        for(int i=0;i<CeilToInt(.262f*hz);i++){Track();yield return null;}
        Check(wing.bay.target==target&&wing.bay.progress==1,"locked after continuous aim");
        yield return Snap(SectorKey+"Lock");
        Track();testFire=true;yield return new WaitForSeconds(.118f);testFire=testAim=false;
        Check(trackedFired==1&&wing.bay.seek==1&&wing.bay.target==null,"single tracked round, consumes lock");
        LocateTestRig(target,TestRoad(15,.04f),0);pitch=6;yaw=90;
        yield return new WaitForSeconds(2.57f);
        Check(trackedHits==1&&target.hp<target.max,"tracked moving target "+trackedHits+" hp="+target.hp);
        wing.serviced=false;ServicePools(wing,18);
        Check(wing.bay.seek==2&&wing.bay.tele==0&&StoresFull(wing),"wing replenishes its own slots only");
        foreach(float scroll in new[]{-1f,1f}){
            testMountThree=true;HumanControl(1f/32);testMountThree=false;
            Check(wing.bay.driverKit==2,"number 3 selects the third slot");
            testMountWheel=scroll;HumanControl(1f/32);testMountWheel=0;
            Check(wing.bay.driverKit==(scroll<0?0:1),"wheel leaves manual slot 3 in scroll direction");
            testMountWheel=scroll;HumanControl(1f/32);testMountWheel=0;
            Check(wing.bay.driverKit==(scroll<0?1:0),"desktop wheel cycles only slots 1 and 2");
        }
        testMountThree=true;HumanControl(1f/32);testMountThree=false;
        Check(Mounted(wing,0)==MountMode.WingDrop&&wing.bay.drop==1,"third slot carries only one");
        testAim=true;testGas=-1;LocateTestRig(wing,road+V(-66,63,0),90,27);yield return new WaitForSeconds(.3f);
        yield return Snap(SectorKey+"Payload");
        yield return new WaitForEndOfFrame();
        Check(ShowDropCue&&!mortarArc&&wing.bay.drop==1&&dropsReleased==0,"third slot preview without consuming inventory");
        Check(ScreenOf(dropPreviewPoint,out _),"drop cue is on screen in the belly view");
        testAim=false;yield return null;yield return new WaitForEndOfFrame();
        Check(!ShowDropCue,"releasing aim clears drop cue");
        testAim=true;yield return null;yield return new WaitForEndOfFrame();
        Check(ShowDropCue,"aim restores drop cue");
        testFire=true;yield return new WaitForSeconds(.43f);testFire=false;
        Check(!ShowDropCue&&wing.bay.drop==0,"empty slot clears the preview while still aiming");
        testAim=false;
        ServicePools(wing,80);
        Check(dropsReleased==1&&wing.bay.drop==0&&!StoresFull(wing),"single-use until flyover");
        yield return new WaitForSeconds(3.72f);
        Check(dropsLanded==1&&dropsReleased==1,"one payload hit");
        LocateTestRig(wing,InitialHQ(1-side)+Up(88),0,27);yield return null;
        Check(!wing.serviced&&wing.bay.drop==0,"no supply at other airbase");
        var home=AirCenter(side);float supply=AirRange(side);
        LocateTestRig(wing,home+V(supply+1,88,0),0,27);yield return null;
        Check(!wing.serviced&&wing.bay.drop==0,"1m outside air base");
        LocateTestRig(wing,home+V(supply-1,88,0),0,27);yield return null;
        Check(wing.serviced&&wing.bay.drop==1,"1m inside extended air base");
        LocateTestRig(wing,home+Up(88),0,27);yield return null;
        Check(wing.serviced&&wing.bay.drop==1&&StoresFull(wing),"own airbase restores single payload");
        Check(Leave(player)&&player.glide&&Seat==null,"eject to parachute");
        Debug.Log($"S67_WING {SectorKey} rate={hz} shots={fired} rpm={fired*30} guided={trackedFired}/{trackedHits} alt={firstAltitude:F1}");
        yield return new WaitForSeconds(9.6f);
        Check(Available(WingIndex,side)==wing&&wing.Parked&&!wing.go.activeSelf,"reserve returns after ejection");
    }
    IEnumerator CrewLockCheck(){
        int hz=RateOfCheck;Time.captureDeltaTime=1f/hz;
        freezeAI=true;EnterRound();
        Check(!lockVehicle&&page==Page.Deploy,"lock defaults off");
        Pause();PageTo(Page.Options);yield return null;
        yield return Tap(mx+506,my+191);
        Check(lockVehicle,"lock is enabled by settings");
        yield return Snap("CrewLock");
        PageTo(returnTo);Resume();yield return null;
        deployCar=1;Deploy();var tank=Seat;
        Check(tank!=null&&player.Driver&&RideLocked(tank)&&tank.passenger==null&&tank.crew[2]==null&&passengers==0,"initial squad does not auto-board");
        if(tank==null)yield break;
        var squad=actors.FindAll(a=>a!=player&&a.team==side&&a.squad==player.squad);
        var first=squad[0];var second=squad[1];
        Check(!Board(first,tank)&&first.ride==null,"direct boarding denied");
        Retire(second);
        Check(!SquadRide(second)&&!second.Live,"no squad spawn on a locked vehicle");
        SwitchSeat(1);yield return new WaitForSeconds(.43f);
        Check(Seat==tank&&tank.driver==null&&player.seat==1&&!Board(first,tank),"locking follows the player across seats");
        noticeEnd=0;yield return Snap(SectorKey+"Privacy");
        SwitchSeat(0);Pause();PageTo(Page.Options);yield return null;
        yield return Tap(mx+303,my+191);PageTo(returnTo);Resume();yield return null;
        Check(!lockVehicle&&Board(first,tank)&&tank.passenger==first,"unlock allows a new partner");
        lockVehicle=true;Spawn(second,TestRoad());
        Check(first.ride==tank&&!Board(second,tank),"locking keeps current crew");
        Leave(player,true);
        Check(!RideLocked(tank)&&tank.driver==first&&Board(second,tank),"leaving releases lock and hands over driving");
        Debug.Log($"S67_LOCK {SectorKey} rate={hz} exchanged={tank.driver==first} seats={tank.Seats}");
    }
    IEnumerator ContactCheck(){
        int hz=RateOfCheck;Time.captureDeltaTime=1f/hz;
        QuietTest();
        var enemy=actors.Find(a=>a.team!=side);
        var ally=actors.Find(a=>a.team==side&&a!=player);
        float north=TestRoad().z;
        PlaceFilmVehicle(1,TestRoad(1),90);
        var tank=Seat;
        var carrier=fleet.Find(r=>r.reserved&&r.team==side&&r.type==0);
        var foe=fleet.Find(r=>r.reserved&&r.team!=side&&r.type==0);
        Check(fleet.TrueForAll(r=>r.bodies.Length>=2&&r.hull==r.bodies[0]&&System.Array.TrueForAll(r.bodies,x=>motors[x]==r)),
            "all collision sections registered");
        Check(!Physics.GetIgnoreLayerCollision(Human,Vehicle)&&!Physics.GetIgnoreLayerCollision(EastVehicle,Human)&&
            !Physics.GetIgnoreLayerCollision(EastHuman,EastVehicle)&&!Physics.GetIgnoreLayerCollision(EastHuman,Vehicle),
            "character controllers see both teams' hulls");
        LocateTestRig(tank,TestRoad(1),90,14);
        LocateTestRig(carrier,TestRoad(12),90);
        var from=carrier.pos;
        testGas=1;
        float startTime=Time.time;
        int collisions=trafficHits;
        while(trafficHits==collisions&&Time.time-startTime<.5f)yield return null;
        float impactVelocity=tank.speed;
        // Measure at impact, before the powered wheels accelerate the tank again.
        Check(trafficHits==collisions+1&&impactVelocity<12&&impactVelocity>8&&carrier.shove.x>10,"first impulse tank="+impactVelocity+" carrier="+carrier.shove.x);
        while(Time.time-startTime<.54f)yield return null;
        testGas=0;testBrake=true;
        Check(trafficHits>=1&&Distance(from,carrier.pos)>1&&tank.speed<14,"tank transfers momentum to empty friendly APC "+tank.speed+" push "+Distance(from,carrier.pos));
        Check(carrier.hp==carrier.max&&tank.hp==tank.max&&carrier.actual.x>1,"ally pushed without damage");
        var delay=carrier.pos;
        Observe(tank.pos+V(5.4f,5.47f,-14),tank.pos+V(3.45f,1,0),44);
        yield return Snap(SectorKey+"Impact",false);
        yield return new WaitForSeconds(.47f);
        float coast=Distance(delay,carrier.pos);
        Check(coast>.37f&&!PairContact(tank,carrier,false,out _,out _),"push coasts and separates "+coast);
        float pushed=Distance(from,carrier.pos);testBrake=false;
        LocateTestRig(carrier,TestRoad(13)+XZ(0,.691f),0);
        LocateTestRig(tank,TestRoad(2),90,15);
        int before=trafficHits;
        testGas=1;yield return new WaitForSeconds(.614f);
        testGas=0;
        Check(trafficHits>before&&Abs(carrier.kick)>.42f&&carrier.pos.x>TestRoad(13).x+.67f,"side swipe transfers lateral speed and yaw kick="+carrier.kick+" x="+carrier.pos.x);
        LocateTestRig(carrier,carrier.pad,carrier.homeYaw);
        LocateTestRig(foe,TestRoad(12),270,13);
        LocateTestRig(tank,TestRoad(0),90,15);
        testGas=1;yield return new WaitForSeconds(.57f);testGas=0;
        Check(foe.hp<foe.max&&tank.pos.x<foe.pos.x&&!PairContact(tank,foe,false,out _,out _),
            "opposing hulls stop each other and transfer impact hp="+foe.hp+" x="+tank.pos.x+"/"+foe.pos.x);
        LocateTestRig(foe,foe.pad,foe.homeYaw);
        LocateTestRig(tank,TestRoad(1),90,15);
        Spawn(enemy,TestRoad(9));enemy.invulnerable=0;
        Spawn(ally,TestRoad(8)+XZ(0,1.07f));ally.invulnerable=0;
        testGas=1;int prior=player.kills;
        yield return new WaitForSeconds(.61f);testGas=0;
        Check(!enemy.Live&&runOvers==1&&player.kills==prior+1&&enemy.lastEnemy==player,"moving hull scores once");
        Check(ally.Live&&ally.hp>=99,"no friendly run-over damage");
        Retire(ally);Retire(enemy);
        LocateTestRig(tank,TestRoad(14),90,-7.3f);
        Spawn(enemy,TestRoad(8));enemy.invulnerable=0;
        testGas=-1;yield return new WaitForSeconds(.58f);testGas=0;
        Check(!enemy.Live&&runOvers==2,"reverse has a swept contact");
        Retire(enemy);
        LocateTestRig(tank,TestRoad(3),90,3);
        Spawn(enemy,TestRoad(6.7f));enemy.invulnerable=0;
        yield return new WaitForSeconds(.43f);
        Check(enemy.Live&&enemy.hp>=99,"creeping cannot cause a run-over");
        Retire(enemy);
        LocateTestRig(tank,TestRoad(2),90,15);
        Spawn(enemy,TestRoad(9));enemy.invulnerable=Time.time+4;
        testGas=1;yield return new WaitForSeconds(.55f);testGas=0;
        Check(enemy.Live&&enemy.hp>=99,"spawn protection works on hull contact");
        Retire(enemy);
        LocateTestRig(tank,TestRoad(1),90,15);
        Spawn(enemy,TestRoad(7)+Up(5));enemy.invulnerable=0;
        testGas=1;yield return new WaitForSeconds(.55f);testGas=0;
        Check(enemy.Live&&runOvers==2,"elevated character is clear of the deck");
        Retire(enemy);
        var rotor=fleet.Find(r=>r.Rotor&&r.team!=side&&r.reserved);
        var wing=fleet.Find(r=>r.Wing&&r.team==side&&r.reserved);
        var anchor=TestRoad(5)+Up(90);
        LocateTestRig(rotor,anchor,0);LocateTestRig(wing,anchor+XZ(15,0),90);
        wing.motionStart=anchor-XZ(15,0);wing.unmanned=Time.time;
        bool endsClear=!PairContact(wing,rotor,false,out _,out _);
        bool impact=PairContact(wing,rotor,true,out var firstAxis,out float pass);
        Check(endsClear&&impact&&pass>6&&firstAxis.x<-.85f,
            "fast air crossing is detected between frames clear="+endsClear+" pass="+pass+" axis="+firstAxis);
        LocateTestRig(wing,anchor+XZ(4.6f,0),0);
        Check(PairContact(rotor,wing,false,out _,out _),"actual wingtip collision away from centre");
        LocateTestRig(wing,anchor+Up(10),0);
        Check(!PairContact(rotor,wing,false,out _,out _),"vertical air clearance");
        if(arena==0){
            var left=fleet.Find(r=>r.Boat&&r.team==0&&r.reserved);
            var right=fleet.Find(r=>r.Boat&&r.team==1&&r.reserved);
            LocateTestRig(left,V(15,WaterY,111),90);LocateTestRig(right,V(21,WaterY,111),90);
            left.actual=XZ(16,0);right.actual=default;
            if(PairContact(left,right,false,out var axis,out float depth))ResolveHit(left,right,axis,depth,true);
            Check(right.shove.x>2&&right.pos.x>21,"two boats separate on water");
        }
        Debug.Log($"S67_TRAFFIC {SectorKey} rate={hz} hits={trafficHits} push={pushed:F2} coast={coast:F2} runs={runOvers} road={north}");
    }
}
