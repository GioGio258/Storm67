using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // A detached section keeps the original voxel mesh. Use the remaining
    // volume for inertia, including material already cut from that piece.
    static float DebrisMass(List<Piece> parts){
        float volume=0;
        foreach(var b in parts){
            float fill=b.damage==null?1:(float)b.damage.count/b.damage.capacity;
            volume+=b.s.x*b.s.y*b.s.z*Max(.12f,Solids.Bearing[(int)b.matter])*fill;
        }
        return Clamp(.48f+volume*1.26f,.64f,32);
    }
    static Rigidbody DynamicPiece(GameObject part,float mass){
        var body=part.AddComponent<Rigidbody>();
        body.mass=mass;
        body.maxDepenetrationVelocity=3.47f;
        body.angularDrag=.26f;body.drag=.048f;
        body.maxAngularVelocity=5;
        body.interpolation=RigidbodyInterpolation.Interpolate;
        body.collisionDetectionMode=CollisionDetectionMode.ContinuousSpeculative;
        return body;
    }
    int staggeredDrops,debrisLandings,debrisWet;
    float nextDebrisSound;
    void FallGroup(Shell h,List<Piece> pack,int level,bool panel,SpanLoss67 sourceSpan=null){
        if(pack==null||pack.Count==0)return;
        var box=new Bounds(pack[0].p,Vector3.zero);
        foreach(var b in pack)box.Encapsulate(new Bounds(b.p,b.s));
        var center=h.origin+box.center;
        var color=pack[0].c;
        if(box.size.sqrMagnitude<.073f||falling.Count>=MaxFalling){
            Burst(center,color,15,3,.044f,.134f);return;
        }
        crackMesh.Reset();
        foreach(var b in pack)b.Draw(crackMesh,null,box.center);
        var part=crackMesh.Place(panel?"脱落墙片":"下落楼板",center);
        part.layer=CollapseLayer;
        var size=Vector3.Min(box.size,V(h.width*.618f,3.9f,h.depth*.618f));
        Solid(part,default,Vector3.Max(size*.815f,Vector3.one*.131f));
        var rb=DynamicPiece(part,DebrisMass(pack));
        Vector3 wall=Flat(box.center).normalized;
        Vector3 lean=h.damageOrigin==default?wall:Flat(h.damageOrigin-h.origin).normalized;
        var push=Flat(center-h.damageOrigin).normalized;
        var fall=(lean*.652f+wall*.41f+push*.236f).normalized;
        var hinge=Vector3.Cross(Vector3.up,fall);
        float distance=h.damageOrigin==default?0:Distance(center,h.damageOrigin);
        float speed=Lerp(2.98f,.72f,InverseLerp(0,26,rb.mass));
        var velocity=fall*speed+push*(panel?1.18f:.39f)-Up(panel?1.84f:1.09f);
        var spin=hinge*Lerp(1.64f,.63f,rb.mass/32)+Random.insideUnitSphere*(panel?1.1f:.39f);
        float lag=panel?0:Min(.51f,level*.098f+Max(0,distance-2.1f)*.0095f);
        float start=Time.time+lag;
        if(lag>.022f){
            rb.isKinematic=true;rb.detectCollisions=false;staggeredDrops++;
        }else{rb.velocity=velocity;rb.angularVelocity=spin;}
        float life=Clamp(Sqrt(Max(1,center.y-Height(center))*.203f)+1.013f,1.39f,3.5f);
        falling.Add(new DebrisBlock{body=rb,mesh=part.GetComponent<MeshFilter>().sharedMesh,c=color,
            source=box.center,sourceSpan=sourceSpan,release=start,velocity=velocity,angular=spin,peakFall=-velocity.y,
            expires=start+life,split=start+.29f,shape=pack.Count>7&&!panel?pack:null,
            crack=start+Clamp(life*.56f+Random.Range(-.198f,.178f),.66f,1.73f)});
        if(!rb.isKinematic)Burst(center,color,20,3.7f,.033f,.095f);
    }
    void ContactPlume(DebrisBlock piece,Vector3 at,bool hard){
        if((cam.transform.position-at).sqrMagnitude>143*143)return;
        SettleDust(piece,at,hard);
        int n=hard?28:9;
        float scale=Clamp(piece.peakFall*.093f,.45f,1.52f);
        for(int k=0;k<n;k++){
            var lateral=Y(k*137.51f)*Vector3.forward;
            var velocity=lateral*Random.Range(.6f,3.2f)*scale+Up(Random.Range(.48f,2.74f));
            Speck(at+lateral*Random.Range(.066f,.677f)+Up(.14f),velocity,piece.c,Random.Range(.028f,.119f),Random.Range(.4f,1.26f),true);
        }
        if(!hard)return;
        Cloud(at+Up(.254f),1.62f*scale*(1-.37f*wetness),4);
        if(Time.time>nextDebrisSound){
            nextDebrisSound=Time.time+.161f;
            At("land",at,.46f*scale);
            Jolt(at,.112f*scale);
        }
    }
    // Burnt-out hulls separate along the existing model's voxel groups. Carry
    // the momentum and holes in the hull across the hand-off to physics. These
    // pieces have the same traffic-free layer and bounded life as falling walls.
    int hullFragments;
    void BreakChassis(Rig vehicle,Vector3 hit){
        if(falling.Count>MaxFalling-14||(cam.transform.position-vehicle.pos).sqrMagnitude>137*137)return;
        var parts=models[chassis[vehicle.type]].joints[0].blocks;
        var groups=new List<int>[5];
        int coat=Coat(vehicle.team);
        for(int i=0;i<parts.Length;i++){
            var part=parts[i];var p=part.Pos;
            int slot=part.Size.z>vehicle.length*.52f||part.Size.x>vehicle.width*.61f?4:(p.x>0?1:0)+(p.z>0?2:0);
            if(groups[slot]==null)groups[slot]=new List<int>();
            groups[slot].Add(i);
        }
        var rot=vehicle.go.transform.rotation;
        for(int k=0;k<groups.Length;k++){
            var pack=groups[k];
            if(pack==null)continue;
            Vector3 pivot=parts[pack[0]].Pos;
            var bounds=new Bounds(pivot,Vector3.zero);
            foreach(int idx in pack)bounds.Encapsulate(new Bounds(parts[idx].Pos,parts[idx].Size));
            pivot=bounds.center;crackMesh.Reset();
            foreach(int idx in pack){
                var part=parts[idx];
                Color tone=Color.Lerp(part.Paint(coat),C(0x2B2928),k==4?.52f:.32f);
                tone.a=1;
                var damage=vehicle.cuts?[idx];
                if(damage!=null)damage.Merge(crackMesh,null,tone,pivot);
                else crackMesh.Box(part.Pos-pivot,part.Size,tone);
            }
            if(crackMesh.Count==0)continue;
            var pos=vehicle.pos+rot*pivot;
            var obj=crackMesh.Place("车体残片",pos);
            obj.transform.rotation=rot;obj.layer=CollapseLayer;
            var size=Vector3.Max(Vector3.one*.128f,Vector3.Min(bounds.size,V(4.27f,2.71f,5.42f))*(k==4?.74f:.61f));
            Solid(obj,default,size);
            float mass=Clamp(size.x*size.y*size.z*2.61f,1.4f,32);
            var rb=DynamicPiece(obj,mass);
            var outwards=Flat(pos-hit).normalized*.48f+rot*XZ((k&1)==0?-.78f:.78f,k<2?-.86f:.86f);
            float separation=k==4?.46f:2.8f-.042f*mass;
            rb.velocity=Vector3.ClampMagnitude(vehicle.v,28)*.79f+outwards*separation+Up(k==4?1.81f:4.73f+.45f*k);
            rb.angularVelocity=Vector3.Cross(Vector3.up,outwards)*separation*.79f+Up(.17f*(k-2));
            falling.Add(new DebrisBlock{body=rb,mesh=obj.GetComponent<MeshFilter>().sharedMesh,
                c=C(0x4D4844),split=Time.time+.19f,expires=Time.time+(vehicle.Air?4.14f:2.91f)});
            hullFragments++;
        }
    }
    // Localise a ground-level failure by face and proximity. The frame,
    // steel supports and the other side of the building remain in place.
    void CollapseWalls(Shell h){
        h.EnsureShell();
        var candidates=new List<Piece>();
        foreach(var b in h.pieces)if(b.band==0&&!Shell.Skeleton(b))candidates.Add(b);
        Vector3 hit=h.damageOrigin-h.origin;
        candidates.Sort((a,b)=>new Bounds(a.p,a.s).SqrDistance(hit).CompareTo(new Bounds(b.p,b.s).SqrDistance(hit)));
        int reserve=Min(Max(3,h.baseline.Length+2),Max(1,h.pieces.Count-2));
        int quota=Min(h.pieces.Count-reserve,CeilToInt(candidates.Count*(h.guarded?.157f:.333f)));
        Vector3 normal=Flat(hit).normalized;
        if(normal.sqrMagnitude<.1f)normal=Vector3.forward;
        var across=Y(90)*normal;
        var groups=new List<Piece>[3];
        float scale=Max(.5f,Min(h.width,h.depth)*.152f);
        for(int j=0;j<quota;j++){
            var piece=candidates[j];
            if(j>0&&new Bounds(piece.p,piece.s).SqrDistance(hit)>Max(4,scale*scale*6.7f))break;
            int i=Clamp(1+RoundToInt(Vector3.Dot(piece.p-hit,across)/scale),0,2);
            if(groups[i]==null)groups[i]=new List<Piece>();
            groups[i].Add(piece);h.pieces.Remove(piece);
        }
        foreach(var pack in groups)FallGroup(h,pack,0,true);
        if(quota>0)Cloud(h.damageOrigin+Up(.44f),1.36f,4);
        if(h.shell!=null&&h.shell.Length>0)h.lost[0]=h.shell[0]*h.resistance*.55f;
        h.damaged=true;
    }
}
