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
    internal static (float x,float z) CornerAnchor(int lane)=>lane switch {
        0=>(-130,228),1=>(-142,234),2=>(-289,-34),_=>(-299,-20)
    };
    internal static bool CornerLanding(int lane,float x,float z,float dry,float openSea,float spacing)=>
        dry>=.29f&&openSea<=.07f&&spacing>=8.5f&&
        (lane<2?z>=222&&z<=236&&x>=-146&&x<=-114:x>=-301&&x<=-282&&z>=-39&&z<=1);
    internal static (float x,float z) WestAnchor(int lane)=>lane==2?(-289,-36):(-298,-22);
    internal static bool WestLanding(float x,float dry,float seaward,float depthSeparation)=>
        x>=-303&&x<=-273&&dry>=.29f&&seaward<=.07f&&depthSeparation>=8.5f;
    internal static int SearchReach(int pass)=>pass switch {0=>29,1=>36,2=>40,3=>61,_=>92};
}
