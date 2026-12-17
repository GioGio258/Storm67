using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Snapshot attribution on release. The pilot can change seats and a grenadier
    // can switch weapons, die or respawn before the projectile actually lands.
    readonly struct Strike {
        public readonly string method;
        public readonly int life,role;
        public readonly Vector3 origin;
        public readonly Rig vehicle;
        public Strike(Unit by,string name,Rig rig=null){
            method=name;life=by!=null?by.lives:0;role=by!=null?by.role:-1;
            origin=by==null?default:by.Aim;vehicle=rig;
        }
    }
    static Strike ShotOrigin(Unit a,Rig r,int id){
        if(r==null)return new Strike(a,ItemLabel(id==91?Rocket:id));
        var mode=id==90?MountMode.Cannon:id==92?(r.Wing?MountMode.WingAuto:MountMode.Auto):MountMode.Belt;
        return new Strike(a,MountLabel(r,mode),r);
    }
    static Strike LaunchOrigin(Unit by,Rig r,int kind){
        MountMode mode=kind==PodType?MountMode.Cluster:kind==TrackedType?MountMode.Tracker:
            kind==TeleType?MountMode.Television:kind==LobType?MountMode.Lobber:
            kind==DeckType?MountMode.Mortar:kind==CursorType?MountMode.Cursor:MountMode.WingDrop;
        return new Strike(by,MountLabel(r,mode),r);
    }
    sealed class DamageLine {
        public string name,method;
        public int hits;
        public float damage,stamp;
    }
    readonly List<DamageLine> received=new List<DamageLine>(8);
    Rig reportedHull;
    float finisherDamage,engagementDistance;
    string killingRole;
    int damageScroll;
    // Only record real health removed after armour, difficulty and overkill.
    // A destroyed vehicle's passengers receive a synthetic fatal event, which
    // must not duplicate the damage inflicted on their vehicle.
    void RecordLoss(Unit by,Strike hit,float before,float after,Rig hull=null){
        if(after>=before)return;
        if(hull!=reportedHull||before>=(hull!=null?hull.max:100)-.0001f)received.Clear();
        reportedHull=hull;
        string name=by==null?"环境":by.call;
        string method=hit.method??(by==null?"意外损伤":ItemLabel(by.Spell));
        DamageLine entry=null;
        for(int i=received.Count-1;i>=0;i--){
            var row=received[i];
            if(Time.time-row.stamp>12)received.RemoveAt(i);
            else if(row.method==method&&row.name==name){entry=row;received.RemoveAt(i);}
        }
        if(entry==null)entry=new DamageLine{name=name,method=method};
        entry.hits++;entry.stamp=Time.time;entry.damage+=before-after;
        received.Insert(0,entry);
        if(after<=0)finisherDamage=before-after;
    }
    void BeginReport(Unit by,Strike hit){
        damageScroll=0;
        killingRole=by==null?"环境":hit.vehicle!=null?VehicleKind(hit.vehicle):roles[hit.method==null?by.role:hit.role]+"兵";
        var at=hit.method==null&&by!=null?by.Aim:hit.origin;
        engagementDistance=by==null?0:Vector3.Distance(at,reportedHull==null?player.Aim:reportedHull.pos);
        StartFocus(by,hit);
    }
    static string VehicleKind(Rig r)=>r.Wing?"固定翼":r.Rotor?"武装直升机":r.Heavy?"主战坦克":r.Boat?"巡逻艇":"装甲车";
    static string LossText(float value)=>value<.05f?"<0.1":value.ToString("0.#");
    void InjuryPanel(){
        if(received.Count==0)return;
        const int hot=0xFF5965;
        float elapsedDown=Time.time-fellAt;
        int count=Min(received.Count,4);
        float w=392,h=146+count*43,x=W-w-27+(1-SmoothStep(0,1,elapsedDown*4))*32,y=H-h-32;
        int pages=Max(1,CeilToInt((received.Count-1)/3f));
        if(pages>1)damageScroll=FloorToInt(elapsedDown/2.2f)%pages;
        Box(x+3,y+5,w,h,ink,.32f);Box(x,y,w,h,0x09171D,.959f);
        Box(x,y,4,49,hot);Gradient(x+4,y,w-4,49,0x64272D,.52f,.085f);
        // Red crosshair on the title strip echoes the marker over the killer.
        float cx=x+29,cy=y+25;
        for(int k=0;k<4;k++){
            float dx=Cos(k*PI*.5f),dy=Sin(k*PI*.5f);
            Line(cx+dx*4,cy+dy*4,cx+dx*11,cy+dy*11,2.4f,hot);
        }
        Box(cx-2,cy-2,4,4,hot);
        Bold(reportedHull==null?"击杀报告":"载具被摧毁",x+52,y+25,20,paper);
        string range=engagementDistance>0?"   /   "+RoundToInt(engagementDistance)+" m":"";
        Bold(killingRole+range,x+w-17,y+25,15,hot,2);
        Box(x+16,y+49,w-32,1,muted,.25f);
        Text("攻击者",x+21,y+69,14,muted,true);
        Text("攻击方式",x+126,y+69,14,muted,true);
        Text("攻击伤害",x+w-20,y+69,14,muted,true,2);
        float sum=0;int hits=0;
        foreach(var row in received){sum+=row.damage;hits+=row.hits;}
        for(int k=0;k<count;k++){
            int index=k==0?0:k+damageScroll*3;
            if(index>=received.Count)break;
            var row=received[index];float sy=y+86+k*43;
            int tint=k==0?hot:muted;
            if(k==0){Box(x+12,sy,w-24,40,0x593337,.53f);Box(x+12,sy,3,40,hot);}
            Bold(row.name,x+22,sy+19,17,k==0?hot:paper);
            if(k==0){Box(x+76,sy+10,33,19,hot);Bold("致命",x+92,sy+19,12,ink,1);}
            Text(row.method,x+126,sy+19,16,paper,true);
            if(row.hits>1)Text("×"+row.hits,x+w-94,sy+19,13,muted,true,2);
            Bold(LossText(row.damage),x+w-20,sy+19,19,k==0?hot:paper,2);
            Box(x+21,sy+37,w-42,2,0x253941);
            Box(x+21,sy+37,(w-42)*row.damage/Max(.01f,sum),2,tint,.84f);
        }
        float bottom=y+h-30;
        Box(x+16,bottom-21,w-32,1,muted,.25f);
        Text(pages>1?"记录  "+(damageScroll+1)+" / "+pages:hits+" 次命中",x+21,bottom+2,14,muted,true);
        Text("最后一击  "+LossText(finisherDamage),x+126,bottom+2,14,muted,true);
        Bold("合计  "+LossText(sum),x+w-20,bottom+2,16,paper,2);
    }
}
