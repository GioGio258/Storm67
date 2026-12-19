using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // -s67-architecture -passages -camp. Exercise the current map with the
    // live standing capsule. No geometry is added for these tests.
    void CampWalks67(System.Action<Vector3,Vector3,string> both){
        Check(wakeCamp67.Count==3,"three wings at North Camp");
        int samples=0,flights=0,openings=0,partitions=0;
        foreach(var b in wakeCamp67){
            foreach(var box in b.root.GetComponentsInChildren<BoxCollider>()){
                if(box.name!="房间隔墙"&&box.name!="走廊隔墙"&&box.name!="营房门楣")continue;
                partitions++;
                Check(box.enabled&&!scenery.ContainsKey(box),"permanent "+b.name+" "+box.name);
            }
            const float sh=WakeCampBlock67.Storey;
            Vector3 P(float x,float y,float z)=>b.World(x,y,z);
            float end=b.hz+.94f;
            both(P(0,0,-end),P(0,0,end),b.name+" 通向两端的主廊");
            both(P(0,sh,1.07f-b.hz),P(0,sh,b.hz-1.07f),b.name+" 二楼长廊");
            for(int s=-1;s<=1;s+=2){
                float mid=b.Mid(s),x=s*WakeCampBlock67.StairX;
                float foot=mid+s*(WakeCampBlock67.Flight+.91f);
                float top=mid-s*(WakeCampBlock67.Flight+.91f);
                both(P(x,0,foot),P(x,sh,top),b.name+" 楼梯 "+s);flights++;
                both(P(2.36f*s,0,foot),P(x,0,foot),b.name+" 底层平台 "+s);
                both(P(2.36f*s,sh,top),P(x,sh,top),b.name+" 顶层平台 "+s);
                for(int level=0;level<2;level++){
                    float y=sh*level;
                    float first=b.bays[0],last=b.bays[b.bays.Count-1];
                    both(P(s*2.385f,y,first),P(s*2.385f,y,last),b.name+" 房间侧道 "+level+" "+s);
                    foreach(var z in b.bays){
                        float doorway=z+(level>0?s*.466f:0);
                        both(P(0,y,doorway),P(s*4.27f,y,doorway),b.name+" 房门 "+level+" "+s+" "+z);
                        openings++;
                    }
                    // Every point of the old centre slot and adjacent plaster
                    // must hit the intact panel, including just under the lid.
                    for(int k=1;k<b.bays.Count;k++){
                        if(k==b.Landing(s))continue;
                        bool sealedPanel=true;
                        float split=b.Split(k);
                        for(int i=0;i<=22;i++)for(int j=0;j<=12;j++){
                            float u=Lerp(3.25f,4.98f,i/22f);
                            float v=Lerp(.09f,level==0?3.105f:3.385f,j/12f);
                            var dir=Y(b.yaw)*Vector3.forward;
                            var p=P(s*u,y+v,split)-dir*.284f;
                            sealedPanel&=Physics.Raycast(p,dir,out var panel,.56f,1<<Detail,QueryTriggerInteraction.Ignore)
                                &&panel.collider.name=="房间隔墙"&&!scenery.ContainsKey(panel.collider);
                            samples++;
                        }
                        Check(sealedPanel,b.name+" full partition to soffit level "+level+" sign "+s);
                    }
                }
                // The old roof was 10 cm above the exterior wall. Fire
                // through that band, independent of the decorative cornice.
                bool closed=true;
                for(int j=0;j<91;j++){
                    float z=Lerp(-b.hz+.47f,b.hz-.47f,j/90f);
                    var ray=P(s*(b.hx+.35f),2*sh-.03f,z);
                    closed&=Physics.Raycast(ray,Y(b.yaw)*Vector3.left*s,out var eave,.81f,1,QueryTriggerInteraction.Ignore)
                        &&eave.transform==b.root;
                    samples++;
                }
                Check(closed,b.name+" sealed roof side "+s);
            }
            // Probe the exposed band of every tier. This also checks the
            // stepped roof collision instead of just its rendered silhouette.
            void Cap(float x,float rise){
                var p=P(x,2*sh+rise,0);
                Check(Physics.Raycast(p+Up(.187f),Vector3.down,out var cap,.26f,1,QueryTriggerInteraction.Ignore)&&
                    cap.transform==b.root&&Abs(cap.point.y-p.y)<.008f,b.name+" solid roof step "+x);
            }
            Cap(5.73f,.33f);Cap(4.52f,.735f);Cap(2.7f,1.1f);Cap(0,2.374f);
            foreach(var other in wakeCamp67){
                if(other==b)continue;
                bool clear=true;
                for(int s=-1;s<=1;s+=2)for(int k=-1;k<=1;k+=2){
                    var p=P(s*(b.hx+.63f),0,k*(b.hz+.63f));
                    clear&=!other.Inside(p.x,p.z,.63f);
                }
                Check(clear,b.name+" eaves clear of "+other.name);
            }
        }
        int pads=0;
        for(int goal=0;goal<layout.points.Length;goal++){
            var starts=layout.points[goal].spawns;
            for(int i=0;i<starts.Length;i+=2){
                var p=AtGround(starts[i],starts[i+1]);
                if(!SitePalaceAt(p.x,p.z,.63f))continue;
                pads++;
                Check(CampLanding67(goal,p),"dry connected camp spawn "+layout.points[goal].id+" "+i/2+" "+p);
            }
        }
        Check(pads>0,"tested camp spawns after planning");
        Check(partitions>=openings*3,"covered fixed doors and partitions");
        Debug.Log($"S67_CAMP_TRACES rooms={openings} staircases={flights} wallSamples={samples} pads={pads} fixed={partitions}");
    }

    IEnumerator CampFilm67(WakeCampBlock67 b){
        // Optional -campfilm output. These takes use the live character input,
        // including the capsule, movement acceleration, stair bob and arms.
        float previous=Time.captureDeltaTime;
        Time.captureDeltaTime=1f/30;
        int frame=0;
        IEnumerator Record(){
            yield return Snap("Barracks"+(frame++).ToString("0000"),false,1280,720);
        }
        for(int i=0;i<90;i++){
            float k=i/89f;
            Observe(Vector3.Lerp(V(164,64,117),V(112,29,166),k),Vector3.Lerp(V(140,0,176),V(142,2,194),k),61);
            yield return Record();
        }
        third=false;
        const float sh=WakeCampBlock67.Storey;
        Vector3 P(float x,float z,float y=0)=>b.World(x,y,z);
        float first=b.bays[0], flight=b.Mid(-1);
        yield return Dress(0,P(8.6f,first,.06f),P(0,first,1.42f));
        equipTime=Time.time-1;player.invulnerable=Time.time+40;
        IEnumerator Walk(float x,float z,float turn,float look,int n,int ease=20,float pace=.62f){
            float from=yaw,down=pitch;
            var end=P(x,z);
            for(int k=1;k<=n;k++){
                float t=SmoothStep(0,1,(float)k/ease);
                yaw=LerpAngle(from,b.yaw+turn,t);
                pitch=Lerp(down,look,t);
                testMove=Vector3.ClampMagnitude(Flat(end-player.Pos)*2.2f,pace);
                yield return Record();
            }
            testMove=default;
            Check(player.Live&&!third&&!autoView&&Distance(player.Pos,end)<.31f,"film waypoint "+frame+" "+player.Pos+" to "+end);
        }
        yield return Walk(3.75f,first,-90,6,57);
        yield return Walk(3.75f,first+.52f,0,1,43,29);
        yield return Walk(0,first,-89,4,47,23);
        yield return Walk(.045f,first,0,1,33,29);
        yield return Walk(-4.11f,first,-86,5,48,24);
        yield return Walk(-4.11f,flight-3.39f,0,-15,31,22);
        yield return Walk(-4.11f,flight+3.69f,0,-12,86,20,.53f);
        Check(Abs(player.Pos.y-b.Deck-sh)<.16f,"film reaches second storey on foot");
        yield return Walk(-2.37f,flight+3.69f,104,11,35,31);
        yield return Walk(-2.37f,first-.26f,180,6,88,19,.61f);
        yield return Walk(-2.37f,first-.26f,223,6,42,32);
        Time.captureDeltaTime=previous;
        Debug.Log("S67_CAMP_FILM frames="+frame);
    }

    IEnumerator CampViews67(){
        var west=wakeCamp67[0];var north=wakeCamp67[1];var east=wakeCamp67[2];
        const float sh=WakeCampBlock67.Storey;
        IEnumerator View(string id,WakeCampBlock67 b,float x,float y,float z,float u,float h,float v,float angle=76){
            Observe(b.World(x,y,z),b.World(u,h,v),angle);
            yield return Snap("Camp"+id,false,1440,810);
        }
        WeatherChange(3,true);
        yield return new WaitForSeconds(.9f);
        yield return View("Join",west,3.71f,1.64f,-8.92f,3.49f,1.71f,-4.81f,68);
        yield return View("Hall",west,.46f,1.64f,-12.54f,-.23f,1.42f,-3.44f,71);
        yield return View("Steps",west,-1.81f,1.65f,-9.66f,-4.25f,2.24f,-5.6f,75);
        yield return View("Dorm",west,2.14f,sh+1.63f,-7.4f,4.05f,sh+1.19f,-11.32f,74);
        yield return View("Landing",west,-1.98f,sh+1.64f,-.43f,-3.85f,2.4f,-5.21f,77);
        yield return View("Aid",west,1.82f,1.6f,.52f,4.33f,1.14f,-2.61f,76);
        yield return View("Radio",north,-1.78f,1.64f,-3.92f,-4.19f,1.39f,-7.8f,78);
        yield return View("Dining",east,1.77f,1.63f,-.78f,4.13f,1.11f,-3.02f,75);
        WeatherChange(0,true);
        yield return new WaitForSeconds(.7f);
        Observe(V(130,125,174),V(130,0,178),64);yield return Snap("CampRoute",false,1920,1080);
        Observe(V(172,32,110),V(141,0,175),58);yield return Snap("CampBend",false,1600,900);
        Observe(V(117,39,161),V(140,1,194),64);yield return Snap("CampYard",false,1440,810);
        yield return View("Front",west,15.36f,2.24f,-8.95f,3.1f,2.82f,.25f,74);
        // Ground-level path in and up a real flight using the running player.
        if(Command("-campfilm"))yield return CampFilm67(west);
        const float stair=-WakeCampBlock67.StairX;
        float start=west.Mid(-1)-WakeCampBlock67.Flight-.84f;
        var entry=west.World(-6.43f,.047f,west.bays[0]);
        yield return Dress(0,entry,west.World(.46f,1.69f,west.bays[0]));
        third=false;autoView=false;
        yield return WalkPiece(west.World(stair,0,west.bays[0]),"west side door");
        Face(west.World(stair,3.92f,west.Mid(-1)+2.8f));
        yield return WalkPiece(west.World(stair,0,start),"west landing");
        yield return Snap("CampPlayer",false,1440,810);
        yield return WalkPiece(west.World(stair,sh,west.Mid(-1)+3.69f),"west ascent",4f);
        Check(Abs(player.Pos.y-west.Deck-sh)<.23f,"soldier stands on the upper floor");
        Face(west.World(-2.42f,sh+1.65f,-7.2f));
        yield return WalkPiece(west.World(-2.39f,sh,-1.065f),"step out beside the upper rail");
        yield return WalkPiece(west.World(-2.39f,sh,-8.76f),"walk along upper side aisle",4f);
        // A single ordinary round opens only the pane that was hit.
        float winZ=west.bays[0]+2.92f;
        Vector3 edge=west.World(4.62f,1.86f,winZ);
        var normal=Y(west.yaw)*Vector3.right;
        int Panes(){
            int total=0;
            foreach(var prop in scenery.Values)if(prop.id=="CampWindow")total++;
            return total;
        }
        int intact=Panes();
        Check(intact>0,"camp glass installed");
        if(Physics.Raycast(edge,normal,out var glass,.98f,1<<Detail,QueryTriggerInteraction.Ignore)&&
            scenery.TryGetValue(glass.collider,out var pane)&&pane.id=="CampWindow"){
            var surface=pane.go.transform.Find("营房玻璃");
            Check(surface&&surface.GetComponent<Renderer>().sharedMaterial.shader.isSupported,"clear framed pane");
            yield return View("WindowBefore",west,3.15f,1.67f,winZ-.82f,5.55f,1.87f,winZ,64);
            TracePulse(player,edge,normal,edge,1.3f,0,24,0xFFF3C6,null);
            Physics.SyncTransforms();yield return new WaitForSeconds(.32f);
            Check(Panes()==intact-1&&!surface&&!Physics.Raycast(edge,normal,1.26f,Scenery,QueryTriggerInteraction.Ignore),
                "one ball round removes only the target glass, frame and collision");
            yield return View("WindowAfter",west,3.15f,1.67f,winZ-.82f,5.55f,1.87f,winZ,64);
            var reverse=Y(west.yaw)*Vector3.left;
            var opposite=west.World(-4.62f,1.86f,winZ);
            var other=actors.Find(a=>a.team!=player.team);
            TracePulse(other,opposite,reverse,opposite,1.3f,0,24,0xFFF3C6,null,false);
            Physics.SyncTransforms();
            Check(Panes()==intact-2&&!Physics.Raycast(opposite,reverse,1.26f,Scenery,QueryTriggerInteraction.Ignore),
                "one unrendered bot round opens the opposite window");
        }else Check(false,"registered destructible camp window");
        if(Command("-allpanes")){
            // Also exercise every orientation, end window and storey on a
            // fresh map. Fire from just outside each individual pane.
            var remaining=new System.Collections.Generic.List<Prop>();
            foreach(var prop in scenery.Values)if(prop.id=="CampWindow")remaining.Add(prop);
            int hits=0;
            foreach(var window in remaining){
                var box=window.box;
                bool x=box.size.x<box.size.z;
                Vector3 axis=x?Vector3.right:Vector3.forward;
                var outside=box.transform.TransformDirection(axis)*Mathf.Sign(x?box.center.x:box.center.z);
                float half=(x?box.size.x:box.size.z)*.5f;
                var eye=box.transform.TransformPoint(box.center)+outside*(half+.24f);
                TracePulse(player,eye,-outside,eye,half+.5f,0,24,0xFFF3C6,null,false);
                if(!box.enabled&&!scenery.ContainsKey(box))hits++;
                else Debug.Log($"S67_PANE_BLOCK {box.transform.parent.name} {box.center} at {eye}");
                if(hits%12==0)yield return null;
            }
            Check(intact==110&&hits+2==intact&&Panes()==0,"every window opens with its own round");
            Debug.Log($"S67_PANES total={intact} singleHits={hits+2} remaining={Panes()}");
        }

        var direction=Y(west.yaw)*Vector3.forward;
        var from=west.World(3.66f,1.39f,west.Split(1))-.4f*direction;
        bool found=Physics.Raycast(from,direction,out var hit,.8f,1<<Detail,QueryTriggerInteraction.Ignore);
        if(found&&hit.collider.name=="房间隔墙"){
            Check(!scenery.ContainsKey(hit.collider),"fixed partition excluded from scenery damage");
            TracePulse(player,from,direction,from,.84f,0,24,0xFFF3C6,null);
            Displace(hit.point,1.76f,16,false);
            Physics.SyncTransforms();
            yield return new WaitForSeconds(.6f);
            Check(Physics.Raycast(from,direction,out var again,.8f,Scenery,QueryTriggerInteraction.Ignore)&&
                again.collider==hit.collider&&again.collider.GetComponent<Renderer>().enabled,
                "same rendered partition and solid collision after bullet and blast");
            yield return View("Intact",west,3.71f,1.64f,-8.92f,3.49f,1.71f,-4.81f,68);
        }else Check(false,"targeted cross wall exists");
        Debug.Log($"S67_CAMP_IMPACT windows={intact} shots=2 blast=16");
    }
}
