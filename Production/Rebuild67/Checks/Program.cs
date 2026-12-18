using System.Numerics;
using System.Text.Json;

static class RebuildChecks
{
    const int N=1089,R=544;
    static void Need(bool condition,string detail){
        if(!condition)throw new InvalidOperationException(detail);
    }
    sealed record Map(JsonElement Spec,short[] Grade,float[][] Plots,float[][] Trees,int Tiles,int Faces,int Solid,int Runs);
    static int Cli(string root,string assets){
        using var routes=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"Assets","Resources","Tide","Routes.json")));
        for(int map=0;map<2;map++){
            string name=map==0?"Wake":"Strip";
            using var manifest=JsonDocument.Parse(File.ReadAllText(Path.Combine(assets,name+".json")));
            var book=manifest.RootElement;int parts=book.GetProperty("parts").GetInt32(),length=book.GetProperty("rawLength").GetInt32();
            var stops=TourSelection67.BridgeStops(map);
            foreach(var stop in stops)
                Need(book.GetProperty("decks").EnumerateArray().Count(d=>TourSelection67.AtStop(
                    d.GetProperty("x").GetSingle(),d.GetProperty("z").GetSingle(),stop.x,stop.z))==1,
                    "bridge preview target is uniquely present: "+stop.name);
            Need(stops.Length==(map==0?4:3),"each map's read-only navigation count");
            Need(TourSelection67.Wrap(-1,stops.Length)==stops.Length-1&&
                TourSelection67.Wrap(stops.Length,stops.Length)==0&&TourSelection67.Wrap(4,0)==0,
                "bridge count wraps, empty never reaches modulo zero");
            Need(TourSelection67.Adjacent(0,1,6,x=>x!=1)==2&&
                TourSelection67.Adjacent(2,-1,6,x=>x!=1)==0&&
                TourSelection67.Adjacent(0,1,6,x=>x!=2)==1,
                "empty bridge tab is skipped, populated legacy bridge tab stays reachable");
            Console.WriteLine($"PASS {name}: {stops.Length} read-only bridge overlooks; survey navigation and empty fallbacks");

            byte[] Segment(int i)=>File.ReadAllBytes(Path.Combine(assets,name+"_"+i.ToString("D2")+".bytes"));
            using(var s=RemadePayload67.Open(length,parts,Segment)){
                var summary=ValidateGameReader(s,map,book);
                var route=routes.RootElement.GetProperty("regions")[map];
                ValidatePlayable(summary,route,map);
            }
            bool bad=false;
            try{using var fail=RemadePayload67.Open(length,parts,n=>n==1?null!:Segment(n));}catch(InvalidDataException){bad=true;}
            Need(bad,"missing new sector fragment must not silently load the old map");
            bad=false;
            try{using var fail=RemadePayload67.Open(length-1,parts,Segment);}catch(InvalidDataException){bad=true;}
            Need(bad,"oversize declared map bit stream");
        }
        return 0;
    }
    static Map ValidateGameReader(Stream inp,int index,JsonElement meta){
        int pushed=0,tiles=0,faces=0,solid=0,runs=0;
        var coords=new HashSet<(int,int,int)>();
        using var r=new SectorReader67(inp,false,(words,count)=>pushed+=count);
        r.Header(index,N);
        var h=new short[N*N];r.Heights(h);
        Need(h.Max()-h.Min()>1500,"substantial vertical map");
        var color=r.Block(N*N*3);var roads=r.Block(N*N);var mini=r.Block(1280*1024);
        Need(roads.Count(x=>x>0)>3600&&color.Distinct().Count()>45&&mini.Any(b=>(b&128)!=0),"original material paint, build footprint and new road surfaces");
        if(index==1){
            int gradeCells=0,steep=0;
            for(int z=1;z<N-1;z++)for(int x=1;x<N-1;x++){
                int k=z*N+x;
                if(roads[k]==0||roads[k+1]==0||roads[k+N]==0)continue;
                gradeCells++;
                if(Math.Max(Math.Abs(h[k+1]-h[k]),Math.Abs(h[k+N]-h[k]))>35)steep++;
            }
            Need(gradeCells>10000&&steep<gradeCells*.025f,"Las Vegas contiguous road grade has no unbounded terrain lips");
            Console.WriteLine($"PASS Strip graded road {gradeCells} cells, {steep} local transition checks above 0.35");
        }
        var flags=r.Group(2);var berths=r.Group(2);
        r.Group(3);r.Group(6);var plants=r.Group(6);var plots=r.Group(6);var service=r.Group(4);
        Need(flags.Length==7&&berths.Length>=8&&plants.Length>=36&&service.Length==4,"map route interface, service and tree groups");
        var png=r.Atlas();Need(png.AsSpan(0,8).SequenceEqual(new byte[]{137,80,78,71,13,10,26,10}),"ground material atlas");
        while(r.ReadTile(out var tile)){
            Need(tile.type==0&&tile.scale==.25f&&tile.full>0&&tile.solid>0,"all play geometry has common render and collision source");
            var key=((int)tile.x,(int)tile.y,(int)tile.z);
            Need(coords.Add(key),"unique tile origin");
            var a=r.Contacts(tile.solid);
            for(int q=0;q<tile.solid;q++){
                int j=q*8;
                Need(a[j+3]<6&&a[j+4]>0&&a[j+5]>0,"valid collision record");
            }
            var local=r.Runs(tile.runs);
            Need(local.Length>0,"destructible and support material data");
            tiles++;faces+=tile.full+tile.mid+tile.far;solid+=tile.solid;runs+=tile.runs;
        }
        var shoulder=r.Finish();
        Need(shoulder!=null&&shoulder.Length==655360&&shoulder.Any(x=>x!=0),"designated crushable low obstacles and railings");
        Need(pushed==2*faces&&tiles>=180&&solid>=10000&&runs>30000&&inp.Position==inp.Length,"read all main payload records");
        Console.WriteLine($"PASS {index} production V677 reader; {tiles} chunks, {faces} LOD faces, {solid} collider faces, {runs} destructible runs");
        return new Map(meta,h,plots,plants,tiles,faces,solid,runs);
    }
    static (float x,float z) Pos(JsonElement k)=>(k.GetProperty("x").GetSingle(),k.GetProperty("z").GetSingle());
    static float Earth(Map map,float x,float z){
        int ix=(int)MathF.Floor(x),iz=(int)MathF.Floor(z);
        float u=x-ix,v=z-iz;int n=(iz+R)*N+ix+R;
        return .01f*((1-v)*((1-u)*map.Grade[n]+u*map.Grade[n+1])+v*((1-u)*map.Grade[n+N]+u*map.Grade[n+N+1]));
    }
    static float Platform(Map map,float x,float z){
        float depth=float.NegativeInfinity;
        foreach(var b in map.Spec.GetProperty("decks").EnumerateArray()){
            var p=Pos(b);
            if(Math.Abs(x-p.x)<=b.GetProperty("width").GetSingle()/2&&Math.Abs(z-p.z)<=b.GetProperty("depth").GetSingle()/2)
                depth=Math.Max(depth,b.GetProperty("top").GetSingle());
        }
        return depth;
    }
    static void ValidatePlayable(Map map,JsonElement area,int i){
        foreach(bool breakthrough in new[]{false,true}){
            string name=breakthrough?"breakthrough":"conquest";var declared=area.GetProperty(name);
            var layout=declared.GetProperty("points").EnumerateArray().ToArray();
            Need(layout.Length==(i==0?(breakthrough?10:7):(breakthrough?6:5)),"existing playable capture order preserved");
            var counts=new int[layout.Length];
            foreach(var row in map.Plots){
                int key=(int)row[3];
                if(breakthrough&&key>=32)counts[key-32]++;
                else if(!breakthrough&&key<32)counts[i==0?WakeLayout67.OldToCanonical(key):key]++;
                else if(!breakthrough&&i==0&&key>=32)
                    for(int j=0;j<counts.Length;j++)if(WakeLayout67.BreachGroupForNewConquestSite(j)==key-32)counts[j]++;
            }
            Need(counts.All(n=>n==4),"every runtime plot group admitted");
            int wet=0,deck=0;
            foreach(var f in layout){
                var p=Pos(f);var s=Math.Max(Earth(map,p.x,p.z),Platform(map,p.x,p.z));
                if(s< -3.77f)wet++;
                if(float.IsFinite(Platform(map,p.x,p.z)))deck++;
            }
            Need(i!=0||wet==0,"all Wake objectives must be dry or on an actual platform");
            Need(i!=0||deck>=(breakthrough?3:2),"workable reconstructed pier and ship objectives");
            Console.WriteLine($"PASS {i} {name} {layout.Length} existing points, {deck} directly over new deck geometry");
        }
        var d=map.Spec.GetProperty("doors").EnumerateArray().ToArray();
        Need(d.Length>=8,"playable buildings with authored doors");
        foreach(var door in d){
            var (x,z)=Pos(door);
            var y=door.GetProperty("y").GetSingle();
            float approach=Math.Abs(Earth(map,x,z)-(y-.13f));
            float deck=Math.Abs(Platform(map,x,z)-y);
            Need(Math.Min(approach,deck)<.30f,
                "low step to the generated apron and its 0.13 step to the door floor (including under bridges)");
        }
        if(i==0)for(int j=0;j<4;j++){
            var seed=FrontRecovery67.RemadeAnchor(j);
            bool dry=false,water=false;
            for(int dz=-22;dz<=22;dz++)for(int dx=-22;dx<=22;dx++){
                var y=Earth(map,seed.x+dx,seed.z+dz);
                dry|=y>-3.22f;water|=y<-3.60;
            }
            Need(dry&&water,"existing low zipline shoreline corner "+j);
        }
        Console.WriteLine($"PASS {i} {d.Length} doors grounded; coastline and platform checks");
    }
    static int Main(string[] args)=>Cli(args[0],args[1]);
}
