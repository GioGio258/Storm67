static partial class Program
{
    static void KillConfirmations(){
        var c=new Confirmations67();
        foreach(bool local in new[]{false,true})
        foreach(bool fatal in new[]{false,true})
        foreach(bool hull in new[]{false,true})
        foreach(bool passenger in new[]{false,true})
        foreach(bool head in new[]{false,true}){
            var kind=Confirmations67.Kind(local,fatal,hull,passenger,head);
            bool shown=local&&fatal;
            Require((kind!=ConfirmedMark67.None)==shown,"confirmation gate");
            if(shown)Require(kind==(hull?ConfirmedMark67.Vehicle:head&&!passenger?ConfirmedMark67.Head:ConfirmedMark67.Infantry),"confirmation icon priority");
        }
        var marks=new[]{ConfirmedMark67.Infantry,ConfirmedMark67.Head,ConfirmedMark67.Vehicle};
        var volley=new[]{
            marks[0],marks[1],marks[2], // ordinary kills and empty vehicle
            marks[2],marks[0], // single passenger
            marks[2],marks[0],marks[0],marks[0] // three occupants
        };
        var deferred=Enumerable.Range(0,12).SelectMany(_=>volley).ToArray();
        foreach(float tick in new[]{1f/120,1f/60,1f/21,.71f,2.8f}){
            c.Clear();
            foreach(var mark in deferred)c.Push(mark);
            c.Push(ConfirmedMark67.None);
            Require(c.Pending==deferred.Length,"simultaneous vehicles do not overwrite queued kills");
            int cursor=0;
            for(float now=0;cursor<deferred.Length;now+=tick){
                int before=c.Pending;
                c.Advance(now);
                if(c.Pending==before)continue;
                Require(c.Pending==before-1&&c.Current==deferred[cursor++],"only one mark displays at once, in defeat order");
                Require(c.Alpha(now)>0,"each symbol enters a visible frame, even after a late tick");
                c.Advance(now);
                Require(c.Pending==before-1,"repeated render in same frame cannot advance the sequence");
            }
            c.Advance(1000);
            Require(c.Current==ConfirmedMark67.None&&c.Pending==0,"all marks expire after the sequence");
        }
        c.Push(marks[1]);c.Advance(0);c.Push(marks[2]);c.Clear();
        Require(c.Current==ConfirmedMark67.None&&c.Pending==0,"clear removes visible and queued marks");
        bool Head(float x,float y,float z,float dx,float dy,float dz)=>
            Confirmations67.HeadContact(x,y,z,dx,dy,dz,-.19f,-.03f,-.18f,.19f,.25f,.18f,.034f);
        Require(Head(-.34f,.15f,0,1,0,0)&&Head(.36f,.11f,.01f,-1,0,0)&&Head(0,.34f,0,0,-1,0),"direct game-head approaches");
        Require(!Head(-.34f,-.22f,0,1,0,0)&&!Head(0,-.26f,0,0,1,0)&&!Head(-.34f,.14f,.31f,1,0,0)&&
            !Head(-.34f,.15f,0,-1,0,0)&&!Head(-1.2f,.1f,0,1,0,0),"no torso, edge, away or late-segment classification");
        Require(Confirmations67.Color(marks[0])!=Confirmations67.Red&&
            Confirmations67.Color(marks[1])==Confirmations67.Red&&Confirmations67.Color(marks[2])!=Confirmations67.Red,
            "red reserved for head kills");
        var skull=Confirmations67.Skull;var gear=Confirmations67.Gear;
        Require(skull.Length==11&&gear.Length==11&&!skull.SequenceEqual(gear)&&
            skull.All(row=>row is >0 and <2048)&&gear.All(row=>row is >0 and <2048)&&
            (gear[5]&0b00001110000)==0,"drawn glyphs and open gear hub");
        Console.WriteLine("PASS kill feedback: local confirmed only, head-contact geometry, three HUD icons, serial empty/single/full vehicle batches, variable tick rates and expiry");
    }
}
