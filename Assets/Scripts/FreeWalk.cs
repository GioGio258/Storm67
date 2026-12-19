using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // The survey can hand the actual world to one controller. A new scene is
    // loaded before returning to normal play so damage never leaks into a match.
    bool walking;
    static bool deferredRotundaWalk;
    int walkIndex;
    bool PracticeSupply(Unit a)=>a!=null&&DesktopRules67.PracticeSupply(walking,playing,a==player);
    bool SpendPractice(Unit a,ref int stock)=>PracticeSupply(a)||KitRules67.UseOnce(ref stock);
    int ReserveFor(Unit a,int slot)=>PracticeSupply(a)?int.MaxValue:a.reserve[slot];
    void ConsumeReserve(Unit a,int slot,int count){if(!PracticeSupply(a))a.reserve[slot]-=count;}
    string walkLabel;
    int WalkCount=>cables.Count+SiteCount+vehicles.Length;
    void RequestRotundaWalk(){
        if(playing||transition||vr)return;
        if(arena==1&&rotundaBuilt){EnterWalk(true);return;}
        // Ordinary trial follows the currently loaded map. This explicit
        // entrance instead loads the correct pair before touching the player.
        arena=1;mode=Battle.Breach;
        deferredRotundaWalk=true;nextSurvey=reopenLab=-1;Restart(false);
    }
    void EnterWalk(bool rotunda=false){
        if(playing||transition)return;
        HideExhibit();cleanView=false;WarmLocalWalker();
        walking=playing=true;ShowFrontMask();
        exhibition.SetActive(false);
        ConfigureSites();
        foreach(var s in sites)s.closed=false;
        ApplyClimate();
        BuildRoster();
        elapsed=0;initialTickets=1;ClearSquadOrder();winner=-1;
        Physics.SyncTransforms();
        if(rotunda&&rotundaBuilt){
            int k=System.Array.FindIndex(layout.points,p=>p.id==(openedBreach?"2B":"D"));
            if(k>=0){WalkJump(cables.Count+k);return;}
        }
        WalkJump(arena==1&&cables.Count>0?0:cables.Count+SiteCount);
    }
    void WalkJump(int destination,bool farEnd=false){
        if(!walking||transition)return;
        WarmLocalWalker();
        walkIndex=(destination+WalkCount)%WalkCount;
        cableLayer=false;waypoint=null;
        if(Seat!=null)Leave(player,true);
        // The last stop is a moving aircraft. Retrying it must return to the
        // airborne entry instead of placing the pilot back beyond the boundary.
        if(walkIndex==cables.Count+SiteCount+WingIndex){
            var wing=fleet.Find(r=>r.Wing&&r.team==side&&r.reserved);
            if(wing!=null&&wing.Empty&&!wing.Parked){
                wing.go.SetActive(false);wing.blocked=true;RestoreRig(wing);
            }
        }
        StopCable(player);
        autoView=false;cockpit=false;
        int n=walkIndex-cables.Count;
        away=edgeNotice=0;
        var point=HQ(side);var toward=SiteAt(0);
        Rig vehicle=null;
        if(n<0){
            var c=cables[walkIndex];
            walkLabel=c.label+"    /    "+(c.crossing?"滑索":"升降缆绳");
            point=c.Landing(farEnd)+Up(.031f);
            if(!farEnd&&!c.crossing&&SafeSpot(c.a-c.look*1.41f,out var offset)&&
                    CableNear(offset,out bool atTop)==c&&!atTop)point=offset;
            toward=point+c.look*(farEnd?-4:4);
        }else if(n<SiteCount){
            var s=sites[n];walkLabel=Letter(n)+"   "+s.name;
            point=Landing(s.pos,side,5.25f,11.02f,false);
            toward=s.pos;
            if(wakeCamp67.Count==3&&layout.points[n].id==(openedBreach?"2A":"B")){
                var b=wakeCamp67[0];
                // Start in the courtyard facing the west entrance and its
                // through route. Live deployments still use the normal pads.
                if(SafeSpot(b.World(7.58f,0,b.bays[1]),out var yard,.39f,false)){
                    point=yard;toward=b.World(-1.4f,1.49f,b.bays[1]);
                }
            }
            if(rotundaBuilt&&layout.points[n].id==(openedBreach?"1A":"A")){
                var threshold=Hotel(1.09f,.17f,-29.42f);
                if(SafeSpot(threshold,out var foyer,.34f,false)&&foyer.y<1.3f)point=foyer;
                toward=Hotel(0,1.71f,-12.22f);
            }
            if(rotundaBuilt&&layout.points[n].id==(openedBreach?"2B":"D")){
                var photo=Palace(.68f,.18f,13.6f);
                if(SafeSpot(photo,out var foyer,.34f,false)&&foyer.y<1.3f)point=foyer;
                toward=Palace(0,1.6f,0);
            }
        }else{
            int type=n-SiteCount;
            vehicle=Available(type,side);
            if(vehicle==null)vehicle=fleet.Find(r=>r.type==type&&r.team==side&&r.Empty&&!r.blocked);
            walkLabel=vehicle!=null?vehicles[type]+"    /    驾驶体验":"总部    /    等待载具整备";
            point=Landing(HQ(side),side,1.56f,9.23f,false);
        }
        PutPlayer(point,toward);
        if(vehicle!=null)Board(player,vehicle);
        else if(n<0)pitch=cables[walkIndex].crossing?6:-4;
        noticeEnd=meritEnd=0;
        equipTime-=.66f;nearbyCable=null;
        if(n<0)nearbyCable=CableNear(player.Pos,out nearbyTop);
        player.invulnerable=Time.time+.31f;
        Physics.SyncTransforms();
        ViewFrame(.048f);
    }
    void WalkRole(int shift){
        if(!walking||Seat!=null||player.cable!=null)return;
        selected=(selected+4+shift)%4;
        var point=player.Pos;var direction=Y(yaw)*Vector3.forward;float look=pitch;
        if(player.swimming||player.glide||!SafeSpot(point,out _,.315f,false))WalkJump(walkIndex);
        else{PutPlayer(point,point+direction);pitch=look;}
        Notify(roles[selected]+"兵",1.53f);
    }
    static Vector3 PracticeMapLimit(Vector3 p,bool air){
        float x=air?(arena==0?1040:512):arena==0?SeaMaxX:limitX;
        float z=air?(arena==0?982:470):arena==0?SeaMaxZ:limitZ;
        return V(Clamp(p.x,-x,x),Min(p.y,air?207.8f:246.8f),Clamp(p.z,-z,z));
    }
    void WalkWorldEdge(){
        away=edgeNotice=boundaryLeft=0;pilotBoundary=evacuationWarning=false;
        if(!player.Live)return;
        player.evacUntil=0;
        var r=Seat;var at=Focus;var edge=PracticeMapLimit(at,r!=null&&r.Air);
        if(at==edge)return;
        if(r==null){
            if(player.cable!=null)StopCable(player);
            Teleport(player,edge);
        }else{
            r.pos=edge;r.actual=r.v=Vector3.zero;r.speed=r.yVel=0;
            SetPose(r);
        }
    }
    void WalkKeys(){
        if(Key(KeyCode.LeftArrow))WalkJump(walkIndex-1);
        else if(Key(KeyCode.RightArrow))WalkJump(walkIndex+1);
        else if(Key(KeyCode.Backspace))WalkJump(walkIndex);
        else if(Key(KeyCode.UpArrow))WalkRole(1);
        else if(Key(KeyCode.DownArrow))WalkRole(-1);
    }
    void WalkHeader(){
        Gradient(0,0,W,136,ink,.88f,0,true);
        Box(30,26,4,43,teal);
        Bold("自由试走    /    "+Location,46,36,16,teal);
        Bold(walkLabel,46,63,20);
        Box(px-192,24,384,43,ink,.808f);
        Bold("←    上一处",px-172,45,15);
        Bold((walkIndex+1).ToString("00")+"    /    "+WalkCount.ToString("00"),px,45,19,gold,1);
        Bold("下一处    →",px+172,45,15,paper,2);
        Bold(vr?"左握 + 右杆左右   切换位置":"退格  回到起点      Esc  暂停或退出",W-36,37,15,paper,2);
        Bold(vr?"左握 + 右杆上下   切换兵种":Seat!=null?(Seat.Wing?"1 / 2 / 3  武器     V  视角     E  离开":"1 / 2  武器    F  换座    E  离开载具"):player.cable!=null?"E  反向      空格  跳离":"↑ ↓  切换兵种      V  切换视角",W-36,64,15,teal,2);
        BoundaryHUD();
    }
    void WalkPause(float x,float y){
        Text("自由试走    /    "+Location,x,y+86,18,teal,true);
        if(Button("继续试走","ESC",x,y+143,356,true))Resume();
        if(Button("回到起点","退格",x,y+208,356))WalkJump(walkIndex);
        if(Button("操作指南","H",x,y+273,356))PageTo(Page.Guide);
        if(Button("游戏设置","",x,y+338,356))PageTo(Page.Options);
        if(Button("返回实地预览","",x,y+403,356)){nextSurvey=0;nextSubject=0;Restart(false);}
        if(Button("返回主界面","",x,y+468,356))Restart(false);
        if(Button("进入正式部署","",x,y+533,356))Restart(true);
    }

}
