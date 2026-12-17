using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Exercise the real path field at both entry lanes. A straight-line
    // distance alone misses a blocked ramp and the detour around the block.
    IEnumerator CheckCityApproach(int drain){
        Teleport(player,HQ(side));
        for(int k=1;k<=3;k++){
            float[] walk=new float[2];
            for(int t=0;t<2;t++){
                var p=Entry(k,t);int start=Cell(p);
                bool route=footCost[start]>0&&feet[k][start]<INF&&!InFlag(sites[k],p);
                for(int n=0;route&&n<60&&!InFlag(sites[k],p);n++){
                    var to=NextTile(p,k,false,0);
                    if((p-to).sqrMagnitude<.01f){route=false;break;}
                    walk[t]+=Vector3.Distance(p,to);p=to;
                }
                Check(route&&InFlag(sites[k],p)&&walk[t]>23&&walk[t]<70,"connected approach "+Letter(k)+" team "+t+" distance "+walk[t]);
            }
            Check(Abs(walk[0]-walk[1])<10,"similar route lengths "+Letter(k));
            Debug.Log($"S67_CITY_ROUTE {Letter(k)} meters={walk[0]:F2}/{walk[1]:F2}");
        }
        var times=new float[2];
        for(int t=0;t<2;t++){
            var unit=actors.Find(a=>a!=player&&a.team==t&&slot(a)==1);
            var entry=Entry(drain,t);
            if(!SafeSpot(entry,out var spawnAt)){Check(false,"blocked entrance for team "+t);yield break;}
            Spawn(unit,spawnAt);unit.goal=drain;unit.gadgetAt=1e6f;Physics.SyncTransforms();
            float start=Time.time;
            while(Time.time-start<14&&!CountsAt(sites[drain],unit)){
                BotMarch(unit,Time.deltaTime);yield return null;
            }
            times[t]=Time.time-start;
            Check(CountsAt(sites[drain],unit)&&unit.Pos.y< -1.05f,"descend from street "+t+" in "+times[t]+" at "+unit.Pos);
            Retire(unit);
        }
        Check(Abs(times[0]-times[1])<3.0f,"both entrances reach C on the same wave");
        Debug.Log($"S67_CITY_WALK elapsed={times[0]:F2}/{times[1]:F2} step={Time.captureDeltaTime:F5}");
    }

    IEnumerator DrainTrial(){
        Time.captureDeltaTime=1f/(Command("-coarsetick")?21:Command("-fasttick")?60:32);
        QuietTest();int k=System.Array.FindIndex(layout.points,g=>g.alt< -3);
        Check(k>=0,"drain objective exists");if(k<0)yield break;
        var site=sites[k];var p=site.pos;
        bool lower=TraceGround(p,out var low,.519f,1);
        bool upper=TraceGround(Flat(p)+Up(.19f),out var high,.47f,1);
        Check(upper&&lower&&high.point.y-low.point.y>4.18f&&AcrossDeck(low.point+Up(1),high.point+Up(1)),"distinct floor collision");
        Check(InFootprint(site,high.point)&&InFlag(site,low.point)&&!InFlag(site,high.point),"street over the objective cannot capture the tunnel");
        yield return new WaitForSeconds(.725f);
        ZoneView(k,out var look,out var offset);
        Observe(look+offset,look,58);yield return Snap("Underpass",false);
        for(int s=-1;s<=1;s+=2){
            var route=laneHeading*XZ(s,0);
            var begin=arcade-route*35;
            begin.y=Height(begin)+.11f;
            PlaceFilmVehicle(s==1?0:1,begin,Heading(route));
            var r=Seat;yaw=Heading(route);pitch=5;
            if(r==null){foreach(var unit in fleet)if(unit.team==side)Debug.Log($"S67_SEAT {unit.type} {unit.pos} {unit.Speed} ready={!unit.blocked&&unit.Empty&&!unit.automatic}");
                Check(false,"test seat");yield break;}
            float lowest=r.pos.y;int counts=0;float timer=Time.time+5.86f;
            testGas=1;testRun=true;bool photo=false;
            while(Time.time<timer&&Vector3.Dot(r.pos-arcade,route)<35){
                if(UpperLane(r.pos)){
                    lowest=Min(lowest,r.pos.y);
                    if(CountsAt(site,player))counts++;
                    if(!photo&&Abs(Vector3.Dot(r.pos-arcade,route))<5){
                        photo=true;yield return Snap("Upper"+s);
                    }
                }
                yield return null;
            }
            Check(Vector3.Dot(r.pos-arcade,route)>33&&lowest>-.637f&&counts==0,"upper through-traffic "+s+" "+r.pos+" min="+lowest+" captures="+counts);
            testGas=0;testRun=false;Leave(player,true);r.blocked=true;r.go.SetActive(false);r.respawn=1e6f;
        }
        var ally=actors.Find(a=>a!=player&&a.team==side);
        foreach(int sign in new[]{1,-1}){
            Spawn(ally,arcade+laneHeading*V(2*sign,.126f,4*sign));ally.goal=k;
            float deadline=Time.time+10,lowest=ally.Pos.y,logAt=Time.time;
            int landed=0;
            while(Time.time<deadline&&(ally.cable!=null||!InFlag(site,ally.Pos)||ally.Pos.y> -3.72f)){
                BotMarch(ally,Time.deltaTime);lowest=Min(lowest,ally.Pos.y);
                if(Command("-verbose")&&Time.time>=logAt){
                    logAt+=.25f;Debug.Log($"S67_DESCENT {ally.Pos} goal={ally.goal} next={NextTile(ally.Pos,k,false,0)} vy={ally.vy:F1}");
                }
                if(ally.Pos.y< -3.72f)landed++;
                yield return null;
            }
            Check(landed>0&&InFlag(site,ally.Pos)&&lowest< -3.72f,"foot route off upper deck "+sign+" last="+ally.Pos+" low="+lowest);
            ally.hp=0;ally.go.SetActive(false);
        }
        Check(botJourneys>=2,"AI takes both service lines "+botJourneys);
        if(!Assault)yield return CheckCityApproach(k);
        foreach(int sign in new[]{1,-1}){
            var launch=AtGround(33,sign==1?35:88,.188f);
            var forward=XZ(0,sign);yield return Dress(0,launch,p+Up(1));
            testMove=forward;testRun=true;
            float deadline=Time.time+7;bool seen=false;
            while(Time.time<deadline&&Abs(Focus.z-p.z)>1.4f){
                if(Focus.y< -3.49f&&InFlag(site,Focus))seen=true;
                yield return null;
            }
            testMove=default;testRun=false;
            Check(seen&&InFlag(site,Focus)&&Focus.y< -3.47f,"lower entry "+sign+" "+Focus);
            Face(p+V(-6.48f,1.67f,-4));yield return Snap("Lower"+sign);
        }
    }

}
