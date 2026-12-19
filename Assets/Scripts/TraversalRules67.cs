using System;
using System.Collections.Generic;

// Game-only state transitions kept independent of Unity so profile and
// movement rules can be verified without a graphics device.
internal static class TraversalRules67
{
    internal const float Evacuation = 30f, NormalBoundary = 10f;
    internal const float HoldingBreath = 22f, RecoverBreath = 4f;
    internal const float SurfaceFoot = .924f, DeepestFoot = 10.4f;

    // Fill the Wake 3A/3B bay between the two groups of playable lanes.
    static float Edge((float x,float z) a,(float x,float z) b,(float x,float z) p)=>
        (b.x-a.x)*(p.z-a.z)-(b.z-a.z)*(p.x-a.x);
    internal static (float x,float z)[] FrontHull(List<(float x,float z)> points){
        if(points.Count<3)return Array.Empty<(float,float)>();
        points.Sort((a,b)=>a.x!=b.x?a.x.CompareTo(b.x):a.z.CompareTo(b.z));
        var hull=new List<(float x,float z)>(points.Count*2);
        void Add((float x,float z) p,int start){
            while(hull.Count>=start+2&&Edge(hull[hull.Count-2],hull[hull.Count-1],p)<=0)
                hull.RemoveAt(hull.Count-1);
            hull.Add(p);
        }
        foreach(var p in points)Add(p,0);
        int turn=hull.Count-1;
        for(int i=points.Count-2;i>=0;i--)Add(points[i],turn);
        hull.RemoveAt(hull.Count-1);
        return hull.ToArray();
    }
    internal static bool InFrontHull((float x,float z)[] hull,(float x,float z) p){
        if(hull==null||hull.Length<3)return false;
        for(int i=0;i<hull.Length;i++)if(Edge(hull[i],hull[(i+1)%hull.Length],p)<0)return false;
        return true;
    }
    internal static float FlightDamage(bool tow,bool wing,float basePower,float hitPoints)=>
        Math.Max(basePower,hitPoints*(tow||wing?1f:.8f));

    internal static bool GrantsEvacuation(int oldMask,int newMask,int team) =>
        (oldMask & (1<<team)) != 0 && (newMask & (1<<team)) == 0;

    internal static (float spent,float left) BoundaryTime(
        bool evacuating,bool wasEvacuating,float ordinarySpent,float end,float now,float dt)
    {
        float left = evacuating ? Math.Max(0,end-now)
            : Math.Max(0,NormalBoundary-(wasEvacuating ? 0 : ordinarySpent)-dt);
        float spent = evacuating ? Math.Max(.001f,Evacuation-left) : NormalBoundary-left;
        return (spent,left);
    }

    internal static byte TintZone(int open,int joined,int bit) => (open&bit)==0 ? (byte)0 :
        (joined&bit)==0 ? (byte)96 : open==3 ? (byte)255 : (byte)176;

    internal static bool WaterKit(int slot) => slot==1 || slot==4;

    internal static bool CanUseFirearm(int slot,bool swimming,bool onCable,bool crossing,bool joining) =>
        slot>=0 && slot<2 && (!swimming || slot==1) && (!onCable || crossing && !joining);

    internal static float Breath(float value,bool submerged,float dt) =>
        Math.Max(0,Math.Min(1,value+(submerged ? -dt/HoldingBreath : dt/RecoverBreath)));

    internal static float SwimTarget(float water,float soil,bool dive) =>
        dive ? Math.Min(water-SurfaceFoot,Math.Max(water-DeepestFoot,soil+.09f)) : water-SurfaceFoot;

    // Long saved beach crossings can arch over restored buildings or trees.
    // Keep the in-game search order and the offline sweep in sync.
    internal static int SpanChoices67(bool longCrossing)=>longCrossing?16:5;
    internal static float SpanLift67(int index)=>index<5?.45f+index*.75f:4+(index-5)*1.5f;
    internal static float LineRise(float t,float lift) => .22f+lift*(float)Math.Sin(Math.PI*t);
}
