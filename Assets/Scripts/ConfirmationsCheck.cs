using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static Clay;

public partial class Frontline
{
    IEnumerator ConfirmationsTrial(){
        QuietTest();
        var foes=actors.FindAll(u=>u.team!=side);
        var foe=foes[0];
        var p=TestRoad(3);
        PutPlayer(p-XZ(2,0),p);
        int kills=player.kills,loss=vehicleLosses;

        void ParkPawn(){
            Spawn(foe,p);foe.invulnerable=0;
            Physics.SyncTransforms();
        }
        void StrikePawn(Vector3 target,float amount){
            var dir=Vector3.right;
            var front=target-dir*1.38f;
            TracePulse(player,front,dir,front,2.3f,1,amount,white,null);
        }
        ParkPawn();
        StrikePawn(foe.Aim,17);
        Check(confirmed.Pending==0&&foe.hp<100&&foe.Live,"ordinary hit has no kill icon");
        StrikePawn(foe.Aim,108);
        Check(confirmed.Pending==1&&player.kills==kills+1,"body finish queues one white skull");
        Hurt(foe,player,999,p);
        Check(confirmed.Pending==1&&player.kills==kills+1,"downed pawn is not counted twice");
        ParkPawn();
        var head=foe.head.TransformPoint(foe.headSource.sharedMesh.bounds.center);
        StrikePawn(head,19);
        Check(confirmed.Pending==1&&foe.Live,"nonlethal head contact has no skull");
        StrikePawn(head,109);
        Check(confirmed.Pending==2&&player.kills==kills+2,"direct finishing head contact queues one red skull");

        void Wreck(int kind,int passengers){
            var rig=Available(kind,1-side);
            Check(rig!=null,"opponent vehicle available for "+passengers+" passengers");
            if(rig==null)return;
            var at=TestRoad(16+vehicleLosses*11,.07f);
            LocateTestRig(rig,at,90);
            for(int j=0;j<passengers;j++){
                var u=foes[j];
                Spawn(u,rig.pos+XZ(0,2+2*j));
                Check(Board(u,rig),"seat "+j);
            }
            int queued=confirmed.Pending,priorKills=player.kills,priorLoss=vehicleLosses;
            Dent(rig,player,5,rig.pos+Up(.8f),false);
            Check(confirmed.Pending==queued&&!rig.blocked,"damaging armour has no gear");
            Dent(rig,player,rig.hp+1,rig.pos+Up(.8f),true);
            Check(confirmed.Pending==queued+1+passengers&&player.kills==priorKills+passengers&&
                rig.blocked&&vehicleLosses==priorLoss+1,"one gear and confirmed enemy occupants only");
            Dent(rig,player,999,rig.pos,true);
            Check(confirmed.Pending==queued+1+passengers&&vehicleLosses==priorLoss+1,"destroyed vehicle is not counted twice");
        }
        Wreck(0,0);Wreck(1,1);Wreck(2,3); // queue all three wrecks during the same Unity frame
        Check(player.kills==kills+6&&vehicleLosses==loss+3,"scores use the existing separate defeat transitions");
        var expected=new[]{
            ConfirmedMark67.Infantry,ConfirmedMark67.Head,ConfirmedMark67.Vehicle,
            ConfirmedMark67.Vehicle,ConfirmedMark67.Infantry,
            ConfirmedMark67.Vehicle,ConfirmedMark67.Infantry,ConfirmedMark67.Infantry,ConfirmedMark67.Infantry};
        var shown=new List<ConfirmedMark67>();
        int previousCount=confirmed.Pending;
        float deadline=Time.time+5;
        while(Time.time<deadline&&(confirmed.Current!=ConfirmedMark67.None||confirmed.Pending>0)){
            ConfirmedIcons();
            if(confirmed.Pending<previousCount){
                Check(confirmed.Pending==previousCount-1,"HUD starts one icon at a time");
                shown.Add(confirmed.Current);previousCount=confirmed.Pending;
            }
            yield return null;
        }
        Check(shown.Count==expected.Length&&shown.TrueForAll(m=>m!=ConfirmedMark67.None),"each queued symbol is shown");
        for(int i=0;i<shown.Count&&i<expected.Length;i++)Check(shown[i]==expected[i],"confirmed order "+i);
        Check(confirmed.Pending==0&&confirmed.Current==ConfirmedMark67.None,"sequence expires on the live HUD");
        var ally=actors.Find(u=>u.team==side&&u!=player);
        Spawn(ally,p+XZ(6,2));ally.invulnerable=0;
        int friendlyCheck=player.kills;
        Hurt(ally,player,999,p,true,vehicleLoss:true);
        Check(ally.Live&&player.kills==friendlyCheck&&confirmed.Pending==0,"friendly simulated passenger harm cannot add a skull");
        var reserve=Available(0,1-side);
        if(reserve==null){
            reserve=fleet.Find(r=>r.type==0&&r.team!=side&&r.reserved);
            LocateTestRig(reserve,TestRoad(31),90);
        }
        Spawn(foe,reserve.pos);Check(Board(foe,reserve),"passenger guard fixture boards");
        foe.hp=0;foe.down=true; // Stale crew pointer for a pawn already defeated.
        Dent(reserve,player,reserve.hp+1,reserve.pos,true);
        Check(confirmed.Pending==1&&player.kills==friendlyCheck,"a stale defeated passenger cannot add a second skull");
        confirmed.Advance(Time.time);
        Check(confirmed.Current==ConfirmedMark67.Vehicle,"stale fixture still emits its gear");
        confirmed.Push(ConfirmedMark67.Infantry);
        Finish(side,"测试结束");
        Check(confirmed.Pending==0&&confirmed.Current==ConfirmedMark67.None,"leaving play clears both current and pending icons");
        Debug.Log("S67_KILL_ICONS map="+SectorKey+" shown="+shown.Count);
    }
}
