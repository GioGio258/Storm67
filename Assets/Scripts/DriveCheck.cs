using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    IEnumerator CheckDrivingHands67(){
        for(int type=0;type<vehicles.Length;type++){
            var car=fleet.Find(v=>v.homeTeam==side&&v.type==type&&(v.Bike?!v.mapOff:v.reserved));
            Check(car!=null,"exam vehicle "+type);
            if(car==null)continue;
            ChooseLocalPlayer(type%Characters.players.Length);
            car.blocked=false;car.go.SetActive(true);
            var p=car.Boat?car.pad:car.Air?TestRoad(9)+Up(56):TestRoad(9);
            car.pos=p;car.yaw=car.aim=78;car.go.transform.SetPositionAndRotation(p,Y(78));
            PutPlayer(TestRoad(8),TestRoad(9));
            Check(Board(player,car),"board "+type);
            cockpit=true;autoView=false;testTurn=.57f;testGas=.19f;
            yield return new WaitForSeconds(.42f);
            Check(cabin.root&&cabin.root.gameObject.activeInHierarchy&&cabin.stick&&!ShowingBody67&&
                !ActiveArmView&&!usingToolSkin,"exclusive first-person cabin "+type);
            if(cabin.stick){
                var hands=cabin.stick.GetComponentsInChildren<SkinnedMeshRenderer>();
                Check(hands.Length>0&&System.Array.TrueForAll(hands,h=>h.enabled&&h.sharedMesh.boneWeights.Length>0&&
                    (!SourceActors67||h.sharedMesh.name.StartsWith("Hands/"+Characters.actor+"/"))),
                    "finger rig follows steering "+type);
            }
            yield return Snap(SectorKey+"Grip"+type,false,1280,720);
            testTurn=testGas=0;cockpit=false;ReleaseOnSet();
            yield return null;
        }
    }
    IEnumerator DriveNorth67(){
        Check(WakeConquest,"use Wake conquest for the North Camp road trial");
        if(!WakeConquest)yield break;
        NorthGridCheck67();
        WeatherChange(0,true);
        var route=NorthRoute67();
        foreach(int kind in new[]{1,0}){
            if(kind==0)System.Array.Reverse(route);
            var start=route[0];
            PlaceFilmVehicle(kind,AtGround(start.x,start.z,.075f),Heading(route[1]-start));
            var car=Seat;
            Check(car!=null&&car.Land&&car.type==kind,"board ground vehicle for North Camp "+kind);
            if(car==null)yield break;
            int i=1,blocked=0,offRoad=0,crushBefore=crushedProps;
            float until=Time.time+30,peak=0;
            cockpit=false;pitch=11;yaw=car.yaw;
            bool photographed=false;
            while(Seat==car&&Time.time<until){
                var p=Flat(car.pos);
                var a=route[i-1];var b=route[i];var v=b-a;
                float along=Vector3.Dot(p-a,v)/v.sqrMagnitude;
                if(along>=1&&i<route.Length-1){i++;continue;}
                var close=a+v*Clamp01(along);
                peak=Max(peak,(p-close).magnitude);
                if(!RoadAt(p.x,p.z))offRoad++;
                if(car.shunt>Time.time)blocked++;
                if(i==route.Length-1&&(p-b).sqrMagnitude<1.6f)break;
                // Steer with the same two axes as the keyboard. Do not move
                // or rotate the chassis directly at any point on the route.
                Vector3 aim=close;
                float look=5.5f;
                for(int j=i;j<route.Length;j++){
                    var step=route[j]-aim;
                    if(step.magnitude>=look){aim+=step.normalized*look;break;}
                    look-=step.magnitude;aim=route[j];
                }
                testTurn=Clamp(DeltaAngle(car.yaw,Heading(aim-p))*.058f,-1,1);
                testGas=Clamp01(10.5f/throttle[kind]);
                if(!photographed&&p.x>172&&p.x<187){
                    photographed=true;
                    yield return Snap(kind==1?"CampTank":"CampArmor",false,1440,810);
                }
                yield return null;
            }
            testTurn=testGas=0;
            float left=(Flat(car.pos)-route[route.Length-1]).magnitude;
            Debug.Log($"S67_NORTH_DRIVE kind={kind} at={car.pos} left={left:F2} deviation={peak:F2} blocked={blocked} offRoad={offRoad} crushed={crushedProps-crushBefore}");
            Check(Seat==car&&left<1.28f&&blocked==0&&offRoad==0&&crushedProps==crushBefore,
                "uninterrupted drive around North Camp "+kind+" at "+car.pos);
            ReleaseOnSet();
        }
    }
    IEnumerator RotorBayCheck67(){
        freezeAI=true;EnterRound(true);yield return null;
        for(int team=0;team<2;team++){
            var visible=fleet.FindAll(r=>r.homeTeam==team&&r.Rotor&&r.go.activeInHierarchy);
            var bay=Available(2,team);
            var crew=fleet.Find(r=>r.homeTeam==team&&r.Rotor&&!r.reserved);
            Check(visible.Count==1&&visible[0]==bay&&bay.Empty&&!bay.Parked,"one ground helicopter per team "+team);
            Check(crew!=null&&crew.Parked&&!crew.go.activeSelf&&!SolidRig(crew)&&!HullOnMap(crew),"no floating helicopter or marker "+team);
            foreach(var r in new[]{bay,crew}){
                bool dry=TraceGround(r.pos,out var deck,.51f,.88f);
                Check(dry&&Abs(r.pos.y-deck.point.y)<.43f,"helicopter on real landing surface "+r.id+" "+r.pos);
                if(Assault)for(int n=1;n<fronts.Length;n++)
                    Check(fronts[n].pads[r.id]==r.pad,"helicopter pad retained at sector "+n);
                Debug.Log($"S67_ROTOR_BAY team={team} id={r.id} at={r.pos} height={(dry?r.pos.y-deck.point.y:-99):F3} visible={r.go.activeSelf}");
            }
            if(!Command("-skipshots")){
                Observe(bay.pos+Y(bay.homeYaw)*V(14,10,16),bay.pos+Up(1.44f),56);
                yield return Snap(SectorKey+"Apron"+team,false,1440,810);
            }
            var pilot=actors.Find(u=>u!=player&&u.team==team&&u.standby==crew);
            Check(pilot!=null&&!pilot.Live&&crew.crewReady>Time.time,"pilot on roster before boarding");
            if(pilot==null)continue;
            crew.crewReady=Time.time-.01f;pilot.respawnAt=Time.time-.01f;
            Physics.SyncTransforms();
            Check(WaitingForCrew(crew),"clear AI apron "+crew.pos);
            FleetDispatch();
            Check(crew.driver==pilot&&crew.go.activeInHierarchy&&!crew.Parked&&SolidRig(crew),"piloted helicopter appears");
            if(crew.driver!=pilot)continue;
            for(int i=0;i<38;i++)VehicleStep(crew,0,0,1,false,false,1f/32);
            Check(crew.pos.y>crew.pad.y+5&&!crew.blocked,"helicopter lifts off "+team+" "+crew.pos);
            Leave(pilot,true);Retire(pilot);
            crew.blocked=true;crew.go.SetActive(false);Physics.SyncTransforms();
            RestoreRig(crew);
            Check(!crew.blocked&&crew.Parked&&!crew.go.activeSelf&&crew.pos==crew.pad,"AI replacement remains offstage until crewed");
            Check(bay.Empty&&bay.go.activeSelf&&Available(2,team)==bay,"human reserve unaffected");
        }
    }
    IEnumerator DriveTrial(){
        if(Command("-rotorbays")){yield return RotorBayCheck67();yield break;}
        QuietTest();
        if(Command("-grips")){yield return CheckDrivingHands67();yield break;}
        int hz=Command("-fasttick")?60:Command("-coarsetick")?21:32;
        Time.captureDeltaTime=1f/hz;
        if(Command("-northroad")){yield return DriveNorth67();yield break;}
        Check(shoulders!=null&&shoulders.Length==655360,"crush data loaded");
        PlaceFilmVehicle(2,arena==0?V(20,35,107):V(65,64,65),350);
        var heli=Seat;cockpit=true;
        yaw=57;pitch=8;testGas=.55f;
        yield return new WaitForSeconds(1.11f);
        Check(Abs(DeltaAngle(heli.yaw,57))<1&&Vector3.Dot(heli.v.normalized,Y(57)*Vector3.forward)>.975f,
            "first person course "+heli.yaw+" v="+heli.v);
        yield return Snap(SectorKey+"Pilot");
        cockpit=false;
        yield return null;
        Check(Abs(DeltaAngle(yaw,57))<.2f&&Abs(DeltaAngle(heli.yaw,yaw))<1,"third person kept course");
        yaw=-24;testAim=true;
        yield return new WaitForSeconds(1.29f);
        Check(Abs(DeltaAngle(heli.yaw,-24))<1&&Vector3.Dot(heli.v.normalized,Y(-24)*Vector3.forward)>.97f,
            "third person course "+heli.yaw+" v="+heli.v);
        testAim=false;
        yield return Snap(SectorKey+"Course");
        float start=yaw;testTurn=1;yield return new WaitForSeconds(.47f);testTurn=0;
        Check(DeltaAngle(start,yaw)>32&&DeltaAngle(start,heli.yaw)>15,"pilot steering also rotates view");
        pitch=-49;float initial=heli.pos.y;
        yield return new WaitForSeconds(.86f);
        Check(heli.pos.y>initial+2.6f,"pilot climbs with upward look");
        pitch=55;cockpit=true;
        yield return new WaitForSeconds(1.48f);
        Check(heli.yVel< -6,"cockpit follows downward look");
        ReleaseOnSet();
        PlaceFilmVehicle(1,TestRoad(9),90);var tank=Seat;
        void Restart(Vector3 point,float angle){
            tank.pos=point;tank.v=default;tank.speed=tank.yVel=tank.turnSpeed=tank.roll=tank.bank=tank.slip=0;
            tank.yaw=tank.aim=yaw=angle;tank.go.transform.SetPositionAndRotation(point,Y(angle));
            Physics.SyncTransforms();
        }
        foreach(int sign in new[]{1,-1}){
            Restart(TestRoad(9),90);
            testTurn=sign;testGas=-1;
            yield return new WaitForSeconds(.64f);
            Check(tank.speed< -2&&sign*DeltaAngle(90,tank.yaw)< -14,"tank reverse "+sign+" yaw "+tank.yaw);
            Restart(TestRoad(9),90);testGas=1;
            yield return new WaitForSeconds(.64f);
            Check(tank.speed>2&&sign*DeltaAngle(90,tank.yaw)>14,"tank forward "+sign);
        }
        testTurn=testGas=0;
        var ramp=arena==0?AtGround(37,-184,.076f):AtGround(33,79,.076f);
        Restart(ramp,0);
        testGas=1;
        yield return new WaitForSeconds(1.68f);
        Debug.Log($"S67_GRADE {hz}Hz from {ramp} to {tank.pos} speed={tank.speed} tilt={tank.bank}");
        Check(tank.pos.z-ramp.z>7&&tank.pos.y-ramp.y>1.59f,"uphill test "+tank.pos);
        yield return Snap(SectorKey+"Grade");
        testGas=0;
        var creep=TestRoad(9);
        var along=Vector3.right;
        float nose=tank.length*.428f;
        Restart(creep,90);
        var first=creep+along*(nose+.28f);
        var second=creep+along*(nose+1.24f);
        PropAt("Barrel",first.x,first.z,0,1);
        PropAt("Barrel",second.x,second.z,0,1);
        Prop AtBarrel(Vector3 point){
            foreach(var item in scenery.Values)if(item.id=="Barrel"&&Flat(item.pos-point).sqrMagnitude<.0025f)return item;
            return null;
        }
        Physics.SyncTransforms();
        var one=AtBarrel(first);var two=AtBarrel(second);
        Check(one!=null&&two!=null,"creep test obstacles are registered");
        if(one!=null&&two!=null){
            testBrake=true;
            yield return new WaitForSeconds(.13f);
            Check(one.box&&one.box.enabled&&two.box&&two.box.enabled,"idle tank doesn't clear nearby obstacles");
            testBrake=false;testGas=.006f;
            yield return new WaitForSeconds(.23f);
            Check((!one.box||!one.box.enabled)&&two.box&&two.box.enabled&&Abs(tank.speed)<.25f,
                "first barrel crushes on crawl, second only on contact");
            Restart(creep+along*.96f,90);
            yield return new WaitForSeconds(.23f);
            Check(!two.box||!two.box.enabled,"second barrel crushes even after returning to zero speed");
        }
        testGas=0;
        var wallNode=Node("CreepTrialMainWall",creep+along*(nose+.20f)+Up(1.21f),null,Detail);
        var wall=Solid(wallNode,default,V(.34f,2.4f,tank.width*1.4f));
        Restart(creep,90);
        testGas=.006f;
        yield return new WaitForSeconds(.3f);
        Check(wall&&wall.enabled&&Vector3.Dot(Flat(tank.pos-creep),along)<.034f,
            "structural walls still block a pushing ground vehicle");
        testGas=0;wall.enabled=false;Destroy(wallNode);Physics.SyncTransforms();
        int prior=crushedCells;
        var targets=arena==0?new[]{XZ(182,-220),XZ(53,-212),XZ(146,-208),XZ(204,-197),XZ(82,-191),XZ(4,-182),XZ(119,-174)}:
            new[]{XZ(-59,-165),XZ(-97,-154),XZ(-28,-150),XZ(-116,-128),XZ(-75,-123),XZ(-156,-122),XZ(-218,-100)};
        foreach(var target in targets){
            Vector3 at=AtGround(target.x+.5f,target.z-2.21f,.052f);
            if(Foundation(at,.69f))continue;
            Restart(at,0);tank.speed=1.84f;
            testGas=.31f;
            yield return new WaitForSeconds(.218f);
            testGas=0;CommitSectors(true);
            if(crushedCells>prior+5)break;
        }
        Check(crushedCells>prior+5&&dirtyTiles.Count==0&&lostCells>0,"low shoulder physically broken "+(crushedCells-prior));
        Debug.Log($"S67_CHASSIS {SectorKey} rate={hz} cells={crushedCells} props={crushedProps} hp={tank.hp}");
        Check(System.Array.TrueForAll(sites,site=>site.post&&site.post.activeSelf)&&bridges.TrueForAll(b=>!b.ruin),"crush retains sites and crossing");
        ReleaseOnSet();
    }
}
