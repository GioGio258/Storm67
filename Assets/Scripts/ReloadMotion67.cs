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
    internal static float BoltTravel(float phase)=>Cue(phase,.09f,.43f)*(1-Cue(phase,.58f,.96f));
    internal static float BoltLift(float phase)=>Cue(phase,0,.21f)*(1-Cue(phase,.72f,1));
    internal static float TubeRound(float p)=>
        Cue(p,.23f,.46f)*(1-Cue(p,.56f,.64f));
}
