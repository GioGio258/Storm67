using System;
using System.Collections.Generic;
using static BuildingGeometry67;

// This is the assembled load plan, not just the survey catalog. Every consumer
// sees the same admitted rooms. In particular, the legacy B count is never a
// loop bound for new rooms and excluded sites cannot cut the original district.
internal sealed class DistrictActivation67
{
    readonly Room[] active;
    internal IReadOnlyList<Room> Rooms=>active;
    internal int Count=>active.Length;
    readonly Dictionary<(int,int,int),Room[]> tiles=new Dictionary<(int,int,int),Room[]>();
    internal int IndexedTiles=>tiles.Count;

    internal DistrictActivation67(int map,Predicate<Room> admission,Func<Room,Room> dress=null){
        var accepted=new List<Room>();
        void Admit(Room[] catalog){
            foreach(var room in catalog){
                // Retain the existing loading shed south of B. Narrowing the
                // road freed its front metre, not a site for another building.
                if(map==0&&Inside(room,130f,153.5f,7.5f,4.75f))continue;
                if(admission(room))accepted.Add(dress==null?room:dress(room));
            }
        }
        if(map==0)Admit(WakeRooms);
        Admit(DistrictRooms(map));
        active=accepted.ToArray();
        var index=new Dictionary<(int,int,int),List<Room>>();
        foreach(var r in active){
            int x0=Tile(r.Left-.25f,320), x1=Tile(r.Right+.25f,320);
            int z0=Tile(r.South-1.25f,256), z1=Tile(r.North+1.25f,256);
            int y0=Tile(r.ground-.21f,8), y1=Tile(r.ground+r.levels*Storey+.78f,8);
            for(int x=x0;x<=x1;x++)for(int y=y0;y<=y1;y++)for(int z=z0;z<=z1;z++){
                var key=(x,y,z);
                if(!index.TryGetValue(key,out var local))index[key]=local=new List<Room>(2);
                local.Add(r);
            }
        }
        foreach(var entry in index){
            if(entry.Value.Count>64)throw new InvalidOperationException("District tile mask capacity");
            tiles.Add(entry.Key,entry.Value.ToArray());
        }
    }
    static int Tile(float v,int offset)=>(int)Math.Floor((v+offset)/16);
    internal byte[] Filter(byte[] source,float x,float y,float z,float scale){
        if(scale!=.25f||!tiles.TryGetValue((Tile(x,320),Tile(y,8),Tile(z,256)),out var local))return source;
        ulong mask=local.Length==64?ulong.MaxValue:(1UL<<local.Length)-1;
        return FilterRuns(local,source,x,y,z,mask);
    }

    internal static bool Inside(Room room,float x,float z,float extraX,float extraZ)=>
        Math.Abs(x-room.x)<room.width*.5f+extraX&&Math.Abs(z-room.z)<room.depth*.5f+extraZ;
    internal bool Foundation(float x,float z,float extra){
        foreach(var room in active)if(Inside(room,x,z,extra,extra))return true;
        return false;
    }
    internal void Build(Action<Room,List<Box>> place){
        foreach(var r in active)place(r,RoomLayout(r));
    }
}
