static partial class Program
{
    static void Require(bool ok,string check){if(!ok)throw new InvalidOperationException(check);}
    static void Main(string[] args){
        WeaponPortraitChecks();
        LoadPathChecks();
        ReferenceRooms();
        ReferenceCorrections(args);
        SprintSlideRules();
        JumpAndWheelRules();
        CaptureStudioGait();
        SupportChecks();
        ContinuousGait(args.Length>1?args[1]:null);
        WakeReference(args.Length>0?args[0]:Path.Combine("Assets","StreamingAssets","Wake.v67"));
        var menus=new[]{Page.Boot,Page.Lobby,Page.Setup,Page.Options,Page.Guide,Page.Record};
        var previews=new[]{Page.Studio,Page.Survey};
        foreach(bool inside in new[]{true,false})
        foreach(bool wake in new[]{true,false})
        foreach(bool playing in new[]{true,false})
        foreach(float rain in new[]{0f,.12f,.55f,.9f,1f})
        foreach(Page page in Enum.GetValues<Page>()){
            float nominal=rain*(inside?.124f:.31f);
            float gain=previews.Contains(page)?1:playing?.20f:wake&&menus.Contains(page)?.084f:1;
            Require(Math.Abs(PresentationTuning67.RainVolume(rain,inside,wake,page,playing)-nominal*gain)<.0001f,
                $"rain route {page}, Wake={wake}, match={playing}, indoor={inside}");
            Require(Math.Abs(PresentationTuning67.WeatherAccent(wake,page,playing)-
                (!playing&&wake&&menus.Contains(page)?.20f:1f))<.0001f,"rain gust and thunder follow Wake ordinary menus only");
        }
        Console.WriteLine("PASS production rain page routes: both maps, all pages, mid-match settings and previews");
    }
    static void JumpAndWheelRules(){
        foreach(float wheel in new[]{-3f,-.1f,.1f,3f}){
            Require(WingWheel67.Next(0,wheel)==1&&WingWheel67.Next(1,wheel)==0,"wheel toggles slots 1/2 only");
            Require(WingWheel67.Next(2,wheel)==(wheel<0?0:1),"manual slot 3 exits by direction");
        }
        var air=new JumpSlide67();
        foreach(int hz in new[]{21,32,60,120}){
            air.TakeOff(true);
            int frames=(int)(.75f*hz);
            for(int i=0;i<frames;i++){
                Require(!air.Step(false,false,i==2,out bool buffered),"no airborne slide");
                Require(buffered==(i>=2),"one key press persists to landing");
            }
            Require(air.Step(false,true,false,out _)&&!air.Step(false,true,false,out _),"landing consumes once");
        }
        air.TakeOff(false);
        Require(!air.Step(false,false,true,out bool ignored)&&!ignored&&!air.Step(false,true,false,out _),"walking jump cannot queue");
        air.TakeOff(true);
        Require(!air.Step(false,true,false,out _)&&!air.Step(false,false,true,out _),"landing without crouch disarms");
        air.TakeOff(true);
        Require(air.Step(false,true,true,out _)&&!air.Step(false,true,true,out _),"contact-frame press starts once");
        air.TakeOff(true);
        air.Step(false,false,true,out _);
        Require(!air.Step(true,false,false,out _)&&!air.Step(false,true,false,out _),"blocked or W released cancels");
        air.TakeOff(true);
        air.Step(false,false,true,out _);
        air.Clear();
        Require(!air.Step(false,true,false,out _),"reset discards the press");
        Console.WriteLine("PASS desktop plane wheel and sprint-jump crouch buffering");
    }
    static void SprintSlideRules(){
        var latch=new SprintLatch67();
        Require(!latch.Update(false,true,true)&&!latch.Update(true,false,true),"side button without W does not carry into future movement");
        Require(latch.Update(true,true,true),"tap while holding W");
        for(int f=0;f<128;f++)Require(latch.Update(true,false,true),"no need to hold the mouse button");
        Require(!latch.Update(false,false,true)&&!latch.Update(true,false,true),"W release clears the latch");
        Require(latch.Update(true,true,true)&&!latch.Update(true,true,false)&&!latch.Update(true,false,true),"vehicle/menu transitions cannot reuse input");
        foreach(bool run in new[]{true,false})
        foreach(bool foot in new[]{true,false})
        foreach(bool crouch in new[]{true,false})
        foreach(bool blocked in new[]{true,false})
            Require(SprintSlide67.CanStart(run,8,crouch,foot,blocked,3,2)==(run&&foot&&crouch&&!blocked),"slide entry gate");
        Require(!SprintSlide67.CanStart(true,5.9f,true,true,false,3,2)&&!SprintSlide67.CanStart(true,8,true,true,false,2,3),"slow movement and recovery cannot slide");
        foreach(int hz in new[]{21,32,60,120}){
            float distance=0;
            for(int f=0;f<SprintSlide67.Duration*hz;f++)
                distance+=SprintSlide67.Speed(f/(float)hz,0)/hz;
            Require(distance>=3&&distance<3.6f,"short, bounded slide at "+hz);
        }
        Require(SprintSlide67.Speed(.2f,-.5f)<SprintSlide67.Speed(.2f,0)&&
            SprintSlide67.Speed(.2f,.5f)>SprintSlide67.Speed(.2f,0),"gentle slope modifier");
        Require(SprintSlide67.HitWall(true,.1f,.4f)&&!SprintSlide67.HitWall(false,.1f,.4f)&&
            !SprintSlide67.HitWall(true,.38f,.4f),"real wall stops slide; slope-side contacts keep forward travel");
        Console.WriteLine("PASS desktop sprint latch and grounded slide curves at 21/32/60/120 Hz");
    }
}
