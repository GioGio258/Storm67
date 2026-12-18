using System.IO.Compression;
using System.Numerics;
using System.Text.Json;

static partial class Program
{
    static Vector2 Turn(Vector2 v,float degrees){
        var t=degrees*MathF.PI/180;
        return new Vector2(MathF.Cos(t)*v.X+MathF.Sin(t)*v.Y,-MathF.Sin(t)*v.X+MathF.Cos(t)*v.Y);
    }
    sealed record NavalDeck(Vector2 at,float Y,float Yaw,float Step,float X0,float Z0,float[,] Height){
        internal Vector2 World(Vector2 p)=>at+Turn(p,Yaw);
        internal float Top(Vector2 p){
            var at=Turn(p-this.at,-Yaw);
            int x=(int)MathF.Floor((at.X-X0)/Step),z=(int)MathF.Floor((at.Y-Z0)/Step);
            return (uint)z<Height.GetLength(0)&&(uint)x<Height.GetLength(1)?Height[z,x]:-120;
        }
    }
    static void WakeReference(string terrain){
        using var atlas=JsonDocument.Parse(File.ReadAllText("Assets/Resources/Tide/Routes.json"));
        var wake=atlas.RootElement.GetProperty("regions")[0];
        var con=wake.GetProperty("conquest").GetProperty("points");
        var breach=wake.GetProperty("breakthrough").GetProperty("points");
        Require(con.GetArrayLength()==7&&breach.GetArrayLength()==10,"full reference conquest, verified breakthrough flag pairs");
        string[] names={"雷达阵地","北岸营区","一号机库","南岸库区","储油区","西港船坞","沉船平台"};
        for(int i=0;i<con.GetArrayLength();i++){
            Require(con[i].GetProperty("id").GetString()=="ABCDEFG"[i].ToString()&&con[i].GetProperty("source").GetInt32()==i+1&&
                con[i].GetProperty("name").GetString()==names[i]&&con[i].GetProperty("outline").GetArrayLength()>=6,"canonical capture IDs");
            var original=WakeLayout67.BreachGroupForNewConquestSite(i);
            if(original>=0)foreach(string k in new[]{"outline","spawns","entries"})
                Require(con[i].GetProperty(k).GetRawText()==breach[original].GetProperty(k).GetRawText(),"new entry reuses native placement "+i);
        }
        for(int i=0;i<WakeLayout67.OriginalConquestCount;i++)
            Require(WakeLayout67.SavePoint(WakeLayout67.OldToCanonical(i))==i,"legacy saved zone key "+i);
        Require(WakeLayout67.SavePoint(0)==5&&WakeLayout67.SavePoint(5)==6,"new flag save keys do not overlap old edits");

        using var input=new BinaryReader(File.OpenRead(terrain));
        Require(input.BaseStream.Length>10_000_000,"supply original Wake.v67, not its Git LFS pointer");
        input.BaseStream.Position=12;
        const int n=1089,center=544;const float sea=-3.54f;
        var cells=new short[n*n];
        for(int i=0;i<cells.Length;i++)cells[i]=input.ReadInt16();
        float H(Vector2 p){
            if(Math.Abs(p.X)>543||Math.Abs(p.Y)>543)return sea-22;
            int x=(int)MathF.Floor(p.X),z=(int)MathF.Floor(p.Y),k=(z+center)*n+x+center;
            float u=p.X-x,v=p.Y-z;
            return .01f*((1-v)*((1-u)*cells[k]+u*cells[k+1])+v*((1-u)*cells[k+n]+u*cells[k+n+1]));
        }
        using var compressed=new GZipStream(File.OpenRead("Assets/Resources/Tide/Carriers.bytes"),CompressionMode.Decompress);
        using var deck=new BinaryReader(compressed);
        Require(deck.ReadUInt32()==0x43373653,"carrier table");
        var decks=new NavalDeck[6];
        for(int i=0;i<decks.Length;i++){
            var x=deck.ReadSingle();float y=deck.ReadSingle();var z=deck.ReadSingle();
            var yaw=deck.ReadSingle();deck.ReadSingle();var step=deck.ReadSingle();
            var x0=deck.ReadSingle();var y0=deck.ReadSingle();var z0=deck.ReadSingle();
            var tiles=new float[700,300];
            for(int a=0;a<700;a++)for(int b=0;b<300;b++)tiles[a,b]=-120;
            for(int j=0;j<6;j++){
                int faces=deck.ReadInt32();
                for(int f=0;f<faces;f++){
                    int level=deck.ReadUInt16(),u=deck.ReadUInt16(),v=deck.ReadUInt16();
                    int w=deck.ReadUInt16(),d=deck.ReadUInt16();deck.ReadInt32();
                    if(j!=2)continue;
                    for(int row=u;row<u+w;row++)for(int col=v;col<v+d;col++)
                        tiles[row,col]=Math.Max(tiles[row,col],y+y0+level*step);
                }
            }
            decks[i]=new NavalDeck(new Vector2(x,z),y,yaw,step,x0,z0,tiles);
        }
        static Vector3 World(Vector2 p,float h)=>new(p.X,h,p.Y);
        static Vector2 Flat(Vector3 p)=>new(p.X,p.Z);
        float Fit(Vector3 a,Vector3 b,int deckA,int deckB){
            var offset=new[]{Vector2.Zero,new Vector2(.19f,0),new Vector2(-.19f,0),new Vector2(0,.19f),new Vector2(0,-.19f)};
            float need=0;
            int count=(int)MathF.Ceiling(Vector3.Distance(a,b)/.14f);
            for(int k=0;k<=count;k++){
                var p=Vector3.Lerp(a,b,k/(float)count);
                foreach(var d in offset){
                    var q=Flat(p)+d;
                    float top=Math.Max(H(q),decks[deckA].Top(q));
                    if(deckB>=0)top=Math.Max(top,decks[deckB].Top(q));
                    need=Math.Max(need,top-p.Y+(d==Vector2.Zero?.012f:-.025f));
                }
                if(need>FrontRecovery67.MaxDockStep)return -1;
            }
            for(int i=0;i<3;i++)if(need<=FrontRecovery67.DockStep(i))return FrontRecovery67.DockStep(i);
            return -1;
        }
        Vector2 lastLaunch=default,lastShore=default;
        var paths=new List<(Vector3 a,Vector3 b)>();
        for(int lane=0;lane<4;lane++){
            var home=decks[lane/2];var deckId=lane+2;var platform=decks[deckId];
            var anchor=FrontRecovery67.CornerAnchor(lane);
            var seed=new Vector2(anchor.x,anchor.z);
            var outwards=Vector2.Normalize(seed-platform.at);
            var enter=platform.at-outwards*FrontRecovery67.PlatformArrival;
            var exit=platform.at+outwards*FrontRecovery67.PlatformDeparture;
            var enterY=platform.Top(enter);var exitY=platform.Top(exit);
            Require(Math.Abs(enterY-platform.Y)<.08f&&Math.Abs(exitY-platform.Y)<.08f&&
                Math.Abs(exitY-enterY)<.45f,"transfer platform has two floor level docks "+lane);
            for(int i=0;i<=32;i++)Require(Math.Abs(platform.Top(Vector2.Lerp(enter,exit,i/32f))-enterY)<.10f,"open transfer floor "+lane);
            var start=home.World(new Vector2((lane&1)==0?-5:4,58));
            Vector3 launch=default;float deckStep=-1;
            for(int i=0;i<FrontRecovery67.DeckAttempts;i++){
                var p=start+Turn(new Vector2(FrontRecovery67.DeckOffset(i),0),home.Yaw+FrontRecovery67.DockTurn(i));
                if((lane&1)==1&&Vector2.Distance(p,lastLaunch)<3.5f)continue;
                var y=home.Top(p);
                if(Math.Abs(y-home.Y)>.08f)continue;
                var a=World(p,y+.043f);
                deckStep=Fit(a,World(enter,enterY+.043f),lane/2,deckId);
                if(deckStep<0)continue;
                launch=a;lastLaunch=p;break;
            }
            Require(deckStep>=0,"stock carrier departure clears actual hull and platform at low height "+lane);
            Vector3 arrival=default;float shoreStep=-1;
            // The normal radius must suffice in the unmodified map, not merely the widened fallback.
            for(int i=0;i<FrontRecovery67.ShoreAttempts(false);i++){
                var p=seed+Turn(new Vector2(FrontRecovery67.ShoreOffset(lane,false,i),0),FrontRecovery67.DockTurn(i));
                float h=H(p),grade=new[]{new Vector2(.52f,0),new Vector2(-.52f,0),new Vector2(0,.52f),new Vector2(0,-.52f)}.Max(d=>Math.Abs(H(p+d)-h));
                if(grade>.31f)continue;
                var dir=Vector2.Normalize(exit-p);
                float wet=Enumerable.Range(-1,3).Min(k=>H(p+Turn(dir,k*47)*20)-sea);
                if(lane<2)wet=MathF.Min(wet,H(p-new Vector2(17,0))-sea);
                float gap=(lane&1)==0?float.PositiveInfinity:Vector2.Distance(lastShore,p);
                if(!FrontRecovery67.CornerLanding(lane,p.X,p.Y,h+.072f-sea,wet,gap))continue;
                if(!Enumerable.Range(-2,5).Select(k=>p-Turn(dir,k*39)*4.3f)
                    .Any(q=>H(q)>sea+.23f&&MathF.Abs(H(q)-h)<1.31f))continue;
                var b=World(p,h+.072f);
                shoreStep=Fit(World(exit,exitY+.043f),b,deckId,-1);
                if(shoreStep<0)continue;
                arrival=b;lastShore=p;break;
            }
            Require(shoreStep>=0&&Vector2.Distance(Flat(arrival),seed)<=FrontRecovery67.DockRadius(lane)+.01f,
                "low straight dry landing remains near screenshot coordinates "+lane);
            paths.Add((launch+Vector3.UnitY*deckStep,World(enter,enterY+.043f+deckStep)));
            paths.Add((World(exit,exitY+.043f+shoreStep),arrival+Vector3.UnitY*shoreStep));
            Console.WriteLine($"PASS low Wake route {lane}: coast {Flat(arrival)}; foot steps {deckStep:F2}/{shoreStep:F2} (deck/shore)");
        }

        CheckNavalVegetation(input,H,paths);
    }
    static void CheckNavalVegetation(BinaryReader input,Func<Vector2,float> h,List<(Vector3 a,Vector3 b)> paths){
        // Use native tree positions and the shipped rendered voxel bounds.
        input.BaseStream.Position+=4*1089*1089+1280*1024;
        foreach(int columns in new[]{2,2,3,6}){int group=input.ReadInt32();input.BaseStream.Position+=group*columns*sizeof(float);}
        int plants=input.ReadInt32(),checkedTrees=0,blocked=0;
        using var treeModels=JsonDocument.Parse(File.ReadAllText("Assets/Resources/Tide/Storm.json"));
        var species=new[]{"Coconut","FanPalm","Cypress","LiveOak"};
        var masses=treeModels.RootElement.GetProperty("models").EnumerateArray()
            .Where(m=>species.Contains(m.GetProperty("name").GetString()))
            .ToDictionary(m=>m.GetProperty("name").GetString()!,m=>m.GetProperty("joints").EnumerateArray()
                .Select(j=>{
                    Vector3 ArrayXYZ(JsonElement a)=>new(a[0].GetSingle(),a[1].GetSingle(),a[2].GetSingle());
                    Vector3 lo=new(float.PositiveInfinity),hi=new(float.NegativeInfinity);
                    var pivot=j.GetProperty("key").GetString()=="body"?Vector3.Zero:ArrayXYZ(j.GetProperty("pivot"));
                    foreach(var part in j.GetProperty("blocks").EnumerateArray()){
                        var center=ArrayXYZ(part.GetProperty("p"))+pivot;
                        var half=ArrayXYZ(part.GetProperty("s"))*.5f;
                        lo=Vector3.Min(lo,center-half);hi=Vector3.Max(hi,center+half);
                    }
                    return (lo,hi);
                }).ToArray());
        bool Overlap(Vector3 lo,Vector3 hi,Vector3 a,Vector3 b)=>FrontRecovery67.InsideSpanBox(
            a.X,a.Y,a.Z,b.X,b.Y,b.Z,lo.X-.47f,lo.Y-FrontRecovery67.GripHeight-.20f,lo.Z-.47f,
            hi.X+.47f,hi.Y+.045f,hi.Z+.47f);
        for(int i=0;i<plants;i++){
            int kind=(int)input.ReadSingle();float x=input.ReadSingle(),z=input.ReadSingle(),yaw=input.ReadSingle(),scale=input.ReadSingle(),lift=input.ReadSingle();
            if((uint)kind>=4)continue;
            checkedTrees++;
            var p=new Vector2(x,z);
            float y=h(p)+lift-.092f;
            foreach(var box in masses[species[kind]]){
                Vector3 lo=new(float.PositiveInfinity),hi=new(float.NegativeInfinity);
                for(int corner=0;corner<8;corner++){
                    var q=p+Turn(new Vector2((corner&1)==0?box.lo.X:box.hi.X,(corner&2)==0?box.lo.Z:box.hi.Z)*scale,yaw);
                    var world=new Vector3(q.X,y+((corner&4)==0?box.lo.Y:box.hi.Y)*scale,q.Y);
                    lo=Vector3.Min(lo,world);hi=Vector3.Max(hi,world);
                }
                if(!paths.Any(span=>Overlap(lo,hi,span.a,span.b)&&Overlap(lo,hi,span.b,span.a)))continue;
                blocked++;break;
            }
        }
        Require(checkedTrees>200&&blocked>0&&blocked<checkedTrees/25,"tree clearing is limited to the actual native flight corridors: "+blocked+"/"+checkedTrees);
        var trunkMin=new Vector3(-.2f,0,-.3f);var trunkMax=new Vector3(.2f,7,.3f);
        Require(Overlap(trunkMin,trunkMax,new(-8,1,0),new(8,1,0))&&
            !Overlap(trunkMin,trunkMax,new(-8,1,2),new(8,1,2))&&
            !Overlap(trunkMin,trunkMax,new(-8,8,0),new(8,8,0)),"crossing branches block, nearby/underneath trees do not");
        Console.WriteLine($"PASS native tree model bounds: {blocked} candidate conflicts among {checkedTrees} trees on the sampled four routes");
    }
}
