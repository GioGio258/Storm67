using System.Collections.Generic;
using UnityEngine;
using static Clay;
using static UnityEngine.Mathf;
using static BuildingGeometry67;

public partial class Frontline
{
    bool[] useWakeRooms;
    Room[] surveyedRooms;
    readonly List<Shell> districtRooms=new List<Shell>();
    readonly List<Shell> wakeRooms=new List<Shell>(WakeRooms.Length);
    static readonly Matter[] roomMatter={
        Matter.Masonry,Matter.Frame,Matter.Masonry,Matter.Glass,Matter.Timber,
        Matter.Steel,Matter.Tile,Matter.Plaster,Matter.Glass
    };
    // Activate only on the original Wake survey. Existing local edits at these
    // coordinates retain their old foundation/voxel layout.
    void SurveyWakeRooms(){
        var extra=DistrictRooms(arena);
        int hangar=arena==0?WakeRooms.Length:0;
        surveyedRooms=new Room[hangar+extra.Length];
        if(hangar>0)System.Array.Copy(WakeRooms,surveyedRooms,hangar);
        System.Array.Copy(extra,0,surveyedRooms,hangar,extra.Length);
        useWakeRooms=new bool[surveyedRooms.Length];
        for(int i=0;i<WakeRooms.Length;i++){
            var room=surveyedRooms[i];
            bool clear=room.OriginalHangar||FitsOriginalDistrict(room);
            if(Applied)foreach(var edit in profile.parts){
                if(edit.map!=arena||edit.lot!=DistrictBrush)continue;
                var a=edit.Box.min;var b=edit.Box.max;
                if(room.Overlaps(a.x,a.y,a.z,b.x,b.y,b.z)){clear=false;break;}
            }
            if(Applied&&clear){
                int x0=FloorToInt((room.Left+319.75f)/16),x1=FloorToInt((room.Right+320.25f)/16);
                int z0=FloorToInt((room.South+254.75f)/16),z1=FloorToInt((room.North+257.25f)/16);
                for(int x=x0;x<=x1&&clear;x++)for(int z=z0;z<=z1;z++){
                    var lot=LotChange(profile.rules,DistrictId(x,z));
                    if(lot!=null&&lot.strength!=100){clear=false;break;}
                }
            }
            if(Applied&&clear&&(arena==0?profile.wake:profile.strip).Length!=0)
                for(int x=FloorToInt(room.Left);x<=CeilToInt(room.Right)&&clear;x++)
                for(int z=FloorToInt(room.South);z<=CeilToInt(room.North);z++)
                    if(Abs(Soil(x,z)-Soil(room.x,room.z))>.31f||Abs(Soil(x,z)-room.ground)>.54f){clear=false;break;}
            useWakeRooms[i]=clear;
        }
        IndexSurveyedFacades();
    }

    bool FitsOriginalDistrict(Room room){
        if(Abs(Soil(room.x,room.z)-room.ground)>.52f)return false;
        bool Close(float x,float z,float dx,float dz)=>
            Abs(x-room.x)<room.width*.5f+dx&&Abs(z-room.z)<room.depth*.5f+dz;
        foreach(var h in houses)if(Close(h[0],h[1],7.5f,7.7f))return false;
        foreach(var o in objectives)if(Close(o[0],o[1],o[4]+.45f,o[5]+.6f))return false;
        foreach(var o in garages)if(Close(o[0],o[1],3.5f,4.1f))return false;
        foreach(var f in layout.points){
            if(Close(f.x,f.z,1.7f,2.25f))return false;
            for(int n=0;n<f.spawns.Length;n+=2)if(Close(f.spawns[n],f.spawns[n+1],.68f,.86f))return false;
        }
        for(int x=CeilToInt(room.Left);x<=FloorToInt(room.Right);x++)
        for(int z=CeilToInt(room.South);z<=FloorToInt(room.North);z++)
            if(RoadAt(x,z)||BridgeFoot(x,z)||Abs(Soil(x,z)-room.ground)>.62f)return false;
        return !UpperLane(XZ(room.x,room.z));
    }

    // Expand only a touched run, not a complete 64³ grid. The filtered runs
    // feed the same contact and draw mesh used for ordinary district edits.
    byte[] RemoveSurveyFittings(Facade tile,byte[] source){
        if(useWakeRooms==null||tile.scale!=.25f)return source;
        ulong overlaps=0;
        var p=tile.origin;var q=p+Vector3.one*16;
        for(int j=0;j<useWakeRooms.Length;j++)
            if(useWakeRooms[j]&&surveyedRooms[j].Overlaps(p.x,p.y,p.z,q.x,q.y,q.z))overlaps|=1UL<<j;
        if(overlaps==0)return source;
        return FilterRuns(surveyedRooms,source,p.x,p.y,p.z,overlaps);
    }

    void BuildWakeRooms(){
        if(useWakeRooms==null)return;
        for(int i=0;i<WakeRooms.Length;i++){
            if(!useWakeRooms[i])continue;
            var room=surveyedRooms[i];
            var at=AtGround(room.x,room.z);
            var h=new Shell(at,room.width,room.depth,room.levels,5,0,room.name,blocks.Count){
                gameFrame=true,resistance=.46f,guarded=true};
            foreach(var b in RoomLayout(room)){
                h.Floor(b.level);
                h.Block(V(b.x,b.y,b.z),V(b.w,b.h,b.d),C(b.tint,b.alpha),roomMatter[(int)b.finish],b.solid);
                h.pieces[h.pieces.Count-1].role=b.role;h.pieces[h.pieces.Count-1].assembly=b.group;
            }
            h.Bake();if(room.OriginalHangar)wakeRooms.Add(h);else districtRooms.Add(h);blocks.Add(h);
        }
        Debug.Log("S67_ARCH_DISTRICT map="+SectorKey+" hangar="+wakeRooms.Count+" retrofits="+districtRooms.Count);
    }

    bool WakeRoomFoundation(Vector3 p,float extra){
        if(useWakeRooms==null)return false;
        for(int i=0;i<WakeRooms.Length;i++){
            if(!useWakeRooms[i])continue;
            var r=surveyedRooms[i];
            if(Abs(p.x-r.x)<r.width*.5f+extra&&Abs(p.z-r.z)<r.depth*.5f+extra)return true;
        }
        return false;
    }

    static Role NativeRole(Vector3 p,int finish,bool authored){
        if(authored)return Role.Stock;
        if(arena==0){
            var hangar=Hangar(p.x,p.y,p.z,finish);
            if(hangar!=Role.Stock)return hangar;
        }
        return region?.DistrictFacadeRole(p,finish)??Role.Stock;
    }
    readonly Dictionary<Vector3Int,List<int>> nearbyRooms=new Dictionary<Vector3Int,List<int>>();
    void IndexSurveyedFacades(){
        for(int i=0;i<surveyedRooms.Length;i++){
            if(!useWakeRooms[i]||surveyedRooms[i].OriginalHangar)continue;
            var r=surveyedRooms[i];
            var lo=PlanTile(V(r.Left-1.6f,r.ground-.09f,r.South-1.6f));
            var hi=PlanTile(V(r.Right+1.6f,r.ground+r.levels*Storey+.42f,r.North+1.6f));
            for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++)for(int z=lo.z;z<=hi.z;z++){
                var k=new Vector3Int(x,y,z);
                if(!nearbyRooms.TryGetValue(k,out var list))nearbyRooms[k]=list=new List<int>(2);
                list.Add(i);
            }
        }
    }
    Role DistrictFacadeRole(Vector3 p,int finish){
        if(finish==0||finish==1||finish==10||finish==11||!nearbyRooms.TryGetValue(PlanTile(p),out var list))return Role.Stock;
        foreach(int i in list){
            var r=surveyedRooms[i];
            float x=Abs(p.x-r.x)-r.width*.5f,z=Abs(p.z-r.z)-r.depth*.5f,y=p.y-r.ground;
            if(x>1.6f||z>1.6f||y<.14f||y>r.levels*Storey+.42f)continue;
            // Mark only the short margin adjoining a surveyed insert, never
            // distant streets, elevated walkways or an entire city tile.
            if(finish==2||finish==3||finish==4||finish==12||finish==13||finish==15)return Role.Fixture;
            if(finish==6||finish==7||finish==8||finish==9)return Role.Core;
            if(finish==5&&x>-.29f&&z>-.31f&&y>Storey&&y<Storey+.92f)return Role.UpperPanel;
        }
        return Role.Stock;
    }
    readonly HashSet<int> brokenAssemblies=new HashSet<int>();
    readonly List<Piece> roomPanels=new List<Piece>();
    void ChipRoom(Shell h,Vector3 world,float r,float force,ref HitStats hit){
        brokenAssemblies.Clear();roomPanels.Clear();
        var p=world-h.origin;
        foreach(var b in h.pieces){
            if(b.assembly==0||b.role==Role.Core)continue;
            if(b.role!=Role.Fixture&&(r<.66f||force<2.28f*h.hardnessScale))continue;
            var material=b.role==Role.Fixture?Min(.92f,Solids.Hardness[(int)b.matter]):Solids.Hardness[(int)b.matter];
            float reach=r*Clamp01(1-h.hardnessScale*material/(force+.001f));
            if(reach>.033f&&new Bounds(b.p,b.s).SqrDistance(p)<reach*reach)brokenAssemblies.Add(b.assembly);
        }
        int before=hit.cells,n=0,at=0;
        float closest=float.PositiveInfinity;
        h.damageOrigin=world;
        for(int i=h.pieces.Count-1;i>=0;i--){
            var b=h.pieces[i];
            if(b.role==Role.Core)continue;
            var bounds=new Bounds(b.p,b.s);
            float d=bounds.SqrDistance(p);
            int cells;
            bool panel=false;
            if(b.assembly!=0){
                if(!brokenAssemblies.Contains(b.assembly))continue;
                cells=Max(1,RoundToInt(b.s.x*b.s.y*b.s.z/(Clay.Grid*Clay.Grid*Clay.Grid)));
                h.lost[b.band]+=b.Weight;h.pieces.RemoveAt(i);
                panel=b.solid&&b.s.sqrMagnitude>.31f&&b.role!=Role.Fixture&&roomPanels.Count<4;
                if(panel)roomPanels.Add(b);
            }else{
                // A later developer-added box need not have an authored group.
                float reach=r*Clamp01(1-h.hardnessScale*Solids.Hardness[(int)b.matter]/(force+.001f));
                if(reach<=.03f||d>reach*reach)continue;
                if(b.damage==null)b.damage=new MicroVolume(b.p,b.s);
                cells=b.damage.Excise(p,reach);
                if(cells==0)continue;
                h.lost[b.band]+=b.Weight*cells/b.damage.capacity;
                if(b.damage.count==0)h.pieces.RemoveAt(i);
            }
            hit.cells+=cells;
            if(b.solid&&d<closest){closest=d;hit.material=b.matter;at=b.band;}
            if(!panel&&n++<20)ChipsFrom(h.origin+bounds.ClosestPoint(p),world,b.c,r,cells,b.matter);
        }
        if(before==hit.cells)return;
        h.damaged=true;hit.buildingCount++;hit.integrity=h.Health(at);
        // Swap both meshes before releasing pieces into the physics world.
        h.Bake();
        foreach(var panel in roomPanels)FallGroup(h,new List<Piece>{panel},0,true);
        ChangedGround(h);
    }
}
