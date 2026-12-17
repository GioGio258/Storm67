using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    void QuietTest(){
        freezeAI=true;EnterRound(true);
        foreach(var u in actors)if(u!=player){
            if(u.ride!=null)Leave(u,true);
            u.hp=0;u.down=false;u.go.SetActive(false);u.respawnAt=1e6f;
        }
        foreach(var r in fleet)if(r.automatic){r.go.SetActive(false);r.blocked=true;r.respawn=1e6f;}
        Physics.SyncTransforms();
    }
    void Face(Vector3 point){
        var dir=(point-player.Eye).normalized;
        yaw=Heading(dir);pitch=-Asin(Clamp(dir.y,-1,1))*Rad2Deg;
        player.yaw=yaw;player.pitch=pitch;player.go.transform.rotation=Y(yaw);
        autoView=false;
    }
    IEnumerator Dress(int role,Vector3 position,Vector3 aim){
        selected=role;PutPlayer(position,aim);player.invulnerable=0;Face(aim);testFire=false;
        testMove=default;testAim=false;testJump=false;testRun=false;
        yield return new WaitForSeconds(.414f);
    }
    IEnumerator VehiclesCheck(){
        QuietTest();
        Unit enemy=actors.Find(a=>a.team!=side);
        Unit ally=actors.Find(a=>a!=player&&a.team==side);
        for(int i=0;i<vehicles.Length;i++){
            OpenDeploy();deployCar=i;selected=2;Deploy();var r=Seat;
            Check(r!=null&&r.type==i&&r.driver==player,"deploy vehicle "+i);
            if(r==null)continue;
            yield return new WaitForSeconds(.329f);
            var p=Focus;testGas=1;testJump=r.Air;testRun=true;
            yield return new WaitForSeconds(1.411f);testRun=false;
            Check(Distance(p,Focus)>5.11f,"move "+i+" from="+p+" to="+Focus);
            if(i==2){
                float oldYaw=yaw;testTurn=.5f;yield return new WaitForSeconds(.38f);testTurn=0;
                yield return new WaitForSeconds(.51f);
                Check(Abs(DeltaAngle(r.yaw,yaw))<.42f&&Abs(DeltaAngle(oldYaw,yaw))>7,"flight view tracks turn");
            }
            yield return Snap("Drive"+i);
            testGas=testTurn=0;testJump=false;testBrake=true;
            testFire=true;yield return new WaitForSeconds(.816f);testFire=false;
            Check(r.Wing?wingFired>=15&&r.heat>0:r.shotAt>0&&r.shells<r.maxShells,"mounted main "+i+" shells="+r.shells);
            cockpit=true;yield return Snap("Pilot"+i);cockpit=false;
            if(r.Air)Check(Focus.y>9,"altitude "+Focus.y);
            int cuts=panelChanges;
            var where=r.go.transform.TransformPoint(Up(r.Air?1.16f:r.Boat?.571f:.913f));
            Dent(r,enemy,88,where,true);
            Check(r.hp<r.max&&panelChanges>cuts,"vehicle "+i+" local cuts");
            Check(r.worn!=null,"panel loss visible "+i);
            if(i==0){
                Spawn(ally,Focus+XZ(4,0));Board(ally,r);
                SwitchSeat();Check(Seat==r&&!player.Driver&&r.driver==ally,"crew exchange");
                SwitchSeat();Check(player.seat==2&&r.driver==ally,"third transport seat");
                SwitchSeat();Check(r.driver==player,"retake driver seat");
                Leave(ally,true);ally.go.SetActive(false);ally.hp=0;
            }
            testBrake=false;
            Check(Leave(player,true)&&Seat==null,"dismount "+i);
            if(r.Air)Check(player.glide,"canopy deployed");
            yield return new WaitForSeconds(.263f);
            var near=r.pos;
            Dent(r,enemy,2000,r.pos,true);Check(r.blocked&&r.hp<=0,"out of action "+i);
            yield return new WaitForSeconds(.327f);
            Observe(near+V(7,4,-9),near+Up(1.25f),51);
            yield return Snap("VehicleBreak"+i,false);autoView=false;
        }
        yield return Dress(0,SiteAt(0)+Up(.22f),SiteAt(2));
        yield return new WaitForSeconds(28.034f);
        int ready=0;
        foreach(var r in fleet)if(r.reserved&&r.team==side&&!r.blocked&&r.hp==r.max)ready++;
        Check(ready==vehicles.Length,"depot replenished "+ready);
    }
    IEnumerator DestructionCheck(){
        int stepRate=Command("-fasttick")?60:Command("-coarsetick")?21:32;
        Time.captureDeltaTime=1f/stepRate;
        QuietTest();
        var bridge=bridges[1];
        var p=bridge.origin+Up(.31f);int stamp=changes;
        Observe(p+V(-7,6,6),p);
        Check(TraceGround(p,out var ground,1,1),"standing deck");
        yield return Snap("Span",false);
        var hit=Displace(p,7.199f,9.12f,true);
        yield return new WaitForSeconds(.656f);yield return Snap("Shear",false);
        yield return new WaitForSeconds(3.13f);
        Check(TraceGround(p,out var retained,1,1)&&bridge.permanent&&!bridge.damaged&&
            Abs(ground.point.y-retained.point.y)<.01f,"Wake deck resists severe impact");
        Check(carCost[Cell(p)]>0&&CrossingAvailable(0),"bridge navigation remains open");
        Check(wheels[2][Nearest(HQ(0),true)]<INF,"alternate route available");
        int drops=splashed;
        yield return Dress(0,V(20,WaterY+3.121f,136),V(36,WaterY,136));
        yield return new WaitForSeconds(1.3f);
        Check(player.swimming&&splashed>drops,"water entry splashes "+splashed);
        yield return Snap("Swim");
        Vector3 shelf=default;Vector3 dir=default;
        for(int j=0;j<Area&&dir==default;j++){
            if(footCost[j]!=56||Abs(spot[j].x)>260)continue;
            for(int t=0;t<4;t++){
                var d=around[t];var here=spot[j];
                if(DepthAt(here)<1.07f||!Land(here+d*2)||DepthAt(here+d*2)>.1f||
                    !SafeSpot(AtGround(here.x+2*d.x,here.z+2*d.z),out var bank)||Abs(bank.y-WaterY)>1.94f)continue;
                shelf=here-Up(.872f);dir=d;break;
            }
        }
        Check(dir!=default,"found shoreline for mantle "+shelf);
        Teleport(player,shelf);yaw=Heading(dir);pitch=6;testMove=dir;testJump=true;
        yield return new WaitForSeconds(.97f);
        Check(Land(Focus)&&!player.swimming,"climbed ashore "+Focus);
        testMove=default;testJump=false;
        yield return Dress(2,AtGround(bridge.origin.x-10,bridge.origin.z,.158f),p);
        Check(ForRepair(player)==null,"no repair prompt on a permanent span");
        for(int i=0;i<3;i++)Displace(p,7.199f,9.12f,true);
        yield return new WaitForSeconds(.65f);yield return Snap("Rebuild");
        Check(bridgeFixes==0&&carCost[Cell(p)]>0&&TraceGround(p,out _,1,1),"repeated blasts leave the drive lane open");
        yield return Snap("Reconnect");
        var below=AtGround(-58,156,-5.44f);
        Check(!SafeSpot(below,out _),"reject subsurface respawn on seabed");
        Teleport(player,below);yield return new WaitForSeconds(.25f);
        Check(Focus.y>=Height(Focus)-.15f,"resolve bank crossing above bedrock");
        Vector3 top=AtGround(-48,156);int earlier=craters;
        hit=Displace(top,.517f,1.53f,true);Check(earlier==craters&&RoadAt(top.x,top.z),"paving resists low energy");
        hit=Displace(top,3.911f,6.42f,true);
        Check(craters>earlier&&hit.cells>2500&&Height(top)<top.y-.22f,"paving gives way "+hit.cells);
        var station=blocks.Find(h=>h.floors==3&&h.width>10);
        var center=station.origin;var door=center+V(-3.42f,1.716f,station.depth*.5f-.174f);
        Vector3 inward=XZ(0,-1);
        Observe(door-inward*6+V(1.637f,.581f,0),door);
        Check(!FreeLine(door-inward,door+inward),"window before impact");
        yield return Snap("Intact",false);
        var glass=Displace(door,1.1f,1.13f,true);
        Check(FreeLine(door-inward,door+inward)&&glass.cells>0,"glass opening "+glass.cells);
        yield return new WaitForSeconds(.324f);yield return Snap("Window",false);
        var initial=collapseCount;int cracksAtStart=secondCracks;
        int delayed=staggeredDrops,contacts=debrisLandings;
        int n=station.floors,partCount=station.pieces.Count;
        var baseFrame=station.pieces.FindAll(t=>t.band==0&&Shell.Skeleton(t));
        Observe(center+V(8.7f,6.627f,arena==1?19.671f:-19.671f),center+Up(3.261f));
        // The standing ground frame is a permanent gameplay feature. Stress
        // the upper storeys separately, then verify that base supports remain.
        for(int i=0;i<6&&station.floors>1;i++){
            var side=Y(i*90)*XZ(-3,6.35f);
            Displace(center+side+Up(5.87f),6.424f,8.641f,true);
        }
        for(int i=0;i<6;i++){
            var side=Y(i*90)*XZ(-3,6.35f);
            Displace(center+side+Up(.86f),6.424f,8.641f,true);
        }
        yield return new WaitForSeconds(.498f);yield return Snap("Split",false);
        Check(!station.ruin&&station.floors==1&&collapseCount>=initial+n-1,"upper floors fall and foundation stands floors="+station.floors+" count="+collapseCount);
        Check(station.damaged&&station.pieces.Count<partCount&&baseFrame.Count>0&&baseFrame.TrueForAll(p=>station.pieces.Contains(p)),
            "retained all ground supports "+baseFrame.Count+" pieces="+station.pieces.Count+"/"+partCount);
        yield return new WaitForSeconds(4.148f);yield return Snap("Rubble",false);
        Debug.Log($"S67_CRACK ticks={stepRate} total={secondCracks-cracksAtStart} impact={impactCracks} live={falling.Count}");
        Check(staggeredDrops>delayed&&debrisLandings>contacts,"delayed progressive loss and physical contacts "+(staggeredDrops-delayed)+" / "+(debrisLandings-contacts));
        Check(secondCracks>cracksAtStart&&falling.Count==0&&!barriers.Exists(t=>t.rubble&&Distance(t.origin,center)<.1f),"shatter and settle without replacing the standing frame "+secondCracks+" live="+falling.Count);
        yield return Dress(2,AtGround(-84,156,2),AtGround(-59,156));
        int b=orbHits;Orb(player,LookDirection);
        yield return new WaitForSeconds(2.61f);Check(orbHits>b,"orb hit");
    }

}
