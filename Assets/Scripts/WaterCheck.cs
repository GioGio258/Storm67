using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    IEnumerator SeaCheck(){
        QuietTest();
        foreach(int team in new[]{0,1}){
            var r=fleet.Find(m=>m.team==team&&m.Boat&&m.reserved);
            Check(r.Boat&&r.reserved&&Sailable(r.pos),"player launch "+team+" "+r.pos);
            r.blocked=true;r.respawn=1e6f;
            for(int i=0;i<106;i++){
                VehicleStep(r,1,0,0,false,false,1f/30);
                if(i%8==0)yield return null;
            }
            Check(Distance(r.pos,r.pad)>58,"launch channel clear "+team+" "+r.pos);
            r.go.SetActive(false);
            r=fleet.Find(m=>m.team==team&&m.Boat&&m.automatic);
            r.go.SetActive(true);
            Check(Sailable(r.pos),"support launch "+team+" "+r.pos);
            int steps=0;float sailed=0,maxZ=1e3f;
            bool permitted=true;
            for(int i=0;i<9500&&steps<=seaTrack[team].Length;i++){
                float gas=0,turn=0;bool brake=false;
                int route=r.route;
                Patrol(r,ref gas,ref turn,ref brake);
                if(route!=r.route)steps++;
                var last=r.pos;
                VehicleStep(r,gas,turn,0,brake,false,1f/30);
                sailed+=Flat(r.pos-last).magnitude;
                maxZ=Min(maxZ,r.pos.z);
                permitted&=InPlay(team,r.pos,r);
                if(i%36==0)yield return null;
            }
            Check(permitted&&InPlay(team,XZ(452,359),r)&&InPlay(team,XZ(-460,-389),r)&&
             InPlay(team,XZ(SeaMaxX,SeaMaxZ),r)&&InPlay(team,XZ(-SeaMaxX,-SeaMaxZ),r)&&
             !InPlay(team,XZ(SeaMaxX+1,0),r)&&!InPlay(team,XZ(0,-SeaMaxZ-1),r),"open both island flanks, finite sea limit");
            Check(r.gunner&&r.gunner.name=="twins"&&r.bodies.Length>=5&&r.length>8,"new vessel and articulated aft pair");
            Debug.Log($"S67_PATROL team={team} waypoints={steps} travelled={sailed:F0} position={r.pos}");
            Check(steps>seaTrack[team].Length&&sailed>620&&maxZ<(team==0?-270:-48),"patrol loop "+team+" turns="+steps+" sailed="+sailed+" closest="+maxZ+" position="+r.pos);
        }
        var boat=fleet.Find(m=>m.team==side&&m.Boat&&m.reserved);
        boat.pos=V(19,WaterY,105);
        boat.turnSpeed=boat.speed=boat.slip=boat.yaw=0;
        boat.go.SetActive(true);Physics.SyncTransforms();
        for(int i=0;i<120;i++){
            VehicleStep(boat,.87f,0,0,false,false,1f/30);
            if(i%4==0)yield return null;
            if(i==78){
                Observe(boat.pos+V(-2.2f,3.8f,-11),boat.pos+V(0,2,6),59);
                yield return Snap("WakeChannel",false);
            }
        }
        Check(boat.pos.z>174,"passed below intact deck "+boat.pos);
        Vector3 p=V(19,WaterY-.86f,141);
        PutPlayer(p,p+Vector3.forward);yaw=0;pitch=0;testJump=true;testMove=XZ(0,1);
        int paddles=swimVoices;
        yield return new WaitForSeconds(6.6f);testMove=default;testJump=false;
        Check(player.Pos.z>163&&player.Pos.y<WaterY+.16f&&player.swimming,"swam below intact deck "+player.Pos);
        Check(swimVoices>paddles,"moving at the surface makes strokes");
        yield return new WaitForSeconds(.45f);paddles=swimVoices;
        yield return new WaitForSeconds(.8f);
        Check(swimVoices==paddles,"idle surface swimmer makes no repetitive cue");
        var depth=V(104,WaterY-.86f,6);
        PutPlayer(depth,depth+Vector3.forward);testDown=true;
        yield return new WaitForSeconds(1.55f);
        Check(player.swimming&&player.Submerged&&Focus.y<WaterY-1.49f&&player.kit==1&&player.breath<1,"dive and sling primary");
        int before=shots;SelectKit(player,0);
        CastPulse(player,LookDirection);
        Check(shots==before,"primary cannot fire underwater");
        testFire=true;yield return new WaitForSeconds(.55f);testFire=false;
        Check(shots>before&&player.kit==1,"underwater sidearm is usable");
        SelectKit(player,4);Swipe(player);
        Check(knifeEnd>Time.time,"underwater knife is usable");
        // Exhaustion surfaces the diver even if they continue holding dive.
        player.breath=.001f;yield return new WaitForSeconds(1.59f);
        Check(!player.Submerged&&player.surfaceGasp&&player.breath>0,"out of breath triggers ascent");
        testDown=false;testJump=true;yield return new WaitForSeconds(.55f);testJump=false;
        Check(!player.Submerged,"space brings the diver to the surface");
    }
}
