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
            var anchor=FrontRecovery67.CornerAnchor(lane);
            var seed=new Vector2(anchor.x,anchor.z);
            var toShore=Vector2.Normalize(seed-platform[lane]);
            var source=platform[lane]+toShore*1.97f;
            Vector2 best=default;float heightA=0,heightB=0;
            for(int i=0;i<92;i++){
                float r=FrontRecovery67.DockRadius(lane)*MathF.Sqrt(i/91f);
                var p=seed+Turn(new Vector2(0,r),i*137.50776f);
                float h=H(p),grade=MathF.Max(MathF.Abs(H(p+new Vector2(.52f,0))-h),MathF.Abs(H(p+new Vector2(0,.52f))-h));
                if(grade>.285f)continue;
                var dir=Vector2.Normalize(source-p);
                float wet=Enumerable.Range(-1,3).Min(k=>H(p+Turn(dir,k*47)*20)-sea);
                if(lane<2)wet=MathF.Min(wet,H(p-new Vector2(17,0))-sea);
                float gap=(lane&1)==0?float.PositiveInfinity:Vector2.Distance(prior,p);
                if(!FrontRecovery67.CornerLanding(lane,p.X,p.Y,h+.072f-sea,wet,gap))continue;
                bool dryExit=Enumerable.Range(-2,5).Select(k=>p-Turn(dir,k*39)*4.3f)
                    .Any(q=>H(q)>sea+.23f&&MathF.Abs(H(q)-h)<1.31f);
                if(!dryExit)continue;
                float[] masts={0,2.8f,5.6f,8.4f,12.6f,17,22,28,34,41};
                bool Fit(float a,float b){
                    for(int j=1;j<300;j++){
                        float t=j/300f;
                        var v=Vector2.Lerp(source,p,t);
                        if(MathF.Abs(v.X)>542||MathF.Abs(v.Y)>542)continue;
                        if(H(v)>a+t*(b-a)+.10f)return false;
                    }
                    return true;
                }
                for(int sum=0;sum<19&&best==default;sum++)
                    for(int k=Math.Max(0,sum-9);k<=Math.Min(9,sum);k++){
                        float a=platformY[lane]+.10f+masts[k],b=h+.072f+masts[sum-k];
                        if(!Fit(a,b))continue;
                        best=p;heightA=masts[k];heightB=masts[sum-k];break;
                    }
                if(best!=default)break;
            }
            Require(best!=default&&Vector2.Distance(best,seed)<FrontRecovery67.DockRadius(lane)+.01f,"straight terrain-clear shoreline route "+lane);
            prior=best;
            Console.WriteLine($"PASS shoreline {lane} near screenshot at {best}; straight terrain approach, support lifts {heightA:F1}/{heightB:F1}");
        }
    }
}
