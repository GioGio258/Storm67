using System;

internal static class WeatherCycle67
{
    internal readonly struct State {
        internal readonly float hour,rain,fog;
        internal readonly bool thunder;
        internal State(float hour,float rain,float fog,bool thunder){this.hour=hour;this.rain=rain;this.fog=fog;this.thunder=thunder;}
    }
    static float Ramp(float x){
        x=Math.Max(0,Math.Min(1,x));
        return x*x*(3-2*x);
    }
    internal static State Sample(int map,int preset,float time){
        switch(preset){
            case 1:return new State(17.88f,0,0,false);
            case 2:return new State(map==0?14.3f:17.82f,1,.63f,true);
            case 3:return new State(20.8f,0,.04f,false);
        }
        float seconds=Math.Max(0,time);
        if(map==0){
            // A sustained rain bed with two slow, overlapping envelopes.
            float main=.5f+.5f*MathF.Cos(seconds*.037f);
            float detail=.5f+.5f*MathF.Cos(seconds*.072f);
            float strength=.53f+.36f*main+.1f*detail;
            return new State(14.3f,strength,.22f+.47f*strength,true);
        }
        // Keep the late-afternoon light; rain arrives and recedes on a
        // smooth ~3-minute loop instead of switching on at an objective.
        const float period=184;
        float phase=seconds%period;
        float rain=(phase<58||phase>134)?0:
            .77f*Ramp((phase-58)/19)*(1-Ramp((phase-111)/23));
        return new State(17.88f-.10f*rain,rain,.32f*rain,false);
    }
}
