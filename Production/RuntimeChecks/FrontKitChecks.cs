using System.Numerics;

static partial class Program
{
    static void FrontRecovery()
    {
        var watch=new FrontProgress67();
        bool stalled=false;
        float[] x={0,1.85f,2.2f,.25f},z={0,1.25f,2.2f,1.84f};
        for(int i=0;i<16;i++)
            stalled|=watch.Circling(4,2,1,1+i*.56f,x[i%4],z[i%4],true);
        Require(stalled,"moving around a small loop should trigger recovery");
        watch=default;
        for(int i=0;i<32;i++)Require(!watch.Circling(4,2,1,1+i*.56f,i*1.48f,.6f,true),"progressing bot repeatedly diverted");
        Require(!watch.Circling(6,3,1,30,0,0,true)&&!watch.Circling(6,3,2,38,0,0,true),"new phase/life incorrectly kept the old progress timeout");
        Require(!watch.Circling(6,3,2,50,0,0,false),"stationary perimeter squad treated as stuck");
        int valid=0;
        for(int team=0;team<2;team++)for(int mask=0;mask<4;mask++){
            Require(FrontRecovery67.LandSpawn(true,mask,team,true,true)==((mask&(1<<team))!=0),"live berth accepted another team's mask");
            Require(!FrontRecovery67.LandSpawn(false,mask,team,true,true)&&
                !FrontRecovery67.LandSpawn(true,mask,team,false,true)&&
                !FrontRecovery67.LandSpawn(true,mask,team,true,false),"outside, obstructed or undrivable berth");
            if(FrontRecovery67.LandSpawn(true,mask,team,true,true))valid++;
        }
        Require(valid==4&&FrontRecovery67.SearchReach(4)>FrontRecovery67.SearchReach(2),"extended in-sector berth search");
        Console.WriteLine("PASS front recovery: real displacement, closed sectors, fresh lives and legal motor berths");
    }

    static void WestShore(string wake)
    {
        // Uses the unedited V67 terrain and actual in-repo platform anchors.
        // No Unity collider, nav pawn, authored cover or user's local save.
        using var input=new BinaryReader(File.OpenRead(wake));
        input.BaseStream.Position=12;
        const int n=1089,center=544;const float sea=-3.54f;
        var cells=new short[n*n];
        for(int i=0;i<cells.Length;i++)cells[i]=input.ReadInt16();
        float H(Vector2 p){
            int x=(int)MathF.Floor(p.X),z=(int)MathF.Floor(p.Y);
            int i=(z+center)*n+x+center;
            float u=p.X-x,v=p.Y-z;
            return .01f*((1-v)*((1-u)*cells[i]+u*cells[i+1])+v*((1-u)*cells[i+n]+u*cells[i+n+1]));
        }
        Vector2? previous=null;
        foreach(int lane in new[]{2,3}){
            var row=FrontRecovery67.WestAnchor(lane);var seed=new Vector2(row.x,row.z);
            var platform=lane==2?new Vector2(-465.276f,-101.921f):new Vector2(-493.222f,-72.361f);
            var old=lane==2?new Vector2(-230,-14):new Vector2(-255,8);
            Vector2 seaDir=Vector2.Normalize(platform-seed),answer=default;float score=float.PositiveInfinity;
            int safe=0;
            for(int z=-11;z<=11;z+=2)for(int x=-12;x<=12;x+=2){
                var p=seed+new Vector2(x,z);
                float height=H(p);
                if(!FrontRecovery67.WestLanding(p.X,height-sea,H(p+seaDir*13)-sea,previous is Vector2 q?Vector2.Distance(p,q):float.PositiveInfinity))continue;
                bool flat=MathF.Abs(H(p+new Vector2(.52f,0))-height)<.26f&&MathF.Abs(H(p+new Vector2(0,.52f))-height)<.26f;
                if(!flat)continue;
                safe++;
                float rank=(p-seed).LengthSquared()+.48f*(p-platform).Length();
                if(rank<score){score=rank;answer=p;}
            }
            Require(safe>6,"not enough surveyed outer-shore alternatives");
            float before=(old-platform).Length(),after=(answer-platform).Length();
            Require(after<before-20,"candidate does not shorten the western transfer");
            Console.WriteLine($"PASS Wake western transfer terrain candidate {lane}: {safe} choices; {before:F1}->{after:F1} game units at {answer}");
            previous=answer;
        }
    }
}
