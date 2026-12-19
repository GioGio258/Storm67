using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    static readonly string[][] callsigns={
        new[]{"装甲车 M1151","主战坦克 M1A2","武装直升机 AH-64D","巡逻艇 Mark VI","攻击机 A-10C","小摩托 · 双人"},
        new[]{"装甲车 M1151","主战坦克 M1A2","武装直升机 AH-64D","攻击机 A-10C","小摩托 · 双人"}};
    static readonly string[][] modelsBySector={
        new[]{"Caravan","Bastion","Cyclone","Breakwater","Kestrel",BikeModel},
        new[]{"Caravan","Bastion","Cyclone","Kestrel",BikeModel}};
    static readonly float[][] endurance={new[]{305f,735f,417f,349f,320f,115f},new[]{305f,735f,417f,320f,115f}};
    static readonly float[][] velocityLimits={new[]{25.5f,15.2f,32f,27.2f,64f,31f},new[]{25.5f,15.2f,32f,64f,31f}};
    static int WingIndex=>arena==0?4:3;
    static int BikeIndex=>WingIndex+1;
    static bool IsBike(int type)=>type==BikeIndex;
    static bool IsWing(int type)=>type==WingIndex;
    static string[] vehicles=>callsigns[arena];
    static string[] chassis=>modelsBySector[arena];
    static float[] armor=>endurance[arena];
    static float[] throttle=>velocityLimits[arena];
    class Rig {
        public int id,type,team,route,shells;
        public SeatStores bay;
        public int maxShells=>Wing||Bike?0:Heavy?12:Boat?16:Air?20:14;
        public float mainScale=1,altScale=1,auxScale=1,reloadScale=1,coolScale=1;
        public float period=>(Heavy?2.36f:Air?1.49f:Boat?1.81f:1.93f)*reloadScale;
        public float deepUntil,wadeUntil,supply;
        public bool serviced;
        public bool reserved,blocked,automatic,deploymentOnly,mapOff,groundRoll;
        public int mapOrdinal=-1;
        public float hp,max,height,length,width,respawn,yaw,homeYaw,roll,bank,motor,sway,sensor,up,phase,shunt,aim,tilt;
        public float nextSmokeAt,nextDamageSmokeAt,freeLift,catapult;
        public float speed,yVel,shotAt,load,gas,wheel,trim,cooldown,heat,reverse,ram,lastHit=-20,repairAt,turnSpeed,unmanned;
        public Vector3 pos,v,pad,actual,forward,swept;
        public float crackle,probeAt;
        public GameObject go;
        public BoxCollider hull;
        public BoxCollider[] bodies;
        public Vector3 motionStart,shove;
        public Quaternion motionRotation;
        public float kick,impactAt;
        public AudioSource sound,driveSound;
        public float reloadNoise,nextBikeBump;
        public float spotted,crewReady;
        public int homeTeam;
        public Transform crown,lattice,tail,gunner;
        public float spinPhase,steerAngle,currentTilt,treadL,treadR,slip,fanSpeed;
        public Vector3[] hubs;
        public bool Wing=>IsWing(type);
        public bool Rotor=>type==2;
        public bool Bike=>IsBike(type);
        public int Seats=>Wing?1:Bike?2:3;
        public bool berthDeferred;
        public float searchBerthAt;
        public bool Parked=>(Wing||deploymentOnly)&&Empty&&unmanned==0;
        public Transform trackL,trackR;
        public List<Transform> spin=new List<Transform>();
        public Mesh source,worn;
        public MicroVolume[] cuts;
        public Unit[] crew=new Unit[3];
        public BikeVisual67[] bikeRiders;
        public Unit driver=>crew[0];
        public Unit passenger=>crew[1];
        public bool Land=>type<2||Bike;
        public bool Heavy=>type==1;
        public bool Air=>Rotor||Wing;
        public bool Boat=>type==3&&arena==0;
        public bool Empty=>crew[0]==null&&crew[1]==null&&crew[2]==null;
        public float Speed=>v.magnitude;
    }
    readonly List<Rig> fleet=new List<Rig>();
    readonly Dictionary<Collider,Rig> motors=new Dictionary<Collider,Rig>();
    readonly Batch collisionCells=new Batch();
    int vehicleLosses,panelChanges;
    bool cockpit;
    Rig NewRig(int type,int t,Vector3 pad,float degrees,bool bot=false,bool reserve=false,bool deploymentOnly=false){
        var go=Make(chassis[type],pad,degrees,null,Coat(t));
        var r=new Rig{type=type,team=t,homeTeam=t,id=fleet.Count,pad=pad,pos=pad,yaw=degrees,homeYaw=degrees,aim=degrees,automatic=bot,reserved=reserve,deploymentOnly=deploymentOnly,
            hp=armor[type]*rigFactor,max=armor[type]*rigFactor,go=go,phase=Random.value*6.28f};
        SetVehicleTable(r);
        r.length=r.Bike?2.38f:r.Wing?11.33f:r.Boat?8.13f:r.Rotor?8.23f:r.Heavy?6.21f:5.54f;
        r.width=r.Bike?1.02f:r.Wing?11.1f:r.Boat?3.09f:r.Rotor?5.31f:r.Heavy?3.79f:2.96f;
        r.height=r.Bike?1.13f:r.Wing?3.44f:r.Boat?2.72f:r.Rotor?3.21f:r.Heavy?2.55f:2.45f;
        go.layer=t==0?Vehicle:EastVehicle;
        FitHull(r);
        r.crown=go.transform.Find("crown");r.lattice=go.transform.Find("lattice");
        if(!r.Wing&&!r.Bike)r.lattice.SetParent(r.crown,true);
        r.gunner=FitGunner(go.transform,type);
        foreach(Transform c in go.transform)if(c.name.StartsWith("w")||c.name.StartsWith("rotor"))r.spin.Add(c);
        r.hubs=new Vector3[r.spin.Count];
        for(int i=0;i<r.spin.Count;i++)r.hubs[i]=r.spin[i].localPosition;
        if(r.Rotor)r.tail=go.transform.Find("tailFan");
        if(r.Heavy){r.trackL=go.transform.Find("treadL");r.trackR=go.transform.Find("treadR");}
        r.source=go.GetComponent<MeshFilter>().sharedMesh;
        ResetBays(r);fleet.Add(r);
        if(r.Parked)go.SetActive(false);
        return r;
    }
    void AssembleFleet(){
        RegisterMotorbike();
        for(int t=0;t<2;t++){
            InitPads(t);
            for(int kind=0;kind<2;kind++){
                var reserve=RearPad(t,kind,false,out float yaw);
                NewRig(kind,t,reserve,yaw,reserve:true,deploymentOnly:true);
                for(int n=0;n<2;n++){
                    var p=RearPad(t,3+kind*2+n,false,out yaw);
                    NewRig(kind,t,p,yaw,bot:true).mapOrdinal=n;
                }
            }
            // Only the player's aircraft occupies the pad. The AI sortie
            // enters the world with a pilot, including after a respawn.
            for(int k=0;k<2;k++){
                var p=k==0?rotorBase[t]:Naval?RotorBerth(t,true):RearPad(t,0,true,out _);
                NewRig(2,t,p,RotorCourse(p,t),bot:k==1,reserve:k==0,deploymentOnly:k==1);
                if(arena==0){
                    p=BoatDock(t,k==1);
                    NewRig(3,t,p,k==1?Heading(seaTrack[t][0]-Flat(p)):t==0?90:-90,k==1,k==0);
                }
                var start=WingSpawn(t,k==1);
                NewRig(WingIndex,t,start,Naval?fleetDecks[t].yaw:Heading(Flat(SiteAt(Middle(t))-start)),k==1,k==0);
            }
            for(int n=0;n<4;n++){
                var p=RearPad(t,8+n,false,out float angle,null,true);
                NewRig(BikeIndex,t,p,angle,bot:true).mapOrdinal=n;
            }
        }
        AdjustMapFleet();
    }
    void AdjustMapFleet(){
        foreach(var r in fleet){
            if(r.mapOrdinal<0)continue;
            bool disabled=r.mapOrdinal>=MapFleetRules67.MapStock(arena==1&&Assault,r.homeTeam,teamSize,r.Bike?2:r.type);
            if(disabled==r.mapOff)continue;
            r.mapOff=r.blocked=disabled;
            r.go.SetActive(!disabled);
        }
    }
    Rig Available(int type,int t){
        // A parked reserve may have been nudged by a departing AI driver.
        // That incidental velocity must not disable the deployment button.
        foreach(var v in fleet)if(v.reserved&&v.team==t&&v.type==type&&v.Empty&&!v.blocked){
            if(v.Parked||v.Speed<3||!v.Wing&&Distance(v.pos,v.pad)<BaseRadius)return v;
        }
        return null;
    }
    bool StageReserve(Rig v){
        if(!Assault||!v.reserved)return true;
        bool moved=v.Land&&frontsReady&&!GroundZone(v.homeTeam,v.pos);
        if(moved&&!CanRestoreInFront(v))return false;
        if(!moved&&(stage==0||!v.Parked))return true;
        if(Physics.CheckBox(v.pad+Up(1.35f),V(v.width*.49f,.671f,v.length*.5f),Y(v.homeYaw),AllRigs|AllMen))return false;
        v.pos=v.pad;v.yaw=v.homeYaw;
        v.go.transform.SetPositionAndRotation(v.pos,Y(v.yaw));Physics.SyncTransforms();
        return true;
    }
    bool RideLocked(Rig r)=>lockVehicle&&player!=null&&player.ride==r;
    int FreeSeat(Rig r,Unit a){
        if(r==null||r.blocked||a==null||a!=player&&RideLocked(r))return -1;
        if(a.team!=r.team&&(!r.Empty||r.reserved))return -1;
        for(int k=0;k<r.Seats;k++)if(r.crew[k]==null)return k;
        return -1;
    }
    Rig NearestRide(Unit a){
        Rig pick=null;float best=1e5f;
        foreach(var r in fleet){
            if(r.Parked||r.Speed>12||FreeSeat(r,a)<0)continue;
            float d=Distance(r.pos,a.Pos);
            float dy=Abs(r.pos.y-a.Pos.y);
            if(d>r.length*.5f+2.081f||dy>(r.Boat?5.6f:3.64f))continue;
            if(d<best){best=d;pick=r;}
        }
        return pick;
    }
    bool Board(Unit a,Rig r){
        if(a==null||!a.Live||a.cable!=null||a.ride!=null||a.Submerged)return false;
        int n=FreeSeat(r,a);
        if(n<0)return false;
        if(r.team!=a.team){
            RestorePanels(r);r.team=a.team;
            r.go.layer=a.team==0?Vehicle:EastVehicle;r.spotted=0;Paint(r.go,chassis[r.type],Coat(r.team));
            r.source=r.go.GetComponent<MeshFilter>().sharedMesh;
        }
        if(r.Parked){
            if(r.Wing)LaunchWing(r,a);
            else r.go.SetActive(true);
        }
        if(n==0&&r.Empty)At(EngineID(r)+"Start",r.pos,.52f);
        a.standby=null;a.ride=r;a.seat=n;r.crew[n]=a;
        a.go.SetActive(false);a.glide=a.swimming=a.surfaceGasp=false;a.speed=0;a.breath=1;
        a.target=null;a.thinkAt=0;a.planAt=0;
        if(a==player){
            examineEnd=throwEnd=knifeEnd=0;knifeSince=-1;quickSlot=-1;
            received.Clear();reportedHull=null;
            ClearFootSprint();remote=null;yaw=r.yaw;pitch=r.Wing?4:r.Rotor?13:5.7f;aiming=false;zoom=0;cockpit=false;
            if(n==0)r.bay.driverKit=0;if(n==1)r.bay.secondKit=0;
            HideGloves();inputBrake=Time.time+.186f;
            Sound("board",.71f);Notify(vehicles[r.type]+"  /  "+SeatTitle(r,n),2.37f);
        }
        UpdateActorCell(a);
        return true;
    }
    float inputBrake;
    void SwitchSeat(int requested=-1){
        var r=Seat;if(r==null||r.blocked)return;
        if(r.Seats==1){if(requested!=0)Advice("单座固定翼");return;}
        int next=requested<0?(player.seat+1)%r.Seats:requested;
        if(next==player.seat||next>=r.Seats||next<0)return;
        var swap=r.crew[next];int prev=player.seat;
        Disengage(r,player);Disengage(r,swap);
        r.crew[prev]=swap;if(swap!=null)swap.seat=prev;
        r.crew[next]=player;player.seat=next;inputBrake=Time.time+.203f;
        if(next==0&&r.Air){yaw=r.yaw;pitch=8;}
        Notify((next+1)+"  /  "+SeatTitle(r,next)+(Mounted(r,next)==MountMode.Transport?"":"    "+MountLabel(r,Mounted(r,next))));
        Sound("board",.52f);
    }
    bool Leave(Unit a,bool force=false){
        var r=a.ride;if(r==null)return false;
        Vector3 point=r.pos;
        bool air=r.Air&&point.y>Height(point)+4;
        if(air)point+=Y(r.yaw)*(r.Wing?V(0,4.32f,-2):V(3.591f,.42f,0));
        else if(r.Boat)point+=Y(r.yaw)*V(2.44f,.414f,0);
        else{
            bool got=false;
            for(int j=0;j<20;j++){
                float angle=j==0?90:j==1?-90:j*137.5f;
                Vector3 p=r.pos+Y(r.yaw+angle)*XZ(0,r.length*.5f+1.24f+(j/8)*1.246f);
                if(SafeSpot(p,out var test)){point=test;got=true;break;}
            }
            if(!got&&!force){if(a==player)Notify("出口被挡住了，请换个位置");return false;}
        }
        Disengage(r,a);r.crew[a.seat]=null;
        if(a.seat==0){
            r.unmanned=Time.time;r.crewReady=Time.time+CrewDelay;
            for(int k=1;k<3;k++)if(r.crew[k]!=null){
                Disengage(r,r.crew[k]);r.crew[0]=r.crew[k];r.crew[0].seat=0;r.crew[k]=null;break;
            }
        }
        a.ride=null;a.seat=0;a.go.SetActive(true);a.rig.gameObject.SetActive(a!=player||third);
        Teleport(a,point);a.yaw=r.yaw;a.grounded=Time.time-1;
        if(air){Canopy(a);a.v=r.v*.349f;}
        if(a==player){if(vr)vrOffset=r.yaw-LevelAngle(tracking.gaze);SetGloves();Sound("board",.431f);nearby=null;zoom=0;}
        return true;
    }
    void RestorePanels(Rig r){
        if(r.worn){r.go.GetComponent<MeshFilter>().sharedMesh=r.source;Destroy(r.worn);r.worn=null;}
        r.cuts=null;
    }
    void StripPanel(Rig r,Vector3 where,float size){
        var parts=models[chassis[r.type]].joints[0].blocks;
        if(r.cuts==null)r.cuts=new MicroVolume[parts.Length];
        Vector3 at=r.go.transform.InverseTransformPoint(where);
        int cells=0;
        for(int i=0;i<parts.Length;i++){
            var b=parts[i];float rad=b.Paint(Coat(r.team)).a<.7f?1.37f*size:size;
            if(new Bounds(b.Pos,b.Size).SqrDistance(at)>rad*rad)continue;
            if(r.cuts[i]==null)r.cuts[i]=new MicroVolume(b.Pos,b.Size,.032f);
            cells+=r.cuts[i].Excise(at,rad);
        }
        if(cells==0)return;
        panelChanges++;collisionCells.Reset();
        for(int i=0;i<parts.Length;i++){
            var part=parts[i];var color=part.Paint(Coat(r.team));
            if(r.cuts[i]!=null)r.cuts[i].Merge(collisionCells,null,color,default);
            else collisionCells.Box(part.Pos,part.Size,color);
        }
        r.worn=collisionCells.Bake(r.worn);r.go.GetComponent<MeshFilter>().sharedMesh=r.worn;
    }
    void Dent(Rig r,Unit attacker,float amount,Vector3 at,bool heavy,Strike cause=default,bool directBalance=false){
        if(r.blocked||amount<=0||attacker!=null&&attacker.team==r.team)return;
        if(!directBalance&&attacker!=player&&r.driver==player)amount*=challenge==0?.62f:.881f;
        if(r==Seat)RecordLoss(attacker,cause,r.hp,Max(0,r.hp-amount),r);
        r.hp=Max(0,r.hp-amount);r.lastHit=Time.time;
        if(attacker==player){
            PulseFeedback(attacker,RoundToInt(amount),r.hp<=0);
            contact=vehicles[r.type]+"  "+CeilToInt(r.hp*100/r.max)+"%";contactUntil=Time.time+.718f;
        }
        if(r==Seat){impactOrigin=attacker!=null?attacker.Pos:at;hurt=Max(hurt,.264f);Jolt(r.pos,.18f);}
        if((Focus-at).sqrMagnitude<91*91){
            Burst(at,C(0xFFBD43),heavy?34:11,6.45f,.02f,.114f);
            if(Time.time>=r.repairAt&&(heavy||attacker==player&&r.hp<r.max*.97f)){
                StripPanel(r,at,heavy?.638f:.239f);r.repairAt=Time.time+.514f;
            }
        }
        if(r.hp>0)return;
        confirmed.Push(Confirmations67.Kind(attacker!=null&&attacker==player,true,true,false,false));
        r.blocked=true;r.respawn=Time.time+(r.Air?27:r.Heavy?24:17);r.go.SetActive(false);vehicleLosses++;
        for(int j=2;j>=0;j--){
            var u=r.crew[j];if(u==null)continue;
            Leave(u,true);u.invulnerable=0;Hurt(u,attacker,234,at,true,cause,true);
        }
        if(attacker==player)Merit(196,"瓦解 "+vehicles[r.type]);
        else if(attacker!=null)attacker.score+=187;
        BreakChassis(r,at);
        Burst(r.pos+Up(1),C(0xFF7135),166,9.98f,.062f,.307f);
        HotColumn(r.pos+Up(.67f),3.18f,18);
        Cloud(r.pos+Up(.912f),4.97f,16);FlashAt(r.pos+Up(1.7f),8.65f,0xFFAD36);
        for(int i=0;i<17;i++)Chip(r.pos+Up(1.34f),C(i%2==0?dark:TintOf(r.team)),Random.insideUnitSphere*8+Up(6),Random.Range(.21f,.498f));
        RingFX(r.pos+Up(.536f),amber,6,1,.697f);At("break",r.pos,1);
        Jolt(r.pos,.54f);
    }
    void RestoreRig(Rig r){
        if(!CanRestoreInFront(r)){r.respawn=Time.time+1.2f;return;}
        if(Physics.CheckBox(r.pad+Up(1.35f),V(r.width*.49f,.671f,r.length*.5f),Y(r.homeYaw),AllRigs|AllMen)){
            r.respawn=Time.time+1;return;
        }
        if(r.team!=r.homeTeam){
            r.team=r.homeTeam;r.go.layer=r.team==0?Vehicle:EastVehicle;
            RestorePanels(r);Paint(r.go,chassis[r.type],Coat(r.team));
            r.source=r.go.GetComponent<MeshFilter>().sharedMesh;
        }
        r.crewReady=Time.time+CrewDelay;ResetBays(r);r.spotted=0;r.shotAt=r.load=r.deepUntil=r.wadeUntil=r.supply=0;
        r.blocked=false;r.hp=r.max;r.pos=r.pad;r.yaw=r.homeYaw;
        r.nextDamageSmokeAt=r.nextBikeBump=0;
        r.reloadNoise=r.catapult=r.freeLift=r.speed=r.yVel=r.bank=r.roll=r.heat=r.cooldown=r.motor=r.shunt=r.reverse=r.unmanned=0;r.v=Vector3.zero;r.slip=r.steerAngle=r.currentTilt=r.turnSpeed=0;r.route=0;
        r.groundRoll=false;ResetImpact(r);
        r.go.transform.SetPositionAndRotation(r.pos,Y(r.yaw));r.go.SetActive(!r.Parked);RestorePanels(r);
        r.motionRotation=Y(r.yaw);r.motionStart=r.pos;
    }
    readonly RaycastHit[] probes=new RaycastHit[40];
    bool Obstacle(Rig r,Vector3 direction,float dist,out RaycastHit hit,bool crushRoadside=false){
        float low=r.Boat?.25f:r.Air?.53f:.671f;
        Vector3 half=V(r.width*.444f,r.Air?.95f:r.Boat?.621f:.634f,r.length*.428f);
        Vector3 p=r.pos+Up(low+half.y);
        Quaternion q=Quaternion.Euler(r.bank,r.yaw,r.roll);
        int n=Physics.BoxCastNonAlloc(p,half,direction,probes,q,dist,Scenery,QueryTriggerInteraction.Ignore);
        float near=1e7f;hit=default;
        for(int i=0;i<n;i++){
            var h=probes[i];if(h.distance>=near)continue;
            if(crushRoadside&&(bridgeRails.ContainsKey(h.collider)||
                scenery.TryGetValue(h.collider,out var candidate)&&BuildingGeometry67.IsCrushableRoadside(candidate.id)))continue;
            if(r.Land){
                int layer=h.collider.gameObject.layer;
                if(h.normal.y>(r.Heavy?.556f:.603f))continue;
                if(layer==15&&GradeClear(r,direction,dist+r.length*.46f))continue;
                if(h.distance==0&&h.point==default&&(layer==RoadLayer||layer==0)){
                    // A cast starting inside a mesh returns a synthetic zero-distance
                    // normal. Require contact in the direction of motion to block it.
                    if(!FrontBlocked(r,h.collider,direction,dist))continue;
                }
            }
            if(h.distance==0&&h.point==default){
                Vector3 c=h.collider is MeshCollider?h.collider.bounds.ClosestPoint(p):h.collider.ClosestPoint(p);
                if(c!=p&&Vector3.Dot(direction,c-p)<.22f)continue;
            }
            hit=h;near=h.distance;
        }
        if(crushRoadside)for(int i=0;i<n;i++){
            var h=probes[i];
            if(bridgeRails.TryGetValue(h.collider,out var rail)){
                // A zero-distance overlap behind the hull must not tear down
                // a bay while the driver is steering away from the edge.
                if(BuildingGeometry67.CrushableContact(h.distance,near,Vector3.Dot(Flat(rail.p-p),direction)))
                    DropRail(rail,p,true);
            }else if(scenery.TryGetValue(h.collider,out var prop)&&BuildingGeometry67.IsCrushableRoadside(prop.id)){
                if(!BuildingGeometry67.CrushableContact(h.distance,near,Vector3.Dot(Flat(h.collider.bounds.center-p),direction)))continue;
                Chop(prop,Max(1,prop.hp+1));crushedProps++;
            }
        }
        return near<1e6f;
    }
    void DriveFrame(float dt){
        foreach(var r in fleet){
            if(r.mapOff)continue;
            if(r.blocked){
                if(Time.time>=r.respawn)RestoreRig(r);
                continue;
            }
            if(r.Parked)continue;
            r.motionStart=r.pos;r.motionRotation=r.go.transform.rotation;
            var who=r.driver;
            float gas=0,turn=0,rise=0;bool brake=false,fast=false;
            if(who!=null){
                if(who==player){
                    gas=vr?tracking.walk.y:exam?testGas:(Held(KeyCode.W)?1:0)-(Held(KeyCode.S)?1:0);
                    turn=vr?tracking.walk.x:exam?testTurn:(Held(KeyCode.D)?1:0)-(Held(KeyCode.A)?1:0);
                    rise=(testJump||Held(KeyCode.Space)?1:0)-(testDown||Held(KeyCode.LeftControl)||Held(KeyCode.C)?1:0);
                    brake=!r.Air&&(testBrake||Held(KeyCode.Space));fast=testRun||Held(KeyCode.LeftShift);
                }else DriveAI(r,ref gas,ref turn,ref rise,ref brake);
                r.gas=gas;r.wheel=turn;
            }else{
                brake=true;
                if(r.Empty&&r.unmanned>0&&Time.time-r.unmanned>38&&Distance(Focus,r.pos)>26&&Distance(r.pad,r.pos)>16){
                    r.blocked=true;r.go.SetActive(false);r.respawn=Time.time+.2f;continue;
                }
                if(r.Air&&r.pos.y>Height(r.pos)+.46f)rise=r.Empty?-.73f:0;
            }
            if(r.blocked)continue;
            if(who!=null||r.Air||r.Boat||Abs(r.speed)>.087f||r.yVel!=0||elapsed<1)VehicleStep(r,gas,turn,rise,brake,fast,dt);
            if(!r.blocked)CarryImpact(r,dt);
        }
        ResolveFleet(dt);
        foreach(var r in fleet){
            if(r.blocked)continue;
            if(r.Parked){RigDamagePlume(r);continue;}
            GarageTick(r,dt);RigDamagePlume(r);Vent(r,dt);
            if(r.Bike)UpdateBikeRiders(r);
            if(r.driver!=null)VehiclePulse(r,r.driver,dt);
            if(r.gunner&&ArmedSecond(r)){
                var op=r.passenger;
                Vector3 look=op==player?LookDirection:op!=null&&op.target!=null?op.target.Aim-r.gunner.position:r.go.transform.forward;
                if(look.sqrMagnitude>.001f)r.gunner.rotation=Quaternion.RotateTowards(r.gunner.rotation,Quaternion.LookRotation(look),dt*338);
            }
            for(int j=0;j<3;j++){
                var a=r.crew[j];if(a==null)continue;
                a.speed=r.Speed;
                if(j!=1||!ArmedSecond(r))continue;
                if(a!=player)PartnerFrame(r,a,dt);
                else if(!InLink&&Firing&&Time.time>=inputBrake)SecondAction(r,a,VehicleAim(r,r.gunner.position));
            }
            SalvoFrame(r);
        }
        Physics.SyncTransforms();
    }
    void VehicleStep(Rig r,float gas,float steer,float rise,bool brake,bool turbo,float dt){
        if(r.Wing){WingStep(r,gas,steer,rise,turbo,dt);return;}
        r.freeLift=Max(0,r.freeLift-dt);
        Vector3 old=r.pos;
        float cap=throttle[r.type]*(turbo?1.291f:1);
        float grip=r.Land?1-wetness*.233f:1;
        float dir=gas<0?-.52f:1;
        float target=brake?0:Abs(gas)*cap*dir;
        float previous=r.speed;
        float accel=brake?(r.Heavy?17:25):r.Bike?18:r.Heavy?8.86f:r.Air?15.42f:r.Boat?14.23f:14.86f;
        if(gas==0&&!brake)accel*=.546f;
        if(r.speed*gas<0)accel*=1.684f;
        r.speed=MoveTowards(r.speed,target,accel*grip*dt);
        float degrees=r.Bike?103:r.Heavy?66:r.Boat?73:r.Air?77:91;
        float rolling=Clamp01(Abs(r.speed)/6);
        float turnSpeed=steer*degrees*(r.Air||r.Heavy?1:.292f+.708f*rolling)*(brake?1.167f:1)*((r.speed<-.32f||Abs(r.speed)<=.32f&&gas<0)&&!r.Air?-1:1);
        if(r.Land&&!r.Heavy)turnSpeed*=Lerp(1.19f,.742f,Clamp01(Abs(r.speed)/26));
        if(r.Air&&r.driver==player&&player!=null){
            PilotTurn(r,steer,dt);
            steer=Clamp(r.turnSpeed/94,-1,1);
        }else{
            r.turnSpeed=MoveTowards(r.turnSpeed,turnSpeed,dt*(r.Air?146:r.Boat?173:r.Heavy?242:352)*grip);
            r.yaw+=r.turnSpeed*dt;
            if(r==Seat&&active&&!aiming&&!Firing){
                if(player.Driver||cockpit)yaw+=r.turnSpeed*dt;
                if(Click(2))yaw=r.yaw;
            }
        }
        Vector3 heading=r.forward=Y(r.yaw)*Vector3.forward;
        if(r.Air){
            if(player!=null&&r.driver==player&&Abs(rise)<.01f&&!aiming&&Abs(gas)>.06f){
                // Small down angles are useful for seeing the ground. Beyond this
                // neutral band the pilot can climb or descend toward the reticle.
                float elevation=Abs(pitch)-13.5f;
                if(elevation>0){
                    float slope=Sin(Min(elevation*1.21f,79)*Deg2Rad)*Mathf.Sign(pitch)*gas;
                    float clear=Min(r.pos.y-Height(r.pos),arena==0?r.pos.y-WaterY:100);
                    rise=-Clamp(slope*1.62f,-1,1)*(slope<0?1:InverseLerp(3.9f,10.4f,clear));
                }
            }
            r.yVel=MoveTowards(r.yVel,rise*12,dt*22);
            if(r.pos.y<Height(r.pos)+3.6f&&r.driver!=null&&gas>0)r.yVel=Max(4.58f,r.yVel);
        }
        if(r.Boat)r.yVel=0;
        var across=XZ(heading.z,-heading.x);
        float drift=r.Air?.149f:r.Boat?.236f:r.Heavy?.024f: .061f+wetness*.064f;
        float slide=-r.turnSpeed*Deg2Rad*r.speed*drift;
        r.slip=Lerp(r.slip,slide,1-Exp(-(r.Air?2.6f:r.Boat?4.7f:8.1f)*dt));
        var travel=heading*r.speed+across*r.slip+(r.Air?Up(r.yVel):default);
        var step=travel*dt;
        float distance=step.magnitude;
        bool push=gas!=0&&!brake;
        bool crush=BuildingGeometry67.CanCrushRoadside(r.Land,push,distance);
        // Normalize explicitly even at creeping speeds; Unity zeros a tiny
        // Vector3.normalized and would otherwise lose the contact altogether.
        Vector3 motion=distance>0?step/distance:(gas<0?-heading:heading);
        RaycastHit obstruction=default;
        bool blocked=(crush||step.sqrMagnitude>.000002f)&&Obstacle(r,motion,distance+.047f,out obstruction,crush);
        if(crush){
            Vector3 bodyRight=XZ(motion.z,-motion.x);
            CrushSweep(r,motion,bodyRight,blocked?Min(distance,obstruction.distance):distance,
                blocked?r.length*.428f+obstruction.distance:float.PositiveInfinity);
        }
        if(blocked){
            float magnitude=travel.magnitude;
            Vector3 point=obstruction.point==default?r.pos+motion*r.length*.5f:obstruction.point;
            if(r.Bike&&r.driver!=null&&Time.time>=r.nextBikeBump){
                int layer=obstruction.collider.gameObject.layer;
                bool structure=layer!=15&&obstruction.normal.y<.56f&&
                    (!scenery.TryGetValue(obstruction.collider,out var small)||!BuildingGeometry67.IsCrushableRoadside(small.id));
                float force=CabinRules67.BikeImpact(magnitude,-Vector3.Dot(motion,obstruction.normal),structure);
                if(force>0){
                    r.nextBikeBump=Time.time+.58f;
                    Dent(r,null,force,point,false,new Strike(null,"碰撞"),true);
                    if(r.blocked)return;
                }
            }
            if(magnitude>3.1f&&Time.time>r.ram){
                r.ram=Time.time+.381f;
                if(r==Seat){Jolt(point,.21f);Sound("land",.46f);}
            }
            r.shunt=Time.time+.446f;
            if(r.Rotor)r.freeLift=.45f;
            if(!r.Air&&r.driver!=null&&r.driver!=player)r.reverse=Time.time+.787f;
            var blockedMove=step;
            step=motion*Min(distance,Max(0,obstruction.distance-.086f));
            // A diagonal strike against a facade must not cancel lift. Test the
            // remaining axis separately so a real ceiling still blocks take-off.
            if(r.Rotor&&blockedMove.y>.00001f&&!Obstacle(r,Vector3.up,blockedMove.y+.012f,out _)){
                step=Up(blockedMove.y);r.speed*=.167f;r.slip*=.32f;
            }else if(r.Rotor&&blockedMove.y<=0&&Flat(blockedMove).sqrMagnitude>.000001f&&
                !Obstacle(r,Flat(blockedMove).normalized,Flat(blockedMove).magnitude+.012f,out _)){
                step=Flat(blockedMove);r.yVel=0;
            }else{r.speed*=.167f;r.yVel*=.136f;}
        }
        r.pos+=step;
        if(r.Boat){
            if(!Sailable(r.pos+heading*(r.speed>=0?3.56f:-3.47f))||!Sailable(r.pos)){r.pos=old;r.speed=0;r.reverse=Time.time+.631f;}
            r.pos.y=WaterY+.088f*Sin(Time.time*2.83f+r.phase)+rolling*(.119f+.032f*Sin(Time.time*7.31f));
            r.bank=Lerp(r.bank,-(2.84f+Max(0,gas-r.speed/28)*3.2f)*rolling+1.23f*Sin(r.phase+Time.time*3.217f),dt*4);
            r.roll=Lerp(r.roll,-steer*9.254f*rolling,dt*5);
            if(r.speed>4&&Time.time>=r.sensor){
                r.sensor=Time.time+.092f;var end=r.pos-heading*3.83f;Ripple(end,4.64f);
                for(int s=-1;s<=1;s+=2)for(int j=0;j<6;j++){
                    var side=Y(90*s)*heading;Speck(end+side*.849f,Up(Random.Range(1.61f,3.913f))+side*3.71f-heading*1.448f,C(skyLite),Random.Range(.046f,.159f),.61f);
                }
            }
        }else if(r.Air){
            if(arena==0)r.pos.y=Max(r.pos.y,WaterY+.151f);
            // A short upward step can still see the pad below at high frame rates.
            // Snap only into contact, never pull an ascending aircraft back down.
            if(TraceGround(r.pos,out var deck,.397f,.28f)&&deck.normal.y>.462f&&r.pos.y<=deck.point.y+.099f){
                r.pos.y=deck.point.y+.099f;r.yVel=Max(r.yVel,0);
            }
            if(r.pos.y<WaterY+.32f&&Wet(r.pos)){Splash(r.pos,14);Dent(r,null,r.hp+1,r.pos,true,new Strike(null,"落水"));return;}
            r.bank=Lerp(r.bank,gas*9-r.yVel*.275f,dt*3.4f);
            r.roll=Lerp(r.roll,-steer*16.176f,dt*3.9f);
        }else if(!ShoreStep(r,old,dt)){
            GroundAttitude(r,heading,across,previous,rolling,dt);
            LandContact(r,old,dt);
        }
        r.v=(r.pos-old)/Max(.001f,dt);
        r.go.transform.SetPositionAndRotation(r.pos,Quaternion.Euler(r.bank,r.yaw,r.roll));
        ChassisMotion(r,dt);
        if(r.Land&&r.driver!=null&&Abs(r.speed)>6&&Time.time>=r.trim){
            r.trim=Time.time+.146f;
            WakeDust(r,heading,across);
            if(Time.time>=r.wadeUntil&&Distance(r.pos,Focus)<64)Cloud(r.pos-heading*r.length*.5f*Mathf.Sign(r.speed),.56f,1);
        }
    }
    void VehiclePulse(Rig r,Unit who,float dt){
        bool local=who==player;
        Vector3 p=local&&ScanView(r)?BellyPoint(r):DriverPoint(r);
        Vector3 dir=Y(r.yaw)*Vector3.forward;
        if(!local&&who.target!=null&&!who.target.Live)who.target=null;
        if(local)dir=VehicleAim(r,p);
        else if(who.target!=null)dir=(who.target.Aim-p).normalized;
        float heading=Heading(dir);
        r.aim=MoveTowardsAngle(r.aim,heading,dt*(local?336:124));
        float angle=-Asin(Clamp(dir.y,-1,1))*Rad2Deg;
        r.tilt=MoveTowardsAngle(r.tilt,angle,dt*164);
        if(r.Bike)return;
        if(!r.Wing){r.crown.rotation=Y(r.aim);r.lattice.rotation=Quaternion.Euler(r.tilt,r.aim,0);}
        bool firing=local?Firing&&Time.time>=inputBrake&&(r.Wing||Abs(DeltaAngle(r.aim,heading))<27):
            who.target!=null&&Time.time>=who.aimAt&&Abs(DeltaAngle(r.aim,heading))<14&&ClearSight(p,who.target.Aim);
        if(r.Wing&&!local&&Vector3.Dot(dir,r.go.transform.forward)<.975f)firing=false;
        DriverAction(r,who,p,dir,firing);
    }
    void VehicleCamera(Rig r,ref Vector3 p,ref Quaternion rot,ref float fov,ref bool outside,float dt){
        if(InLink){
            p=remote.pos+remote.axis*.37f;
            rot=Quaternion.Euler(remote.look,remote.heading,0);fov=62;outside=true;return;
        }
        if(Key(KeyCode.V)){
            cockpit=!cockpit;
            rot=Quaternion.Euler(pitch,yaw,0);
        }
        if(r.Wing){WingViewFrame(r,ref p,ref rot,ref fov,ref outside);return;}
        if(MountZoom){
            outside=false;p=player.Driver?DriverPoint(r):r.gunner.position;
            rot=Quaternion.Euler(pitch,yaw,0);
            fov=Lerp(62,r.Air?35:38,zoom);
            return;
        }
        outside=!cockpit;
        var center=r.pos+Up(r.Bike?1.53f:r.Air?1.77f:r.Heavy?2.696f:r.Boat?1.83f:2.486f);
        var forward=Y(r.yaw)*Vector3.forward;
        if(cockpit){
            if(!vr){
                var mount=CabinRules67.Mount(CabinType(r),player.seat);
                var t=r.go.transform;
                var eye=t.TransformPoint(V(mount.x,mount.y,mount.z));
                var basePoint=t.TransformPoint(V(mount.x,mount.y,0));
                p=Chase(basePoint,eye);
                rot*=Quaternion.Euler(Clamp(r.bank,-20,20)*(r.Air?.27f:.13f),0,Clamp(r.roll,-25,25)*(r.Bike?.62f:r.Air?.40f:.19f));
                fov=Lerp(mount.fov,48,zoom);return;
            }
            p=center+forward*(r.Air?1.943f:r.Heavy?.541f:r.Boat?.882f:.693f)+Up(r.Air?.273f:.109f);
            if(!r.Air)p=Chase(center,p);
            fov=Lerp(79,48,zoom);return;
        }
        float dist=r.Bike?5.7f:r.Rotor?16.8f:r.Heavy?10.4f:r.Boat?11.25f:8.532f;
        float lift=r.Rotor?4.55f:2.5f;
        if(r.Air)lift+=InverseLerp(6,-32,pitch)*(r.Rotor?3.66f:1.71f);
        var end=center+rot*V(0,lift*(1-(r.Air?.12f:.59f)*zoom),-dist*(1-.22f*zoom));
        p=Chase(center,end);
        if((p-center).sqrMagnitude<2.77f)p=center+Up(1.194f);
        rot=Quaternion.LookRotation(center+LookDirection*(r.Air?65:46)-p);
        rot*=Quaternion.Euler(-r.currentTilt*.132f,0,r.roll*(r.Air?.116f:.228f)*shakeScale);
        fov=Lerp(66+Min(10,r.Speed*.322f),43,zoom);
    }
}
