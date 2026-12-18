static class Program
{
    static void Require(bool ok,string check){if(!ok)throw new InvalidOperationException(check);}
    static void Main(){
        SprintSlideRules();
        foreach(bool inside in new[]{true,false}){
            foreach(bool wake in new[]{true,false})
            foreach(float rain in new[]{0f,.12f,.55f,.9f,1f}){
                float original=PresentationTuning67.RainVolume(rain,inside,wake,false);
                float menu=PresentationTuning67.RainVolume(rain,inside,wake,true);
                Require(Math.Abs(PresentationTuning67.RainVolume(rain,inside,wake,false,true)-original*.2f)<.0001f,"match gain ratio");
                Require(Math.Abs(menu-original*(wake?.42f*.20f:1))<.0001f,"only Wake menu gets the additional one-fifth reduction");
            }
        }
        Console.WriteLine("PASS match rain gain at one-fifth for both maps and indoor/outdoor, Wake menu also one-fifth of its former gain");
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
