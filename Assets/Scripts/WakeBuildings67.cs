using System.Collections.Generic;
using UnityEngine;
using static Clay;
using static UnityEngine.Mathf;
using static BuildingGeometry67;

public partial class Frontline
{
    DistrictActivation67 buildingSurvey;
    readonly List<Shell> districtRooms=new List<Shell>();
    readonly List<Shell> wakeRooms=new List<Shell>(WakeRooms.Length);
    static readonly Matter[] roomMatter={
        Matter.Masonry,Matter.Frame,Matter.Masonry,Matter.Glass,Matter.Timber,
        Matter.Steel,Matter.Tile,Matter.Plaster,Matter.Glass
    };
    // Apply both map catalogs through one admission plan before altering scenery.
    void SurveyWakeRooms(){
        buildingSurvey=new DistrictActivation67(arena,AdmitSurveyRoom,r=>r.OriginalHangar?r:r.Dress(NearbyReferenceUse(r.x,r.z)));
        IndexSurveyedFacades();
    }
    bool AdmitSurveyRoom(Room room){
        if(SitePalaceAt(room.x,room.z,Max(room.width,room.depth)*.58f))return false;
        if(StripVenues){
            foreach(var x in new[]{room.Left,room.x,room.Right})
            foreach(var z in new[]{room.South,room.z,room.North})
                if(LobbyCut(x,room.ground+1,z)||RotundaReserve(x,z))return false;
        }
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
        return clear;
    }

    bool FitsOriginalDistrict(Room room){
        if(Abs(Soil(room.x,room.z)-room.ground)>.52f)return false;
        bool Close(float x,float z,float dx,float dz)=>
            DistrictActivation67.Inside(room,x,z,dx,dz);
        if(InRestoredRoom(room.x,room.z,.5f*Sqrt(room.width*room.width+room.depth*room.depth)))return false;
        foreach(var o in StripVenues?protectedPads:objectives)if(Close(o[0],o[1],o[4]+.45f,o[5]+.6f))return false;
        foreach(var o in garages)if(Close(o[0],o[1],3.5f,4.1f))return false;
        foreach(var f in BuildingSites67){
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
    byte[] RemoveSurveyFittings(Facade tile,byte[] source)
        =>buildingSurvey?.Filter(source,tile.origin.x,tile.origin.y,tile.origin.z,tile.scale)??source;

    void BuildWakeRooms(){
        FitRestoredDoors67();
        buildingSurvey?.Build((room,boxes)=>{
            var at=AtGround(room.x,room.z);
            var h=new Shell(at,room.width,room.depth,room.levels,5,0,room.name,blocks.Count){
                gameFrame=true,resistance=.46f,guarded=true};
            foreach(var b in boxes){
                h.Floor(b.level);
                h.Block(V(b.x,b.y,b.z),V(b.w,b.h,b.d),C(b.tint,b.alpha),roomMatter[(int)b.finish],b.solid);
                h.pieces[h.pieces.Count-1].role=b.role;h.pieces[h.pieces.Count-1].assembly=b.group;
            }
            h.Bake();SiteRoomDoors(room,at,h);
            if(room.OriginalHangar)wakeRooms.Add(h);else districtRooms.Add(h);blocks.Add(h);
        });
        Debug.Log("S67_ARCH_DISTRICT map="+SectorKey+" hangar="+wakeRooms.Count+" retrofits="+districtRooms.Count);
    }

    bool WakeRoomFoundation(Vector3 p,float extra)=>buildingSurvey?.Foundation(p.x,p.z,extra)??false;

    static Role NativeRole(Vector3 p,int finish,bool authored){
        if(authored)return Role.Stock;
        if(arena==0){
            var hangar=Hangar(p.x,p.y,p.z,finish);
            if(hangar!=Role.Stock)return hangar;
        }
        return region?.DistrictFacadeRole(p,finish)??Role.Stock;
    }
    readonly Dictionary<Vector3Int,List<Room>> nearbyRooms=new Dictionary<Vector3Int,List<Room>>();
    void IndexSurveyedFacades(){
        nearbyRooms.Clear();
        foreach(var r in buildingSurvey.Rooms){
            if(r.OriginalHangar)continue;
            var lo=PlanTile(V(r.Left-1.6f,r.ground-.09f,r.South-1.6f));
            var hi=PlanTile(V(r.Right+1.6f,r.ground+r.levels*Storey+.42f,r.North+1.6f));
            for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++)for(int z=lo.z;z<=hi.z;z++){
                var k=new Vector3Int(x,y,z);
                if(!nearbyRooms.TryGetValue(k,out var list))nearbyRooms[k]=list=new List<Room>(2);
                list.Add(r);
            }
        }
    }
    Role DistrictFacadeRole(Vector3 p,int finish){
        if(finish==0||finish==1||finish==10||finish==11||!nearbyRooms.TryGetValue(PlanTile(p),out var list))return Role.Stock;
        foreach(var r in list){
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
