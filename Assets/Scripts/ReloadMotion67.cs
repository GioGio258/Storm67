using System;

// Only animation cues in normalized time. The existing reload timer and
// firing scheduler own ammo and cadence; nothing here writes either.
internal static class ReloadMotion67
{
    internal static bool Magazine(int slot)=>slot>=0&&slot<12&&slot!=4&&slot!=11;
    internal const int BoltItem=3;

    internal readonly struct Change
    {
        internal readonly float extract,discard,insert,hand;
        internal readonly bool oldVisible,newVisible;
        internal Change(float extract,float discard,float insert,float hand,bool oldVisible,bool newVisible){
            this.extract=extract;this.discard=discard;this.insert=insert;this.hand=hand;
            this.oldVisible=oldVisible;this.newVisible=newVisible;
        }
    }
    internal static float Cue(float value,float low,float high){
        float s=Math.Max(0,Math.Min(1,(value-low)/Math.Max(.001f,high-low)));
        return s*s*(3-2*s);
    }
    internal static Change Swap(float t,float outAt,float returnAt,float seat,float rest){
        float off=outAt+.066f,start=Math.Max(off+.025f,returnAt-.06f);
        bool fresh=t>=start&&t<seat;
        return new Change(Cue(t,.14f,outAt),Cue(t,outAt,off),Cue(t,start,seat),
            Cue(t,.055f,.21f)*(1-Cue(t,seat,rest)),t<off||t>=seat,fresh);
    }
    internal const int InspectTurns=4;
    internal static bool BoltWaiting(float now,float ready)=>now<ready;
    internal static float ShotDuration(float interval)=>Math.Max(.015f,interval*.95f);
    internal static float BoltPhase(float elapsed,float duration,float reload,float seat,bool empty){
        if(empty&&reload>=seat+.012f&&reload<.989f)return (reload-seat-.012f)/(.989f-seat-.012f);
        return elapsed>0&&elapsed<duration?elapsed/duration:0;
    }
    // Wind-up, sharp pull, brief hold, then a quicker closing stroke and rebound.
    internal static float BoltTravel(float phase)=>Cue(phase,.16f,.37f)*(1-Cue(phase,.52f,.72f))-
        .063f*Cue(phase,.72f,.77f)*(1-Cue(phase,.77f,.85f));
    internal static float BoltLift(float phase)=>Cue(phase,.075f,.20f)*(1-Cue(phase,.725f,.90f));
    internal static float BoltBrace(float phase)=>Cue(phase,.025f,.18f)*(1-Cue(phase,.85f,1));
    internal static float BoltClack(float phase)=>Cue(phase,.69f,.735f)*(1-Cue(phase,.735f,.835f));

    internal const int RevolverItem=4,RevolverCapacity=6;
    internal readonly struct Drum {
        internal readonly float carry,open,roll,insert,settle,lead,handY,handX,handZ;
        internal Drum(float t){
            carry=Cue(t,0,.16f)*(1-Cue(t,.88f,1));
            open=Cue(t,.12f,.245f)*(1-Cue(t,.68f,.82f));
            roll=Cue(t,.245f,.445f);
            insert=Cue(t,.49f,.585f)*(1-Cue(t,.61f,.71f));
            settle=Cue(t,.754f,.805f)*(1-Cue(t,.805f,.863f));
            lead=Cue(t,.11f,.29f)*(1-Cue(t,.73f,.93f));
            handY=-.253f+open*.031f+insert*.027f;
            handX=-.238f+open*.167f+insert*.087f;
            handZ=.362f+open*.037f-insert*.013f;
        }
    }
    internal static Drum Revolver(float t)=>new Drum(t);
    internal static float TubeRound(float p)=>
        Cue(p,.23f,.46f)*(1-Cue(p,.56f,.64f));
}
