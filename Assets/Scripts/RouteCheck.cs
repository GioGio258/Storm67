using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    IEnumerator WalkTo(Vector3 dest,float allowance=4.2f){
        float timeout=Time.time+allowance;
        autoView=false;pitch=2;
        while(Flat(dest-player.Pos).sqrMagnitude>.184f*.184f&&Time.time<timeout){
            testMove=Flat(dest-player.Pos).normalized;
            yaw=Heading(testMove);
            yield return null;
        }
        testMove=default;yield return new WaitForSeconds(.246f);
        Debug.Log($"S67_WALK {player.Pos:F2} goal={dest:F2} delta={Flat(dest-player.Pos).magnitude:F2}");
    }
    IEnumerator AirCrewCheck(){
        EnterRound();deployCar=0;selected=1;Deploy();
        var car=Seat;
        Check(car!=null&&car.driver==player&&car.crew[1]!=null&&car.crew[2]!=null&&passengers==2,"assigned two squad seats");
        if(car==null)yield break;
        yield return new WaitForSeconds(.51f);
        SwitchSeat();var start=car.pos;
        Check(Seat==car&&!player.Driver&&car.driver!=null,"squad driver took over");
        int goal=Assault?FirstActive+1:2;
        MarkSite(goal);yield return new WaitForSeconds(1.71f);
        Check(Distance(start,car.pos)>2.94f&&car.driver.goal==goal,"squad driver follows marked site "+goal+" displacement="+Distance(start,car.pos));
        yield return Snap("Crew");
        SwitchSeat();SwitchSeat();
        Check(player.Driver&&Seat==car,"take back controls");
        Pause();Recall();
        Check(player.ride==null&&car.driver!=null&&page==Page.Deploy,"vehicle stays with party after recall");
        yield return new WaitForSeconds(3.21f);ChooseLift();selected=3;yield return Snap("FlightPlan");
        Check(flightDrop&&deployCar<0,"select aerial deploy");Deploy();
        Check(player.glide&&Focus.y>39&&airJumps>0&&player.role==3,"glider above zone");
        Check(GroundZone(side,Focus)&&!Physics.CheckCapsule(Focus+Up(.41f),Focus+Up(1.49f),.39f,Scenery),"clear drop inside live zone");
        // Follow the actual initial W direction, including angled street departures.
        player.invulnerable=Time.time+12; // isolate flight controls from crossfire
        testMove=Flat(player.v).normalized;
        yield return new WaitForSeconds(1.1f);yield return Snap("Glider");
        float y0=Focus.y;testJump=true;
        yield return new WaitForSeconds(.93f);Check(y0>Focus.y+8,"dive control");
        testJump=false;testMove=default;
        for(int i=0;i<320&&player.glide&&player.Live;i++)yield return null;
        bool landed=TraceGround(Focus,out var deck,.42f,.48f);
        Debug.Log($"S67_TOUCHDOWN pos={Focus} active={player.Live} glide={player.glide} ground={player.cc.isGrounded} deck={(landed?deck.collider.name:"none")} clearance={Focus.y-Height(Focus):F2}");
        Check(player.Live&&!player.glide&&Focus.y<20&&landed,"touchdown at "+Focus);
        if(player.Live){Pause();Recall();}
        ChooseLift();Check(!flightDrop&&Time.time<nextAirlift,"lift cooldown holds");
    }
    IEnumerator WeatherCheck(){
        mode=Battle.Breach;side=0;climate=0;
        QuietTest();string area=SectorKey;
        if(arena==0)Observe(V(-34,19,123),V(23,5,157),62);
        else Observe(V(61,14,86),V(125,13,47),63);
        for(int i=1;i<=3;i++){
            climate=i;ApplyClimate();
            yield return new WaitForSeconds(1.47f);
            yield return Snap(area+new[]{"","Sunset","Rain","Night"}[i],false);
            if(i==2)Check(rain>.9f&&seaMist>.51f&&wetness>.83f,"rain and reduced visibility");
            if(i==3)Check(night>.8f&&lightsOn>.8f&&rain<.08f,"night lighting");
        }
        climate=0;ApplyClimate();
        for(int k=0;k<SiteCount;k++){
            var s=sites[k];Vector3 p=s.pos+XZ(1.927f,1.614f)+Up(.279f);
            Teleport(player,p);MarkSite(k);
            if(k==4){
                Observe(mast.origin+V(-28,12,-32),mast.origin+Up(15),61);
                float beforeRain=rain,watch=Time.time+15f;
                while(Abs(rain-beforeRain)<.074f&&Time.time<watch)yield return null;
                Check(!mast.ruin&&mast.floors==mast.baseline.Length&&mast.permanent,"continuous rain leaves the radar intact");
                yield return new WaitForSeconds(.71f);yield return Snap(area+"Storm",false);
            }
            float stop=Time.time+21;
            while(winner<0&&s.owner!=0&&Time.time<stop)yield return null;
            Check(s.closed==(k%2==1)&&s.owner==0,"capture stage "+stage+" "+Letter(k));
        }
        Check(winner==0&&stage==SectorTotal&&page==Page.Results,"all sectors advance to attacking victory");
        Check(RankCount(honors)>=2&&victories==1&&battles==1,"victory honors");
        yield return Snap(area+"Won");
        if(winner<0)yield break;
    }
    IEnumerator WalkThrough(){
        QuietTest();
        string region=SectorKey;
        var station=blocks.Find(h=>h.floors==3&&h.width>10);
        Vector3 o=station.origin;
        float axis=station.width*.5f-2.27f;
        yield return Dress(0,o+V(0,.228f,-7.41f),o+Up(1.3f));
        yield return WalkTo(o+XZ(0,-4.812f));
        Check(player.Pos.z>o.z-5.3f,"doorway clearance");
        yield return WalkTo(o+XZ(axis,-4.812f));
        Face(o+V(axis,3.8f,1));yield return Snap(region+"Stair");
        for(int i=1;i<=3;i++){
            yield return WalkTo(o+XZ(axis,4.783f),3.7f);
            Check(player.Pos.y>o.y+4*i-.172f&&player.Pos.y<o.y+4*i+.297f,"walk to storey "+i+" at "+player.Pos);
            if(i==3)break;
            yield return WalkTo(o+XZ(axis-2.125f,4.783f),1.2f);
            yield return WalkTo(o+XZ(axis-2.125f,-4.8f),2.52f);
            yield return WalkTo(o+XZ(axis,-4.8f),1.2f);
        }
        Face(SiteAt(2)+Up(5.5f));yield return Snap(region+"Roof");
        Observe(o+V(.34f,1.828f,-4.713f),o+V(-.781f,1.64f,.068f),76);
        yield return Snap(region+"Inside",false);
        Observe(V(47,7,157),V(-27,6,156),66);yield return Snap(region+"Street",false);
        Observe(V(-98,5,87),V(-64,4,149),65);yield return Snap(region+"Water",false);
        Observe(V(81,22,-127),V(222,14,-98),68);yield return Snap(region+"Sky",false);
        if(arena==1){
            Observe(V(-49,11,-4),V(2,5,0),67);yield return Snap("Industrial",false);
            Observe(V(8,4,4),V(5,9,23),66);yield return Snap("Plant",false);
        }
        Observe(V(163,134,-149),V(-16,1,7),61);yield return Snap(region+"Shore",false);
        Observe(V(65,13,51),V(13,17,85),55);yield return Snap(region+"Far",false);
        autoView=false;
    }
}
