using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    const int Rate=SoundForge67.Rate;
    readonly Dictionary<string,AudioClip> fx=new Dictionary<string,AudioClip>();
    readonly AudioSource[] emitters=new AudioSource[52];
    readonly AudioLowPassFilter[] airCuts=new AudioLowPassFilter[52];
    readonly Dictionary<string,AudioClip> nearVariants=new Dictionary<string,AudioClip>();
    readonly Dictionary<string,AudioClip> farVariants=new Dictionary<string,AudioClip>();
    readonly Dictionary<string,string> nearKeys=new Dictionary<string,string>(),farKeys=new Dictionary<string,string>();
    int nextLocalSound;
    AudioSource ear,music,airSound,motion,hum;
    int nextVoice;
    AudioClip Clip(string key,float seconds,System.Func<float,float> generate){
        int n=(int)(seconds*Rate);float[] data=new float[n];
        for(int i=0;i<n;i++)data[i]=Clamp(generate((float)i/Rate),-1,1)*Min(1,Min(i*.018f,(n-i)*.008f));
        return InstallSound(key,data);
    }
    AudioClip InstallSound(string key,float[] data){
        var c=AudioClip.Create(key,data.Length,1,Rate,false);
        c.SetData(data,0);fx[key]=c;
        if(key.EndsWith(".b",System.StringComparison.Ordinal)){
            string token=key.Substring(0,key.Length-2);
            nearVariants[token]=c;nearKeys[token]=key;
        }else if(key.EndsWith(".far",System.StringComparison.Ordinal)){
            string token=key.Substring(0,key.Length-4);
            farVariants[token]=c;farKeys[token]=key;
        }
        return c;
    }
    void Sound(string key,float amplitude){
        if(!ear||!fx.TryGetValue(key,out var clip))return;
        if((++nextLocalSound&1)==0&&nearVariants.TryGetValue(key,out var alt)){
            clip=alt;key=nearKeys[key];
        }
        if(filmCursor>=0)RecordSound(key,amplitude*.91f);
        ear.PlayOneShot(clip,Clamp01(amplitude));
    }
    void At(string key,Vector3 p,float volume){
        if(!ear||!fx.TryGetValue(key,out var clip))return;
        var eye=cam.transform;
        var offset=p-eye.position;
        float dist=offset.magnitude;
        bool distant=farVariants.TryGetValue(key,out var distantClip);
        if(dist>(distant?148:100))return;
        if(distant&&dist>(arena==1?30:36)){
            clip=distantClip;key=farKeys[key];
        }else if((nextVoice&1)==0&&nearVariants.TryGetValue(key,out var alt)){
            clip=alt;key=nearKeys[key];
        }
        float max=distant?148:100;
        float gain=volume*(1-SmoothStep(0,1,InverseLerp(17,max,dist)))*.94f;
        if(filmCursor>=0)RecordSound(key,gain*Min(1,7.4f/Max(1,dist)),Vector3.Dot(offset.normalized,eye.right));
        int first=nextVoice++%emitters.Length,n=first;
        // A burst does not have to interrupt the voices before it when another
        // spatial emitter is already free. The fixed pool remains bounded.
        for(int j=0;j<8;j++){
            int k=(first+j)%emitters.Length;
            if(!emitters[k].isPlaying){n=k;break;}
        }
        var a=emitters[n];
        a.Stop();a.transform.position=p;
        a.volume=Clamp01(gain);a.pitch=1+.04f*Sin(nextVoice*2.35f);
        a.priority=dist<13?48:dist<46?91:170;
        var filter=airCuts[n];
        bool underwater=player!=null&&player.Submerged;
        bool occluded=!underwater&&dist>6&&dist<70&&inside&&!FreeLine(eye.position,p);
        filter.enabled=underwater||occluded;
        if(filter.enabled)filter.cutoffFrequency=underwater?730:2380;
        a.clip=clip;a.Play();
    }
    AudioSource Loop(AudioClip c){
        var a=gameObject.AddComponent<AudioSource>();a.clip=c;a.loop=true;a.volume=0;a.Play();return a;
    }
    IEnumerator AudioSetup(){
        ear=gameObject.AddComponent<AudioSource>();ear.ignoreListenerPause=true;ear.priority=0;
        for(int i=0;i<emitters.Length;i++){
            var src=Node("声场",default,transform).AddComponent<AudioSource>();src.spatialBlend=.837f;src.rolloffMode=AudioRolloffMode.Logarithmic;
            src.maxDistance=148;src.minDistance=8.2f;src.dopplerLevel=.064f;emitters[i]=src;
            airCuts[i]=src.gameObject.AddComponent<AudioLowPassFilter>();airCuts[i].enabled=false;
        }
        var asset=Resources.Load<TextAsset>("Tide/Foley67");
        var synth=new SoundForge67(arena==1,asset?asset.bytes:null);
        int clips=0;
        float until=Time.realtimeSinceStartup+.0035f;
        foreach(var cue in synth.Render()){
            InstallSound(cue.key,cue.pcm);clips++;
            if(Time.realtimeSinceStartup>=until){yield return null;until=Time.realtimeSinceStartup+.0035f;}
        }
        if(exam)Debug.Log($"S67_SOUND redesigned={clips} foley={synth.HasFoley} rate={Rate}");
        yield return RecordedAudio();
        MotorLibrary();
        airSound=Loop(fx["wind"]);
        if(scoreVoices!=null)yield break;
        var random=new System.Random(716);
        float Noise()=>(float)random.NextDouble()*2-1;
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
    void ReleaseAudio(){
        if(ear)ear.Stop();
        if(music)music.Stop();
        if(scoreVoices!=null)foreach(var voice in scoreVoices)if(voice)voice.Stop();
        if(airSound)airSound.Stop();
        if(hum)hum.Stop();
        if(motion)motion.Stop();
        if(rainSound)rainSound.Stop();
        foreach(var a in emitters)if(a)a.Stop();
        foreach(var r in fleet)if(r.sound)r.sound.Stop();
        foreach(var c in fx.Values)if(c)Destroy(c);
        fx.Clear();
    }
    void AudioFrame(){
        float fade=Time.deltaTime*1.42f;
        if(music)music.volume=MoveTowards(music.volume,musicLevel*(playing?.089f:.622f),fade);
        airSound.volume=player!=null&&player.Submerged?.057f:.149f+(Seat!=null?.087f:0)+.267f*rain*PresentationTuning67.WeatherAccent(arena==0,page,playing);
        MotorMix(Time.deltaTime);
    }
}
