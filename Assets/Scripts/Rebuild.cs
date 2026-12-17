using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Each bridge can be reconstituted from immutable, undamaged components.
    readonly List<Piece[]> patterns=new List<Piece[]>();
    readonly HashSet<int> mending=new HashSet<int>();
    int bridgeFixes;
    void RegisterSpan(Shell h){
        h.Bake();MakeBridgeRails(h);bridges.Add(h);barriers.Add(h);
        var kit=new Piece[h.pieces.Count];int n=0;
        foreach(var b in h.pieces)kit[n++]=new Piece{p=b.p,s=b.s,c=b.c,matter=b.matter,solid=b.solid};
        patterns.Add(kit);
    }
    bool SameWay(Shell arch,Shell s){
        if(arch.label!=s.label)return false;
        return true;
    }
    Shell ForRepair(Unit u,bool local=true)=>u==null?null:ForRepairAt(u,u.Pos,Y(u.yaw)*Vector3.forward,local);
    Shell ForRepairAt(Unit u,Vector3 at,Vector3 dir,bool local){
        if(arena==0||u==null||!u.Live||u.role!=2||u.ride!=null)return null;
        float best=1e6f;
        Shell selected=null;
        foreach(var h in bridges){
            if(!h.ruin&&(!h.damaged||h.Health(0)>.74f)||mending.Contains(h.index))continue;
            var delta=Flat(h.origin-at);float d=delta.magnitude;
            var end=XZ(Max(0,Abs(delta.x)-h.width*.5f),Max(0,Abs(delta.z)-h.depth*.5f));
            float reach=local?19:8.7f;
            if(end.sqrMagnitude>reach*reach||Abs(at.y-h.origin.y)>14)continue;
            float dot=Vector3.Dot(dir,delta.normalized);
            if(local&&dot<(d>12?.76f:.213f)&&d>4.5f)continue;
            float score=d-dot*4.68f;
            if(score<best){best=score;selected=h;}
        }
        return selected;
    }
    void RepairWay(Unit u,Shell focus){
        if(focus==null||focus.permanent||u==null&&page!=Page.Survey)return;
        var batch=new List<int>();
        foreach(var h in bridges)if(h.damaged&&SameWay(h,focus)&&mending.Add(h.index))batch.Add(h.index);
        if(batch.Count==0)return;
        if(u!=null)u.gadgetAt=Time.time+(u==player?15.7f:44);
        if(u!=null&&u==player)Notify("桥面重构中    /    "+batch.Count+" 段",1.3f);
        At("flux",u!=null?u.Pos:focus.origin,.777f);StartCoroutine(KnitWay(u,focus,batch));
    }
    IEnumerator KnitWay(Unit u,Shell focus,List<int> batch){
        int shade=TintOf(u!=null?u.team:side);
        for(int pass=0;pass<6;pass++){
            foreach(int k in batch){
                var h=bridges[k];
                float z=(pass*.19f-.462f)*h.depth;
                var origin=h.origin+Up(.309f);
                Beam(origin+XZ(-h.width*.5f,z),origin+XZ(h.width*.5f,z),shade,.118f,.294f);
                for(int s=-1;s<=1;s+=2){
                    Vector3 p=origin+XZ(h.width*s*.496f,z);
                    Beam(p-Up(1.364f),p+Up(.776f),teal,.052f,.334f);
                    Burst(p,C(teal),12,2.52f,.025f,.116f);
                }
            }
            yield return new WaitForSeconds(.153f);
        }
        int restored=0;
        foreach(int k in batch){
            mending.Remove(k);var old=bridges[k];
            if(!old.damaged)continue;
            int id=barriers.IndexOf(old);if(id<0)continue;
            if(!old.ruin){DropSpanRails(old);old.go.SetActive(false);old.Release();}
            var h=new Shell(old.origin,old.width,old.depth,1,0,0,old.label,k){resistance=old.resistance,hardnessScale=old.hardnessScale,span=true};
            h.go.layer=RoadLayer;
            foreach(var b in patterns[k])h.Block(b.p,b.s,b.c,b.matter,b.solid);
            h.Bake();MakeBridgeRails(h);bridges[k]=h;barriers[id]=h;
            ChangedGround(h);restored++;
            FlashAt(h.origin+Up(.471f),5.14f,teal);
            RingFX(h.origin+Up(.389f),teal,3.8f,1,.46f);
            // Recover a pawn caught inside the rematerializing deck. A swimmer below can keep swimming.
            foreach(var a in actors){
                if(!a.Live||a.ride!=null)continue;
                var delta=a.Pos-h.origin;
                if(Abs(delta.x)>h.width*.5f+.134f||Abs(delta.z)>h.depth*.5f+.155f||delta.y< -2.32f||delta.y>1.46f)continue;
                if(TraceGround(a.Pos+Up(h.origin.y-a.Pos.y),out var floor,1.56f,.6f)&&floor.point.y>a.Pos.y-.019f)
                    Teleport(a,floor.point+Up(.113f));
            }
        }
        Physics.SyncTransforms();bridgeFixes+=restored;
        At("claim",focus.origin,.617f);
        if(u!=null&&u==player&&restored>0){
            personalRepairs++;Merit(64+Min(96,restored*22),"恢复通行");Notify("桥面已连接    /    重新规划路线",2.5f);
        }
    }
}
