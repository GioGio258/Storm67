using System.Text.Json;
using static BuildingGeometry67;

static partial class Program
{
    static void RoadsideCrushing()
    {
        foreach(float distance in new[]{0f,.00001f,.001f,.05f,1f})
            Require(CanCrushRoadside(true,true,distance),"remaining throttle clears road props at every speed");
        Require(CanCrushRoadside(true,false,.00001f)&&!CanCrushRoadside(true,false,0)&&!CanCrushRoadside(false,true,19),
            "creeping ground rigs may crush; parked rigs and aircraft may not");
        Require(new[]{"Marker","Reel","Case","Barrel"}.All(IsCrushableRoadside)&&
            !(new[]{"ObjectiveDoor67","LiveOak","BridgeDeck","Core","Unit"}.Any(IsCrushableRoadside)),
            "only registered roadside scenery qualifies by prop kind");
        Require(CrushableContact(0,.2f,.8f)&&CrushableContact(.05f,.2f,.9f)&&
            !CrushableContact(0,.2f,-.7f)&&!CrushableContact(.23f,.2f,1),
            "crushing works at initial contact but not behind a solid blocker or retreating hull");
        Console.WriteLine("PASS roadside crushing: moving/zero-throttle distinction, hard blockers and object types");
    }

    static void CrossTileSupport()
    {
        var voxels = new Dictionary<long, ushort>();
        var cut = new HashSet<long>();
        var drops = new HashSet<long>();
        var blocked = new HashSet<(long,long)>();
        var scan = new VoxelSupport67();
        ushort Get(long a) => voxels.TryGetValue(a, out ushort b) ? b : VoxelSupport67.NoCell;
        bool Bond(long a, int face, long b) => VoxelSupport67.Beyond(a,face)==b&&!blocked.Contains((a,b));
        void Drop(IReadOnlyList<long> group)
        {
            foreach (long id in group) Require(drops.Add(id), "drop twice in the same event");
        }
        long Cell(int x,int y,int z=63)=>VoxelSupport67.Key(x,y,z);
        const ushort solid=VoxelSupport67.Present, anchor=VoxelSupport67.Grounded;
        // Corner of four chunks: a fixed pier on one tile supports a beam
        // above y=64 and across both horizontal seams.
        for(int x=61;x<=68;x++){
            voxels.Add(Cell(x,64),solid);voxels.Add(Cell(x,64,64),solid);
        }
        for(int y=59;y<=63;y++)voxels.Add(Cell(61,y),y==59?anchor:solid);
        cut.Add(Cell(63,64,62));
        Require(scan.Scan(cut,Get,Bond,Drop)==0,"an intact cross-tile roof stays supported");
        cut.Clear();
        voxels.Remove(Cell(61,63));cut.Add(Cell(61,63));
        Require(scan.Scan(cut,Get,Bond,Drop)==16&&drops.Count==16&&drops.Contains(Cell(68,64,64)),
            "a fully detached seam cannot serve as a foundation");
        voxels.Add(Cell(61,63),solid);
        blocked.Add((Cell(61,63),Cell(61,64)));blocked.Add((Cell(61,64),Cell(61,63)));
        drops.Clear();
        Require(scan.Scan(cut,Get,Bond,Drop)==16,"non-touching chipped faces cannot hold a fragment up");
        drops.Clear();
        Require(scan.Scan(cut,Get,Bond,Drop,3,2)==0&&drops.Count==0,"budget uncertainty cannot cause fake collapse");
        blocked.Clear();
        drops.Clear();
        Require(scan.Scan(cut,Get,Bond,Drop)==0,"a fresh bounded pass is not poisoned by the old budget");
        for(int x=0;x<12;x++){
            long p=Cell(4,4,x);
            for(int f=0;f<6;f++){
                long q=VoxelSupport67.Beyond(p,f);if(q<0)continue;
                Require(VoxelSupport67.Beyond(q,f^1)==p,"cell face reversal");
            }
        }
        Console.WriteLine("PASS voxel support: anchored/non-anchored 4-chunk assembly, broken faces, budget, seam addresses");
    }

    static void WakeArchitecture(string path,string routesPath)
    {
        using var input=File.OpenRead(path);
        using var reader=new SectorReader67(input,false,(_,_)=>{});
        const int side=1089,cells=side*side;
        reader.Header(0,side);
        var height=new short[cells];
        reader.Heights(height);
        reader.Block(3*cells);
        reader.Block(cells);
        reader.Block(1280*1024);
        var groups=new[]{reader.Group(2),reader.Group(2),reader.Group(3),reader.Group(6),reader.Group(6),reader.Group(6),reader.Group(4)};
        reader.Atlas();
        float Soil(float x,float z) {
            int dx=(int)MathF.Floor(x),dz=(int)MathF.Floor(z),k=dx+544+side*(dz+544);
            float a=x-dx,b=z-dz;
            return .01f*((height[k]+a*(height[k+1]-height[k]))*(1-b)+(height[k+side]+a*(height[k+side+1]-height[k+side]))*b);
        }
        var imported=new Dictionary<(float,float,float),int>(200000);
        int[] replacements=new int[WakeRooms.Length];
        int modified=0,retained=0;
        int[] hangar=new int[5];
        while(reader.ReadTile(out var t)){
            if(t.solid>0)reader.Contacts(t.solid);
            if(t.runs==0)continue;
            var stock=reader.Runs(t.runs);
            if(t.scale!=.25f||t.x+16<187||t.x>251||t.y+16<4||t.y>=25||t.z+16< -64||t.z> -26)continue;
            int mask=(1<<WakeRooms.Length)-1;
            var edited=FilterRuns(stock,t.x,t.y,t.z,mask);
            var keepWorkshop=FilterRuns(stock,t.x,t.y,t.z,mask^1);
            if(!ReferenceEquals(stock,edited))modified++;
            for(int i=0;i<stock.Length;i+=6){
                int finish=stock[i+5]>>4;
                float x=t.x+(stock[i]+.5f)*.25f,y=t.y+(stock[i+1]+.5f)*.25f;
                if(x<189||x>250||y<4.85f||y>24)continue;
                for(int j=0;j<stock[i+3];j++){
                    float z=t.z+(stock[i+2]+j+.5f)*.25f;
                    if(z< -64||z> -27)continue;
                    int local=VoxelSupport67.Index(stock[i],stock[i+1],stock[i+2]+j);
                    ushort code=(ushort)(stock[i+4]|stock[i+5]<<8);
                    Require(VoxelSupport67.ColdCell(stock,local)==code,"stock run lookup mismatch");
                    int owner=Array.FindIndex(WakeRooms,b=>b.Replaces(x,y,z,finish));
                    var filtered=VoxelSupport67.ColdCell(edited,local);
                    if(owner>=0){
                        Require(filtered==0,"room was not clipped");
                        replacements[owner]++;
                        if(owner==0)Require(VoxelSupport67.ColdCell(keepWorkshop,local)==code,"opt-out reused the original workshop");
                        continue;
                    }
                    Require(filtered==code,"neighboring stock voxel lost");
                    imported[(x,y,z)]=finish;
                    hangar[(int)Hangar(x,y,z,finish)]++;
                    retained++;
                }
            }
        }
        reader.Finish();
        Require(modified>=8&&modified<=19&&replacements.All(x=>x>150),"room survey is not what the original map contains");
        Require(retained>70000&&hangar[(int)Role.Core]>58000&&hangar[(int)Role.UpperPanel]>1700&&
            hangar[(int)Role.GroundPanel]>40&&hangar[(int)Role.Fixture]>3500,"hangar frame and opening groups are distinct");
        var data=JsonDocument.Parse(File.ReadAllText(routesPath)).RootElement.GetProperty("regions")[0];
        var flag=data.GetProperty("conquest").GetProperty("points").EnumerateArray().Single(f=>f.GetProperty("name").GetString()=="一号机库");
        Require(flag.GetProperty("id").GetString()=="C"&&Math.Abs(flag.GetProperty("x").GetSingle()-228)<2.1f,"current hangar flag and position");
        Require(groups[2].Length==0&&groups[3].Length==5,"no numbered stations and all road bridges retained");
        var markers=new List<(float x,float z)>();
        foreach(string mode in new[]{"conquest","breakthrough"}){
            foreach(var point in data.GetProperty(mode).GetProperty("points").EnumerateArray()){
                markers.Add((point.GetProperty("x").GetSingle(),point.GetProperty("z").GetSingle()));
                var spawns=point.GetProperty("spawns");
                for(int i=0;i<spawns.GetArrayLength();i+=2)markers.Add((spawns[i].GetSingle(),spawns[i+1].GetSingle()));
            }
        }
        foreach(var room in WakeRooms){
            float y=Soil(room.x,room.z),a=room.width*.5f,b=room.depth*.5f;
            Require(y>5&&y<5.35f,"room foundation height");
            Require(!markers.Any(p=>Math.Abs(p.x-room.x)<a+.42f&&Math.Abs(p.z-room.z)<b+.42f),"room touches a flag or approved spawn point");
            var pristine=RoomLayout(room);
            Require(pristine.All(v=>v.w>0&&v.h>0&&v.d>0),"degenerate box in the room");
            var after=pristine.Where(v=>v.role==Role.Core).ToList();
            Require(after.Count>20&&pristine.Count>after.Count&&pristine.Any(v=>v.role==Role.GroundPanel)&&
                pristine.Any(v=>v.role==Role.UpperPanel)&&pristine.Any(v=>v.role==Role.Fixture),"room's staged damage groups");
            Require(pristine.Where(v=>v.group>0).GroupBy(v=>v.group).All(g=>g.Select(v=>v.level).Distinct().Count()==1),
                "one removal should not empty other floors");
            bool Occupied(IEnumerable<Box> model,float x,float atY,float z,float climb=0)
            {
                const float cap=.322f,body=1.86f;
                foreach(var q in model){
                    if(!q.solid||q.y+q.h*.5f<atY+climb+.016f||q.y-q.h*.5f>atY+body)continue;
                    float dx=Math.Max(0,Math.Abs(x-q.x)-q.w*.5f),dz=Math.Max(0,Math.Abs(z-q.z)-q.d*.5f);
                    if(dx*dx+dz*dz<cap*cap)return true;
                }
                return false;
            }
            void Walk(IEnumerable<Box> model,float ax,float ay,float az,float bx,float by,float bz,float step){
                for(int i=0;i<=32;i++){
                    float t=i/32f,x=ax+(bx-ax)*t,h=ay+(by-ay)*t,z=az+(bz-az)*t;
                    Require(!Occupied(model,x,h,z,step),$"{room.name}: blocked room route x={x:F2} y={h:F2} z={z:F2}");
                    float wx=x+room.x,wy=y+h,wz=z+room.z;
                    for(int ix=(int)MathF.Floor((wx-.452f)*4);ix<=(int)MathF.Floor((wx+.452f)*4);ix++)
                    for(int iy=(int)MathF.Floor((wy+step+.017f)*4);iy<=(int)MathF.Floor((wy+1.86f)*4);iy++)
                    for(int iz=(int)MathF.Floor((wz-.452f)*4);iz<=(int)MathF.Floor((wz+.452f)*4);iz++){
                        var p=((ix+.5f)*.25f,(iy+.5f)*.25f,(iz+.5f)*.25f);
                        if(!imported.ContainsKey(p))continue;
                        float dx=Math.Max(0,Math.Abs(p.Item1-wx)-.125f),dz=Math.Max(0,Math.Abs(p.Item3-wz)-.125f);
                        Require(dx*dx+dz*dz>=.322f*.322f,$"{room.name}: retained stock voxels block a route at {p}");
                    }
                }
            }
            // Match the first-person radius, step allowance and headroom,
            // including the old voxel geometry immediately outside the doors.
            foreach(var model in new[]{pristine,after}){
                Walk(model,0,.04f,-b-.7f,0,.04f,StairBottom-.42f,0);
                Walk(model,0,.04f,b+.7f,0,.04f,b-.52f,0);
                Walk(model,0,.04f,StairBottom-.42f,StairX,.04f,StairBottom-.42f,0);
                Walk(model,StairX,.04f,StairBottom,StairX,Storey,StairHead-.07f,.39f);
                Walk(model,StairX,Storey,StairHead-.07f,StairX,Storey,StairHead+.67f,.04f);
                Walk(model,StairX,Storey,StairHead+.67f,-.45f,Storey,StairHead+.67f,.04f);
            }
            Require(Occupied(after,0,Storey+.01f,b-.106f)&&
                Occupied(after,a-.1f,.055f,-b*.6f),"a defensible section of permanent wall is still solid");
            Require(Occupied(pristine,a-.125f,.055f,0)&&!Occupied(after,a-.125f,.055f,0),"ground side panel really opens up");
            Console.WriteLine($"PASS {room.name}: 2 open entrances, walk/loft/collision before+after and {replacements[Array.IndexOf(WakeRooms,room)]} replaced survey cells");
        }
        Require(groups[3].All(span=>span[4]>7&&span[5]==4),"use original five traversable deck spans");
        Console.WriteLine($"PASS Wake survey: {modified} changed tiles, {retained} preserved nearby cells, {string.Join("/",hangar)} role counts");
        // Optional component rendering input for local artists; not required to run tests.
        if(Environment.GetEnvironmentVariable("S67_EXPORT_ROOM_BOXES") is string output){
            var room=WakeRooms[0];
            var model=RoomLayout(room).Select(v=>new{v.x,v.y,v.z,v.w,v.h,v.d, v.tint,v.alpha,v.solid,role=v.role.ToString()});
            File.WriteAllText(output,JsonSerializer.Serialize(model));
        }
    }
}
