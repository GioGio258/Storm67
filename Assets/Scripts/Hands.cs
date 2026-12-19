using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    const float HoldKnife=.295f;
    float knifeSince=-1,knifeEnd,swipeAt,throwEnd,examineEnd,useEnd;
    int quickSlot=-1,throwItem;
    int CurrentViewItem=>throwEnd>Time.time?throwItem:!vr&&Time.time<player.stimPoseUntil&&KitUser(player)?Stim:player.Spell;
    bool Reviewing=>examineEnd>Time.time;
    float InspectPulse(){
        float span=InspectSpan67;
        float age=span-(examineEnd-Time.time);
        return SmoothStep(0,1,Min(Clamp01(age/.53f),Clamp01((span-age)/.43f)));
    }
    void InspectGear(Unit a){
        if(a.ride!=null||a.swimming||a.glide||a.recharge>0||Time.time<a.stimPoseUntil||Time.time<throwEnd||Time.time<knifeEnd)return;
        examineEnd=Reviewing?0:Time.time+InspectSpan67;
        zoom=0;aiming=false;
        if(Reviewing&&a.Spell!=Knife)Sound("equip",.42f);
    }
    float strikeAt67;
    void Swipe(Unit a){
        if(a.ride!=null||a.cable!=null||a.glide||Time.time<swipeAt||!a.Live)return;
        alternateCut67=!alternateCut67;
        swipeAt=Time.time+.539f;knifeEnd=Time.time+.401f;
        a.fireAt=knifeEnd;a.invulnerable=0;a.recharge=0;examineEnd=throwEnd=0;
        At("edge",a.Eye,.86f);
        // The two cuts cross the sightline at different instants. Resolve
        // contact then, from the live hand position, once per attack.
        strikeAt67=Time.time+(alternateCut67?.118f:.112f);
    }
    void BladeContact67(Unit a){
        if(strikeAt67==0)return;
        if(!active||a==null||!a.Live||a.ride!=null||a.cable!=null||a.glide||
           a.Spell!=Knife||knifeEnd==0||throwEnd>Time.time){strikeAt67=0;return;}
        if(Time.time<strikeAt67)return;
        strikeAt67=0;
        var p=a.Eye;var d=LookDirection;
        int mask=Scenery|Versus(a.team);
        // A sphere sweep ignores colliders already touching its starting ball.
        bool contactMade=Physics.Raycast(p,d,out var h,.324f,mask,QueryTriggerInteraction.Ignore)||
            Physics.SphereCast(p,.323f,d,out h,1.92f,mask,QueryTriggerInteraction.Ignore);
        var end=contactMade?h.point:p+d*1.92f;
        if(exam&&Command("-paneactions"))Debug.Log($"S67_EDGE from={p:F2} toward={d:F2} point={end:F2} hit={(contactMade?h.collider.name:"none")}");
        if(ShakePlants(p,end,.48f)>0)At("snap",end,.3f);
        if(arena==0&&Abs(end.y-Soil(end.x,end.z))<.73f)CutGrass(end,.65f);
        if(contactMade){
            if(ShatterPane67(h))return;
            if(scenery.TryGetValue(h.collider,out var tree)&&tree.canopy)Chop(tree,2.35f);
            if(people.TryGetValue(h.collider,out var victim))Hurt(victim,a,67,p,false,new Strike(a,ItemLabel(Knife)));
            Burst(h.point,C(0xD4DDD7),12,2.4f,.02f,.06f);
            At("tap",h.point,.53f);
        }
    }
    void KnifeKey(Unit a,bool start,bool down){
        if(exam&&testHoldBlade67)down=true;
        if(start&&Time.time>=swipeAt&&Time.time>=throwEnd){
            knifeSince=Time.time;quickSlot=a.kit!=4?a.kit:-1;
            SelectKit(a,4);equipTime=Time.time-.174f;
            examineEnd=0;a.recharge=0;
        }
        if(knifeSince>=0){
            if(Time.time-knifeSince>=HoldKnife){
                quickSlot=-1;knifeSince=-1;
            }else if(!down){knifeSince=-1;Swipe(a);}
        }
        if(quickSlot>=0&&knifeSince<0&&Time.time>knifeEnd){
            int back=quickSlot;quickSlot=-1;SelectKit(a,back);
        }
    }
    void PersonalControls(Unit a,float dt){
        if(!vr&&!exam&&InputReady&&(Key(KeyCode.LeftBracket)||Key(KeyCode.RightBracket)))
            CycleSight(a,Key(KeyCode.RightBracket)?1:-1);
        if(a.glide){
            examineEnd=0;ResetPads();knifeSince=-1;
            return;
        }
        if(a.swimming){
            examineEnd=throwEnd=0;ResetPads();
            if(!WaterKit(a.kit))SelectKit(a,1);
            if(Key(KeyCode.Alpha2)){quickSlot=-1;knifeSince=-1;SelectKit(a,1);}
            KnifeKey(a,Key(KeyCode.F),Held(KeyCode.F));
            if(Key(KeyCode.R)&&a.kit==1)Recharge(a);
            if(Firing&&knifeSince<0){
                if(a.kit==1)CastPulse(a,LookDirection);
                else if(a.kit==4)Swipe(a);
            }
            return;
        }
        KnifeKey(a,Key(KeyCode.F),Held(KeyCode.F));
        int pick=ReadFootWeapon(a.kit);
        if(Key(KeyCode.Alpha3))pick=2;
        if(Key(KeyCode.Alpha4))pick=3;
        if(!exam&&Abs(PointerScroll)>.05f)pick=a.kit==0?1:0;
        if(pick>=0){quickSlot=-1;knifeSince=-1;SelectKit(a,pick);examineEnd=0;}
        if(Key(KeyCode.R))Recharge(a);
        if(Key(KeyCode.G))Orb(a,LookDirection);
        if(Firing||aiming||a.sprinting||Click(1))examineEnd=0;
        if(Key(KeyCode.I))InspectGear(a);
        bool ready=!Reviewing&&Time.time>=throwEnd&&knifeSince<0;
        if(a.Spell==Pads){RescueAction(a,dt,Firing,ready&&KitUser(a));return;}
        if(!ready)return;
        bool shoot=Firing&&Time.time>=a.fireAt;
        if(shoot&&Time.time<a.stimPoseUntil)a.stimPoseUntil=0;
        if(a.kit<2){
            FootGunTrigger(a);
            return;
        }
        if(a.Spell==Charge){
            if(Click(1)&&InputReady)CastPack(a);
            if(Click(0)&&InputReady)ClearPacks(a,true);
            return;
        }
        if(Launcher(a.Spell)&&!a.chamber&&(PracticeSupply(a)||a.tools>0)&&a.recharge==0)ReloadTube(a);
        if(!shoot)return;
        if(a.kit==2)UseHeavy(a,LookDirection);
        else if(a.Spell==Torch)Weld(a,dt);
        else if(a.kit==4)Swipe(a);
        else if(a.kit==3&&(a.role==1||Click(0)||exam&&Firing))FourthKit(a,LookDirection);
    }
    bool testCableWheel;
    int testCablePick=-1;
    int ReadFootWeapon(int slot){
        if(Key(KeyCode.Alpha1)||exam&&testCablePick==0)return 0;
        if(Key(KeyCode.Alpha2)||exam&&testCablePick==1)return 1;
        if(!exam&&Abs(PointerScroll)>.05f||exam&&testCableWheel)return slot==0?1:0;
        return -1;
    }
    void FootGunTrigger(Unit a){
        bool shoot=Firing&&Time.time>=a.fireAt;
        if(Click(0))a.bufferUntil=Time.time+Max(.1f,a.runReady-Time.time+.05f);
        bool buffered=a.bufferUntil>Time.time;
        if((shoot||buffered)&&Time.time>=a.runReady&&
           (!InfantryTuning67.Get(a.Spell,out var tune)||!tune.tap||exam||vr||buffered))
            CastPulse(a,LookDirection);
    }
    void CastPack(Unit a){
        if(a.Spell!=Charge||a.ride!=null||!a.Live||a.swimming||Time.time<a.toolAt)return;
        if(!PracticeSupply(a)&&a.tools==0||Placed(a)>=4){Advice(ItemLabel(Charge)+(Placed(a)>=4?"  4/4":"  0"));return;}
        a.toolAt=Time.time+.467f;SpendPractice(a,ref a.tools);examineEnd=0;
        useEnd=Time.time+.386f;Toss(a,Charge,LookDirection);
    }
    void PoseBodyItem(Transform kit){
        if(Reviewing){
            float f=InspectPulse();kit.localPosition+=V(-.032f,.121f,.046f)*f;
            float t=InspectionAge67;
            if(player.Spell==Knife&&blade67!=null){
                blade67.Sample(1,out var p0,out var q0,null);
                blade67.Sample(BladeFrame67(),out var p,out var q,null);
                var before=kit.localRotation;
                var pose=Quaternion.Slerp(before,q*Quaternion.Inverse(q0)*before,f);
                kit.localPosition+=before*bladeRing-pose*bladeRing+(p-p0)*.65f*f;
                kit.localRotation=pose;
            }else if(player.Spell==Knife){
                var before=kit.localRotation;
                var pose=before*Quaternion.Euler(5,-54,21)*HookSpin(t);
                kit.localPosition+=f*(before*bladeRing-pose*bladeRing);
                kit.localRotation=Quaternion.Slerp(before,pose,f);
            }else kit.localRotation*=Quaternion.Euler(-14*f,-41*f,21*f*Sin((examineEnd-Time.time)*3.2f));
        }
        if(!vr&&(player.Spell==Rover||player.Spell==ScoutToy)){
            kit.localPosition=V(.078f,1.18f,.30f);
            kit.localRotation=Quaternion.Euler(-14,-9,0);
        }
        if(player.Spell==Torch&&Time.time<player.weldPoseUntil){
            kit.localPosition+=V(-.055f,-.048f,.115f);
            kit.localRotation*=Quaternion.Euler(-11,-6,-12);
        }
        if(player.Spell==Pads&&HelpFraction>0){
            kit.localPosition+=V(-.015f,-.045f,.068f)*HelpFraction;
            kit.localRotation*=Quaternion.Euler(-13*HelpFraction,0,0);
        }
        if(knifeEnd>Time.time&&player.Spell==Knife){
            float f=Clamp01((knifeEnd-Time.time)*2.5f);
            kit.localPosition+=V(.35f*(f-.5f),.078f,.192f*Sin(f*PI));
            kit.localRotation*=Quaternion.Euler(-23,f*130-65,-42);
        }
    }
    void AnimateFirstPerson(int k,ref Vector3 translation,ref Quaternion rotation){
        if(k==Knife){
            translation=translation+V(.049f,.052f,.035f);
            rotation*=Quaternion.Euler(-48,-24,-14);
            if(knifeEnd>Time.time){
                float t=1-Clamp01((knifeEnd-Time.time)*2.495f);
                float strike=SmoothStep(0,1,Clamp01(t*1.72f));
                float amount=Sin(t*PI);
                translation+=V(.14f-.66f*strike,.088f-.122f*strike,.138f)*amount;
                rotation*=Quaternion.Euler(-22+73*strike,74-121*strike,-67*amount);
            }
        }
        if(k==Stim&&Time.time<player.stimPoseUntil){
            StimKey(player,out var draw,out var press,out var tuck);
            translation+=V(-.252f*draw+.018f*press,-.064f*draw-.044f*press-.068f*tuck,.036f*draw+.046f*press);
            rotation*=Quaternion.Euler(23*draw+12*press,-56*draw+11*tuck,35*draw-8*press);
            return;
        }
        if(k==Torch&&Time.time<player.weldPoseUntil){
            float brace=SmoothStep(0,1,Clamp01((player.weldPoseUntil-Time.time)*10));
            translation+=V(-.072f,-.025f,.058f)*brace;
            rotation*=Quaternion.Euler(-13*brace,-4*brace,-17*brace);
            return;
        }
        if(k==Pads&&HelpFraction>0){
            float f=SmoothStep(0,1,HelpFraction);
            translation+=V(-.017f*f,-.018f*f,.06f*f);
            rotation*=Quaternion.Euler(-12*f,0,3*Sin(Time.time*7)*f);
        }
        if(throwEnd>Time.time){
            float p=1-(throwEnd-Time.time)/.412f;
            translation+=V(.057f-.232f*p,.079f+.096f*Sin(PI*p)-.371f*p*p,.067f+.248f*p);
            rotation*=Quaternion.Euler(-52+142*p,28-37*p,-21);
        }else if(useEnd>Time.time){
            float f=Sin(PI*Clamp01((useEnd-Time.time)/.57f));
            var d=k==Stim?V(-.249f,.041f,-.024f):k==Pads?V(-.083f,-.067f,.109f):V(-.038f,.072f,.123f);
            translation+=d*f;
            rotation*=Quaternion.Euler((k==Stim?24:-14)*f,(k==Stim?-63:8)*f,18*f);
        }
        if(Reviewing){
            float f=InspectPulse(),t=2.74f-(examineEnd-Time.time);
            if(k==Knife){Flourish(t,ref translation,ref rotation);return;}
            bool compact=Compact(k);
            float pan=Sin(t*2.52f-.73f);
            var position=V(compact?.067f:.102f,-.045f+.017f*Cos(t*4.77f),compact?.342f:k==3?.662f:.585f);
            if(k==Satchel)position.z+=.16f;
            translation=Vector3.Lerp(translation,position,f);
            rotation=Quaternion.Slerp(rotation,Quaternion.Euler(-8+7*pan,k==Pads||k==Charge||k==Probe?22*pan:-69+18*pan,
                 k==Knife?-11+19*pan:-8+31*pan),f);
        }
    }
    void Grasp(int k,float cycling,bool feeding,ReloadPose film,float boltLift,float boltPull,float progress,float boltBrace){
        bool small=Compact(k);
        Vector3 lead=small?V(-.042f,-.095f,.078f):V(k==1||k==Rocket?-.072f:-.047f,-.041f,k==5||k==8?.187f:.236f);
        Vector3 right=V(.028f,-.085f,-.042f);
        if(k==4){right=V(.015f,-.038f,.034f);lead=V(-.046f,-.049f,.058f);}
        if(k==Knife||k==Stim||k==Frag||k==Smoke)right=V(.006f,k==Knife?-.044f:-.028f,k==Knife?.018f:-.01f);
        if(k==Charge)right=V(.077f,-.084f,0);
        if(k==Torch)right=V(.018f,-.095f,-.018f);
        if(k==Satchel){lead=V(-.163f,-.101f,.017f);right=V(.161f,-.086f,-.041f);}
        if(!vr&&(k==Rover||k==ScoutToy)){lead=V(-.067f,-.018f,-.017f);right=V(.068f,-.021f,-.018f);}
        if(k==Pads){lead=V(-.114f,-.119f,0);right=V(.115f,-.119f,0);}
        if(k==Probe)right=V(.082f,-.144f,0);
        var left=glove.transform;var rt=hold.transform;
        var to=pack?pack.localPosition:V(0,-.071f-.137f*cycling,.059f);
        var grip=feeding?Vector3.Lerp(lead,film.left+V(-.041f,-.008f,.014f),film.handWeight>=0?film.handWeight:Clamp01(cycling*1.35f)):
            Vector3.Lerp(lead,to+V(-.034f,-.006f,.02f),cycling);
        if(!vr&&k==ReloadMotion67.RevolverItem&&feeding){
            var drum=ReloadMotion67.Revolver(progress);
            var pose=hand.localPosition+hand.localRotation*lead;
            left.localPosition=Vector3.Lerp(pose,V(drum.handX,drum.handY,drum.handZ),drum.lead);
            // Point the back of the sleeve down and outward, not through the centre of frame.
            var anchor=V(-.53f,-.55f,.076f);
            var sleeve=V(-.224f,-.206f,-.474f);
            left.localRotation=Quaternion.Slerp(hand.localRotation*Quaternion.Euler(-4,-7,-22),
                Quaternion.FromToRotation(sleeve,anchor-left.localPosition),drum.lead);
            rt.localPosition=hand.localPosition+hand.localRotation*right;
            rt.localRotation=Quaternion.Slerp(hand.localRotation*Quaternion.Euler(-9,9,13),
                Quaternion.FromToRotation(V(.225f,-.207f,-.301f),V(.56f,-.54f,.126f)-rt.localPosition),drum.carry);
            rt.localScale=left.localScale=Vector3.one;glove.SetActive(true);return;
        }
        left.localPosition=hand.localPosition+hand.localRotation*grip;
        left.localRotation=hand.localRotation*Quaternion.Euler(V(-4+cycling*39,-7-12*cycling,-22+21*cycling)+
            film.feedTurn*.32f);
        bool show=feeding||!small||k==4||k==Pads||k==Satchel||!vr&&(k==Rover||k==ScoutToy);
        if(k==Stim&&Time.time<player.stimPoseUntil){
            StimKey(player,out var draw,out var press,out var tuck);
            left.localPosition=V(-.34f+.158f*draw,-.38f+.18f*draw-.021f*press,.26f+.113f*draw);
            left.localRotation=Quaternion.Euler(27-18*draw,49-25*draw,24+18*draw);
            show=draw>.04f||tuck>.02f;
        }
        glove.SetActive(show&&(!Reviewing||k==Pads||k==Satchel));
        bool spin=k==Knife&&Reviewing;
        if(spin){
            float t=2.74f-(examineEnd-Time.time);
            var ring=hand.localPosition+hand.localRotation*bladeRing;
            rt.localPosition=Vector3.Lerp(hand.localPosition+hand.localRotation*right,
                ring+V(.014f,-.012f,-.013f),HookBlend(t));
        }else{
            if(boltBrace>0)right=Vector3.Lerp(right,actionPivot+V(.052f,-.021f+.013f*boltLift,-.121f*boltPull),boltBrace);
            rt.localPosition=hand.localPosition+hand.localRotation*right;
        }
        rt.localRotation=hand.localRotation*Quaternion.Euler(-9+19*boltLift,9,13-47*boltLift);
        float audience=Reviewing?InspectPulse():0;
        float extended=Max(audience,k==Knife||k==Stim||useEnd>Time.time||knifeEnd>Time.time?1:0);
        if(extended>.001f){
            var elbow=V(.508f,-.474f,.175f);
            var gripToElbow=V(.225f,-.207f,-.301f);
            var natural=Quaternion.FromToRotation(gripToElbow,elbow-rt.localPosition);
            rt.localRotation=Quaternion.Slerp(rt.localRotation,natural,extended);
        }
        rt.localScale=V(1,1,1+.29f*audience);
        if(audience>0&&glove.activeSelf){
            var end=V(-.55f,-.464f,.139f)-left.localPosition;
            left.localRotation=Quaternion.Slerp(left.localRotation,Quaternion.FromToRotation(V(-.224f,-.206f,-.474f),end),audience);
        }
    }

}
