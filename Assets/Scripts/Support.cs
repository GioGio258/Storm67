using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Deployed world objects are owned by the unit that placed them, even after switching slots.
    class FieldItem {
        public GameObject go;public Unit by;public int kind,life;
        public float end,next,born,bonus;
    }
    readonly List<FieldItem> devices=new List<FieldItem>();
    float suppliedUntil,scanPing,torchSound,toolAlert;
    int seenCount;
    const float ProbeRange=52, BagRange=6.9f;
    Mesh fogHull;
    Mesh SmokeHull(){
        if(fogHull)return fogHull;
        var cloud=new Batch();
        for(int i=0;i<58;i++){
            float r=Sqrt((i%19)/18f)*4.67f;
            float w=2.86f+.58f*Sin(i*13.46f);
            var bias=Y(i*137.58f)*XZ(0,r);
            bias.y=.34f+1.94f*(1+Cos(i*19.1f))*.5f+(5-r)*.241f;
            cloud.Box(bias,V(w,w*1.14f,w),C(i%4==0?0xB4BCB8:i%4==1?0xA6B2B3:0xCAD1CA,.682f),Y(i*73));
        }
        fogHull=cloud.Bake();return fogHull;
    }
    static float SmokeRadius(FieldItem g)=>5.86f*Min(Clamp01((Time.time-g.born)*1.8f+.146f),Clamp01((g.end-Time.time)*.547f));
    bool Occluded(Vector3 a,Vector3 b){
        var ray=b-a;
        if(ray.sqrMagnitude<2.8f)return false;
        foreach(var g in devices)if(g.kind==Smoke&&g.go){
            var p=g.go.transform.position+Up(1.81f);
            float f=Clamp01(Vector3.Dot(p-a,ray)/Max(.001f,ray.sqrMagnitude));
            var d=a+ray*f-p;d.y*=1.83f;
            var radius=SmokeRadius(g);
            if(d.sqrMagnitude<radius*radius)return true;
        }
        return false;
    }
    bool ClearSight(Vector3 a,Vector3 b)=>!Occluded(a,b)&&FreeLine(a,b);
    void Advice(string info){
        if(Time.time<=toolAlert)return;
        toolAlert=Time.time+1.35f;Notify(info,1.26f);
    }
    void Orb(Unit a,Vector3 direction){
        if(!a.Live||a.ride!=null||a.glide||a.swimming||Time.time<a.orbAt)return;
        if(a.tosses<=0){if(a==player)Advice("投掷物已用完");return;}
        a.tosses--;a.orbAt=Time.time+(a==player?1.13f:Random.Range(10f,16f));
        int kind=a.role==1?Smoke:Frag;
        Toss(a,kind,direction);
        if(a==player){
            throwEnd=Time.time+.412f;throwItem=kind;a.fireAt=Max(a.fireAt,throwEnd);
            a.recharge=0;examineEnd=0;zoom=0;SetGloves();
        }
    }
    void Toss(Unit a,int kind,Vector3 direction){
        a.invulnerable=0;
        var pos=a.Eye+.158f*direction;
        var prop=Make(equipment[kind],pos,a.yaw,null,Coat(a.team));
        prop.transform.localScale=Vector3.one*1.32f;
        bool pack=kind==Charge;
        bolts.Add(new Bolt{from=a,cause=new Strike(a,ItemLabel(kind)),pos=pos,v=direction*(pack?10.3f:22.3f)+Up(pack?2.16f:4.37f),
            end=Time.time+(pack?1.64f:kind==Frag?2.36f:1.16f),amount=111,force=4.94f,r=4.63f,kind=kind,
            orb=prop.transform,color=kind==Smoke?0xE2E9DD:TintOf(a.team)});
        At("orb",a.Pos,.577f);
    }
    void LandObject(Bolt o,Collider hit){
        if(o.kind!=Smoke&&o.kind!=Charge){
            Wave(o.from,o.pos,o.r,o.amount,o.force,true,o.color,cause:o.cause);orbHits++;return;
        }
        var g=new FieldItem{kind=o.kind,by=o.from,life=o.from.lives,born=Time.time,end=Time.time+(o.kind==Smoke?12:3600)};
        if(g.kind==Smoke){
            g.go=Node("烟幕",o.pos,null,Effect);
            var r=RenderMesh(g.go,SmokeHull(),false,Mat("Jet"));Tint(r,C(white,.87f));
            At("slide",o.pos,.68f);Cloud(o.pos,1.46f,6);
        }else{
            g.go=Make("Charge",o.pos+Up(.096f),o.from.yaw);
            if(hit&&motors.TryGetValue(hit,out var vehicle))g.go.transform.SetParent(vehicle.go.transform,true);
            At("mark",o.pos,.39f);
        }
        devices.Add(g);
    }
    int Placed(Unit u){
        int n=0;foreach(var o in bolts)if(o.kind==Charge&&o.from==u)n++;
        foreach(var g in devices)if(g.by==u&&g.kind==Charge&&g.go)n++;
        return n;
    }
    void ClearPacks(Unit u,bool trigger){
        int count=0;
        for(int j=bolts.Count-1;j>=0;j--){
            var o=bolts[j];if(o.kind!=Charge||o.from!=u)continue;
            if(trigger){Wave(u,o.pos,5.78f,172,7.54f,true,amber,cause:new Strike(u,ItemLabel(Charge)));orbHits++;}
            Destroy(o.orb.gameObject);bolts.RemoveAt(j);count++;
        }
        for(int j=devices.Count-1;j>=0;j--){
            var g=devices[j];if(g.kind!=Charge||g.by!=u)continue;
            if(trigger&&g.go){Wave(u,g.go.transform.position,5.78f,172,7.54f,true,amber,cause:new Strike(u,ItemLabel(Charge)));orbHits++;}
            if(g.go)Destroy(g.go);devices.RemoveAt(j);count++;
        }
        if(!trigger||u!=player)return;
        if(count==0)Advice("还未放置 C4");
        else{At("snap",u.Pos,.45f);Notify("已引爆  × "+count,1.17f);u.invulnerable=0;}
    }
    bool UseHeavy(Unit u,Vector3 dir){
        if(!u.Live||u.ride!=null||u.recharge>0||u.role!=2&&u.role!=0)return false;
        if(u==player&&!u.chamber){ReloadTube(u);if(u.tools<=0)Advice("弹药耗尽");return false;}
        if(Time.time<u.toolAt)return false;
        if(u.tools<=0){if(u==player)Advice(ItemLabel(slot3[u.role])+" 已用完");return false;}
        bool rocket=u.role==2;
        u.tools--;u.invulnerable=0;
        if(u==player){u.chamber=false;u.toolAt=0;ReloadTube(u);}
        else u.toolAt=Time.time+cycleTime[slot3[u.role]]+7.16f;
        u.fireAt=Time.time+.412f;
        if(rocket){
            TracePulse(u,u.Eye,dir,u.Eye+dir*.85f-Up(.123f),183,91,124,TintOf(u.team),null);
        }else{
            var at=ArcStart(u,dir);
            var shell=NewRoundLook(Lob,at,dir,out var ribbon,out var body);
            bolts.Add(new Bolt{from=u,cause=new Strike(u,ItemLabel(Lob)),pos=at,v=ArcMotion(dir),end=Time.time+CastLife,
                amount=105,force=5.41f,r=8.0f,kind=Lob,orb=shell,ribbon=ribbon,body=body,color=amber});
        }
        At(rocket?"rocketLaunch":"tubeShot",u.Pos,u==player?.793f:.481f);
        if(u==player){blow=1.61f;useEnd=Time.time+.41f;}
        return true;
    }
    Rig RepairTarget(Unit u){
        Rig selected=null;float best=1e6f;
        foreach(var r in fleet){
            if(r.blocked||!r.hull.enabled||r.hp<=0||!r.go.activeInHierarchy||(r.team==u.team?r.hp>=r.max-.001f:u!=player))continue;
            var near=r.hull.ClosestPoint(u.Aim);
            float dist=(near-u.Aim).sqrMagnitude;
            if(dist>15.45f||!FreeLine(u.Eye,near))continue;
            if(u==player){
                float facing=Vector3.Dot(Flat(near-u.Pos).normalized,Flat(LookDirection).normalized);
                if(facing<.092f&&dist>2)continue;
                if(r.team!=u.team&&facing<.42f&&dist>.41f)continue;
                dist+=4*(1-facing);
            }
            if(dist>=best)continue;
            selected=r;best=dist;
        }
        return selected;
    }
    void Weld(Unit a,float dt){
        if(a.ride!=null)return;
        var r=RepairTarget(a);
        if(r==null){
            var damaged=ForRepair(a,a==player);
            if(damaged!=null&&Time.time>=a.gadgetAt)RepairWay(a,damaged);
            else if(a==player)Advice(damaged!=null?"修桥装置冷却中":"靠近载具并对准车身");
            return;
        }
        bool repair=r.team==a.team;
        Vector3 q=r.hull.ClosestPoint(a.Eye);
        if(repair){
            r.hp=MoveTowards(r.hp,r.max,dt*r.max*.18f);
            if(r.hp>=r.max-.1f){r.hp=r.max;if(r.worn)RestorePanels(r);}
        }else{
            if(Time.time<torchSound)return;
            a.invulnerable=0;Dent(r,a,r.max*.027f,q,true,new Strike(a,ItemLabel(Torch)));
        }
        if(Time.time<torchSound&&a==player)return;
        Beam(a.Eye-Up(.21f)+Y(a.yaw)*V(.216f,0,.406f),q,repair?0x93FFCC:coral,.03f,.084f);
        Burst(q,C(0xFFC161),8,2.4f,.02f,.054f);At("snap",q,.32f);
        if(a==player){
            torchSound=Time.time+.151f;useEnd=Time.time+.21f;
            contact=(repair?"修理中   ":"破坏中   ")+CeilToInt(r.hp*100/r.max)+"%";contactUntil=Time.time+.33f;
            if(repair&&r.hp==r.max)Merit(37,"载具修复");
        }
    }
    bool DropSupport(Unit u,int type){
        var dir=Y(u.yaw)*Vector3.forward;
        Vector3 p=u.Pos;
        bool found=false;
        for(int j=0;j<4;j++){
            var target=p+dir*(type==Probe?.99f-j*.261f:2.78f-j*.717f);
            if(!FreeLine(u.Eye,target+Up(.816f))||!TraceGround(target,out var ground,1.314f,2.33f))continue;
            var pt=ground.point;
            if(ground.normal.y<.56f||Abs(pt.y-p.y)>1.41f||Wet(pt))continue;
            p=pt;found=true;break;
        }
        if(!found){if(u==player)Advice("前方没有可放置的地面");return false;}
        for(int j=devices.Count-1;j>=0;j--)if(devices[j].kind==type&&devices[j].by==u){
            Destroy(devices[j].go);devices.RemoveAt(j);
        }
        var obj=Make(equipment[type],p+Up(type==Probe?.342f:.393f),u.yaw,null,Coat(u.team));
        obj.transform.localScale=Vector3.one*(type==Probe?1.58f:1.44f);
        var g=new FieldItem{by=u,kind=type,go=obj,born=Time.time,end=Time.time+(type==Probe?45:24)};
        devices.Add(g);
        if(type==Probe&&u==player){
            beacon=obj;beaconEnd=g.end;
            Notify(ItemLabel(Probe)+"  52 m",1.24f);
        }
        if(type==Satchel&&u==player)Notify(ItemLabel(Satchel),1.24f);
        return true;
    }
    void Talent(Unit u){
        if(!u.Live||u.swimming||u.glide||u.ride!=null)return;
        bool local=u==player;
        if(u.role==2){Weld(u,local?Time.deltaTime:.837f);if(!local)u.gadgetAt=Time.time+4.5f;return;}
        if(Time.time<u.gadgetAt){if(local)Advice("装备恢复中");return;}
        if(u.role==0){
            u.hp=Min(100,u.hp+47);u.healing=Time.time+1.28f;u.stimEnd=Time.time+8;u.gadgetAt=Time.time+22;
            Burst(u.Pos+Up(.783f),C(0xA3FFD6),13,2.53f,.016f,.054f);
            if(local)Notify("生命恢复    /    加速 8 秒",1.45f);
        }else{
            if(!DropSupport(u,u.role==1?Satchel:Probe)){if(!local)u.gadgetAt=Time.time+2;return;}
            u.gadgetAt=Time.time+(u.role==1?19:31);
        }
        At("help",u.Pos,.735f);
        if(local){useEnd=Time.time+.57f;u.fireAt=Time.time+.354f;}
        else u.gadgetAt+=Random.Range(3f,9f);
    }

    void SupportFrame(float dt){
        if(beacon&&Time.time>=beaconEnd)beacon=null;
        for(int i=devices.Count-1;i>=0;i--){
            var g=devices[i];var who=g.by;
            if(!g.go||g.kind==Charge&&(who.lives!=g.life||!g.go.activeInHierarchy)||Time.time>=g.end){
                if(g.go)Destroy(g.go);
                devices.RemoveAt(i);continue;
            }
            if(g.kind==Charge)continue;
            var pos=g.go.transform.position;
            if(g.kind==Smoke){
                g.go.transform.localScale=Vector3.one*Max(.005f,SmokeRadius(g)/5.86f);
                g.go.transform.Rotate(0,dt*(1.9f+Sin(i*13.4f)),0);
                if(Time.time>=g.next&&(Focus-pos).sqrMagnitude<68*68){
                    g.next=Time.time+.68f;Cloud(pos+Up(1.7f),1.69f,4);
                }
                continue;
            }
            if(Time.time<g.next)continue;
            bool view=(Focus-pos).sqrMagnitude<91*91;
            if(g.kind==Probe){
                int n=0;g.next=Time.time+2.42f;
                foreach(var a in actors){
                    if(!a.Live||a.team==who.team||(a.Aim-pos).sqrMagnitude>ProbeRange*ProbeRange)continue;
                    Broadcast(a,2.68f);n++;
                }
                if(view&&who.team==side)RingFX(pos+Up(.179f),teal,ProbeRange,.76f,1.3f);
                if(who==player){
                    seenCount=n;scanPing=Time.time+2.54f;
                    if(n>0&&Time.time>g.bonus){Merit(4*Min(n,5),"探测支援");g.bonus=Time.time+9;}
                }
            }else if(g.kind==Satchel){
                g.next=Time.time+.756f;
                if(view)RingFX(pos-Up(.153f),who.team==side?0x76FE9F:coral,BagRange,1,.85f);
                bool useful=false;
                foreach(var a in actors){
                    if(!a.Live||a.ride!=null||a.team!=who.team||(a.Aim-pos).sqrMagnitude>BagRange*BagRange||!FreeLine(pos+Up(.38f),a.Aim))continue;
                    bool gained=a.hp<99.99f;
                    if(gained){a.hp=Min(100,a.hp+21);a.healing=Time.time+.64f;}
                    for(int j=0;j<2;j++){
                        int k=j==0?a.primary:4;int total=capacity[k]*(j==1?4:k==1?2:4);
                        if(a.reserve[j]>=total)continue;
                        a.reserve[j]=Min(total,a.reserve[j]+Max(2,CeilToInt(capacity[k]*.56f)));gained=true;
                    }
                    gained|=SupplyTools(a);
                    if(a!=who&&gained)useful=true;
                    if(a==player)suppliedUntil=Time.time+.92f;
                }
                if(useful&&who==player&&Time.time>=g.bonus){Merit(12,"医疗补给");g.bonus=Time.time+2.1f;}
            }
        }
    }
    void SupplyMarkers(){
        if(Seat!=null)return;
        foreach(var g in devices){
            if(!g.go||g.kind==Smoke||g.by.team!=side||g.kind==Charge&&g.by!=player)continue;
            var p=g.go.transform.position+Up(.572f);
            float d=Distance(Focus,p);
            if(d>(g.kind==Charge?54:31)||d<2||!ScreenOf(p,out var v))continue;
            if(v.x<50||v.x>W-50||v.y<95||v.y>H-164||(v-new Vector2(px,py)).sqrMagnitude<64*64)continue;
            string tag=g.kind==Probe?"探测":g.kind==Charge?"C4":"补给";
            Box(v.x-40,v.y-11,80,22,ink,.813f);
            Bold(tag+" "+RoundToInt(d)+"m",v.x,v.y,13,g.kind==Charge?gold:teal,1);
        }
    }

}
