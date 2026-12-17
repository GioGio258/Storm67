using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    int RedPixels(){
        var before=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(512,288,24,RenderTextureFormat.ARGB32);
        var image=new Texture2D(96,96,TextureFormat.RGB24,false);
        var old=cam.targetTexture;bool hud=lens.visible;
        lens.visible=false;cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
        image.ReadPixels(new Rect(208,96,96,96),0,0);image.Apply();
        int n=0;
        foreach(var c in image.GetPixels32())if(c.r>137&&c.r>2*c.g&&c.r>2*c.b)n++;
        cam.targetTexture=old;lens.visible=hud;
        RenderTexture.active=before;RenderTexture.ReleaseTemporary(rt);Destroy(image);
        return n;
    }
    IEnumerator AftermathTrial(){
        Time.captureDeltaTime=1f/RateOfCheck;QuietTest();
        Unit friend=actors.Find(a=>a!=player&&a.team==side);
        var killerBot=actors.Find(a=>a.team!=side&&a.role==1);
        var other=actors.Find(a=>a.team!=side&&a.role==2);
        third=false;
        yield return Dress(0,TestRoad(),TestRoad(-6)+XZ(0,16)+Up(1.4f));
        Spawn(friend,TestRoad(-8));Spawn(killerBot,TestRoad(19));Spawn(other,TestRoad(10)+XZ(0,4));
        killerBot.invulnerable=other.invulnerable=0;
        killerBot.primary=1;killerBot.kit=0;killerBot.yaw=-90;
        killerBot.go.transform.rotation=Y(-90);Pose(killerBot,.16f);
        Physics.SyncTransforms();
        Hurt(player,friend,70,friend.Aim);
        Check(received.Count==0,"ignore friendly and protected shots");
        Hurt(player,other,32,other.Aim,false,new Strike(other,ItemLabel(8)));
        for(int i=0;i<2;i++)TracePulse(killerBot,killerBot.Eye,(player.Aim-killerBot.Eye).normalized,
            killerBot.Eye,60,1,34,amber,null);
        Check(received.Count==2&&received[0].hits==2&&received[0].method=="M250"&&
            received[1].method=="PW7A2"&&player.Live,"trace uses actual mesh index");
        if(received.Count<2)yield break;
        var old=cam.transform.rotation;var oldPosition=cam.transform.position;
        TracePulse(killerBot,killerBot.Eye,(player.Aim-killerBot.Eye).normalized,
            killerBot.Eye,60,1,222,amber,null);
        Check(page==Page.Down&&received.Count==2&&received[0].hits==3&&received[0].name==killerBot.call&&
            Abs(received[0].damage+received[1].damage-100)<.01f&&Abs(finisherDamage-31)<.02f,
            "fatal excess clamped to last 31 HP");
        float arc=Quaternion.Angle(old,endLook);
        Check(arc>45&&fallFrom==oldPosition&&Quaternion.Angle(old,startLook)<.1f,"camera starts at exact view");
        float angle=0,maxStep=0;float centerAt=0;bool middle=false;
        while(Time.time-fellAt<1.08f){
            yield return null;
            float now=Time.time-fellAt;
            float next=Quaternion.Angle(old,cam.transform.rotation);
            maxStep=Max(maxStep,Abs(next-angle));
            if(!middle&&now>=.48f){middle=true;Check(next/arc>.39f&&next/arc<.64f,"mid turn "+next/arc);}
            angle=next;
            if(centerAt==0&&Quaternion.Angle(endLook,cam.transform.rotation)<.1f)centerAt=now;
        }
        Check(centerAt>.9f&&centerAt<=1.08f&&maxStep<arc*1.8f/RateOfCheck,"one second ease in and out "+centerAt);
        Check(Vector3.Angle(cam.transform.forward,killerBot.Aim-cam.transform.position)<.5f&&silhouette!=null,"killer centred");
        yield return Snap(SectorKey+"Last");
        // The same wall and view are rendered once with the highlight and once
        // without. This tests occlusion at pixel level in the packaged player.
        var wall=new Batch();wall.B(0,1.53f,0,.49f,3.14f,5.6f,0x3D5562);
        wall.B(0,3.08f,0,.59f,.106f,5.71f,0x96A5AB);
        var cover=wall.Place("挡板",TestRoad(16));
        Solid(cover,Up(1.53f),V(.49f,3.14f,5.6f));Physics.SyncTransforms();
        Check(!FreeLine(cam.transform.position,killerBot.Aim),"real collider masks shooter");
        yield return Snap(SectorKey+"Occluded");
        int lit=RedPixels();ClearFocusPass();int bare=RedPixels();DrawFocus();
        Check(lit>bare+130,"through cover silhouette "+lit+" / "+bare);
        Pause();Check(silhouette==null,"pause hides focus");Resume();
        Check(page==Page.Down&&silhouette!=null,"resume restores focus before rendering");
        yield return new WaitForEndOfFrame();
        Check(silhouette!=null&&RedPixels()>bare+130,"resumed frame highlights correct attacker");
        Revive(player,friend);
        Check(active&&player.hp==79&&silhouette==null&&received.Count==0&&killer==null,
            $"revive immediately clears report and x-ray {page} hp={player.hp} hits={received.Count} focus={silhouette!=null}");
        yield return new WaitForEndOfFrame();
        Check(active&&player.hp>=79&&silhouette==null&&received.Count==0,"no stale highlight on first live frame");
        Destroy(cover);yield return null;
        // A timed grenade must not be reported as the newly selected sidearm.
        yield return Dress(0,TestRoad(),TestRoad(19));
        Toss(other,Frag,Vector3.forward);
        var bolt=bolts[bolts.Count-1];bolts.RemoveAt(bolts.Count-1);
        other.kit=1;bolt.pos=player.Aim;bolt.amount=230;LandObject(bolt,null);Destroy(bolt.orb.gameObject);
        Check(player.down&&received.Count==1&&received[0].method=="破片手雷","delayed attack keeps release weapon");
        Spawn(other,TestRoad(4));yield return null;
        Check(silhouette==null&&!KillerPresent,"no reveal of respawned attacker");
        Exhaust(player);Check(page==Page.Deploy&&received.Count==0,"no stale report at deploy");
        yield return Dress(0,TestRoad(),TestRoad(19));
        var tank=fleet.Find(m=>m.Heavy&&m.team!=side&&m.reserved);
        var ours=fleet.Find(m=>m.Heavy&&m.team==side&&m.reserved);
        LocateTestRig(tank,TestRoad(24),-90);LocateTestRig(ours,TestRoad(0),90);
        Check(Board(killerBot,tank)&&Board(player,ours),"both tank drivers present");
        yield return new WaitForSeconds(.34f);
        Dent(ours,killerBot,62,ours.pos,true,ShotOrigin(killerBot,tank,90));
        Dent(ours,killerBot,2000,ours.pos,true,ShotOrigin(killerBot,tank,90));
        Check(page==Page.Down&&killer==killerBot&&reportedHull==ours&&received.Count==1&&
            received[0].method=="坦克主炮"&&Abs(received[0].damage-ours.max)<.02f,"vehicle kill counts armour loss just once");
        yield return new WaitForSeconds(1.32f);
        Check(silhouette!=null&&flashMeshes.Count>0&&Vector3.Angle(cam.transform.forward,killerBot.Aim-cam.transform.position)<1,"track the occupied attacker");
        yield return Snap(SectorKey+"LastHull");
        Exhaust(player);
        yield return Dress(0,TestRoad(-10),TestRoad(-21));
        Hurt(player,null,140,player.Pos,false,new Strike(null,"意外撞击"));
        yield return new WaitForSeconds(1.1f);
        Check(page==Page.Down&&received[0].name=="环境"&&silhouette==null,"environment has no fictitious attacker");
        Debug.Log($"S67_LAST {SectorKey} arc={arc:F1} time={centerAt:F3} maxStep={maxStep:F2} reds={lit}/{bare}");
    }
}
