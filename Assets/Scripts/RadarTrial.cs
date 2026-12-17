using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    IEnumerator RadarTrial(){
        QuietTest();
        var r=fleet.Find(m=>m.Rotor&&m.homeTeam==0&&!m.reserved);
        var pilot=actors.Find(u=>u!=player&&u.team==0);
        LocateTestRig(r,r.pad,r.homeYaw);Spawn(pilot,r.pad);
        Check(Board(pilot,r),"attacking pilot ready");
        Vector3 hub=mast.origin;
        float crown=hub.y+(arena==0?30.84f:31.7f);
        int flights=0,stalls=0;
        Vector3 shot=default;float bearing=0;
        foreach(int hz in new[]{15,32,60,120}){
            float dt=1f/hz;
            for(int trip=0;trip<11;trip++){
                var start=trip==0?r.pad:trip==1?rotorBase[0]:trip==2?hub+Up(crown-hub.y+.4f):
                    hub+Y((trip-3)*45)*XZ(0,trip%2==0?43:23)+Up(trip%2==0?21:18);
                var axis=(trip==2?Vector3.forward:Flat(hub-start).normalized);
                var goal=hub+axis*102;
                LocateTestRig(r,start,trip==0?r.homeYaw:Heading(axis),trip<3?0:17.5f);
                r.shunt=r.freeLift=0;
                float below=1e4f,idle=0,longest=0;
                bool passed=false;
                int budget=CeilToInt((10+Distance(hub,start)/12)*hz);
                for(int step=0;step<budget;step++){
                    float gas=0,turn=0,rise=0;bool stop=false;
                    RotorPilot(r,goal,trip*.61f+step*dt*.129f,ref gas,ref turn,ref rise,ref stop);
                    VehicleStep(r,gas,turn,rise,stop,false,dt);
                    if(r.Speed<.49f)idle+=dt;else idle=0;
                    longest=Max(longest,idle);
                    if(Distance(hub,r.pos)<12&&trip!=2)below=Min(below,r.pos.y-crown);
                    if(trip==0&&hz==32&&Distance(hub,r.pos)<6&&shot==default){shot=r.pos;bearing=r.yaw;}
                    if(Vector3.Dot(r.pos-hub,axis)>25){passed=true;break;}
                }
                if(!passed||longest>1)stalls++;
                Check(passed&&longest<1&&!r.blocked&&below>1.25f,
                    $"departure {hz}Hz run={trip} at={r.pos} clearance={below:F1} stopped={longest:F2}");
                flights++;
            }
        }
        Debug.Log($"S67_RADAR {SectorKey} takeoff={r.pad} hub={hub} flights={flights} stalls={stalls}");
        if(shot!=default){
            LocateTestRig(r,shot,bearing);
            OpenDeploy();Observe(shot+V(-18,6,16),Vector3.Lerp(shot,hub,.14f),54);
            yield return Snap(SectorKey+"Overflight",false);
        }
    }
}
