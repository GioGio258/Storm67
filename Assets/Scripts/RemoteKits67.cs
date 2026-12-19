using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // These props belong to this game's local Unity scene. They reuse its
    // existing movement, visibility, damage, repair and round-lifetime rules.
    const int KitPropLayer=27;
    static int EnemyKits(int team)=>1<<(KitPropLayer+1-team);
    readonly Dictionary<Collider,FieldItem> kitHits=new Dictionary<Collider,FieldItem>();
    FieldItem kitView;
    KitHold67 kitHold;
    int specialUses,remoteTags,gameMinesTriggered;
    bool InKitView=>kitView!=null&&!kitView.gone&&kitView.go&&player!=null&&player.Live;
    bool KitUser(Unit u)=>u!=null&&u.Live&&!u.swimming&&!u.glide&&u.cable==null&&u.ride==null;
    Vector3 KitPoint(FieldItem g)=>g.go.transform.position;
    void TrackKit(FieldItem item,Vector3 center,Vector3 size,float hp){
        item.go.layer=KitPropLayer+item.by.team;item.hp=hp;
        var box=item.go.AddComponent<BoxCollider>();box.center=center;box.size=size;
        item.hit=box;kitHits[box]=item;
    }
    void RemoveFieldItem(FieldItem item){
        if(item.gone)return;
        item.gone=true;
        if(kitView==item)LeaveKitView();
        if(item.hit){kitHits.Remove(item.hit);item.hit.enabled=false;}
        if(item.go){item.go.SetActive(false);Destroy(item.go);}
        if(item.mesh)Destroy(item.mesh);
    }
    void FreeKits(){
        kitView=null;
        foreach(var item in devices)if(item.mesh)Destroy(item.mesh);
        kitHits.Clear();
    }
    void LeaveKitView(bool talk=false){
        if(kitView==null)return;
        kitView=null;zoom=0;aiming=false;autoView=false;kitZoom=false;kitHold.Cancel();
        if(player!=null&&player.Live&&active){
            SetGloves();inputBrake=Time.time+.19f;
            player.fireAt=Max(player.fireAt,inputBrake);
        }
        if(talk)Notify("返回步兵视角",1.05f);
    }
    void UnitSpecial(Unit u,bool held,float dt){
        bool ok=!walking&&!vr&&!InKitView&&KitUser(u)&&InputReady;
        if(!kitHold.Tick(held,ok,dt))return;
        if(u.role==2){
            SelectKit(u,5);specialUses++;return;
        }
        if(Talent(u))specialUses++;
    }
    FieldItem FindOwnDevice(Unit u,int kind){
        foreach(var g in devices)if(!g.gone&&g.kind==kind&&g.go&&g.by==u)return g;
        return null;
    }
    FieldItem SquadRelay(Unit u,bool safe=true){
        if(u==null)return null;
        FieldItem best=null;
        foreach(var g in devices){
            if(g.kind!=Relay||g.gone||!g.go||Time.time>=g.end)continue;
            var p=KitPoint(g);
            if(!KitRules67.CanUseRelay(g.by.team,g.by.squad,u.team,u.squad,true,GroundZone(u.team,p))||
                safe&&ClosestFoe(p,u.team,14.8f)!=null)continue;
            if(best==null||g.born>best.born)best=g;
        }
        return best;
    }
    FieldItem GroundKit(Unit u,int kind,Vector3 p,float life){
        var b=new Batch();
        float height=.55f;
        int col=TintOf(u.team);
        string label=ItemLabel(kind);
        if(kind==KitMine){
            b.B(0,.068f,0,.51f,.135f,.59f,0x40475A);b.B(0,.126f,0,.37f,.067f,.37f,0x586272);
            b.B(0,.164f,0,.087f,.041f,.087f,col,.17f);height=.23f;
        }else if(kind==Relay){
            b.B(0,.11f,0,.57f,.22f,.57f,0x475D6C);
            b.B(0,.38f,0,.31f,.51f,.31f,0x91B3B9);
            b.B(0,.69f,0,.14f,.27f,.14f,col,.14f);
            b.B(0,.88f,0,.04f,.19f,.04f,0xDFE9D1);height=.97f;
        }else if(kind==Rover){
            b.B(0,.23f,0,.49f,.21f,.61f,0x485969);
            b.B(0,.387f,.052f,.34f,.13f,.29f,0x94A7A6);
            for(int side=-1;side<=1;side+=2)b.B(side*.261f,.118f,0,.17f,.21f,.67f,0x272E38);
            b.B(0,.34f,.301f,.199f,.115f,.041f,col,.14f);height=.51f;
        }else{
            b.B(0,.03f,0,.39f,.20f,.38f,0x546C7B);
            b.B(0,0,0,.91f,.059f,.13f,0xAFB7BA);b.B(0,0,0,.13f,.06f,.89f,0xAFB7BA);
            for(int i=0;i<4;i++){
                var axis=Y(90*i);
                b.Box(axis*V(0,.04f,.43f),V(.23f,.073f,.17f),C(col,.17f),axis);
            }
            b.B(0,.026f,.208f,.16f,.103f,.04f,0xDBF5FF,.16f);height=.26f;
        }
        var obj=b.Place(label,p,false);
        var g=new FieldItem{by=u,kind=kind,go=obj,mesh=obj.GetComponent<MeshFilter>().sharedMesh,
            born=Time.time,end=Time.time+life,heading=u.yaw,look=kind==Rover?8:12,
            stock=kind==Rover?KitRules67.MineStock:0,life=u.lives};
        obj.transform.rotation=Y(g.heading);
        TrackKit(g,kind==ScoutToy?default:Up(height*.48f),V(kind==ScoutToy?.92f:.67f,height,kind==Rover?.81f:.65f),
            kind==Relay?45:kind==KitMine?19:KitRules67.ToyHealth);
        devices.Add(g);return g;
    }
    bool KitFloor(Unit u,Vector3 seed,out Vector3 p,float above=1.18f,float below=2.75f){
        p=seed;
        if(!TraceGround(seed,out var hit,above,below)||hit.normal.y<.56f||Wet(hit.point)||!GroundZone(u.team,hit.point))return false;
        p=hit.point+Up(.026f);
        return true;
    }
    void FourthKit(Unit u,Vector3 direction){
        if(!KitUser(u)||Time.time<u.fourAt)return;
        u.fourAt=Time.time+.27f;
        if(u.role==1){
            if(!SpendPractice(u,ref u.fourStock)){Advice("烟雾榴弹已用完");return;}
            var at=ArcStart(u,direction);var prop=NewRoundLook(Lob,at,direction,out var ribbon,out var body);
            bolts.Add(new Bolt{from=u,kind=SmokeRound,orb=prop,pos=at,v=ArcMotion(direction),
                end=Time.time+CastLife,body=body,ribbon=ribbon,color=0xD9EAE5,cause=new Strike(u,ItemLabel(SmokeRound))});
            u.fourAt=u.fireAt=Time.time+.74f;useEnd=Time.time+.31f;
            At("tubeShot",u.Pos,.62f);return;
        }
        int kind=slot4[u.role];
        var existing=FindOwnDevice(u,kind);
        if(u.role!=0&&existing!=null){
            EnterKitView(existing);
            return;
        }
        if(!PracticeSupply(u)&&u.fourStock<=0){Advice(existing==null?"本次部署的配备已用完":"信标已经放置");return;}
        var seed=u.Pos+Flat(direction).normalized*(kind==Relay?1.54f:2.31f);
        if(!KitFloor(u,seed,out var p)||!FreeLine(u.Eye,p+Up(.39f))||
            Physics.CheckBox(p+Up(.27f),V(.37f,.216f,.41f),Y(u.yaw),Scenery|AllMen|AllRigs,QueryTriggerInteraction.Ignore)){
            Advice("前方没有可放置的干地");return;
        }
        if(existing!=null)RemoveFieldItem(existing);
        SpendPractice(u,ref u.fourStock);
        if(kind==ScoutToy)p+=Up(1.82f);
        var g=GroundKit(u,kind,p,kind==Relay?115:3600);
        u.invulnerable=0;At("board",p,.44f);
        if(kind==Relay)Notify("信标已启用    /    仅本小队可部署",2.3f);
        else EnterKitView(g);
    }
    bool kitZoom;
    void EnterKitView(FieldItem g){
        if(g==null||g.gone||!g.go)return;
        ClearFootSprint();kitView=g;kitZoom=false;autoView=false;aiming=false;examineEnd=0;player.recharge=0;
        player.speed=0;player.sprinting=false;player.v=Vector3.zero;HideGloves();
        inputBrake=Time.time+.22f;Sound("board",.42f);
    }
    void ViewToy(ref Vector3 p,ref Quaternion rot,ref float fov){
        var g=kitView;
        rot=Quaternion.Euler(g.look,g.heading,0);
        var start=KitPoint(g)+Up(g.kind==Rover?.49f:.07f);
        p=Chase(start,start+Y(g.heading)*XZ(0,g.kind==Rover?.384f:.485f));
        fov=kitZoom&&g.kind==ScoutToy?36:g.kind==Rover?69:78;
    }
    void PlayKit(Unit u,float dt){
        if(!InKitView)return;
        var g=kitView;
        if(!KitUser(u)||Key(KeyCode.E)||exam&&testKitExit){
            testKitExit=false;LeaveKitView(true);return;
        }
        if(!InputReady||Time.time<inputBrake)return;
        bool scoped=g.kind==ScoutToy&&HeldClick(1);
        float factor=PresentationTuning67.AimTurn(scoped,1);
        g.heading+=PointerDX*sensitivity*1.79f*factor;
        g.look=Clamp(g.look-PointerDY*sensitivity*1.54f*factor,-68,74);
        var movement=new Vector2((Held(KeyCode.D)?1:0)-(Held(KeyCode.A)?1:0),(Held(KeyCode.W)?1:0)-(Held(KeyCode.S)?1:0));
        float rise=(Held(KeyCode.Space)?1:0)-(Held(KeyCode.LeftControl)?1:0);
        StepToy(g,movement,rise,dt);
        var f=Quaternion.Euler(g.look,g.heading,0)*Vector3.forward;
        var p=KitPoint(g)+Up(g.kind==Rover?.49f:.07f)+Y(g.heading)*XZ(0,g.kind==Rover?.388f:.49f);
        if(g.kind==Rover){
            if(Click(1))LayGameMine(g);
            if(Firing)WeldFrom(u,KitPoint(g),p,f,dt,true);
        }else{
            kitZoom=scoped;
            if(Click(0))ScoutToyClick(g,p,f);
        }
    }
    void StepToy(FieldItem g,Vector2 move,float rise,float dt){
        var p=KitPoint(g);
        var next=p+Y(g.heading)*Vector3.ClampMagnitude(XZ(move.x,move.y),1)*(dt*(g.kind==Rover?5.65f:8.68f));
        if(g.kind==Rover){
            // At low frame rates a single move can skip an entire stair.
            // Stop at the first blocked substep rather than testing past it.
            var travel=next-p;
            if(travel.sqrMagnitude>.000001f){
                int steps=Max(1,CeilToInt(travel.magnitude/.105f));
                Vector3 hop=travel/steps;
                for(int i=0;i<steps;i++){
                    if(!TryToyStep(g,p,p+hop,out var floor))break;
                    p=floor;
                }
                g.go.transform.position=p;
            }
            var heading=Y(g.heading)*Vector3.forward;
            var turn=Quaternion.LookRotation(Vector3.ProjectOnPlane(heading,g.groundNormal),g.groundNormal);
            g.go.transform.rotation=Quaternion.Slerp(g.go.transform.rotation,turn,1-Exp(-dt*13));
            return;
        }
        float ground=Height(next);
        next.y=Clamp(next.y+rise*dt*6.1f,Max(WaterY,ground)+.75f,Max(WaterY,ground)+KitRules67.ScoutHeight);
        if(!InTheatre(next,true))return;
        var delta=next-p;
        var d=delta.magnitude;
        if(d>.001f&&
            !Physics.SphereCast(p,.263f,delta/d,out _,d,Scenery,QueryTriggerInteraction.Ignore))
            g.go.transform.position=next;
        g.go.transform.rotation=Y(g.heading);
    }
    bool ToySweep(Vector3 from,Vector3 to){
        var d=to-from;float length=d.magnitude;
        return length<.001f||!Physics.BoxCast(from+Up(.237f),V(.289f,.179f,.289f),d/length,
            out _,Quaternion.identity,length,Scenery,QueryTriggerInteraction.Ignore);
    }
    bool TryToyStep(FieldItem g,Vector3 p,Vector3 next,out Vector3 floor){
        floor=p;var move=Flat(next-p);
        if(move.sqrMagnitude<.000001f)return false;
        if(!TraceGround(next,out var ground,.64f,.75f)||ground.normal.y<KitRules67.RoverSlopeNormal||
            Wet(ground.point)||!GroundZone(g.by.team,ground.point))return false;
        var hit=ground.point+Up(.026f);var facing=move.normalized;
        float climb=hit.y-p.y;
        bool incline=ground.normal.y<.80f&&Vector3.Dot(Flat(ground.normal),facing)<-.13f&&climb>.018f;
        if(incline){
            if(!KitRules67.RoverRise(climb,move.magnitude,true))return false;
            var mid=(p+hit)*.5f;
            if(!TraceGround(mid,out var middle,.38f,.45f)||
                Abs(middle.point.y-mid.y)>.17f||middle.normal.y<KitRules67.RoverSlopeNormal)return false;
            var q=Quaternion.LookRotation(Vector3.ProjectOnPlane(facing,ground.normal),ground.normal);
            var from=p+q*Up(.30f);var to=hit+q*Up(.30f);var delta=to-from;
            var box=V(.283f,.174f,.282f);
            if(Physics.BoxCast(from,box,delta.normalized,out _,q,delta.magnitude,Scenery,QueryTriggerInteraction.Ignore)||
               Physics.CheckBox(to,box,q,Scenery,QueryTriggerInteraction.Ignore))return false;
            floor=hit;g.groundNormal=ground.normal;return true;
        }
        // The nose may already be resting on the next tread while the
        // centre still sees the step below. Retain that physical contact
        // until the centre catches up, including the second and third rise.
        float reach=.289f*(Abs(facing.x)+Abs(facing.z))+.014f;
        if(KitFloor(g.by,next+facing*reach,out var nose,.447f,.73f)&&nose.y>hit.y+.059f)
            hit.y=nose.y;
        // Let the tail overhang one step on the way down. Never drag the
        // rear through the upper tread or drop over an unsupported cliff.
        if(hit.y<p.y-.055f&&KitFloor(g.by,next-facing*reach,out var tail,.447f,.73f)&&tail.y>hit.y+.055f)
            hit.y=tail.y;
        if(!KitRules67.RoverRise(hit.y-p.y,move.magnitude,false))return false;
        float y=Max(p.y,hit.y);
        var up=V(p.x,y,p.z);var across=V(hit.x,y,hit.z);
        if(!ToySweep(p,up)||!ToySweep(up,across)||!ToySweep(across,hit)||
           Physics.CheckBox(hit+Up(.237f),V(.289f,.179f,.289f),Quaternion.identity,Scenery,QueryTriggerInteraction.Ignore))return false;
        floor=hit;g.groundNormal=ground.normal;return true;
    }
    void LayGameMine(FieldItem rover){
        bool practice=PracticeSupply(rover.by);
        if(!practice&&rover.stock<=0){Advice("无人车的 3 颗地雷已用完");return;}
        var seed=KitPoint(rover)+Y(rover.heading)*XZ(0,-1.22f);
        if(!KitFloor(rover.by,seed,out var p)||!ClearMineCell(p)){Advice("这里不能放置地雷");return;}
        if(practice){
            FieldItem oldest=null;int active=0;
            foreach(var mine in devices)if(mine.by==rover.by&&mine.kind==KitMine&&!mine.gone&&mine.go){
                active++;if(oldest==null||mine.born<oldest.born)oldest=mine;
            }
            if(active>=KitRules67.MineStock)RemoveFieldItem(oldest);
        }else KitRules67.UseOnce(ref rover.stock);
        GroundKit(rover.by,KitMine,p,180);
        At("board",p,.36f);Notify("已放置地雷    /    剩余 "+(practice?"∞":rover.stock.ToString()),1.65f);
    }
    bool ClearMineCell(Vector3 p){
        foreach(var g in devices)if(g.kind==KitMine&&!g.gone&&g.go&&(KitPoint(g)-p).sqrMagnitude<2.25f)return false;
        return !Physics.CheckBox(p+Up(.19f),V(.226f,.104f,.259f),Quaternion.identity,Scenery|AllRigs);
    }
    void BotGameMine(Unit u){
        if(u!=player&&u.role==2&&u.fourStock>0&&KitUser(u)&&Time.time>=u.fourAt&&
            u.target!=null&&u.target.Live&&u.target.ride!=null&&u.target.ride.Land){
            u.fourAt=Time.time+5.5f;
            var seed=u.Pos+Y(u.yaw)*XZ(0,1.66f);
            if(KitFloor(u,seed,out var p)&&ClearMineCell(p)&&KitRules67.UseOnce(ref u.fourStock))
                GroundKit(u,KitMine,p,100);
        }
    }
    void ScoutToyClick(FieldItem scout,Vector3 eye,Vector3 direction){
        if(Time.time<scout.next)return;
        scout.next=Time.time+.31f;
        if(!Physics.Raycast(eye,direction,out var hit,138,Scenery|Versus(scout.by.team)|EnemyKits(scout.by.team),QueryTriggerInteraction.Ignore)||
            Occluded(eye,hit.point))return;
        var c=hit.collider;
        if(kitHits.TryGetValue(c,out var gadget)){
            if(gadget.by.team!=scout.by.team&&(gadget.kind==KitMine||gadget.kind==Probe)){
                if(gadget.kind==KitMine)TriggerGameMine(gadget);
                else{var p=KitPoint(gadget);RemoveFieldItem(gadget);ImpactFx(p,.96f,amber,false);}
                Sound("snap",.42f);Notify(gadget.kind==KitMine?"敌方地雷已引爆":"敌方探测器已引爆",1.34f);
            }
            return;
        }
        Unit target=null;
        if(people.TryGetValue(c,out var who))target=who;
        else if(motors.TryGetValue(c,out var r))target=r.driver??r.passenger??r.crew[2];
        if(target!=null&&target.Live&&target.team!=scout.by.team){
            Broadcast(target,8);remoteTags++;Sound("mark",.38f);Notify("无人机标记已共享",1.25f);
        }
    }
    void TriggerGameMine(FieldItem mine){
        if(mine.gone||!mine.go)return;
        var p=KitPoint(mine);RemoveFieldItem(mine);gameMinesTriggered++;
        Wave(mine.by,p,KitRules67.MineRadius,KitRules67.MineDamage,KitRules67.MinePush,true,amber,
            cause:new Strike(mine.by,ItemLabel(KitMine)));
    }
    bool KitHit(Collider hit,Unit source,float damage){
        if(!hit||!kitHits.TryGetValue(hit,out var g)||g.gone)return false;
        if(g.by.team!=source.team){
            g.hp=Max(0,g.hp-damage);
            if(g.hp<=0){
                if(g.kind==KitMine)TriggerGameMine(g);
                else {var p=KitPoint(g);RemoveFieldItem(g);ImpactFx(p,.82f,amber,false);}
            }
            if(source==player)PulseFeedback(source,RoundToInt(damage),false);
        }
        return true;
    }
    void VehicleMineTest(FieldItem g){
        if(Time.time<g.born+.66f)return;
        var p=KitPoint(g);
        foreach(var r in fleet){
            if(r.blocked||r.Parked||r.team==g.by.team||!r.Land||r.hp<=0||Abs(r.pos.y-p.y)>1.58f)continue;
            var crossing=ClosestFlat(p,r.motionStart,r.pos);
            if(Flat(p-crossing).sqrMagnitude>Max(1.28f,r.width*.62f)*Max(1.28f,r.width*.62f))continue;
            TriggerGameMine(g);return;
        }
    }
    void RemoteKitHUD(){
        Header();
        var g=kitView;int w=422;
        Box(px-w/2,112,w,32,ink,.85f);
        Bold(ItemLabel(g.kind)+"    /    遥控中",
            px,129,16,teal,1);
        if(kitZoom){Ring(px,py,85,1.4f,teal,.62f);Ring(px,py,107,1,ink,.65f);}
        Ring(px,py,14,1.7f,teal,.91f);Cross(px,py,4,teal);
        Box(px-w/2,H-102,w,51,ink,.89f);
        Bold(g.kind==Rover?"左键 焊枪  /  右键 放置地雷 "+(PracticeSupply(g.by)?"∞":g.stock+"/3")+"  /  E 退出":
            "左键 标记 / 引爆敌方装置  ·  右键 放大  ·  E 退出",px,H-85,15,paper,1);
        Bar(px-w/2+15,H-67,w-30,4,g.hp<20?coral:teal,g.hp/KitRules67.ToyHealth);
        Bold("设备 "+CeilToInt(g.hp)+" / 50",px,H-43,13,teal,1);
        if(Time.time<contactUntil&&g.kind==Rover)Bold(contact,px,195,17,teal,1);
        if(Time.time<noticeEnd)Bold(notice,px,167,15,gold,1);
    }
}
