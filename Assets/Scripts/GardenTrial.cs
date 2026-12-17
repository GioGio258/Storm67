using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    Plant PickThicket(out Vector3 camera,out GardenPatch selected){
        camera=default;selected=null;
        Plant best=null;
        float high=-1e5f;
        foreach(var g in gardens.Values)foreach(var p in g.plants){
            if(p.kind!=(arena==0?4:5)||p.scale<.82f||p.root.y<WaterY+.5f||Abs(p.root.x)>280||Abs(p.root.z)>215)continue;
            if(Abs(p.root.y-Height(p.root))>.66f||UpperLane(p.root))continue;
            var aim=p.root+Up(.6f);
            int density=0;
            foreach(var neighbor in g.plants)if(Distance(neighbor.root,p.root)<4.4f)density++;
            for(int j=0;j<6;j++){
                var view=p.turn*Y(j*60)*V(.35f,3.48f,-6.74f);
                var eye=aim+view;
                if(Height(eye)>eye.y-2.05f||Physics.SphereCast(aim,.33f,view.normalized,out _,view.magnitude+.34f,Scenery))continue;
                int blocked=0;
                foreach(var plant in g.plants)if(plant!=p&&Distance(p.root+view*.53f,plant.root)<1.4f)blocked++;
                float score=Min(10,density)*.76f+2.7f*p.scale-blocked*2.35f+(j==0?.53f:0)+(NearRoad(aim.x,aim.z,5)?2:0);
                if(score>high){high=score;best=p;camera=eye;selected=g;}
            }
        }
        return best;
    }
    IEnumerator GardenTrial(){
        QuietTest();NewSet();
        var bush=PickThicket(out var eye,out var patch);
        Check(bush!=null,"visible vegetation at ground level");
        if(bush==null)yield break;
        var point=bush.root+Up(.56f);
        PutPlayer(Landing(point,side,9,13,false),point);
        Observe(eye,point,53);
        for(int i=0;i<28;i++)yield return null;
        yield return Snap(SectorKey+"Thicket",false);
        var before=patch.mesh.vertexCount;
        int lost=leafLoss;
        // Target one real outer leaf or hedge crown and verify the local branch split.
        var tip=bush.root+bush.turn*bush.parts[bush.kind==5?3:4].shape.center*bush.scale;
        var dir=bush.turn*Vector3.forward;
        ShakePlants(tip-dir*.26f,tip+dir*.26f,.085f);
        CommitGardens(true);
        Check(leafLoss>lost&&bush.gone!=0&&bush.gone!=bush.complete&&patch.mesh.vertexCount<before,
            "a single cut leaves adjacent stems standing");
        int count=leafLoss;
        ShakePlants(tip-dir*.26f,tip+dir*.26f,.085f);
        Check(leafLoss==count,"no repeat debris from the same branch");
        // A blast cuts the full clump, with no moving obstacle added to infantry paths.
        int dust=particleCount;
        var hit=Displace(point,3.89f,2.3f,false);
        CommitGardens(true);
        Check(bush.gone==bush.complete&&hit.props>0&&particleCount>dust,"full ground cover removed by contact");
        Check(gardenQueue.Count==0&&patch.mesh.vertexCount<before,"live hedge mesh regenerated");
        yield return new WaitForSeconds(.127f);
        yield return Snap(SectorKey+"Leaves",false);
        yield return new WaitForSeconds(2.64f);
        yield return Snap(SectorKey+"Clearing",false);
        int after=patch.mesh.vertexCount;
        PaintGarden(patch);
        Check(patch.mesh.vertexCount==after&&bush.gone==bush.complete,"terrain refresh keeps cut plants gone");
        int kinds=0;
        for(int k=4;k<8;k++){
            Plant sample=null;
            foreach(var g in gardens.Values){
                sample=g.plants.Find(p=>p.kind==k&&p.gone==0&&!p.sunk);
                if(sample!=null)break;
            }
            if(sample==null)continue;
            var aim=sample.root+sample.turn*sample.parts[0].shape.center*sample.scale;
            ShakePlants(aim-Vector3.right,aim+Vector3.right,.12f);
            Check(sample.gone!=0,"ray reaches "+plantKinds[k]);
            ShakePlants(sample.root+Up(1),sample.root+Up(1),5,true);
            Check(sample.gone==sample.complete,"area removes "+plantKinds[k]);
            kinds++;
        }
        Check(kinds==(arena==0?3:4),"all ground plant families checked");
        CommitGardens(true);
        Plant under=null;
        foreach(var g in gardens.Values){
            under=g.plants.Find(p=>p.kind==6&&p.gone==0&&p.scale>.79f&&Abs(Height(p.root)-p.root.y)<.24f);
            if(under!=null)break;
        }
        if(under!=null){
            var vehicle=fleet.Find(r=>r.Heavy);
            vehicle.blocked=false;vehicle.speed=4;
            vehicle.pos=under.root-Vector3.forward*(vehicle.length*.44f+.1f);
            CrushSweep(vehicle,Vector3.forward,Vector3.right,.32f);
            vehicle.blocked=true;vehicle.speed=0;
            Check(under.gone!=0,"vehicle path crushes bushes");
        }else Check(false,"roadside bush for underbody");
        CommitGardens(true);
        if(arena==0){
            var tile=new CoastPatch();
            int grass=0,ux=0,uz=0;
            for(int x=-228;x<255&&grass<70;x+=24)for(int z=-204;z<223&&grass<70;z+=24){
                GrowShore(tile,x,z);
                if(tile.stalks>grass){grass=tile.stalks;ux=x;uz=z;}
            }
            Check(grass>0,"grass mesh seeded");
            CutGrass(AtGround(ux+6,uz+6),9.3f);
            GrowShore(tile,ux,uz);
            Check(tile.stalks==0,"flattened grass not rendered");
            GrowShore(tile,ux+48,uz);GrowShore(tile,ux,uz);
            Check(tile.stalks==0&&grassLoss>0,"grass state retained after near-field cache reuse");
            if(tile.mesh)Destroy(tile.mesh);if(tile.go)Destroy(tile.go);
        }
        Check(leafBudget>=0&&gardenQueue.Count==0,"bounded leaf effects and no work left");
        Debug.Log($"S67_GARDEN {SectorKey} kinds={kinds} hit={plantsHit} cleared={plantsCleared} leaves={leafLoss} grass={grassLoss} mesh={before}/{after} rebuilds={patchChanges}");
    }
}
