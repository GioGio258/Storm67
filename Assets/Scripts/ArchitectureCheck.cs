using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;
using static BuildingGeometry67;

public partial class Frontline
{
    IEnumerator WalkPiece(Vector3 target,string step,float time=2.25f){
        float stop=Time.time+time;
        while(Time.time<stop&&player.Live&&Distance(player.Pos,target)>.22f){
            var d=Flat(target-player.Pos);
            testMove=Vector3.ClampMagnitude(d*2.8f,1);
            yield return null;
        }
        testMove=default;
        Check(player.Live&&Distance(player.Pos,target)<.3f,step+" at "+player.Pos);
    }
    IEnumerator TryRoomWalk(Shell room,bool after){
        var p=room.origin;
        var door=p+V(0,.08f,-room.depth*.5f-.61f);
        PutPlayer(door,p);autoView=false;
        yield return new WaitForSeconds(.15f);
        string phase=after?" after":" before";
        yield return WalkPiece(p+XZ(0,StairBottom-.54f),room.label+phase+" enters from survey door");
        yield return WalkPiece(p+XZ(StairX,StairBottom-.54f),room.label+phase+" reaches bottom step");
        yield return WalkPiece(p+V(StairX,Storey,StairHead+.69f),room.label+phase+" climbs treads",4.1f);
        Check(Abs(player.Pos.y-p.y-Storey)<.24f,room.label+phase+" is standing on the upper floor, not below it");
        yield return WalkPiece(p+V(-.36f,Storey,StairHead+.69f),room.label+phase+" crosses upper landing");
    }
    IEnumerator PlayArchitecture(){
        QuietTest();
        int configured=0;
        for(int i=0;i<SiteCount;i++){
            var site=watchposts[i];
            if(site==null||site.ruin)continue;
            configured++;
            Check(site.pieces.Exists(part=>part.matter==Matter.Glass)&&site.pieces.Exists(part=>part.role==Role.Fixture),
                "new objective building includes glazing and furnishings "+Letter(i));
        }
        Debug.Log($"S67_SITE_HOUSES {SectorKey} {ModeName} houses={configured} doors={siteDoors.Count}");
        Check(siteDoors.Count>0,"map has active objective doors without changing imported footprints");
        var door=siteDoors.Find(d=>d.house!=null&&d.panel&&d.solid.enabled);
        if(door!=null){
            var initial=door.panel.position;
            door.closing=true;
            for(int i=0;i<30;i++)SiteDoorFrame(1f/32);
            Check(door.panel.position==door.shut&&door.solid.enabled&&door.solid.transform==door.panel,
                "closed leaf and collision move as one");
            door.closing=false;
            for(int i=0;i<30;i++)SiteDoorFrame(1f/32);
            Check(door.panel.position==initial&&door.panel.position!=door.shut,"door reopens with clear center passage");
        }
        if(arena==0){
            Check(wakeRooms.Count==5,"original Wake B has west workshop and four hangar rooms");
            bool hangar=false;
            for(int i=0;i<SiteCount;i++)if(Distance(SiteAt(i),XZ(228,-46))<2.1f)hangar=true;
            Check(hangar,"Wake flags still pass through the original hangar district");
            foreach(var room in wakeRooms)yield return TryRoomWalk(room,false);
            if(wakeRooms.Count>0){
                var room=wakeRooms[0];var at=room.origin;
                var scene=at+V(-.6f,1.58f,4.05f);
                Observe(scene,at+V(.45f,1.83f,-.84f),58);yield return Snap("WakeHangarBefore",false);
                // Use ordinary environmental impacts. Damage is not faked
                // by disabling a collider or changing a test-only field.
                int core=room.pieces.FindAll(p=>p.role==Role.Core).Count;
                var slab=room.pieces.Find(p=>p.role==Role.Core&&p.p.y>Storey*1.91f&&p.s.y>.2f);
                foreach(var h in wakeRooms){
                    var p=h.origin;
                    for(int n=0;n<2;n++){
                        Displace(p+Up(1.55f+n*Storey),5.18f,6.91f,false);
                        yield return null;
                    }
                    for(int n=0;n<2;n++)for(int x=-1;x<=1;x+=2)for(int z=-1;z<=1;z+=2){
                        Displace(p+V(x*h.width*.39f,1.57f+n*Storey,z*h.depth*.42f),4.36f,6.91f,false);
                        yield return null;
                    }
                }
                CommitSectors(true);Physics.SyncTransforms();
                foreach(var h in wakeRooms)
                    Check(!h.ruin&&h.floors==2&&h.pieces.TrueForAll(p=>p.role==Role.Core),
                        h.label+" loses door/window/fixtures/edge panels without frame collapse");
                Check(room.pieces.Count==core&&room.pieces.Contains(slab),"retained frame and main slab are untouched");
                bool cover=Physics.Raycast(at+V(0,1.49f,room.depth*.39f),Vector3.left,out var wall,
                    room.width*.61f,Scenery,QueryTriggerInteraction.Ignore)&&wall.collider.gameObject==room.go;
                bool sideOpen=!Physics.Raycast(at+V(room.width*.5f-.63f,1.46f,0),Vector3.right,1.05f,Scenery,QueryTriggerInteraction.Ignore);
                bool roofHole=!Physics.Raycast(at+V(room.width*.5f-.59f,2*Storey+.66f,room.depth*.5f-.56f),
                    Vector3.down,out var hole,.854f,Scenery,QueryTriggerInteraction.Ignore)||hole.collider.gameObject!=room.go;
                Check(cover&&sideOpen&&roofHole,"after damage, a lower bay and a roof corner open while an adjacent wall still covers");
                Observe(at+V(-.6f,1.58f,4.05f),at+V(.45f,1.83f,-.84f),58);
                yield return Snap("WakeHangarAfter",false);
                yield return TryRoomWalk(room,true);
            }
        }

        if(Command("-districts")){
            Check(districtRooms.Count>5&&districtRooms.Count+wakeRooms.Count==buildingSurvey.Count,
                "all admitted rooms were built, including catalog entries beyond five");
            foreach(var spec in buildingSurvey.Rooms){
                if(spec.OriginalHangar)continue;
                var h=districtRooms.Find(shell=>shell.label==spec.name);
                Check(h!=null,spec.name+" was built");
                if(h==null)continue;
                float sign=spec.Opens(-1)?-1:1;
                var p=h.origin;
                PutPlayer(p+V(0,.085f,sign*(spec.depth*.5f+.62f)),p);
                autoView=false;yield return new WaitForSeconds(.17f);
                yield return WalkPiece(p,h.label+" usable from its surveyed door");
                if(h.floors>=2){
                    yield return WalkPiece(p+XZ(0,StairBottom-.54f),h.label+" clears lower aisle");
                    yield return WalkPiece(p+XZ(StairX,StairBottom-.54f),h.label+" reaches staircase");
                    yield return WalkPiece(p+V(StairX,Storey,StairHead+.69f),h.label+" reaches upper floor",4.1f);
                    Check(Abs(player.Pos.y-p.y-Storey)<.24f,h.label+" stands on the loft");
                    yield return WalkPiece(p+V(-.36f,Storey,StairHead+.69f),h.label+" crosses upper landing");
                }
                Displace(p+Up(1.51f),4.5f,6.3f,false);
                Check(h.damaged&&!h.ruin&&h.pieces.Exists(p=>p.role==Role.Core&&p.solid),h.label+" retains physical frame");
            }
        }

        // All 67–70 observation stations use the same demolishable rule, on both maps.
        var chosen=blocks.Find(b=>b.clearable&&b.floors>=2);
        Check(blocks.FindAll(b=>b.clearable).Count==4,"four numbered stations on "+SectorKey);
        if(chosen!=null){
            int ruins=groundedRuins;
            var point=chosen.origin;int key=chosen.index;
            Observe(point+V(-12f,9.3f,-16.13f),point+Up(2),58);yield return Snap(SectorKey+"NumberedBuilding",false);
            for(int n=0;n<3&&!chosen.ruin;n++)for(int x=-1;x<=1&&!chosen.ruin;x++)for(int z=-1;z<=1&&!chosen.ruin;z++){
                Displace(point+V(x*4.88f,2.04f,z*4.6f),7.65f,9.1f,false);
                yield return null;
            }
            yield return new WaitForSeconds(1.2f);
            Physics.SyncTransforms();
            var rubble=barriers.Find(b=>b.rubble&&b.gameFrame&&b.index==key);
            Check(chosen.ruin&&(!chosen.go||!chosen.go.activeInHierarchy)&&groundedRuins==ruins+1&&rubble!=null,
                "numbered station completely replaced by grounded rubble");
            if(rubble!=null){
                int grounded=0,covers=0;
                foreach(var b in rubble.pieces)if(b.role==Role.Core&&b.solid){
                    var p=b.p+rubble.origin;
                    if(p.y-b.s.y*.5f<=Soil(p.x,p.z)+.012f)grounded++;
                    var start=p+V(0,.23f,-b.s.z*.65f);
                    if(Physics.Raycast(start,Vector3.forward,out var hit,b.s.z*1.32f,Scenery,QueryTriggerInteraction.Ignore)&&
                        hit.collider.gameObject==rubble.go)covers++;
                }
                Check(grounded>=3&&covers>=2,"settled stones touch their ground and block a low line of sight");
            }
            Observe(point+V(-9.8f,6.75f,-11.3f),point+Up(.7f),54);yield return Snap(SectorKey+"SolidRubble",false);
        }

        var bridge=bridges[1];
        var fence=bridge.rails[bridge.rails.Count*3/4];
        var direction=arena==0?Vector3.forward:Vector3.right;
        var launch=fence.p-direction*5.06f;launch.y=bridge.origin.y+.18f;
        var deck=bridge.origin+Up(.14f);
        Check(fence.collider&&fence.collider.enabled&&TraceGround(deck,out _,1.14f,.82f),"bridge rails and deck start solid");
        int prior=railsCrushed;
        PlaceFilmVehicle(1,launch,Heading(direction));var tank=Seat;
        if(tank!=null){
            // Trace the bay to a short distance from the start of the
            // actual hull cast, rather than rely on high momentum.
            float half=(arena==0?fence.size.z:fence.size.x)*.5f;
            tank.pos=fence.p-direction*(tank.length*.428f+half+.03f);
            tank.pos.y=launch.y;tank.speed=0;
            tank.go.transform.position=tank.pos;Physics.SyncTransforms();
            float stop=Time.time+.9f;
            testGas=.006f;
            while(railsCrushed==prior&&Time.time<stop)yield return null;
            testGas=0;testBrake=true;
            Physics.SyncTransforms();
            Check(railsCrushed>prior&&(!fence.collider||!fence.collider.enabled),
                "crawling ground hull removes the hit rail and its collider");
            Check(!bridge.ruin&&bridge.floors==1&&!bridge.damaged&&TraceGround(deck,out var floor,.7f,.79f)&&
                floor.collider.gameObject==bridge.go,"crushing does not damage the deck");
            Check(bridge.rails.Exists(r=>r.collider&&r.collider.enabled),"unhit rails are not deleted");
            Observe(bridge.origin+V(-9.4f,7.16f,-9.4f),bridge.origin+Up(.2f),54);
            yield return Snap(SectorKey+"CrushedRail",false);
            testBrake=false;ReleaseOnSet();
        }else Check(false,"reserve ground vehicle is available to ram the rails");
        Debug.Log($"S67_ARCHITECTURE map={SectorKey} rooms={wakeRooms.Count} groundedRubble={groundedRuins} railsCrushed={railsCrushed}");
    }
}
