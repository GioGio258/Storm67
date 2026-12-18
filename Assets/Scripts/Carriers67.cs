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
            var anchor=FrontRecovery67.CornerAnchor(j);
            Vector3 seed=XZ(anchor.x,anchor.z);
            var forward=Flat(seed-platform.origin).normalized;
            var enter=platform.origin-forward*1.33f+Up(.10f);
            var exit=platform.origin+forward*1.97f+Up(.10f);
            Vector3 start=ship.At(j%2==0?-5:4,58,.10f);
            string inbound=name+" · 航母至平台",outbound=name+" · 平台至外岸";
            var first=FitStraightNaval(inbound,start,enter);
            for(int i=1;i<=32&&first==null;i++){
                var candidate=start+ship.rotation*Y(i*137.5f)*XZ(Sqrt(i)*1.34f,0);
                if(AtSea(candidate.x,candidate.z)==t&&CableFooting(candidate,out var deckAt))
                    first=FitStraightNaval(inbound,deckAt,enter);
            }
            var second=PickStraightShore(outbound,j,seed,exit,false)??PickStraightShore(outbound,j,seed,exit,true);
            if(first==null||second==null){
                // Never substitute a curved, obstructed line. A custom structure
                // can intentionally close a launch point; leave that route absent.
                Debug.LogWarning("S67_STRAIGHT_ROUTE_BLOCKED "+name);
                continue;
            }
            BuildSpan(launches[j]=first,true);BuildSpan(transfers[j]=second,true);
            if(exam)Debug.Log($"S67_TRANSFER {j} {first.Landing(false)} to {second.Landing(true)} via {platform.origin}; clear straight sections");
        }
    }
    static readonly float[] navalMast={0,2.8f,5.6f,8.4f,12.6f,17,22,28,34,41};
    static bool ClearCableLift(Vector3 p,float dy){
        if(dy==0)return true;
        return !Physics.CapsuleCast(p+Up(.405f),p+Up(1.55f),.387f,Vector3.up,out _,dy,Scenery,QueryTriggerInteraction.Ignore);
    }
    Cable FitStraightNaval(string label,Vector3 a,Vector3 b){
        // Search lower supports before tall masts. Platforms raise the actual
        // rider vertically before joining the single straight run.
        for(int i=0;i<navalMast.Length*2-1;i++)
            for(int x=Max(0,i-navalMast.Length+1);x<=Min(i,navalMast.Length-1);x++){
                float up=navalMast[x],down=navalMast[i-x];
                if(!ClearCableLift(a,up)||!ClearCableLift(b,down))continue;
                var span=NewSpan(label,-1,a+Up(up),b+Up(down));
                span.linear=true;span.dockA=a;span.dockB=b;
                if(CableCorridorClear(span))return span;
            }
        return null;
    }
    Cable PickStraightShore(string label,int lane,Vector3 seed,Vector3 exit,bool wider){
        float reach=FrontRecovery67.DockRadius(lane)+(wider?17:0);
        // Order a finite set by distance to the requested position; descend
        // only on dry, navigable ground with a clean dismount, far from its twin.
        for(int i=0;i<(wider?320:92);i++){
            float a=i*137.50776f,r=reach*Sqrt(i/(wider?319f:91f));
            var at=seed+Y(a)*XZ(r,0);at.y=Height(at);
            if(at.y<WaterY+.20f||!SafeSpot(at,out var stand,.52f,false))continue;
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
    bool BotEmbark(Unit u,float dt){
        if(!Naval||!Offshore(u.Pos)||u.swimming||u.glide)return false;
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
