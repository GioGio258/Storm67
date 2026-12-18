using System;

internal struct SprintLatch67
{
    internal bool On{get;private set;}
    internal bool Update(bool forwardHeld,bool pressed,bool onFoot){
        if(!onFoot||!forwardHeld)On=false;
        else if(pressed)On=true;
        return On;
    }
    internal void Clear()=>On=false;
}

internal static class SprintSlide67
{
    internal const float Duration=.54f, Recovery=.98f, MinimumSpeed=6.05f;
    internal static bool CanStart(bool wasSprinting,float speed,bool crouchPressed,bool grounded,bool blocked,float now,float ready)=>
        wasSprinting&&speed>=MinimumSpeed&&crouchPressed&&grounded&&!blocked&&now>=ready;
    internal static float Speed(float elapsed,float normalForward){
        float t=Math.Max(0,Math.Min(1,elapsed/Duration));
        float grade=Math.Max(-.5f,Math.Min(.5f,normalForward));
        return (3.45f+6.7f*(1-t)*(1-t))*(1+.32f*grade);
    }
    internal static bool HitWall(bool sides,float projected,float expected)=>sides&&projected<.50f*expected;
}

// Only an actual sprint take-off opens the buffer; the first landing consumes it.
internal struct JumpSlide67
{
    bool armed,pending;
    internal bool Armed=>armed;
    internal bool Pending=>armed&&pending;
    internal void TakeOff(bool sprinting){armed=sprinting;pending=false;}
    internal bool Step(bool blocked,bool grounded,bool crouchPressed,out bool bufferCrouch){
        bufferCrouch=false;
        if(blocked){Clear();return false;}
        if(!armed)return false;
        pending|=crouchPressed;
        if(!grounded){bufferCrouch=pending;return false;}
        bool start=pending;
        Clear();
        return start;
    }
    internal void Clear(){armed=pending=false;}
}

internal static class WingWheel67
{
    // From slot 3, scroll down wraps to slot 1, and scroll up steps back to slot 2.
    internal static int Next(int current,float wheel)=>current==2?(wheel<0?0:1):1-current;
}
