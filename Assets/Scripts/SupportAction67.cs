using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    PadCharge67 pads;
    bool testSupportClick;
    static void StimKey(Unit u,out float draw,out float press,out float tuck)=>
        SupportRules67.Stim(1-(u.stimPoseUntil-Time.time)/SupportRules67.StimSpan,out draw,out press,out tuck);
    void PoseWorldStim(Unit u){
        if(!u.stimGear)u.stimGear=Make(equipment[Stim],default,0,u.rig,Coat(u.team)).transform;
        u.stimGear.gameObject.SetActive(true);
        u.mainGear.gameObject.SetActive(false);u.backupGear.gameObject.SetActive(false);
        StimKey(u,out var draw,out var press,out var tuck);
        var wrist=V(-.16f,1.03f+.18f*draw,.20f+.14f*draw);
        var right=V(.19f-.24f*draw,1.01f+.22f*draw-.054f*press-.079f*tuck,.25f+.067f*draw+.051f*press);
        u.stimGear.SetLocalPositionAndRotation(right+V(-.01f,.04f,.016f),
            Quaternion.Euler(18+33*draw,-34-39*draw,22+41*draw));
        FindGrip(u.armL,u.handL,wrist,-1);FindGrip(u.armR,u.handR,right,1);
    }
    void ResetPads(){
        pads.Cancel(Firing||!vr&&!exam&&HeldClick(0));
        aiding=null;HelpFraction=0;
    }
    Unit PadsPatient(Unit a,Vector3 eye,Vector3 forward,out float distance){
        Unit pick=null;distance=4.35f;
        foreach(var b in actors){
            if(a==b||b.team!=a.team||!b.Rescue||b.downUntil<=Time.time)continue;
            var delta=b.Aim-eye;
            float d=delta.magnitude;
            if(d>=distance||Vector3.Dot(delta,forward)<d*.79f||!FreeLine(eye,b.Aim))continue;
            pick=b;distance=d;
        }
        return pick;
    }
    // Shared local tool contact, including the remote rover: friendly bodies,
    // scenery and hulls block it, but are never passed to infantry damage.
    Unit ToolInfantry(Unit source,Vector3 from,Vector3 dir,float reach,out RaycastHit h){
        if(!Physics.SphereCast(from,.17f,dir,out h,reach,Scenery|AllMen|AllRigs,QueryTriggerInteraction.Ignore))return null;
        return people.TryGetValue(h.collider,out var foe)&&foe.Live&&foe.ride==null&&foe.team!=source.team?foe:null;
    }
    void RescueAction(Unit a,float dt,bool firing,bool eligible){
        if(!eligible){ResetPads();return;}
        var eye=a.Eye;var forward=LookDirection;
        var enemy=ToolInfantry(a,eye,forward,3.45f,out var hit);
        var ally=PadsPatient(a,eye,forward,out float allyDistance);
        if(enemy!=null&&hit.distance<allyDistance)ally=null;
        else if(ally!=null)enemy=null;
        aiding=ally;
        bool full=pads.Full;
        bool press=exam?testSupportClick:Click(0);
        int hp=pads.Step(firing,press,Time.time>=a.fireAt&&InputReady,ally!=null||enemy!=null,dt);
        HelpFraction=pads.Fraction;
        if(!full&&pads.Full)Sound("ready",.47f);
        if(hp==0)return;
        a.fireAt=Time.time+.47f;useEnd=Time.time+.33f;aiding=null;
        if(ally!=null&&!Revive(ally,a,hp))return;
        if(enemy!=null){
            a.invulnerable=0;
            Hurt(enemy,a,hp==100?SupportRules67.PadsChargedHit:SupportRules67.PadsQuickHit,
                hit.point,false,new Strike(a,ItemLabel(Pads)));
        }
        var q=enemy!=null?hit.point:ally.Pos+Up(.68f);
        int paint=enemy!=null?coral:0x9EFFC8;
        Beam(eye-Up(.22f)+forward*.35f,q,paint,hp==100?.054f:.031f,.13f);
        At(enemy!=null?"snap":"help",q,hp==100?.82f:.57f);
    }
    bool WeldInfantry(Unit a,Vector3 eye,Vector3 forward){
        var foe=ToolInfantry(a,eye,forward,3.55f,out var hit);
        if(foe==null)return false;
        if(Time.time<torchSound)return true;
        a.invulnerable=0;torchSound=Time.time+.151f;useEnd=Time.time+.21f;
        float before=foe.hp;
        Hurt(foe,a,SupportRules67.WeldPulse,hit.point,false,new Strike(a,ItemLabel(Torch)));
        WeldHealthHint(before-foe.hp,false);
        Beam(eye-Up(.16f)+forward*.31f,hit.point,0xFFAD62,.026f,.09f);
        Burst(hit.point,C(0xFFC161),5,1.5f,.019f,.045f);
        At("snap",hit.point,.34f);
        return true;
    }
}
