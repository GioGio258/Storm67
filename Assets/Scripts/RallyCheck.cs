using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Exercise each button as the front moves. Conquest uses a single
    // counterattack pad; breakthrough owns two active routes per stage.
    IEnumerator SectorRallies(){
        var foe=actors.Find(a=>a.team!=side);
        int joined=0;
        for(int phase=0;phase<SectorTotal;phase++){
            int first=phase*2;
            Check(stage==phase,"front at "+phase);
            for(int k=first;k<first+2;k++){
                Pause();Recall();yield return null;yield return null;
                int key=RallyCode(k);
                Check(page==Page.Deploy&&ForwardPoint(k,side,out _)&&CanDeploy(key),"active route "+Letter(k));
                Check(!CanDeploy(k),"deploy through an approach, not directly on the flag "+Letter(k));
                for(int f=0;f<SiteCount;f++)if(f/2!=phase)Check(!CanDeploy(RallyCode(f)),"inactive route "+Letter(f));
                if(!ForwardPoint(k,side,out var pad))yield break;
                var tap=rallyButtons[k];yield return Tap(tap.x,tap.y);
                Check(deployId==key,"selected "+Letter(k)+" at "+tap);
                Spawn(foe,pad);yield return null;yield return null;
                Check(!CanDeploy(key)&&deployId!=key,"unsafe route removed "+Letter(k));
                Retire(foe);yield return null;yield return null;
                tap=rallyButtons[k];yield return Tap(tap.x,tap.y);
                Check(deployId==key&&CanDeploy(key),"safe route restored "+Letter(k));
                while(Time.time<recallReady)yield return null;
                Deploy();yield return null;
                Check(active&&player.Live&&GroundZone(side,Focus)&&Distance(Focus,pad)<10&&away==0,
                    "frontline spawn "+Letter(k)+" at "+Focus+" via "+pad);
                if(!active)yield break;
                joined++;
            }
            if(phase+1==SectorTotal)break;
            for(int j=first;j<first+2;j++){sites[j].owner=0;sites[j].closed=true;}
            NextStage();
        }
        Check(joined==SiteCount&&frontJoins==SiteCount,"all approaches used "+joined);
        Debug.Log($"S67_RALLY {SectorKey} team={side} stages={SectorTotal} joins={joined}");
    }
    IEnumerator RallyCheck(){
        QuietTest();
        if(Assault){
            if(side==0)VerifyStageRecapture();
            else yield return SectorRallies();
            yield break;
        }
        int other=Foe(side),center=Middle(side);var c=sites[center];
        // Build the mid-round state explicitly. Neither HQ starts with a flag.
        var home=sites[HomeFlag(side)];
        Check(home.owner==-1&&c.owner==-1,"home and centre start neutral");
        home.owner=side;home.balance=Sign(side);
        c.owner=other;c.balance=Sign(other);CountSites();
        Check(!CanDeploy(RallyCode(center)),"no counter-attack marker at start");
        elapsed=23;
        Check(ForwardPoint(center,side,out var pad)&&Distance(pad,SiteAt(center))>26&&Land(pad),"unoccupied approach "+pad);
        Check(!ForwardPoint(center,other,out _)&&!ForwardPoint(home.id,side,out _),"only non-owning side sees regroup");
        home.owner=other;home.balance=Sign(other);
        Check(!ForwardPoint(center,side,out _),"no supply from home sites");
        home.owner=side;home.balance=Sign(side);
        Pause();Recall();
        Check(page==Page.Deploy&&deployId==RallyCode(center),"preferred central regroup");
        var name=SectorKey+(side==0?"Blue":"Orange");
        yield return Snap(name+"Rally");
        var enemy=actors.Find(a=>a.team==other);
        Spawn(enemy,pad);yield return null;yield return null;
        Check(!CanDeploy(RallyCode(center))&&deployId!=RallyCode(center),"occupied approach locks and deselects");
        yield return Snap(name+"Locked");
        enemy.hp=0;enemy.go.SetActive(false);enemy.respawnAt=1e6f;
        yield return null;
        if(arena==0){
            int span=side==0?5:13;
            if(side==0)Displace(bridges[1].origin+Up(.14f),6.08f,7.6f,false);
            var target=bridges[span];
            Displace(target.origin+Up(.14f),6.08f,7.6f,false);
            yield return new WaitForSeconds(.72f);
            Check(target.permanent&&!target.damaged&&CanDeploy(RallyCode(center)),"Wake bridges keep rally accessible");
            RepairWay(player,target);
            yield return new WaitForSeconds(2.43f);
            Check(CanDeploy(RallyCode(center))&&!bridges[span].ruin&&bridgeFixes==0,"permanent route needs no repair");
        }
        Check(ForwardPoint(center,side,out pad),"regroup visible again");
        yield return null;var tap=rallyButtons[center];
        yield return Tap(tap.x,tap.y);
        Check(deployId==RallyCode(center),"map click selects objective approach");
        yield return new WaitForSeconds(3.12f);
        Deploy();
        Check(active&&Distance(Focus,pad)<10&&frontJoins==1,"deployed by own approach "+Focus);
        c.owner=-1;
        Check(!CanDeploy(RallyCode(center)),"neutral zone closes second entry");
        c.owner=side;
        Check(!CanDeploy(RallyCode(center)),"regroup stops after retake");
    }
}
