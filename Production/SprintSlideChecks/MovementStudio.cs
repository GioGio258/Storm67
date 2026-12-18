using System.Numerics;

static partial class Program
{
    static void CaptureStudioGait(){
        bool Ready((bool closed,int owner,float balance,int defending) a,(bool closed,int owner,float balance,int defending) b)=>
            DesktopRules67.AttackerSecured(a.closed,a.owner,a.balance,a.defending)&&DesktopRules67.AttackerSecured(b.closed,b.owner,b.balance,b.defending);
        Require(DesktopRules67.PracticeSupply(true,true,true)&&!DesktopRules67.PracticeSupply(false,true,true)&&
            !DesktopRules67.PracticeSupply(true,true,false)&&!DesktopRules67.PracticeSupply(true,false,true),"practice resources cannot survive a mode change or leak to bots");
        Require(DesktopRules67.AttackerDeployment(true,1,0,false,0,0,2)&&
            !DesktopRules67.AttackerDeployment(false,1,0,false,0,0,2)&&
            !DesktopRules67.AttackerDeployment(true,1,1,false,0,0,2)&&
            DesktopRules67.AttackerDeployment(true,1,0,true,0,2,4)&&
            !DesktopRules67.AttackerDeployment(true,1,0,true,4,2,4),"attack spawn only follows secured active or completed flags");
        foreach(int team in new[]{0,1})foreach(int count in new[]{12,20,32}){
            int cap=count==32?2:1;
            Require(MapFleetRules67.MapStock(false,team,count,0)==cap&&MapFleetRules67.MapStock(false,team,count,1)==cap,"map tank and armor stock by team size");
            Require(MapFleetRules67.MapStock(true,team,count,0)==1&&MapFleetRules67.MapStock(true,team,count,1)==(team==0?1:0),"Vegas attack/defense override");
            Require(MapFleetRules67.MapStock(false,team,count,2)==(count==32?4:3),"bike pool by size");
        }
        Require(MapFleetRules67.ManualDeckRoll(true,true,false)&&!MapFleetRules67.ManualDeckRoll(true,false,false)&&
            !MapFleetRules67.FinishRoll(38,0)&&!MapFleetRules67.FinishRoll(12,1)&&MapFleetRules67.FinishRoll(34,1),"player runway requires both movement and takeoff input");
        Require(KitRules67.RoverSlopeNormal<.56f&&KitRules67.RoverSlopeNormal>.38f&&
            KitRules67.RoverRise(.39f,.153f,true)&&!KitRules67.RoverRise(.39f,.153f,false)&&
            !KitRules67.RoverRise(.55f,.3f,true)&&!KitRules67.RoverRise(-.64f,.3f,true),
            "rover handles an incline while stairs, cliffs and large ridges retain limits");
        var held=(false,0,1f,0);var foe=(false,1,-1f,1);
        Require(!Ready(held,foe)&&!Ready(foe,held),"only one capture cannot advance before or after recapture");
        Require(!Ready(held,(false,0,1f,1))&&!Ready(held,(false,0,.999f,0)),"contested and partial flags cannot advance");
        Require(Ready(held,held)&&!Ready((true,0,1f,0),held),"only the fully captured open pair can advance");
        var shape=new[]{new Vector2(0,0),new Vector2(6,0),new Vector2(6,2),new Vector2(2,2),new Vector2(2,6),new Vector2(0,6)};
        bool Inside(float x,float y)=>DesktopRules67.InSelection(false,default,default,shape,new Vector2(x,y));
        Require(Inside(1,5)&&Inside(5,1)&&Inside(2,4)&&!Inside(4,4)&&!Inside(7,1),"concave lasso and boundary");
        Require(DesktopRules67.InSelection(true,new Vector2(5,5),new Vector2(10,5),shape,new Vector2(5,10))&&
            !DesktopRules67.InSelection(true,new Vector2(5,5),new Vector2(10,5),shape,new Vector2(9,9)),"circular radius");
        foreach(float plane in new[]{-2f,.43f,12f,150f}){
            foreach(float zoom in new[]{8f,60f,260f}){
                float height=plane+120;
                for(int i=0;i<2400;i++)height=DesktopRules67.CameraHeight(DesktopRules67.Lift(height,-1,1/60f,zoom),plane);
                Require(height>=plane&&height-plane<.001f,"descent reaches the terrain clearance at every zoom");
                Require(DesktopRules67.Lift(height,1,.1f,zoom)>height,"rise responds from the lower bound");
            }
        }
        int samples=0;
        foreach(float run in new[]{0f,.5f,1f})
        foreach(float crouch in new[]{0f,.5f,1f}){
            float half=LegMotion67.StepHalf(run,crouch),stance=LegMotion67.Share(run,crouch);
            float floor=.155f,hip=.89f-.075f-.067f*run-.31f*crouch;
            LegMotion67.Foot(0,half,stance,.21f,out var start,out var low);
            LegMotion67.Foot(stance,half,stance,.21f,out var end,out var ground);
            LegMotion67.Foot(1-.00001f,half,stance,.21f,out var closed,out var back);
            Require(Math.Abs(start-half)<.0001f&&Math.Abs(end+half)<.0001f&&low==0&&ground==0&&Math.Abs(start-closed)<.001f&&back<.001f,"stance/swing connect without jumps");
            for(int i=0;i<=300;i++){
                float t=i/300f;
                LegMotion67.Foot(t,half,stance,.21f,out var z,out var lift);
                Require(lift>=0&&lift<=.2101f&&(t>stance||lift==0),"sole stance and bounded swing");
                float h=hip-floor-lift,d=MathF.Sqrt(h*h+z*z);
                LegMotion67.Joint(.395f,.340f,d,out var reach,out var along,out var away);
                Require(float.IsFinite(away)&&Math.Abs(along*along+away*away-.395f*.395f)<.00001f&&
                    Math.Abs((reach-along)*(reach-along)+away*away-.34f*.34f)<.00001f,"both joints maintain the measured limb lengths");
                Require(t>stance||Math.Abs(d-reach)<.019f,"flat stance ankle is reachable");
                samples++;
            }
        }
        Require(LegMotion67.Damp(0,1,1f/60,16)>0&&LegMotion67.Damp(1,0,1f/60,16)>0,"landing transitions blend instead of snapping");
        Console.WriteLine($"PASS recapture, studio descent/concave selection and {samples} gait/IK samples");
    }
}
