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
            "hit","hitMetal","hurt","step","grit","water","splash","slide","land","tap","snap","equip","flux","ready","board","winch","orb",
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
        Require(!island["water"].SequenceEqual(fallback["water"]),"licensed layer not mixed into processed cue");
        Require(!island["hitMetal"].SequenceEqual(island["hit"]),"material impact cues identical");
        Require(!island["engine"].SequenceEqual(island["rotor"]),"different vehicle loops identical");
        Console.WriteLine($"PASS audio: {island.Count} distinct cue names × 3 banks, licensed/fallback layers, alternate shots, spatial tails and loop/peak bounds");
    }
}
