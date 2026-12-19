using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Seat state belongs to the vehicle. Leaving or swapping seats never restores the magazine.
    static Transform FitGunner(Transform host,int type){
        bool aircraft=type==2,tank=type==1,boat=type==3&&arena==0;
        if(boat)return host.Find("twins");
        var pos=aircraft?V(-1.415f,1.547f,1.003f):tank?V(-.623f,2.851f,.116f):
            V(-.57f,2.398f,-.771f);
        var socket=Node("乘员席",pos,host).transform;
        if(!tank&&!aircraft)return socket;
        var batch=new Batch();
        batch.B(0,-.249f,0,.129f,.441f,.139f,metal);
        batch.B(0,-.434f,0,.28f,.106f,.247f,dark);
        batch.B(0,-.091f,0,.184f,.125f,.212f,dark);
        batch.Place("摇架",default,true,socket);
        var model=Make(aircraft?"Rotary":"Mount",default,0,socket);
        model.transform.localScale=Vector3.one*(tank?.89f:.77f);
        return model.transform;
    }
    const float BurstInterval=.157f,BurstRise=.126f/3f,BurstCooling=.332f/3f;
    void DetachOutside(Unit u){
        var r=u.ride;bool driver=u.Driver;
        Disengage(r,u);r.crew[u.seat]=null;u.ride=null;u.seat=0;
        if(driver){
            r.unmanned=Time.time;r.crewReady=Time.time+CrewDelay;
            for(int j=1;j<3;j++)if(r.crew[j]!=null){Disengage(r,r.crew[j]);r.crew[0]=r.crew[j];r.crew[j]=null;r.driver.seat=0;break;}
        }
        if(r.Empty&&!InPlay(r.team,r.pos,r)){
            r.blocked=true;r.respawn=Time.time+5;r.go.SetActive(false);
        }
        cockpit=false;ClearCabin();nearby=null;
    }
    void BuildServices(){
        foreach(var g in garages){
            var p=Mark(g);
            var depot=Node("载具补给站",p);depot.transform.rotation=Y(g[2]);
            int team=(int)g[3];
            int paint=team==2?teal:TintOf(team);
            {
                var box=Make("Depot",Up(.091f),0,depot.transform);
                box.transform.localScale=Vector3.one*1.24f;
            }
            var b=new Batch();b.B(0,.045f,0,2.77f,.09f,2.55f,dark);
            for(int a=-1;a<=1;a+=2){
                b.B(1.235f*a,.447f,1.076f,.17f,.871f,.17f,metal);
                b.B(1.235f*a,.765f,1.076f,.18f,.128f,.18f,amber);
                for(int n=-2;n<=2;n++)b.B(1.24f*a,.098f,.399f*n,.147f,.031f,.247f,amber);
            }
            b.B(0,1.589f,-1.052f,.129f,3.126f,.139f,metal);
            b.B(0,2.866f,-1.052f,1.54f,1.068f,.18f,dark);
            b.B(0,2.41f,-1.052f,1.55f,.13f,.201f,paint,.12f);
            b.B(0,2.95f,-1.052f,.177f,.574f,.21f,paint,.12f);
            b.B(0,2.95f,-1.052f,.614f,.167f,.21f,paint,.12f);
            TeamSurface(b.Place("维修灯",default,true,depot.transform),team);
            Solid(depot,Up(.831f),V(2.61f,1.65f,2.38f));
            b.Reset();
            for(int j=0;j<52;j++){
                var turn=Y(j*(360f/52));var at=turn*XZ(0,ServiceRadius);
                at.y=Height(p+at)-p.y+.096f;
                b.Box(at,V(.724f,.053f,.134f),C(paint,.129f),turn);
            }
            TeamSurface(b.Place("补给范围",p,false),team);
        }
    }
    const float ServiceRadius=13.2f;
    static bool StationAllows(float[] g,int team)=>g[3]>1||g[3]==team;
    static float StationRange(Rig r)=>ServiceRadius*(r.Empty||r.Air?2f:1f);
    bool BaseService67(int team,Vector3 p)=>Distance(p,Assault?RoadBase(team):ShoreHQ(team))<=ServiceRadius;
    bool InGarage(Rig r){
        if(r.Air)return !r.Parked&&Distance(AirCenter(r.team),r.pos)<=AirRange(r.team);
        if(r.Land&&BaseService67(r.team,r.pos))return true;
        foreach(var g in garages)if(StationAllows(g,r.team)){
            var at=Mark(g);
            if(Distance(at,r.pos)<=StationRange(r))return true;
        }
        return false;
    }
    void GarageTick(Rig r,float dt){
        bool supplied=InGarage(r);
        if(!r.serviced&&supplied&&r==Seat)Sound("supply",.34f);
        r.serviced=supplied;
        if(r.reloadNoise>0&&Time.time>=r.reloadNoise){
            r.reloadNoise=0;At(r.Heavy?"reloadTank":"reloadAuto",r.pos,r==Seat?.47f:.18f);
        }
        ServicePools(r,dt);
    }
    void DepotChart(float x,float y,float zoom,Vector3 center,float w,float h,bool mini){
        foreach(var g in garages){
            if(!StationAllows(g,side)||!mini&&g[3]<2)continue;
            var at=ChartPoint(Mark(g),x,y,zoom,center);
            if(Abs(at.x-x)>w*.5f-9||Abs(at.y-y)>h*.5f-9)continue;
            float s=mini?5:7;
            Box(at.x-s-2,at.y-s-2,s*2+4,s*2+4,ink,.96f);
            Cross(at.x,at.y,s,teal);
        }
    }
    void DepotSigns(){
        foreach(var g in garages){
            if(!StationAllows(g,side))continue;
            var pos=Mark(g);
            float dist=Distance(pos,Focus);
            if(dist>(Seat==null?32:128)||dist<5||!ScreenOf(pos+Up(4.86f),out var point))continue;
            if(point.y<114||point.y>H-168||CoversVehicleSight(point,54,13))continue;
            Box(point.x-53,point.y-12,106,24,ink,.83f);
            Bold("载具站  "+RoundToInt(dist)+"m",point.x,point.y,13,teal,1);
        }
    }
    // A land craft touching a shore can always reverse. If a bridge falls below it, it stalls.
    static float DepthAt(Vector3 p)=>arena==0?Max(0,WaterY-Height(p)):0;
    bool ShoreStep(Rig r,Vector3 prev,float dt){
        float depth=DepthAt(r.pos);
        float maxDepth=r.Heavy?1.32f:1.04f;
        bool first=Time.time>r.deepUntil;
        if(depth>maxDepth){
            float oldDepth=DepthAt(prev);
            if(oldDepth<=maxDepth||depth>=oldDepth-.0001f){
                r.pos=prev;
                r.speed=0;r.slip=0;r.reverse=Time.time+.675f;
                if(oldDepth>maxDepth){
                    r.pos.y=MoveTowards(prev.y,WaterY-.411f,dt*4.9f);
                    r.yVel=0;
                }
                r.deepUntil=Time.time+.73f;
                if(first){Splash(r.pos,6);if(Seat==r)Notify("前方深水",1.3f);}
                return true;
            }
        }
        if(depth>.032f){
            r.speed=MoveTowards(r.speed,0,dt*Min(9,depth*8));
            r.wadeUntil=Time.time+.18f;
            if(Abs(r.speed)>1.3f&&Time.time>=r.sensor){
                r.sensor=Time.time+.157f;
                var surface=r.pos;surface.y=WaterY;
                Ripple(surface,2.75f);
                if(Distance(Focus,r.pos)<82)Splash(surface,Min(7,Abs(r.speed)*.43f));
            }
        }
        return false;
    }
    // Preserve fractional frame time for held inputs, without catching up on skipped shots.
    static float NextBeat(float deadline,float interval){
        float lag=Time.time-deadline;
        return Time.time+interval-(lag>=0&&lag<=Min(interval*.86f,Time.deltaTime*1.12f)?lag:0);
    }
    static float GunInterval(Rig r)=>r.Heavy?.24f:.11f;
    static float GunPower(Rig r)=>(r.Heavy?50f:34f)*r.altScale;
    static void AddBurstHeat(Rig r,float interval){
        r.heat=Min(1,r.heat+BurstRise*(interval/BurstInterval));
        if(r.heat>.999f)r.cooldown=Time.time+2.42f;
    }
    static void Vent(Rig r,float dt){
        r.heat=Max(0,r.heat-dt*r.coolScale*(Time.time<r.cooldown?.431f:BurstCooling));
    }
    void CrewBurst(Unit u,Rig r,Vector3 p,Vector3 dir,bool local){
        if(Time.time<r.load||Time.time<r.cooldown)return;
        float interval=GunInterval(r);
        r.load=NextBeat(r.load,interval);
        TracePulse(u,p,dir,p+dir*.655f,183,1,GunPower(r),TintOf(r.team),r);
        At("beltFire",p,local?.722f:.353f);
        AddBurstHeat(r,interval);
        if(local){blow=.61f;Jolt(p,.038f);}
        else botShots++;
    }
    static float RegularVsRig(Rig r,float damage)=>r.Air?Min(2.13f,damage*.038f):0;
    void FireMain(Rig r,Unit who,Vector3 p,Vector3 dir,bool local){
        if(Time.time<r.shotAt||r.shells<=0)return;
        r.shells--;r.shotAt=Time.time+r.period;r.reloadNoise=r.shotAt-.28f;
        if(!local)dir=(dir+Random.insideUnitSphere*Random.Range(.01f,.058f)).normalized;
        float power=(r.Heavy?112:r.Boat?74:r.Air?66:72)*(local?1:.66f)*r.mainScale;
        TracePulse(who,p,dir,p+dir*(r.Heavy?2.416f:1.113f),243,90,power,TintOf(r.team),r);
        At(r.Heavy?"tankShot":r.Boat&&fx.ContainsKey("boatGun")?"boatGun":"heavy",p,local?.892f:.518f);r.sway=1;
        if(local){blow=r.Heavy?2.2f:1.28f;Jolt(p,r.Heavy?.223f:.11f);}
        else botShots++;
    }
    void CrewHUD(Rig r,float x,float y){
        int n=player.seat;
        var mode=Mounted(r,n);
        var b=r.bay;
        bool linked=InLink;
        Bold(vehicles[r.type]+"  /  "+(n+1)+"  "+SeatTitle(r,n),x,y+13,17);
        Bold(RoundToInt(r.Speed*3.6f)+" km/h",x+283,y+13,17,teal,2);
        if(mode==MountMode.Transport){
            Box(x,y+33,284,46,ink,.68f);
            Bold(vr?"运输席    右握把换座":"运输席    F1 驾驶    F 换座",x+11,y+56,15,teal);
        }else{
            bool both=n==0||r.Air;
            void Slot(float sx,float width,int key,string name,bool on){
                Box(sx,y+32,width,25,on?teal:ink,on?.96f:.76f);
                Bold(key+"  "+name,sx+7,y+44,width<100||name.Length>=10?13:14,on?ink:muted);
            }
            int pick=n==0?b.driverKit:b.secondKit;
            if(r.Wing){
                Slot(x,86,1,WeaponLabel(r,0,0),pick==0);
                Slot(x+90,94,2,WeaponLabel(r,0,1),pick==1);
                Slot(x+188,96,3,WeaponLabel(r,0,2),pick==2);
            }else{
                Slot(x,both?139:284,1,WeaponLabel(r,n,0),pick==0);
                if(both)Slot(x+145,139,2,WeaponLabel(r,n,1),pick==1);
            }
            if(mode==MountMode.Auto||mode==MountMode.Belt||mode==MountMode.WingAuto){
                Bold(Time.time<r.cooldown?"过热":"热量",x,y+75,14,r.heat>.78f?coral:muted);
                Bar(x+65,y+72,219,6,r.heat>.78f?coral:gold,r.heat);
            }else{
                float deadline=r.shotAt,duration=r.period,progress=r.supply;
                int count=r.shells,max=r.maxShells;
                if(mode==MountMode.WingDrop){
                    deadline=0;duration=1;count=b.drop;max=1;progress=0;
                }else if(mode==MountMode.Lobber||mode==MountMode.Mortar){
                    deadline=b.auxAt;duration=SidePeriod(r);count=b.auxiliary;max=SideStock(r);progress=b.auxFill;
                }else if(mode==MountMode.Tracker||mode==MountMode.Cursor){
                    deadline=b.seekAt;duration=2.3f*r.reloadScale;count=b.seek;max=2;progress=b.seekFill;
                }else if(mode==MountMode.Television){
                    deadline=b.teleAt;duration=5.25f*r.reloadScale;count=b.tele;max=1;progress=b.teleFill;
                }
                float left=Max(0,deadline-Time.time);
                string state=linked?"传输":mode==MountMode.Cursor&&b.cursor!=null?"引导":count==0?(mode==MountMode.WingDrop?"返航":"补充"):left>0?"装填 "+left.ToString("F1")+"s":"就绪";
                Bold(state,x,y+75,14,linked?teal:left>0||count<=0?gold:teal);
                Bar(x+91,y+72,119,6,count==0?teal:gold,count==0?progress:1-left/duration);
                if(count>0&&count<max)Bar(x+91,y+80,119,2,teal,progress);
                Bold(count+" / "+max,x+283,y+75,15,paper,2);
            }
        }
        bool heal=r.hp<r.max&&Time.time-r.lastHit>(r.serviced?1.5f:6);
        Bold(heal?"修复":"耐久",x,y+102,14,heal?teal:muted);
        Bar(x+64,y+99,153,7,r.hp<.35f*r.max?coral:teal,r.hp/r.max);
        Bold(CeilToInt(r.hp*100/r.max)+"%",x+284,y+102,15,paper,2);
        Text(vr?(player.Driver?(r.Air?"B 离开     A 上升     按右杆 下降":"B 离开     A 制动     按左杆 加速"):"B 离开    右握把 换座"):player.Driver?"E 离开   V 视角   "+(r.Air?"空格/Ctrl 升降":"Shift 加速   空格 制动"):(r.driver==null?"E 离开   V 视角   F1 驾驶":"E 离开   V 视角   Q 指令"),x,y+128,14);
        if(!linked&&(r.serviced||Time.time<r.deepUntil||Time.time<r.wadeUntil)){
            var text=Time.time<r.deepUntil?"深水":r.serviced?
                r.hp==r.max&&StoresFull(r)?"补给完成":r.Air?"空勤基地  补给中":"补给站":"涉水";
            Box(px-158,py+156,316,32,ink,.846f);Bold(text,px,py+172,15,r.serviced?teal:gold,1);
        }
    }
    void Bracket(float x,float y,float size,float len,int paint,float weight=2.07f){
        for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
            float u=x+i*size,v=y+j*size;
            Line(u,v,u-i*len,v,weight,paint);
            Line(u,v,u,v-j*len,weight,paint);
        }
    }
}
