using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    void CompareEnemyBadge(Unit enemy,string label){
        var selected=underSight;
        underSight=enemy;
        bool on=EnemyHeadBadge(enemy,out var pinned,out bool pinnedStyle);
        underSight=null;
        bool off=EnemyHeadBadge(enemy,out var normal,out bool normalStyle);
        var projected=cam.WorldToViewportPoint(EnemyHeadTop(enemy));
        var expected=new Vector2(projected.x*W,(1-projected.y)*H);
        Check(on&&off&&pinnedStyle&&!normalStyle&&(pinned-normal).sqrMagnitude<.000001f&&
            (pinned-expected).sqrMagnitude<.000001f,label+" preserves the red marker centre");
        underSight=selected;
    }
    void CompareEnemyHullBadge(Rig rig,string label){
        var selected=hullSight;
        hullSight=rig;
        bool on=EnemyHullBadge(rig,out var pinned,out bool pinnedStyle);
        hullSight=null;
        bool off=EnemyHullBadge(rig,out var normal,out bool normalStyle);
        var projected=cam.WorldToViewportPoint(EnemyHullTop(rig));
        var expected=new Vector2(projected.x*W,(1-projected.y)*H);
        Check(on==off&&pinnedStyle&&!normalStyle&&(pinned-normal).sqrMagnitude<.000001f&&
            (!on||(pinned-expected).sqrMagnitude<.000001f),label+" preserves vehicle marker centre and clipping");
        hullSight=selected;
    }
    IEnumerator StableEnemyReport(Unit enemy){
        // Exercise the normal recognition path entering and leaving the reticle.
        CompareEnemyBadge(enemy,"centered hip aim");
        float yawStart=yaw;
        yaw+=14;yield return null;yield return null;
        ReadSight();Check(underSight!=enemy,"camera leaves the reported enemy");
        CompareEnemyBadge(enemy,"hip aim off target");
        yaw=yawStart;yield return null;yield return null;
        ReadSight();Check(underSight==enemy,"camera returns to the live enemy");
        testAim=true;
        yield return new WaitForSeconds(.46f);
        Check(GlassView,"scope is open for the report check");
        CompareEnemyBadge(enemy,"scoped focus changes style only");
        testAim=false;yield return new WaitForSeconds(.27f);
        var previous=EnemyHeadTop(enemy);
        enemy.duck=true;enemy.low=1;Pose(enemy,0);
        var crouched=EnemyHeadTop(enemy);
        Check(previous.y-crouched.y>.25f,"red marker follows actual lowered helmet");
        CompareEnemyBadge(enemy,"after the enemy crouches");
        enemy.duck=false;enemy.low=0;Pose(enemy,0);
    }
    IEnumerator CheckReports(){
        QuietTest();
        var ally=actors.Find(u=>u.team==side&&u!=player);
        var enemy=actors.Find(u=>u.team!=side);
        Check(TintOf(side)==blue&&TintOf(1-side)==foeRed&&Coat(side)==0&&Coat(1-side)==1,"relative colours on both sides");
        Check(fleet.TrueForAll(r=>r.source.name.EndsWith("."+Coat(r.team))),"all existing vehicles use viewer's palette");
        third=false;
        yield return Dress(0,TestRoad(),TestRoad(14)+Up(1.5f));
        Spawn(ally,TestRoad(13));ally.invulnerable=0;
        Physics.SyncTransforms();Face(ally.Aim);yield return new WaitForSeconds(.16f);ReadSight();
        Check(underSight==ally&&!MarkContact(),"centered friend overrides HUD suppression");
        noticeEnd=0;yield return Snap(SectorKey+"Buddy");
        Teleport(ally,TestRoad(74));Physics.SyncTransforms();
        bool oldClear=FreeLine(player.Eye,ally.Aim);
        if(!oldClear){
            Physics.Raycast(player.Eye,(ally.Aim-player.Eye).normalized,out var screen,74,Scenery);
            Debug.Log($"S67_RECOGNITION_COVER {screen.collider?.name} at {screen.point}");
            // Choose a clear test lane. An actual stone obstruction must hide the marker.
            Face(ally.Aim);yield return null;ReadSight();Check(underSight==null,"cover masks a distant ally");
            for(int j=0;j<120;j++){
                var point=player.Eye+Y(j*3)*XZ(72,0);
                point=AtGround(point.x,point.z,.04f);
                if(!Land(point)||!SafeSpot(point,out var pad)||!FreeLine(player.Eye,pad+Up(1.074f)))continue;
                Teleport(ally,pad);break;
            }
            Physics.SyncTransforms();
        }
        Face(ally.Aim);yield return new WaitForSeconds(.17f);ReadSight();
        Check(underSight==ally,"far friendly identification");
        Teleport(ally,TestRoad(-6));Spawn(enemy,TestRoad(21));enemy.invulnerable=0;
        Physics.SyncTransforms();Face(enemy.Aim);yield return new WaitForSeconds(.18f);
        int saved=order;
        Check(!Mappable(enemy)&&MarkContact()&&underSight==enemy&&manualReports==1&&order==saved,"Q reports visible enemy without changing orders");
        Check(Mappable(enemy)&&enemy.spotted-Time.time>7,"red report on both map layers");
        yield return StableEnemyReport(enemy);
        yield return Snap(SectorKey+"Contact");
        PageTo(Page.Orders);yield return Snap(SectorKey+"Intel");PageTo(Page.Play);
        enemy.spotted=Time.time-.01f;
        Check(!Mappable(enemy),"report expires");
        ally.yaw=Heading(enemy.Aim-ally.Aim);
        ally.role=3;ally.reportAt=0;
        FindEnemy(ally);
        Check(Mappable(enemy)&&scoutReports==1&&enemy.spotted-Time.time>6,"recon shares longer contact");
        enemy.spotted=ally.reportAt=0;ally.role=0;
        FindEnemy(ally);
        Check(Mappable(enemy)&&fieldReports==1,"non-recon bots share sightings");
        var rig=fleet.Find(r=>r.reserved&&r.team!=side&&r.Heavy);
        LocateTestRig(rig,TestRoad(24),-90);
        Check(Board(enemy,rig),"opponent occupies hull");
        Face(enemy.Aim);yield return new WaitForSeconds(.21f);
        Check(MarkContact()&&hullSight==rig&&HullOnMap(rig),"Q on occupied enemy hull");
        CompareEnemyHullBadge(rig,"reported hull hip aim");
        Face(EnemyHullTop(rig));testAim=true;
        yield return new WaitForSeconds(.46f);
        Check(GlassView,"scope is open for the hull marker check");
        CompareEnemyHullBadge(rig,"reported hull ADS");
        testAim=false;Face(enemy.Aim);yield return new WaitForSeconds(.27f);
        var oldHullTop=EnemyHullTop(rig);
        LocateTestRig(rig,TestRoad(26),-90);
        Check((EnemyHullTop(rig)-oldHullTop).sqrMagnitude>1,"vehicle marker follows the moved hull");
        CompareEnemyHullBadge(rig,"reported hull after movement");
        yield return Snap(SectorKey+"EnemyHull");
        rig.spotted=0;Check(!HullOnMap(rig),"unreported enemy hidden again");
        Retire(enemy);noticeEnd=0;
        var friend=fleet.Find(r=>r.reserved&&r.team==side&&r.type==0);
        LocateTestRig(friend,TestRoad(14),75);
        Check(Board(ally,friend),"ally occupies hull");
        Face(ally.Aim);yield return new WaitForSeconds(.2f);ReadSight();
        Check(hullSight==friend&&!MarkContact()&&HullOnMap(friend),"friendly vehicle badge");
        yield return Snap(SectorKey+"FriendlyHull");
        Retire(ally);Retire(enemy);
        LocateTestRig(rig,TestRoad(12),-64,6);
        var start=hullFragments;int count=falling.Count;
        Face(rig.pos+Up(1.6f));
        Dent(rig,player,rig.hp+1,rig.pos+Up(.71f),true);
        Check(rig.blocked&&hullFragments-start>=3&&falling.Count-count>=3,"burnt chassis separates into moving voxel bodies");
        yield return new WaitForSeconds(.294f);
        yield return Snap(SectorKey+"HullBreak",false);
        yield return new WaitForSeconds(3.1f);
        Check(falling.Count<=count,"chassis fragments released after impact");
        Debug.Log($"S67_REPORT {SectorKey} side={side} manual={manualReports} scouts={scoutReports} regular={fieldReports}");
    }
}
