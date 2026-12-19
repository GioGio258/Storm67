using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    Vector3 TestRoad(float distance=0,float offset=.135f){
        return arena==0?AtGround(7+distance,156.15f,offset):AtGround(78+distance,86,offset);
    }
    void Retire(Unit u){
        StopCable(u);
        if(u.ride!=null)Leave(u,true);
        u.hp=0;u.down=false;u.respawnAt=1e6f;u.go.SetActive(false);
    }
    IEnumerator Practice(){
        QuietTest();
        Unit ally=actors.Find(a=>a!=player&&a.team==side);
        Unit enemy=actors.Find(a=>a.team!=side);
        var origin=TestRoad(1);var mark=TestRoad(24);
        for(int i=0;i<4;i++){
            yield return Dress(i,origin,mark+Up(1.46f));
            var a=player;
            Check(a.Spell==i&&a.rounds[0]==capacity[i]&&a.tosses==throws[i],"class issued "+i);
            Spawn(enemy,TestRoad(11));enemy.invulnerable=0;
            Physics.SyncTransforms();Face(enemy.Aim);
            yield return new WaitForSeconds(.3f);
            yield return Snap("Cuff"+i);
            testAim=true;
            InfantryTuning67.Get(i,out var profile);
            yield return new WaitForSeconds(profile.adsTime+.14f);
            Face(enemy.Aim);
            testFire=true;yield return new WaitForSeconds(i==3?2.54f:1.75f);
            testFire=testAim=false;Check(enemy.down,"suit "+i+" scripted contact");
            Check(player.Remaining<capacity[i],"primary ammunition used "+i);
            Retire(enemy);
            int balance=a.Remaining+a.reserve[0];
            SelectKit(a,1);Check(a.Spell==4&&cuff==4&&a.Remaining==capacity[4],"secondary "+i);
            SelectKit(a,0);Recharge(a);
            yield return new WaitForSeconds(Max(0,a.boltReadyAt-Time.time)+cycleTime[i]+.12f);
            Check(a.Remaining==capacity[i]&&a.Remaining+a.reserve[0]==balance,"reload conserves supply "+i);
            Face(mark+Up(1.39f));
            for(int j=2;j<4;j++){
                SelectKit(a,j);yield return new WaitForSeconds(.39f);
                Check(a.Spell==(j==2?slot3[i]:slot4[i])&&cuff==a.Spell&&hand.gameObject.activeSelf,"slot "+j+" live class "+i);
                yield return Snap("Slot"+i+j);
            }
        }
        yield return Dress(0,origin,mark+Up(1));
        var u=player;
        SelectKit(u,3);u.hp=30;u.lastHurt=Time.time;u.gadgetAt=0;Talent(u);
        float hp=u.hp;Talent(u);Check(hp>71&&hp==u.hp&&u.stimEnd>Time.time,"stim health and cooldown");
        Check(CurrentViewItem==Stim&&throwEnd<=Time.time,"stim uses its own camera animation, not the throw");
        PoseWorldStim(u);
        Check(u.stimGear&&u.stimGear.gameObject.activeSelf&&!u.mainGear.gameObject.activeSelf,"third person draws a visible stim prop");
        testMove=XZ(1,0);yield return new WaitForSeconds(.82f);
        Check(u.speed>6.64f,"running speed bonus "+u.speed);testMove=default;u.stimEnd=0;
        SelectKit(u,2);yield return new WaitForSeconds(.46f);
        int n=orbHits;testFire=true;yield return new WaitForSeconds(.16f);testFire=false;
        Check(u.tools==2&&u.toolAt>Time.time,"assault equipment fired with recovery timer");
        yield return new WaitForSeconds(3.69f);Check(orbHits>n,"assault projectile resolved");
        yield return Dress(1,origin,mark);
        void DownAlly(){
            Spawn(ally,TestRoad(3));ally.invulnerable=0;ally.tosses=0;ally.rounds[0]=1;Hurt(ally,enemy,412,enemy.Pos);
            Physics.SyncTransforms();
        }
        DownAlly();SelectKit(u,2);Face(ally.Aim);
        yield return new WaitForSeconds(.32f);
        testSupportClick=true;HumanControl(1f/32);testSupportClick=false;
        Check(ally.Live&&ally.hp==50&&u.revives>0&&ally.rounds[0]==1&&ally.tosses==0,"quick rescue is 50 and preserves inventory");
        int firstRescue=u.revives;
        DownAlly();Face(u.Eye+Vector3.back*10);
        yield return new WaitForSeconds(.55f);testFire=true;
        yield return new WaitForSeconds(PadCharge67.FullAfter+.16f);
        Check(pads.Full&&ally.down&&aiding==null,"can precharge without a patient");
        testFire=false;HumanControl(1f/32);
        Check(pads.Full&&ally.down,"full charge stored if released without a target");
        Face(ally.Aim);yield return Snap("Rescue");
        testSupportClick=true;HumanControl(1f/32);testSupportClick=false;
        Check(ally.Live&&ally.hp==100&&u.revives==firstRescue+1&&!pads.Full,"one full discharge revives at 100");
        testFire=false;
        Spawn(enemy,TestRoad(3.45f));enemy.invulnerable=0;Teleport(ally,TestRoad(-4));
        Physics.SyncTransforms();Face(enemy.Aim);
        yield return new WaitForSeconds(.52f);
        testSupportClick=true;HumanControl(1f/32);testSupportClick=false;
        Check(Abs(enemy.hp-(100-SupportRules67.PadsQuickHit))<.1f,"defibrillator hurts only the opposing infantry in contact");
        Retire(enemy);
        u.hp=29;u.lastHurt=Time.time;u.reserve[0]=0;u.reserve[1]=0;
        ally.hp=41;ally.lastHurt=Time.time;
        Face(origin+XZ(1.8f,0));u.gadgetAt=0;Talent(u);
        yield return new WaitForSeconds(1.23f);
        var bag=devices.Find(g=>g.kind==Satchel);
        Check(bag!=null&&u.hp>50&&ally.hp>62&&u.reserve[0]>0&&u.reserve[1]>0,"pack heals and resupplies");
        if(bag!=null){Face(bag.go.transform.position);yield return Snap("FieldBag");}
        Retire(ally);
        var dir=V(1,-.38f,0).normalized;
        Orb(u,dir);Check(u.tosses==1&&bolts.Exists(o=>o.kind==Smoke),"smoke selected for medic");
        yield return new WaitForSeconds(1.47f);
        var cloud=devices.Find(g=>g.kind==Smoke);
        Check(cloud!=null,"persistent smoke volume");
        if(cloud!=null){
            var p=cloud.go.transform.position+Up(1.54f);Face(p);
            Check(Occluded(p-XZ(7,0),p+XZ(7,0))&&!ClearSight(p-XZ(7,0),p+XZ(7,0)),"smoke masks sight");
            yield return Snap("FieldSmoke");
            cloud.end=Time.time;yield return null;yield return null;
            Check(!Occluded(p-XZ(7,0),p+XZ(7,0)),"smoke dispersal");
        }
        yield return Dress(2,origin,mark+Up(2));
        SelectKit(u,5);yield return new WaitForSeconds(.29f);
        Spawn(enemy,TestRoad(3.35f));enemy.invulnerable=0;
        Physics.SyncTransforms();Face(enemy.Aim);
        testFire=true;HumanControl(1f/32);testFire=false;
        Check(Abs(enemy.hp-(100-SupportRules67.WeldPulse))<.1f,"welding tool routes enemy infantry damage once");
        Retire(enemy);SelectKit(u,0);
        SelectKit(u,2);yield return new WaitForSeconds(.38f);
        testFire=true;yield return new WaitForSeconds(.143f);testFire=false;
        Check(u.tools==2&&u.toolAt>Time.time,"engineer slot 3 uses its own stock");
        yield return Dress(3,origin,mark+Up(1));
        SelectKit(u,3);Spawn(enemy,TestRoad(18));
        u.gadgetAt=0;Talent(u);yield return new WaitForSeconds(.68f);
        var detector=FindOwnDevice(u,Probe);
        Check(enemy.spotted>Time.time&&detector!=null&&detector.hp==25,"ground detector scans without sharing a spawn point");
        if(detector!=null){
            Face(KitPoint(detector));yield return Snap("Detector");
            enemy.spotted=0;yield return new WaitForSeconds(2.62f);
            Check(enemy.spotted>Time.time,"detector repeats scan");
            Teleport(enemy,TestRoad(78));enemy.spotted=0;yield return new WaitForSeconds(2.59f);
            Check(enemy.spotted==0,"detector has a range limit");
        }
        Retire(enemy);
        SelectKit(u,2);Face(TestRoad(7));n=orbHits;
        yield return new WaitForSeconds(.312f);
        for(int j=0;j<5;j++){CastPack(u);yield return new WaitForSeconds(.554f);}
        Check(u.tools==0&&Placed(u)==4,"right action is limited to four");
        SelectKit(u,0);yield return new WaitForSeconds(.426f);SelectKit(u,2);
        yield return new WaitForSeconds(.37f);
        Check(Placed(u)==4,"placed charges persist across weapon swap");
        yield return Snap("Charges");ClearPacks(u,true);
        Check(Placed(u)==0&&orbHits==n+4,"left action consumes placed group");
        yield return new WaitForSeconds(.46f);
        yield return Dress(0,TestRoad(16),TestRoad(28)+Up(1.32f));
        KnifeKey(u,true,false);Check(u.kit==4&&knifeEnd>Time.time,"quick slash");
        yield return new WaitForSeconds(.56f);Check(u.kit==0,"quick returns to previous item");
        yield return new WaitForSeconds(.35f);
        KnifeKey(u,true,true);knifeSince-=.34f;KnifeKey(u,false,true);
        yield return new WaitForSeconds(.32f);Check(u.Spell==Knife&&quickSlot<0,"held knife stays equipped");
        InspectGear(u);yield return new WaitForSeconds(.824f);Check(Reviewing&&cuff==Knife,"inspect knife");
        yield return Snap("Blade");
        SelectKit(u,0);Check(!Reviewing,"item swap stops inspection");
        yield return new WaitForSeconds(.34f);
        InspectGear(u);yield return new WaitForSeconds(.96f);yield return Snap("Review");
        int ammo=u.Remaining;yield return new WaitForSeconds(2.14f);
        Check(!Reviewing&&u.Remaining==ammo,"inspection settles with same ammunition");
        for(int idx=0;idx<choices.Length;idx++){
            int k=choices[idx];picks[0]=k;yield return Dress(0,TestRoad(23),TestRoad(28)+Up(1.62f));
            Check(u.Spell==k&&hand.name==equipment[k]&&cuff==k&&fx.ContainsKey(shotSounds[k])&&delay[k]>0&&cycleTime[k]>0,"selectable primary "+k);
            if(Command("-kit"))yield return Snap("Gun"+k);
        }
        Debug.Log($"S67_KIT primaries={choices.Length} grenadeRules={string.Join(",",throws)} samples={shotSounds.Length} scans={seenCount} revives={u.revives}");
    }

    IEnumerator LayoutTrial(){
        string prefix=SectorKey+(Assault?"Break":"Control");
        int expected=Assault?(arena==0?10:6):(arena==0?7:5);
        Check(SiteCount==expected&&layout.points.Length==expected,"layout selected "+prefix+" "+SiteCount);
        if(arena==0&&!Assault){
            Check(AtSea(HQ(0).x,HQ(0).z)==0&&AtSea(HQ(1).x,HQ(1).z)==1,"Wake carrier headquarters");
        }
        Check(garages.Length==(arena==0?7:6),"vehicle stations "+garages.Length);
        for(int team=0;team<2;team++){
            var hq=HQ(team);
            Check(Land(hq)&&InTheatre(hq,false)&&SafeSpot(hq,out _,.324f,false),"HQ is dry and safe "+team+" "+hq);
            bool supplied=false;
            foreach(var g in garages)if(g[3]==team){
                float d=Distance(Mark(g),ShoreHQ(team));
                bool roadside=InRestoredRoom(ShoreHQ(team).x,ShoreHQ(team).z,2.3f);
                supplied|=d<=ServiceRadius||roadside&&d<=2*ServiceRadius&&BaseService67(team,ShoreHQ(team));
            }
            Check(supplied,"service point at base "+team);
            for(int j=0;j<SiteCount;j++){
                var road=ShoreHQ(team);
                int f=feet[j][Nearest(road)],w=wheels[j][Nearest(road,true,12)];
                Check(f<INF&&w<INF,"HQ "+team+" to "+Letter(j)+" foot "+f+" road "+w);
            }
        }
        foreach(var g in garages){
            var p=Mark(g);
            Check(Land(p)&&InTheatre(p,false)&&carCost[Nearest(p,true,6)]>0,"accessible station "+p);
            bool clear=true;float a=g[2]*Deg2Rad,c=Cos(a),sn=Sin(a);
            for(int iu=-4;iu<=4;iu++)for(int iv=-4;iv<=4;iv++){
                float u=iu*.395f,v=iv*.37f;
                if(RoadAt(p.x+u*c+v*sn,p.z-u*sn+v*c))clear=false;
            }
            int near=0;
            for(int dx=-5;dx<=5;dx++)for(int dz=-5;dz<=5;dz++)if(dx*dx+dz*dz<=21&&RoadAt(p.x+dx,p.z+dz))near++;
            Check(clear&&near>0,"station on shoulder clear of roadway "+p+" near="+near);
        }
        if(!Assault)yield return Snap(prefix+"Lobby");
        EnterRound();yield return Snap(prefix+"Map");
        if(!Assault){
            Check(page==Page.Deploy&&!simulating&&deployId==-1&&CanDeploy(-1),"conquest starts at HQ");
            Check(controlled[0]==0&&controlled[1]==0&&tickets[0]==tickets[1],"no starting control or ticket lead");
            if(arena==1&&!Command("-skipshots")){
                deployCar=0;yield return Snap(prefix+"Vehicle");deployCar=-1;
            }
            Debug.Log($"S67_NEUTRAL {prefix} team={side} sites={SiteCount} controlled={controlled[0]}/{controlled[1]}");
        }
        for(int i=0;i<SiteCount;i++){
            var s=sites[i];var data=layout.points[i];
            if(!Assault)Check(!s.closed&&s.owner==-1&&s.balance==0&&s.bodies[0]==0&&s.bodies[1]==0&&
                s.alert==0&&s.lastColor==TintOf(-1)&&!CanDeploy(i),"open neutral flag without spawn "+data.id);
            else Check(s.owner==1&&s.balance==-1&&s.closed==(i>=2),"defender starts with "+data.id);
            string id=Assault?(i/2+1).ToString()+"AB"[i%2]:"ABCDEFG"[i].ToString();
            Check(id==Letter(i)&&data.outline.Length>=6&&InFlag(s,s.pos)&&InFlag(s,s.pos+Up(1.96f)),"playable volume "+id+" "+s.pos);
            Check(InFlag(s,s.pos+Up(4))!=s.layered&&InFlag(s,s.pos+Up(120))!=s.layered&&InFlag(s,s.pos-Up(5))!=s.layered,"capture height follows terrain "+id);
            Check(!InFlag(s,s.pos+XZ(145,0)+Up(75)),"outside horizontal footprint "+id);
            Debug.Log($"S67_LEVEL {prefix} {id} {s.name} height={s.pos.y:F2} upper={s.upperSamples}/25 limited={s.layered}");
            if(!Assault&&arena==0){
                Check(data.source==i+1,"reference A-G labels and sources "+id);
                if(i==WreckFlag)Check(id=="G"&&data.outline.Length==8&&data.spawns.Length==10&&Distance(s.pos,XZ(24.6839f,5.9625f))<.035f&&s.owner==-1,"offshore G matches the survey and starts neutral");
            }
            if(arena==1&&data.alt< -3)Check(!InFlag(s,Flat(s.pos))&&!InFlag(s,s.pos+Up(60)),"street and aircraft excluded from tunnel "+id);
            if(data.name=="一号机库")Check(s.layered,"hangar is covered "+id);
            if(data.name=="北岸营区"||data.name=="沉船平台"||data.name=="南岸库区")Check(!s.layered,"open site has no height restriction "+id);
            Check(shelters.FindAll(t=>t.site==i&&t.tall).Count==2&&shelters.FindAll(t=>t.site==i&&!t.tall).Count==1&&sites[i].post&&sites[i].post.activeSelf,"objective cover and flag presence "+id);
            // RegisteredLanding deliberately excludes neutral flags. Exercise
            // a captured flag in isolation, then restore it before the next one.
            var team=s.owner>=0?s.owner:side;
            int before=registeredLandings;
            if(!Assault){
                s.owner=side;s.balance=Sign(side);
                Check(CanDeploy(i),"captured site authorizes deployment "+id);
            }
            var pos=RegisteredLanding(s.pos,team);
            Check(InTheatre(pos,false)&&Land(pos),"spawn around "+id+" "+pos);
            if(!Assault){
                Check(registeredLandings==before+1,"surveyed deployment at captured flag "+id);
                s.owner=-1;s.balance=0;
                Debug.Log($"S67_OWNED_PAD {prefix} {id} registered={registeredLandings-before} at={pos}");
            }
        }
        for(int t=0;t<2;t++)for(int j=0;j<5;j++){
            var pos=RegisteredLanding(HQ(t),t);Check(Land(pos)&&InTheatre(pos,false)&&SafeSpot(pos,out _,.31f,false),"base candidate "+t+" "+j+" "+pos);
        }
        Check(registeredLandings>0,"using supplied spawn points "+registeredLandings);
        if(Assault){
            if(arena==0){
                var bay=fronts[2];var pinch=XZ(145,18);
                Check(InFrontHull(bay.innerBay,pinch)&&bay.mask[Cell(pinch)]==3,"Wake 3A/3B screenshot wedge is playable on both sides");
                Check(ZoneFor(bay,bay.bases[0])==1&&ZoneFor(bay,bay.bases[1])==2,
                    "wider front does not open opposing HQ cores");
                Check(fronts[1].innerBay==null&&fronts[3].innerBay==null,"bay fill is specific to Wake sector 3");
            }
            for(int n=0;n<SectorTotal;n++){
                stage=n;for(int i=0;i<SiteCount;i++)sites[i].closed=(i/2!=n);
                MoveFront();
                Check(FirstActive==2*n&&VisibleCount==2&&CurrentFocus(side)/2==n,"sector pair "+n);
                yield return Snap(prefix+"Sector"+(n+1));
            }
        }
        if(!Assault){
            foreach(bool layered in new[]{true,false}){
                var flag=System.Array.Find(sites,a=>layered?(arena==1?Drain(a.id):a.layered):!a.layered);
                Check(flag!=null,"both terrain types on map");
                if(flag==null)continue;
                hoverPoint=ChartPoint(flag.pos,px-626+411,py-354+343,OverviewZoom(822,548),ChartCenter);
                yield return Snap(SectorKey+(layered?"FloorHint":"SkyHint"));
                Check(mapHint==flag,"map hover reveals capture conditions for "+flag.name);
                hoverPoint=new Vector2(-1,-1);
            }
        }
        if(!Assault){
            QuietTest();PutPlayer(HQ(side),sites[0].pos);
            foreach(var flag in sites)
                Check(flag.owner==-1&&flag.balance==0&&!CanDeploy(flag.id),"still neutral on first deployment "+Letter(flag.id));
            PageTo(Page.Orders);cableLayer=false;
            var s=sites[arena==0?1:2];
            float mapWidth=Min(W-384,(H-124)*1.25f);
            hoverPoint=ChartPoint(s.pos,px,py,OverviewZoom(mapWidth,mapWidth/1.25f),ChartCenter);
            yield return Snap(SectorKey+"OrderHint");
            Check(mapHint==s&&page==Page.Orders,"orders map shows floor without changing orders");
            hoverPoint=new Vector2(-1,-1);PageTo(Page.Play);
        }
        VerifyOccupants();
        if(Assault)VerifyStageRecapture();
        Debug.Log($"S67_ROUTE {prefix} sites={SiteCount} stations={garages.Length} landings={registeredLandings}");
    }
    void VerifyStageRecapture(){
        ConfigureSites();
        var a=sites[FirstActive];var b=sites[FirstActive+1];
        Check(side!=0||CanDeploy(-1)&&!CanDeploy(a.id)&&!CanDeploy(b.id)&&!CanDeploy(RallyCode(a.id)),
            "opening attackers have only headquarters for infantry deployment");
        var infantry=actors.Find(u=>u!=player&&u.team==1);
        var opposing=actors.Find(u=>u!=player&&u.team==0);
        // Put the actual occupants onto the flags, not just into the count fields.
        Retire(player);
        Spawn(opposing,a.pos+Up(.08f));SiteTick(a,40);
        Check(a.owner==0&&!a.closed&&!StageReady(),"taking A leaves it open for recapture");
        if(side==0){
            Physics.SyncTransforms();
            Check(OwnAttackFlag(a)&&!CanDeploy(b.id),"only captured A is eligible; uncaptured B is not");
            if(AttackFlagPad(a.id,out var spawn))Check(InFlag(a,spawn)&&GroundZone(0,spawn),
                "A respawn is dry, inside the owned flag and legal");
        }
        Retire(opposing);Spawn(infantry,a.pos+Up(.08f));SiteTick(a,40);
        Check(a.owner==1&&!a.closed&&!StageReady()&&(side!=0||!CanDeploy(a.id)),"defenders fully retake A and disable the spawn");
        Retire(infantry);Spawn(opposing,a.pos+Up(.08f));SiteTick(a,40);
        Teleport(opposing,b.pos+Up(.08f));Spawn(infantry,b.pos+Up(.08f));SiteTick(b,40);
        Check(b.Contested&&!StageReady(),"contested B cannot advance the sector");
        Retire(infantry);SiteTick(b,40);
        Check(b.owner==0&&StageReady()&&!a.closed&&!b.closed,"both secured are ready before sector advance");
        NextStage();
        Spawn(infantry,a.pos+Up(.08f));SiteTick(a,40);
        Check(a.closed&&b.closed&&a.owner==0&&FirstActive==2,"completed A stays locked after the next stage opens");
        if(side==0){
            Check(!CanDeploy(FirstActive),"new sector starts without uncaptured spawns");
            if(AttackFlagPad(a.id,out var rear))Check(GroundZone(0,rear),"completed flag only deploys on a legal rear pad");
        }
        Retire(infantry);Retire(opposing);
        ConfigureSites();MoveFront();
    }
    // Exercise SiteTick as well as the pure footprint function. Isolate one
    // live player from the normal first wave for each controlled measurement.
    void VerifyOccupants(){
        QuietTest();PutPlayer(HQ(side),sites[0].pos);
        bool Tick(Site s,bool expect){
            s.closed=false;s.owner=-1;s.balance=0;
            SiteTick(s,.1f);
            return s.bodies[side]==(expect?1:0)&&s.bodies[1-side]==0&&
                (expect?s.balance*Sign(side)>.01f:Abs(s.balance)<.00001f);
        }
        string levels=arena==0?(Assault?"1000010000":"1010000"):(Assault?"011111":"10111");
        int open=0;
        foreach(var s in sites){
            bool multi=levels[s.id]=='1';
            Check(s.layered==multi,"expected terrain for "+Letter(s.id)+" "+s.name);
            if(!multi)open++;
            Teleport(player,s.pos+Up(.08f));
            Check(Tick(s,true),"pedestrian captures on floor "+s.name);
            Teleport(player,s.pos+Up(2.98f));
            Check(Tick(s,true),"jump stays on same floor "+s.name);
            Teleport(player,s.pos+Up(3.11f));
            Check(Tick(s,!multi),"upper limit "+s.name);
            Teleport(player,s.pos-Up(3.11f));
            Check(Tick(s,!multi),"lower limit "+s.name);
            Teleport(player,s.pos+Up(.08f));
            player.glide=true;Check(Tick(s,false),"parachute excluded "+s.name);player.glide=false;
            player.swimming=true;Check(Tick(s,false),"swimmer excluded "+s.name);player.swimming=false;
        }
        var wing=Available(WingIndex,side);
        Check(wing!=null&&Board(player,wing),"pilot enters reserve for scoring test");
        if(wing!=null&&player.ride==wing)foreach(var s in sites){
            LocateTestRig(wing,s.pos+Up(120),90,46);
            Check(Tick(s,levels[s.id]=='0'),"aircraft pass "+s.name);
            LocateTestRig(wing,s.pos+V(145,120,0),90,46);
            Check(Tick(s,false),"leaving footprint ends capture "+s.name);
        }
        Debug.Log($"S67_OCCUPANTS {SectorKey} breach={Assault} limited={sites.Length-open} open={open} sites={sites.Length}");
    }
    IEnumerator VehicleRules(){
        Time.captureDeltaTime=1f/(Command("-coarsetick")?21:Command("-fasttick")?60:32);
        QuietTest();string name=SectorKey;
        var enemy=actors.Find(a=>a.team!=side);
        var a=player;
        yield return Dress(2,TestRoad(),TestRoad(18));
        for(int i=0;i<vehicles.Length;i++){
            var target=fleet.Find(r=>r.type==i&&r.team!=side&&r.reserved);
            if(target==null)continue; // Bikes only exist as automated traffic, no reserved enemy seat.
            var saved=target.pos;var h=target.hp;
            if(target.Wing)target.go.SetActive(true);
            target.pos=TestRoad(13);target.go.transform.position=target.pos;Physics.SyncTransforms();
            var dir=(target.pos+Up(target.height*.48f)-a.Eye).normalized;
            for(int k=0;k<FirearmCount;k++)TracePulse(a,a.Eye,dir,a.Eye,46,k,impact[k],lumen[k],null);
            Check(target.Air?target.hp<h&&target.hp>h-29:target.hp==h,"all normal arms against "+i+" delta "+(h-target.hp));
            target.pos=saved;target.go.transform.position=saved;
            if(target.Wing)target.go.SetActive(false);
            Physics.SyncTransforms();
        }
        var depot=System.Array.Find(garages,g=>g[3]==side);
        var basePos=Mark(depot);
        var stand=spot[Nearest(basePos+Y(depot[2])*XZ(0,6),true,6)]+Up(.122f);
        PlaceFilmVehicle(0,stand,depot[2]);var car=Seat;
        car.hp=car.max*.52f;car.shells=car.maxShells-2;car.lastHit=Time.time-4;
        yield return new WaitForSeconds(.65f);
        Check(car.serviced&&car.hp>car.max*.55f,"service heals "+car.hp+" at "+car.pos+" base "+basePos);
        Observe(basePos+Y(depot[2])*V(5.47f,3.8f,6.14f),basePos+Up(1.45f),46);
        yield return Snap(name+"Station",false);
        autoView=false;yaw=Heading(basePos-car.pos);pitch=10;
        yield return Snap(name+"Garage");
        yield return new WaitForSeconds(3.57f);
        Check(car.shells==car.maxShells&&car.hp>=car.max*.91f,"station reloads main and tops up health "+car.shells);
        var wrong=System.Array.Find(garages,g=>g[3]==1-side);
        car.pos=Mark(wrong);
        Check(!InGarage(car),"other team's depot inactive");
        car.pos=TestRoad(5);
        car.go.transform.SetPositionAndRotation(car.pos,Y(90));car.yaw=yaw=car.aim=90;
        pitch=-18;car.shotAt=0;car.shells=4;car.heat=0;
        testFire=true;
        yield return new WaitForSeconds(.52f);
        Check(car.shells==3&&car.heat==0&&car.shotAt>Time.time,"seat 1 interval "+car.shells+" heat="+car.heat);
        yield return Snap(name+"Main");
        testFire=false;ChooseMount(1);
        Check(a.Driver&&Mounted(car,0)==MountMode.Belt,"driver selects machine gun");
        yield return new WaitForSeconds(.24f);
        float start=Time.time;testFire=true;float hotAt=0;
        while(Time.time-start<10){
            if(car.cooldown>Time.time){hotAt=Time.time-start;break;}
            yield return null;
        }
        testFire=false;
        Check(hotAt>5.8f&&hotAt<6.68f&&car.shells>=4&&a.Driver,"sustained machine gun before overheat "+hotAt);
        yield return Snap(name+"Hot");
        SwitchSeat(1);
        Check(a.seat==1&&car.driver==null&&Seat==car&&Mounted(car,1)==MountMode.Transport,"transport seat and stationary vehicle");
        float remaining=car.cooldown;
        testFire=true;yield return new WaitForSeconds(.52f);testFire=false;
        Check(remaining==car.cooldown&&car.heat<.89f,"transport cannot fire");
        SwitchSeat(0);yield return new WaitForSeconds(2.61f);
        Check(a.Driver&&car.heat<.09f,"returns to driver and vents");
        car.go.transform.position=car.pos=TestRoad(7);
        Physics.SyncTransforms();car.hp=car.max*.47f;
        Leave(a,true);
        yield return Dress(2,TestRoad(3),car.pos+Up(1.54f));
        SelectKit(a,5);testFire=true;yield return new WaitForSeconds(1.17f);
        Check(car.hp>car.max*.55f,"welding restores vehicle "+car.hp);
        yield return Snap(name+"Weld");
        yield return new WaitForSeconds(2.69f);testFire=false;
        Check(car.hp==car.max,"torch finishes repair");
        if(arena==0){
            Vector3 shallow=default,deep=default,bank=default;
            for(int i=100;i<Area-100;i++){
                if(shallow!=default)break;
                var p=spot[i];
                float z=DepthAt(p);
                if(z<.38f||z>.83f||!InTheatre(p,false))continue;
                for(int j=0;j<4;j++){
                    var d=around[j]*4;
                    if(DepthAt(p+d)>1.77f&&DepthAt(p-d)<.1f&&Land(p-d)){
                        shallow=AtGround(p.x,p.z);bank=shallow-d;bank.y=Height(bank);deep=shallow+d;deep.y=Height(deep);break;
                    }
                }
            }
            Check(shallow!=default,"shallow bank in supplied terrain "+shallow);
            car.speed=7;car.pos=shallow;
            bool stalled=ShoreStep(car,bank,.045f);
            Check(!stalled&&car.wadeUntil>Time.time&&car.speed>0&&car.hp==car.max&&!car.blocked,"can wade without damage");
            car.go.transform.position=shallow;
            Observe(shallow+V(6,4.35f,-8),shallow+Up(1.27f),42);yield return Snap("Wade",false);
            car.speed=9;car.pos=deep;stalled=ShoreStep(car,shallow,.041f);
            Check(stalled&&Distance(car.pos,shallow)<.01f&&car.speed==0&&car.hp==car.max&&!car.blocked,"deep water blocks without destruction");
            car.pos=bank;Check(!ShoreStep(car,shallow,.04f),"can reverse onto land");
        }
        autoView=false;SelectKit(a,0);Face(TestRoad(21));noticeEnd=0;
        // Cursor just outside the ground rectangle, then across the larger flight rectangle.
        Vector3 outside=AtGround(limitX+3,0,.329f);if(arena==0)outside.y=Max(WaterY-.8f,outside.y);
        Teleport(a,outside);away=0;BoundaryStep(1.1f);
        Check(away>=1&&InTheatre(outside,true)&&!InTheatre(outside,false),"air radius is larger");
        yield return Snap(name+"Boundary");
        Teleport(a,TestRoad());BoundaryStep(.034f);
        Check(away==0&&active,"return cancels countdown");
        Teleport(a,outside);BoundaryStep(9.947f);
        Check(active&&away>=9.94f,"still active before ten seconds");
        BoundaryStep(.07f);Check(page==Page.Deploy&&!a.Live&&recallReady>Time.time,"automatic redeployment");
        yield return new WaitForSeconds(3.12f);
        deployCar=2;Deploy();var air=Seat;
        Check(air!=null&&air.Air,"aircraft deployed");
        if(air!=null){
            air.pos=V(468,58,279);BoundaryStep(11f);
            Check(active&&away==0,"pilot can leave infantry zone");
            // The Wake flight envelope includes both offshore carriers.
            air.pos=V(arena==0?1046:518,56,279);BoundaryStep(9.5f);
            Check(active&&away>9&&pilotBoundary,"flight zone notice");
            BoundaryStep(.55f);
            Check(!a.Live&&a.ride==null&&page==Page.Deploy&&!System.Array.Exists(air.crew,c=>c==a),"pilot redeployed");
        }
        Debug.Log($"S67_MOTOR {name} station={basePos} heatSeconds={hotAt:F2} ground={limitX}x{limitZ}");
    }

}
