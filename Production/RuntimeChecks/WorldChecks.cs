using System.Numerics;
using static TraversalRules67;

static partial class Program
{
    static void Transit()
    {
        for (int team=0;team<2;team++)
        for (int old=0;old<4;old++)
        for (int next=0;next<4;next++)
        {
            bool displaced=(old&(1<<team))!=0 && (next&(1<<team))==0;
            Require(GrantsEvacuation(old,next,team)==displaced,"grace belongs only to the displaced team");
            byte shade=TintZone(old,next,1<<team);
            Require((shade==0)==((old&(1<<team))==0),"chart showing wrong team mask");
        }
        foreach (float dt in new[]{ 1f/21,1f/60,1f/120 })
        {
            const float start=53;
            for (float t=0;t<30;t+=dt)
            {
                var clock=BoundaryTime(true,true,8,start+30,start+t,dt);
                Require(clock.left>0 && MathF.Abs(clock.left+t-30)<.00005f,"grace timing");
            }
            Require(BoundaryTime(true,true,29,start+30,start+30,dt).left==0,"retreat expires after 30 not 40");
            Require(BoundaryTime(false,false,9.999f,0,start,dt).left==0,"normal timeout");
            Require(BoundaryTime(false,true,29,0,start,dt).left>9.9f,"ordinary clock starts on new physical boundary");
        }
        for (int slot=0;slot<5;slot++)
        {
            Require(WaterKit(slot)==(slot==1||slot==4),"swimming kit restriction");
            Require(CanUseFirearm(slot,true,false,false,false)==(slot==1),"swimming firearm restriction");
            Require(!CanUseFirearm(slot,false,true,false,false),"blocked on lift");
            Require(!CanUseFirearm(slot,false,true,true,true),"blocked while the grip latches");
            Require(CanUseFirearm(slot,false,true,true,false)==(slot<2),"firing while crossing");
        }
        Require(Breath(1,true,HoldingBreath)==0&&Breath(0,false,RecoverBreath)==1,"breath endpoints");
        Require(Breath(.1f,true,4)==0&&Breath(.99f,false,1)==1,"breath bounds");
        Require(SwimTarget(-3.54f,-20,true)> -14&&SwimTarget(-3.54f,-5,true)> -5,"deep and floor limits");
        Require(SwimTarget(-3.54f,-3.9f,true)==SwimTarget(-3.54f,-3.9f,false),"no dive in shallow water");
        Console.WriteLine("PASS breakthrough timer and team mask / both weapon restrictions / diving and breath bounds");
    }

    // Compare two synthetic custom-save links with the original terrain and imported
    // rectangular contact faces. This is not the Unity capsule/controller run:
    // authored covers and scene objects are conservatively tested again in game.
    sealed class IslandSweep
    {
        const int Size=1089, Center=544;
        readonly short[] height;
        readonly List<(Vector3 min,Vector3 max)> faces=new();
        internal IslandSweep(short[] heights) => height=heights;
        float Terrain(float x,float z)
        {
            int u=(int)MathF.Floor(x),v=(int)MathF.Floor(z);
            float dx=x-u,dz=z-v;
            int n=(v+Center)*Size+u+Center;
            float h0=height[n]+(height[n+1]-height[n])*dx;
            float h1=height[n+Size]+(height[n+Size+1]-height[n+Size])*dx;
            return .01f*(h0+(h1-h0)*dz);
        }

        internal void Observe(SectorReader67.Tile t,byte[] contacts)
        {
            if(t.x>186||t.x+64*t.scale< -103||t.z>148||t.z+64*t.scale<5||t.y>24||t.y+64*t.scale< -3.5f)
                return;
            for(int i=0;i<t.solid*8;i+=8)
            {
                var a=new Vector3(t.x+t.scale*contacts[i],t.y+t.scale*contacts[i+1],t.z+t.scale*contacts[i+2]);
                if(a.Y>24||a.X>186||a.Z>148)continue;
                int axis=contacts[i+3]/2;
                Vector3 Edge(int k,float d)=>k==0?new Vector3(d,0,0):k==1?new Vector3(0,d,0):new Vector3(0,0,d);
                Vector3 b=a+Edge((axis+1)%3,t.scale*contacts[i+4])+Edge((axis+2)%3,t.scale*contacts[i+5]);
                if(b.Y< -2.8f||b.X< -103||b.Z<5)continue;
                faces.Add((a,b));
            }
        }

        internal void CheckRoutes()
        {
            Require(faces.Count>1_000,"expected imported face samples");
            (float ax,float az,float bx,float bz)[] links = {
                (30,11,-101,146), (50,9,184,7)
            };
            foreach (var link in links)
            {
                var start=new Vector3(link.ax,Terrain(link.ax,link.az)+.043f,link.az);
                var end=new Vector3(link.bx,Terrain(link.bx,link.bz)+.043f,link.bz);
                float length=Vector3.Distance(start,end);
                Require(start.Y> -3.4f&&end.Y> -3.4f&&length>120,"real dry landings");
                float min=MathF.Min(start.Y,end.Y),max=MathF.Max(start.Y,end.Y)+21.1f;
                var nearby=faces.Where(f=>f.max.Y>min&&f.min.Y<max&&
                    f.min.X<=MathF.Max(start.X,end.X)+.36f&&f.max.X>=MathF.Min(start.X,end.X)-.36f&&
                    f.min.Z<=MathF.Max(start.Z,end.Z)+.36f&&f.max.Z>=MathF.Min(start.Z,end.Z)-.36f).ToArray();
                int count=(int)MathF.Ceiling(length*4);
                float minClear=0,selected=-1;
                for(int attempt=0;attempt<SpanChoices67(true);attempt++){
                    float rise=SpanLift67(attempt);
                    minClear=10;
                    for(int i=0;i<=count;i++)
                    {
                        float t=(float)i/count;
                        var at=Vector3.Lerp(start,end,t);
                        at.Y+=LineRise(t,rise);
                        float ground=MathF.Max(Terrain(at.X,at.Z),MathF.Max(
                            MathF.Max(Terrain(at.X+.34f,at.Z),Terrain(at.X-.34f,at.Z)),
                            MathF.Max(Terrain(at.X,at.Z+.34f),Terrain(at.X,at.Z-.34f))));
                        minClear=MathF.Min(minClear,at.Y-ground);
                        foreach(var f in nearby)
                            if(f.min.X<=at.X+.34f&&f.max.X>=at.X-.34f&&f.min.Z<=at.Z+.34f&&f.max.Z>=at.Z-.34f&&
                               f.min.Y<=at.Y+1.80f&&f.max.Y>=at.Y+.097f){minClear=-1;break;}
                        if(minClear<=.15f)break;
                    }
                    if(minClear>.15f){selected=rise;break;}
                }
                Require(selected>0&&minClear>.15f,"saved crossing has no unobstructed lift over the restored sector");
                Console.WriteLine($"PASS Wake custom-save fixture safety sweep: {length:F1} game units, rise {selected:F2}, {count+1} samples, {minClear:F2} minimum floor clearance");
            }
        }
    }
}
