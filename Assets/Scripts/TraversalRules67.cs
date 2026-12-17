using System;

// Game-only state transitions kept independent of Unity so profile and
// movement rules can be verified without a graphics device.
internal static class TraversalRules67
{
    internal const float Evacuation = 30f, NormalBoundary = 10f;
    internal const float HoldingBreath = 22f, RecoverBreath = 4f;
    internal const float SurfaceFoot = .924f, DeepestFoot = 10.4f;
    internal static readonly (float ax,float az,float bx,float bz,float rise)[] WakeLinks = {
        (30,11,-101,146,.45f),
        (50,9,184,7,2.70f)
    };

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

    internal static float LineRise(float t,float lift) => .22f+lift*(float)Math.Sin(Math.PI*t);
}
