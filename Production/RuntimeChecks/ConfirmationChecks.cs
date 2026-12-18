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
            bool shown=local&&fatal&&!passenger;
            Require((kind!=ConfirmedMark67.None)==shown,"confirmation gate");
            if(shown)Require(kind==(hull?ConfirmedMark67.Vehicle:head?ConfirmedMark67.Head:ConfirmedMark67.Infantry),"confirmation icon priority");
        }
        var marks=new[]{ConfirmedMark67.Infantry,ConfirmedMark67.Head,ConfirmedMark67.Vehicle};
        c.Push(marks[0],0);c.Push(marks[1],.12f);c.Push(marks[2],.12f);
        c.Push(ConfirmedMark67.None,.12f);
        Require(c.Count==3&&c.At(0)==marks[0]&&c.At(1)==marks[1]&&c.At(2)==marks[2],"simultaneous icons remain distinct");
        c.Prune(1.27f);Require(c.Count==2&&c.At(0)==marks[1]&&c.Left(0,1.27f)>0,"independent fade");
        for(int i=0;i<8;i++)c.Push(marks[i%3],1.29f);
        Require(c.Count==5&&c.At(4)==marks[1],"queue remains bounded");
        c.Prune(3);Require(c.Count==0,"expiry clears glyphs");
        c.Push(marks[1],3);c.Clear();Require(c.Count==0,"respawn clears glyphs");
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
        Console.WriteLine("PASS kill feedback: local confirmed only, head-contact geometry, three separate HUD icons, burst queue and expiry");
    }
}
