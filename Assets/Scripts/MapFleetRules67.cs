using System;

internal static class MapFleetRules67
{
    internal static int MapStock(bool vegasBreach,int team,int strength,int kind){
        if(kind==2)return strength>=32?4:3;
        if(vegasBreach)return kind==1&&team==1?0:1;
        return strength>=32?2:1;
    }
    internal static bool ManualDeckRoll(bool carrier,bool player,bool legacy)=>carrier&&player&&!legacy;
    internal const float RotationSpeed=27;
    internal static bool FinishRoll(float speed,float climb)=>speed>=RotationSpeed&&climb>.20f;
    internal static float RollTarget(float throttle,float full)=>
        throttle>0?Math.Min(full,39)*throttle:throttle<0?-5*-(throttle):0;
}
