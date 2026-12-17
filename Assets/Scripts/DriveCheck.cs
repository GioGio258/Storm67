using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    IEnumerator DriveTrial(){
        QuietTest();
        int hz=Command("-fasttick")?60:Command("-coarsetick")?21:32;
        Time.captureDeltaTime=1f/hz;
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
        Check(System.Array.TrueForAll(watchposts,post=>!post.ruin)&&bridges.TrueForAll(b=>!b.ruin),"crush retains sites and crossing");
        ReleaseOnSet();
    }
}
