using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    IEnumerator SquadControlTrial(){
        QuietTest();Time.captureDeltaTime=1f/32;
        int center=Cell(HQ(side)),cx=center%NX,cz=center/NX,anchor=-1;
        float best=float.PositiveInfinity;
        for(int z=Max(2,cz-18);z<=Min(NZ-3,cz+18);z++)
        for(int x=Max(2,cx-18);x<=Min(NX-3,cx+18);x++){
            int i=x+z*NX;
            if(!MusterDry(i)||passages[i]!=255)continue;
            bool surround=true;
            for(int j=0;j<4;j++)if(!MusterDry(i+stride[j]*3)||!MusterLine(spot[i],spot[i+stride[j]*3])){surround=false;break;}
            float score=(spot[i]-HQ(side)).sqrMagnitude;
            if(surround&&score<best){anchor=i;best=score;}
        }
        Check(anchor>=0,"found an open dry fixture near the friendly base");
        if(anchor<0)yield break;
        var p=spot[anchor];
        yield return Dress(0,p+Up(.036f),p+XZ(1,0)+Up(1.6f));
        Face(Focus+Up(44));CallOrder();
        Check(order<0,"quick command pointed at sky does not tag a distant or rear flag");
        Face(p+XZ(1,0)+Up(1.6f));
        PageTo(Page.Orders);cableLayer=false;
        float width=Min(W-384,(H-124)*1.25f);
        float left=Max(20,px-width*.5f-174);
        yield return Tap(left+67,H-32);
        Check(page==Page.Play&&MusterLive&&order<0,"map click launches local muster and resumes live play");
        if(!MusterLive)yield break;
        float until=Time.time+2.25f;
        while(!musterReady&&Time.time<until)yield return null;
        Check(musterReady,"muster planner publishes ready routes");
        if(!musterReady)yield break;
        int ready=0;
        foreach(var u in actors){
            if(!SquadMate(u))continue;
            int pad=musterPads[SquadPosition(u)];
            if(pad<0)continue;
            // Start on a real reachable navigation tile just beyond the pad.
            int spawn=-1;
            for(int j=0;j<4;j++){
                int i=pad+stride[(j+SquadPosition(u))%4]*3;
                if(i<=0||i>=Area||!musterField.Reached(i)||!MusterDry(i)||Distance(spot[i],p)<5.2f||
                    Distance(spot[i],spot[pad])<3.8f||!MusterLine(spot[i],spot[pad]))continue;
                if(ClosestFoe(spot[i],1-side,2.3f)!=null)continue;
                spawn=i;break;
            }
            if(spawn<0)continue;
            Spawn(u,spot[spawn]+Up(.041f));u.goal=CurrentFocus(side);ready++;
        }
        Check(ready>=2,"tested responsive formation with multiple squadmates");
        int wet=0;until=Time.time+8.2f;
        while(!musterRecorded&&Time.time<until){
            // Use the real infantry movement/physics and leave the unrelated
            // enemy flotilla quiet for this entry-point test.
            foreach(var u in actors)if(SquadMate(u)&&u.Live){
                BotMarch(u,Time.deltaTime);
                if(u.swimming)wet++;
            }
            yield return null;
        }
        Check(musterRecorded&&musters==1&&wet==0,"nearby squad uses dry routes, settles and emits one note");
        if(!Command("-skipshots"))yield return Snap("SquadMuster");
        PageTo(Page.Orders);yield return Tap(left+67,H-32);
        Check(!directive.Active&&page==Page.Play,"map uses the real whole-order cancellation button");
        int k=Assault?FirstActive:Middle(side);
        PageTo(Page.Orders);
        var flag=ChartPoint(sites[k].pos,px,py,OverviewZoom(width,width/1.25f),ChartCenter);
        yield return Tap(flag.x,flag.y);
        Check(order==k&&page==Page.Play,"clicking map flag issues valid standing order");
        if(order==k&&directive.Action==SquadAction67.Capture){
            sites[k].owner=side;
            ChangeSquadObjective(sites[k],side);
            Check(Assault&&side==0?!directive.Active:directive.Action==SquadAction67.Defend,
                "capture becomes hold in conquest; secured breakthrough flag releases the command");
        }
        Finish(side,"指挥系统测试");
        Check(page==Page.Results&&!resultTable&&battleNotes.Count>0,"end opens a populated battle debrief");
        float reportX=px-587,reportY=py-348;
        if(!Command("-skipshots"))yield return Snap("BattleDebrief");
        yield return Tap(reportX+576,reportY+656);
        Check(resultTable&&page==Page.Results,"open full scoreboard from debrief");
        yield return Tap(px-4,py-351+659);
        Check(!resultTable&&page==Page.Results,"return from scoreboard to debrief");
        Debug.Log($"S67_SQUAD {Location} {ModeName} ready={ready} rallied={musters} events={battleNotes.Count} wet={wet}");
    }
}
