using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Decide from the actual contact, not a blast radius. A hit on a sill or
    // concrete divider must not propagate through it to glass on the far side.
    bool ShatterPane67(RaycastHit hit){
        var col=hit.collider;
        if(!col)return false;
        if(scenery.TryGetValue(col,out var window)){
            if(window.id!="CampWindow"||!window.box.enabled)return false;
            Chop(window,window.hp,hit);
            return true;
        }
        if(!(col is MeshCollider))return false;
        var inside=hit.point-hit.normal*.009f;
        if(field.TryGetValue(PlanTile(inside),out var t)&&t.collider==col)
            return OpenGlazing67(t,inside,hit);

        var go=col.gameObject;
        foreach(var h in blocks){
            if(h.go!=go||h.ruin||h.permanent)continue;
            var at=inside-h.origin;
            for(int i=0;i<h.pieces.Count;i++){
                var b=h.pieces[i];
                if(!b.solid||b.matter!=Matter.Glass||(!b.userPiece&&
                    (!h.gameFrame||b.role!=BuildingGeometry67.Role.Fixture)))continue;
                if(new Bounds(b.p,b.s).SqrDistance(at)>.0001f)continue;
                // Retain the steel trim and mullions. They are non-blocking
                // details and still belong to the frame after a direct hit.
                h.EnsureShell();
                h.lost[b.band]+=b.Weight;h.pieces.RemoveAt(i);
                h.damageOrigin=hit.point;h.damaged=true;
                h.Bake();ChangedGround(h);
                GlassBurst67(hit.point,b.c,-hit.normal);broken++;
                return true;
            }
            break;
        }
        return false;
    }

    // Original facade panes are 25 cm voxels. Do not cut emissive signs,
    // radar domes or trim (which also use glass-like fracture effects).
    // Bound the connected search on continuous glazed curtain walls.
    readonly List<long> paneCells67=new List<long>(384);
    readonly List<Facade> paneTiles67=new List<Facade>(8);
    bool OpenGlazing67(Facade tile,Vector3 inside,RaycastHit hit){
        Vector3 impact=hit.point;
        if(tile.hardnessScale==0)return false;
        var v=Vector3Int.FloorToInt((inside-tile.origin)*4);
        if((uint)v.x>=64||(uint)v.y>=64||(uint)v.z>=64)return false;
        int index=VoxelSupport67.Index(v.x,v.y,v.z);
        if(tile.removed!=null&&tile.removed[index])return false;
        ushort code=tile.grid!=null?tile.grid[index]:VoxelSupport67.ColdCell(tile.runs,index);
        if((code>>12)!=2)return false;
        supportVoxels.Clear();supportSeeds.Clear();
        paneCells67.Clear();paneTiles67.Clear();
        void Visit(long id){
            if(id<0||supportSeeds.Contains(id)||paneCells67.Count>=384)return;
            var cell=ReadSupport(id);
            if((cell.code>>12)!=2||cell.kind!=VoxelSupport67.Present)return;
            var t=cell.tile;
            var p=t.origin+CubeCenter(cell.local);
            if((p-impact).sqrMagnitude>5.8f||!CanCutCell(2,p,NativeRole(p,2,t.keepDesign>=0)))return;
            supportSeeds.Add(id);paneCells67.Add(id);
        }
        Visit(SupportAddress(tile,index));
        if(paneCells67.Count==0){supportVoxels.Clear();return false;}
        lastFootingHit=impact;
        for(int i=0;i<paneCells67.Count;i++){
            long id=paneCells67[i];var cell=ReadSupport(id);var t=cell.tile;
            if(!paneTiles67.Contains(t))paneTiles67.Add(t);
            if(t.grid==null)OpenTile(t);
            if(cell.edge!=null){t.edges.Remove(cell.local);t.colours.Remove(cell.local);}
            RemoveCell(t,cell.local);
            for(int face=0;face<6;face++)Visit(VoxelSupport67.Beyond(id,face));
        }
        lostCells+=paneCells67.Count*125+DetachUnsupported(impact,true);
        foreach(var t in paneTiles67){
            // The next sweep, possibly in this very frame, must see the open
            // aperture and any real obstacle directly behind the pane.
            // A collapse along a tile boundary can recycle any grid that
            // is not pending. Reopen it from the saved removal mask.
            if(t.grid==null)OpenTile(t);
            bool queued=t.pending;Refresh(t);t.pending=queued;districtEdits++;
        }
        FlagNavigation(impact,2.5f);GlassBurst67(impact,Swatch(code),-hit.normal);broken++;
        return true;
    }

    void GlassBurst67(Vector3 at,Color tint,Vector3 through,BoxCollider pane=null){
        At("glass",at,.62f);
        float range2=(Focus-at).sqrMagnitude;
        if(range2>145*145)return;
        int count=range2<34*34?52:range2<69*69?23:8;
        // Thin slivers occupy the actual pane, plus fine chips at the
        // impact point. Their velocity follows the incoming blow.
        var center=pane?pane.transform.TransformPoint(pane.center):at;
        var half=pane?pane.size*.47f:Vector3.one*.17f;
        for(int i=0;i<count;i++){
            var unit=Random.insideUnitSphere;
            bool scatter=pane&&i%3!=0;
            var p=scatter?center+pane.transform.TransformDirection(Vector3.Scale(half,
                V(Random.Range(-1f,1f),Random.Range(-1f,1f),Random.Range(-1f,1f)))):at+unit*.093f;
            float d=Min(1,(p-at).magnitude);
            float w=Random.Range(.026f,scatter?.116f:.058f);
            float speed=Random.Range(1.8f,4.9f)*(1-d*.54f);
            var chip=new ParticleSystem.EmitParams{
                position=p,rotation3D=unit*169,
                velocity=unit*speed+through*Random.Range(.94f,3.38f)+Up(1.15f-.8f*d),
                startSize3D=V(w,w*Random.Range(.38f,1.49f),w*Random.Range(.16f,.39f)),
                startColor=Color.Lerp(tint,C(0xEBFAFF),Random.Range(.09f,1f)),
                startLifetime=Random.Range(.48f,1.38f)
            };
            particles.Emit(chip,1);particleCount++;
        }
    }

    bool SweepToss67(Vector3 from,Vector3 delta,int team,out RaycastHit hit){
        // Recast the original short segment: glass is gone, gravity has
        // already advanced exactly once and no travel or fuse time is lost.
        for(int i=0;i<8;i++){
            if(!TouchWorld(from,delta,team,out hit,true))return false;
            if(!ShatterPane67(hit))return true;
        }
        return TouchWorld(from,delta,team,out hit,true);
    }
}
