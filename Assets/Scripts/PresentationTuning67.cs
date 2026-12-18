using System;

internal enum Page { Boot, Lobby, Setup, Guide, Options, Deploy, Play, Down, Pause, Results, Orders, Record, Survey, Studio }

internal static class PresentationTuning67
{
    internal static float AimTurn(bool aiming,float magnification)=>
        aiming?Math.Min(.58f,1f/(1.55f+.65f*(Math.Max(1f,magnification)-1f))):1f;

    const float QuietRain=.20f;
    internal static bool QuietTitleWeather(bool wake,Page page,bool playing)=>
        !playing&&wake&&(page==Page.Boot||page==Page.Lobby||page==Page.Setup||page==Page.Guide||
            page==Page.Options||page==Page.Record);
    internal static float WeatherAccent(bool wake,Page page,bool playing)=>
        QuietTitleWeather(wake,page,playing)?QuietRain:1f;
    internal static float RainVolume(float rain,bool inside,bool wake,Page page,bool playing){
        // The title's settings and setup keep its mix. Those same pages opened
        // during a match retain match audio. Tour and editor are separate previews.
        bool preview=page==Page.Survey||page==Page.Studio;
        float gain=preview?1f:playing?QuietRain:QuietTitleWeather(wake,page,playing)?.42f*QuietRain:1f;
        return rain*(inside?.124f:.31f)*gain;
    }

    internal const float SmokeThreshold=.35f;
    internal static bool DamageSmoke(float health,float maximum,bool visible)=>
        visible&&health>0&&maximum>0&&health<maximum*SmokeThreshold;
    internal static float SmokeInterval(float healthFraction)=>
        .19f+.25f*Math.Max(0,Math.Min(1,healthFraction/SmokeThreshold));
}


// In title portrait units, never used by equipped or ground-world weapons.
internal static class WeaponPortrait67
{
    internal static float Scale(float coreWidth,float fullWidth,float fullHeight,float aspect,bool compact){
        float desired=compact?.67f:.965f;
        float horizontal=Math.Min(compact?.80f:1.09f,.76f*Math.Max(1,aspect));
        float s=Math.Min(desired/Math.Max(.01f,coreWidth),
            Math.Min(horizontal/Math.Max(.01f,fullWidth),.54f/Math.Max(.01f,fullHeight)));
        return Math.Max(.015f,Math.Min(s,6f));
    }
    internal static float AnchorX(float aspect)=>.681f+.034f*Math.Max(0,Math.Min(1,(aspect-1.25f)/.527f));
    internal static float LimitProjection(float scale,float origin,float depth,float step,float stepDepth,float min,float max){
        // Intersect the model corner's ray with each viewport plane. This
        // uses perspective, so an optic nearer the camera cannot get cropped
        // merely because its orthographic width looked small enough.
        float positive=step-max*stepDepth,negative=min*stepDepth-step;
        if(positive>.00001f)scale=Math.Min(scale,(max*depth-origin)/positive);
        if(negative>.00001f)scale=Math.Min(scale,(origin-min*depth)/negative);
        return Math.Max(.015f,scale);
    }
    internal static float GripFraction(bool offHand,bool compact)=>offHand?(compact?.57f:.76f):(compact?.28f:.35f);
}
