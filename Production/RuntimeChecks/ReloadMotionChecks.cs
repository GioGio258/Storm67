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
            float duration=InfantryTuning67.Get(i,out var tune)?tune.tactical:stock[i].GetProperty("refresh").GetSingle();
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
        Require(InfantryTuning67.Get(BoltItem,out var rifle),"bolt rifle profile missing");
        float interval=rifle.interval;
        float shot=ShotDuration(interval);
        Require(shot<interval&&BoltTravel(BoltPhase(.49f*shot,shot,0,.76f,false))>.9f&&
            BoltTravel(BoltPhase(shot,shot,0,.76f,false))==0,"shot bolt returns within existing cadence");
        float empty=BoltPhase(2,shot,.86f,.76f,true);
        Require(empty>0&&BoltTravel(empty)>.69f&&BoltPhase(2,shot,.86f,.76f,false)==0&&
            BoltPhase(2,shot,0,.76f,true)==0&&BoltPhase(2,shot,.998f,.76f,true)==0,"only empty reload cycles at the tail, cancellation resets");
        Require(InspectTurns==4,"four claw spins");
        for(int i=0;i<12;i++){
            bool tuned=InfantryTuning67.Get(i,out var slot);
            Require(tuned==(i<8),"only the eight matching infantry slots tuned");
            if(!tuned)continue;
            Require(slot.clip>0&&slot.empty>=slot.tactical&&slot.head>=1&&slot.hip>=slot.sight,"valid timings and spread");
            Require(Math.Abs(slot.near-InfantryTuning67.Damage(i,0))<.001f,"near power matches");
            for(int d=0;d<225;d++)Require(InfantryTuning67.Damage(i,d)>0,"positive range damage");
            Require(InfantryTuning67.Cone(slot.walk)>InfantryTuning67.Cone(slot.hip),"moving is less precise");
        }
        Require(InfantryTuning67.Damage(3,90)==100&&InfantryTuning67.Damage(3,120)==100&&
            InfantryTuning67.Damage(3,75)==80&&InfantryTuning67.Damage(3,200)==62,"MRAD game range brackets");
        for(int i=0;i<1552;i++)Require(BoltWaiting(10+i*.001f,10+interval)==(i*.001f<interval),"bolt wait deadline");
        Require(!BoltWaiting(10+interval,10+interval),"fire after complete bolt, including exact deadline");
        using var routes=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"Routes.json")));
        var points=routes.RootElement.GetProperty("regions")[0].GetProperty("breakthrough").GetProperty("points");
        var bay=new List<(float x,float z)>{(170,93),(185,-114)};
        for(int i=4;i<=5;i++){
            var flag=points[i];
            bay.Add((flag.GetProperty("x").GetSingle(),flag.GetProperty("z").GetSingle()));
            var e=flag.GetProperty("entries");
            bay.Add((e[0].GetSingle(),e[1].GetSingle()));
            bay.Add((e[2].GetSingle(),e[3].GetSingle()));
        }
        var hull=TraversalRules67.FrontHull(bay);
        Require(hull.Length>=4&&TraversalRules67.InFrontHull(hull,(145,18))&&
            !TraversalRules67.InFrontHull(hull,(15,80))&&!TraversalRules67.InFrontHull(hull,(245,-94)),
            "screenshot sector bay fill uses stock flags and approaches, excludes exterior");
        foreach(float hp in new[]{220,320,417,508,735,1000}){
            Require(TraversalRules67.FlightDamage(true,false,205,hp)>=hp,"TOW rotor game health");
            Require(TraversalRules67.FlightDamage(false,true,205,hp)>=hp,"TV/lock wing game health");
            Require(Math.Abs(TraversalRules67.FlightDamage(false,false,205,hp)-Math.Max(205,.8f*hp))<.001f,
                "TV/lock rotor game health");
        }
        Require(InfantryTuning67.ScattergunPellets==16&&InfantryTuning67.ScattergunCone==.8f,"two-layer pellet gameplay");
        Console.WriteLine("PASS Wake sector 3 wedge hull and direct hit air vehicle health");
        Console.WriteLine("PASS eight matching game profiles, four claw turns and strict bolt deadline");
        Console.WriteLine("PASS reload art: twelve assets, ten distinct swaps sampled at four rates, cylinder/tube exceptions, shot and empty bolt phases");
    }
}
