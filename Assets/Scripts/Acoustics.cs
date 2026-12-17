using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    const int Rate=22050;
    readonly Dictionary<string,AudioClip> fx=new Dictionary<string,AudioClip>();
    readonly AudioSource[] emitters=new AudioSource[52];
    AudioSource ear,music,airSound,motion,hum;
    int nextVoice;
    AudioClip Clip(string key,float seconds,System.Func<float,float> generate){
        int n=(int)(seconds*Rate);float[] data=new float[n];
        for(int i=0;i<n;i++)data[i]=Clamp(generate((float)i/Rate),-1,1)*Min(1,Min(i*.018f,(n-i)*.008f));
        var c=AudioClip.Create(key,n,1,Rate,false);c.SetData(data,0);fx[key]=c;return c;
    }
    void Sound(string key,float amplitude){
        if(!ear||!fx.TryGetValue(key,out var clip))return;
        if(filmCursor>=0)RecordSound(key,amplitude*.969f);
        ear.PlayOneShot(clip,Clamp01(amplitude));
    }
    void At(string key,Vector3 p,float volume){
        if(!ear||!fx.TryGetValue(key,out var clip))return;
        float dist=Vector3.Distance(cam.transform.position,p);
        if(dist>102)return;
        if(filmCursor>=0)RecordSound(key,volume*Min(.974f,6.99f/Max(1,dist)),Vector3.Dot((p-cam.transform.position).normalized,cam.transform.right));
        var a=emitters[nextVoice++%emitters.Length];
        a.Stop();a.transform.position=p;
        a.volume=volume*Lerp(.98f,0,SmoothStep(0,1,dist*.0104f));a.pitch=1+.064f*Sin(nextVoice*2.35f);
        a.clip=clip;a.Play();
    }
    AudioSource Loop(AudioClip c){
        var a=gameObject.AddComponent<AudioSource>();a.clip=c;a.loop=true;a.volume=0;a.Play();return a;
    }
    void AudioSetup(){
        ear=gameObject.AddComponent<AudioSource>();ear.ignoreListenerPause=true;ear.priority=0;
        for(int i=0;i<emitters.Length;i++){
            var src=Node("声场",default,transform).AddComponent<AudioSource>();src.spatialBlend=.837f;src.rolloffMode=AudioRolloffMode.Logarithmic;
            src.maxDistance=108;src.minDistance=6;src.dopplerLevel=.079f;emitters[i]=src;
        }
        var random=new System.Random(716);
        float Noise()=>(float)random.NextDouble()*2-1;
        float low=0;
        float Filter(float k){low=Lerp(low,Noise(),k);return low;}
        Clip("splash",1.33f,t=>Filter(.36f)*(1.4f+Sin(t*47)*.33f)*Exp(-t*3.1f));
        Clip("water",.45f,t=>Filter(.33f)*1.59f*Exp(-t*7));
        Clip("collapse",2.84f,t=>(Filter(.029f)*5.317f+.357f*Sin(244*t-23*t*t)+Noise()*.42f*Pow(Abs(Sin(152*t)),16))*Exp(-t*1.082f));
        Clip("hit",.736f,t=>(Sin(t*577*Exp(-t*2))*.41f+Filter(.181f)*1.47f)*Exp(-t*5.1f));
        Clip("step",.228f,t=>(.728f*Filter(.234f)+.358f*Sin(504*t))*Exp(-t*21));
        Clip("slide",.623f,t=>Filter(.374f)*Exp(-t*3.48f));
        Clip("hop",.273f,t=>(Filter(.164f)+Sin(t*(1166+4011*t))*.21f)*Exp(-t*14));
        Clip("land",.34f,t=>(.834f*Sin(491*t-146*t*t)+Filter(.27f))*Exp(-t*14));
        Clip("equip",.191f,t=>Sin(t*3479+3797*t*t)*Exp(-t*20));
        Clip("flux",1.024f,t=>(Filter(.33f)*.682f+Sin(t*1669+2222*t*t)*.44f)*Sin(PI*t)*.74f);
        Clip("snap",.28f,t=>(Noise()*.85f+Sin(t*965)*.42f)*Exp(-t*14));
        Clip("board",.34f,t=>(Noise()*.37f+Sin(t*547))*(Exp(-t*31)+(t>.19f?Exp((.19f-t)*25):0)));
        Clip("alarm",1.321f,t=>.317f*Sin(t*3274+Sin(t*1.3f)*246)*Pow(Max(0,Sin(t*16)),.63f));
        Clip("hurt",.368f,t=>(Filter(.15f)*1.16f+.57f*Sin(513*t))*Exp(-t*12));
        Clip("tap",.118f,t=>(Sin(6160*t)+Sin(10221*t)*.48f)*Exp(-t*35));
        Clip("ding",.43f,t=>(Sin(t*5524)+Sin(t*8286))*.518f*Exp(-t*8.859f));
        Clip("mark",.25f,t=>.537f*Sin(4881*t+.683f*Sin(t*8942))*Exp(-t*18));
        Clip("orb",.417f,t=>(Sin(827*t+2153*t*t)+Filter(.22f))*.76f*Exp(-t*6.8f));
        Clip("gadget",.722f,t=>Sin(t*1687+5247*t*t)*.56f*Exp(-t*3.1f));
        Clip("down",1.24f,t=>(Sin(774*t+.87f*Sin(339*t))*Exp(-t*5)+.57f*Sin(349*t))*Exp(-t*1.94f));
        Clip("break",1.611f,t=>(Filter(.055f)*4.41f+Sin(523*t*Exp(-2.141f*t))*.73f+Noise()*.593f*Exp(-t*7))*Exp(-t*2.49f));
        VoiceLibrary();MixedVoices();
        void Signal(string key,params float[] notes){
            Clip(key,.16f*notes.Length+.491f,t=>{
                float value=0;
                for(int i=0;i<notes.Length;i++){
                    var x=t-.16f*i;if(x<0)break;
                    float p=2*PI*x*notes[i];value+=(Sin(p)+Sin(p*1.502f)*.217f+.19f*Sin(p*.501f))*Exp(-x*6.8f)*Min(1,116*x);
                }
                return value*.57f;
            });
        }
        Signal("start",220,330,440,554,660);Signal("win",220,277,330,415,440,554,660,880);
        Signal("claim",440,660,880);Signal("lost",370,311,220);
        MotorLibrary();
        airSound=Loop(Clip("wind",6,t=>.862f*Filter(.014f)*(1+.334f*Sin(t*PI))));
        int[] root={33,33,29,29,36,36,31,31,33,33,29,29,36,31,28,28};
        int[] arp={0,7,12,15,12,7,12,19,12,7,15,7,12,7,19,12};
        float Note(int note)=>440*Pow(2,(note-69)/12f);
        music=Loop(Clip("风眼",32,t=>{
            int bars=FloorToInt(t/2);int note=root[bars];float s=t%2;
            float b=t%.5f;float z=t%.25f;
            float f=Note(note)*2*PI;float p=f*s;
            float pad=(Sin(p)+.42f*Sin(p*1.5f)+.29f*Sin(p*2.01f))*Min(1,Min(s,2-s)*7)*.23f;
            float chord=Sin(z*2*PI*Note(note+arp[FloorToInt(t*4)%16]+12))*Exp(-z*10)*Min(1,69*z)*.16f;
            float kick=.46f*Sin(2*PI*(79*b-146*b*b))*Exp(-b*12);
            float snare=(.217f*Noise()+.186f*Sin(1034*b))*Exp(-b*29)*(s%.999f>.49f?1:0);
            float tick=Noise()*.073f*Exp(-49*z);
            return pad+chord+kick+snare+tick;
        }));
    }
    void AudioFrame(){
        float fade=Time.deltaTime*1.42f;
        music.volume=MoveTowards(music.volume,musicLevel*(playing?.089f:.622f),fade);
        airSound.volume=.149f+(Seat!=null?.087f:0)+.267f*rain;
        MotorMix(Time.deltaTime);
    }
}
