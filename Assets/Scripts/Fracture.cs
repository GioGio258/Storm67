using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // At most a few clumps are divided each frame. Retain the actual wall pieces, openings and trims.
    const int MaxFalling=188;
    int secondCracks,impactCracks;
    static readonly Batch crackMesh=new Batch();
    void DivideMass(DebrisBlock old){
        var parent=old.body;
        bool alongX=old.mesh.bounds.size.x>old.mesh.bounds.size.z;
        var sectors=new List<Piece>[] {new List<Piece>(),new List<Piece>(),new List<Piece>()};
        float w=Max(1,alongX?old.mesh.bounds.size.x:old.mesh.bounds.size.z);
        foreach(var b in old.shape){
            Vector3 offset=b.p-old.source;
            int k=Clamp(FloorToInt(1.5f+(alongX?offset.x:offset.z)/w*3.35f),0,2);
            sectors[k].Add(b);
        }
        foreach(var pack in sectors){
            if(pack.Count==0)continue;
            var bounds=new Bounds(pack[0].p,Vector3.zero);
            foreach(var b in pack)bounds.Encapsulate(new Bounds(b.p,b.s));
            var delta=parent.rotation*(bounds.center-old.source);
            Vector3 p=parent.position+delta;
            if(bounds.size.sqrMagnitude<.34f){Burst(p,pack[0].c,16,5.32f,.03f,.112f);continue;}
            crackMesh.Reset();
            foreach(var b in pack)b.Draw(crackMesh,null,bounds.center);
            var part=crackMesh.Place("Broken frame",p);part.layer=CollapseLayer;
            part.transform.rotation=parent.rotation;
            Vector3 dim=Vector3.Max(Vector3.one*.152f,Vector3.Min(bounds.size,V(5.15f,3.8f,5.15f))*.724f);
            Solid(part,default,dim);
            var r=DynamicPiece(part,DebrisMass(pack));
            r.velocity=parent.GetPointVelocity(p)+delta.normalized*(old.landed?.764f:1.21f);
            r.angularVelocity=parent.angularVelocity+Random.insideUnitSphere*(old.landed?1.26f:2.12f);
            var newMesh=part.GetComponent<MeshFilter>().sharedMesh;
            falling.Add(new DebrisBlock{body=r,mesh=newMesh,c=pack[0].c,sourceSpan=old.sourceSpan,split=Time.time+.221f,expires=Min(Time.time+2.254f,old.expires+Random.Range(.193f,.527f))});
            Burst(p,pack[0].c,old.landed?20:11,old.landed?3.81f:2.71f,.018f,.094f);
        }
        secondCracks++;
        parent.gameObject.SetActive(false);Destroy(old.mesh);Destroy(parent.gameObject);
    }
}
