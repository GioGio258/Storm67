using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    void CheckSightPixel(Rig rig,Vector3 origin,string view){
        var ray=cam.ViewportPointToRay(new Vector3(.5f,.5f));
        Vector3 expected=Physics.Raycast(ray,out var hit,383,Scenery|Versus(rig.team))?hit.point:ray.GetPoint(152);
        var axis=VehicleAim(rig,origin);
        if(rig.Wing&&!cockpit)expected=WingRayPoint(rig);
        var pixel=cam.WorldToScreenPoint(origin+axis*(expected-origin).magnitude);
        float offset=Vector2.Distance(new Vector2(pixel.x,pixel.y),new Vector2(cam.pixelWidth,cam.pixelHeight)*.5f);
        Check(!MountZoom&&!autoView&&pixel.z>0&&offset<.6f,"screen-centred "+view+" error="+offset.ToString("F3")+" px");
    }
    IEnumerator SeatTrial(){
        QuietTest();
        int hz=Command("-fasttick")?60:Command("-coarsetick")?21:32;
        Time.captureDeltaTime=1f/hz;
        var name=SectorKey;
        for(int i=0;i<vehicles.Length;i++){
            var r=fleet.Find(v=>v.type==i&&v.homeTeam==side&&(v.Bike?!v.mapOff:v.reserved));
            Check(r!=null,"vehicle available "+i);
            if(r==null)continue;
            if(r.Bike){
                Check(!r.reserved&&r.Seats==2&&Mounted(r,0)==MountMode.Transport&&Mounted(r,1)==MountMode.Transport,
                    "map motorcycles have two unarmed seats");
                continue;
            }
            Check(Mounted(r,0)==(r.Wing?MountMode.WingAuto:i==2?MountMode.Cluster:MountMode.Cannon),"first slot "+i);
            Check(Mounted(r,1)==(i==2?MountMode.Auto:i==1?MountMode.Lobber:r.Boat?MountMode.Mortar:MountMode.Transport),"second seat "+i);
            Check(Mounted(r,2)==MountMode.Transport,"troop carrier "+i);
        }
        PlaceFilmVehicle(1,TestRoad(9),90);var tank=Seat;
        yield return new WaitForSeconds(.41f);yield return Snap(name+"MainSight");
        CheckSightPixel(tank,DriverPoint(tank),"tank chase");
        ChooseMount(1);yield return new WaitForSeconds(.21f);yield return Snap(name+"BeltSight");
        ChooseMount(0);
        SwitchSeat(1);pitch=-11;yield return new WaitForSeconds(.3f);
        testFire=true;yield return new WaitForSeconds(.115f);testFire=false;
        yield return new WaitForSeconds(.73f);
        Check(burstFired==5&&tank.bay.auxiliary==10&&tank.shells==tank.maxShells,"complete tank burst "+burstFired);
        yield return Snap(name+"Volley");
        int stock=tank.bay.auxiliary;
        SwitchSeat(0);ChooseMount(1);SwitchSeat(1);
        Check(tank.bay.auxiliary==stock&&tank.bay.auxAt>Time.time,"independent gunner stock");
        SwitchSeat(2);testFire=true;yield return new WaitForSeconds(.563f);testFire=false;
        Check(burstFired==5&&tank.heat==0&&tank.shells==tank.maxShells,"transport seat cannot shoot");
        SwitchSeat(0);Check(Mounted(tank,0)==MountMode.Belt,"driver selection retained");
        tank.shells=0;tank.hp=tank.max*.4f;tank.supply=0;tank.lastHit=Time.time-.71f;
        tank.pos=TestRoad(12);tank.go.transform.position=tank.pos;
        yield return new WaitForSeconds(.66f);
        Debug.Log($"S67_REPAIR_WAIT depot={tank.serviced} now={tank.hp:R} wanted={tank.max*.4f:R} dt={Time.time-tank.lastHit}");
        Check(!tank.serviced&&Abs(tank.hp-tank.max*.4f)<.001f&&Time.time-tank.lastHit<1.5f,"self repair delayed after hit");
        tank.lastHit=Time.time-8;
        yield return new WaitForSeconds(6.141f);
        float slow=tank.hp/tank.max-.4f;
        Check(slow>.112f&&slow<.15f&&tank.shells==1&&tank.bay.auxiliary>stock,"self recovery "+slow+" shells="+tank.shells);
        var garage=System.Array.Find(garages,g=>g[3]==side);
        tank.go.transform.position=tank.pos=Mark(garage)+XZ(4,0);
        float before=tank.hp;
        yield return new WaitForSeconds(3.21f);
        float fast=(tank.hp-before)/tank.max;
        Check(tank.serviced&&fast>slow*2&&tank.shells>=3&&tank.bay.auxiliary==SideStock(tank),"quick refill "+fast);
        Debug.Log($"S67_REGEN {name} hp6s={slow:F3} hp3sFast={fast:F3} stores={tank.shells}/{tank.bay.auxiliary}");
        tank.serviced=false;tank.bay.auxiliary=4;tank.bay.auxFill=0;ServicePools(tank,3.2f);
        Check(tank.bay.auxiliary==9,"tank reloads five at once "+tank.bay.auxiliary);
        ReleaseOnSet();
        PlaceFilmVehicle(arena==0?3:0,arena==0?V(20,WaterY,129):TestRoad(8),180);
        var aux=Seat;SwitchSeat(1);pitch=-6;
        yield return new WaitForSeconds(.311f);
        if(aux.Boat)yield return Snap(name+"MortarSight");
        Vector3 mortarArc=arcEnd,priorLob=lastLob;int mortarPreview=lobPreview;
        testFire=true;yield return new WaitForSeconds(.651f);testFire=false;
        Check(aux.Boat?mortarFired==2&&aux.bay.auxiliary==6:mortarFired==0&&aux.heat==0,"boat or passenger "+mortarFired);
        if(aux.Boat){
            Check(mortarPreview>2&&mortarArc!=default,"boat mortar preview "+mortarPreview);
            float waitStart=Time.time;
            while(lastLob==priorLob&&Time.time-waitStart<5)yield return null;
            Debug.Log($"S67_MORTAR_ARC arc={mortarArc} lob={lastLob} delta={Vector3.Distance(mortarArc,lastLob):F2} wait={Time.time-waitStart:F2}");
            Check(lastLob!=priorLob&&Vector3.Distance(mortarArc,lastLob)<1.05f,"boat mortar arc matches landing "+Vector3.Distance(mortarArc,lastLob));
        }
        yield return Snap(name+"Aft");
        if(aux.Boat){
            aux.serviced=false;aux.bay.auxiliary=6;aux.bay.auxFill=0;ServicePools(aux,4.7f);
            Check(aux.bay.auxiliary==8,"boat reloads two at once "+aux.bay.auxiliary);
        }
        ReleaseOnSet();
        var pos=arena==0?V(-15,34,102):V(67,57,38);
        PlaceFilmVehicle(2,pos,90);var heli=Seat;
        pitch=-14;yield return new WaitForSeconds(.381f);
        yield return Snap(name+"PodSight");
        CheckSightPixel(heli,DriverPoint(heli),"rotor chase");
        testFire=true;yield return new WaitForSeconds(.099f);testFire=false;
        int seen=0;foreach(var shot in bolts)if(shot.kind==PodType&&shot.from==player){
            Check(Abs(shot.v.magnitude-240)<.12f,"twice previous pod speed "+shot.v.magnitude);seen++;
        }
        Check(seen>0,"live pod flight sampled");
        yield return Snap(name+"PodFlight");
        yield return new WaitForSeconds(.553f);
        Check(podFired==4&&heli.shells==heli.maxShells-4,"four rockets "+podFired);
        Check(heli.bay.port==4,"all four port offsets visited");
        for(int port=0;port<4;port++){
            var local=heli.go.transform.InverseTransformPoint(PodOrigin(heli,port));
            Check(Abs(local.x-((port%2==0?-1:1)*(port<2?1.84f:2.39f)))<.001f&&Abs(local.z-1.39f)<.001f,"port "+port+" at "+local);
        }
        var target=fleet.Find(v=>v.Heavy&&v.reserved&&v.team!=side);
        void SetTarget(Vector3 point){
            // A deployment-only reserve is invulnerable and normally hidden
            // until it is deployed. Exercise the same state as a vacated tank.
            target.unmanned=Time.time;
            target.pos=point;target.yVel=0;target.speed=0;target.v=default;target.blocked=false;target.hp=target.max;
            target.go.SetActive(true);target.go.transform.SetPositionAndRotation(point,Y(0));Physics.SyncTransforms();
        }
        // Keep the test subject on a real road in an unobstructed line of sight.
        SetTarget(TestRoad(7,.04f));
        void Point(){
            var vec=(target.pos+Up(target.height*.54f)-DriverPoint(heli)).normalized;
            yaw=Heading(vec);pitch=-Asin(vec.y)*Rad2Deg;
        }
        ChooseMount(1);Point();yield return new WaitForSeconds(1.37f);
        Check(Mounted(heli,0)==MountMode.Cursor&&heli.bay.target==null,"new helicopter secondary");
        testAim=true;yield return new WaitForSeconds(.36f);
        yield return Snap(name+"CursorReady");
        Check(MountZoom&&Vector3.Dot(cam.transform.forward,VehicleAim(heli,DriverPoint(heli)))>.999f,"zoom aim matches cursor");
        testFire=true;yield return new WaitForSeconds(.087f);testFire=false;
        Check(cursorFired==1&&heli.bay.cursor!=null&&heli.bay.seek==1&&trackedFired==0,"cursor launch without a lock");
        var visible=bolts.Find(b=>b.kind==CursorType&&b.from==player);
        Check(visible.body&&visible.ribbon&&visible.ribbon.startColor.r>.91f&&visible.ribbon.startColor.g<.3f&&
            visible.ribbon.time>.3f&&visible.orb.GetComponentInChildren<Collider>()==null,
            "in-flight red tail and ribbon are visible components, not collision or light");
        Check(fx.ContainsKey("rotaryFire.far")&&fx.ContainsKey("tankShot.b")&&fx.ContainsKey("rocketLaunch"),"combat audio bank loads in player");
        SetTarget(TestRoad(12,.04f));Point();
        yield return Snap(name+"Cursor");
        yield return new WaitForSeconds(2.3f);
        Check(cursorHits==1&&target.hp<target.max&&heli.bay.cursor==null,"cursor follows a changed aim "+cursorHits+" hp="+target.hp);
        testAim=false;pitch=-16;testFire=true;yield return new WaitForSeconds(.085f);testFire=false;
        var liveLink=heli.bay.cursor;ChooseMount(0);
        Check(liveLink!=null&&!liveLink.active&&heli.bay.cursor==null,"changing slots releases cursor");
        SwitchSeat(1);
        pitch=-9;yield return new WaitForSeconds(.31f);testFire=true;
        yield return new WaitForSeconds(.48f);testFire=false;
        Check(rotaryFired>=3&&heli.heat>0,"gunner cannon");
        var tiny=flashes.FindAll(f=>f.born>Time.time-.55f&&f.col==0xF4B77E);
        Check(tiny.Count>0&&tiny.TrueForAll(f=>f.radius<=.12f&&f.opacity<=.24f&&f.end-f.born<.036f),
            "mounted automatic flash briefly glows without entering the scene-light pool");
        yield return Snap(name+"AutoSight");
        ChooseMount(1);pitch=25;
        yield return new WaitForSeconds(.31f);testFire=true;
        yield return new WaitForSeconds(.136f);testFire=false;
        Check(InLink&&screenFired==1&&heli.bay.tele==0,"TV view armed");
        if(InLink){
            remote.heading+=17;remote.look=38;
            yield return new WaitForSeconds(.18f);
            Check(InLink&&Vector3.Dot(cam.transform.forward,remote.axis)>.984f&&Distance(cam.transform.position,heli.pos)>6,"TV camera follows input");
            yield return Snap(name+"Tele");
        }
        yield return new WaitForSeconds(3.3f);
        Check(!InLink&&Seat==heli&&player.seat==1&&Distance(cam.transform.position,heli.pos)<27,"returned to airframe");
        heli.bay.tele=1;heli.bay.teleAt=0;pitch=-12;
        testFire=true;yield return new WaitForSeconds(.15f);testFire=false;
        Check(InLink,"second link acquired");SwitchSeat(0);
        Check(remote==null&&!InLink&&Seat==heli&&player.Driver,"seat change ends TV link");
        var wingTarget=fleet.Find(v=>v.Wing&&v.team!=side);
        var rotorTarget=fleet.Find(v=>v.Rotor&&v.team!=side);
        void VerifyDirect(int kind,Rig r,float remain){
            r.blocked=false;r.unmanned=1;r.hp=r.max;r.go.SetActive(true);
            RoundContact(new Bolt{kind=kind,from=player,pos=r.pos,amount=GuidedPower,r=4.77f,force=0,
                cause=LaunchOrigin(player,heli,kind)},r.hull);
            Check(Abs(r.hp/r.max-remain)<.001f&&r.blocked==(remain==0),"direct air balance "+kind+"/"+r.type);
        }
        VerifyDirect(TeleType,wingTarget,0);
        VerifyDirect(TeleType,rotorTarget,.20f);
        VerifyDirect(TrackedType,rotorTarget,.20f);
        VerifyDirect(CursorType,rotorTarget,0);
        Check(Abs(TeleLifetime/6.35f-1.5f)<.001f&&PodDamageScale==.85f,"TV time/range and pod factors");
        Debug.Log($"S67_SEATS {name} rate={hz} burst={burstFired} mortar={mortarFired} rocket={podFired} cursor={cursorFired}/{cursorHits} air={rotaryFired} tv={screenFired}/{screenHits}");
        ReleaseOnSet();
    }
}
