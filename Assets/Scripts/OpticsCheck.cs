using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    IEnumerator LensTrial(){
        QuietTest();third=false;
        Time.captureDeltaTime=1f/(Command("-fasttick")?60:Command("-coarsetick")?21:32);
        var origin=TestRoad(1,.055f);var target=TestRoad(41,.04f)+Up(2.2f);
        string name=SectorKey;
        var ads=new HashSet<float>();var hip=new HashSet<float>();var peaks=new HashSet<float>();
        float f0=fieldOfView;
        for(int i=0;i<14;i++){
            int k=i==13?Rocket:i;
            int role=k==Rocket?2:k==3?3:k==1?1:0;
            if(k<FirearmCount)picks[role]=k==4?0:k;
            else picks[role]=role;
            yield return Dress(role,origin,target);
            var u=player;
            if(k==4)SelectKit(u,1);
            else if(Launcher(k))SelectKit(u,2);
            Face(target);
            fieldOfView=Command("-fasttick")?94:Command("-coarsetick")?55:f0;
            yield return new WaitForSeconds(.51f);
            Check(player.Spell==k&&(ActiveArmView||hand.gameObject.activeSelf)&&Abs(cam.fieldOfView-fieldOfView)<.15f,"idle "+k);
            if(k==Lob){
                pitch=1.75f;
                yield return new WaitForSeconds(.238f);
                yield return Snap(name+"Arc");
                third=true;yield return new WaitForSeconds(.317f);yield return Snap(name+"ArcSide");third=false;
                Check(lobPreview>2&&arcEnd!=default,"visible hip arc "+lobPreview);
                Face(target);
            }
            if(k<FirearmCount){
                hip.Add(SpreadOf(u,0));ads.Add(SpreadOf(u,1));float free=SpreadOf(u,0);
                for(int j=0;j<4;j++)Deviate(u,Quaternion.identity,Vector3.forward,true);
                peaks.Add(SpreadOf(u,0));
                Check(SpreadOf(u,0)>free&&SpreadOf(u,1)<SpreadOf(u,0),marks[k]+" bloom");
                u.bloom=0;
            }
            third=k==11;
            testAim=true;yield return new WaitForSeconds(.712f);
            float ratio=Tan(fieldOfView*Deg2Rad*.5f)/Tan(cam.fieldOfView*Deg2Rad*.5f);
            Check(GlassView&&!hand.gameObject.activeSelf&&!u.rig.gameObject.activeSelf&&Abs(ratio-LensPower(k))<.021f,
                "lens "+k+" actual="+ratio+" hidden="+(!hand.gameObject.activeSelf));
            Debug.Log($"S67_LENS {k} mag={ratio:F3} free={SpreadOf(u,0):F6} sight={SpreadOf(u,1):F6}");
            yield return Snap(name+"Sight"+k);
            testAim=false;third=false;
            yield return new WaitForSeconds(.241f);
        }
        Check(hip.Count==FirearmCount&&ads.Contains(0)&&ads.Count==2&&peaks.Count>=6,"distinct hip, settled and burst groups");
        fieldOfView=f0;
    }
    IEnumerator ToolTrial(){
        QuietTest();third=false;
        Time.captureDeltaTime=1f/(Command("-fasttick")?60:Command("-coarsetick")?21:32);
        string name=SectorKey;
        var pos=TestRoad(1);var dest=TestRoad(24);
        yield return Dress(0,pos,dest);
        var u=player;var ally=actors.Find(a=>a.team==side&&a!=player);
        int prior=orbHits;
        Orb(u,Vector3.down);float start=Time.time;
        yield return new WaitForSeconds(.58f);
        Check(bolts.Exists(b=>b.kind==Frag)&&orbHits==prior&&ricochets>0,"frag bounces instead of immediate detonation");
        yield return new WaitForSeconds(1.34f);
        Check(orbHits==prior,"fuse still active");
        while(orbHits==prior&&Time.time-start<3)yield return null;
        Check(orbHits==prior+1&&Time.time-start>=2.34f&&Time.time-start<2.61f,"timed detonation "+(Time.time-start));
        for(int i=0;i<2;i++){
            int role=i==0?0:2;
            yield return Dress(role,pos,dest+Up(1));
            SelectKit(u,2);pitch=9;yield return new WaitForSeconds(.5f);
            var goal=arcEnd;
            testFire=true;yield return new WaitForSeconds(.227f);testFire=false;
            Check(u.tools==2&&u.recharge>Time.time&&!u.chamber&&u.Remaining==2,"per shot reload "+role);
            yield return Snap(name+(i==0?"LobCycle":"TubeCycle"));
            Check(!UseHeavy(u,LookDirection)&&u.tools==2,"blocked during reload "+role);
            yield return new WaitForSeconds(.39f);
            SelectKit(u,0);yield return new WaitForSeconds(.32f);SelectKit(u,2);
            Check(!u.chamber&&u.recharge>Time.time&&u.tools==2&&!UseHeavy(u,LookDirection),"swap cannot skip reload");
            yield return new WaitForSeconds(cycleTime[u.Spell]+.25f);
            Check(u.chamber&&u.recharge==0&&u.tools==2,"ready after reload "+i);
            if(i==0){
                Debug.Log($"S67_ARC prediction={goal} actual={lastLob} error={Vector3.Distance(goal,lastLob)}");
                Check(Vector3.Distance(goal,lastLob)<.54f,"arc matches landing");
            }
        }
        yield return Dress(1,TestRoad(13),dest);u.gadgetAt=0;DropSupport(u,Satchel);
        var pack=devices.Find(g=>g.by==u&&g.kind==Satchel);
        Check(pack!=null,"placed medical supply");if(pack==null)yield break;
        for(int role=0;role<4;role++){
            ally.role=role;Spawn(ally,TestRoad(14));ally.role=role;Issue(ally);
            ally.tosses=ally.tools=0;ally.gadgetAt=Time.time+25;ally.orbAt=0;ally.nextGear=0;
            ally.reserve[0]=0;float at=ally.gadgetAt;
            yield return new WaitForSeconds(.944f);
            Check(ally.tosses==1&&ally.tools==Min(1,allocations[role])&&ally.reserve[0]>0&&
                (role==2||ally.gadgetAt<at),"shared supplies class "+role+" tools="+ally.tools+" grenades="+ally.tosses);
            bool once=!SupplyTools(ally);
            Check(once,"independent equipment cooldown "+role);Retire(ally);
        }
        yield return Dress(3,TestRoad(13),dest);
        SelectKit(u,2);yield return new WaitForSeconds(.46f);
        for(int i=0;i<4;i++){CastPack(u);yield return new WaitForSeconds(.515f);}
        u.nextGear=0;SupplyTools(u);
        Check(u.tools==0&&Placed(u)==4,"pack cap includes active devices");
        ClearPacks(u,true);u.nextGear=0;SupplyTools(u);
        Check(u.tools==1,"resupply after detonation");
        yield return Dress(2,TestRoad(3),TestRoad(9)+Up(1.15f));
        var hostile=fleet.Find(r=>r.team!=side&&r.reserved&&r.type==0);
        hostile.blocked=false;hostile.go.SetActive(true);
        hostile.go.transform.position=hostile.pos=TestRoad(7);
        hostile.go.transform.rotation=Y(90);hostile.yaw=90;Physics.SyncTransforms();
        SelectKit(u,5);Face(hostile.pos+Up(1.314f));yield return new WaitForSeconds(.4f);
        float hp=hostile.hp;testFire=true;yield return new WaitForSeconds(.958f);testFire=false;
        Check(hostile.hp<hp-.1f*hostile.max&&hostile.lastHit>Time.time-.29f,"hostile torch "+hostile.hp);
        yield return Snap(name+"Torch");
        Debug.Log($"S67_TOOLS {name} rebounds={ricochets} torch={hp-hostile.hp} stock={u.tools}");
    }
}
