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


internal static class CabinRules67
{
    // Local camera mounts in project units. Driver, equipment seat, then passenger.
    internal enum Kind { Armored,Tank,Helicopter,Boat,Plane,Bike }
    internal static (float x,float y,float z,float fov,int shell) Mount(Kind kind,int seat)=>kind switch {
        Kind.Armored=>seat==0?(-.54f,1.91f,1.63f,73,0):seat==1?(-.57f,2.63f,-.42f,78,1):(.59f,1.94f,.92f,75,2),
        Kind.Tank=>seat==0?(.22f,1.93f,2.03f,67,0):seat==1?(-.61f,3.02f,.29f,75,1):(.76f,2.99f,-.74f,79,2),
        Kind.Helicopter=>seat==0?(.17f,2.55f,2.36f,76,0):seat==1?(-.34f,2.23f,2.96f,72,1):(.52f,2.15f,.76f,77,2),
        Kind.Boat=>seat==0?(-.42f,2.31f,1.08f,77,0):seat==1?(.63f,2.36f,1.82f,81,1):(.79f,1.87f,-1.21f,81,2),
        Kind.Plane=>(0,1.49f,3.7f,79,0),
        _=>seat==0?(0,1.68f,.35f,76,0):(.30f,1.69f,-.50f,81,2)
    };
    internal static float BikeImpact(float speed,float facing,bool structure)
        =>structure&&speed>=3&&facing>.33f?Math.Min(6.5f,1.4f+.38f*(speed-3)*facing):0;
}
