using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    struct Bolt {
        public Unit from;public Strike cause;
        public Vector3 pos,v;
        public float end,r,force,amount;
        public int color;
        public bool orbital,rest;
        public int bounces;
        public LinkCamera link;public CursorLink cursor;public Rig vehicleTarget;
        public int kind;
        public Transform orb;
        public TrailRenderer ribbon;
        public MeshRenderer body;
    }
    class Report { public string lhs,rhs;public int color;public float until; }
    readonly List<Bolt> bolts=new List<Bolt>();
    readonly List<Report> feed=new List<Report>();
    int shots,connections,orbHits;
    float nextBotCut,nextBotHeavy;
    string contact="";
    float contactUntil,lastImpact;
    Unit sight;
    float peekAt;
    void FlagFeed(string l,string r,int color){
        if(feed.Count>=5)feed.RemoveAt(0);
        feed.Add(new Report{lhs=l,rhs=r,color=color,until=Time.time+4.718f});
    }
    void PulseFeedback(Unit a,int amount,bool down){
        if(a!=player)return;
        contact=down?"压制成功":"命中  "+amount;
        contactUntil=Time.time+.433f;hitMarker=Time.time+.159f;
        if(down)killMarker=Time.time+.324f;
        if(down||Time.time>lastImpact+.089f){Sound(down?"ding":"tap",down?.69f:.29f);lastImpact=Time.time;}
        connections++;
    }
    Unit ClosestFoe(Vector3 p,int team,float radius){
        float min=radius*radius;
        Unit target=null;
        foreach(var b in actors)if(b.team!=team&&b.Live){
            var d=(b.Aim-p).sqrMagnitude;if(d>min)continue;
            min=d;target=b;
        }
        return target;
    }
    bool FreeLine(Vector3 p,Vector3 dest){
        Vector3 delta=dest-p;
        return !Physics.Raycast(p,delta.normalized,Max(0,delta.magnitude-.086f),Scenery,QueryTriggerInteraction.Ignore);
    }
    void Hurt(Unit b,Unit from,float amount,Vector3 p,bool burst=false,Strike cause=default,bool vehicleLoss=false,bool headContact=false){
        if(!b.Live||Time.time<b.invulnerable||from!=null&&from.team==b.team)return;
        if(b.ride!=null){Dent(b.ride,from,burst?amount:RegularVsRig(b.ride,amount),p,burst,cause);return;}
        if(from!=null&&from!=player){
            if(b==player)amount*=challenge==0?.42f:challenge==1?.69f:.953f;
            else amount*=.862f;
        }
        if(b==player){
            if(!vehicleLoss)RecordLoss(from,cause,b.hp,Max(0,b.hp-amount));
            hurtAngle=Heading(p-b.Pos);impactOrigin=p;
            hurt=Clamp01(hurt+.198f+amount*.0076f);Jolt(b.Pos,Min(.127f,amount*.004f));
            Sound("hurt",.307f);
        }
        b.hp=Max(0,b.hp-amount);b.lastHurt=Time.time;b.lastEnemy=from;
        b.stagger=Time.time+.16f;b.panic=Time.time+1.8f;b.thinkAt=0;
        if(from!=null&&from.team!=b.team)Broadcast(b,3.611f);
        if(from==player)b.helper=player;
        if(from!=null){
            PulseFeedback(from,RoundToInt(amount),b.hp<=0);
            if(from==player){sight=b;peekAt=Time.time+2.736f;}
        }
        if(b.hp>0)return;
        confirmed.Push(Confirmations67.Kind(from!=null&&from==player,true,false,vehicleLoss,headContact));
        if(from!=null){
            if(from==player)Merit(106,from.ride!=null?"载具压制":"压制 "+b.call);
            else from.score+=100;
            from.kills++;
            if(from.ride!=null)from.rideKills++;
            if(b.helper==player&&from!=player){Merit(54,"协助压制");player.assists++;}
            if(b==player||from==player||Distance(player.Pos,b.Pos)<58||b.squad==player.squad&&b.team==side)
                FlagFeed(from.call,b.call,TintOf(from.team));
        }
        bool midair=b.cable!=null;StopCable(b);
        if(midair&&TraceGround(b.Pos,out var step,.05f,56)&&step.point.y<b.Pos.y-.11f)Teleport(b,step.point+Up(.096f));
        b.down=true;b.speed=0;b.downUntil=Time.time+(b==player?7.2f:5.2f);
        b.target=null;b.invulnerable=0;b.v=default;b.dash=default;b.boost=0;
        if(b.wing)b.wing.SetActive(false);
        if(!b.Rescue||b.Pos.y>Height(b.Pos)+10)b.downUntil=Time.time+(b==player?4.2f:1.26f);
        b.cc.enabled=false;b.rig.gameObject.SetActive(true);Pose(b,0);
        Burst(b.Aim,C(TintOf(b.team)),40,3.54f,.03f,.104f);
        if(b==player){
            BeginReport(from,cause);
            PageTo(Page.Down);Sound("down",.63f);HelpFraction=0;
        }
    }
    void Exhaust(Unit a){
        if(!a.down)return;
        a.down=false;a.deaths++;a.go.SetActive(false);
        float regroup=Assault&&a!=player&&a.team==1?InverseLerp(12,32,teamSize)*(3.45f+.55f*(a.squad%4)):0;
        a.respawnAt=Time.time+Random.Range(.56f,2.683f)+regroup;TicketLoss(a.team);
        Burst(a.Pos+Up(.57f),C(TintOf(a.team)),52,3,.046f,.151f);
        if(a==player)OpenDeploy();
    }
    Unit FindDown(Unit a,float r){
        Unit pick=null;float q=r*r;
        foreach(var b in actors){
            if(b.team!=a.team||!b.Rescue||b==a||b.downUntil<=Time.time)continue;
            float d=(a.Pos-b.Pos).sqrMagnitude;
            if(d<q&&FreeLine(a.Aim,b.Aim)){pick=b;q=d;}
        }
        return pick;
    }
    bool Revive(Unit u,Unit a,float hp=79){
        if(!u.Rescue||!a.Live||u.team!=a.team||u.downUntil<=Time.time)return false;
        Vector3 p=u.Pos;
        if(!SafeSpot(p,out var stand))stand=Landing(p,a.team,.71f,5.1f,false);
        int save=u.lives;float orb=u.orbAt,gadget=u.gadgetAt;
        Spawn(u,stand,false);u.lives=save;u.invulnerable=Time.time+1.46f;
        u.orbAt=orb;u.gadgetAt=gadget;u.hp=hp;if(hp<79)u.lastHurt=Time.time;u.recoverAfter=Time.time+11.7f;u.aimAt=Time.time+.684f;u.fireAt=Time.time+.284f;revivalCount++;a.revives++;
        if(a==player){
            Merit(134,"救起 "+u.call);Sound("claim",.68f);
            battleNotes.Add(BattleEvent67.Rescue,u.id,elapsed);
        }
        else a.score+=132;
        if(u==player){
            SetGloves();hurt=0;PageTo(Page.Play);Sound("win",.563f);Notify(a.call+" 将你救起");
        }
        Burst(stand+Up(.633f),C(0x9EFFB2),59,3.44f,.025f,.085f);
        FlashAt(stand+Up(1),4.59f,0x78F7BC);
        return true;
    }
    void CastPulse(Unit a,Vector3 direction){
        if(!a.Live||a.glide||!FirearmReady(a)||Time.time<a.fireAt)return;
        if(a.recharge>0){
            if(a!=player||a.Spell!=11||a.Remaining<=0||a.shellSeated==0)return;
            a.recharge=0;a.shellCount=0;a.reloadWasEmpty=false;
        }
        if(a.Remaining<=0){Recharge(a);return;}
        int k=a.Spell;
        if((k==VisualBolt||k==11)&&ReloadMotion67.BoltWaiting(Time.time,a.boltReadyAt))return;
        bool local=a==player;
        float period=delay[k];
        a.chain++;
        a.fireAt=NextBeat(a.fireAt,period);
        a.invulnerable=0;a.jolt=1;
        a.Remaining--;shots++;
        if(k==VisualBolt||k==11){
            a.visualBoltAt=Time.time;a.visualBoltSpan=ReloadMotion67.ShotDuration(period);
            a.boltReadyAt=Time.time+period;
            a.fireAt=Max(a.fireAt,a.boltReadyAt);
        }
        if(local&&vr)Haptic(.24f,.042f);
        var start=a.Eye;
        var q=Quaternion.LookRotation(direction);
        direction=Deviate(a,q,direction,local);
        if(local&&!vr&&InfantryTuning67.Get(k,out var tune))AddKick(tune);
        a.lastShot=Time.time;a.shotKey=k;a.bufferUntil=0;
        if(local){blow=k==6||k==11||k==3?1.76f:.826f;Sound(shotSounds[k],.72f);}
        else if((Focus-a.Pos).sqrMagnitude<94*94)At(shotSounds[k],start,.43f);
        var origin=start+q*V(.136f,-.162f,.76f);
        if(local&&!third&&spark&&spark.gameObject.activeInHierarchy)origin=spark.position;
        else if(a.rig&&a.rig.gameObject.activeInHierarchy){
            var kit=a.Spell==4?a.backupGear:a.mainGear;
            if(kit){
                var visualTip=k==11?kit.Find("DisplayMuzzle67"):null;
                origin=visualTip?visualTip.position:kit.position+kit.forward*(k==4?.23f:k==3?.76f:.48f);
            }
        }
        if(local&&ActiveArmView)origin=ArmMuzzle(origin);
        int c=local?lumen[k]:TintOf(a.team);
        FireRounds(a,start,direction,origin,c);
        if(a.Remaining==0)Recharge(a);
    }
    void TracePulse(Unit a,Vector3 start,Vector3 direction,Vector3 origin,float range,int id,float power,int color,Rig rig,bool visuals=true,bool pellet=false){
        Flight67 none=default;
        TraceSegment(ref none,a,start,direction,origin,range,id,power,color,rig,visuals,pellet,0);
    }
    readonly RaycastHit[] throughHits=new RaycastHit[16];
    bool TraceSegment(ref Flight67 round,Unit a,Vector3 start,Vector3 direction,Vector3 origin,float range,int id,float power,
                      int color,Rig rig,bool visuals,bool pellet,float travelled){
        bool flight=round.who!=null;
        bool local=a==player;
        bool heavy=id==90||id==91;
        float rad=pellet?.025f:id==3?.069f:heavy?.172f:.097f;
        int mask=Scenery|Versus(a.team)|EnemyKits(a.team);
        RaycastHit info=default;
        bool hit=false;
        if(round.firstTarget==null)hit=Physics.SphereCast(start,rad,direction,out info,range,mask,QueryTriggerInteraction.Ignore);
        else{
            // A second body may be in this same time step. Ignore only the first victim, never scenery.
            int count=Physics.SphereCastNonAlloc(start,rad,direction,throughHits,range,mask,QueryTriggerInteraction.Ignore);
            for(int i=0;i<count;i++){
                var candidate=throughHits[i];
                if(people.TryGetValue(candidate.collider,out var unit)&&unit==round.firstTarget)continue;
                if(hit&&info.distance<=candidate.distance)continue;
                hit=true;info=candidate;
            }
        }
        Vector3 end=hit?info.point:start+direction*range;
        if(arena==0&&end.y<WaterY&&direction.y<-.01f&&start.y>WaterY){
            var water=start+direction*((WaterY-start.y)/direction.y);
            if(Wet(water)){end=water;hit=false;range=-1;if(visuals){Ripple(water,2.1f);Burst(water,C(0x8EEBFA),8,3.4f,.02f,.06f);}}
        }
        if(visuals){
            ShakePlants(start,end,heavy?.24f:.095f,heavy);
            if(Vector3.Dot(end-origin,direction)<=0)origin=start;
            var trail=Vector3.Lerp(origin,end,heavy?.06f:local?.245f:Random.Range(.047f,.66f));
            bool machine=rig!=null&&!heavy;
            if(heavy)VisibleShell(origin,end);
            else Beam(trail,end,machine?0xBD9873:color,machine?.013f:id==3?.026f:.017f,id==3?.092f:.051f);
            if(rig!=null)GunSmoke(rig,origin,direction,heavy);
            if(machine){
                if(local||Distance(Focus,start)<23)SmallVehicleFlash(origin,rig.Air);
            }else if(!flight&&(local||heavy||Distance(Focus,start)<28))FlashAt(origin,(heavy?3.2f:1.53f)*MuzzleDim,color);
        }
        if(!hit)return range<0;
        var cause=ShotOrigin(a,rig,id);
        bool direct=KitHit(info.collider,a,power);
        if(people.TryGetValue(info.collider,out var b)){
            direct=true;
            bool tuned=InfantryTuning67.Get(id,out var tune)&&rig==null;
            bool head=!heavy&&(local||tuned)&&DirectHeadContact(b,info.point,direction,rad);
            if(tuned)power*=InfantryTuning67.Damage(id,travelled+info.distance)/tune.near*(head?tune.head:Limb67(b,info.point)?tune.limb:1);
            Hurt(b,a,power,flight?round.eye:start,false,cause,headContact:local&&head);
            if(flight&&round.firstTarget==null&&tune.collateral>0){
                if(visuals)Burst(end,C(color),9,3.56f,.034f,.084f);
                round.firstTarget=b;round.power*=tune.collateral;
                float step=info.distance+.001f;
                if(step>=range)return false;
                var next=start+direction*step;
                return TraceSegment(ref round,a,next,direction,next,range-step,id,round.power,color,rig,visuals,pellet,travelled+step);
            }
        }else if(motors.TryGetValue(info.collider,out var v)){
            direct=true;
            float amount=heavy?power*1.94f:id==92?power*.55f:rig!=null?power*.33f:RegularVsRig(v,power);
            if(amount>0)Dent(v,a,amount,end,heavy,cause);
            else if(local){contact="装甲抵挡";contactUntil=Time.time+.68f;}
            if(visuals&&!heavy&&(local||Distance(Focus,end)<27))At("hitMetal",end,local?.38f:.19f);
        }
        // A direct hit must open a pane even for an unrendered pellet or
        // a distant bot. Do not apply the area cut to nearby furnishings.
        if(!heavy&&!direct&&ShatterPane67(info))return true;
        if(!visuals)return true;
        if(heavy){
            float r=rig!=null?7.2f:2.482f;
            bool cut=local||!direct&&Time.time>=nextBotHeavy;
            if(!local&&cut)nextBotHeavy=Time.time+.68f;
            Wave(a,end,r,power*.737f,rig!=null?5.26f:3.88f,cut,color,b,vOrNull(info.collider),cause);
        }else if(!direct){
            Burst(end,C(color),id==3?12:5,3.1f,.021f,.061f);
            if(local||Time.time>=nextBotCut&&Distance(Focus,end)<75){
                if(!local)nextBotCut=Time.time+.418f;
                Displace(end,id==3?.697f:.347f,id==3?2.459f:1.41f,local);
            }
        }else Burst(end,C(color),9,3.56f,.034f,.084f);
        return true;
    }
    Rig vOrNull(Collider c)=>motors.TryGetValue(c,out var v)?v:null;
    void Wave(Unit source,Vector3 at,float r,float power,float force,bool excavate,int col,Unit except=null,Rig vehicle=null,Strike cause=default){
        if(excavate)Displace(at,r*.842f,force,source==player);
        float sq=r*r;
        foreach(var b in actors){
            if(!b.Live||b==except||b.ride!=null||b.team==source.team)continue;
            float d=(b.Aim-at).sqrMagnitude;if(d>sq)continue;
            float weight=1-Sqrt(d)/r;
            if(!FreeLine(at+Up(.21f),b.Aim))weight*=.226f;
            Hurt(b,source,power*(.232f+weight*.814f)*Shielding(at,b.Aim),at,true,cause);
        }
        foreach(var v in fleet){
            if(v.blocked||v.Parked||v==vehicle||v.team==source.team)continue;
            float d=(v.pos+Up(.75f)-at).magnitude;
            if(d>r+1.58f)continue;
            Dent(v,source,power*Clamp(2.077f-d/r,.29f,1.721f)*Shielding(at,v.pos+Up(.86f)),at,true,cause);
        }
        bool big=r>3.1f;
        if((Focus-at).sqrMagnitude<152*152||source==player){
            ImpactFx(at,r,col,big);
        }
        if(Wet(at)&&at.y<WaterY+.79f)Splash(at,r*2.1f);
    }
    void ImpactFx(Vector3 at,float r,int col,bool big){
        Burst(at,C(col),big?71:19,r*1.86f,.028f,.152f);
        Burst(at+Up(.26f),C(0xFFF2AB),big?55:9,r*2.7f,.042f,.194f);
        Cloud(at+Up(.21f),r*.67f,big?8:3);
        PushBlast(at,r,big);
        RingFX(at+Up(.19f),col,r,1,.452f);
        FlashAt(at+Up(.66f),r*1.9f,col);
        Jolt(at,big?.433f:.117f);At(big?"break":"hit",at,big?.872f:.418f);
    }
    void ProjectileFrame(float dt){
        for(int i=bolts.Count-1;i>=0;i--){
            var o=bolts[i];Vector3 from=o.pos;
            FlyRound(ref o,dt);
            var delta=o.rest?Vector3.zero:ArcTravel(ref o.v,dt,o.orbital?23:o.kind==PodType?PodFall:o.kind==TrackedType||o.kind==TeleType||o.kind==CursorType?0:FreeFall);
            bool timed=o.kind==Frag||o.kind==Smoke;
            bool hit=timed?SweepToss67(from,delta,o.from.team,out var h):TouchWorld(from,delta,o.from.team,out h,true);
            o.pos=hit?h.point:from+delta;
            bool water=arena==0&&o.pos.y<WaterY;
            if(timed)TossContact(ref o,water,hit,h,from);
            if(Time.time>=o.end||!timed&&(hit||water)){
                if(hit&&o.kind!=SmokeRound&&o.kind!=Satchel&&o.kind!=Smoke&&o.kind!=Charge)
                    KitHit(h.collider,o.from,o.amount);
                if(water)o.pos.y=WaterY;
                if((o.kind==Lob||o.kind==LobType||o.kind==DeckType)&&o.from==player)lastLob=o.pos;
                if(o.kind>=PodType)RoundContact(o,hit?h.collider:null);
                else LandObject(o,hit?h.collider:null);
                if(o.orbital)Lightning(o.pos);
                Destroy(o.orb.gameObject);bolts.RemoveAt(i);continue;
            }
            if(o.link!=null)o.link.pos=o.pos;
            o.orb.position=o.pos;
            if(o.ribbon){
                if(!o.rest&&o.v.sqrMagnitude>.001f)o.orb.rotation=Quaternion.LookRotation(o.v);
                if(o.ribbon.emitting==o.rest)o.ribbon.emitting=!o.rest;
                if(o.link!=null&&o.body){
                    bool visible=remote!=o.link||!InLink;
                    if(o.body.enabled!=visible)o.body.enabled=visible;
                }
            }else{
                if(!o.rest)o.orb.Rotate(216*dt,276*dt,198*dt);
                // Avoid a camera-sized tracer at the point of release.
                bool ownThrow=timed&&o.from==player;
                if(o.kind!=Charge&&!o.rest&&(!ownThrow||(from-player.Eye).sqrMagnitude>1.96f))
                    Beam(from,o.pos,o.color,o.orbital?.212f:ownThrow?.013f:.034f,ownThrow?.052f:.117f);
            }
            bolts[i]=o;
        }
    }
    IEnumerator EchoStorm(Vector3 target,Unit u){
        var p=target;
        if(!TraceGround(Flat(p)+Up(Height(p)),out var hit,49,6))p.y=WaterY;
        else p.y=hit.point.y;
        Sound("alarm",.51f);RingFX(p+Up(.631f),amber,9,1,1.33f);
        yield return new WaitForSeconds(.47f);
        for(int j=0;j<5;j++){
            if(winner>=0)yield break;
            var point=p+(j==0?Vector3.zero:Y(j*90f)*XZ(5.6f,0));
            point.y=Height(point)+59;
            var go=Make("Core",point,0,null,Coat(u.team));go.transform.localScale=Vector3.one*2.6f;
            bolts.Add(new Bolt{from=u,cause=new Strike(u,"风暴共鸣"),pos=point,v=Vector3.down*77,end=Time.time+1.4f,amount=172,force=7.6f,r=7.2f,orb=go.transform,color=0x75F2FF,orbital=true});
            yield return new WaitForSeconds(.276f);
        }
    }
    void AbilityFrame(float dt){
        SupportFrame(dt);
        StepRounds(dt);
        foreach(var a in actors){
            if(!a.Live){
                if(a.down&&Time.time>=a.downUntil)Exhaust(a);
                continue;
            }
            if(Time.time-a.lastHurt>5.3f)a.hp=Min(100,a.hp+dt*13.8f);
            a.jolt=MoveTowards(a.jolt,0,dt*11);
            RecoverSpread(a,dt);
            if(a.Spell==11&&a.recharge>0&&a.shellCount>0)SeatShells(a);
            if(a.queuedBoltReload&&!ReloadMotion67.BoltWaiting(Time.time,a.boltReadyAt)){
                a.queuedBoltReload=false;
                if((a.Spell==VisualBolt||a.Spell==11)&&a.ride==null)Recharge(a);
            }
            if(a.recharge>0&&Time.time>=a.recharge){
                FinishCycle(a);
                if(a==player)Sound(a.Spell<boltClips.Length&&a.Spell>=0?boltClips[a.Spell]??"ready":"ready",.383f);
                if(a==player)Sound("equip",.44f);
            }
        }
    }
}
