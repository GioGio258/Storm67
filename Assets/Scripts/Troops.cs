using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    static readonly string[] roles={"突击","医疗","工程","侦察"};
    static readonly string[] bodies={"Lancer","Medic","Builder","Oracle"};
    static readonly string[] calls={"Viktor[bot]","Erik[bot]","Lukas[bot]","Marek[bot]","Niklas[bot]","Sofia[bot]","Jonas[bot]","Anders[bot]","Matteo[bot]","Luca[bot]","Hugo[bot]","Emil[bot]","Kasper[bot]","Tomas[bot]","Pavel[bot]","Oskar[bot]","Felix[bot]","Milan[bot]","Dario[bot]","Ivan[bot]","Piotr[bot]","Jakub[bot]","Mikkel[bot]","Soren[bot]","Rafael[bot]","Diego[bot]","Alvaro[bot]","Stefan[bot]","Anton[bot]","Bruno[bot]","Otto[bot]","Henrik[bot]","Klaus[bot]","Dieter[bot]","Jurgen[bot]","Lars[bot]","Nils[bot]","Axel[bot]","Rolf[bot]","Uwe[bot]","Claude[bot]","Luc[bot]","Pierre[bot]","Henri[bot]","Jules[bot]","Andre[bot]","Marcel[bot]","Rene[bot]","Marco[bot]","Paolo[bot]","Enzo[bot]","Gino[bot]","Dante[bot]","Rocco[bot]","Nico[bot]","Sven[bot]","Karel[bot]","Vaclav[bot]","Zdenek[bot]","Tadeusz[bot]","Radek[bot]","Bastian[bot]","Finn[bot]","Leif[bot]"};
    class Unit {
        public readonly Refuge rest=new Refuge();
        public readonly FootRoute route=new FootRoute();
        public int id,team,role,squad,model=-1,goal=-1,seat,kit,chain;
        public int lives,kills,deaths,revives,score,caps,assists,rideKills;
        public float hp,speed,vy,yaw,pitch,invulnerable,lastHurt=-100,healing,stagger,grounded,wetWait,lastStep,recoverAfter;
        public float downUntil,respawnAt,fireAt,recharge,gadgetAt,orbAt,spotted,focusUntil,aimAt,thinkAt,planAt,clock,stuck,detour,loadAt,charge;
        public Transform mainGear,backupGear,poseGear,bodyFeed;
        public bool bodyFeedMotion,reloadWasEmpty,queuedBoltReload;
        public Vector3 bodyFeedHome;
        public int shellCount,shellSeated,shotKey;
        public float lastShot,aimBloom,runReady,bufferUntil;
        public float visualBoltAt,visualBoltSpan,boltReadyAt;
        public FrontProgress67 frontProgress;
        public float sectorSteerUntil;
        public float nextDodge,brake,helpTime,sideStep,phase,panic,jolt,progressAt,low,slideUntil,boost,zoom,animAt,airSince;
        public bool down,swimming,glide,duck,prone,sprinting,bracing;
        public string call;
        public GameObject go,wing;
        public LegBlend67 legBlend;
        public float legFloor,legFloorAim,legCycle,legProbe;
        public Vector3 legDir,legNormal,legNormalAim,legSlideDir;
        public Transform footL,footR,stimGear;
        public float stimPoseUntil,weldPoseUntil;
        public Transform rig,head,armL,armR,handL,handR,thighL,thighR,shinL,shinR;
        public Vector3 v,anchor,previous,path,avoid,lastPos,home,dash,touchdown;
        public float exitTime,reportAt,outTime,evacUntil,slideAgain;
        public Vector3 slideHeading;
        public float breath=1;
        public bool surfaceGasp;
        public SwimStroke67 swimBeat;
        public bool Submerged=>swimming&&Eye.y<WaterY-.06f;
        public bool hasExit;
        public Unit target,lastEnemy,helper,assisting;
        public CharacterController cc;
        public MeshFilter headSource;
        public Rig ride,standby;
        public Vector3 rendezvous;
        public CableRun cable;
        public float cableAfter,cableQueueAt,cableRetry,cableStall,cableWalkAt,reboardAt;
        public byte cableChoice;
        public Vector3 cableProgress;
        public Cable lastCable;
        public int shoreAt;
        public float shoreWait;
        public int[] rounds=new int[2],reserve=new int[2];
        public int primary,tosses,tools,fourStock,showItem=-1;
        public float fourAt,toolAt,stimEnd,bloom,settleAt,nextGear;
        public bool chamber;
        public bool Live=>hp>0&&!down;
        public bool Rescue=>down&&Time.time>=recoverAfter&&!swimming&&!glide;
        public Vector3 Pos=>ride!=null?ride.pos:go.transform.position;
        public Vector3 Eye=>Pos+Up(ride!=null?ride.height*.71f:swimming?1.289f:Lerp(1.653f,duck?1.106f:.641f,low));
        public Vector3 Aim=>ride!=null?ride.pos+Up(ride.height*.619f):go.transform.position+Up(down?.464f:swimming?1.187f:prone?.396f:duck?.853f:1.074f);
        public bool Driver=>ride!=null&&seat==0;
        public int Spell=>ItemFor(role,primary,kit);
        public int Remaining{get=>kit<2?rounds[kit]:tools;set{if(kit<2)rounds[kit]=value;else tools=value;}}
    }
    readonly List<Unit> actors=new List<Unit>();
    readonly Dictionary<Collider,Unit> people=new Dictionary<Collider,Unit>();
    Unit player;
    bool aiming,third,toggleDuck;
    float zoom,moveBob,hurt,hurtAngle,blow,hitMarker,killMarker,landTime;
    Vector3 impactOrigin,viewDrift;
    int botFrames;
    void ModelFor(Unit u){
        if(u.model==u.role&&u.rig)return;
        if(u.rig){u.rig.gameObject.SetActive(false);Destroy(u.rig.gameObject);}
        u.model=u.role;u.showItem=-1;
        var t=u.rig=Make(bodies[u.role],default,0,u.go.transform,Coat(u.team)).transform;
        u.head=t.Find("head");u.headSource=u.head.GetComponent<MeshFilter>();u.armL=t.Find("armL");u.armR=t.Find("armR");
        u.handL=t.Find("foreL");u.handR=t.Find("foreR");u.thighL=t.Find("legL");u.thighR=t.Find("legR");u.shinL=t.Find("shinL");u.shinR=t.Find("shinR");
        u.handL.SetParent(u.armL,true);u.handR.SetParent(u.armR,true);
        u.mainGear=WeaponDisplay(u.primary,t,Coat(u.team),personal:u==player);
        u.backupGear=WeaponDisplay(4,t,Coat(u.team),personal:u==player);
        u.backupGear.gameObject.SetActive(false);
        if(!vr){
            u.footL=FootJoint67(bodies[u.role],u.shinL,Coat(u.team));
            u.footR=FootJoint67(bodies[u.role],u.shinR,Coat(u.team));
        }
        u.shinL.SetParent(u.thighL,true);u.shinR.SetParent(u.thighR,true);
    }
    void BuildRoster(){
        for(int t=0;t<2;t++)for(int j=0;j<teamSize;j++){
            bool local=t==side&&j==0;
            if(walking&&!local)continue;
            var u=new Unit{team=t,id=actors.Count,squad=j/4,role=local?selected:(j+j/4+t)%4,call=local?"你":calls[t*32+j],phase=Random.value*6};
            if(local)player=u;
            var go=u.go=Node(u.call,HQ(t),null,t==0?Human:EastHuman);
            var col=u.cc=go.AddComponent<CharacterController>();col.radius=.325f;col.height=1.872f;col.center=Up(.953f);
            col.slopeLimit=50;col.stepOffset=.391f;col.skinWidth=.032f;col.minMoveDistance=.0001f;
            u.primary=local?picks[u.role]:u.role;ModelFor(u);actors.Add(u);people[col]=u;go.SetActive(false);
        }
    }
    void Spawn(Unit u,Vector3 p,bool reissue=true){
        if(u==player){ClearFootSprint();ResetReport();confirmed.Clear();}
        if(u.ride!=null)Leave(u,true);
        u.go.SetActive(true);u.cc.enabled=false;
        StopCable(u);ForgetCableApproach(u);u.cableAfter=u.cableRetry=u.reboardAt=0;u.lastCable=null;
        if(reissue)Issue(u);
        ModelFor(u);
        u.hp=100;u.down=false;u.lives++;u.speed=u.vy=0;u.v=u.dash=Vector3.zero;
        u.ride=u.standby=null;u.seat=0;u.target=null;u.lastEnemy=null;u.helper=null;u.assisting=null;u.helpTime=0;u.goal=-1;
        u.duck=u.prone=u.glide=u.swimming=u.sprinting=u.surfaceGasp=false;u.breath=1;u.swimBeat.Clear();
        u.rest.destination=null;u.rest.next=0;
        u.route.obstacle=-1;u.route.retry=0;u.route.held=u.route.goal=-1;u.route.stop=u.route.at=-1;
        u.hasExit=false;u.exitTime=u.sectorSteerUntil=0;u.touchdown=default;u.frontProgress=default;
        u.visualBoltAt=u.visualBoltSpan=u.boltReadyAt=0;u.reloadWasEmpty=u.queuedBoltReload=false;
        u.slideAgain=0;u.slideHeading=default;u.stimPoseUntil=u.weldPoseUntil=0;
        u.legBlend.Reset();u.legFloor=u.legFloorAim=u.legProbe=0;u.legDir=default;
        u.legNormal=u.legNormalAim=Vector3.up;u.legCycle=u.id*.316f%1;u.legSlideDir=u.go.transform.forward;
        u.lastHurt=-100;u.recoverAfter=0;u.loadAt=u.recharge=u.charge=u.low=u.zoom=u.stuck=u.panic=u.stagger=u.jolt=0;
        u.evacUntil=u.outTime=u.reportAt=u.slideUntil=u.respawnAt=u.spotted=u.detour=u.boost=u.thinkAt=u.planAt=u.brake=u.progressAt=0;
        u.gadgetAt=u.orbAt=Time.time+(u==player?.12f:Random.Range(2f,9f));
        u.chain=0;
        u.invulnerable=Time.time+2.724f;u.fireAt=Time.time+.193f;u.grounded=Time.time;
        u.home=u.previous=u.lastPos=p;u.go.transform.position=p;
        u.yaw=90*Sign(u.team);u.pitch=0;u.go.transform.rotation=Y(u.yaw);
        u.cc.height=1.872f;u.cc.center=Up(.953f);u.cc.enabled=true;
        u.rig.gameObject.SetActive(u!=player||third);
        if(u.wing)u.wing.SetActive(false);
        Pose(u,0);UpdateActorCell(u);
    }
    void Teleport(Unit u,Vector3 p){
        if(u==player)jumpSlide.Clear();
        u.legProbe=u.legFloor=u.legFloorAim=0;u.legNormal=u.legNormalAim=Vector3.up;u.legBlend.Reset();
        bool enabled=u.cc.enabled;
        u.cc.enabled=false;u.go.transform.position=p;
        u.cc.enabled=enabled;u.vy=0;u.speed=0;u.v=Vector3.zero;u.lastPos=p;UpdateActorCell(u);
    }
    void Pose(Unit u,float dt,bool lowerOnly=false){
        if(!u.go.activeSelf||!u.rig||!lowerOnly&&!u.rig.gameObject.activeSelf)return;
        if(u.stimGear&&(!KitUser(u)||Time.time>=u.stimPoseUntil))u.stimGear.gameObject.SetActive(false);
        if(u.down){
            u.mainGear.gameObject.SetActive(false);u.backupGear.gameObject.SetActive(false);
            u.rig.localRotation=Quaternion.Euler(0,0,81);
            u.rig.localPosition=V(.65f,.14f,0);u.thighL.localRotation=Quaternion.Euler(-47,0,4);u.shinL.localRotation=Quaternion.Euler(78,0,0);
            if(u.footL){u.footL.localRotation=u.footR.localRotation=Quaternion.identity;}
            u.armL.localRotation=Quaternion.Euler(-43,0,-12);u.armR.localRotation=Quaternion.Euler(-112,0,67);return;
        }
        if(u.footL){u.footL.localRotation=u.footR.localRotation=Quaternion.identity;}
        if(u.cable!=null){SuspendedPose(u);return;}
        float pace=Clamp01(u.speed/3.3f),run=Clamp01((u.speed-3)/5),low=u.low;
        bool firing=Time.time<u.fireAt+.252f||u.target!=null;
        float dir=Vector3.Dot(u.v,u.go.transform.forward)<-1?-1:1;
        u.phase+=dt*(4.4f+Min(u.speed,9)*1.24f)*dir;
        bool sharedGait=!vr&&!u.prone&&!u.glide&&!u.swimming&&u.ride==null;
        if(sharedGait)run=LegMotion67.Run(u.legBlend.Speed);
        float guide=sharedGait?-Cos(u.legCycle*PI*2)*u.legBlend.Travel*(1-u.legBlend.Air)*(1-u.legBlend.Slide):Sin(u.phase)*pace;
        float second=sharedGait?Sin(u.legCycle*PI*2)*u.legBlend.Travel:Cos(u.phase)*pace;
        float limb=guide*(24+run*23),knee=(32+run*31);
        float shift=Abs(second)*.046f+.008f*Sin(Time.time*3.23f+u.id);
        bool prone=u.prone&&!u.swimming;
        u.rig.localPosition=prone?V(0,.195f,-.864f):Up(shift-low*.399f);
        u.rig.localRotation=Quaternion.Euler(prone?79:u.Submerged?54:u.swimming?17:run*6+low*8,-guide*4,0);
        u.head.localRotation=Quaternion.Euler(prone?-66:u.pitch*.61f,guide*4,0);
        u.thighL.localRotation=Quaternion.Euler(u.glide?-21:limb-10*run-low*64,0,-6*low);
        u.thighR.localRotation=Quaternion.Euler(u.glide?-31:-limb-10*run-low*64,0,6*low);
        u.shinL.localRotation=Quaternion.Euler(u.glide?41:Max(0,second)*knee+low*79,0,0);
        u.shinR.localRotation=Quaternion.Euler(u.glide?31:Max(0,-second)*knee+low*79,0,0);
        if(sharedGait&&u.footL)LandLegs67(u);
        if(lowerOnly)return;
        if(!vr&&Time.time<u.stimPoseUntil&&KitUser(u)){PoseWorldStim(u);return;}
        u.armL.localRotation=Quaternion.Euler(u.glide?-133:u.swimming?-96+second*77:firing?-47+u.pitch*.46f:5-limb,0,u.glide?-29:firing?9:-6);
        u.armR.localRotation=Quaternion.Euler(u.glide?-133:u.swimming?-96-second*77:firing?-83+u.pitch:-1+limb,0,u.glide?29:firing?-7:6);
        u.handL.localRotation=Quaternion.Euler(firing?-48:-12-run*44,0,0);
        u.handR.localRotation=Quaternion.Euler(firing?-9:-15-run*43,0,0);
        bool armed=!u.glide&&(!u.swimming||u==player&&WaterKit(u.kit));
        bool backup=u.Spell==4;
        var kit=Presented(u);
        if(u.mainGear.gameObject.activeSelf!=(armed&&!backup))u.mainGear.gameObject.SetActive(armed&&!backup);
        if(u.backupGear.gameObject.activeSelf!=(armed&&backup))u.backupGear.gameObject.SetActive(armed&&backup);
        if(armed){
            float mid=firing?1:0;
            float act=Time.time<u.fireAt?.026f:0;
            float cycle=u.recharge>0?Sin(Clamp01((u.recharge-Time.time)/ReloadPeriod(u,u.Spell))*PI):0;
            kit.localPosition=V(.107f+guide*.017f,1.204f+.164f*mid+.011f*second-.063f*cycle,.304f+.018f*mid-act);
            kit.localRotation=Quaternion.Euler(prone?-72+u.pitch:firing?u.pitch-act*114:18+7*second-29*cycle,
                firing?-3:-36+4*guide,-4-33*cycle);
            if(u==player)PoseBodyItem(kit);
            Grip(kit,u.armL,u.handL,u.armR,u.handR,Compact(u.Spell));
            BodyReload(u,kit,cycle);
        }
        if(u.wing)u.wing.SetActive(u.glide);
    }
    void Canopy(Unit u){
        if(!u.wing){
            var b=new Batch();
            for(int j=-12;j<=12;j++){
                float h=4.96f-j*j*.009f;
                b.B(j*.261f,h,0,.276f,.192f,2.117f-Abs(j)*.066f,j%5==0?ivory:j%3==0?dark:TintOf(u.team));
            }
            for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
                var p=V(i*2.88f,3.825f,j*.604f);var a=V(i*.267f,1.396f,0);
                b.Box((p+a)*.5f,V(.018f,(p-a).magnitude,.018f),C(ivory),Quaternion.FromToRotation(Vector3.up,p-a));
            }
            u.wing=b.Place("滑翔翼",default,true,u.go.transform);
        }
        if(u==player)ClearFootSprint();
        u.wing.SetActive(true);u.glide=true;
    }
    int floorCorrections,normalLandingVoices,swimVoices;
    void ResolveFloor(Unit u,Vector3 before){
        // The ocean floor is continuous under the islands. Never accept it as footing on land.
        var p=u.Pos;
        if(!Land(p)||p.y>=Soil(p.x,p.z)-.224f)return;
        floorCorrections++;
        if(!Land(before)&&before.y<WaterY+.341f&&Flat(p-before).sqrMagnitude<1){
            Teleport(u,before);u.swimming=true;return;
        }
        Vector3 coast=AtGround(p.x,p.z);
        if(!SafeSpot(coast,out var fixedPos,.36f,false))fixedPos=Landing(coast,u.team,.63f,7.681f,false);
        Teleport(u,fixedPos);u.swimming=false;
    }
    bool SwimAt(Vector3 p)=>arena==0&&Soil(p.x,p.z)<WaterY-.23f&&p.y<WaterY-.06f;
    void MoveMan(Unit u,Vector3 wish,float velocity,bool jump,float dt){
        Vector3 p=u.Pos;
        bool water=SwimAt(p),verticalStroke=false;
        if(!water||!u.swimming)u.swimBeat.Clear();
        bool onGround=!water&&(u.cc.isGrounded||u.vy<=0&&TraceGround(p,out var hit,.19f,.088f)&&hit.normal.y>.65f);
        if(onGround){
            if(u.glide){u.glide=false;u.hasExit=false;u.exitTime=0;if(u.wing)u.wing.SetActive(false);}
            u.grounded=Time.time;u.airSince=Time.time;
            if(u.vy< -9&&u==player){
                landTime=Time.time+.282f;Jolt(p,.086f);
                if(LegMotion67.PlayLandingVoice(Time.time<u.slideUntil,jumpSlide.Pending,vr)){
                    Sound("land",.47f);
                    if(exam)normalLandingVoices++;
                }
            }
        }
        if(!water&&u.vy< -13&&!u.glide&&!TraceGround(p,out _,0,5)&&p.y>4.7f)Canopy(u);
        if(water&&!u.swimming){
            if(Time.time>=u.wetWait){Splash(p,Clamp(-u.vy+3,4,19));u.wetWait=Time.time+.62f;}
            u.glide=false;u.prone=u.duck=u.sprinting=false;u.dash=default;u.slideUntil=0;
            if(u.wing)u.wing.SetActive(false);
            if(u==player){
                ClearFootSprint();aiming=false;toggleDuck=false;quickSlot=-1;knifeSince=-1;
                examineEnd=throwEnd=0;
                if(!WaterKit(u.kit))SelectKit(u,1);
            }
        }
        u.swimming=water;
        bool sliding=u==player&&!vr&&Time.time<u.slideUntil;
        float slope=0;
        if(sliding){
            if(jump||u.prone||u.glide||water||!SlideGround(u,out var ground)){
                StopFootSlide(u,true);sliding=false;
            }else slope=Vector3.Dot(ground.normal,u.slideHeading);
        }
        float desiredHeight=water||u.glide?1.872f:u.prone?.837f:u.duck?1.267f:1.872f;
        if(Abs(desiredHeight-u.cc.height)>.01f){
            if(desiredHeight<u.cc.height||!Physics.CheckCapsule(p+Up(.421f),p+Up(desiredHeight-.339f),.307f,Scenery|AllRigs)){
                u.cc.height=desiredHeight;u.cc.center=Up(desiredHeight*.5f+.017f);
            }else {u.prone=u.cc.height<1;u.duck=!u.prone;}
        }
        u.low=MoveTowards(u.low,u.cc.height<1.6f?1:0,dt*7.7f);
        Vector3 dir=Flat(wish);if(dir.sqrMagnitude>1)dir.Normalize();
        if(water){
            bool local=u==player;
            u.breath=TraversalRules67.Breath(u.breath,u.Submerged,dt);
            if(u.breath<=0)u.surfaceGasp=true;
            if(!u.Submerged&&u.breath>.46f)u.surfaceGasp=false;
            bool dive=local&&!jump&&!u.surfaceGasp&&(testDown||Held(KeyCode.LeftControl)||vr&&Held(KeyCode.C));
            verticalStroke=dive||local&&jump;
            // This is movement inside the map, not a real water simulation.
            float target=TraversalRules67.SwimTarget(WaterY,dive?Soil(p.x,p.z):0,dive);
            u.vy=Clamp((target-p.y)*8,dive?-3.17f:-6.8f,4.1f);
            velocity=u.Submerged?3.45f:4.621f;
            if(!dive&&p.y>=WaterY-1.47f&&dir.sqrMagnitude>.036f&&(jump||!local)&&Time.time>=u.boost){
                if(ClimbOut(u,p,dir.normalized))return;
            }
        }else if(u.glide){
            u.breath=1;u.surfaceGasp=false;
            bool diving=u==player&&(Held(KeyCode.Space)||testJump);
            velocity=diving?7.3f:11;u.vy=MoveTowards(u.vy,diving?-13.9f:-4.3f,dt*43);
        }
        else{
            u.breath=1;u.surfaceGasp=false;
            u.vy=(onGround&&u.vy<0?-2.8f:u.vy)-dt*19.2f;
            if(jump&&Time.time-u.grounded<.143f&&Time.time>=u.boost){
                u.vy=7.21f;u.boost=Time.time+.397f;u.grounded=-10;u.prone=u.duck=false;
                if(u==player){
                    jumpSlide.TakeOff(!vr&&footSprint.On&&u.sprinting&&u.speed>=SprintSlide67.MinimumSpeed);
                    toggleDuck=false;Sound("hop",.42f);
                }
            }
        }
        if(u.prone)velocity*=.306f;else if(u.duck)velocity*=.612f;
        if(Time.time<u.stimEnd&&!water&&!u.glide)velocity*=1.33f;
        if(Time.time<u.stagger)velocity*=.77f;
        if(u.prone&&!water&&Time.time>=u.slideUntil)u.dash=Vector3.zero;
        u.v=sliding?u.slideHeading*SprintSlide67.Speed(SprintSlide67.Duration+Time.time-u.slideUntil,slope):
            Vector3.MoveTowards(u.v,dir*velocity,dt*(u.glide?18:water?22:onGround?43:16));
        u.dash=Vector3.MoveTowards(u.dash,Vector3.zero,dt*45);
        var move=(u.v+u.dash+Up(u.vy))*dt;
        // Leaving the field starts the same timed warning as driving past its perimeter.
        float fall=u.vy;
        var flags=u.cc.Move(move);
        int previousCorrections=floorCorrections;ResolveFloor(u,p);
        if(!water&&u==player&&UnembedImportedPawn(u,p))floorCorrections++;
        if(sliding&&SprintSlide67.HitWall((flags&CollisionFlags.Sides)!=0,
            Vector3.Dot(Flat(u.Pos-p),u.slideHeading),u.v.magnitude*dt))StopFootSlide(u,true);
        if((flags&CollisionFlags.Above)!=0&&u.vy>0)u.vy=0;
        u.speed=Vector3.Magnitude(Flat(u.Pos-p))/Max(.0001f,dt);
        if(!vr)LegContact67(u,!water&&!u.glide&&u.vy<=0&&((flags&CollisionFlags.Below)!=0||onGround),
            floorCorrections==previousCorrections?Flat(u.Pos-p):Vector3.zero,fall,dt);
        if(water&&u.swimming&&floorCorrections==previousCorrections){
            bool deep=u.Submerged;
            if(u.swimBeat.Step(dt,u.speed*dt,verticalStroke?Abs(u.Pos.y-p.y):0,deep,u.id,out int take,out bool strong)){
                string cue=SwimStroke67.Cue(deep,strong,take);
                if(u==player&&!third)Sound(cue,deep?(strong?.33f:.23f):(strong?.38f:.27f));
                else if((Focus-p).sqrMagnitude<21*21)At(cue,deep?p+Up(1):V(p.x,WaterY,p.z),strong?.27f:.17f);
                if(!deep)Ripple(p,strong?2.1f:1.31f);
                if(exam)swimVoices++;
            }
        }else if(!water&&!sliding&&u.speed>2.65f&&Time.time>u.lastStep&&onGround){
            u.lastStep=Time.time+Clamp(1.684f/u.speed,.229f,.465f);
            string step=OnDeck(p.x,p.z,out _)?"footboard":arena==0&&!RoadAt(p.x,p.z)?"grit":"step";
            if(u==player)Sound(step,.254f);
            else if((Focus-p).sqrMagnitude<17*17)At(step,p,.21f);
        }
        if(u.Pos.y<(arena==0&&!Land(u.Pos)?WaterY-12:-6.03f))Teleport(u,Landing(HQ(u.team),u.team));
    }
    const int MouseBack=3; // First side button; Windows frequently labels it button 4.
    SprintLatch67 footSprint;
    JumpSlide67 jumpSlide;
    float testMountWheel;
    bool testMountThree;
    bool testForward,testBackMouse,testShift,testCrouch,testCrouchHold;
    static bool SlideGround(Unit u,out RaycastHit hit){
        hit=default;
        return u.vy<=.04f&&TraceGround(u.Pos,out hit,.24f,.16f)&&hit.normal.y>=.57f;
    }
    static void StopFootSlide(Unit u,bool stopVelocity){
        if(u==null||u.slideHeading==Vector3.zero)return;
        if(stopVelocity&&Time.time<u.slideUntil)u.v=Vector3.zero;
        u.slideHeading=Vector3.zero;u.slideUntil=0;
    }
    void ClearFootSprint(){
        footSprint.Clear();jumpSlide.Clear();
        if(player!=null&&!vr){StopFootSlide(player,true);player.sprinting=false;}
    }
    Vector3 testMove;
    Vector2 testMouse;
    bool testRun,testJump,testFire,testAim,testBrake,testDown;
    float testTurn,testGas;
    bool InputReady=>exam||Time.unscaledTime-lastChange>.163f;
    bool Firing=>!vr&&exam?testFire:InputReady&&HeldClick(0);
    float HelpFraction;
    Unit aiding;
    Rig nearby;
    void HumanControl(float dt){
        if(!active)return;
        var a=player;
        if(a.ride!=null||a.cable!=null||a.swimming||a.glide||InKitView){ClearFootSprint();ResetPads();}
        if(InKitView){PlayKit(a,dt);return;}
        UnitSpecial(a,Held(KeyCode.X),dt);
        if(InLink){
            if(InputReady&&Key(KeyCode.E)){Leave(a);return;}
            if(InputReady&&Key(KeyCode.F)){SwitchSeat();return;}
            if(InputReady&&Key(KeyCode.F1)){SwitchSeat(0);return;}
            if(InputReady&&Key(KeyCode.F3)){SwitchSeat(2);return;}
            if(InputReady&&Key(KeyCode.Alpha1)){ChooseMount(0);return;}
            if(!walking&&Key(KeyCode.Q))MarkContact();
            LinkInput();aiming=false;return;
        }
        bool wantScope=!vr&&exam?testAim:InputReady&&HeldClick(1);
        bool aimNow=wantScope&&Time.time>a.slideUntil&&(a.cable==null||!vr&&a.cable.line.crossing)&&
            (Seat!=null?Mounted(Seat,a.seat)!=MountMode.Transport:HasLens(a.Spell)&&a.recharge<=0&&throwEnd<=Time.time&&!a.glide&&!a.swimming);
        // Use this frame's request, not the partially animated zoom or last frame's stance.
        float factor=vr?(aiming&&Seat==null?1/Pow(LensPower(a.Spell),.816f):1):
            PresentationTuning67.AimTurn(aimNow,Seat==null?LensPower(a.Spell):1);
        float rate=sensitivity*2.116f*factor;
        bool scripted=!vr&&exam&&testMouse!=Vector2.zero;
        bool turnReady=InputReady&&(vr&&!VrShift||!vr&&(!exam||scripted));
        float dx=turnReady?(scripted?testMouse.x:PointerDX)*rate:0;
        float dy=turnReady?(scripted?testMouse.y:PointerDY)*rate:0;
        if(VrFoot)PicoFacing();
        else if(Seat!=null&&Seat.Wing)FlightInput(Seat,vr?wantScope:aimNow,dx,dy,!vr);
        else if((vr||!exam||scripted)&&InputReady){yaw+=dx;pitch=Clamp(pitch-dy,-84,84);}
        if(Key(KeyCode.V)&&Seat==null)third=!third;
        if(!walking&&Key(KeyCode.Q)&&!MarkContact())CallOrder();
        if(a.cable!=null){
            aiming=!vr&&aimNow&&a.cable.line.crossing;
            StepCable(a,dt,InputReady&&Key(KeyCode.E),InputReady&&Key(KeyCode.Space));
            if(a.cable!=null&&a.cable.line.crossing){
                int pick=ReadFootWeapon(a.kit);
                if(pick>=0){SelectKit(a,pick);aiming=!vr&&wantScope&&HasLens(a.Spell);}
                if(Key(KeyCode.R))Recharge(a);
                if(VrPointing)PicoAim();
                if(!vr)FootGunTrigger(a);
                else if(Firing)CastPulse(a,LookDirection);
            }
            return;
        }
        aiming=aimNow;
        RecoverRecoil(dt);
        a.yaw=yaw;a.pitch=pitch;
        if(Seat!=null){
            if(Key(KeyCode.E)&&InputReady){Leave(a);return;}
            if(InputReady){
                if(Key(KeyCode.Alpha1))ChooseMount(0);
                else if(Key(KeyCode.Alpha2))ChooseMount(1);
                else if(Seat.Wing&&(Key(KeyCode.Alpha3)||!vr&&exam&&testMountThree))ChooseMount(2);
                else if(Key(KeyCode.F1))SwitchSeat(0);
                else if(Key(KeyCode.F2))SwitchSeat(1);
                else if(Key(KeyCode.F3))SwitchSeat(2);
                else if(Key(KeyCode.F))SwitchSeat();
                else{
                    float wheel=!vr&&exam?testMountWheel:PointerScroll;
                    if(Abs(wheel)>.05f&&(Seat.Air||player.Driver))
                        ChooseMount(Seat.Wing?(vr?(Seat.bay.driverKit+(wheel<0?1:2))%3:
                            WingWheel67.Next(Seat.bay.driverKit,wheel)):1-(player.Driver?Seat.bay.driverKit:Seat.bay.secondKit));
                }
            }
            return;
        }
        nearbyCable=!a.glide&&!a.swimming?CableNear(a.Pos,out nearbyTop):null;
        if(nearbyCable!=null&&InputReady&&Key(KeyCode.E)){
            StartCable(a,nearbyCable,nearbyTop);return;
        }
        nearby=NearestRide(a);
        if(nearby!=null&&!a.Submerged&&InputReady&&Key(KeyCode.E)){Board(a,nearby);return;}
        if(!vr&&InputReady&&Key(KeyCode.E)&&TouchSiteDoor(a))return;
        if(a.swimming){a.prone=a.duck=toggleDuck=false;}
        else if(Key(KeyCode.Z)){a.prone=!a.prone;toggleDuck=false;}
        bool toggle=Key(KeyCode.C)||exam&&testCrouch;
        bool held=Held(KeyCode.LeftControl)||exam&&testCrouchHold;
        bool crouchPress=Key(KeyCode.LeftControl)||exam&&testCrouchHold;
        bool was=a.duck;
        bool jump=testJump||Key(KeyCode.Space)||a.swimming&&Held(KeyCode.Space);
        bool sliding=!vr&&Time.time<a.slideUntil;
        bool sprintRequested=vr?Held(KeyCode.LeftShift):footSprint.Update(exam?testForward:Held(KeyCode.W),
            InputReady&&(exam?testBackMouse||testShift:Click(MouseBack)||Key(KeyCode.LeftShift)||Key(KeyCode.RightShift)),
            !a.swimming&&!a.glide);
        bool crouchEdge=toggle||crouchPress;
        bool grounded=!vr&&(jumpSlide.Armed||!sliding&&!was&&crouchEdge&&a.sprinting)&&SlideGround(a,out _);
        bool airBlocked=!InputReady||!sprintRequested||a.down||a.prone||jump||a.glide||a.swimming||aiming||Firing||sliding||
            jumpSlide.Armed&&SwimAt(a.Pos);
        bool landed=jumpSlide.Armed&&a.vy<=0&&(a.cc.isGrounded||
            TraceGround(a.Pos,out _,.19f,.088f));
        bool airStart=jumpSlide.Step(airBlocked,landed,crouchEdge,out bool bufferCrouch)&&grounded;
        if(!a.swimming&&toggle&&!bufferCrouch&&!airStart){toggleDuck=!toggleDuck;a.prone=false;}
        if(a.prone||jump||a.swimming||a.glide){StopFootSlide(a,true);sliding=false;}
        a.duck=!a.swimming&&!a.prone&&(toggleDuck||held||sliding)&&!bufferCrouch;
        if(!vr&&!sliding&&(airStart&&Time.time>=a.slideAgain||!was&&a.duck&&
            SprintSlide67.CanStart(a.sprinting&&sprintRequested,a.speed,crouchEdge,grounded,
                jump||a.glide||a.swimming||aiming||Firing,Time.time,a.slideAgain))){
            a.slideHeading=Flat(a.v).normalized;
            if(a.slideHeading!=Vector3.zero){
                a.slideUntil=Time.time+SprintSlide67.Duration;a.slideAgain=Time.time+SprintSlide67.Recovery;
                a.duck=true;sliding=true;
            }
        }else if(vr&&!was&&a.duck&&a.speed>6.1f&&Time.time>=a.slideUntil+1.6f){
            a.dash=a.v.normalized*10.47f;a.slideUntil=Time.time+.472f;Sound("slide",.563f);
        }
        if(!sliding&&!vr)StopFootSlide(a,false);
        var dir=vr?Y(yaw)*XZ(tracking.walk.x,tracking.walk.y):exam?testMove:Y(yaw)*XZ((Held(KeyCode.D)?1:0)-(Held(KeyCode.A)?1:0),(Held(KeyCode.W)?1:0)-(Held(KeyCode.S)?1:0));
        a.sprinting=!a.swimming&&(testRun||sprintRequested)&&!aiming&&!Firing&&!a.prone&&!a.duck&&
            (vr||!a.glide&&dir.sqrMagnitude>.0001f);
        a.go.transform.rotation=Y(yaw);
        float pace=a.sprinting?8.41f:aiming?3.81f:5.683f;
        if(InfantryTuning67.Get(a.Spell,out var weapon)){
            if(a.sprinting&&dir.sqrMagnitude>0){a.runReady=Time.time+weapon.sprintDelay;if(a.Spell==1)pace*=.8f;}
            if(aiming)pace=5.683f*weapon.adsMove;
        }
        MoveMan(a,dir,pace,jump,dt);
        if(a.swimming)aiming=false;
        bool body=third&&!GlassView;
        if(a.rig.gameObject.activeSelf!=body)a.rig.gameObject.SetActive(body);
        Pose(a,dt);
        if(VrPointing)PicoAim();
        PersonalControls(a,dt);
    }
    Vector3 LookDirection=>VrPointing?VrLook:Quaternion.Euler(pitch,yaw,0)*Vector3.forward;
    void DownControl(){
        if(InputReady&&(Key(KeyCode.Space)||Key(KeyCode.Return)))player.downUntil=Time.time;
    }
    void ViewFrame(float dt){
        if(player==null||page==Page.Deploy||page==Page.Results)return;
        var a=player;
        if(page==Page.Down){FocusFrame(dt);return;}
        if(InKitView){
            HideFirstBody();
            var pKit=Vector3.zero;var qKit=Quaternion.identity;float zoomKit=fieldOfView;
            ViewToy(ref pKit,ref qKit,ref zoomKit);
            cam.transform.SetPositionAndRotation(pKit,qKit);
            cam.fieldOfView=Lerp(cam.fieldOfView,zoomKit,1-Exp(-19*dt));
            inside=Physics.Raycast(pKit,Vector3.up,6.51f,Scenery,QueryTriggerInteraction.Ignore);
            return;
        }
        shake=MoveTowards(shake,0,dt*1.873f);hurt=MoveTowards(hurt,0,dt*.875f);
        blow=MoveTowards(blow,0,dt*9.826f);
        float bump=shake*shakeScale;
        float aimSpan=Seat==null&&InfantryTuning67.Get(a.Spell,out var stats)?Max(.05f,stats.adsTime):.148f;
        zoom=MoveTowards(zoom,aiming?1:0,dt/aimSpan);
        // Two footfalls per cycle; a continuous phase keeps the camera,
        // equipment and footwear in time through starts, turns and landings.
        bool strideView=Seat==null&&a.Live&&!a.swimming&&!a.glide&&!a.prone&&a.cable==null&&!vr;
        if(strideView)moveBob=4*PI*a.legCycle-.58f;
        else moveBob+=dt*Min(10,a.speed)*1.84f;
        Vector3 p=a.Eye;
        float amount=Clamp01(a.speed/7.3f)*(1-zoom*.7f);
        if(strideView)amount*=1-Max(a.legBlend.Air,a.legBlend.Slide);
        float lift=Sin(moveBob)*.029f*amount;
        float lean=0;
        var rot=Quaternion.Euler(pitch,yaw,0);
        float fov=fieldOfView;
        bool outside=third;
        if(Seat!=null)VehicleCamera(Seat,ref p,ref rot,ref fov,ref outside,dt);
        else if(!a.Live){
            zoom=0;
            var at=a.Pos+Up(.68f);
            Vector3 offset=Y(yaw+29*Max(Time.time-a.lastHurt,0))*V(1.87f,2.44f,-3.671f);
            p=Chase(at,at+offset);rot=Quaternion.LookRotation(at-p);fov=62;
        }else{
            if(third&&!GlassView){
                Vector3 target=p+rot*V(.616f,.371f,-(aiming?1.932f:3.72f));
                p=Chase(p,target);rot=Quaternion.LookRotation(a.Eye+LookDirection*32-p);
            }else{
                p+=Y(yaw)*V(Cos(moveBob*.5f)*.023f*amount,lift-.136f*Clamp01((landTime-Time.time)*3.58f),0);
                lean=Sin(moveBob*.5f)*.913f*amount;
            }
            if(a.cable!=null){
                float phase=a.cable.cursor*PI;
                if(!third&&a.cable.line.crossing){
                    // Lean behind the grip, keeping the bar and hands in the upper frame.
                    float reach=SmoothStep(0,1,Min(a.cable.cursor,1-a.cable.cursor)*12f);
                    p=Chase(p,p+(-a.cable.facing*.402f+Up(.067f))*reach*(1-zoom));
                }
                lean+=Sin(phase*6)*1.76f*shakeScale*(1-.87f*zoom);
                fov+=Sin(phase)*5.55f;
            }
            if(Time.time<a.slideUntil){
                float arc=Sin(PI*Clamp01((a.slideUntil-Time.time)/(vr?.472f:SprintSlide67.Duration)));
                lean+=6*arc;
                if(!vr)p-=Up(.075f*arc);
            }
            fov=Lerp(fov+(a.sprinting?5.34f*amount:0),LensFov(fieldOfView,a.Spell),SmoothStep(0,1,zoom));
        }
        float rapid=Time.time*66;
        if(!VrCabin&&(Seat==null||!Seat.Wing))rot*=Quaternion.Euler(Sin(rapid)*bump*3.1f-blow*.583f*shakeScale,Cos(rapid*1.32f)*bump*2.7f,lean+bump*2.713f*Cos(rapid*.78f));
        if(vr)PicoCamera(ref p,ref rot,ref fov);
        cam.transform.SetPositionAndRotation(p,rot);
        cam.fieldOfView=VrNative?fov:Lerp(cam.fieldOfView,fov,1-Exp(-23*dt));
        inside=Physics.Raycast(p,Vector3.up,6.51f,Scenery);
        CabinMotion();PoseGloves(dt,amount);UpdateFirstBody(a,dt);
    }
    Vector3 Chase(Vector3 from,Vector3 to){
        var delta=to-from;
        if(delta.sqrMagnitude>1e-8f&&Physics.SphereCast(from,.227f,delta.normalized,out var wall,delta.magnitude,Scenery,QueryTriggerInteraction.Ignore))
            to=from+delta.normalized*Max(.022f,wall.distance-.071f);
        if(arena==0&&(player==null||!player.swimming||!player.Live))to.y=Max(to.y,WaterY+.29f);
        return to;
    }
}
