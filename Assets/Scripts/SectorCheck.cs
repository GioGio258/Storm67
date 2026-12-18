using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    IEnumerator FrontCheck(){
        QuietTest();string area=SectorKey;
        Check(Assault&&stage==0&&sites[0].owner==1&&!sites[0].closed,"sector 1A open");
        for(int t=0;t<2;t++)Check(ForwardPoint(0,t,out _),"1A front available "+t);
        Check(!CanDeploy(RallyCode(2)),"future sector unavailable");
        void MoveTo(int k,float level){
            sites[k].balance=level;sites[k].owner=-1;
            var at=SiteAt(k)+XZ(1.24f,1.34f);at.y=Height(at)+.21f;
            Teleport(player,at);player.invulnerable=Time.time+3;
        }
        MoveTo(0,.965f);yield return new WaitForSeconds(.51f);
        Check(!sites[0].closed&&sites[0].owner==0&&stage==0,"one objective stays open for recapture");
        MoveTo(1,.51f);tickets[0]=0;
        yield return new WaitForSeconds(.51f);
        Check(overtime&&winner<0&&grace>4.9f,"zero tickets while capturing");
        yield return Snap(area+"Extra");
        float stop=Time.time+13;
        while(stage==0&&winner<0&&Time.time<stop)yield return null;
        Check(stage==1&&!overtime&&tickets[0]>0&&winner<0,"next sector restores reinforcements");
        if(stage!=1||winner>=0)yield break;
        Check(!CanDeploy(RallyCode(0))&&!CanDeploy(0),"retired sectors no longer deployable");
        for(int k=2;k<4;k++)for(int t=0;t<2;t++)
            Check(ForwardPoint(k,t,out var point)&&Distance(point,SiteAt(k))>22,"open front "+Letter(k)+" team "+t+" "+point);
        Pause();Recall();
        Check(deployId==RallyCode(2),"preferred front in new sector");
        yield return Snap(area+"Front");
        ForwardPoint(3,0,out var pad);
        yield return null;var tap=rallyButtons[3];
        yield return Tap(tap.x,tap.y);
        Check(deployId==RallyCode(3),"front selected on map");
        var enemy=actors.Find(a=>a.team==1);
        Spawn(enemy,pad);yield return null;yield return null;
        Check(!CanDeploy(RallyCode(3))&&deployId!=RallyCode(3),"blocked by nearby opponent");
        Retire(enemy);yield return null;
        yield return Tap(tap.x,tap.y);
        yield return new WaitForSeconds(3.21f);Deploy();
        Check(active&&Distance(Focus,pad)<10&&frontJoins==1,"deployed by B approach "+Focus);
        if(!active)yield break;
        yield return new WaitForSeconds(1.34f);
        MoveTo(2,.97f);yield return new WaitForSeconds(.58f);
        MoveTo(3,.82f);duration=elapsed+.14f;
        yield return new WaitForSeconds(1.55f);
        Check(stage==2,"two captured lanes");
        Check(remaining>59.1f&&remaining<=60&&!overtime,"clock overtime win restores full minute");
        if(winner>=0)yield break;
        for(int k=4;k<=5;k++)for(int t=0;t<2;t++)
            Check(ForwardPoint(k,t,out var point)&&Distance(point,SiteAt(k))>22,"open front "+Letter(k)+" team "+t+" "+point);
        yield return new WaitForSeconds(4.14f);
        MoveTo(4,.98f);yield return new WaitForSeconds(.51f);
        MoveTo(5,.35f);duration=elapsed+.01f;
        yield return new WaitForSeconds(.32f);
        Check(overtime&&stage==2&&winner<0,"overtime triggered by clock");
        if(winner>=0)yield break;
        Teleport(player,HQ(0));yield return new WaitForSeconds(1.63f);
        Check(overtime&&grace<4&&grace>2.9f,"leaving starts grace");
        MoveTo(5,.51f);yield return new WaitForSeconds(.36f);
        Check(grace>4.9f,"recover while contested");
        Teleport(player,HQ(0));
        for(int i=0;i<180&&winner<0;i++)yield return null;
        Check(winner==1&&page==Page.Results,"defence ends overtime");
    }

}
