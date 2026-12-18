using System.Text.Json;
using static ReloadMotion67;

static partial class Program
{
    static void ReloadMotion(){
        // Actual per-model animation cue windows are parsed from the source
        // rather than replacing them with a fixture that only exercises one gun.
        var source=File.ReadAllText(Path.Combine("Assets","Scripts","ReloadArt67.cs"));
        var rows=System.Text.RegularExpressions.Regex.Matches(source,
            @"(\.\d+)f,\s*(\.\d+)f,\s*(\.\d+)f,\s*(\.\d+)f\),?\s*// (\w+)");
        Require(rows.Count==12,"all twelve reload layouts present");
        var root=Path.Combine("Assets","Resources","Tide");
        using var speeds=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"Speeds.json")));
        var stock=speeds.RootElement.GetProperty("slots");
        using var models=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"Storm.json")));
        var keys=models.RootElement.GetProperty("models").EnumerateArray()
            .ToDictionary(x=>x.GetProperty("name").GetString());
        float Parse(string v)=>float.Parse(v,System.Globalization.CultureInfo.InvariantCulture);
        int copies=0;
        for(int i=0;i<rows.Count;i++){
            var parts=rows[i].Groups;
            string name=parts[5].Value;
            float take=Parse(parts[1].Value),replace=Parse(parts[2].Value),
                seat=Parse(parts[3].Value),rest=Parse(parts[4].Value);
            float duration=stock[i].GetProperty("refresh").GetSingle();
            Require(take<replace&&replace<seat&&seat<rest,"invalid model cues "+name);
            Require(keys.ContainsKey(name)&&keys.ContainsKey(name+"LOD")&&duration>1, "original compatible game models "+name);
            if(!Magazine(i))continue;
            copies++;
            var begin=Swap(0,take,replace,seat,rest);
            var out1=Swap(take,take,replace,seat,rest);
            var clear=Swap(take+.071f,take,replace,seat,rest);
            var new1=Swap((replace+seat)*.5f,take,replace,seat,rest);
            var done=Swap(seat,take,replace,seat,rest);
            Require(begin.oldVisible&&!begin.newVisible&&out1.extract>.99f&&out1.oldVisible&&
                !clear.oldVisible&&!clear.newVisible&&new1.newVisible&&!new1.oldVisible&&new1.insert>0&&new1.insert<1&&new1.hand>.7f&&
                done.oldVisible&&!done.newVisible&&done.insert==1&&Swap(1,take,replace,seat,rest).hand==0,
                "distinct out / empty / new / seated phases "+name);
            foreach(int hz in new[]{21,32,60,120}){
                bool sawOldLeave=false,sawFresh=false;
                for(int frame=0;frame<hz*duration;frame++){
                    var f=Swap(frame/(hz*duration),take,replace,seat,rest);
                    Require(!f.oldVisible||!f.newVisible,"both first-person copies drawn");
                    sawOldLeave|=f.oldVisible&&f.extract>.26f&&f.discard<.8f;
                    sawFresh|=f.newVisible&&f.insert>.15f&&f.insert<.94f;
                }
                Require(sawOldLeave&&sawFresh,"missed visible beat "+name+" "+hz);
            }
        }
        Require(copies==10&&!Magazine(4)&&!Magazine(11)&&TubeRound(.5f)>.9f&&TubeRound(.8f)==0,
            "cylinder and tube art do not clone a magazine");
        float interval=stock[BoltItem].GetProperty("delay").GetSingle();
        float shot=ShotDuration(interval);
        Require(shot<interval&&BoltTravel(BoltPhase(.49f*shot,shot,0,.76f,false))>.9f&&
            BoltTravel(BoltPhase(shot,shot,0,.76f,false))==0,"shot bolt returns within existing cadence");
        float empty=BoltPhase(2,shot,.86f,.76f,true);
        Require(empty>0&&BoltTravel(empty)>.69f&&BoltPhase(2,shot,.86f,.76f,false)==0&&
            BoltPhase(2,shot,0,.76f,true)==0&&BoltPhase(2,shot,.998f,.76f,true)==0,"only empty reload cycles at the tail, cancellation resets");
        Console.WriteLine("PASS reload art: twelve assets, ten distinct swaps sampled at four rates, cylinder/tube exceptions, shot and empty bolt phases");
    }
}
