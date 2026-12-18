using System;

internal struct KitHold67
{
    internal const float UseAfter=.46f;
    float time;
    bool spent;
    internal float Fraction=>spent?0:Math.Min(1,time/UseAfter);
    internal bool Tick(bool held,bool eligible,float dt){
        if(!held){time=0;spent=false;return false;}
        if(!eligible){time=0;spent=true;return false;}
        if(spent)return false;
        time+=Math.Max(0,dt);
        if(time<UseAfter)return false;
        spent=true;return true;
    }
    internal void Cancel(){time=0;spent=true;}
}
internal static class KitRules67
{
    internal const float RoverSlopeNormal=.41f;
    internal static bool RoverRise(float vertical,float horizontal,bool incline)=>vertical>=-.44f&&
        vertical<=(incline?Math.Min(.45f,.11f+horizontal*2.55f):.34f);
    internal const float ToyHealth=50,DetectorHealth=25;
    internal const float ScoutHeight=38f;
    internal const int SmokeRounds=3,MineStock=3;
    internal const float MineDamage=146,MineRadius=5.3f,MinePush=4.9f;
    internal static int FourthBudget(int gameClass)=>gameClass==1?SmokeRounds:1;
    internal static bool UseOnce(ref int stock){
        if(stock<=0)return false;
        stock--;return true;
    }
    internal static bool CanUseRelay(int ownerTeam,int ownerSquad,int team,int squad,bool live,bool open)=>
        ownerTeam==team&&ownerSquad==squad&&live&&open;
}
