using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Each live sector offers a join point behind each team's end of the lane.
    // Codes -1 through -3 are reserved for the base, squad and personal beacon.
    static int RallyCode(int site)=>-4-site;
    static int RallyIndex(int id)=>-id-4;
    int frontJoins;
    float lastStand,grace;
    bool overtime=>lastStand>0;
    // When the opposing side holds the middle, allow a return via a
    // controlled approach. The same pads and safety checks apply to both teams.
    bool RallyNeeded(int team){
        if(Assault||elapsed<16||sites[Middle(team)].owner!=Foe(team))return false;
        int home=HomeFlag(team);
        return sites[home].owner==team||sites[home+Sign(team)].owner==team;
    }
    bool CrossingAvailable(int team){
        if(arena==1)return true;
        bool Intact(int first){
            for(int i=first;i<first+4;i++)if(bridges[i].ruin||mending.Contains(i))return false;
            return true;
        }
        return team==1?Intact(12):Intact(0)||(Intact(4)&&Intact(8));
    }
    bool ForwardPoint(int k,int team,out Vector3 p){
        p=default;
        if(k<0||k>=SiteCount||sites[k].closed||!Assault&&(k!=Middle(team)||!RallyNeeded(team)))return false;
        var start=Entry(k,team);
        int cell=Cell(start);
        float closest=1e6f;
        for(int x=-7;x<=7;x++)for(int z=-7;z<=7;z++){
            int next=cell+z*NX+x;
            if(next<0||next>=Area||footCost[next]==0||footCost[next]>25||feet[k][next]>=INF)continue;
            var at=spot[next];float dist=Distance(at,SiteAt(k));
            if(dist<24||dist>106||Wet(at)||InFlag(sites[k],at)||!GroundZone(team,at))continue;
            float score=(start-at).sqrMagnitude;
            if(score>=closest)continue;
            p=at;closest=score;
        }
        // Resolve terrain once, then check the occupied rally itself. Keep it anchored
        // while it is contested, so a click cannot silently pick a new street.
        if(closest>=1e6f){p=start;return false;}
        return (Assault||CrossingAvailable(team))&&ClosestFoe(p,team,17.4f)==null;
    }
    void SelectFront(){
        if(AttackFootDeploy)return;
        if(!Assault){
            int pivot=Middle(side);
            if(CurrentFocus(side)==pivot&&ForwardPoint(pivot,side,out _))deployId=RallyCode(pivot);
            return;
        }
        int goal=CurrentFocus(side);
        if(ForwardPoint(goal,side,out _)){deployId=RallyCode(goal);return;}
        for(int i=0;i<SiteCount;i++)if(ForwardPoint(i,side,out _)){deployId=RallyCode(i);return;}
    }
    void DrawFronts(float x,float y,float zoom,bool pick){
        for(int k=0;k<sites.Length;k++){
            if(sites[k].closed||!Assault&&(k!=Middle(side)||!RallyNeeded(side)))continue;
            bool available=ForwardPoint(k,side,out var pad);
            var physical=ChartPoint(pad,x,y,zoom,ChartCenter);
            var p=rallyButtons[k]=FindLabel(physical,60,34,false);
            if((physical-p).sqrMagnitude>18*18){
                Line(physical.x,physical.y,p.x,p.y,1.47f,teal,.88f);
                Diamond(physical.x,physical.y,3.8f,teal);
            }
            var q=ChartPoint(sites[k].pos,x,y,zoom,ChartCenter);
            var v=(q-p).normalized;
            int accent=available?teal:muted;
            bool chosen=pick&&deployId==RallyCode(k)&&deployCar<0;
            bool over=pick&&Over(p.x-31,p.y-21,62,42);
            for(float j=27;j<(q-p).magnitude-26;j+=10){
                var a=p+v*j;var b=a+v*5;
                Line(a.x,a.y,b.x,b.y,1.8f,accent,.704f);
            }
            if(chosen||over)Box(p.x-30,p.y-17,60,34,chosen?gold:paper);
            Box(p.x-28,p.y-15,56,30,ink,.96f);
            if(available){
                Tri(p.x-15,p.y,7,Atan2(v.x,-v.y)*Rad2Deg,chosen?gold:accent);
                Bold(Letter(k),p.x+8,p.y-1,17,chosen?gold:accent,1);
            }else Bold("受阻",p.x,p.y-1,13,muted,1);
            if(pick&&Clicked(p.x-31,p.y-21,62,42)){
                if(available){deployCar=-1;deployId=RallyCode(k);}
                else Notify("附近有对手或道路受阻");
            }
        }
    }
    // Hold the final objective in the current sector a little longer when time or tickets run out.
    bool LastContest(float dt){
        if(tickets[0]>0&&remaining>0){lastStand=grace=0;return false;}
        int unsecured=0;bool pressing=false;
        for(int i=FirstActive;i<stageEnd;i++){
            var a=sites[i];
            if(a.AttackerSecured)continue;
            unsecured++;pressing|=a.bodies[0]>0;
        }
        bool contest=unsecured==1&&pressing;
        if(!overtime){
            if(!contest)return true;
            lastStand=25;
            Sound("start",.7f);
            Notify(side==0?"决胜加时    /    留在最后一个据点":"决胜加时    /    夺回最后一个据点",3.9f);
        }
        lastStand=Max(0,lastStand-dt);
        grace=contest?5:Max(0,grace-dt);
        return lastStand<=0||grace<=0;
    }
    void OvertimeBanner(){
        if(!overtime)return;
        Box(px-147,95,294,34,ink,.92f);
        string extra=grace<5?"    离区 "+CeilToInt(grace)+" 秒":"    坚持占点";
        Bold("决胜加时   "+CeilToInt(lastStand)+" 秒"+extra,px,110,16,gold,1);
        Box(px-147,126,294*Min(grace/5,lastStand/25),3,gold);
    }

}
