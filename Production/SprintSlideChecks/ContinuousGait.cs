using System.Globalization;
using System.Numerics;
using System.Text;

static partial class Program
{
    static float Mix(float a,float b,float f)=>a+(b-a)*f;
    static (Vector2 hip,Vector2 knee,Vector2 foot,float bend) ProjectLeg(LegBlend67 b,float phase,int side){
        float run=LegMotion67.Run(b.Speed),sl=LegMotion67.Soft(b.Slide),air=LegMotion67.Soft(b.Air),gait=b.Travel;
        var hip=new Vector2(-.048f*b.Crouch-.035f*sl,
            .89f-LegMotion67.PelvisDrop(run,b.Crouch,.08f*b.Impact*(1-sl),sl,b.Travel));
        float share=LegMotion67.Share(run,b.Crouch),half=LegMotion67.StepHalf(run,b.Crouch);
        LegMotion67.Foot(phase,half,share,LegMotion67.FootLift(run,b.Crouch),out var stride,out var lift);
        var planted=new Vector2(Mix(.027f+stride*gait,LegMotion67.SlideReach(side),sl),.155f+lift*gait*(1-sl));
        var target=Vector2.Lerp(planted,new Vector2(.092f+side*.064f,.246f+side*.04f),air);
        var delta=target-hip;var dir=Vector2.Normalize(delta);
        LegMotion67.Joint(.395f,.340f,delta.Length(),out float reach,out float along,out float away);
        var knee=hip+dir*along+new Vector2(-dir.Y,dir.X)*away;
        var foot=hip+dir*reach;
        float bend=MathF.Acos(Math.Clamp(Vector2.Dot(Vector2.Normalize(knee-hip),Vector2.Normalize(foot-knee)),-1,1))*180/MathF.PI;
        return (hip,knee,foot,bend);
    }
    static void ContinuousGait(string path){
        int count=0;
        float maxKnee=0,maxFoot=0;
        foreach(int hz in new[]{21,32,60,120,144}){
            float dt=1f/hz;
            var transient=new LegBlend67();transient.Reset();
            transient.Step(false,false,false,4,0,-.3f,dt);
            Require(transient.Grounded,"brief loss of the floor probe does not toggle gait");
            transient.Step(false,true,false,4,0,5.5f,dt);
            Require(!transient.Grounded,"real upward jump enters flight without waiting");
            var b=new LegBlend67();b.Reset();
            float phase=0;
            var old=ProjectLeg(b,phase,-1);
            Require(old.bend<29,"idle standing maintains only a slight natural knee bend");
            var other=ProjectLeg(b,phase+.5f,1);
            var frames=new List<(string title,LegBlend67 pose,float phase)>();
            int sample=0;
            float[] picks={.16f,.81f,1.41f,1.86f,2.20f,2.49f,2.93f,3.56f};
            string[] labels={"Stand","Walk","Run","Jump","Landing","Slide","Rise","Crouch"};
            for(int f=0;f<hz*4;f++){
                float t=f*dt;
                bool ground=t<1.58f||t>=2.18f;
                bool slide=t>=2.18f&&t<2.72f;
                float speed=t<.35f?0:t<1.10f?4.65f:t<2.18f?8.41f:t<2.72f?Mix(9.4f,3.45f,(t-2.18f)/.54f):t<3.27f?3.7f:0;
                float crouch=slide||t>3.27f?1:0;
                float up=ground?(t<2.18f?0:-10):Mix(7.21f,-9,(t-1.58f)/.60f);
                b.Step(ground,!ground&&up>.27f,slide,speed,crouch,up,dt);
                float run=LegMotion67.Run(b.Speed);
                if(b.Grounded)phase=LegMotion67.Cycle(phase,dt,LegMotion67.VisualSpeed(b.Speed)*(1-b.Slide),
                    LegMotion67.StepHalf(run,b.Crouch),LegMotion67.Share(run,b.Crouch));
                var present=ProjectLeg(b,phase,-1);var right=ProjectLeg(b,phase+.5f,1);
                foreach(var (a,n) in new[]{(old,present),(other,right)}){
                    float footVel=Vector2.Distance(a.foot,n.foot)/dt,kneeVel=Math.Abs(a.bend-n.bend)/dt;
                    maxFoot=Math.Max(maxFoot,footVel);maxKnee=Math.Max(maxKnee,kneeVel);
                    Require(float.IsFinite(n.bend)&&Math.Abs(Vector2.Distance(n.hip,n.knee)-.395f)<.00002f&&
                        Math.Abs(Vector2.Distance(n.knee,n.foot)-.34f)<.00002f,"leg lengths remain invariant through transitions");
                    Require(footVel<4.7f&&kneeVel<760,$"no one-frame ankle teleport or knee snap: {hz} Hz, t={t:F3}, ankle={footVel:F2}, knee={kneeVel:F1}, phase={phase:F3}");
                    count++;
                }
                if(sample<picks.Length&&t>=picks[sample]){
                    frames.Add((labels[sample],b,phase));sample++;
                }
                old=present;other=right;
            }
            Require(b.Slide<.001f&&b.Air<.001f&&b.Crouch>.95f,"after sliding, crouch settles without stale air/slide pose");
            if(hz==60&&path!=null)WritePoseProjection(path,frames);
        }
        foreach(float speed in new[]{5.683f,8.41f}){
            float run=LegMotion67.Run(speed),v=LegMotion67.VisualSpeed(speed),half=LegMotion67.StepHalf(run,0),share=LegMotion67.Share(run,0);
            float hz=LegMotion67.Cadence(v,half,share);
            Require(Math.Abs(60/hz-(speed>8?30:50))<2,"cadence tracks the source stride periods at 60 fps");
            foreach(int fps in new[]{24,30,60,120,144}){
                float phase=0;int wraps=0;
                for(int k=0;k<fps*10;k++){float next=LegMotion67.Cycle(phase,1f/fps,v,half,share);if(next<phase)wraps++;phase=next;}
                Require(Math.Abs(wraps+phase-10*hz)<.002f,"visual stride rate survives FPS changes");
            }
        }
        Require(Math.Abs(LegMotion67.Cadence(25,.2f,.7f)-1.92f)<.0001f,"foot cadence is bounded at game sprint speed");
        Require(LegMotion67.FootLift(0,1)<.014f&&LegMotion67.FootLift(1,1)<.022f,"crouch walk stays close to the floor at all speeds");
        Require(LegMotion67.LoopTail(.87f)==0&&LegMotion67.LoopTail(1)==1,"imported loop crossfade reaches precisely the authored start");
        Require(LegMotion67.PlayLandingVoice(false,false,false)&&!LegMotion67.PlayLandingVoice(true,false,false)&&
            !LegMotion67.PlayLandingVoice(false,true,false)&&LegMotion67.PlayLandingVoice(true,true,true),"slide only suppresses the desktop landing voice");
        Console.WriteLine($"PASS {count} side-projected moving poses; max ankle {maxFoot:F2} units/s, knee {maxKnee:F0} deg/s at 21–144 Hz (offline projection)");
    }
    static void WritePoseProjection(string path,List<(string title,LegBlend67 pose,float phase)> frames){
        string F(float x)=>x.ToString("0.0",CultureInfo.InvariantCulture);
        var svg=new StringBuilder("<svg xmlns='http://www.w3.org/2000/svg' width='1040' height='235' viewBox='0 0 1040 235'><rect width='1040' height='235' fill='#101821'/><text x='22' y='32' fill='#e1e9ef' font-family='sans-serif' font-size='17'>Storm67 | side-view pose samples (offline simulation, not a Unity screenshot)</text>");
        for(int i=0;i<frames.Count;i++){
            var (title,pose,phase)=frames[i];
            float x=70+128*i,y=181;
            string Pt(Vector2 p)=>F(x+p.X*88)+","+F(y-p.Y*88);
            svg.Append($"<path d='M{x-52} {y}h104' stroke='#4d6775'/><text x='{x}' y='208' text-anchor='middle' font-family='sans-serif' font-size='13' fill='#c5dfe9'>{title}</text>");
            void Draw(int side,float offset,string color){
                var j=ProjectLeg(pose,phase+offset,side);
                svg.Append($"<polyline points='{Pt(j.hip)} {Pt(j.knee)} {Pt(j.foot)} {Pt(j.foot+new Vector2(.145f,-.125f))}' fill='none' stroke='{color}' stroke-width='5' stroke-linecap='round' stroke-linejoin='round'/>");
                svg.Append($"<polyline points='{Pt(j.hip)} {Pt(j.hip+new Vector2(-.06f,.49f))}' fill='none' stroke='#6b8290' stroke-width='11' stroke-linecap='round'/>");
            }
            Draw(-1,0,"#63acff");Draw(1,.5f,"#ffc277");
        }
        svg.Append("</svg>");
        File.WriteAllText(path,svg.ToString());
    }
}
