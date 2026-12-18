using System;

internal static class PresentationTuning67
{
    internal static float AimTurn(bool aiming,float magnification)=>
        aiming?Math.Min(.58f,1f/(1.55f+.65f*(Math.Max(1f,magnification)-1f))):1f;

    const float QuietRain=.20f;
    internal static float RainVolume(float rain,bool inside,bool wake,bool mainMenu,bool match=false)=>
        rain*(inside?.124f:.31f)*(mainMenu?(wake?.42f*QuietRain:1f):match?QuietRain:1f);

    internal const float SmokeThreshold=.35f;
    internal static bool DamageSmoke(float health,float maximum,bool visible)=>
        visible&&health>0&&maximum>0&&health<maximum*SmokeThreshold;
    internal static float SmokeInterval(float healthFraction)=>
        .19f+.25f*Math.Max(0,Math.Min(1,healthFraction/SmokeThreshold));
}
