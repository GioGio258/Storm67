using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    IEnumerator WreckCheck(){
        QuietTest();
        int k=WreckFlag;
        if(k!=6){Check(false,"use Wake conquest for offshore G");yield break;}
        int other=Foe(side);var s=sites[k];var flag=layout.points[k];
        Check(controlled[0]==0&&controlled[1]==0,"no automatic conquest score");
        foreach(var site in sites)
            Check(site.owner==-1&&site.balance==0&&!CanDeploy(site.id),"neutral before quick deploy "+Letter(site.id));
        for(int t=0;t<2;t++){
            int n=actors.FindAll(a=>a.team==t&&a.goal==k&&a.glide).Count;
            Check(n==(teamSize-4)/6,"inbound island detail side "+t+" size "+n);
        }
        Check(flag.source==7&&flag.id=="G"&&flag.spawns.Length==10,"offshore G point and spawns");
        for(int j=0;j<flag.spawns.Length;j+=2){
            var raw=AtGround(flag.spawns[j],flag.spawns[j+1]);
            int id=Cell(raw);bool safe=SafeSpot(raw,out var flat);
            Check(Land(raw)&&safe&&InFlag(s,raw)&&footCost[id]!=0&&feet[k][id]<INF&&
                  feet[Middle(side)][id]<INF,"shore landing "+(j/2)+" "+raw.ToString("F2")+
                  " dry="+Land(raw)+" clear="+safe+" height="+flat.y+" foot="+footCost[id]+" route="+feet[k][id]+"/"+feet[Middle(side)][id]);
        }
        // Enter from the actual water surface on each side, then walk into the objective.
        foreach(int sign in new[]{1,-1}){
            float x=sign==1?36:18,z=sign==1?16:-4;
            var join=V(x,WaterY-.86f,z+sign*16f);var dir=XZ(0,-sign);
            yield return Dress(0,join,join+dir*11+Up(1.57f));
            Check(player.swimming&&InFlag(s,Focus)&&!CountsAt(s,player),"wet approach never scores "+sign+" "+Focus);
            yield return Snap("WakeWreckWater"+sign+"Team"+side);
            testMove=dir;testJump=true;
            float until=Time.time+5.33f;
            while((Focus.z-z)*sign>-.5f&&Time.time<until){
                if(!player.swimming)testJump=false;
                yield return null;
            }
            testMove=default;testJump=false;yield return new WaitForSeconds(.265f);
            Check(!player.swimming&&Land(Focus)&&(Focus.z-z)*sign<.42f&&CountsAt(s,player)&&
                TraceGround(Focus,out _,.42f,.51f),"walk up wreck ramp "+sign+" "+Focus+" y="+Height(Focus));
            s.balance=0;Physics.SyncTransforms();
        }
        // Verify the exact spawn and map commands independently of the two test approaches.
        Teleport(player,HQ(side));s.balance=0;
        PageTo(Page.Orders);yield return Snap("WakeWreckMap"+side);
        var q=ChartPoint(s.pos,px,py,OverviewZoom(W-384,H-124),ChartCenter);
        yield return Tap(q.x,q.y);
        Check(order==k&&active&&CurrentFocus(side)==k,"issue G order by clicking the chart");
        if(!active)yield break;
        var spot=Landing(s.pos,side,5.3f,9f,false);
        yield return Dress(0,spot,s.pos+Up(1.7f));
        yield return new WaitForSeconds(2.5f);yield return Snap("WakeWreckClaim"+side);
        yield return new WaitForSeconds(5.5f);
        Check(s.owner==side&&playerCaptures==1&&orderCaps==1&&CanDeploy(k)&&
              tickets[other]<tickets[side]&&controlled[side]==1&&controlled[other]==0,"G captured, squad credit, scoring and deploy eligibility");
        var foe=actors.Find(a=>a.team==other);
        Spawn(foe,Landing(s.pos,other,2.4f,5.7f,false));
        yield return new WaitForSeconds(.38f);
        Check(s.Contested&&!CanDeploy(k),"enemy in G blocks deployment");
        Retire(foe);yield return new WaitForSeconds(2.31f);
        Recall();yield return null;
        var mark=ChartPoint(s.pos,px-626+411,py-354+343,OverviewZoom(822,548),ChartCenter);
        yield return Tap(mark.x,mark.y);
        Check(CanDeploy(k)&&deployId==k,"click G on the deployment screen");
        yield return Snap("WakeWreckDeploy"+side);
        yield return new WaitForSeconds(3.12f);
        int before=registeredLandings;Deploy();yield return new WaitForSeconds(.46f);
        Check(active&&registeredLandings>before&&InFlag(s,Focus)&&Land(Focus)&&
              !player.swimming&&TraceGround(Focus,out _,1,1.56f),"deploy from original marker on a solid surface "+Focus);
        Observe(V(-37,18,-20),s.pos+Up(3),57);yield return Snap("WakeWreck"+side,false);
        Debug.Log($"S67_WRECK G source={flag.source} side={side} candidates={flag.spawns.Length/2} captures={playerCaptures} registered={registeredLandings-before}");
    }

}
