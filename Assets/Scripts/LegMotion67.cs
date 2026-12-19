using System;

internal static class LegMotion67
{
    static float Unit(float t)=>Math.Max(0,Math.Min(1,t));
    internal static float LocalCrouchDrop(float blend)=>.29f*Unit(blend);
    internal static float LocalCrouchBack(float pitch,float crouch)=>.122f+(.217f-.061f*crouch)*Soft((pitch-46)/37)+.052f*crouch;
    internal static float Damp(float from,float to,float dt,float response)=>
        from+(to-from)*(1-(float)Math.Exp(-Math.Max(0,dt)*response));
    internal static float Share(float run,float crouch)=>.61f-.17f*Unit(run)+.04f*Unit(crouch);
    internal static float VisualSpeed(float speed)=>speed*(.77f-.19f*Unit((speed-2)/6));
    internal static float StepHalf(float run,float crouch)=>(.19f+.10f*Unit(run))*(1-.27f*Unit(crouch));
    // The supplied 60 Hz motion study repeats in ~50, 36 and 30 frames.
    // Follow its rhythm while easing out of a halt and into the faster gaits.
    internal static float Cadence(float speed,float half,float share){
        float travel=Math.Max(0,speed)*share/(2*half);
        float gait=.95f+.97f*Soft((speed-3f)/1.97f);
        return Math.Min(travel,gait);
    }
    internal const float LoopSeam=.87f;
    internal static float Run(float speed)=>Soft((speed-3.3f)/(8.25f-3.3f));
    internal static float PelvisDrop(float run,float crouch,float sink,float slide,float move)=>.018f+.080f*run+.29f*crouch+sink+.133f*slide+.032f*move;
    internal static float FootLift(float run,float crouch)=>(.083f+.098f*run)*(1-.90f*crouch);
    internal static float SlideReach(int side)=>.35f+side*.10f;
    internal static float LoopTail(float phase)=>Soft((phase-LoopSeam)/(1-LoopSeam));
    internal static bool PlayLandingVoice(bool sliding,bool queued,bool legacy)=>legacy||!sliding&&!queued;
    internal static float Soft(float f){float t=Unit(f);return t*t*(3-2*t);}
    internal static float Cycle(float phase,float dt,float speed,float half,float share){
        float p=phase+dt*Cadence(speed,half,share);
        return p-(float)Math.Floor(p);
    }
    internal static void Foot(float phase,float half,float share,float up,out float stride,out float lift){
        phase-=(float)Math.Floor(phase);
        // Use a steady stance stroke. Swing uses
        // continuous position and velocity at both the toe-off and contact.
        if(phase<=share){stride=half*(1-2*phase/share);lift=0;return;}
        float t=(phase-share)/(1-share),t2=t*t,t3=t2*t;
        float tangent=-2*half*(1-share)/share;
        stride=-half+2*half*(3*t2-2*t3)+tangent*(2*t3-3*t2+t);
        // Flex the knee early on recovery and reach forward before landing.
        float recovery=t+.32f*t*(1-t);
        lift=up*16*recovery*recovery*(1-recovery)*(1-recovery);
    }
    internal static void Joint(float upper,float lower,float target,out float reach,out float along,out float away){
        float limit=upper+lower-.008f;
        // Smooth arrival at full extension. A hard clamp changes knee
        // velocity abruptly when the heel touches down.
        float proximity=Unit(1-Math.Abs(target-limit)/.028f);
        reach=Math.Max(Math.Abs(upper-lower)+.006f,Math.Min(limit,target)-.007f*proximity*proximity);
        along=(upper*upper-lower*lower+reach*reach)/(2*reach);
        away=(float)Math.Sqrt(Math.Max(0,upper*upper-along*along));
    }
}


internal struct LegBlend67
{
    internal float Speed,Air,Slide,Travel,Crouch,Impact;
    internal bool Grounded;
    float noContact,impactAim;
    internal void Reset(){
        Speed=Air=Slide=Travel=Crouch=Impact=impactAim=noContact=0;Grounded=true;
    }
    internal void Step(bool touching,bool rising,bool sliding,float speed,float crouch,float vertical,float dt){
        bool wasGrounded=Grounded;
        noContact=touching&&!rising?0:noContact+dt;
        Grounded=!rising&&(touching||wasGrounded&&noContact<.060f);
        if(!wasGrounded&&Grounded&&Air>.25f&&!sliding)impactAim=Math.Min(.87f,Math.Max(0,(-vertical-2.8f)*.11f));
        Impact=LegMotion67.Damp(Impact,sliding?0:impactAim,dt,19);
        impactAim=LegMotion67.Damp(impactAim,0,dt,11);
        Speed=LegMotion67.Damp(Speed,Math.Max(0,Math.Min(9,speed)),dt,7.6f);
        Air=LegMotion67.Damp(Air,Grounded?0:1,dt,Grounded?14:10);
        Slide=LegMotion67.Damp(Slide,sliding?1:0,dt,sliding?10:8);
        Travel=LegMotion67.Damp(Travel,Math.Min(1,Speed/.95f),dt,13);
        float goal=LegMotion67.Damp(Crouch,crouch,dt,14);
        Crouch+=Math.Max(-3.6f*dt,Math.Min(3.6f*dt,goal-Crouch));
    }
}
