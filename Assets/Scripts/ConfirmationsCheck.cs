using System.Collections;
using UnityEngine;
using static Clay;

public partial class Frontline
{
    IEnumerator ConfirmationsTrial(){
        QuietTest();
        var foe=actors.Find(u=>u.team!=side);
        var wingman=actors.Find(u=>u.team!=side&&u!=foe);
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
        Check(confirmed.Count==0&&foe.hp<100&&foe.Live,"ordinary hit has no kill icon");
        StrikePawn(foe.Aim,108);
        Check(confirmed.Count==1&&confirmed.At(0)==ConfirmedMark67.Infantry&&player.kills==kills+1,
            "body finish records one white skull");
        Hurt(foe,player,999,p);
        Check(confirmed.Count==1&&player.kills==kills+1,"downed pawn is not counted twice");
        ParkPawn();
        var head=foe.head.TransformPoint(foe.headSource.sharedMesh.bounds.center);
        StrikePawn(head,19);
        Check(confirmed.Count==1&&foe.Live,"nonlethal head contact has no skull");
        StrikePawn(head,109);
        Check(confirmed.Count==2&&confirmed.At(1)==ConfirmedMark67.Head&&player.kills==kills+2,
            "direct finishing head contact records one red skull");

        var rig=Available(1,1-side);
        Check(rig!=null,"opponent vehicle available");
        if(rig!=null){
            rig.pos=p+XZ(8,0);rig.go.transform.position=rig.pos;
            Spawn(wingman,rig.pos+XZ(0,2));Check(Board(wingman,rig),"enemy crew seated");
            Dent(rig,player,5,rig.pos+Up(.8f),false);
            Check(confirmed.Count==2&&!rig.blocked,"damaging armour has no gear");
            Dent(rig,player,rig.hp+1,rig.pos+Up(.8f),true);
            Check(confirmed.Count==3&&confirmed.At(2)==ConfirmedMark67.Vehicle&&
                rig.blocked&&vehicleLosses==loss+1,"destroying occupied vehicle records a single gear");
            Dent(rig,player,999,rig.pos,true);
            Check(confirmed.Count==3&&vehicleLosses==loss+1,"destroyed vehicle is not counted twice");
        }
        yield return Snap(SectorKey+"KillConfirmations");
        yield return new WaitForSeconds(1.32f);
        confirmed.Prune(Time.time);
        Check(confirmed.Count==0,"icons expire independently and clear from live HUD");
        Debug.Log("S67_KILL_ICONS map="+SectorKey+" glyphs=3");
    }
}
