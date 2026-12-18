using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    enum MountMode { Transport, Cannon, Belt, Cluster, Lobber, Mortar, Auto, Tracker, Television, Cursor, WingAuto, WingDrop }
    const float HoldCourse=1.5f;
    const int PodType=131,TrackedType=132,TeleType=133,LobType=134,DeckType=135,CursorType=136,WingDropType=137;
    const float PodSpeed=240f;
    const int WingRPM=1200;
    sealed class CursorLink {
        public Rig host;
        public Vector3 point;
        public float end;
        public bool active;
    }
    sealed class SeatStores {
        public int driverKit,secondKit,drop;
        public bool scanning,visited,dropLatch;
        public Vector2 scan;
        public int auxiliary,seek,tele,cued,salvo;
        public float auxAt,seekAt,teleAt,auxFill,seekFill,teleFill,burstAt,nextSide;
        public Rig target;
        public float since,progress;
        public Unit operator1,operator2;
        public Vector3 primaryDir,secondDir;
        public CursorLink cursor;
        public int port;
        public bool streaming;
        public double nextPulse;
    }
    sealed class LinkCamera {
        public Rig host;
        public float heading,look,end;
        public Vector3 pos;
        public Vector3 axis=>Quaternion.Euler(look,heading,0)*Vector3.forward;
    }
    LinkCamera remote;
    bool InLink=>remote!=null&&remote.host==Seat&&Seat!=null&&player.seat==1&&!Seat.blocked;
    int cursorFired,cursorHits,wingFired;
    int podFired,burstFired,mortarFired,trackedFired,trackedHits,screenFired,screenHits,rotaryFired;
    static int SideStock(Rig r)=>r.Heavy?15:r.Boat?8:0;
    static int RapidCount(Rig r)=>r.Heavy?5:r.Boat?2:r.Rotor?4:0;
    static float SidePeriod(Rig r)=>(r.Heavy?3.5f:3.86f)*r.reloadScale;
    static bool ArmedSecond(Rig r)=>r.Heavy||r.Rotor||r.Boat;
    static MountMode Mounted(Rig r,int seat)=>StationMode(r,seat,seat==0?r.bay.driverKit:r.bay.secondKit);
    static MountMode StationMode(Rig r,int seat,int slot){
        if(r.Bike)return MountMode.Transport;
        if(seat==0){
            if(r.Wing)return slot==0?MountMode.WingAuto:slot==1?MountMode.Tracker:MountMode.WingDrop;
            if(r.Rotor)return slot==0?MountMode.Cluster:MountMode.Cursor;
            return slot==0?MountMode.Cannon:MountMode.Belt;
        }
        if(seat==1){
            if(r.Heavy)return MountMode.Lobber;
            if(r.Boat)return MountMode.Mortar;
            if(r.Rotor)return slot==0?MountMode.Auto:MountMode.Television;
        }
        return MountMode.Transport;
    }
    static string MountLabel(Rig r,MountMode w){
        switch(w){
            case MountMode.Cannon:return r.Heavy?"坦克主炮":r.Boat?"舰炮":"装甲车火炮";
            case MountMode.Belt:return r.Heavy?"Browning M2":r.Boat?"艇载机枪":"车载机枪";
            case MountMode.Lobber:return "五连发榴弹炮";
            case MountMode.Mortar:return "双发迫击炮";
            case MountMode.Cluster:return "四联火箭弹";
            case MountMode.Auto:return "加特林机炮";
            case MountMode.Cursor:return "陶氏导弹";
            case MountMode.WingAuto:return "机炮";
            case MountMode.WingDrop:return "500 磅炸弹";
            case MountMode.Tracker:return "制导导弹";
            case MountMode.Television:return "TV 弹";
            default:return "运输席";
        }
    }
    static string WeaponLabel(Rig r,int seat,int slot)=>MountLabel(r,StationMode(r,seat,slot));
    static string SeatTitle(Rig r,int k)=>k==0?"驾驶席":k==1&&ArmedSecond(r)?"火力席":"运输席";
    static string KitSummary(int type)=>IsBike(type)?"双人轻型运输  /  无武器":IsWing(type)?"单人    机炮 1200 发/分  /  制导导弹  /  500 磅炸弹":
        type==2?"驾驶席  四联火箭弹 / 陶氏导弹     火力席  加特林机炮 / TV 弹":
        type==1?"驾驶席  火炮 / 机枪     火力席  五连发榴弹炮":
        type==3&&arena==0?"驾驶席  火炮 / 机枪     火力席  双发迫击炮":"驾驶席  火炮 / 机枪     后排  两个运输席";
    static void ClearLock(Rig r){
        var b=r.bay;
        b.target=null;b.progress=b.since=0;
    }
    static void ResetBays(Rig r){
        r.bay=new SeatStores{auxiliary=SideStock(r),drop=r.Wing?1:0,seek=r.Air?2:0,tele=r.Rotor?1:0};
        r.shells=r.maxShells;r.serviced=false;r.lastHit=-20;
    }
    static void StopDriverFeed(Rig r){
        ClearLock(r);
        r.bay.streaming=r.bay.scanning=false;
        if(r.bay.cursor!=null){r.bay.cursor.active=false;r.bay.cursor=null;}
    }
    void Disengage(Rig r,Unit u){
        if(r==null||u==null)return;
        if(r.driver==u){StopDriverFeed(r);r.bay.operator1=null;r.bay.cued=0;}
        if(r.passenger==u){r.bay.operator2=null;r.bay.salvo=0;}
        if(u==player){remote=null;aiming=false;zoom=0;ClearCabin();}
    }
    void ChooseMount(int slot){
        var r=Seat;
        if(r==null||r.blocked||slot<0||slot>(r.Wing&&player.Driver?2:1))return;
        var b=r.bay;
        if(player.Driver){
            if(b.driverKit==slot)return;
            StopDriverFeed(r);b.driverKit=slot;
        }else if(player.seat==1&&r.Rotor){
            if(b.secondKit==slot&&!InLink)return;
            if(InLink)remote=null;
            b.secondKit=slot;
        }else{
            Advice(player.seat==1&&ArmedSecond(r)?"该席位只有一组武器":"运输席    F1 驾驶    F 换座");return;
        }
        inputBrake=Time.time+.123f;Sound("equip",.416f);
    }
    bool FillBank(ref int stock,int max,ref float fraction,float interval,float dt,int batch=1){
        if(max<=0||stock>=max){fraction=0;return false;}
        fraction+=dt/interval;
        if(fraction<1)return false;
        int cycles=FloorToInt(fraction);
        int n=Min(max-stock,cycles*Max(1,batch));fraction-=cycles;stock+=n;
        if(stock>=max)fraction=0;
        return true;
    }
    void ServicePools(Rig r,float dt){
        if(r.blocked||r.hp<=0)return;
        var b=r.bay;
        bool fast=r.serviced;
        if(r.Air)AirPickup(r);
        if(Time.time-r.lastHit>(fast?1.5f:6f)){
            r.hp=MoveTowards(r.hp,r.max,dt*r.max*(fast?.093f:.021f));
            if(r.hp>=r.max-.01f&&r.worn)RestorePanels(r);
        }
        bool added=FillBank(ref r.shells,r.maxShells,ref r.supply,fast?1.38f:r.Air?3.84f:6.4f,dt,r.Air?4:1);
        if(r.Air){
            added|=FillBank(ref b.seek,2,ref b.seekFill,fast?4.7f:17f,dt);
            if(r.Rotor)added|=FillBank(ref b.tele,1,ref b.teleFill,fast?4.2f:14f,dt);
        }else if(ArmedSecond(r))added|=FillBank(ref b.auxiliary,SideStock(r),ref b.auxFill,fast?.945f:r.Heavy?3.1f:4.7f,dt,RapidCount(r));
        if(added&&Seat==r)Sound("mark",.201f);
    }
    bool StoresFull(Rig r)=>r.shells>=r.maxShells&&r.bay.auxiliary>=SideStock(r)&&(!r.Air||r.bay.seek==2&&(!r.Rotor||r.bay.tele==1)&&(!r.Wing||r.bay.drop==1));
    void TrackSight(Rig r,Vector3 start,Vector3 view){
        var b=r.bay;
        Rig next=null;
        if(r.Wing&&r.driver==player&&aiming&&active&&b.seek>0&&Time.time>=b.seekAt){
            // Screen-space acceptance widens slightly on an existing mark. A
            // solid obstacle, a lost target, or releasing aim still clears it.
            float best=1e7f;
            foreach(var v in fleet){
                if(v.team==r.team||v.blocked||v.Parked||v.hp<=0)continue;
                Vector3 delta=v.pos+Up(v.height*.52f)-start;
                float depth=Vector3.Dot(delta,view);
                if(depth<=1||depth>380)continue;
                float error=(delta-view*depth).magnitude;
                float allowance=v.width*.33f+depth*(b.target==v?.085f:.058f);
                if(error>allowance)continue;
                float score=error/depth*(b.target==v?.42f:1);
                if(score>=best||!FreeLine(start,start+delta))continue;
                best=score;next=v;
            }
        }
        if(next==null){ClearLock(r);return;}
        if(b.target!=next){b.progress=0;b.since=Time.time;b.target=next;}
        float prior=b.progress;
        b.progress=Clamp01((Time.time-b.since)/HoldCourse);
        if(prior<1&&b.progress>=1)Sound("mark",.71f);
    }
    Vector3 VehicleAim(Rig r,Vector3 p){
        if(r.Wing)return ScanView(r)?BellyPose(r)*Vector3.forward:r.go.transform.forward;
        Vector3 dir=LookDirection;
        // Only external cinematic cameras supply their own direction.
        if(!autoView&&!MountZoom&&cam.transform.position.y>WaterY){
            var ray=cam.ViewportPointToRay(new Vector3(.5f,.5f));
            var destination=Physics.Raycast(ray,out var point,383,Scenery|Versus(r.team))?point.point:ray.GetPoint(152);
            if(Vector3.Dot(ray.direction,destination-p)>1.21f)dir=(destination-p).normalized;
        }
        return dir;
    }
    static Vector3 DriverPoint(Rig r)=>r.Wing?r.go.transform.TransformPoint(V(0,1.49f,3.7f)):r.Boat?r.crown.position+Up(.409f):r.pos+Up(r.Rotor?1.12f:r.Heavy?2.13f:2.285f);
    void DriverAction(Rig r,Unit who,Vector3 p,Vector3 dir,bool firing){
        var b=r.bay;
        bool local=who==player;
        var mode=local?Mounted(r,0):r.Wing?MountMode.WingAuto:r.Rotor?MountMode.Cluster:MountMode.Cannon;
        if(!firing||mode!=MountMode.WingAuto)b.streaming=false;
        if(!firing)b.dropLatch=false;
        if(mode==MountMode.WingAuto)dir=r.go.transform.forward;
        if(mode==MountMode.Cursor&&b.cursor!=null){
            if(!b.cursor.active||Time.time>=b.cursor.end)b.cursor=null;
            else b.cursor.point=CursorSpot(r,p,dir);
        }
        if(mode==MountMode.Tracker)TrackSight(r,p,dir);
        else if(b.target!=null)ClearLock(r);
        if(!firing)return;
        switch(mode){
            case MountMode.WingDrop:
                WingDrop(r,who);break;
            case MountMode.WingAuto:
                WingStream(who,r,p,dir,local);break;
            case MountMode.Cursor:
                if(!local||Time.time<b.seekAt||b.seek<=0||b.cursor!=null)return;
                b.seek--;b.seekAt=Time.time+2.3f*r.reloadScale;
                LaunchRound(who,r,p,dir,CursorType,null);
                break;
            case MountMode.Belt:
                CrewBurst(who,r,p,dir,local);break;
            case MountMode.Cannon:
                FireMain(r,who,p,dir,local);break;
            case MountMode.Cluster:
                if(Time.time<r.shotAt||r.shells<=0||b.cued>0)return;
                b.cued=Min(4,r.shells);b.operator1=who;b.primaryDir=dir;
                b.burstAt=Time.time;r.shotAt=Time.time+r.period;
                break;
            case MountMode.Tracker:
                if(!local||Time.time<b.seekAt||b.seek<=0||b.target==null||b.progress<1)return;
                b.seek--;b.seekAt=Time.time+2.3f*r.reloadScale;
                LaunchRound(who,r,p,dir,TrackedType,b.target);ClearLock(r);
                break;
        }
    }
    static Vector3 CursorSpot(Rig r,Vector3 p,Vector3 dir){
        return Physics.Raycast(p,dir,out var hit,430,Scenery|Versus(r.team),QueryTriggerInteraction.Ignore)
            ?hit.point:p+dir*315;
    }
    void WingStream(Unit who,Rig r,Vector3 p,Vector3 dir,bool local){
        var b=r.bay;
        if(Time.time<r.cooldown){b.streaming=false;return;}
        // Carry the fractional interval on held input even at 15 Hz. Do not
        // bank shots while released, parked, or switching between slots.
        double now=Time.timeAsDouble;
        if(!b.streaming){
            b.streaming=true;
            // A held input covers this full simulation tick, including the part
            // before the first sample on machines running slower than 20 fps.
            double first=now-System.Math.Max(0,Time.deltaTime-60.0/WingRPM);
            b.nextPulse=System.Math.Max(first,b.nextPulse);
        }
        int fired=0;
        while(b.nextPulse<=now+.00001&&fired<6){
            b.nextPulse+=60.0/WingRPM;fired++;wingFired++;
            TracePulse(who,p,dir,p+dir*1.83f,325,92,(local?25:14)*r.mainScale,TintOf(r.team),r);
            AddBurstHeat(r,60f/WingRPM);
            if(Time.time<r.cooldown){b.streaming=false;break;}
        }
        if(fired==0)return;
        At("wingFire",p,local?.469f:.248f);
        if(local){blow=.469f;Jolt(p,.029f);}else botShots+=fired;
    }
    void SecondAction(Rig r,Unit u,Vector3 dir){
        var b=r.bay;
        if(!ArmedSecond(r)||u==null||r.passenger!=u||!u.Live)return;
        bool local=u==player;
        if(r.Rotor){
            if(!local||b.secondKit==0){
                if(Time.time<r.load||Time.time<r.cooldown)return;
                var point=r.gunner.position;
                r.load=NextBeat(r.load,.138f);rotaryFired++;
                TracePulse(u,point,dir,point+dir*.87f,243,92,(local?39:25)*r.auxScale,TintOf(r.team),r);
                At("rotaryFire",point,local?.73f:.402f);
                r.heat=Min(1,r.heat+.039f);if(r.heat>.999f)r.cooldown=Time.time+2.42f;
                if(local){blow=.653f;Jolt(point,.051f);}else botShots++;
            }else if(!InLink&&b.tele>0&&Time.time>=b.teleAt){
                b.tele--;b.teleAt=Time.time+5.25f*r.reloadScale;
                LaunchRound(u,r,r.gunner.position,dir,TeleType,null);
            }
            return;
        }
        if(Time.time<b.auxAt||b.salvo>0||b.auxiliary<=0)return;
        b.salvo=Min(RapidCount(r),b.auxiliary);b.operator2=u;b.secondDir=dir;
        b.auxAt=Time.time+SidePeriod(r);b.nextSide=Time.time;
    }
    void SalvoFrame(Rig r){
        var b=r.bay;
        if(b.cued>0&&Time.time>=b.burstAt){
            if(b.operator1==null||b.operator1!=r.driver||!b.operator1.Live||r.shells<=0){b.cued=0;}
            else{
                b.cued--;r.shells--;b.burstAt=NextBeat(b.burstAt,.138f);
                Vector3 p=DriverPoint(r);
                Vector3 dir=r.driver==player&&b.driverKit==0?VehicleAim(r,p):b.primaryDir;
                // Four distinct cells in the Blender model. Pair left / right
                // on the inner row, then the outer row. Keep the HUD's aim point.
                int port=b.port++&3;
                Vector3 source=PodOrigin(r,port);
                Vector3 point=Physics.Raycast(p,dir,out var hit,360,Scenery|Versus(r.team))?
                    hit.point:p+dir*126;
                Vector3 offset=point-source;
                LaunchRound(b.operator1,r,source,Vector3.Dot(dir,offset)>2?offset.normalized:dir,PodType,null);
            }
        }
        if(b.salvo>0&&Time.time>=b.nextSide){
            if(b.operator2==null||b.operator2!=r.passenger||!b.operator2.Live||b.auxiliary<=0){b.salvo=0;}
            else{
                b.salvo--;b.auxiliary--;b.nextSide=NextBeat(b.nextSide,r.Heavy?.156f:.349f);
                Vector3 p=r.gunner.position,dir=r.passenger==player?VehicleAim(r,p):b.secondDir;
                LaunchRound(b.operator2,r,p,dir,r.Heavy?LobType:DeckType,null);
            }
        }
    }
    static Vector3 PodOrigin(Rig r,int port)=>r.go.transform.TransformPoint(
        V(((port&1)==0?-1:1)*(1.84f+(port>>1)*.55f),.875f,1.39f));
    const float GuidedPower=205,TeleLifetime=6.35f*1.5f,PodDamageScale=.85f;
    void LaunchRound(Unit who,Rig r,Vector3 p,Vector3 dir,int kind,Rig target){
        bool local=who==player;
        var prop=NewRoundLook(kind,p,dir,out var ribbon,out var body);
        var o=new Bolt{from=who,cause=LaunchOrigin(who,r,kind),kind=kind,pos=p,orb=prop,ribbon=ribbon,body=body,color=TintOf(who.team),
            r=3.31f,amount=62,force=4.18f,end=Time.time+4.4f,vehicleTarget=target};
        switch(kind){
            case CursorType:
                cursorFired++;o.amount=GuidedPower;o.r=4.77f;o.force=5.96f;o.v=dir*72;o.end=Time.time+6.83f;
                o.cursor=r.bay.cursor=new CursorLink{host=r,active=true,end=o.end,point=CursorSpot(r,p,dir)};
                break;
            case TrackedType:
                trackedFired++;o.amount=GuidedPower;o.r=4.77f;o.force=5.96f;o.v=dir*72;o.end=Time.time+6.83f;break;
            case TeleType:
                screenFired++;o.amount=GuidedPower;o.r=4.66f;o.force=5.7f;o.v=dir*54;o.end=Time.time+TeleLifetime;
                remote=new LinkCamera{host=r,heading=Heading(dir),look=-Asin(Clamp(dir.y,-1,1))*Rad2Deg,end=o.end,pos=p};
                o.link=remote;noticeEnd=0;break;
            case LobType:
                burstFired++;o.amount=58;o.r=8.0f;o.v=dir*47+Up(4.87f);break;
            case DeckType:
                mortarFired++;o.amount=107;o.force=5.8f;o.r=9.1f;o.v=dir*39+Up(11.6f);o.end=Time.time+6;break;
            default:
                podFired++;o.v=dir*PodSpeed;o.amount=59*PodDamageScale;o.r=8.6f;break;
        }
        o.amount*=kind==PodType?r.mainScale:kind==TrackedType||kind==CursorType?r.altScale:r.auxScale;
        if(!local){o.amount*=.58f;botShots++;}
        bolts.Add(o);
        GunSmoke(r,p+dir*.48f,dir,true);
        FlashAt(p+dir*.97f,3.98f*MuzzleDim,o.color);
        At(kind==CursorType&&fx.ContainsKey("towLaunch")?"towLaunch":kind==DeckType&&fx.ContainsKey("mortarFire")?"mortarFire":
            kind==CursorType||kind==TrackedType||kind==TeleType?"rocketLaunch":kind==PodType?"podLaunch":"tubeShot",
            p,local?.798f:.438f);
        if(local){blow=1.07f;Jolt(p,.064f);}
    }
    void FlyRound(ref Bolt o,float dt){
        if(o.kind==CursorType){
            var mark=o.cursor;
            if(mark!=null&&mark.active&&mark.host==Seat&&mark.host.driver==o.from&&
               mark.host.bay.cursor==mark&&!mark.host.blocked){
                var delta=mark.point-o.pos;
                if(delta.sqrMagnitude>.01f)o.v=Vector3.RotateTowards(o.v,delta.normalized*72,dt*5.54f,0);
            }
        }else if(o.kind==TrackedType){
            var v=o.vehicleTarget;
            if(v!=null&&!v.blocked&&v.team!=o.from.team&&v.hp>0){
                var dir=(v.pos+Up(v.height*.52f)-o.pos).normalized;
                o.v=Vector3.RotateTowards(o.v,dir*72,dt*4.8f,0);
            }else o.vehicleTarget=null;
        }else if(o.kind==TeleType){
            if(o.link!=null&&remote==o.link&&InLink)o.v=remote.axis*54;
        }
    }
    void LinkInput(){
        if(!InLink)return;
        if(!exam){
            remote.heading+=PointerDX*sensitivity*1.36f;
            remote.look=Clamp(remote.look-PointerDY*sensitivity*1.36f,-84,84);
        }
        if(Click(1)||Key(KeyCode.V)){remote=null;inputBrake=Time.time+.2f;}
    }
    void RoundContact(Bolt o,Collider c){
        if(o.kind==CursorType&&o.cursor!=null){
            if(c&&vOrNull(c)!=null)cursorHits++;
            o.cursor.active=false;
            if(o.cursor.host.bay.cursor==o.cursor)o.cursor.host.bay.cursor=null;
        }
        if(o.kind==TrackedType&&c&&vOrNull(c)==o.vehicleTarget&&o.vehicleTarget!=null)trackedHits++;
        if(o.kind==TeleType){
            if(c)screenHits++;
            if(o.link==remote){remote=null;inputBrake=Time.time+.26f;zoom=0;}
        }
        if(o.kind==WingDropType)dropsLanded++;
        bool local=o.from==player;
        bool excavate=local||Time.time>=nextBotHeavy;
        if(excavate&&!local)nextBotHeavy=Time.time+.68f;
        var direct=c?vOrNull(c):null;
        bool guided=o.kind==TeleType||o.kind==TrackedType||o.kind==CursorType;
        if(direct!=null&&direct.Air&&guided&&!direct.Parked&&!direct.blocked&&direct.team!=o.from.team){
            // Arcade balance: these are normalized health floors on a direct hit,
            // not a change to steering, splash or contact detection.
            float power=TraversalRules67.FlightDamage(o.kind==CursorType,direct.Wing,o.amount,direct.max);
            Dent(direct,o.from,power,o.pos,true,o.cause,true);
            Wave(o.from,o.pos,o.r,o.amount,o.force,excavate,o.color,vehicle:direct,cause:o.cause);
        }else Wave(o.from,o.pos,o.r,o.amount,o.force,excavate,o.color,cause:o.cause);
    }
}
