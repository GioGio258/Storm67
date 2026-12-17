using System.Collections.Generic;
using UnityEngine;
using static Clay;
using static UnityEngine.Mathf;
using static BuildingGeometry67;

public partial class Frontline
{
    bool[] useWakeRooms;
    readonly List<Shell> wakeRooms=new List<Shell>(WakeRooms.Length);
    static readonly Matter[] roomMatter={
        Matter.Masonry,Matter.Frame,Matter.Masonry,Matter.Glass,Matter.Timber,
        Matter.Steel,Matter.Tile,Matter.Plaster,Matter.Glass
    };
    // Activate only on the original Wake survey. Existing local edits at these
    // coordinates retain their old foundation/voxel layout.
    void SurveyWakeRooms(){
        if(arena!=0)return;
        useWakeRooms=new bool[WakeRooms.Length];
        for(int i=0;i<WakeRooms.Length;i++){
            var room=WakeRooms[i];
            bool clear=true;
            if(Applied)foreach(var edit in profile.parts){
                if(edit.map!=0||edit.lot!=DistrictBrush)continue;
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
            if(Applied&&clear&&profile.wake.Length!=0)
                for(int x=FloorToInt(room.Left);x<=CeilToInt(room.Right)&&clear;x++)
                for(int z=FloorToInt(room.South);z<=CeilToInt(room.North);z++)
                    if(Abs(Soil(x,z)-Soil(room.x,room.z))>.31f||Abs(Soil(x,z)-5.22f)>.43f){clear=false;break;}
            useWakeRooms[i]=clear;
        }
    }

    // Expand only a touched run, not a complete 64³ grid. The filtered runs
    // feed the same contact and draw mesh used for ordinary district edits.
    byte[] RemoveSurveyFittings(Facade tile,byte[] source){
        if(useWakeRooms==null||tile.scale!=.25f)return source;
        int overlaps=0;
        var p=tile.origin;var q=p+Vector3.one*16;
        for(int j=0;j<useWakeRooms.Length;j++)
            if(useWakeRooms[j]&&WakeRooms[j].Overlaps(p.x,p.y,p.z,q.x,q.y,q.z))overlaps|=1<<j;
        if(overlaps==0)return source;
        return FilterRuns(source,p.x,p.y,p.z,overlaps);
    }

    void BuildWakeRooms(){
        if(useWakeRooms==null)return;
        for(int i=0;i<WakeRooms.Length;i++){
            if(!useWakeRooms[i])continue;
            var room=WakeRooms[i];
            var at=AtGround(room.x,room.z);
            var h=new Shell(at,room.width,room.depth,2,5,0,room.name,blocks.Count){
                gameFrame=true,resistance=.46f,guarded=true};
            foreach(var b in RoomLayout(room)){
                h.Floor(b.level);
                h.Block(V(b.x,b.y,b.z),V(b.w,b.h,b.d),C(b.tint,b.alpha),roomMatter[(int)b.finish],b.solid);
                h.pieces[h.pieces.Count-1].role=b.role;h.pieces[h.pieces.Count-1].assembly=b.group;
            }
            h.Bake();wakeRooms.Add(h);blocks.Add(h);
        }
        Debug.Log("S67_HANGAR restored_rooms="+wakeRooms.Count);
    }

    bool WakeRoomFoundation(Vector3 p,float extra){
        if(useWakeRooms==null)return false;
        for(int i=0;i<WakeRooms.Length;i++){
            if(!useWakeRooms[i])continue;
            var r=WakeRooms[i];
            if(Abs(p.x-r.x)<r.width*.5f+extra&&Abs(p.z-r.z)<r.depth*.5f+extra)return true;
        }
        return false;
    }

    static Role NativeRole(Vector3 p,int finish,bool authored)=>arena==0&&!authored?Hangar(p.x,p.y,p.z,finish):Role.Stock;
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
