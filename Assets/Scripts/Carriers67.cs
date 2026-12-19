using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // An offshore extension, independent of the fixed-size island road/infantry grids.
    sealed class Deck67 {
        public Vector3 origin;
        public Quaternion rotation;
        public float yaw,radius;
        public readonly bool[] floor=new bool[252*676];
        public Vector3 At(float x,float z,float lift=0)=>origin+rotation*V(x,lift,z);
        public bool Contains(float x,float z){
            var delta=XZ(x-origin.x,z-origin.z);
            if(delta.sqrMagnitude>radius*radius)return false;
            if(radius<10)return Abs(delta.x)<4.32f&&Abs(delta.z)<4.32f;
            var local=Quaternion.Inverse(rotation)*delta;
            int j=FloorToInt(local.x/.4f+126),k=FloorToInt(local.z/.4f+338);
            return (uint)j<252&&(uint)k<676&&floor[k*252+j];
        }
    }
    readonly Deck67[] fleetDecks=new Deck67[6];
    readonly Cable[] launches=new Cable[4],transfers=new Cable[4];
    static bool Naval=>arena==0&&region!=null&&region.fleetDecks[5]!=null;
    static bool Offshore(Vector3 p)=>arena==0&&(p.x< -limitX||p.z>limitZ);
    static int AtSea(float x,float z){
        if((x> -445&&z<385)||!Naval)return -1;
        for(int i=0;i<6;i++)if(region.fleetDecks[i].Contains(x,z))return i;
        return -1;
    }
    static Vector3 ShoreHQ(int t){
        var h=region.layout.headquarters[t];return AtGround(h.x,h.z);
    }
    static Vector3 RoadBase(int t)=>Assault&&region.frontsReady?region.fieldBase[t]:ShoreHQ(t);
    static Vector3 AirCenter(int t)=>Naval?region.fleetDecks[t].origin:InitialHQ(t);
    static float AirRange(int t)=>Naval?region.fleetDecks[t].radius*2:AirServiceRadius;
    static bool NavalHome(int t)=>Naval&&(!Assault||!region.frontsReady||region.stage==0||
        t==1&&region.stage==region.fronts.Length-1);
    bool SeaCorridor(Vector3 p,int team=-1){
        if(!Naval)return false;
        for(int t=0;t<2;t++){
            if(team>=0&&team!=t)continue;
            if(Distance(p,fleetDecks[t].origin)<=fleetDecks[t].radius+12)return true;
            for(int j=t*2;j<t*2+2;j++){
                var a=launches[j];var b=transfers[j];
                if(a!=null&&Corridor(p,a.a,a.b,23)||b!=null&&Corridor(p,b.a,b.b,23))return true;
                if(b?.shoreWalk!=null&&b.shoreWalk.Length>0&&Corridor(p,b.b,b.shoreWalk[b.shoreWalk.Length-1],9))return true;
            }
        }
        return false;
    }
    IEnumerator BuildCarriers(){
        if(arena!=0)yield break;
        var resource=Resources.Load<TextAsset>("Tide/Carriers");
        using(var raw=new MemoryStream(resource.bytes))
        using(var reader=new BinaryReader(new GZipStream(raw,CompressionMode.Decompress))){
            if(reader.ReadUInt32()!=0x43373653)throw new InvalidDataException("航母网格格式不匹配");
            Vector3 ReadPoint()=>V(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
            for(int i=0;i<6;i++){
                var deck=fleetDecks[i]=new Deck67{origin=ReadPoint(),yaw=reader.ReadSingle(),radius=reader.ReadSingle()};
                deck.rotation=Y(deck.yaw);
                float step=reader.ReadSingle();var shift=ReadPoint();
                var b=new Batch();
                Vector3[] axes={Vector3.right,Vector3.up,Vector3.forward};
                for(int axis=0;axis<3;axis++)for(int s=1;s>=-1;s-=2){
                    int count=reader.ReadInt32();
                    Vector3 normal=axes[axis],u=axes[(axis+1)%3],v=axes[(axis+2)%3];
                    for(int k=0;k<count;k++){
                        int a=reader.ReadUInt16(),j=reader.ReadUInt16(),l=reader.ReadUInt16();
                        int w=reader.ReadUInt16(),h=reader.ReadUInt16();
                        var color=(Color32)C(reader.ReadInt32());
                        var p=shift+(normal*a+u*j+v*l)*step;
                        if(s==1)b.Face(p,u*(w*step),v*(h*step),normal,w*step,h*step,color);
                        else b.Face(p,v*(h*step),u*(w*step),-normal,h*step,w*step,color);
                        if(i<2&&axis==1&&s==1&&a>=53&&a<=56)
                            for(int z=j;z<j+w;z++)for(int x=l;x<l+h;x++)deck.floor[z*252+x]=true;
                    }
                }
                var obj=b.Place(i==0?"北航母":i==1?"西航母":"中转平台 "+(i-1),deck.origin);
                obj.transform.rotation=deck.rotation;
                MeshSolid(obj,obj.GetComponent<MeshFilter>().sharedMesh);
                DeckMarkings(i,obj.transform);
                if(exam)Debug.Log($"S67_DECK id={i} pos={deck.origin} radius={deck.radius:F2} faces={b.Count/4}");
                yield return null;
            }
        }
        Resources.UnloadAsset(resource);
    }
    static Vector3 RotorBerth(int t,bool second)=>region.fleetDecks[t].At(second?-8:-17,second?-67:2,.18f);
    void DeckMarkings(int i,Transform parent){
        var b=new Batch();
        if(i>=2){
            for(int s=-1;s<=1;s+=2){
                b.Tile(s*4,.023f,0,.22f,8,amber);b.Tile(0,.024f,s*4,8,.22f,amber);
                for(int j=-1;j<=1;j+=2){
                    b.B(s*3.94f,.58f,j*3.94f,.22f,1.16f,.22f,dark);
                    b.B(s*3.94f,1.22f,j*3.94f,.28f,.26f,.28f,0x70FADB,.22f);
                }
            }
        }else{
            int color=TintOf(i);
            for(int s=-1;s<=1;s+=2){
                float x=s*6.25f;
                b.Tile(x,.026f,13,.15f,112,amber);
                for(int j=0;j<17;j++)b.Tile(x+.43f,.024f,-39+j*6.2f,.19f,3.42f,ivory);
                for(int j=0;j<9;j++)b.Tile(x-3.2f+j*.8f,.029f,-31,.4f,2.4f,ivory);
                for(int j=0;j<21;j++){
                    float d=-51+j*5.8f;
                    b.B(s*11.4f,.04f,d,.19f,.066f,.44f,0x86EADD,.22f);
                }
                for(int j=0;j<5;j++)b.Tile(s*3,.03f,41+2*j,.43f,1.21f,color);
            }
            for(int n=0;n<2;n++){
                float x=n==0?-17:-8,z=n==0?2:-67;
                b.Tile(x,.026f,z,11.4f,11.4f,0x394955);
                for(int k=0;k<48;k++){
                    float a=k*7.5f;
                    b.Box(XZ(x,z)+Up(.04f)+Y(a)*XZ(0,4.97f),V(.69f,.022f,.22f),C(amber),Y(a));
                }
                b.Tile(x,.049f,z,3.48f,.53f,ivory);
                for(int s=-1;s<=1;s+=2)b.Tile(x+s*1.67f,.05f,z,.54f,5.28f,ivory);
            }
            for(int j=0;j<7;j++)b.Tile(-.9f,.028f,-54-j*2,.46f,1.24f,color);
        }
        b.Place("甲板灯与导向线",default,false,parent);
    }
    readonly List<Prop> nativeNavalTrees=new List<Prop>();
    int navalTreesRemoved;
    void CarrierRoutes(){
        // Reserve an otherwise walkable route first, ignoring only native trees
        // (not buildings, authored props or terrain). This runs before navigation.
        foreach(var tree in nativeNavalTrees)tree.box.enabled=false;
        Physics.SyncTransforms();
        try{
            for(int j=0;j<4;j++){
                int t=j/2;
                var ship=fleetDecks[t];var platform=fleetDecks[j+2];
                string name=(t==0?"北线":"西线")+(j%2+1);
                var anchor=FrontRecovery67.CornerAnchor(j);
                Vector3 seed=XZ(anchor.x,anchor.z);
                var outward=Flat(seed-platform.origin).normalized;
                var enter=platform.origin-outward*FrontRecovery67.PlatformArrival+Up(.10f);
                var exit=platform.origin+outward*FrontRecovery67.PlatformDeparture+Up(.10f);
                if(!NavalDockFoot(enter,j+2,out var entry)||!NavalDockFoot(exit,j+2,out var outgoing)||
                    !FreeLine(entry+Up(.86f),outgoing+Up(.86f))){
                    Debug.LogWarning("S67_NAVAL_DOCK_BLOCKED "+name);continue;
                }
                var start=ship.At(j%2==0?-5:4,58,.10f);
                var first=PickDeckSpan(name+" · 航母至平台",start,ship,t,entry,j);
                var second=first!=null?PickStraightShore(name+" · 平台至外岸",j,seed,outgoing,false):null;
                if(first!=null&&second==null)second=PickStraightShore(name+" · 平台至外岸",j,seed,outgoing,true);
                if(first==null||second==null){
                    Debug.LogWarning("S67_STRAIGHT_ROUTE_BLOCKED "+name);continue;
                }
                BuildSpan(launches[j]=first,true);BuildSpan(transfers[j]=second,true);
                if(exam)Debug.Log($"S67_TRANSFER {j} {first.Landing(false)} to {second.Landing(true)} via {platform.origin}; low straight sections");
            }
        }finally{
            foreach(var tree in nativeNavalTrees){
                if(NavalTreeBlocksRoute(tree)){
                    // Delete both the tree mesh and its collision; no save-file edits.
                    scenery.Remove(tree.box);tree.go.SetActive(false);Destroy(tree.go);
                    navalTreesRemoved++;
                }else tree.box.enabled=true;
            }
            nativeNavalTrees.RemoveAll(tree=>!tree.go||!tree.go.activeSelf);
            Physics.SyncTransforms();
        }
        if(exam)Debug.Log($"S67_NAVAL_CLEARANCE removed={navalTreesRemoved} retained={nativeNavalTrees.Count}");
    }
    bool NavalTreeBlocksRoute(Prop tree){
        bool near=false;
        for(int j=0;j<4&&!near;j++){
            foreach(var line in new[]{launches[j],transfers[j]}){
                if(line==null)continue;
                // Model the trunk and overhanging fronds separately by rendered bounds.
                // Cheap spatial rejection avoids enumerating meshes around the rest of the island.
                var a=Flat(line.a);var d=Flat(line.b)-a;
                float t=Clamp01(Vector3.Dot(Flat(tree.pos)-a,d)/d.sqrMagnitude);
                if((Flat(tree.pos)-a-d*t).sqrMagnitude<144){near=true;break;}
            }
        }
        if(!near)return false;
        bool Intersects(Bounds b){
            for(int j=0;j<4;j++){
                var a=launches[j];var c=transfers[j];
                if(a!=null&&TreeInNavalSpan(b,a)||c!=null&&TreeInNavalSpan(b,c))return true;
            }
            return false;
        }
        // The box is temporarily disabled, so reconstruct its world bounds.
        var model=tree.go.transform;var size=tree.box.size*.5f;
        var trunk=new Bounds(model.TransformPoint(tree.box.center),Vector3.zero);
        for(int i=0;i<8;i++)trunk.Encapsulate(model.TransformPoint(tree.box.center+
            V((i&1)!=0?size.x:-size.x,(i&2)!=0?size.y:-size.y,(i&4)!=0?size.z:-size.z)));
        if(Intersects(trunk))return true;
        foreach(var renderer in tree.go.GetComponentsInChildren<Renderer>())
            if(Intersects(renderer.bounds))return true;
        return false;
    }
    static bool TreeInNavalSpan(Bounds b,Cable c){
        var lo=b.min;var hi=b.max;
        bool Intersects(Vector3 a,Vector3 d,float width)=>FrontRecovery67.InsideSpanBox(
            a.x,a.y,a.z,d.x,d.y,d.z,lo.x-width,lo.y-FrontRecovery67.GripHeight-.20f,lo.z-width,
            hi.x+width,hi.y+.045f,hi.z+width);
        return Intersects(c.a,c.b,.47f)||Intersects(c.Landing(false),c.a,.89f)||
            Intersects(c.b,c.Landing(true),.89f);
    }
    static bool NavalDockFoot(Vector3 at,int id,out Vector3 foot){
        foot=at;
        // The default travel corridor is assembled after these ground probes.
        // Do not require an existing route to reach its own platform.
        if(AtSea(at.x,at.z)!=id||!TraceGround(at,out var hit,.58f,.85f)||hit.normal.y<.70f||
            Abs(hit.point.y-region.fleetDecks[id].origin.y)>.50f)return false;
        foot=hit.point+Up(.043f);
        return true;
    }
    Cable PickDeckSpan(string label,Vector3 start,Deck67 deck,int home,Vector3 end,int lane){
        for(int i=0;i<FrontRecovery67.DeckAttempts;i++){
            var at=start+deck.rotation*Y(FrontRecovery67.DockTurn(i))*XZ(FrontRecovery67.DeckOffset(i),0);
            if(!NavalDockFoot(at,home,out var floor))continue;
            var sibling=(lane&1)==1?launches[lane-1]:null;
            if(sibling!=null&&(Flat(floor-sibling.Landing(false))).sqrMagnitude<12.25f)continue;
            var span=FitStraightNaval(label,floor,end);
            if(span!=null)return span;
        }
        return null;
    }
    Cable FitStraightNaval(string label,Vector3 a,Vector3 b){
        Vector3 CapsuleHeel(Vector3 p)=>p+Up(.397f);
        Vector3 CapsuleHead(Vector3 p)=>p+Up(1.51f);
        bool StandingClear(Vector3 p)=>!Physics.CheckCapsule(CapsuleHeel(p),CapsuleHead(p),.392f,Scenery,QueryTriggerInteraction.Ignore);
        bool Sweep(Vector3 from,Vector3 to){
            var d=to-from;
            return !Physics.CapsuleCast(CapsuleHeel(from),CapsuleHead(from),.392f,d.normalized,out _,d.magnitude,
                Scenery,QueryTriggerInteraction.Ignore);
        }
        if(!StandingClear(a)||!StandingClear(b))return null;
        for(int step=0;step<3;step++){
            float rise=FrontRecovery67.DockStep(step);
            var from=a+Up(rise);var to=b+Up(rise);
            if(!StandingClear(from)||!StandingClear(to)||!Sweep(a,from)||!Sweep(b,to)||!Sweep(from,to))continue;
            var span=NewSpan(label,-1,from,to);
            span.linear=true;span.dockA=a;span.dockB=b;
            return span;
        }
        return null;
    }
    Cable PickStraightShore(string label,int lane,Vector3 seed,Vector3 exit,bool wider){
        for(int i=0;i<FrontRecovery67.ShoreAttempts(wider);i++){
            var at=seed+Y(FrontRecovery67.DockTurn(i))*XZ(FrontRecovery67.ShoreOffset(lane,wider,i),0);
            at.y=Height(at);
            if(at.y<WaterY+.20f||!SafeSpot(at,out var stand,.39f,false))continue;
            var outward=Flat(exit-stand).normalized;
            float water=lane<2?Soil(stand.x-17,stand.z)-WaterY:float.PositiveInfinity;
            for(int d=-1;d<=1;d++){
                var off=stand+Y(d*47)*outward*20;
                water=Min(water,Soil(off.x,off.z)-WaterY);
            }
            var prior=lane%2==1?transfers[lane-1]:null;
            float spacing=prior!=null?Distance(stand,prior.Landing(true)):float.PositiveInfinity;
            if(!FrontRecovery67.CornerLanding(lane,stand.x,stand.z,stand.y-WaterY,water,spacing)&&
                (!wider||water>.07f||spacing<6.5f))continue;
            bool escape=false;
            for(int d=-2;d<=2&&!escape;d++){
                var tip=stand-Y(d*39)*outward*4.3f;tip.y=Height(tip);
                if(tip.y<WaterY+.23f||!SafeSpot(tip,out var foot,.38f,false))continue;
                escape=Abs(foot.y-stand.y)<1.31f&&FreeLine(stand+Up(.78f),foot+Up(.78f));
            }
            if(!escape)continue;
            var span=FitStraightNaval(label,exit,stand);
            if(span!=null)return span;
        }
        return null;
    }
    // Carrier landings follow the outer headlands, beyond the last row
    // of the 2 m flow grid. Find a short, dry connection to that grid once
    // after trees, trunks, walls and the terrain colliders have been built.
    IEnumerator PrepareShorePaths67(){
        if(!Naval)yield break;
        for(int j=0;j<transfers.Length;j++){
            var drop=transfers[j];
            if(drop==null)continue;
            var start=drop.Landing(true);
            var sibling=(j&1)==1?transfers[j-1]?.shoreWalk:null;
            var path=drop.shoreWalk=ShoreWalk67(start,j<2,sibling);
            if(exam)Debug.Log($"S67_BEACH lane={j} from={start} steps={path.Length} exit={(path.Length>0?path[path.Length-1]:start)}");
            yield return null;
        }
    }
    Vector3[] ShoreWalk67(Vector3 start,bool north,Vector3[] sibling){
        // One-metre samples in local coordinates. Forward always means inland.
        const int width=49,depth=51,home=width*6+width/2;
        var parent=new int[width*depth];
        var place=new Vector3[parent.Length];
        var queue=new int[parent.Length];
        parent[home]=-1;place[home]=start;queue[0]=home;
        int head=0,tail=1,best=-1;
        int[] directions={width,width+1,width-1,1,-1,-width,-width+1,-width-1};
        bool Clear(Vector3 from,Vector3 to){
            var ray=to-from;
            return Abs(ray.y)<.62f&&
                (ray.sqrMagnitude<.0001f||!Physics.CapsuleCast(from+Up(.55f),from+Up(1.48f),.38f,
                    ray.normalized,out _,ray.magnitude,Scenery,QueryTriggerInteraction.Ignore));
        }
        while(head<tail){
            int i=queue[head++];var p=place[i];
            int cell=Cell(p);
            if(p.z<limitZ-3&&p.x> -limitX+3&&footCost[cell]!=0&&footCost[cell]<=25&&
               feet[north?0:SiteCount-1][cell]<INF&&Clear(p,spot[cell])){
                if(best<0)best=i;
                // Give adjacent lanes distinct hand-offs where the shore
                // allows. Keep a shared exit if a player-built wall blocks one.
                if(sibling==null||sibling.Length==0||Distance(spot[cell],sibling[sibling.Length-1])>=3.9f){
                    best=i;break;
                }
            }
            foreach(int d in directions){
                int n=i+d;
                if((uint)n>=parent.Length||parent[n]!=0||n%width==0||n%width==width-1)continue;
                int forward=n/width-6,sideStep=n%width-width/2;
                var at=start+(north?XZ(sideStep,-forward):XZ(forward,sideStep));
                at.y=Height(at);
                if(at.y<WaterY+.18f||!SafeSpot(at,out var target,.39f,false)){
                    parent[n]=-1;continue;
                }
                if(!Clear(p,target))continue;
                place[n]=target;parent[n]=i;queue[tail++]=n;
            }
        }
        if(best<0)return System.Array.Empty<Vector3>();
        var result=new List<Vector3>{spot[Cell(place[best])]};
        for(int k=best;k!=home;k=parent[k])result.Add(place[k]);
        result.Reverse();return result.ToArray();
    }
    bool LeaveShore67(Unit u,float dt){
        var route=u.lastCable?.shoreWalk;
        if(route==null||u.shoreAt>=route.Length)return false;
        while(u.shoreAt<route.Length&&Flat(route[u.shoreAt]-u.Pos).sqrMagnitude<.39f*.39f){
            u.shoreAt++;u.shoreWait=0;
        }
        if(u.shoreAt>=route.Length)return false;
        var delta=Flat(route[u.shoreAt]-u.Pos);
        // Let normal obstacle recovery take over if combat or a new wreck
        // interrupts the route. Never snap a unit across the beach.
        if((u.shoreWait+=dt)>1.7f||delta.sqrMagnitude>9f||u.ride!=null||u.swimming||u.glide){
            u.shoreAt=route.Length;return false;
        }
        var dir=delta.normalized;
        u.yaw=Heading(dir);u.go.transform.rotation=Y(u.yaw);
        MoveMan(u,dir,Min(5.65f,delta.magnitude*7),false,dt);
        Pose(u,dt);return true;
    }
    bool BotEmbark(Unit u,float dt){
        if(!Naval)return false;
        if(LeaveShore67(u,dt))return true;
        if(!Offshore(u.Pos)||u.swimming||u.glide||u.ride!=null)return false;
        int k=AtSea(u.Pos.x,u.Pos.z);
        if(k<0)return false;
        int j=k<2?2*k+(u.id&1):k-2;
        var c=k<2?launches[j]:transfers[j];
        if(c==null)return false;
        if(k<2&&launches[j^1]!=null&&launches[j^1].riders.Count<c.riders.Count)c=launches[j^1];
        var delta=Flat(c.Landing(false)-u.Pos);
        if(delta.sqrMagnitude<3.75f&&StartCable(u,c,false))return true;
        var dir=delta.sqrMagnitude<.5f?Vector3.zero:delta.normalized;
        if(dir!=Vector3.zero)u.yaw=Heading(dir);
        u.go.transform.rotation=Y(u.yaw);
        MoveMan(u,dir,Min(5.8f,delta.magnitude*3),false,dt);
        Pose(u,dt);return true;
    }
}
