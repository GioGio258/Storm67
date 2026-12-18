static partial class Program
{
    static void SupportChecks(){
        foreach(int hz in new[]{21,32,60,120,144}){
            var pad=new PadCharge67();
            float dt=1f/hz;
            Require(pad.Step(true,true,true,true,dt)==0&&pad.Step(false,false,true,true,dt)==50,"short press releases exactly 50");
            Require(pad.Step(false,false,true,true,dt)==0,"release is never repeated");
            for(int f=0;f<(PadCharge67.FullAfter+.16f)*hz;f++)
                Require(pad.Step(true,f==0,true,false,dt)==0,"holding without a target only charges");
            Require(pad.Full&&pad.Step(false,false,true,false,dt)==0&&pad.Full,"full charge can be stored");
            Require(pad.Step(false,true,true,true,dt)==100&&!pad.Full&&pad.Step(false,false,true,true,dt)==0,"one full discharge");
            pad.Step(true,true,true,false,dt);
            Require(pad.Step(false,false,true,false,dt)==0&&pad.Fraction==0,"partial charge drops after empty release");
            for(int f=0;f<(PadCharge67.FullAfter+.16f)*hz;f++)pad.Step(true,f==0,true,false,dt);
            pad.Cancel(true);
            Require(pad.Step(true,false,true,true,dt)==0&&pad.Fraction==0&&pad.Step(false,false,true,true,dt)==0,"switch/leave/death cancels and suppresses stale held input");
            Require(pad.Step(false,true,true,true,dt)==50,"fresh input works after cancellation");
        }
        SupportRules67.Stim(0,out float draw,out float press,out float tuck);
        Require(draw==0&&press==0&&tuck==0,"rest before injection");
        SupportRules67.Stim(.49f,out draw,out press,out tuck);
        Require(draw>.99f&&press>.99f&&tuck==0,"prop held at the contact beat");
        SupportRules67.Stim(.81f,out draw,out press,out tuck);
        Require(draw<.6f&&press==0&&tuck>.9f,"separate recovery beat");
        SupportRules67.Stim(1,out draw,out press,out tuck);
        Require(draw==0&&press==0&&tuck==0,"animation returns to the rest pose");
        Require(CedarDisplay67.Tube(.032f,.057f,.432f)&&!CedarDisplay67.Tube(.138f,.14f,.45f)&&
            !CedarDisplay67.Tube(.034f,.023f,.12f),"display filter leaves broad receivers and small ornaments alone");
        Require(CedarDisplay67.Rise(-.082f,-.014f,.115f,.003f)>.068f&&CedarDisplay67.Rise(.025f,0,.115f,.003f)==0&&
            CedarDisplay67.Rise(-.082f,-.014f,.003f,.003f)==0&&CedarDisplay67.Rise(-.082f,-.014f,.115f,.10f)==0,
            "raises only the displaced long display part, not already-correct or unmatched meshes");
        Console.WriteLine("PASS precharge, 50/100 one-shot release, interruption, stim beats and M87A1 display guards");
    }
}
