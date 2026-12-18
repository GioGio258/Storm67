using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // The source films seat two shells. Repeat just the middle stroke for longer loads.
    static float LoopSpan(Unit a)=>a.reloadWasEmpty?.205f:.2765f;
    static float ShellScale(Unit a)=>1+(a.shellCount-2)*LoopSpan(a);
    static float ShellFilm(Unit a,float time){
        float start=a.reloadWasEmpty?.5475f:.3835f,len=LoopSpan(a);
        float x=time*ShellScale(a)-start;
        if(x<0)return start+x;
        float loops=(a.shellCount-1)*len;
        return Clamp01(start+(x<loops?Repeat(x,len):len+x-loops));
    }
    void SeatShells(Unit a){
        float t=ReloadFraction(a,11)*ShellScale(a);
        float first=a.reloadWasEmpty?.536f:.368f,next=a.reloadWasEmpty?.688f:.651f;
        int seats=Min(a.shellCount,t<first?0:t<next?1:2+FloorToInt((t-next)/LoopSpan(a)));
        int delta=Min(seats-a.shellSeated,ReserveFor(a,a.kit));
        if(delta<=0)return;
        a.shellSeated+=delta;a.Remaining+=delta;ConsumeReserve(a,a.kit,delta);
        if(a==player&&seats>2)Sound(boltClips[11]??"ready",.29f);
    }
    struct Kick67 { public Vector2 offset;public float age,rise,life; }
    readonly Kick67[] kicks67=new Kick67[24];
    int kickCursor;
    Vector2 appliedKick;
    void ResetRecoil(){System.Array.Clear(kicks67,0,kicks67.Length);appliedKick=default;}
    void AddKick(InfantryTuning67.Profile p){
        float strength=Lerp(p.hipKick,p.kick,SmoothStep(0,1,zoom));
        float theta=(p.angle+Random.Range(-p.variation,p.variation))*Deg2Rad;
        float s=Clamp01(strength/6),rise=Lerp(.045f,.135f,s);
        kicks67[kickCursor++%kicks67.Length]=new Kick67{
            offset=new Vector2(Sin(theta),-Cos(theta))*strength,rise=rise,
            life=rise+Lerp(.17f,.32f,s)*Lerp(1.25f,.85f,InverseLerp(20,80,p.recovery))};
    }
    void RecoverRecoil(float dt){
        if(Seat!=null){ResetRecoil();return;}
        Vector2 sum=default;
        for(int i=0;i<kicks67.Length;i++){
            ref var k=ref kicks67[i];
            if(k.life<=k.age)continue;
            k.age+=dt;
            float w=k.age<k.rise?k.age/k.rise:(k.life-k.age)/(k.life-k.rise);
            sum+=k.offset*SmoothStep(0,1,w);
        }
        var delta=sum-appliedKick;appliedKick=sum;
        yaw+=delta.x;pitch=Clamp(pitch+delta.y,-84,84);
    }
    static float CoolCone(float extra,float coef,float pow,float constant,float idle,float dt,bool firing){
        if(extra<=0)return 0;
        return Max(0,extra-dt*(firing?coef*Pow(extra,pow)+constant:idle));
    }
    static void RecoverSpread(Unit a,float dt){
        if(a.kit>1||!InfantryTuning67.Get(a.Spell,out var t))return;
        var s=t.spread;bool hot=Time.time-a.lastShot<.12f;
        a.bloom=CoolCone(a.bloom,s.recoverCoefHip,s.recoverPowHip,s.recoverConstHip,s.stopHip,dt,hot);
        a.aimBloom=CoolCone(a.aimBloom,s.recoverCoefAds,s.recoverPowAds,s.recoverConstAds,s.stopAds,dt,hot);
    }
    float SpreadOf(Unit a,float ads){
        if(a.kit>1||!InfantryTuning67.Get(a.Spell,out var p))return 0;
        var s=p.spread;
        bool moving=a.speed>.25f,air=!a.swimming&&Time.time-a.grounded>.145f;
        float lo,hi;
        if(air){lo=s.jumpHipMin;hi=s.jumpHipMax;}
        else if(a.prone){lo=moving?s.proneMoveMin:s.proneStillMin;hi=moving?s.proneMoveMax:s.proneStillMax;}
        else if(a.duck){lo=moving?s.crouchMoveMin:s.crouchStillMin;hi=moving?s.crouchMoveMax:s.crouchStillMax;}
        else {lo=moving?s.hipMoveMin:s.hipStillMin;hi=moving?s.hipMoveMax:s.hipStillMax;}
        float hip=Min(hi,lo+a.bloom);
        float aim=Min(air?s.jumpAdsMax:moving?s.adsMoveMax:s.adsStillMax,(air?s.jumpAdsMin:moving?s.adsMoveMin:s.adsStillMin)+a.aimBloom);
        var lensInfo=lenses[a.Spell];
        hip*=lensInfo.hip/Max(.00001f,InfantryTuning67.Cone(p.hip));
        if(p.sight>0)aim*=lensInfo.ads/Max(.00001f,InfantryTuning67.Cone(p.sight));
        return InfantryTuning67.Cone(Lerp(hip,aim,ads));
    }
    Vector3 Deviate(Unit a,Quaternion q,Vector3 direction,bool local){
        InfantryTuning67.Get(a.Spell,out var t);
        float ads=local?SmoothStep(0,1,zoom):.78f;
        Vector2 v=Random.insideUnitCircle*SpreadOf(a,ads);
        float scale=lenses[a.Spell].rise/Max(.00001f,InfantryTuning67.Cone(t.hipBloom));
        if(ads>.5f)a.aimBloom=Min(t.spread.adsMoveMax,a.aimBloom+t.bloom*scale);
        else a.bloom=Min(t.spread.hipMoveMax,a.bloom+t.hipBloom*scale);
        return (direction+q*V(v.x,v.y,0)).normalized;
    }

    // Snapshot the shooter and gun so changing slots cannot change an in-flight hit.
    struct Flight67 {
        public Unit who,firstTarget;
        public Vector3 eye,pos,velocity;
        public int slot,color;
        public float length,limit,gravity,power;
        public bool trail,pellet;
    }
    readonly List<Flight67> projectiles67=new List<Flight67>(256);
    void FireRounds(Unit a,Vector3 start,Vector3 direction,Vector3 muzzle,int color){
        int k=a.Spell;InfantryTuning67.Get(k,out var t);
        var q=Quaternion.LookRotation(direction);
        if(a==player||Distance(Focus,start)<28)FlashAt(muzzle,1.53f*MuzzleDim,color);
        for(int i=0;i<t.pellets;i++){
            var offset=t.pellets==1?Vector2.zero:Random.insideUnitCircle*InfantryTuning67.Cone(t.spread.pelletCone);
            var dir=(direction+q*V(offset.x,offset.y,0)).normalized;
            projectiles67.Add(new Flight67 {who=a,eye=start,pos=start,velocity=dir*t.speed,gravity=t.gravity,
                length=0,limit=a.Submerged?16:Min(600,t.speed*1.2f),slot=k,color=color,
                power=impact[k]/t.pellets,trail=i==0,pellet=t.pellets>1});
        }
    }
    void StepRounds(float dt){
        if(dt<=0)return;
        for(int i=projectiles67.Count-1;i>=0;i--){
            var f=projectiles67[i];
            Vector3 delta=f.velocity*dt+Up(.5f*f.gravity*dt*dt);
            float dist=Min(f.limit-f.length,delta.magnitude);
            Vector3 dir=delta.normalized;
            bool done=TraceSegment(ref f,f.who,f.pos,dir,f.pos,dist,f.slot,f.power,f.color,null,f.trail,f.pellet,f.length);
            if(!done&&dist+f.length<f.limit){
                f.pos+=dir*dist;f.velocity.y+=f.gravity*dt;f.length+=dist;
                projectiles67[i]=f;continue;
            }
            projectiles67[i]=projectiles67[projectiles67.Count-1];
            projectiles67.RemoveAt(projectiles67.Count-1);
        }
    }
    static bool Limb67(Unit target,Vector3 point){
        var local=target.go.transform.InverseTransformPoint(point);
        return Abs(local.x)>.24f||local.y<(target.prone?.16f:target.duck?.45f:.71f);
    }
}
