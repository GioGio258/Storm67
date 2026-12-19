static partial class Program
{
    static void AudioDesign(string source)
    {
        var foley=File.ReadAllBytes(source);
        var shore=new SoundForge67(false,foley);
        var town=new SoundForge67(true,foley);
        var pure=new SoundForge67(false,foley[..32]);
        Require(shore.HasFoley&&town.HasFoley&&!pure.HasFoley,"valid foley import and truncated-bank fallback");
        var island=shore.Render().ToDictionary(p=>p.key,p=>p.pcm);
        var city=town.Render().ToDictionary(p=>p.key,p=>p.pcm);
        var fallback=pure.Render().ToDictionary(p=>p.key,p=>p.pcm);
        Require(island.Keys.ToHashSet().SetEquals(city.Keys)&&island.Keys.ToHashSet().SetEquals(fallback.Keys),"map and fallback event coverage");
        var loops=new HashSet<string>{"engine","tracks","marine","rotor","turbine","rolling","wind","shore","rain"};
        foreach(string mustHave in (new[]{"heavy","tankShot","beltFire","rotaryFire","wingFire","tubeShot","rocketLaunch","podLaunch","dropRelease",
            "hit","hitMetal","hurt","step","grit","water","splash","slide","land","tap","snap","glass","equip","flux","ready","board","winch","orb",
            "break","collapse","storm","mark","ding","gadget","help","alarm","down","claim","lost","start","win"}).Concat(loops))
            Require(island.ContainsKey(mustHave),$"missing SFX: {mustHave}");
        float Rms(float[] a)=>MathF.Sqrt(a.Average(x=>x*x));
        foreach(var bank in new[]{island,city,fallback})
        foreach(var sound in bank){
            var a=sound.Value;
            Require(a.Length>=SoundForge67.Rate/8&&a.Length<SoundForge67.Rate*6,$"duration: {sound.Key}");
            Require(a.All(x=>float.IsFinite(x)&&MathF.Abs(x)<=.93f)&&Rms(a)>.006,$"silent, clipping or invalid PCM: {sound.Key}");
            if(loops.Contains(sound.Key))
                Require(MathF.Abs(a[0]-a[^1])<.17f,$"audible loop boundary: {sound.Key}");
            else
                Require(a[0]==0&&a[^1]==0,$"one-shot starts or ends off zero: {sound.Key}");
        }
        static double Transient(float[] a,int length)
        {
            double energy=0,buzz=0;
            for(int i=1;i<Math.Min(a.Length,length);i++){
                energy+=a[i]*a[i];
                buzz+=(a[i]-a[i-1])*(a[i]-a[i-1]);
            }
            return buzz/energy;
        }
        for(int kind=0;kind<9;kind++){
            string key="shot"+kind;
            Require(!island[key].SequenceEqual(island[key+".b"]),$"duplicate firing take {kind}");
            Require(!island[key].SequenceEqual(city[key]),$"no geographic space difference {kind}");
            Require(Transient(island[key+".far"],2400)<Transient(island[key],2400),$"untreated distant transient {kind}");
        }
        foreach(bool deep in new[]{false,true})foreach(bool strong in new[]{false,true}){
            var keys=Enumerable.Range(0,3).Select(i=>SwimStroke67.Cue(deep,strong,i)).ToArray();
            Require(keys.Distinct().Count()==3&&keys.All(key=>island[key].SequenceEqual(fallback[key])),
                "swim paddling is original and has three independent takes");
            Require(!island[keys[0]].SequenceEqual(island[keys[1]]),"different swim strokes must sound different");
            if(deep)Require(Transient(island[keys[0]],7400)<Transient(island[SwimStroke67.Cue(false,strong,0)],7400),
                "submerged strokes have less high-frequency swirl");
        }
        foreach(int hz in new[]{21,32,60,120}){
            float dt=1f/hz;var beat=new SwimStroke67();int strokes=0;
            for(int i=0;i<8*hz;i++)if(beat.Step(dt,4.6f*dt,0,false,0,out _,out _))strokes++;
            Require(strokes>=13&&strokes<=17,"natural movement-based stroke spacing");
            for(int i=0;i<hz*2;i++)Require(!beat.Step(dt,0,0,false,0,out _,out _),"floating still should be silent");
            beat.Clear();int deep=0;
            for(int i=0;i<3*hz;i++)if(beat.Step(dt,0,2.8f*dt,true,0,out _,out _))deep++;
            Require(deep>=2&&deep<=3,"swimming vertically still makes a muffled stroke");
        }
        Require(!island["water"].SequenceEqual(fallback["water"]),"licensed layer not mixed into processed cue");
        Require(!island["hitMetal"].SequenceEqual(island["hit"]),"material impact cues identical");
        Require(!island["engine"].SequenceEqual(island["rotor"]),"different vehicle loops identical");
        Console.WriteLine($"PASS audio: {island.Count} distinct cue names × 3 banks, licensed/fallback layers, alternate shots, spatial tails and loop/peak bounds");
    }
}
