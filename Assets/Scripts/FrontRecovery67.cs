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
    internal static (float x,float z) RemadeAnchor(int lane)=>lane switch {
        0=>(-153.81573f,262.38943f),1=>(-141.4813f,250.09949f),
        2=>(-308.14674f,-.30334f),_=>(-297.84674f,-5.67296f)
    };
    internal static bool CornerLanding(int lane,float x,float z,float dry,float openSea,float spacing)=>
        dry>=.32f&&openSea<=.07f&&spacing>=6.5f&&
        (lane<2?z>=244&&z<=274&&x>=-175&&x<=-135:x>=-318&&x<=-284&&z>=-9&&z<=14);
    internal static float DockRadius(int lane)=>lane<2?16:14;
    // The standing floor and actual rider curve differ by no more than a short step.
    internal const float MaxDockStep=.44f, PlatformArrival=1.50f, PlatformDeparture=2.34f, GripHeight=2.191f;
    internal static float DockStep(int pass)=>pass switch {0=>.10f,1=>.26f,_=>MaxDockStep};
    internal static int DeckAttempts=>160;
    internal static int ShoreAttempts(bool wider)=>wider?384:192;
    internal static float DeckOffset(int sample)=>1.95f*(float)Math.Sqrt(sample);
    internal static float ShoreOffset(int lane,bool wider,int sample)=>
        (DockRadius(lane)+(wider?17:0))*(float)Math.Sqrt(sample/(float)(ShoreAttempts(wider)-1));
    internal static float DockTurn(int sample)=>sample*137.50776f;
    // Slab intersection, shared by the actual clearance check and standalone fixtures.
    internal static bool InsideSpanBox(float ax,float ay,float az,float bx,float by,float bz,
        float x0,float y0,float z0,float x1,float y1,float z1){
        float start=0,end=1;
        bool Axis(float a,float b,float low,float high){
            float d=b-a;
            if(Math.Abs(d)<.00001f)return a>=low&&a<=high;
            float t0=(low-a)/d,t1=(high-a)/d;
            if(t0>t1)(t0,t1)=(t1,t0);
            start=Math.Max(start,t0);end=Math.Min(end,t1);return start<=end;
        }
        return Axis(ax,bx,x0,x1)&&Axis(ay,by,y0,y1)&&Axis(az,bz,z0,z1);
    }
    // Retained for the older west coast regression fixture.
    internal static (float x,float z) WestAnchor(int lane)=>lane==2?(-289,-36):(-298,-22);
    internal static bool WestLanding(float x,float dry,float seaward,float depthSeparation)=>
        x>=-303&&x<=-273&&dry>=.29f&&seaward<=.07f&&depthSeparation>=8.5f;
    internal static int SearchReach(int pass)=>pass switch {0=>29,1=>36,2=>40,3=>61,_=>92};
}
