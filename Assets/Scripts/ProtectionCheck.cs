using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    string SectorKey=>arena==0?"Wake":"Strip";
    IEnumerator MotorPool(){
        QuietTest();string name=SectorKey;
        for(int i=0;i<vehicles.Length;i++){
            Vector3 p=ShowParking(i);
            float a=90;
            PlaceFilmVehicle(i,p,a);var r=Seat;
            yield return new WaitForSeconds(.46f);
            Check(r!=null&&r.driver==player&&r.type==i,"entered "+vehicles[i]);
            float v=r.Air?1.66f:r.Boat?1.29f:r.Heavy?1.263f:1.04f;
            float d=r.Wing?17.2f:r.Rotor?17:r.Heavy?9.4f:r.Boat?10.74f:8.7f;
            var center=r.pos+Up(v);
            Observe(center+V(.76f*d,.287f*d,-.73f*d),center,37);
            yield return Snap(name+"Vehicle"+i,false);
            autoView=false;yaw=90;pitch=6;testGas=1;testRun=true;testJump=r.Air;
            yield return new WaitForSeconds(1.47f);
            yield return Snap(name+"Chase"+i);
            cockpit=true;yield return new WaitForSeconds(.44f);yield return Snap(name+"Interior"+i);
            Check(r.Speed>5&&Distance(p,r.pos)>9,"in motion "+r.pos+" speed "+r.Speed);
            if(r.Air)Check(r.pos.y>p.y+4,"climb");
            if(r.Boat)Check(Abs(r.pos.y-WaterY)<.32f,"waterline");
            cockpit=false;ClearCabin();testGas=0;testRun=testJump=false;
            Leave(player,true);r.blocked=true;r.respawn=1e6f;r.go.SetActive(false);
            PutPlayer(TestRoad(),SiteAt(2));
        }
    }
    void InspectShelters(string phase){
        Physics.SyncTransforms();
        for(int i=0;i<SiteCount;i++){
            int standing=0,usable=0,attenuated=0;
            foreach(var s in shelters){
                if(s.site!=i)continue;
                float height=s.tall?1.58f:.91f;
                Vector3 test=s.point+Up(height);
                var a=test+s.axis*1.28f;var b=test-s.axis*1.28f;
                if(s.body&&s.body.enabled&&s.body.Raycast(new Ray(a,-s.axis),out var contact,2.7f)&&
                   contact.collider==s.body&&!FreeLine(a,b))standing++;
                if(Shielding(a,b)<.1f&&Shielding(a,a+s.axis)>.9f)attenuated++;
                if(SafeSpot(AtGround(a.x,a.z),out _,.351f,false)||SafeSpot(AtGround(b.x,b.z),out _,.351f,false))usable++;
            }
            Check(standing==3,phase+" "+Letter(i)+" lines blocked "+standing);
            Check(usable==3,phase+" "+Letter(i)+" accessible "+usable);
            Check(attenuated==3,phase+" "+Letter(i)+" splash attenuation "+attenuated);
            Debug.Log($"S67_SHELTER {phase} {Letter(i)} standing={standing} usable={usable} attenuated={attenuated}");
        }
    }
    void VerifyCoverDamage(){
        var pawn=actors.Find(a=>a.team!=side);
        foreach(var wall in shelters){
            var p=wall.point+wall.axis*1.22f;
            if(!SafeSpot(p,out var stand,.339f,false))SafeSpot(wall.point-wall.axis*1.22f,out stand,.339f,false);
            var toward=Flat(wall.point-stand).normalized;
            Spawn(pawn,stand);pawn.invulnerable=0;pawn.duck=!wall.tall;
            Physics.SyncTransforms();
            var center=wall.point+Up(wall.tall?1.18f:.78f);
            var blocked=center+toward*1.25f;
            var open=blocked-2*Vector3.Dot(blocked-pawn.Aim,toward)*toward;
            Wave(player,blocked,4.1f,81,1,false,amber);
            float protectedLoss=100-pawn.hp;
            pawn.hp=100;
            Wave(player,open,4.1f,81,1,false,amber);
            float openLoss=100-pawn.hp;
            Check(Abs((blocked-pawn.Aim).magnitude-(open-pawn.Aim).magnitude)<.001f&&protectedLoss>0&&protectedLoss<openLoss*.1f&&openLoss>18,"cover health "+Letter(wall.site)+" protected="+protectedLoss+" exposed="+openLoss);
            pawn.hp=0;pawn.go.SetActive(false);pawn.respawnAt=1e6f;
        }
    }
    IEnumerator CoverCheck(){
        // Walk the crossing from the side whose current HQ serves this approach.
        if(Assault&&side!=arena){side=arena;ChangePerspective();}
        QuietTest();var name=SectorKey;
        Check(shelters.Count==3*SiteCount&&objectives.Length==4*SiteCount,"all permanent cover groups and field posts");
        InspectShelters("before");VerifyCoverDamage();
        for(int k=0;k<SiteCount;k++){
            var h=watchposts[k];var p=h.origin;
            Check(Distance(p,SiteAt(k))<sites[k].radius,"post location in zone "+Letter(k));
            ZoneView(k,out var look,out var offset);
            Observe(look+offset,look,61);
            yield return Snap(name+"Cover"+k,false);
            Displace(p+V(2.42f,1.26f,1.14f),.36f,1.38f,false);
            Check(RemoveWakePost(k)?h.floors==0&&h.ruin:h.floors>0&&!h.ruin,"post presence "+k);
            Wave(player,p+Up(1.08f),7.2f,172,7.6f,true,skyLite);
            if(!RemoveWakePost(k))Check(h.guarded&&h.damaged&&!h.ruin&&h.floors>0&&h.floors<=h.baseline.Length&&h.pieces.Count>0,
                "walls damaged, skeleton stands at "+Letter(k)+" floors="+h.floors+" pieces="+h.pieces.Count);
            Check(!h.pieces.Exists(b=>b.matter==Matter.Glass&&b.band==0&&b.solid) &&
                !h.pieces.Exists(b=>b.matter==Matter.Timber&&b.band==0&&b.solid&&b.s.y>1.8f),"door and windows removed "+Letter(k));
            yield return new WaitForSeconds(.316f);
            if(k==2)yield return Snap(name+"Burst",false);
            foreach(var s in shelters)if(s.site==k){
                var pWall=s.point+Up(s.tall?1.5f:.8f);
                Displace(pWall,3.7f,6.1f,false);
                Check(!s.Standing&&!s.body.gameObject.activeSelf&&Shielding(pWall-s.axis,pWall+s.axis)>.9f,
                    "destroyed panel loses mesh, collider and protection "+Letter(k));
            }
            CommitSectors(true);
            yield return new WaitForSeconds(1.7f);
            yield return Snap(name+"After"+k,false);
        }
        Check(!shelters.Exists(s=>s.Standing),"every objective panel can be destroyed");
        for(int i=0;i<SiteCount;i++){
            int dry=0;
            for(int j=0;j<20;j++){
                Vector3 p=Landing(SiteAt(i),0,1.8f,9.7f,false);
                if(Land(p)&&Distance(p,SiteAt(i))<sites[i].radius&&SafeSpot(p,out _,.326f,false))dry++;
            }
            Check(dry>=19,"safe rally points "+i+" samples="+dry);
        }
        var span=bridges[1];var aim=span.origin+Up(.12f);
        Vector3 eye=aim+(arena==0?V(6,10,-22):V(-18,10,5));
        Observe(eye,aim,54);yield return Snap(name+"Span",false);
        Wave(player,aim,7.2f,172,7.6f,true,skyLite);
        yield return new WaitForSeconds(.29f);yield return Snap(name+"Cut",false);
        Check(arena==0?span.permanent&&!span.damaged&&scarCount==0:span.ruin&&scarCount>=2,"regional bridge policy");
        if(arena==0)foreach(var piece in bridges){
            var p=piece.origin+Up(.14f);
            Displace(p,7.19f,9.12f,false);
            Check(piece.permanent&&!piece.damaged&&piece.Health(0)==1&&TraceGround(p,out _,1,1),"permanent span "+piece.index);
        }
        Check(bridges[3].floors>0,"far span survives local impact");
        yield return new WaitForSeconds(1.72f);
        yield return Snap(name+"Missing",false);
        PageTo(Page.Orders);yield return Snap(name+"Report");
        PageTo(Page.Play);
        RepairWay(player,span);
        yield return new WaitForSeconds(1.67f);Physics.SyncTransforms();
        Check((arena==0?bridgeFixes==0:bridgeFixes>0)&&!bridges[1].ruin&&TraceGround(aim,out _,1,1),"repair returns traversable deck");
        yield return Snap(name+"Restored",false);
        Check(scarCount==0,"torn edges gone after repairs");
        Check(!shelters.Exists(s=>s.Standing),"bridge repair does not restore destroyed panels");
        if(Assault){
            NextStage();
            Check(stage==1&&GroundZone(side,arena==1?XZ(180.5f,68):XZ(52,156.15f)),"approach belongs to the active front");
        }
        yield return WalkSpan();
    }
    IEnumerator WalkSpan(){
        var center=bridges[1].origin;
        bool city=arena==1;
        foreach(int sign in new[]{1,-1}){
            var launch=city?AtGround(180.5f,sign==1?41:142,.128f):AtGround(sign==1?-13:52,156.15f,.14f);
            var step=city?XZ(0,sign):XZ(sign,0);
            PutPlayer(launch,launch+step*60);yaw=Heading(step);pitch=2;autoView=false;
            testMove=step;testRun=true;player.invulnerable=Time.time+99;
            float peak=-200;float end=Time.time+(city?16.5f:10.1f);
            bool arrived=false,reached=false;
            while(Time.time<end){
                var pos=player.Pos;
                if(Abs(Vector3.Dot(step,pos-center))<4&&Abs(pos.y-center.y)<.8f&&!reached){
                    reached=true;
                    if(sign==1)yield return Snap(SectorKey+"Across");
                }
                peak=Max(peak,pos.y);
                if(Vector3.Dot(pos-launch,step)>(city?100:64)){arrived=true;break;}
                yield return null;
            }
            testMove=default;testRun=false;
            Debug.Log("S67_ACROSS "+sign+" start="+launch+" end="+player.Pos+" peak="+peak);
            if(!arrived)yield return Snap(SectorKey+"Stairs"+sign);
            Check(player.Live&&page==Page.Play&&arrived&&reached,"crossing through original approaches "+sign);
        }
    }
}
