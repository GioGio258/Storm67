using System;
using System.Collections.Generic;
using System.IO;
using static System.MathF;

// Procedural game sound design. Frequencies below are musical / filter values,
// not weapon or vehicle specifications. Nothing executes or downloads at run time
// beyond creating the local AudioClips from these oscillators and foley layers.
internal sealed class SoundForge67
{
    internal const int Rate=24000;
    const float Tau=6.28318530718f;
    enum Layer { Stone, Debris, Water, Tick, Click, None }
    readonly float[][] samples=new float[5][];
    readonly bool city;
    struct Noise
    {
        uint seed;
        float a,b,c;
        internal Noise(uint seed){this.seed=seed==0?1:seed;a=b=c=0;}
        internal void Next(out float crisp,out float body,out float low)
        {
            seed^=seed<<13;seed^=seed>>17;seed^=seed<<5;
            float w=(seed>>8)*(2f/16777216f)-1;
            a+=(w-a)*.51f;b+=(w-b)*.128f;c+=(w-c)*.028f;
            crisp=.61f*(w-a)+.65f*(a-b);
            body=(b-c)*2.36f;low=c*3.24f;
        }
    }
    readonly struct Shot
    {
        internal readonly float pitch,punch,grit,length,clack;
        internal readonly string key;
        internal Shot(string key,float pitch,float punch,float grit,float length,float clack){
            this.key=key;this.pitch=pitch;this.punch=punch;this.grit=grit;this.length=length;this.clack=clack;
        }
    }
    static readonly Shot[] shots={
        new Shot("shot0",117,.71f,1.20f,.68f,.68f),new Shot("shot1",84,1.00f,.71f,.80f,1.10f),
        new Shot("shot2",142,.68f,1.01f,.65f,.54f),new Shot("shot3",68,1.01f,1.19f,1.06f,.41f),
        new Shot("shot4",153,.73f,1.33f,.73f,.36f),new Shot("shot5",179,.48f,1.07f,.56f,.48f),
        new Shot("shot6",91,.89f,1.45f,.84f,.83f),new Shot("shot7",102,.83f,1.02f,.79f,.55f),
        new Shot("shot8",125,.79f,1.29f,.60f,.73f),new Shot("beltFire",111,.81f,1.12f,.56f,1.21f),
        new Shot("rotaryFire",92,.93f,1.01f,.47f,1.08f),new Shot("wingFire",85,1.12f,1.15f,.49f,.90f),
        new Shot("heavy",54,1.35f,.88f,1.26f,.76f),new Shot("tankShot",46,1.62f,1.02f,1.35f,.62f),
        new Shot("tubeShot",119,.57f,.58f,.66f,.68f),new Shot("rocketLaunch",74,.94f,.92f,1.07f,.41f),
        new Shot("podLaunch",98,.76f,.77f,.88f,.49f)
    };

    internal bool HasFoley { get; }
    internal SoundForge67(bool city,byte[] foley=null)
    {
        this.city=city;
        if(foley==null)return;
        try{
            using var reader=new BinaryReader(new MemoryStream(foley,false));
            if(reader.ReadUInt32()!=0x31584653u||reader.ReadInt32()!=Rate/2||reader.ReadInt32()!=samples.Length)return;
            for(int j=0;j<samples.Length;j++){
                int n=reader.ReadInt32();
                if(n<16||n>Rate||reader.BaseStream.Length-reader.BaseStream.Position<2L*n)
                    throw new InvalidDataException();
                var item=samples[j]=new float[n];
                for(int i=0;i<n;i++)item[i]=reader.ReadInt16()/32768f;
            }
            if(reader.BaseStream.Position!=reader.BaseStream.Length)throw new InvalidDataException();
            HasFoley=true;
        }catch(IOException){Array.Clear(samples,0,samples.Length);}
        catch(InvalidDataException){Array.Clear(samples,0,samples.Length);}
    }
    static float S(float hz,float t)=>Sin(Tau*hz*t);
    static float D(float t,float rate)=>t<0?0:Exp(-t*rate);
    static float Cap(float x)=>Max(0,Min(1,x));
    static float Shape(float x)=>x/(1+.72f*Abs(x));
    float Foley(Layer sound,float t,float speed=1)
    {
        int side=(int)sound;
        if(side>=samples.Length||t<0||samples[side]==null)return 0;
        var a=samples[side];float k=t*(Rate/2)*speed;
        int i=(int)k;
        if(i+1>=a.Length)return 0;
        return a[i]+(a[i+1]-a[i])*(k-i);
    }
    static void Finish(float[] signal,float peak,bool loop)
    {
        float max=0;
        int n=signal.Length;
        // Remove DC without changing the initial transient. Taper edges only on one-shots.
        double mean=0;
        foreach(float v in signal)mean+=v;
        mean/=n;
        for(int i=0;i<n;i++){
            float fade=loop?1:Min(1,Min(i/16f,(n-1-i)/430f));
            float v=signal[i]=Shape((signal[i]-(float)mean)*fade);
            max=Max(max,Abs(v));
        }
        float gain=peak/Max(.001f,max);
        for(int i=0;i<n;i++)signal[i]*=gain;
    }
    float[] ShotWave(Shot p,int variation,bool far,uint seed)
    {
        var n=new Noise(seed);float dry=far?.29f:1,weight=p.punch;
        float[] data=new float[(int)((p.length+(far?.22f:0))*Rate)];
        float pitch=p.pitch*(variation==0?1:1.047f);
        float echo=city?.078f:.131f,second=city?.151f:.248f;
        float sub=0;
        for(int i=0;i<data.Length;i++){
            float t=i/(float)Rate;
            n.Next(out float top,out float body,out float low);sub+=(low-sub)*.09f;
            float snap=(1.17f*top+.47f*body)*p.grit*D(t,92+19/weight)*dry;
            float chest=(.527f*Sin(Tau*(pitch*t*.64f+1.24f*(1-Exp(-36*t))))+.63f*body+.66f*low)*
                D(t,17/weight)*weight;
            float thump=(S(pitch*.51f,t)*.27f+.32f*sub)*D(t,11/weight);
            float action=t-(variation==0?.049f:.063f);
            float ring=(Foley(Layer.Tick,action,variation==0?1.12f:.91f)*.67f+.24f*top*D(action,88))*
                p.clack*dry;
            float e=t-echo,e2=t-second;
            float space=(.55f*body+.97f*low)*D(e,city?9.9f:6.8f)*(far?.96f:.44f)
                +(.32f*body+.42f*sub)*D(e2,city?8.4f:5.3f)*(far?.77f:.35f);
            data[i]=snap+dry*.62f*chest+.69f*thump+space+ring;
        }
        Finish(data,far?.59f:.87f,false);
        return data;
    }
    float[] Hit(float duration,Layer layer,float frequency,float baseGain,float debris,float timbre,uint seed)
    {
        var n=new Noise(seed);var data=new float[(int)(Rate*duration)];
        for(int i=0;i<data.Length;i++){
            float t=i/(float)Rate;
            n.Next(out float crisp,out float body,out float low);
            float first=(.58f*low+.43f*body+Sin(Tau*frequency*(t*.83f+.019f*(1-Exp(-38*t))))*.4f)*
                D(t,Max(2,8.8f/duration))*baseGain;
            float edge=(crisp*timbre+body*.32f)*D(t,Max(6,23/duration));
            float grit=Foley(layer,t*.97f,timbre>.5f?1.09f:.89f)*debris;
            float fall=(crisp*.27f+body*.63f)*D(t-.072f,Max(5,19/duration))*debris;
            data[i]=first+edge+grit+fall*.51f;
        }
        Finish(data,.76f,false);return data;
    }
    float[] Glass()
    {
        // Short broadband fracture, followed by a scatter of inharmonic
        // partials. The smallest fragments arrive after the initial crack.
        var samples=new float[(int)(Rate*.84f)];
        var noise=new Noise(677481);
        for(int i=0;i<samples.Length;i++){
            float t=i/(float)Rate;
            noise.Next(out var high,out var body,out _);
            samples[i]=(.96f*high+.56f*body+.43f*S(514,t))*D(t,72)
                +.56f*high*D(t,15)+(.25f*S(1293,t)+.18f*S(2336,t))*D(t,31);
        }
        var r=new System.Random(6817);
        for(int n=0;n<41;n++){
            float phase=(float)r.NextDouble();
            int start=(int)(Rate*(.008f+phase*phase*.586f));
            float f=1590+3980*(float)r.NextDouble(),gain=(.082f+.119f*(float)r.NextDouble())*(1-.58f*phase);
            float decay=18+f*.0032f;
            for(int k=start;k<Min(samples.Length,start+Rate/4);k++){
                float t=(k-start)/(float)Rate;
                samples[k]+=gain*Cap(t*1300)*D(t,decay)*(S(f,t)+.48f*S(f*1.721f,t));
            }
        }
        Finish(samples,.82f,false);return samples;
    }
    float[] Chime(float span,float spacing,float length,float[] notes)
    {
        var buf=new float[(int)(span*Rate)];
        for(int i=0;i<buf.Length;i++){
            float t=i/(float)Rate,value=0;
            for(int j=0;j<notes.Length;j++){
                float age=t-j*spacing;
                if(age<0)break;
                float f=notes[j],env=Cap(age*155)*D(age,length);
                value+=(S(f,age)+.24f*S(f*2.008f,age)+.12f*S(f*2.995f,age))*env;
            }
            buf[i]=value+.071f*Foley(Layer.Click,t*1.19f);
        }
        Finish(buf,.55f,false);return buf;
    }
    float[] Loop(string name,float duration,int seed)
    {
        int n=(int)(Rate*duration),cross=(int)(Rate*.06f);
        var dry=new float[n+cross];var rng=new Noise((uint)seed);
        for(int i=0;i<dry.Length;i++){
            float t=i/(float)Rate;
            rng.Next(out float bright,out float middle,out float low);
            dry[i]=name switch{
                "engine"=>(S(46,t+.0017f*S(4,t))+.29f*S(92,t)+.19f*S(184,t))*.71f
                           +(.15f*bright+.46f*middle)*(.64f+.36f*S(46,t)),
                "tracks"=>.59f*S(39,t)+.37f*S(77,t)+.16f*S(232,t)
                           +(.24f*middle+.09f*bright)*Pow(.5f+.5f*S(16,t),5),
                "marine"=>.71f*S(54,t)+.27f*S(108,t)+.12f*S(216,t)+
                           (.18f*middle+.19f*low)*(.74f+.2f*S(3,t)),
                "rotor"=>(.47f*S(58,t)+.28f*S(116,t)+.48f*low)*(.44f+.89f*Pow(.5f+.5f*S(13,t),5))
                           +.10f*S(348,t+.0006f*S(3,t)),
                "turbine"=>.63f*low+.326f*middle+.078f*S(187,t+.00055f*S(3,t))+.03f*S(913,t),
                "shore"=>.78f*low*(.64f+.27f*S(.28f,t))+.21f*middle*(.53f+.33f*S(.74f,t))
                           +.07f*Foley(Layer.Water,t%1.93f),
                "wind"=>low*(.84f+.25f*S(.59f,t))+.13f*middle+.12f*S(34,t+.005f*S(1.26f,t)),
                "rain"=>.34f*bright+.42f*middle+.27f*low+Max(0,bright-.59f)*.69f*(.6f+.4f*S(5.6f,t)),
                _=>.54f*middle+.39f*low+S(84,t)*.13f+Pow(.5f+.5f*S(16,t),8)*.13f*bright
            };
        }
        // Crossfade against the contiguous tail beyond the loop marker.
        for(int i=0;i<cross;i++){
            float t=i/(float)cross;
            dry[i]=(1-t)*dry[n+i]+t*dry[i];
        }
        // Bound the sample jump at the wrap even when two adjacent noise
        // samples have opposite signs. Leave the rest of the crossfade intact.
        int seam=Rate/625;
        float join=(dry[n-1]+dry[0])*.5f;
        for(int i=0;i<seam;i++){
            float a=i/(float)seam;a=a*a*(3-2*a);
            dry[i]=join+(dry[i]-join)*a;
            dry[n-1-i]=join+(dry[n-1-i]-join)*a;
        }
        var output=new float[n];Array.Copy(dry,output,n);
        Finish(output,.67f,true);return output;
    }
    static float[] SwimPulse(bool submerged,bool strong,int variation){
        // Broad noise bands and overlapping wakes, without any click layer
        // or pitched resonator (the latter read as a metronome in water).
        var noise=new Noise((uint)(1769+variation*232+ (submerged?439:0)+(strong?817:0)));
        float duration=.54f+variation*.052f+(submerged?.105f:0)+(strong?.086f:0);
        var data=new float[(int)(duration*Rate)];
        for(int i=0;i<data.Length;i++){
            float t=i/(float)Rate;
            noise.Next(out float foam,out float swish,out float swell);
            float palm=t-(.065f+.03f*variation),eddy=t-(.192f+.036f*variation);
            static float Wake(float t,float rise,float decay)=>t<=0?0:(1-Exp(-t*rise))*Exp(-t*decay);
            float pull=Wake(palm,23,6.3f),spill=Wake(eddy,14,8.2f);
            data[i]=swell*(.74f*pull+.47f*spill)+swish*(submerged?.19f:.58f)*(pull+.43f*spill);
            if(!submerged)data[i]+=foam*(strong?.31f:.18f)*Wake(palm+.025f,32,17)*(.6f+.4f*Cap(2.5f*swish+.5f));
        }
        Finish(data,submerged?(strong?.46f:.36f):(strong?.55f:.42f),false);return data;
    }

    internal IEnumerable<(string key,float[] pcm)> Render()
    {
        for(int i=0;i<shots.Length;i++){
            var p=shots[i];uint seed=60731u+(uint)i*2249u;
            yield return (p.key,ShotWave(p,0,false,seed));
            yield return (p.key+".b",ShotWave(p,1,false,seed+51));
            yield return (p.key+".far",ShotWave(p,0,true,seed+109));
        }
        // Each foley cue also has an original body layer, so missing CC0 data
        // never makes gameplay silent. UI and weapon cues do not use looping clips.
        yield return ("step",Hit(.235f,Layer.Stone,133,.62f,.36f,.27f,8201));
        yield return ("step.b",Hit(.223f,Layer.Stone,151,.54f,.40f,.31f,8203));
        yield return ("grit",Hit(.295f,Layer.Stone,103,.62f,.53f,.52f,8208));
        yield return ("grit.b",Hit(.284f,Layer.Stone,94,.49f,.54f,.50f,8210));
        yield return ("footboard",Hit(.29f,Layer.Click,249,.48f,.53f,.62f,8216));
        yield return ("footboard.b",Hit(.31f,Layer.Tick,196,.43f,.52f,.55f,8218));
        yield return ("hop",Hit(.179f,Layer.Stone,167,.39f,.24f,.36f,8221));
        yield return ("land",Hit(.44f,Layer.Stone,82,.99f,.62f,.49f,8223));
        yield return ("slide",Hit(.73f,Layer.Debris,98,.36f,.69f,.54f,8227));
        yield return ("water",Hit(.46f,Layer.Water,192,.43f,.94f,.41f,8231));
        yield return ("water.b",Hit(.53f,Layer.Water,157,.43f,.98f,.39f,8237));
        foreach(bool submerged in new[]{false,true})
            foreach(bool strong in new[]{false,true})
                for(int k=0;k<3;k++)yield return (SwimStroke67.Cue(submerged,strong,k),SwimPulse(submerged,strong,k));
        yield return ("splash",Hit(1.06f,Layer.Water,94,.97f,1.25f,.69f,8241));
        yield return ("tap",Hit(.134f,Layer.Tick,957,.48f,.59f,.61f,8243));
        yield return ("snap",Hit(.27f,Layer.Stone,372,.48f,.77f,.91f,8245));
        yield return ("glass",Glass());
        yield return ("equip",Hit(.178f,Layer.Click,343,.49f,.71f,.58f,8250));
        yield return ("flux",Hit(.46f,Layer.Click,527,.37f,.65f,.42f,8251));
        yield return ("ready",Hit(.245f,Layer.Tick,698,.37f,.91f,.55f,8257));
        yield return ("board",Hit(.37f,Layer.Stone,139,.64f,.71f,.59f,8259));
        yield return ("winch",Hit(.177f,Layer.Tick,192,.55f,.31f,.45f,8261));
        yield return ("orb",Hit(.30f,Layer.Click,220,.41f,.52f,.25f,8263));
        yield return ("dropRelease",Hit(.41f,Layer.Click,133,.59f,.69f,.37f,8269));
        yield return ("hit",Hit(.52f,Layer.Stone,112,.82f,.56f,.72f,8272));
        yield return ("hitMetal",Hit(.41f,Layer.Tick,439,.71f,.91f,.65f,8274));
        yield return ("hurt",Hit(.31f,Layer.Click,227,.71f,.36f,.43f,8278));
        yield return ("break",Hit(1.71f,Layer.Debris,59,1.34f,1.17f,.71f,8281));
        yield return ("collapse",Hit(2.52f,Layer.Debris,44,1.5f,1.28f,.61f,8289));
        yield return ("storm",Hit(2.61f,Layer.None,32,1.6f,.72f,.92f,8299));
        yield return ("edge",Hit(.26f,Layer.Tick,493,.41f,.54f,.87f,8309));
        yield return ("mark",Chime(.249f,.067f,24,new[]{554f,804f}));
        yield return ("ding",Chime(.41f,.072f,13,new[]{724f,966f}));
        yield return ("gadget",Chime(.48f,.061f,14,new[]{428f,571f,857f}));
        yield return ("help",Chime(.62f,.115f,12,new[]{372f,497f,746f,994f}));
        yield return ("alarm",Chime(1.19f,.174f,9,new[]{373f,589f,373f,589f,373f}));
        yield return ("down",Chime(1.14f,.237f,9,new[]{330f,247f,196f}));
        yield return ("claim",Chime(.79f,.136f,9,new[]{366f,488f,732f}));
        yield return ("lost",Chime(.83f,.159f,8,new[]{349f,294f,221f}));
        yield return ("start",Chime(1.14f,.15f,7,new[]{196f,294f,392f,588f,784f}));
        yield return ("win",Chime(1.65f,.16f,6,new[]{196f,246f,294f,392f,494f,588f,784f}));
        foreach(var name in new[]{"engine","tracks","marine","rotor","turbine","roll","wind","shore","rain"})
            yield return (name=="roll"?"rolling":name,Loop(name,name=="wind"||name=="shore"?5.4f:2.4f,9112+name.Length*13));
    }
}


// Swim timing follows actual travel, never pressed movement keys alone.
internal struct SwimStroke67
{
    float reach,pause,idle;
    int take;
    internal static string Cue(bool submerged,bool strong,int variation)
        =>(submerged?(strong?"swimDeepPush":"swimDeep"):(strong?"swimPush":"swimGlide"))+
            (variation==0?"A":variation==1?"B":"C");
    internal void Clear(){reach=pause=idle=0;take=0;}
    internal bool Step(float dt,float levelTravel,float diveTravel,bool submerged,int seed,out int variant,out bool strong){
        variant=0;strong=false;
        if(!(dt>0))return false;
        float moved=Max(0,levelTravel)+Max(0,diveTravel)*.55f;
        pause=Max(0,pause-dt);
        if(moved<dt*.36f){
            idle+=dt;if(idle>.255f)reach=0;
            return false;
        }
        idle=0;reach+=moved;
        int k=((take+seed)&int.MaxValue)%3;
        float goal=(submerged?1.69f:2.11f)+.27f*k;
        if(take==0)goal*=.62f;
        if(reach<goal||pause>0)return false;
        reach-=goal;variant=k;take++;
        strong=levelTravel/dt>3.25f&&(take&3)!=2||diveTravel/dt>2.25f;
        pause=(submerged?.42f:.39f)+.065f*k;
        return true;
    }
}
