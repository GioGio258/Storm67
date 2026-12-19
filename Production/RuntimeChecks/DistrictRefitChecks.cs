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
        rd.Group(6);var objectives=rd.Group(6);var depots=rd.Group(4);rd.Atlas();
        var layout=JsonDocument.Parse(File.ReadAllText(Path.Combine("Assets","Resources","Tide","Routes.json"))).RootElement.GetProperty("regions")[map];
        bool Reserved(Room r,bool advanced){
            bool overlaps(float x,float z,float dx,float dz)=>DistrictActivation67.Inside(r,x,z,dx,dz);
            if(stations.Any(h=>overlaps(h[0],h[1],7.5f,7.7f))||
                objectives.Any(h=>(h[3]>=32)==advanced&&overlaps(h[0],h[1],h[4]+.45f,h[5]+.6f)))return true;
            for(int x=(int)Math.Ceiling(r.Left);x<=Math.Floor(r.Right);x++)
            for(int z=(int)Math.Ceiling(r.South);z<=Math.Floor(r.North);z++)
                if(road[x+544+(z+544)*n]!=0)return true;
            var flags=layout.GetProperty(advanced?"breakthrough":"conquest").GetProperty("points");
            foreach(var p in flags.EnumerateArray()){
                if(overlaps(p.GetProperty("x").GetSingle(),p.GetProperty("z").GetSingle(),1.7f,2.25f))return true;
                var spawn=p.GetProperty("spawns");
                for(int j=0;j<spawn.GetArrayLength();j+=2)
                    if(overlaps(spawn[j].GetSingle(),spawn[j+1].GetSingle(),.68f,.86f))return true;
            }
            return false;
        }
        bool Admit(Room r,bool advanced)=>r.OriginalHangar||!Reserved(r,advanced) &&
            !depots.Any(o=>(o[3]<3||(o[3]>=5)==advanced)&&DistrictActivation67.Inside(r,o[0],o[1],3.5f,4.1f));
        // Exercise edits and opt-out on the full historical insert set,
        // including dormant rooms. The shipped floor tests below also
        // take the new main halls and their entrance aprons into account.
        var plan=new DistrictActivation67(map,r=>Admit(r,false));
        var breakthrough=new DistrictActivation67(map,r=>Admit(r,true));
        int accepted=0;
        var built=new Dictionary<string,List<Box>>();
        plan.Build((r,boxes)=>{
            Require(plan.Foundation(r.x,r.z,0)&&Admit(r,false),"built inadmissible parcel "+r.name);
            built.Add(r.name,boxes);
            if(!r.OriginalHangar)accepted++;
        });
        Require(accepted>5&&breakthrough.Rooms.Count(r=>!r.OriginalHangar)>5&&built.Count==plan.Count,
            "production plan stopped applying rooms after the hangar prefix");
        Require(rooms.Skip(5).Any(r=>built.ContainsKey(r.name))&&
            rooms.Where(r=>Reserved(r,false)).All(r=>!built.ContainsKey(r.name)),
            "later room was not built or a reserved room was built");
        // Pick an occupied survey volume, not an already-empty upper lobby.
        var later=rooms.Skip(5).Single(r=>r.name==(map==0?"南岸航材库":"东街北楼"));
        Require(built.ContainsKey(later.name),"stock plan skipped the late regression fixture");
        var optedOut=new DistrictActivation67(map,r=>Admit(r,false)&&r.name!=later.name);
        Require(optedOut.Count+1==plan.Count&&!optedOut.Foundation(later.x,later.z,0),"local opt-out kept a foundation");
        var planned=plan.Rooms.ToArray();
        foreach(var r in planned)foreach(var other in planned)
            if(r.name!=other.name)
                Require(!r.Overlaps(other.Left-.25f,other.ground-.21f,other.South-1.25f,
                    other.Right+.25f,other.ground+other.levels*Storey+.78f,other.North+1.25f),
                    $"room or door apron overlaps {r.name} / {other.name}");
        var changedTiles=0;
        int retained=0,removed=0,optOutPreserved=0;
        var touchedStock=new HashSet<string>();
        var near=new List<(float x,float y,float z,int kind)>[rooms.Length];
        for(int i=0;i<near.Length;i++)near[i]=new();
        while(rd.ReadTile(out var tile)){
            if(tile.solid>0)rd.Contacts(tile.solid);
            if(tile.runs==0)continue;
            var raw=rd.Runs(tile.runs);
            if(tile.scale!=.25f)continue;
            var applied=plan.Filter(raw,tile.x,tile.y,tile.z,tile.scale);
            var excluded=optedOut.Filter(raw,tile.x,tile.y,tile.z,tile.scale);
            if(!ReferenceEquals(raw,applied))changedTiles++;
            if(!ReferenceEquals(raw,applied)||!ReferenceEquals(raw,excluded)){
                var owners=plan.Rooms.Where(r=>r.Overlaps(tile.x,tile.y,tile.z,tile.x+16,tile.y+16,tile.z+16)).ToArray();
                for(int j=0;j<raw.Length;j+=6){
                    int type=raw[j+5]>>4;
                    float x=tile.x+(raw[j]+.5f)*.25f,y=tile.y+(raw[j+1]+.5f)*.25f;
                    ushort color=(ushort)(raw[j+4]|raw[j+5]<<8);
                    for(int k=0;k<raw[j+3];k++){
                        float z=tile.z+(raw[j+2]+k+.5f)*.25f;
                        int id=VoxelSupport67.Index(raw[j],raw[j+1],raw[j+2]+k);
                        bool cut=false,opt=false,late=false;
                        foreach(var owner in owners)if(owner.Replaces(x,y,z,type)){
                            cut=true;touchedStock.Add(owner.name);
                            if(owner.name==later.name)late=true;else opt=true;
                        }
                        Require(VoxelSupport67.ColdCell(applied,id)==(cut?0:color),"active batch modified unexpected source voxel");
                        Require(VoxelSupport67.ColdCell(excluded,id)==(opt?0:color),"keeping a late site changed original map content");
                        if(cut)removed++;else retained++;
                        if(late&&!opt)optOutPreserved++;
                    }
                }
            }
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
        Require(optOutPreserved>0&&touchedStock.Count>5&&changedTiles>5&&
            changedTiles<=plan.IndexedTiles&&plan.IndexedTiles<140&&retained>0&&removed>0,
            $"activation bounds map={map} late={optOutPreserved} tiles={changedTiles}/{plan.IndexedTiles} rooms={touchedStock.Count}");
        Console.WriteLine($"PASS insert filter stress map={map} conquest={accepted} breakthrough={breakthrough.Rooms.Count(r=>!r.OriginalHangar)} changed={changedTiles}/{plan.IndexedTiles} source cells removed={removed} retained={retained} later opt-out={later.name}:{optOutPreserved}");
        int defaultSafe=0;var floors=0;var exits=0;
        float Ground(float x,float z){
            int a=(int)Math.Floor(x),b=(int)Math.Floor(z);
            float u=x-a,v=z-b;
            int j=a+544+(b+544)*n;
            return ((elevations[j]*(1-u)+elevations[j+1]*u)*(1-v)+
                (elevations[j+n]*(1-u)+elevations[j+n+1]*u)*v)*.01f;
        }
        var fileName=map==0?"WakePassages.json":"StripPassages.json";
        using var aisles=JsonDocument.Parse(File.ReadAllText(Path.Combine("Assets","Resources","Tide",fileName)));
        var bays=aisles.RootElement.GetProperty("bays");
        Require(bays.GetArrayLength()==(map==0?30:47),"full interior route inventory");
        bool ReplacedByHall(Room room){
            float margin=.5f*MathF.Sqrt(room.width*room.width+room.depth*room.depth);
            if(map==0&&room.x> -86-margin&&room.x< -49+margin&&room.z>184-margin&&room.z<218+margin)return true;
            foreach(var bay in bays.EnumerateArray()){
                float F(string key)=>bay.GetProperty(key).GetSingle();
                float dx=room.x-F("x"),dz=room.z-F("z"),yaw=F("angle")*(MathF.PI/180);
                float u=Math.Abs(dx*MathF.Cos(yaw)+dz*MathF.Sin(yaw));
                float v=Math.Abs(dx*MathF.Sin(yaw)-dz*MathF.Cos(yaw));
                float width=F("width");
                if(u<F("run")+margin+.8f&&v<width*.5f+margin||
                    width>=9.2f&&u<1.13f+margin&&v<width*.5f+margin+1.9f)return true;
            }
            return false;
        }
        bool LevelSite(Room r){
            if(Math.Abs(Ground(r.x,r.z)-r.ground)>.52f)return false;
            for(int x=(int)Math.Ceiling(r.Left);x<=Math.Floor(r.Right);x++)
            for(int z=(int)Math.Ceiling(r.South);z<=Math.Floor(r.North);z++)
                if(Math.Abs(Ground(x,z)-r.ground)>.62f)return false;
            return true;
        }
        var active=new DistrictActivation67(map,r=>r.OriginalHangar||Admit(r,false)&&!ReplacedByHall(r)&&LevelSite(r));
        Require(active.Count==7,"default main halls and supplemental rooms disagree "+string.Join(",",active.Rooms.Select(r=>r.name)));
        for(int i=0;i<rooms.Length;i++){
            var r=rooms[i];var model=RoomLayout(r);var core=model.Where(p=>p.role==Role.Core).ToList();
            float baseY=Ground(r.x,r.z);
            bool placed=active.Rooms.Any(o=>o.name==r.name);
            if(placed)Require(Math.Abs(baseY-r.ground)<.25f,r.name+" survey floor does not match actual terrain");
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
                // Unused candidates still exercise their standalone rooms,
                // but the live building occupying that footprint has its own tests.
                if(!placed)return true;
                foreach(var p in near[i]){
                    if(p.y+.125f<=baseY+y+step+.014f||p.y-.125f>=baseY+y+1.87f)continue;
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
                for(int j=0;j<=10;j++){
                    float x=StairX+(-.36f-StairX)*j/10;
                    Fits(x,Storey,StairHead+.69f,model,.04f);
                    Fits(x,Storey,StairHead+.69f,core,.04f);
                }
                floors++;
            }
            bool occupied=!placed;
            Require(errors.Count==0,$"blocked {r.name}: {string.Join("; ",errors.Take(6))}");
            if(occupied)Console.WriteLine($"RESERVED {r.name}");
            if(!occupied)defaultSafe++;
        }
        Require(defaultSafe==(map==0?2:7),"missing supplemental room outside restored routes");
        Console.WriteLine($"PASS district refits map={map} candidates={rooms.Length} two-storey={floors} usable doors={exits} additional interiors={defaultSafe}");
    }
}
