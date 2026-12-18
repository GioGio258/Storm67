using System.Collections;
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
    void CarrierRoutes(){
        for(int j=0;j<4;j++){
            int t=j/2;
            var ship=fleetDecks[t];var platform=fleetDecks[j+2];
            string name=(t==0?"北线":"西线")+(j%2+1);
            Vector3 shore=t==0?XZ(-64.52f,199.34f):XZ(-229.8f,-4.72f);
            var forward=Flat(shore-platform.origin).normalized;
            var enter=platform.origin-forward*1.63f+Up(.06f);
            var exit=platform.origin+forward*1.63f+Up(.06f);
            Vector3 start=ship.At(j%2==0?-5:4,58,.056f);
            var first=NewSpan(name+" · 航母至平台",-1,start,enter);
            if(!ClearNavalStraight(first)){
                Cable found=null;
                for(int i=1;i<=24&&found==null;i++){
                    var deckProbe=start+ship.rotation*Y(i*137.5f)*XZ(Sqrt(i)*.87f,0);
                    if(AtSea(deckProbe.x,deckProbe.z)!=t||!CableFooting(deckProbe,out var deckAt))continue;
                    var candidate=NewSpan(first.label,-1,deckAt,enter);
                    if(ClearNavalStraight(candidate))found=candidate;
                }
                if(found!=null)first=found;
                else if(!ClearNavalFallback(first)){first.clearance=15;Debug.LogWarning("S67_NAVAL_BLOCKED "+first.label);}
            }
            Cable second=CornerShoreRoute(name,j,exit);
            if(second==null&&t==1)second=WestShoreRoute(name,j,exit);
            var corner=FrontRecovery67.CornerAnchor(j);
            var seed=XZ(corner.x,corner.z);
            for(int n=0;n<675&&second==null;n++){
                var goal=seed+Y(n*137.5f)*XZ(Sqrt(n)*1.65f,0);
                goal.y=Height(goal);
                if(!InTheatre(goal,false)||goal.y<WaterY+.17f||!SafeSpot(goal,out var safe,.5f,false))continue;
                if(n<200&&Physics.CheckCapsule(safe+Up(.78f),safe+Up(1.38f),.72f,Scenery|AllRigs))continue;
                if(j%2==1&&Distance(safe,transfers[j-1].b)<7)continue;
                var pick=NewSpan(name+" · 平台至岸边",-1,exit,safe);
                if(ClearNavalStraight(pick))second=pick;
            }
            if(second==null){
                // A custom terrain brush can seal the default approach. Keep the map playable.
                var fallback=Landing(ShoreHQ(t),t,4,24,false);
                second=NewSpan(name+" · 平台至岸边",-1,exit,fallback);
                if(!ClearNavalStraight(second)&&!ClearNavalFallback(second)){
                    second.clearance=31;Debug.LogWarning("S67_NAVAL_BLOCKED "+second.label);
                }
                Debug.LogWarning("S67_ALTERNATE_SHORE "+name+" "+fallback);
            }
            BuildSpan(launches[j]=first,true);BuildSpan(transfers[j]=second,true);
            if(exam)Debug.Log($"S67_TRANSFER {j} {start} via {enter} to {second.b} rise={first.clearance},{second.clearance}");
        }
    }
    Cable CornerShoreRoute(string name,int lane,Vector3 exit){
        // Pick the outer playable tip on each coast, not the inland HQ yard.
        var anchor=FrontRecovery67.CornerAnchor(lane);
        var seed=XZ(anchor.x,anchor.z);
        Cable best=null;float rank=float.PositiveInfinity;
        for(int z=-12;z<=12;z+=2)for(int x=-12;x<=12;x+=2){
            var at=seed+XZ(x,z);at.y=Height(at);
            if(!SafeSpot(at,out var stand,.52f,false))continue;
            var outward=Flat(exit-stand).normalized;
            // At the NW cape the water is west of the landings, while both
            // platforms are to the north-east beyond the playable shoreline.
            float wet=lane<2?Soil(stand.x-21,stand.z)-WaterY:float.PositiveInfinity;
            for(int d=-1;d<=1;d++){
                var off=stand+Y(d*42)*outward*21;
                wet=Min(wet,Soil(off.x,off.z)-WaterY);
            }
            float spacing=(lane&1)!=0&&transfers[lane-1]!=null?
                Distance(stand,transfers[lane-1].b):float.PositiveInfinity;
            if(!FrontRecovery67.CornerLanding(lane,stand.x,stand.z,stand.y-WaterY,wet,spacing))continue;
            // A dry, unobstructed dismount towards the map is required, not a rock
            // isolated in surf. A sideways route is valid on a tapered headland.
            bool escape=false;
            for(int d=-1;d<=1&&!escape;d++){
                var tip=stand-Y(d*37)*outward*4.7f;tip.y=Height(tip);
                if(tip.y<WaterY+.27f||!InTheatre(tip,false)||!SafeSpot(tip,out var foot,.39f,false))continue;
                escape=Abs(foot.y-stand.y)<1.28f&&FreeLine(stand+Up(.76f),foot+Up(.76f));
            }
            if(!escape)continue;
            float score=Flat(stand-seed).sqrMagnitude+.34f*Flat(stand-exit).magnitude;
            if(score>=rank)continue;
            var pick=NewSpan(name+" · 平台至外岸角",-1,exit,stand);
            if(!ClearNavalStraight(pick))continue;
            rank=score;best=pick;
        }
        return best;
    }
    Cable WestShoreRoute(string name,int lane,Vector3 exit){
        // Rejoin the coastal strip itself, before the old road/yard anchors.
        // A bound on distance to the water rejects the inland side of the hill.
        var anchor=FrontRecovery67.WestAnchor(lane);Vector3 seed=XZ(anchor.x,anchor.z);
        Cable best=null;float top=float.PositiveInfinity;
        Vector3 ocean=Flat(exit-seed).normalized;
        for(int z=-11;z<=11;z+=2)
        for(int x=-12;x<=12;x+=2){
            var at=seed+XZ(x,z);at.y=Height(at);
            if(at.x< -limitX+1||at.x> -273||at.y<WaterY+.29f||!SafeSpot(at,out var stand,.52f,false))continue;
            var offshore=stand+ocean*13;
            float spacing=lane==3&&transfers[2]!=null?Distance(stand,transfers[2].b):float.PositiveInfinity;
            if(!InTheatre(stand,false)||!FrontRecovery67.WestLanding(stand.x,stand.y-WaterY,Soil(offshore.x,offshore.z)-WaterY,spacing))continue;
            float score=Flat(stand-seed).sqrMagnitude+.48f*Flat(stand-exit).magnitude;
            if(score>=top)continue;
            var pick=NewSpan(name+" · 平台至外岸",-1,exit,stand);
            if(!ClearNavalStraight(pick))continue;
            top=score;best=pick;
        }
        return best;
    }
    bool ClearNavalStraight(Cable span){
        span.linear=true;
        return CableCorridorClear(span);
    }
    bool ClearNavalFallback(Cable span){
        span.linear=false;
        for(int l=span.run<170?3:11;l<=31;l+=2){
            span.clearance=l;
            if(CableCorridorClear(span)){
                Debug.LogWarning("S67_CABLE_OBSTRUCTED_STRAIGHT "+span.label+"; fallback keeps a traversable route");
                return true;
            }
        }
        return false;
    }
    bool BotEmbark(Unit u,float dt){
        if(!Naval||!Offshore(u.Pos)||u.swimming||u.glide)return false;
        int k=AtSea(u.Pos.x,u.Pos.z);
        if(k<0)return false;
        int j=k<2?2*k+(u.id&1):k-2;
        var c=k<2?launches[j]:transfers[j];
        if(c==null)return false;
        if(k<2&&launches[j^1].riders.Count<c.riders.Count)c=launches[j^1];
        var delta=Flat(c.a-u.Pos);
        if(delta.sqrMagnitude<3.75f&&StartCable(u,c,false))return true;
        var dir=delta.sqrMagnitude<.5f?Vector3.zero:delta.normalized;
        if(dir!=Vector3.zero)u.yaw=Heading(dir);
        u.go.transform.rotation=Y(u.yaw);
        MoveMan(u,dir,Min(5.8f,delta.magnitude*3),false,dt);
        Pose(u,dt);return true;
    }
}
