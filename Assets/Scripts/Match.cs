using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    sealed class Site {
        public int id,owner;
        public float balance,alert;
        public int[] bodies=new int[2];
        public string name;
        public Vector3 pos;
        public GameObject flag,glow,post;
        public Transform spin;
        public int lastColor=-9;
        public bool closed,layered;
        public int upperSamples;
        public float radius,walkExtent,tolerance=FloorTolerance;
        public bool natural;
        public bool AttackerSecured=>DesktopRules67.AttackerSecured(closed,owner,balance,bodies[1]);
        public bool Contested=>bodies[0]>0&&bodies[1]>0;
        public bool Hot=>Contested||Time.time<alert;
        public bool Secure(int team)=>!closed&&owner==team&&!Hot&&Abs(balance)>.72f;
    }
    Site[] sites;
    readonly int[] controlled=new int[2];
    readonly float[] tickets=new float[2];
    float initialTickets,remaining,elapsed,duration,scorePulse,phaseTime,stageDelay;
    float meritEnd;
    int meritStreak,totalCaptures,losses,held,revivalCount,stage,winner=-1;
    int deployId=-1,deployCar=-1;
    string earned="",endReason="";
    int playerCaptures;
    const int skyLite=0x9DEFFF;
    void SetupSites(){
        BuildSiteMarkers(layout,sites,mode,false);
        ConfigureSites();
    }
    void BuildSiteMarkers(LayoutInfo data,Site[] target,Battle game,bool preview){
        for(int i=0;i<data.points.Length;i++){
            var rec=data.points[i];
            var p=AtGround(rec.x,rec.z);
            bool drain=arena==1&&rec.alt< -3;
            var a=target[i]=new Site{id=i,name=rec.name,pos=p,radius=14.75f,owner=-1};
            for(int n=0;n<rec.outline.Length;n+=2)a.walkExtent=Max(a.walkExtent,
                Abs(rec.outline[n]-p.x),Abs(rec.outline[n+1]-p.z));
            ClassifySite(a,drain);
            if(StripVenues&&(rec.id=="2B"||rec.id=="D"))a.layered=true;
            a.natural=a.layered;
            SetLevelRule(a,!preview&&Applied?ZoneChange(profile.rules,i,game):null);
            var b=new Batch();TraceArea(b,a,rec.outline);
            a.glow=b.Place("区域 "+rec.id,p,false);
            var post=p;
            if(RoadAt(p.x,p.z))post+=drain?XZ(-1.77f,2.16f):XZ(0,3.8f);
            // D uses the cross-shaped hall in conquest. Keep both long
            // sight lines free and the actual capture area centred.
            if(arena==1&&game==Battle.Conquest&&rec.id=="D"&&Distance(post,XZ(108.4f,-19.92f))<5)
                post=XZ(108.4f,-19.92f)+Y(-10)*XZ(-2.12f,1.91f);
            if(arena==1&&game==Battle.Breach&&(rec.id=="3A"||rec.id=="3B"))
                post+=Y(-43)*XZ(-1.8f,1.83f);
            post.y=Height(post);
            var pin=Node("中继点 "+rec.id,post);
            a.post=pin;
            b.Reset();
            b.B(0,.257f,0,1.281f,.514f,1.272f,dark);
            b.B(0,.568f,0,1.116f,.155f,1.103f,metal);
            b.B(0,4.031f,0,.148f,7.21f,.151f,ivory);
            b.B(0,2.553f,0,.241f,4.051f,.244f,metal);
            b.B(0,7.581f,0,.255f,.178f,.261f,amber);
            for(int j=-1;j<=1;j+=2){
                b.B(.384f*j,.978f,0,.314f,.773f,.573f,ivory);
                b.B(.384f*j,1.141f,0,.376f,.193f,.618f,amber);
            }
            b.Place("中继轴",default,true,pin.transform);
            if(!preview)Solid(pin,Up(.409f),V(1.09f,.719f,1.085f));pin.layer=RoadLayer;
            var c=new Batch();
            for(int j=0;j<9;j++){
                c.B(j*.331f+.228f,-j*.026f,.141f*Sin(j*.87f),.343f,1.693f,.134f,0xFFFFFF,.133f);
                if(j%2==0)c.B(j*.331f+.229f,.735f-j*.026f,.143f*Sin(j*.87f),.345f,.081f,.143f,0x979797);
            }
            for(int j=0;j<6;j++){
                var q=Y(j*60);
                c.Box(q*V(0,-5.314f,.483f),V(.23f,.69f,.159f),C(0xFFFFFF,.141f),q);
            }
            a.flag=c.Place("场标",Up(6.213f),true,pin.transform);
            a.spin=Make("Core",Up(2.346f),0,pin.transform).transform;
            if(drain)pin.transform.localScale=V(.74f,.452f,.74f);
            else if(a.layered&&Physics.Raycast(post+Up(1.8f),Vector3.up,out var ceiling,6.1f,Scenery,QueryTriggerInteraction.Ignore)){
                float available=ceiling.point.y-post.y-.14f;
                pin.transform.localScale=V(.76f,Clamp(available/7.74f,.24f,1),.76f);
            }
        }
    }
    void ConfigureSites(){
        stage=0;
        foreach(var a in sites){
            // HomeFlag is the squad's first destination, not a captured point.
            a.owner=Assault?1:-1;
            a.balance=Assault?-1:0;
            a.bodies[0]=a.bodies[1]=0;
            a.closed=Assault&&a.id>=2;
            a.lastColor=-9;a.alert=0;
        }
        CountSites();AnimateSites(0);
    }
    void CountSites(){
        controlled[0]=controlled[1]=0;
        foreach(var a in sites)if(a.owner>=0)controlled[a.owner]++;
    }
    void AnimateSites(float dt){
        foreach(var a in sites){
            if(a==null)continue;
            int color=a.closed?0x687883:TintOf(a.owner);
            if(a.lastColor!=color){
                Tint(a.flag,C(color));Tint(a.glow,C(color));
                a.lastColor=color;a.glow.SetActive(!a.closed);
                a.spin.gameObject.SetActive(!a.closed);
            }
            a.flag.transform.localRotation=Y(22+9.84f*Sin(Time.time*1.673f+a.id));
            a.spin.localPosition=Up(2.031f+.156f*Sin(Time.time*2.7f+a.id));
            a.spin.Rotate(0,dt*34,dt*47);
        }
    }
    void EnterRound(bool immediate=false){
        if(playing)return;
        projectiles67.Clear();
        if(!exam)Random.InitState(unchecked(System.Environment.TickCount*67+arena));
        if(Characters!=null)ChooseLocalPlayer(exam?0:Random.Range(0,Characters.players.Length));
        playing=true;ConfigureSites();CheckPlanSupports67();
        exhibition.SetActive(false);
        teamSize=new[]{12,20,32}[scale];AdjustMapFleet();
        ApplyClimate();
        BuildRoster();
        elapsed=0;stage=0;stageDelay=0;
        initialTickets=(Assault?166:265)*new[]{.61f,1,1.64f}[length]*(.54f+teamSize*.023f);
        // Scale breakthrough reserves with crowd size so the short 64-player match can span more than one wave.
        if(Assault&&teamSize>20)initialTickets=Round(initialTickets*Lerp(1,1.27f,InverseLerp(20,32,teamSize)));
        initialTickets*=ticketFactor;
        tickets[0]=tickets[1]=initialTickets;
        duration=remaining=(Assault?SectorTotal*204:490)*new[]{.61f,1,1.51f}[length];phaseTime=Time.time;
        player.role=selected;deployId=-1;deployCar=-1;
        foreach(var r in fleet)r.crewReady=Time.time+CrewDelay;
        FirstWave();
        Physics.SyncTransforms();
        if(immediate){
            int goal=Assault?0:Middle(side);
            var p=!Assault?RegisteredLanding(HQ(side),side):Landing(Entry(goal,side),side,.17f,5.7f);
            PutPlayer(p,SiteAt(goal));
        }else OpenDeploy();
        Sound("start",.74f);
        Debug.Log($"S67_BEGIN {Location} {ModeName} size={teamSize} tickets={initialTickets} side={side} t={remaining:F0}");
    }
    float recallReady;
    void Recall(){
        if(!player.Live||winner>=0)return;
        if(Seat!=null)Leave(player,true);
        StopCable(player);player.hp=0;player.down=false;player.deaths++;player.go.SetActive(false);
        TicketLoss(side);recallReady=Time.time+3;
        OpenDeploy();
        Notify("重新部署    /    战斗继续",3);
    }
    void OpenDeploy(){
        deployCar=-1;deployId=-1;flightDrop=false;
        float best=9999;
        for(int i=0;i<SiteCount;i++)if(CanDeploy(i)){
            float dist=Distance(SiteAt(i),SiteAt(CurrentFocus(side)));
            if(dist<best){best=dist;deployId=i;}
        }
        SelectFront();
        if(NavalHome(side)&&player.lives==0)deployId=-1;
        PageTo(Page.Deploy);
    }
    void PutPlayer(Vector3 p,Vector3 toward){
        // Boundary time belongs to a continuous trip outside the front.
        // A fresh deployment must not inherit the previous life’s countdown.
        if(Offshore(p)&&Naval&&AtSea(p.x,p.z)==side)toward=launches[side*2+(p.x>HQ(side).x?0:1)].a;
        away=edgeNotice=0;pilotBoundary=false;
        nearbyCable=null;player.role=selected;Spawn(player,p);
        yaw=Heading(toward-p);pitch=2.2f;
        player.yaw=yaw;
        SetGloves();PageTo(Page.Play);
        hurt=0;shake=0;cutExpires=0;toggleDuck=false;HelpFraction=0;nearby=null;
        if(!exam&&!walking)SaveSettings();
        if(Offshore(p)&&deployCar<0)Notify("航母出发    靠近橙色滑索按 E，在平台换乘第二段上岸",6);
        else if(player.lives==1)Notify(Assault?(side==0?"突破防线，夺取高亮区域":"守住高亮区域，消耗对方增援"):"控制多数据点，耗尽对方增援",4.4f);
    }
    Unit SquadAnchor(){
        Unit pick=null;float best=1e6f;
        foreach(var a in actors){
            if(a==player||a.team!=side||a.squad!=player.squad||!a.Live||a.ride!=null||a.cable!=null||a.swimming||a.glide||a.Pos.y>Height(a.Pos)+.68f||a.lastHurt+3.45f>Time.time)continue;
            float d=Distance(a.Pos,SiteAt(CurrentFocus(side)));
            if(d<best&&GroundZone(side,a.Pos)&&ClosestFoe(a.Pos,side,16)==null){pick=a;best=d;}
        }
        return pick;
    }
    bool CanDeploy(int i){
        if(i==-1)return true;
        if(OpeningAttack)return false;
        if(i==-2)return SquadAnchor()!=null;
        if(i==-3)return SquadRelay(player)!=null;
        if(i<=-4)return !AttackFootDeploy&&ForwardPoint(RallyIndex(i),side,out _);
        if(i<0||i>=SiteCount)return false;
        var a=sites[i];
        if(Assault)return AttackFlagPad(i,out _);
        return a.Secure(side);
    }
    void Deploy(){
        if(page!=Page.Deploy||Time.time<recallReady)return;
        if(deployCar>=0){
            var v=DeploymentRide(deployCar,side);
            if(v==null||!StageReserve(v)){Notify("载具正在整备");return;}
            PutPlayer(v.pos+Up(1.2f),v.pos+Y(v.yaw)*Vector3.forward);
            if(Board(player,v)&&player.lives==1)LoadTeam(v);return;
        }
        if(!CanDeploy(deployId)){deployId=-1;SelectFront();Notify("部署位置失效，请重新确认");return;}
        bool flagSpawn=AttackFootDeploy&&deployId>=0;
        Vector3 lockedPad=default;
        if(flagSpawn&&!AttackFlagPad(deployId,out lockedPad)){deployId=-1;Notify("据点已不安全，改选基地");return;}
        Vector3 p=deployId==-2?SquadAnchor().Pos:deployId==-3?KitPoint(SquadRelay(player)):deployId>=0?SiteAt(deployId):HQ(side);
        if(deployId<=-4){ForwardPoint(RallyIndex(deployId),side,out p);frontJoins++;}
        p=flagSpawn?lockedPad:deployId< -1?Landing(p,side,1.57f,6.25f):RegisteredLanding(p,side);
        int target=deployId<=-4?RallyIndex(deployId):CurrentFocus(side);
        var goal=SiteAt(target);
        if(!flagSpawn)p=LegalReturn(p,side,CurrentFocus(side));
        if(flightDrop&&LiftAvailable){
            if(LaunchColumn(p,goal,target,out var air)){
                if(exam)Debug.Log($"S67_AIRDROP selected={deployId} ground={p} open={air} target={goal}");
                GliderSpawn(player,air,goal);
            }else{
                PutPlayer(p,goal);
                Notify("上空受阻，已改为地面部署，保留空降机会",3.7f);
            }
        }
        else PutPlayer(p,goal);
        flightDrop=false;
    }
    int CurrentFocus(int team){
        if(team==side&&order>=0&&Time.time<orderTime&&!sites[order].closed)return order;
        if(Assault){
            int k=FirstActive;
            int Priority(Site a)=>a.closed?-100:team==0?
                (a.AttackerSecured?-10:0)+(a.Contested?2:0):
                (a.owner!=1?9:0)+(a.bodies[0]>0?5:0)+(a.Hot?2:0);
            return Priority(sites[k+1])>Priority(sites[k])?k+1:k;
        }
        int mid=Middle(team);
        if(sites[mid].owner!=team||sites[mid].Hot)return mid;
        int own=HomeFlag(team);
        if(sites[own].owner!=team||sites[own].Hot)return own;
        if(WreckFlag>=0&&(sites[WreckFlag].owner!=team||sites[WreckFlag].Hot))return WreckFlag;
        int other=arena==0?3-mid:1+2*team;
        if(sites[other].owner!=team)return other;
        for(int k=0;k<SiteCount;k++)if(sites[k].owner!=team)return k;
        return mid;
    }
    int stageEnd=>Min(SiteCount,stage*2+2);
    void Merit(int value,string label){
        if(!playing||player==null||walking)return;
        player.score+=value;
        meritStreak=Time.time<meritEnd?meritStreak+value:value;
        meritEnd=Time.time+1.97f;earned=label;
    }
    bool CountsAt(Site s,Unit u){
        if(!u.Live||u.cable!=null||u.glide||u.swimming)return false;
        return InFlag(s,u.Pos);
    }
    void SiteTick(Site a,float dt){
        a.bodies[0]=a.bodies[1]=0;
        if(a.closed)return;bool here=false;
        foreach(var u in actors){
            if(!CountsAt(a,u))continue;
            a.bodies[u.team]++;
            if(u==player)here=true;
        }
        if(a.owner>=0&&a.bodies[1-a.owner]>0)a.alert=Time.time+2.057f;
        float net=a.bodies[0]-a.bodies[1];
        if(net==0){
            if(!a.Contested)a.balance=MoveTowards(a.balance,a.owner<0?0:Sign(a.owner),dt*.059f);
            return;
        }
        float old=a.balance;
        float factor=(a.Contested?.55f:1)*Min(2.37f,1+.32f*(Abs(net)-1));
        a.balance=Clamp(a.balance+Mathf.Sign(net)*factor*dt*.145f,-1,1);
        if(old==a.balance)return;
        int now=net>0?0:1;
        if(here&&now==side&&Time.time>=scorePulse){Merit(12,"推进区域 "+Letter(a.id));scorePulse=Time.time+1.94f;}
        if(a.owner>=0&&a.owner!=now&&a.balance*Sign(a.owner)<=0){
            a.owner=-1;
            if(here&&now==side)Merit(60,"中和据点");
            if(here||a.id==order)Sound("mark",.63f);
        }
        if(Abs(a.balance)<.9999f||a.owner==now)return;
        a.owner=now;totalCaptures++;a.alert=0;
        foreach(var u in actors)if(u.team==now&&CountsAt(a,u)){
            u.caps++;
            if(u==player){playerCaptures++;if(a.id==order)orderCaps++;Merit(a.id==order?265:210,"夺取 "+Letter(a.id)+"  "+a.name);}
            else u.score+=190;
        }
        if(!ChangeSquadObjective(a,now))
            battleNotes.Add(now==side?BattleEvent67.Captured:BattleEvent67.Lost,a.id,elapsed);
        NoticeTeam(now,Letter(a.id)+"   "+a.name);
        Sound(now==side?"claim":"lost",.62f);
    }
    void NoticeTeam(int t,string id){
        FlagFeed(id,(t==side?"我方":"对方")+"已控制",TintOf(t));
    }
    void TicketLoss(int team){
        losses++;
        if(!Assault||team==0)tickets[team]=Max(0,tickets[team]-1);
    }
    bool StageReady(){
        if(stage>=SectorTotal)return false;
        for(int i=FirstActive;i<stageEnd;i++)if(!sites[i].AttackerSecured)return false;
        return true;
    }
    void NextStage(){
        bool extended=overtime;
        for(int i=FirstActive;i<stageEnd;i++){
            sites[i].closed=true;
            sites[i].bodies[0]=sites[i].bodies[1]=0;
            sites[i].alert=0;
        }
        lastStand=grace=0;
        stage++;phaseTime=Time.time;ClearSquadOrder();
        battleNotes.Add(BattleEvent67.Sector,stage,elapsed);
        if(stage>=SectorTotal){Finish(0,"全部防区已突破");return;}
        stageDelay=Time.time+4;
        if(extended&&remaining<60){duration=elapsed+60;remaining=60;}
        tickets[0]=Min(initialTickets,tickets[0]+initialTickets*.58f);
        foreach(var a in sites){
            a.closed=a.id<FirstActive||a.id>=stageEnd;
            if(!a.closed){a.owner=1;a.balance=-1;a.alert=0;a.bodies[0]=a.bodies[1]=0;}
        }
        var oldMask=groundMask;
        MoveFront();
        foreach(var u in actors){
            // Only soldiers displaced by the new front get the full evacuation
            // clock. Crossing an unchanged boundary still uses the normal 10 s.
            if(u.Live&&(u.ride==null||u.ride.Land)&&InTheatre(u.Pos,false)){
                if(GroundZone(u.team,u.Pos)){u.evacUntil=u.outTime=0;}
                else if(oldMask!=null&&TraversalRules67.GrantsEvacuation(oldMask[Cell(u.Pos)],groundMask[Cell(u.Pos)],u.team)){
                    u.evacUntil=Time.time+EvacuationSeconds;u.outTime=0;
                    if(u==player)away=0;
                }
            }
            u.planAt=u.sectorSteerUntil=u.detour=u.stuck=0;u.goal=-1;u.frontProgress=default;
            u.route.goal=u.route.at=u.route.stop=-1;u.route.retry=0;
        }
        if(page==Page.Deploy&&deployId<=-4){deployId=-1;SelectFront();}
        Notify("第 "+(stage+1)+" 防区     "+Letter(FirstActive)+" + "+Letter(FirstActive+1)+
            "     原战区撤离 30 秒",5.4f);
        Sound("start",.75f);
    }
    void RoundFrame(float dt){
        if(winner>=0||!playing)return;
        if(walking){
            if(!player.Live)WalkJump(walkIndex);
            else elapsed+=dt;
            return;
        }
        elapsed+=dt;remaining=Max(0,duration-elapsed);ReviewService();
        SquadCommandFrame();
        if(Time.time>=stageDelay)foreach(var a in sites)SiteTick(a,dt);
        CountSites();
        if(Assault){
            if(StageReady()){NextStage();if(winner>=0)return;}
            if(LastContest(dt)){Finish(1,"防线坚守成功");return;}
        }else{
            int lead=controlled[0]-controlled[1];
            if(lead!=0){
                int enemy=lead>0?1:0;float rate=Abs(lead)==SiteCount?3.856f:.338f+.366f*Abs(lead);
                tickets[enemy]=Max(0,tickets[enemy]-dt*rate);
            }
            if(tickets[0]<=0||tickets[1]<=0||remaining<=0){
                int who=tickets[0]>tickets[1]?0:tickets[1]>tickets[0]?1:controlled[0]>controlled[1]?0:controlled[1]>controlled[0]?1:2;
                Finish(who,remaining<=0?"战斗时间结束":"一方增援已耗尽");return;
            }
        }
        if(player.Live&&player.cable==null&&player.Pos.y>WaterY-1.42f&&Time.time>scoreHold){
            scoreHold=Time.time+7;
            foreach(var a in sites)if(!a.closed&&a.owner==side&&CountsAt(a,player)){
                held++;Merit(a.Hot?56:19,a.Hot?"防守据点":"驻守 "+Letter(a.id));break;
            }
        }
    }
    float scoreHold;
    int victories,battles,record;
    void Finish(int result,string why){
        if(winner>=0)return;
        winner=result;endReason=why;
        if(winner==side){winsAt|=1<<arena;victories++;}
        battles++;record=Max(player.score,record);
        ReviewService(true);
        if(!exam){
            PlayerPrefs.SetInt("regions",winsAt);
            PlayerPrefs.SetInt("wins",victories);PlayerPrefs.SetInt("rounds",battles);
            PlayerPrefs.SetInt("record",record);PlayerPrefs.Save();
        }
        PageTo(Page.Results);Sound(result==side?"win":"lost",.86f);
        Debug.Log($"S67_END winner={result} reason={why} time={elapsed:F1} tickets={tickets[0]:F1}/{tickets[1]:F1} caps={totalCaptures} sector={stage} losses={losses} revives={revivalCount} damage={drilled} collapsed={collapseCount} nav={changes}");
    }
}
