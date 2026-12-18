using System.IO.Compression;
using System.Numerics;
using System.Text.Json;

static partial class Program
{
    static Vector2 Turn(Vector2 v,float degrees){
        var t=degrees*MathF.PI/180;
        return new Vector2(MathF.Cos(t)*v.X+MathF.Sin(t)*v.Y,-MathF.Sin(t)*v.X+MathF.Cos(t)*v.Y);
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
            int x=(int)MathF.Floor(p.X),z=(int)MathF.Floor(p.Y),k=(z+center)*n+x+center;
            float u=p.X-x,v=p.Y-z;
            return .01f*((1-v)*((1-u)*cells[k]+u*cells[k+1])+v*((1-u)*cells[k+n]+u*cells[k+n+1]));
        }
        using var compressed=new GZipStream(File.OpenRead("Assets/Resources/Tide/Carriers.bytes"),CompressionMode.Decompress);
        using var deck=new BinaryReader(compressed);
        Require(deck.ReadUInt32()==0x43373653,"carrier table");
        var platform=new Vector2[4];
        var platformY=new float[4];
        for(int i=0;i<6;i++){
            float x=deck.ReadSingle(),y=deck.ReadSingle(),z=deck.ReadSingle();
            if(i>=2){platform[i-2]=new Vector2(x,z);platformY[i-2]=y;}
            deck.ReadBytes(24);
            for(int j=0;j<6;j++)deck.ReadBytes(deck.ReadInt32()*14);
        }
        Vector2 prior=default;
        for(int lane=0;lane<4;lane++){
            var a=FrontRecovery67.CornerAnchor(lane);var seed=new Vector2(a.x,a.z);
            var best=Vector2.Zero;float rank=float.PositiveInfinity;int accepted=0;
            for(int z=-12;z<=12;z+=2)for(int x=-12;x<=12;x+=2){
                var p=seed+new Vector2(x,z);float h=H(p);
                float grade=MathF.Max(MathF.Abs(H(p+new Vector2(.52f,0))-h),MathF.Abs(H(p+new Vector2(0,.52f))-h));
                if(grade>.26f)continue;
                var dir=Vector2.Normalize(platform[lane]-p);
                float wet=Enumerable.Range(-1,3).Min(k=>H(p+Turn(dir,k*42)*21)-sea);
                if(lane<2)wet=MathF.Min(wet,H(p-new Vector2(21,0))-sea);
                float gap=(lane&1)==0?float.PositiveInfinity:Vector2.Distance(prior,p);
                if(!FrontRecovery67.CornerLanding(lane,p.X,p.Y,h+.072f-sea,wet,gap))continue;
                bool dryExit=Enumerable.Range(-1,3).Select(k=>p-Turn(dir,k*37)*4.7f)
                    .Any(q=>MathF.Abs(q.X)<304&&MathF.Abs(q.Y)<238&&H(q)>sea+.27f&&MathF.Abs(H(q)-h)<1.28f);
                if(!dryExit)continue;
                var source=platform[lane]+dir*-1.63f;
                bool straight=true;
                for(int t=1;t<96;t++){
                    float phase=t/96f;var sample=Vector2.Lerp(source,p,phase);
                    if(MathF.Abs(sample.X)>542||MathF.Abs(sample.Y)>542)continue;
                    float height=platformY[lane]+.06f+(h+.07f-platformY[lane]-.06f)*phase;
                    if(H(sample)>height+.20f){straight=false;break;}
                }
                if(!straight)continue;
                accepted++;
                float score=(p-seed).LengthSquared()+.34f*Vector2.Distance(p,platform[lane]);
                if(score<rank){best=p;rank=score;}
            }
            Require(accepted>3,"separate dry outer-tip options lane "+lane);
            if(lane<2){
                Require(best.X<=-120&&best.Y>=222,"attackers reach the NW cape");
                var radar=new Vector2(-64.75f,203);
                var line=platform[lane]-best;
                float t=Math.Clamp(Vector2.Dot(radar-best,line)/line.LengthSquared(),0,1);
                Require(Vector2.Distance(radar,best+t*line)>30,"transfer leaves radar station clear");
            }
            prior=best;
            Console.WriteLine($"PASS outer shore lane {lane} original terrain: {accepted} candidates, preferred {best}");
        }
    }
}
