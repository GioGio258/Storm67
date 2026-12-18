using System;

internal struct FrontProgress67
{
    int objective,front,life;
    float x,z,since;
    internal bool Circling(int objective,int front,int life,float now,float x,float z,bool moving){
        if(!moving||since<=0||this.objective!=objective||this.front!=front||this.life!=life){
            this.objective=objective;this.front=front;this.life=life;
            this.x=x;this.z=z;since=moving?now:0;return false;
        }
        float a=x-this.x,b=z-this.z;
        if(a*a+b*b>14.44f){this.x=x;this.z=z;since=now;return false;}
        if(now-since<3.1f)return false;
        this.x=x;this.z=z;since=now;return true;
    }
}

internal static class FrontRecovery67
{
    internal static bool LandSpawn(bool inside,int mask,int team,bool drivable,bool clear)=>
        inside&&(mask&(1<<team))!=0&&drivable&&clear;
    // Two separated arrivals near each of the two screenshot positions.
    internal static (float x,float z) CornerAnchor(int lane)=>lane switch {
        0=>(-156,261),1=>(-147,253),2=>(-307,6),_=>(-297,3)
    };
    internal static bool CornerLanding(int lane,float x,float z,float dry,float openSea,float spacing)=>
        dry>=.32f&&openSea<=.07f&&spacing>=6.5f&&
        (lane<2?z>=244&&z<=274&&x>=-175&&x<=-135:x>=-318&&x<=-284&&z>=-9&&z<=14);
    internal static float DockRadius(int lane)=>lane<2?16:14;
    // Retained for the older west coast regression fixture.
    internal static (float x,float z) WestAnchor(int lane)=>lane==2?(-289,-36):(-298,-22);
    internal static bool WestLanding(float x,float dry,float seaward,float depthSeparation)=>
        x>=-303&&x<=-273&&dry>=.29f&&seaward<=.07f&&depthSeparation>=8.5f;
    internal static int SearchReach(int pass)=>pass switch {0=>29,1=>36,2=>40,3=>61,_=>92};
}
