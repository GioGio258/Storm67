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
