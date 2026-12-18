using System;

internal struct PadCharge67
{
    internal const float FullAfter=1.05f;
    float elapsed;
    bool held,waitForRelease;
    internal bool Full=>elapsed>=FullAfter;
    internal float Fraction=>elapsed/FullAfter;
    internal void Cancel(bool releaseFirst){
        elapsed=0;held=false;waitForRelease=releaseFirst;
    }
    // Returns a single release, and keeps only a full charge after an empty test.
    internal int Step(bool down,bool pressed,bool eligible,bool contact,float dt){
        if(!eligible){Cancel(down||pressed);return 0;}
        if(waitForRelease){if(!down)waitForRelease=false;return 0;}
        if(down){
            held=true;elapsed=Math.Min(FullAfter,elapsed+Math.Max(0,dt));
            return 0;
        }
        if(!held&&!pressed)return 0;
        held=false;
        if(!contact){if(!Full)elapsed=0;return 0;}
        int hp=Full?100:50;elapsed=0;return hp;
    }
}

internal static class SupportRules67
{
    internal const float WeldPulse=12, PadsQuickHit=30, PadsChargedHit=55, StimSpan=.77f;
    static float Blend(float a,float b,float t){
        float p=Math.Max(0,Math.Min(1,(t-a)/(b-a)));
        return p*p*(3-2*p);
    }
    internal static void Stim(float phase,out float draw,out float press,out float tuck){
        draw=Blend(0,.26f,phase)*(1-Blend(.63f,1,phase));
        press=Blend(.28f,.46f,phase)*(1-Blend(.60f,.78f,phase));
        tuck=Blend(.53f,.78f,phase)*(1-Blend(.81f,1,phase));
    }
}
