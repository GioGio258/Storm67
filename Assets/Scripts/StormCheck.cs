using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Exercise the same delayed storm effects and physics as a human round.
    // These are independent of the close-ups in the tour.
    IEnumerator StormCheck(){
        QuietTest();
        int contacts=orbHits,falls=0;
        var name=SectorKey;
        for(int k=0;k<SiteCount;k++){
            var h=watchposts[k];
            if(RemoveWakePost(k)){Check(h.ruin&&h.floors==0,"Wake C has no live building");continue;}
            ZoneView(k,out var look,out var offset);
            Observe(look+offset,look,61);
            int before=orbHits;
            var high=Flat(h.origin)+Up(Height(h.origin)+59);
            bool canopy=Physics.SphereCast(high,.171f,Vector3.down,out var roofHit,72,Scenery,QueryTriggerInteraction.Ignore)&&
                (roofHit.point.y>h.bounds.max.y+5.23f||AcrossDeck(roofHit.point,h.bounds.center));
            Debug.Log($"S67_SKY {Letter(k)} overhead={canopy} first={roofHit.point} post={h.origin} top={h.bounds.max.y}");
            StartCoroutine(EchoStorm(h.origin,player));
            yield return new WaitForSeconds(3.59f);
            Check(orbHits>=before+5,"storm reached the map at "+Letter(k));
            if(canopy){
                Check(!h.damaged&&!h.ruin,"intact roof shields lower post "+Letter(k));
                // Damage delivered on the same level still needs to affect the structure.
                Wave(player,h.origin+Up(1.47f),6.32f,166,7.16f,true,amber);
                Check(h.damaged||h.ruin,"same level event damages sheltered post "+Letter(k));
            }else Check(h.damaged||h.ruin,"storm altered open post "+Letter(k));
            StartCoroutine(EchoStorm(SiteAt(k),player));
            yield return new WaitForSeconds(4.53f);
            CommitSectors(true);Physics.SyncTransforms();
            Check(orbHits>=before+10,"second event reached the map at "+Letter(k));
            if(h.ruin)falls++;
            int free=0;
            for(int j=0;j<20;j++){
                var spot=Landing(SiteAt(k),side,2.1f,9.82f);
                if(Land(spot)&&SafeSpot(spot,out _,.336f,false)&&Distance(spot,SiteAt(k))<sites[k].radius)free++;
            }
            Check(free>=19,"safe after two storm events "+Letter(k)+" n="+free);
            Debug.Log($"S67_ZONE {Letter(k)} remaining={h.floors} liveWalls={shelters.FindAll(s=>s.site==k&&s.body.enabled).Count} safe={free}");
            if(k==2)yield return Snap(name+"AfterStorm",false);
        }
        Check(falls==0,"all posts retain their frames");
        Check(shelters.Exists(s=>!s.Standing),"storm can remove objective cover");
        var span=bridges[1];var aim=span.origin+Up(.112f);
        Observe(aim+(arena==0?V(6,10,-22):V(-18,10,5)),aim,54);
        int start=orbHits;
        StartCoroutine(EchoStorm(aim,player));
        yield return new WaitForSeconds(5.166f);
        CommitSectors(true);Physics.SyncTransforms();
        yield return Snap(name+"BridgeEvent",false);
        Check(orbHits>=start+5&&(arena==0?!span.damaged&&TraceGround(aim,out _,1,1):span.ruin),"storm respects bridge protection");
        if(arena==0){
            Check(wheels[2][Nearest(HQ(0),true)]<INF&&wheels[2][Nearest(HQ(1),true)]<INF,"both motor routes to C survive the main gap");
        }else{
            PlaceFilmVehicle(0,AtGround(139,86,.118f),90);
            testGas=1;testRun=true;pitch=4;yaw=90;
            yield return new WaitForSeconds(3.82f);
            testGas=0;testRun=false;
            Check(Seat!=null&&Seat.pos.x>192&&Seat.pos.y<3,"car passes underneath a broken walkway at "+Focus);
        }
        Debug.Log($"S67_STRESS {SectorKey} hits={orbHits-contacts} fallenPosts={falls} walls={shelters.Count} damage={drilled}");
    }
}
