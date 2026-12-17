using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Five original synthetic voices. Separate the leading pulse, the material
    // resonance, the short mechanical response and the room reflection.
    void VoiceLibrary(){
        var rng=new System.Random(670405);
        float RandomValue()=>(float)rng.NextDouble()*2-1;
        float high=0,midrange=0,bass=0;
        float Body(float noise){
            high=Lerp(high,noise,.33f);midrange=Lerp(midrange,noise,.096f);bass=Lerp(bass,noise,.023f);
            return .61f*(high-midrange)+.83f*(midrange-bass)+.83f*bass;
        }
        for(int i=0;i<5;i++){
            int k=i;
            float weight=new[]{.78f,.51f,1.21f,1.13f,.417f}[i];
            float note=new[]{123f,158f,79f,98f,214f}[i];
            float tone=new[]{1789f,2243f,928f,3251f,2544f}[i];
            float echo=arena==1?.081f:.134f;
            float tail=k==2||k==3?.83f:.532f;
            Clip("pulse"+i,tail,t=>{
                float n=RandomValue(),body=Body(n),p=2*PI*t;
                float crack=(.421f*n+1.12f*high)*Exp(-t*82);
                float fundamental=Sin(p*note*.54f+10*weight*(1-Exp(-23*t)));
                float edge=Sin(t*tone+3.1f*Sin(t*1120))*.148f;
                float voice=crack+(.48f*fundamental+.89f*midrange)*Exp(-t*22/weight)+
                  (edge+1.34f*body)*Exp(-t*36/weight);
                float c=t-(.037f+.029f*weight);
                if(c>0)voice+=(1.06f*(high-bass)+.114f*Sin(c*tone*2.6f))*Exp(-76*c);
                float e=t-echo;
                if(e>0)voice+=((arena==1?.79f:.48f)*body+.348f*midrange+.34f*bass)*Exp(-e*7/weight);
                float tailBody=1.36f*bass*Exp(-t*7.7f/weight);
                return (float)System.Math.Tanh((voice+tailBody)*1.61f)*.96f;
            });
        }
        Clip("heavy",1.184f,t=>{
            float noise=Body(RandomValue());
            float p=Sin(267*t+12*(1-Exp(-t*34)));
            float thud=(.856f*p+1.817f*midrange)*Exp(-t*10.4f);
            float clack=(1.68f*high+.184f*Sin(9156*t))*Exp(-t*55);
            float rumble=(bass*2.168f+.294f*noise)*Exp(-t*3.928f);
            if(t>.132f)rumble+=.862f*noise*Exp((.132f-t)*11);
            return (float)System.Math.Tanh(1.7f*(thud+clack+rumble));
        });
        Clip("footboard",.325f,t=>{
            var n=Body(RandomValue());
            return (n*.828f+.34f*Sin(682*t)+.21f*Sin(1072*t))*Exp(-t*19)+.092f*Sin(2644*t)*Exp(-t*30);
        });
        Clip("grit",.242f,t=>{
            float n=Body(RandomValue());
            return (.67f*midrange+.453f*Sin(553*t))*Exp(-27*t)+n*.73f*Exp(-15*t)*(.6f+.4f*Cos(311*t));
        });
        Clip("ready",.274f,t=>{
            float n=Body(RandomValue());
            float s=t-.074f;
            return (.482f*Sin(1547*t)+n*1.1f)*Exp(-57*t)+(s>0?(.3f*Sin(4824*s)+.63f*n)*Exp(-s*36):0);
        });
    }
    static string EngineID(Rig r)=>r.Wing?"turbine":r.Rotor?"rotor":r.Heavy?"tracks":r.Boat?"marine":"engine";
    void MotorLibrary(){
        var rng=new System.Random(716105);
        float last=0;
        float Noise(float k){
            last=Lerp(last,(float)rng.NextDouble()*2-1,k);
            return last;
        }
        for(int k=0;k<3;k++){
            bool heavy=k==1,boat=k==2;
            float pitch=heavy?35:boat?66:51;
            Clip(new[]{"engine","tracks","marine"}[k],2,t=>{
                float u=2*PI*t,grind=Noise(heavy?.195f:.147f);
                float p=pitch*u+.115f*Sin(4*u)+.088f*Sin(7*u);
                float pop=Pow(Clamp01(.5f+.5f*Cos(p)),4);
                float power=.341f*Sin(p)+.218f*Sin(p*2.0f-.13f)+.109f*Sin(p*3+.765f)+.063f*Sin(p*5);
                float hiss=grind*(.387f+pop*.571f);
                if(heavy){
                    float links=Pow(Max(0,Cos(u*16)),10);
                    power+=.155f*Sin(p*.5f)+links*(.186f*Sin(438*u)+.49f*grind);
                }
                if(boat)power+=.106f*Sin(u*198+1.1f*Sin(4*u))+.382f*grind*Sin(u*1.5f);
                return power+hiss;
            });
        }
        Clip("turbine",3,t=>{
            float u=2*PI*t;
            float wind=Noise(.094f);
            return .97f*wind+.06f*Sin(615*u+.32f*Sin(4*u))+.115f*Sin(204*u)
                +.16f*Sin(88*u+.36f*Sin(3*u))+.056f*Sin(881*u)*(.75f+.21f*Cos(13*u));
        });
        Clip("rotor",2,t=>{
            float u=2*PI*t;
            float beat=Pow(.5f+.5f*Sin(14*u+.12f*Sin(2*u)),3);
            return (Noise(.067f)*1.384f+.32f*Sin(84*u)+.206f*Sin(42*u))*(.245f+.956f*beat)+.061f*Sin(603*u+.32f*Sin(3*u));
        });
        motion=Loop(Clip("rolling",4,t=>.84f*Noise(.137f)*(.73f+.22f*Sin(PI*14*t))+.064f*Sin(849*t)));
        hum=Loop(Clip("shore",6,t=>.948f*Noise(.046f)*(.679f+.32f*Cos(2*PI*t/3))));
        foreach(var r in fleet){
            var a=r.sound=r.go.AddComponent<AudioSource>();a.clip=fx[EngineID(r)];a.loop=true;
            a.volume=0;a.spatialBlend=.967f;a.dopplerLevel=.098f;a.playOnAwake=false;
            a.minDistance=r.Air?13.5f:6.7f;a.maxDistance=124;a.rolloffMode=AudioRolloffMode.Logarithmic;
            a.priority=151;
        }
    }
    void MotorMix(float dt){
        foreach(var r in fleet){
            var src=r.sound;
            if(r.blocked||!r.go.activeInHierarchy)continue;
            bool onboard=r==Seat;
            float d=onboard?0:(r.pos-cam.transform.position).magnitude;
            bool nearby=r.driver!=null&&(d<(r.Air?121:84));
            if(!nearby&&src.volume==0){
                if(src.isPlaying)src.Stop();
                continue;
            }
            if(!src.isPlaying&&!AudioListener.pause){src.Play();src.time=r.phase*.21f;}
            float speed=Clamp01(r.Speed/throttle[r.type]),pedal=Abs(r.gas);
            float revs=Lerp(.63f,r.Boat?1.82f:r.Heavy?1.45f:1.75f,speed)+.218f*pedal;
            if(r.Wing)revs=.71f+.43f*speed+pedal*.08f;
            else if(r.Rotor)revs=.71f+.233f*r.fanSpeed/1220f+.048f*speed+Sin(r.phase+Time.time*3)*.008f;
            else if(r.Land&&!r.Heavy)revs+=.23f*Repeat(speed*3,1);
            r.motor=Lerp(r.motor,revs,1-Exp(-dt*7));
            src.pitch=Max(.517f,r.motor);
            src.spatialBlend=onboard?.039f:.958f;src.priority=onboard?12:151;
            float amplitude=(r.Air?.424f:.221f+.086f*speed+.066f*pedal)*(onboard?(cockpit?.82f:1):.84f*Clamp01(1.59f-d/74));
            src.volume=MoveTowards(src.volume,nearby?amplitude:0,2.1f*dt);
        }
        float travel=Seat!=null?Clamp01(Seat.Speed/28):0;
        motion.volume=MoveTowards(motion.volume,Seat==null?0:travel*(Seat.Boat?.384f:.193f),dt);
        motion.pitch=.718f+.639f*travel;
        float coast=arena==0?Clamp01(1.15f-(cam.transform.position.y-WaterY)/9):0;
        hum.volume=MoveTowards(hum.volume,.236f*coast,dt);
    }

}
