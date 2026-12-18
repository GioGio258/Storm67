using System;

internal static class LegMotion67
{
    static float Unit(float t)=>Math.Max(0,Math.Min(1,t));
    internal static float Damp(float from,float to,float dt,float response)=>
        from+(to-from)*(1-(float)Math.Exp(-Math.Max(0,dt)*response));
    internal static float Share(float run,float crouch)=>.68f-.17f*Unit(run)+.04f*Unit(crouch);
    internal static float VisualSpeed(float speed)=>speed*(.77f-.19f*Unit((speed-2)/6));
    internal static float StepHalf(float run,float crouch)=>(.26f+.15f*Unit(run))*(1-.32f*Unit(crouch));
    internal static float Cycle(float phase,float dt,float speed,float half,float share){
        float p=phase+dt*Math.Max(0,speed)*share/(2*half);
        return p-(float)Math.Floor(p);
    }
    internal static void Foot(float phase,float half,float share,float up,out float stride,out float lift){
        phase-=(float)Math.Floor(phase);
        // During stance the foot recedes at the exact pace of the body. Swing uses
        // continuous position and velocity at both the toe-off and contact.
        if(phase<=share){stride=half*(1-2*phase/share);lift=0;return;}
        float t=(phase-share)/(1-share),t2=t*t,t3=t2*t;
        float tangent=-2*half*(1-share)/share;
        stride=-half+2*half*(3*t2-2*t3)+tangent*(2*t3-3*t2+t);
        lift=up*16*t2*(1-t)*(1-t);
    }
    internal static void Joint(float upper,float lower,float target,out float reach,out float along,out float away){
        reach=Math.Max(Math.Abs(upper-lower)+.006f,Math.Min(upper+lower-.008f,target));
        along=(upper*upper-lower*lower+reach*reach)/(2*reach);
        away=(float)Math.Sqrt(Math.Max(0,upper*upper-along*along));
    }
}
