using System.Text.Json;
using static BuildingGeometry67;

static partial class Program
{
    // Tests authored geometry and original packed collision cells, not Unity PhysX.
    static void DistrictRefits(string file,int map)
    {
        var rooms=DistrictRooms(map);
        const int n=1089;
        using var rd=new SectorReader67(File.OpenRead(file),false,(_,_)=>{});
        rd.Header(map,n);
        var elevations=new short[n*n];
        rd.Heights(elevations);rd.Block(n*n*3);
        var road=rd.Block(n*n);rd.Block(1280*1024);
        rd.Group(2);rd.Group(2);var stations=rd.Group(3);rd.Group(6);
        rd.Group(6);var objectives=rd.Group(6);rd.Group(4);rd.Atlas();
        var near=new List<(float x,float y,float z,int kind)>[rooms.Length];
        for(int i=0;i<near.Length;i++)near[i]=new();
        while(rd.ReadTile(out var tile)){
            if(tile.solid>0)rd.Contacts(tile.solid);
            if(tile.runs==0)continue;
            var raw=rd.Runs(tile.runs);
            if(tile.scale!=.25f)continue;
            for(int i=0;i<rooms.Length;i++){
                var room=rooms[i];
                if(!room.Overlaps(tile.x,tile.y,tile.z,tile.x+16,tile.y+16,tile.z+16))continue;
                var cut=FilterRuns(rooms,raw,tile.x,tile.y,tile.z,1UL<<i);
                for(int j=0;j<raw.Length;j+=6){
                    float wx=tile.x+(raw[j]+.5f)*.25f,wy=tile.y+(raw[j+1]+.5f)*.25f;
                    if(wx<room.Left-.5f||wx>room.Right+.5f||wy<room.ground-.21f||wy>room.ground+6.5f)continue;
                    int type=raw[j+5]>>4;
                    ushort code=(ushort)(raw[j+4]|raw[j+5]<<8);
                    for(int k=0;k<raw[j+3];k++){
                        float wz=tile.z+(raw[j+2]+k+.5f)*.25f;
                        if(wz<room.South-1.39f||wz>room.North+1.39f)continue;
                        bool cleared=room.Replaces(wx,wy,wz,type);
                        int index=VoxelSupport67.Index(raw[j],raw[j+1],raw[j+2]+k);
                        Require(VoxelSupport67.ColdCell(cut,index)==(cleared?0:code),"changed stock outside the declared refit");
                        if(!cleared)near[i].Add((wx,wy,wz,type));
                    }
                }
            }
        }
        rd.Finish();
        int defaultSafe=0;var floors=0;var exits=0;
        var layout=JsonDocument.Parse(File.ReadAllText(Path.Combine("Assets","Resources","Tide","Routes.json"))).RootElement.GetProperty("regions")[map];
        for(int i=0;i<rooms.Length;i++){
            var r=rooms[i];var model=RoomLayout(r);var core=model.Where(p=>p.role==Role.Core).ToList();
            Require(r.entries!=0&&r.levels is 1 or 2&&model.Count>20&&
                model.All(p=>p.w>0&&p.h>0&&p.d>0),"invalid room layout "+r.name);
            var errors=new HashSet<string>();
            bool Fits(float x,float y,float z,IEnumerable<Box> solids,float step=0){
                const float radius=.322f;
                foreach(var p in solids){
                    if(!p.solid||p.y+p.h*.5f<=y+step+.013f||p.y-p.h*.5f>=y+1.87f)continue;
                    float dx=Math.Max(0,Math.Abs(x-p.x)-p.w*.5f),dz=Math.Max(0,Math.Abs(z-p.z)-p.d*.5f);
                    if(dx*dx+dz*dz<radius*radius){errors.Add($"authored {p.finish} at {p.x:F2},{p.y:F2},{p.z:F2}");return false;}
                }
                foreach(var p in near[i]){
                    if(p.y+.125f<=r.ground+y+step+.014f||p.y-.125f>=r.ground+y+1.87f)continue;
                    float dx=Math.Max(0,Math.Abs(r.x+x-p.x)-.125f),dz=Math.Max(0,Math.Abs(r.z+z-p.z)-.125f);
                    if(dx*dx+dz*dz<radius*radius){errors.Add($"original finish {p.kind} at {p.x:F2},{p.y:F2},{p.z:F2}");return false;}
                }
                return true;
            }
            foreach(int sign in new[]{-1,1}){
                if(!r.Opens(sign))continue;
                for(int j=0;j<=20;j++){
                    float z=sign*(r.depth*.5f+.69f)*(1-j/20f);
                    Fits(0,.055f,z,model);Fits(0,.055f,z,core);
                }
                exits++;
            }
            if(r.levels==2){
                for(int j=0;j<=16;j++){
                    float z=StairBottom+StairRun*(j+.45f)/16;
                    float y=Math.Min(Storey,(j+1)*StepRise);
                    Fits(StairX,y,z,model,.21f);Fits(StairX,y,z,core,.21f);
                }
                floors++;
            }
            // Hard exclusions are also evaluated by the loader against live
            // service stations and edited profiles. Report counts per stock mode.
            bool overlaps(float x,float z,float padX,float padZ)=>
                Math.Abs(x-r.x)<r.width*.5+padX&&Math.Abs(z-r.z)<r.depth*.5+padZ;
            bool occupied=stations.Any(x=>overlaps(x[0],x[1],7.5f,7.7f))||
                objectives.Any(x=>x[3]<32&&overlaps(x[0],x[1],x[4]+.45f,x[5]+.6f));
            // A new wall cannot be placed on a surveyed road pixel.
            for(int x=(int)Math.Ceiling(r.Left);x<=Math.Floor(r.Right);x++)
            for(int z=(int)Math.Ceiling(r.South);z<=Math.Floor(r.North);z++)
                if(road[x+544+(z+544)*n]!=0)occupied=true;
            foreach(var p in layout.GetProperty("conquest").GetProperty("points").EnumerateArray()){
                if(overlaps(p.GetProperty("x").GetSingle(),p.GetProperty("z").GetSingle(),1.7f,2.25f))occupied=true;
                var spawn=p.GetProperty("spawns");
                for(int j=0;j<spawn.GetArrayLength();j+=2)
                    if(overlaps(spawn[j].GetSingle(),spawn[j+1].GetSingle(),.68f,.86f))occupied=true;
            }
            Require(errors.Count==0,$"blocked {r.name}: {string.Join("; ",errors.Take(6))}");
            if(occupied)Console.WriteLine($"RESERVED {r.name}");
            if(!occupied)defaultSafe++;
        }
        Require(defaultSafe>rooms.Length*3/4,"most surveyed rooms must be usable in stock conquest");
        Console.WriteLine($"PASS district refits map={map} candidates={rooms.Length} two-storey={floors} usable doors={exits} clear of stock objectives/road/stations={defaultSafe}");
    }
}
