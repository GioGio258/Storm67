using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline {
    const float MinLift67=2.35f, MaxLanding67=6f;
    // Pick the lower boarding position and a usable patch on the upper
    // landing. The rope stays plumb. A short overhead guide carries riders
    // inboard of the lip before putting their feet on the upper floor.
    static bool TryLift67(StudioCable record,out Cable lift){
        lift=null;
        if(!CableFooting(record.A,out var a)||!CableFooting(record.B,out var b))return false;
        if(a.y>b.y)(a,b)=(b,a);
        var direction=Flat(b-a);
        float gap=direction.magnitude,rise=b.y-a.y;
        if(gap<.58f||gap>MaxLanding67||rise<MinLift67)return false;
        var c=new Cable{label="升降索 "+(record.id+1),slot=record.id,authored=true,look=direction/gap,
            a=a,b=b,vertical=rise+.12f,lip=Sqrt(gap*gap+.12f*.12f)};
        c.foot=a+c.look*.36f;
        c.head=c.foot+Up(c.vertical+1.376f);
        c.run=c.vertical+c.lip;
        c.time=.48f+c.run/8.85f;
        if(!LiftClear67(c))return false;
        lift=c;return true;
    }
    static bool LiftClear67(Cable c){
        // Check both the vertical shaft and the turn at full resolution.
        // A single diagonal cast here can miss a projecting floor slab.
        bool Clear(Vector3 from,Vector3 to){
            var delta=to-from;
            return !Physics.CheckCapsule(from+Up(.395f),from+Up(1.516f),.35f,Scenery,QueryTriggerInteraction.Ignore)
                &&!Physics.CapsuleCast(from+Up(.395f),from+Up(1.516f),.35f,delta.normalized,out _,delta.magnitude,Scenery,QueryTriggerInteraction.Ignore);
        }
        var elbow=c.a+Up(c.vertical);
        if(!Clear(c.a,elbow)||Physics.SphereCast(c.foot+Up(.2f),.055f,Vector3.up,out _,c.vertical+1.3f,Scenery,QueryTriggerInteraction.Ignore))return false;
        var previous=elbow;
        for(int i=1;i<=12;i++){
            var next=c.Foot((c.vertical+c.lip*i/12)/c.run);
            if(!Clear(previous,next))return false;
            previous=next;
        }
        return true;
    }
    bool FindLiftBase67(){
        if(!labCableB.HasValue)return false;
        var top=labCableB.Value;
        // Prefer the closest edge facing the viewer. The author can still
        // set or override either end by hand.
        float facing=Heading(Flat(cam.transform.position-top));
        for(int ring=0;ring<=12;ring++)for(int step=0;step<24;step++){
            var q=Y(facing+((step+1)/2)*(step%2==0?15:-15));
            var aim=top+q*XZ(0,1.24f+.38f*ring);
            if(!Physics.Raycast(aim+Up(.17f),Vector3.down,out var hit,211,Scenery,QueryTriggerInteraction.Ignore)||
                top.y-hit.point.y<MinLift67||hit.normal.y<.64f)continue;
            var record=DraftCable(hit.point);
            if(!TryLift67(record,out var lift))continue;
            labCableA=lift.a;labCableB=lift.b;labCablePick=0;return true;
        }
        return false;
    }
    void DrawLift67(Cable c){
        var b=new Batch();
        var side=Vector3.Cross(Vector3.up,c.look);var q=Quaternion.LookRotation(c.look);
        void Bar(Vector3 at,float w,float h,float d,int tint,float lit=1)=>b.Box(at,V(w,h,d),C(tint,lit),q);
        foreach(var p in new[]{c.a,c.b}){
            Bar(p-Up(.038f),1.27f,.077f,1.14f,winch);
            for(int j=-2;j<=2;j++)Bar(p+c.look*(j*.19f),1.17f,.021f,.154f,j%2==0?fastener:lineInk);
            foreach(int s in new[]{-1,1}){
                Bar(p+side*(s*.594f)+Up(.019f),.068f,.035f,1.14f,hoist);
                Bar(p+side*(s*.48f)+Up(.027f),.038f,.026f,1.14f,splice);
            }
        }
        var start=c.foot+Up(.17f);var end=c.head;
        Strand(b,start,end,.063f,cord,.42f);
        Strand(b,start+side*.109f,end+side*.109f,.032f,winch);
        for(float y=.43f;y<c.vertical+1.14f;y+=1.1f)Bar(c.foot+Up(y),.082f,.092f,.083f,splice);
        Bar(start,.38f,.32f,.26f,winch);Bar(start+Up(.14f),.29f,.079f,.21f,hoist);
        var railEnd=c.b+c.look*.36f;
        // Support the cantilever from the landing. Keep both the operator
        // and the path off the platform clear of posts and head-height bars.
        var tip=railEnd+Up(2.47f);
        foreach(int s in new[]{-1,1}){
            var p=railEnd+side*(s*.614f);
            Bar(p+Up(1.21f),.123f,2.45f,.143f,winch);
            Bar(p+Up(1.08f),.14f,.71f,.155f,hoist);
            Bar(p+Up(2.06f),.138f,.105f,.18f,teal,.18f);
            Bar(p+Up(.135f),.2f,.29f,.315f,fastener);
            Strand(b,p+Up(1.78f),tip+side*(s*.614f)-c.look*Min(1.1f,c.lip*.72f),.082f,fastener);
        }
        Bar(tip,1.46f,.161f,.256f,hoist);
        var arm=tip-c.look*Flat(c.b-c.a).magnitude;
        Strand(b,arm,tip,.148f,hoist);Strand(b,arm-Up(.11f),tip-Up(.11f),.071f,lineInk);
        Strand(b,arm,end,.072f,fastener);
        Bar(arm,.334f,.253f,.374f,winch);Bar(arm+Up(.16f),.23f,.105f,.21f,teal,.19f);
        var last=end;
        for(int i=1;i<=12;i++){
            var next=c.GripAt((c.vertical+c.lip*i/12)/c.run);
            Strand(b,last,next,.063f,hoist);last=next;
        }
        Strand(b,last,tip,.068f,winch);
        c.visual=Node(c.label);b.Place("垂直缆绳与上端导轨",default,true,c.visual.transform);
        AddTrolley(c,c.visual.transform);
    }
}
