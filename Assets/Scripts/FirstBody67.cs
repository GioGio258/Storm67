using UnityEngine;
using static Clay;
using static UnityEngine.Mathf;

public partial class Frontline
{
    // A render-only lower-body proxy, never a second character/hitbox.
    internal const int PersonalLayer=30;
    bool ShowingBody67=>travelBody&&travelBody.gameObject.activeInHierarchy;
    // All dimensions below are in metres, with forward along +Z in view-yaw space.
    // Bounds relative to the rest ankle. Sampled once from the active skin,
    // so different boots and soles have their own contacts.
    struct BootPrint67 {
        internal float front,back,left,right,sole,top;
        internal bool ready;
        internal void Add(Vector3 delta){
            if(delta.y>.039f||Abs(delta.x)>.18f||Abs(delta.z)>.32f)return;
            front=Max(front,delta.z);back=Max(back,-delta.z);
            right=Max(right,delta.x);left=Max(left,-delta.x);
            sole=Max(sole,-delta.y);top=Max(top,delta.y);ready=true;
        }
        internal void Fit(float original){
            if(!ready||sole<.035f||front<.04f||back<.015f){
                sole=original;front=.19f;back=.085f;left=right=.078f;top=.035f;
            }
        }
        internal float Extent(Vector3 axis){
            return (axis.x>0?right:-left)*axis.x+(axis.y>0?top:-sole)*axis.y+(axis.z>0?front:-back)*axis.z;
        }
    }
    struct PersonalLeg67 {
        internal BootPrint67 shape;
        internal float liftOff;
        internal void Fit(){shape.Fit(sole);sole=shape.sole;}
        internal Vector3 hip,knee,ankle,restHip,restKnee,restAnkle;
        internal float sole,upper,lower,floor;
        internal Vector3 normal;
        internal Quaternion boot;
        internal PersonalLeg67(Vector3 h,Vector3 k,Vector3 a,float soleHeight){
            this=default;
            restHip=h;restKnee=k;restAnkle=a;
            upper=(k-h).magnitude;lower=(a-k).magnitude;
            sole=soleHeight;normal=Vector3.up;
        }
        internal float MaxHeight(){
            var d=hip-ankle;
            float length=upper+lower-.013f;
            return ankle.y+Sqrt(Max(.01f,length*length-d.x*d.x-d.z*d.z));
        }
        internal void Bend(float y,float side,float crouch){
            hip.y=y;
            var axis=(ankle-hip).normalized;
            LegMotion67.Joint(upper,lower,(ankle-hip).magnitude,out float reach,out float along,out float away);
            var pole=Vector3.ProjectOnPlane(V(side*(.093f+.107f*crouch),0,1),axis);
            if(pole.sqrMagnitude<.001f)pole=Vector3.ProjectOnPlane(Vector3.up,axis);
            knee=hip+axis*along+pole.normalized*away;
            ankle=hip+axis*reach;
        }
    }
    PersonalLeg67 personalLeft,personalRight;
    bool haveStride;
    // Probe below each boot, including the toe, so one raised tread doesn't
    // pull the trailing leg off the ground. A wall stops the forward reach.
    void FootSupport67(Unit a,ref PersonalLeg67 leg,ref Vector3 point,Quaternion body,Quaternion angle,float dt,float air){
        const float radius=.091f;
        var shape=leg.shape;
        var radial=body*point;
        float span=radial.magnitude;
        // Only remove the component normal to the obstruction. Shortening
        // both lateral offsets used to make the toes cross at a wall.
        if(span>.04f&&Physics.SphereCast(a.Pos+Up(.415f),radius,radial/span,out var wall,span+shape.front+.16f,
                Scenery,QueryTriggerInteraction.Ignore)&&Abs(wall.normal.y)<.58f){
            Vector3 outward=Quaternion.Inverse(body)*Flat(wall.normal).normalized;
            float gap=Vector3.Dot(a.Pos+radial-wall.point,body*outward);
            float toe=shape.Extent(Quaternion.Inverse(angle)*-outward);
            if(gap<toe+.013f){
                point+=outward*(toe+.013f-gap);
                radial=body*point;
            }
        }
        float height=-1;
        var normal=Vector3.up;
        if(air<.98f)for(int i=0;i<3;i++){
            var probe=a.Pos+radial+body*V(0,.404f,i==0?0:i==1?shape.front*.955f:-shape.back*.95f);
            if(!Physics.Raycast(probe,Vector3.down,out var hit,.789f,Scenery,QueryTriggerInteraction.Ignore)||hit.normal.y<.62f)continue;
            float y=hit.point.y-a.Pos.y+Vector3.Dot(hit.normal,probe-a.Pos-radial-Up(.404f))/hit.normal.y;
            if(y>height){height=y;normal=Quaternion.Inverse(body)*hit.normal;}
        }
        if(height<-.35f)height=0;
        height=Clamp(height,-.229f,.35f)*(1-air);
        leg.floor=haveStride?Max(height-.004f,LegMotion67.Damp(leg.floor,height,dt,26)):height;
        leg.normal=Vector3.Slerp(leg.normal,normal,haveStride?1-Exp(-dt*24):1);
        leg.boot=Quaternion.FromToRotation(Vector3.up,leg.normal)*angle;
        // At push-off rotate about the sole, not through the ground.
        float bearing=shape.Extent(Quaternion.Inverse(leg.boot)*-normal)/Max(.62f,normal.y);
        leg.liftOff=Max(0,bearing-leg.sole);
    }
    void PersonalStride67(Unit a,float dt){
        var b=a.legBlend;
        float slide=LegMotion67.Soft(b.Slide),air=LegMotion67.Soft(b.Air);
        float crouch=Clamp01(Max(b.Crouch,a.low*.9f))*(1-air);
        float move=b.Travel*(1-air)*(1-slide),run=LegMotion67.Run(b.Speed);
        float phase=a.legCycle,share=LegMotion67.Share(run,crouch);
        var body=Y(yaw);
        var travel=Quaternion.Inverse(body)*a.legDir;
        var glide=Quaternion.Inverse(body)*a.legSlideDir;
        float half=LegMotion67.StepHalf(run,crouch);
        float sway=Sin(phase*2*PI)*move*(.019f-.007f*run);
        float back=LegMotion67.LocalCrouchBack(pitch,crouch);
        void Foot(ref PersonalLeg67 leg,float s,float cycle){
            LegMotion67.Foot(cycle,half,share,LegMotion67.FootLift(run,crouch),out float step,out float lift);
            // Keep lateral strides outside the opposite boot, even when changing direction.
            float spread=.123f+.038f*crouch+.045f*Abs(travel.x)*move;
            float lateral=s*Max(.079f,spread+step*travel.x*move*s*.62f);
            float fore=travel.z*step*move;
            var point=V(lateral,0,-.018f+.067f*crouch+.024f*s+fore-.058f*run*move);
            point=Vector3.Lerp(point,V(s*.176f,0,.095f)+glide*LegMotion67.SlideReach((int)s),slide);
            point=Vector3.Lerp(point,V(s*.152f,0,.066f+s*.082f),air);
            float swing=Clamp01((Repeat(cycle,1)-share)/(1-share));
            float roll=Sin(2*PI*swing)*Sin(PI*swing)*move*(10+run*18)*(1-crouch)*travel.z;
            var angle=Quaternion.Euler(roll+.9f*air-14*slide,4*s,0);
            FootSupport67(a,ref leg,ref point,body,angle,dt,air);
            float airborne=move*lift+air*(.112f+.042f*s);
            leg.ankle=point+Up(leg.sole+leg.floor+.006f+Max(leg.liftOff,airborne));
            leg.hip=V(leg.restHip.x+sway,0,-back+.106f*slide+.034f*run*move-.015f*s*Cos(phase*2*PI)*move);
        }
        Foot(ref personalLeft,-1,phase);Foot(ref personalRight,1,phase+.5f);
        // A common pelvis follows both chains. Soften the approach to full
        // extension to prevent a knee snapping straight at heel strike.
        float neutral=(personalLeft.restHip.y+personalRight.restHip.y)*.5f;
        float down=.054f+LegMotion67.LocalCrouchDrop(crouch)+.085f*slide+.086f*b.Impact*(1-slide);
        down+=move*(.054f+.047f*run-.018f*Cos((phase-.22f)*4*PI));
        float cap=Min(personalLeft.MaxHeight(),personalRight.MaxHeight());
        float y=Min(neutral-down,cap);
        y-=.015f*Pow(Clamp01(1-Abs(neutral-down-cap)/.06f),2);
        personalLeft.Bend(y,-1,crouch);personalRight.Bend(y,1,crouch);
        haveStride=true;
    }
    void HideFirstBody(){
        haveStride=false;
        if(travelBody&&travelBody.gameObject.activeSelf)travelBody.gameObject.SetActive(false);
    }
    void UpdateFirstBody(Unit a,float dt){
        if(vr||!active||a==null||!a.Live||third||Seat!=null||GlassView||a.cable!=null||
            a.swimming||a.glide||a.prone||pitch<13||autoView){
            HideFirstBody();return;
        }
        // Each sole now follows its own tread. Only discard geometry well below both supports.
        float minimum=a.Pos.y-.26f;
        Shader.SetGlobalVector("_PersonalFloor67",new Vector4(0,1,0,-minimum));
        if(!TravelView(a,dt))HideFirstBody();
    }
}
