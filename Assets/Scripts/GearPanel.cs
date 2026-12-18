using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    string GearHint(){
        var hint=GearControl();
        if(!vr||hint.Length==0)return hint;
        if(hint.StartsWith("3/4"))return "按左握把查看快捷键";
        return hint.Replace("左键","右扳机").Replace("右键","左扳机").Replace("E ","B ")
              .Replace("F 换座","右握换座").Replace("WASD","左杆").Replace("空格","A").Replace("I ","左握+右杆 ");
    }
    string GearControl(){
        var v=player;int k=v.Spell;
        if(v.cable!=null)return v.cable.line.crossing?(vr?"开火可用    E 反向    空格 跳离":"右键开镜  ·  1/2 / 滚轮切枪  ·  E 反向"):"E 反向    空格 跳离";
        if(nearbyCable!=null)return "E "+nearbyCable.Action(nearbyTop);
        if(v.swimming)return vr?"右摇杆按下潜水    空格 上浮    仅副武器 / 刀":
            "Ctrl 潜水    空格 上浮 / 上岸    仅副武器 / 刀";
        if(v.glide)return "WASD 滑翔    空格 降落";
        if(Reviewing)return "I 收起";
        if(k==Pads){
            if(pads.Full)return aiding!=null?"满电  ·  左键救起 "+aiding.call+"（100）":"满电  ·  左键放电";
            if(HelpFraction>0)return "充电中  ·  松开左键放电";
            return aiding!=null?"点按左键救起 "+aiding.call+"（50）  /  长按充电":"点按左键放电  /  长按预充";
        }
        if(k==Torch){var r=RepairTarget(player);if(r!=null)return r.team==side?"左键 修理":"左键 破坏";}
        if(k==Torch&&ForRepair(player)!=null)return "左键 修复桥面";
        if(nearby==null&&!vr&&NearbySiteDoor(v)!=null)return "E  开关门";
        if(nearby!=null)return "E "+vehicles[nearby.type]+(nearby.Wing?"":"    F 换座");
        if(k==Charge)return "右键 丢出    左键 引爆    "+Placed(v);
        if(k==Relay)return "左键 放置信标   /   小队可部署";
        if(k==SmokeRound)return "左键 发射烟幕   /   剩余 "+(PracticeSupply(v)?"∞":v.fourStock+"/3");
        if(k==Rover||k==ScoutToy)return "左键 部署 / 接管"+(k==Rover?"无人车":"无人机");
        if(k==Torch)return "左键 修理友方载具 / 伤害敌人";
        if(k==Stim||k==Probe)return "左键 使用";
        if(k==Knife)return "左键 挥刀    I 检视";
        if(Launcher(k))return v.recharge>0?"":!PracticeSupply(v)&&v.tools==0?"弹药耗尽":aiming?"":"右键 开镜";
        if(!walking&&v.lives==1&&elapsed<18&&(vr||!GlassView))return "3/4 装备    长按 X 特殊配备    G 投掷";
        return "";
    }
    void InventoryTile(float x,float y,float w,string hotkey,int k,bool sel,int left,float next){
        int shade=sel?gold:paper;
        bool ready=Time.time>=next&&left!=0;
        Box(x,y,w,42,ink,.89f);
        Box(x,y,w,2,sel?gold:mid);
        Box(x+6,y+11,19,21,sel?gold:mid);
        Bold(hotkey,x+15,y+21,13,sel?ink:paper,1);
        string name=GearShort(k);
        Bold(name,x+30,y+14,k>=FirearmCount?11.5f:13,sel?gold:ready?paper:muted);
        string hint=!ready&&left!=0?Max(0,next-Time.time).ToString("F1")+"s":left==-2?"∞":left<0?"就绪":"× "+left;
        Bold(hint,x+30,y+30,12,ready?teal:left==0?coral:muted);
    }
    void PersonalHUD(float x,float y){
        var v=player;int k=v.Spell;
        int role=v.role;
        RoleGlyph(role,x+11,y+20,10,TintOf(side));
        Bold(k==4?ItemLabel(k):roles[role]+"  /  "+ItemLabel(k),x+34,y+19,k==4?15:17);
        if(v.kit<2){
            Text(v.Remaining.ToString("00"),x+213,y+15,37,v.Remaining<=4?gold:paper,true,2,1,.076f);
            Bold("/ "+(PracticeSupply(v)?"∞":v.reserve[v.kit].ToString()),x+224,y+22,17,muted);
            if(v.recharge>0)Bar(x,y+41,276,4,gold,1-(v.recharge-Time.time)/ReloadPeriod(v,k));
        }else if(Launcher(k)){
            int one=v.chamber&&v.tools>0?1:0;
            Bold(one+"  /  "+Max(0,v.tools-one),x+278,y+19,19,v.recharge>0?gold:teal,2);
            if(v.recharge>0)Bar(x,y+41,276,4,gold,1-(v.recharge-Time.time)/ReloadPeriod(v,k));
        }else{
            float deadline=v.kit==2?v.toolAt:v.kit==3?v.fourAt:0;
            string state=k==Knife?"持刀":k==Rover||k==ScoutToy?FourthCount(v)<0?"可接管":v.fourStock>0?"就绪":"已用完":
                v.kit==3?"× "+(PracticeSupply(v)?"∞":v.fourStock.ToString()):v.kit==2&&role!=1?"× "+(PracticeSupply(v)?"∞":v.tools.ToString()):deadline>Time.time?"冷却":"就绪";
            Bold(state,x+278,y+19,16,deadline>Time.time?gold:teal,2);
        }
        InventoryTile(x,y+50,92,vr?"+X":"3",slot3[role],v.kit==2,role==1?-1:v.tools,v.toolAt);
        InventoryTile(x+94,y+50,92,vr?"+Y":"4",slot4[role],v.kit==3,FourthCount(v),v.fourAt);
        InventoryTile(x+188,y+50,92,vr?"Y":"G",role==1?Smoke:Frag,throwEnd>Time.time,PracticeSupply(v)?-2:v.tosses,v.orbAt);
        int c=v.hp<33?coral:Time.time<v.healing?green:paper;
        Cross(x+10,y+113,8.74f,c);
        Bold(CeilToInt(v.hp).ToString(),x+32,y+112,22,c);
        Bar(x+89,y+109,187,8,c,v.hp/100);
        string hint=v.recharge>0?"换弹":Time.time<suppliedUntil?"补给":Time.time<v.stimEnd?"加速  "+CeilToInt(v.stimEnd-Time.time)+"s":
            v.invulnerable>Time.time?"保护":Time.time<scanPing?"探测  "+seenCount:"";
        if(!vr&&k<FirearmCount&&!Reviewing&&(GlassView||Time.time<showLensUntil)){
            var option=sightList[installed[k].index];
            Box(x,y-30,280,26,ink,.83f);
            Bold(option.title,x+10,y-17,14,muted);
            Bold(option.Label,x+269,y-17,15,teal,2);
        }
        if(!Reviewing&&hint!=""){
            if(GlassView&&!vr)Bold(hint,x-14,y+20,15,teal,2);
            else Bold(hint,px,py+72,16,v.recharge>0?gold:teal,1);
        }
    }
    int FourthCount(Unit u)=>u.role>=2&&FindOwnDevice(u,slot4[u.role])!=null?-1:u.fourStock;
    void LoadoutSelector(float x,float y,float w){
        int id=picks[selected];
        Box(x,y,w,41,ink,.837f);
        for(int s=-1;s<=1;s+=2){
            float left=s<0?x:x+w-44;
            bool over=Over(left,y,44,41);
            Box(left,y,44,41,over?gold:mid);
            Tri(left+22,y+21,7,s*90,over?ink:gold);
            if(Clicked(left,y,44,41))ChangePrimary(s);
        }
        if(vr){Bold("主武器  "+marks[id]+"  /  "+gearType[id]+"  "+LensLabel(id),x+w*.5f,y+21,15,paper,1);return;}
        Bold(marks[id]+"   /   "+LensLabel(id),x+(w-99)*.5f,y+21,16,paper,1);
        float u=x+w-143;
        bool hot=Over(u,y,97,41);
        Box(u,y,97,41,hot?paper:gold);
        Bold("K   改装瞄具",u+48,y+21,15,ink,1);
        if(Clicked(u,y,97,41))OpenSightBench();
    }
}
