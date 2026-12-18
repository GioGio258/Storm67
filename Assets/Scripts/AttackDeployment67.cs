using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    bool AttackFootDeploy=>Assault&&side==0&&!walking;
    bool OpeningAttack=>AttackFootDeploy&&stage==0&&!sites[0].AttackerSecured&&!sites[1].AttackerSecured;
    bool OwnAttackFlag(Site a)=>DesktopRules67.AttackerDeployment(a.owner==0,a.balance,a.bodies[1],a.closed,a.id,FirstActive,stageEnd);
    bool AttackFlagPad(int k,out Vector3 pad){
        pad=default;
        if(!AttackFootDeploy||k<0||k>=SiteCount||!OwnAttackFlag(sites[k]))return false;
        var a=sites[k];float best=float.MaxValue;
        var points=layout.points[k].spawns;
        for(int i=0;i<points.Length;i+=2){
            var p=AtGround(points[i],points[i+1]);
            if(!InFlag(a,p)||!LegalAttackSpawn(p,out var at))continue;
            float d=(at-a.pos).sqrMagnitude;if(d>=best)continue;
            pad=at;best=d;
        }
        if(best<float.MaxValue)return true;
        int center=Cell(a.pos);
        // Look only in the captured footprint. Prefer cover-side dry open cells
        // that still belong to the current legal front and a live foot route.
        int cx=center%NX,cz=center/NX,n=CeilToInt(Min(31,Max(6,a.walkExtent))*.5f);
        for(int x=Max(1,cx-n);x<=Min(NX-2,cx+n);x++)
        for(int z=Max(1,cz-n);z<=Min(NZ-2,cz+n);z++){
            int id=x+z*NX;
            if(footCost[id]==0||footCost[id]>25)continue;
            var p=spot[id];float score=(p-a.pos).sqrMagnitude;
            if(score>=best||!InFlag(a,p)||!LegalAttackSpawn(p,out var at))continue;
            pad=at;best=score;
        }
        return best<float.MaxValue;
    }
    bool LegalAttackSpawn(Vector3 sample,out Vector3 p){
        p=default;
        return GroundZone(0,sample)&&!Wet(sample)&&SafeSpot(sample,out p,.34f,false)&&
            GroundZone(0,p)&&ClosestFoe(p,0,15)==null;
    }
}
