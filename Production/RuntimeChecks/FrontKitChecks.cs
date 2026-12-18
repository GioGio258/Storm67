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
        Require(KitRules67.ScoutHeight==2*19f,"scout game ceiling is twice the old cap");
        Console.WriteLine("PASS front recovery: real displacement, closed sectors, fresh lives and legal motor berths");
    }

    static void KitAndWeather()
    {
        foreach(int hz in new[]{21,32,60,120}){
            var hold=new KitHold67();
            int count=0;
            for(int i=0;i<(int)(hz*.3);i++)if(hold.Tick(true,true,1f/hz))count++;
            Require(count==0,"brief X press spent a special");
            hold.Tick(false,true,0);
            for(int i=0;i<hz*4;i++)if(hold.Tick(true,true,1f/hz))count++;
            Require(count==1,"held X not exactly one activation");
            for(int i=0;i<hz;i++)Require(!hold.Tick(true,false,1f/hz),"invalid state accepted held special");
            for(int i=0;i<hz;i++)Require(!hold.Tick(true,true,1f/hz),"invalid-state hold retriggered after returning");
            hold.Tick(false,true,0);
            for(int i=0;i<hz;i++)if(hold.Tick(true,true,1f/hz))count++;
            Require(count==2,"release did not rearm long hold");
        }
        int mines=KitRules67.MineStock,smoke=KitRules67.FourthBudget(1),main=3;
        for(int i=0;i<3;i++)Require(KitRules67.UseOnce(ref mines)&&KitRules67.UseOnce(ref smoke),"legitimate ammo unavailable");
        Require(!KitRules67.UseOnce(ref mines)&&!KitRules67.UseOnce(ref smoke)&&main==3,"ammo borrowed from another slot");
        Require(KitRules67.ToyHealth==50&&KitRules67.DetectorHealth==25,"field device game health");
        Require(KitRules67.CanUseRelay(1,0,1,0,true,true)&&!KitRules67.CanUseRelay(1,0,1,1,true,true)&&
            !KitRules67.CanUseRelay(1,0,0,0,true,true)&&!KitRules67.CanUseRelay(1,0,1,0,true,false)&&
            !KitRules67.CanUseRelay(1,0,1,0,false,true),"squad relay exposure");
        for(int map=0;map<2;map++){
            var last=WeatherCycle67.Sample(map,0,0);
            int wet=0,dry=0;float least=1,most=0;
            for(int i=1;i<=4000;i++){
                var now=WeatherCycle67.Sample(map,0,i*.25f);
                Require(MathF.Abs(now.rain-last.rain)<.024f&&MathF.Abs(now.fog-last.fog)<.02f&&
                    MathF.Abs(now.hour-last.hour)<.009f,"weather jumps instead of fading");
                if(now.rain>.1f)wet++;else dry++;
                least=Math.Min(least,now.rain);most=Math.Max(most,now.rain);
                if(map==1)Require(now.hour is >17.75f and <18&&!now.thunder,"Las Vegas lost sunset ground state");
                last=now;
            }
            Require(map==0?dry==0&&least>.51f&&most>.97f:dry>wet&&most>.73f,"wrong regional climate pattern");
            Require(WeatherCycle67.Sample(map,1,17).rain==0&&WeatherCycle67.Sample(map,2,70).rain==1&&
                WeatherCycle67.Sample(map,3,170).hour>20,"studio fixed preset");
        }
        Console.WriteLine("PASS 4 frame rates for hold/release, separate 3-round/3-mine budgets and relay ownership; 8,000 contiguous weather samples");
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
