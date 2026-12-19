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
        if(Distance(player.Pos,target)>=.3f)
            DebugContacts67(player.Pos+Flat(target-player.Pos).normalized*.53f,step);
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
    void DebugContacts67(Vector3 p,string step){
        foreach(var c in Physics.OverlapCapsule(p+Up(.36f),p+Up(1.5f),.35f,Scenery,QueryTriggerInteraction.Ignore))
            Debug.Log($"S67_OBSTRUCTION {step} probe={p:F2} {c.name} center={c.bounds.center:F2} size={c.bounds.size:F2}");
    }
    IEnumerator SurveyPassages67(){
        QuietTest();
        // Exercise the same standing controller and step size as a soldier, in
        // both directions. An empty capsule inside a room alone is not enough.
        var probe=Node("Passage walk test",default,null,Human);
        var walker=probe.AddComponent<CharacterController>();
        var live=player.cc;
        walker.radius=live.radius;walker.height=live.height;walker.center=live.center;
        walker.stepOffset=live.stepOffset;walker.skinWidth=live.skinWidth;
        walker.slopeLimit=live.slopeLimit;walker.minMoveDistance=live.minMoveDistance;
        int traces=0;
        void Walk(Vector3 start,Vector3 end,string label){
            traces++;
            walker.enabled=false;probe.transform.position=start+Up(.073f);walker.enabled=true;
            walker.Move(Up(-.2f));
            var line=Flat(end-start);
            int count=CeilToInt(line.magnitude/.139f);
            for(int i=1;i<=count;i++){
                walker.Move(line/count-Up(.089f));
                var here=probe.transform.position;
                if((Flat(here-start)-line*((float)i/count)).sqrMagnitude>.104f)break;
            }
            var at=probe.transform.position;
            if(Flat(at-end).sqrMagnitude>=.132f)DebugContacts67(at+line.normalized*.42f,label);
            Check(Flat(at-end).sqrMagnitude<.132f&&Abs(at.y-end.y)<.332f,
                "soldier "+label+" reached "+at.ToString("F2")+" target="+end.ToString("F2"));
        }
        void Both(Vector3 from,Vector3 to,string name){
            Walk(from,to,name+" +");Walk(to,from,name+" -");
        }
        int tested=0,ok=0,samples=0,sideCount=0;
        foreach(var b in roomRoutes){
            // The shared hotel and rotunda have their own floors,
            // arches and tests. Test the shared street grid outside those cuts.
            if(StripVenues){
                bool custom=false;
                for(float q=0;q<=2*b.run;q+=.4f){
                    var v=b.Start+b.Along*q;
                    if(LobbyCut(v.x,b.y+1,v.z)){custom=true;break;}
                }
                if(custom&&!b.title.StartsWith("街铺")){Debug.Log("S67_AUTHORED "+b.title);continue;}
            }
            tested++;
            Both(b.Start,b.End,b.title);
            if(b.CrossDoors){
                sideCount++;
                Both(b.SideStart,b.SideEnd,b.title+" 侧门");
            }
            int faults=0,steps=CeilToInt(b.run*2/.18f);
            for(int k=0;k<=steps;k++){
                var p=Vector3.Lerp(b.Start,b.End,(float)k/steps);
                bool ground=Physics.Raycast(p+Up(.32f),Vector3.down,out var hit,.68f,Scenery,QueryTriggerInteraction.Ignore);
                if(ground)p.y=hit.point.y;
                var blockers=Physics.OverlapCapsule(p+Up(.367f),p+Up(1.558f),.321f,Scenery,QueryTriggerInteraction.Ignore);
                if(!ground||blockers.Length!=0){
                    if(faults++==0)Debug.Log($"S67_PASSAGE_BLOCK {b.title} {p:F2} ground={ground} object={(blockers.Length>0?blockers[0].name:"floor")}");
                }
                samples++;
            }
            if(faults==0)ok++;
            Check(faults==0,"continuous standing passage "+b.title+" faults="+faults);
        }
        if(arena==0){
            Both(V(-66.5f,1.25f,184.5f),V(-66.5f,1.25f,202),"radar south");
            Both(V(-69.25f,1.25f,217.3f),V(-69.25f,1.25f,203),"radar north");
            Both(V(-48.93f,1.25f,200.25f),V(-66.5f,1.25f,200.25f),"radar east");
            Both(V(-85,1.25f,201.5f),V(-64.5f,1.25f,201.5f),"radar west annex");
            Both(V(-76,5,169.36f),V(-66,5,169.36f),"south annex");
            Both(V(-61.25f,1.25f,200.18f),V(-61.25f,5.5f,210.22f),"radar stairs");
        }
        bool camp=arena==0&&Command("-camp");
        if(camp)CampWalks67(Both);
        if(StripVenues)OlympusWalks67(Both);
        walker.enabled=false;Destroy(probe);
        Debug.Log($"S67_WALKS count={traces} pairedSideDoors={sideCount} shape={walker.height:F2} radius={walker.radius:F3}");
        Debug.Log($"S67_PASSAGES {SectorKey} {ModeName} clear={ok}/{tested} plan={roomRoutes.Length} samples={samples}");
        Check(!blocks.Exists(h=>h.label.StartsWith("观测站 ")),"no later numbered buildings");
        if(arena==0){
            Check(Land(AtGround(-85,127))&&Wet(AtGround(-90,140))&&Wet(AtGround(-85,143)),"1B islet and open channel");
            if(Assault){
                var island=layout.points[1];
                Check(!InFlag(sites[1],AtGround(-85,149)),"capturing 1B requires crossing the inlet");
                for(int k=0;k<island.spawns.Length;k+=2){
                    var p=AtGround(island.spawns[k],island.spawns[k+1]);
                    Check(Land(p)&&SafeSpot(p,out var floor)&&InFootprint(sites[1],floor),"dry 1B spawn "+k/2+" "+p);
                }
            }
            foreach(var p in new[]{V(-64.52f,34.2f,203.2f),V(-79.84f,20.4f,201.56f),V(-71.04f,18.1f,169.36f)}){
                Check(Physics.Raycast(p+Up(3),Vector3.down,out var shell,5.2f,Scenery,QueryTriggerInteraction.Ignore),
                    "solid radar crown at "+p+" hit="+shell.point);
            }
            Observe(V(-98,29,161),V(-65,12,197),65);yield return Snap("RestoreRadar",false,1280,720);
            Observe(V(-86,39,90),V(-84,0,135),62);yield return Snap("RestoreCay",false,1280,720);
            Observe(V(-67,2.92f,191.62f),V(-62,2.78f,203),76);yield return Snap("RestoreSignal",false,1280,720);
            Observe(V(-84,1,126),V(-83,.74f,121),77);yield return Snap("RestoreShed",false,1280,720);
        }
        foreach(int j in arena==0?new[]{7,16,25}:new[]{8,10,18,20,34}){
            var b=roomRoutes[j];
            Observe(b.Start+b.Along*1.03f+Up(1.61f),b.End+Up(1.56f),79);
            yield return Snap("Restore"+SectorKey+j,false,1100,620);
        }
        if(camp)yield return CampViews67();
    }
    IEnumerator PlayArchitecture(){
        QuietTest();
        Check(roomRoutes.Length==(arena==0?30:47),"surveyed rooms loaded in this mode");
        Debug.Log($"S67_SITE_HOUSES {SectorKey} {ModeName} interiors={roomRoutes.Length} doors={siteDoors.Count}");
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
            Check(districtRooms.Count+wakeRooms.Count==buildingSurvey.Count,
                "all non-overlapping district rooms are active");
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

        Check(!blocks.Exists(h=>h.label.StartsWith("观测站 ")),"no numbered stations on "+SectorKey);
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
            foreach(var q in Physics.RaycastAll(deck+Up(.7f),Vector3.down,1.49f,Scenery,QueryTriggerInteraction.Ignore))
                Debug.Log($"S67_DECK67 deck={deck:F2} {bridge.label} ruin={bridge.ruin} damaged={bridge.damaged} hit={q.collider.name} point={q.point:F3}");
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
