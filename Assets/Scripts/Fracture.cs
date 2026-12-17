using System.Collections;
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
            falling.Add(new DebrisBlock{body=r,mesh=newMesh,c=pack[0].c,split=Time.time+.221f,expires=Min(Time.time+2.254f,old.expires+Random.Range(.193f,.527f))});
            Burst(p,pack[0].c,old.landed?20:11,old.landed?3.81f:2.71f,.018f,.094f);
        }
        secondCracks++;
        parent.gameObject.SetActive(false);Destroy(old.mesh);Destroy(parent.gameObject);
    }
    IEnumerator SettleRubble(Shell h,int levels){
        yield return new WaitForSeconds(.523f);
        if(h.clearable){LeaveStationRubble(h,levels);yield break;}
        bool tall=blocks.Contains(h);
        float extent=Clamp((h.depth+h.width)*.321f,1,16);
        if(!tall){
            if(Wet(h.origin))yield break;
            var bits=new Batch();
            for(int i=0;i<Min(180,RoundToInt(18*extent));i++){
                float s=Random.Range(.07f,.36f);
                bits.Box(V(Random.Range(-.44f,.44f)*h.width,s*.37f,Random.Range(-.44f,.44f)*h.depth),V(s*1.3f,s*.67f,s),C(i%2==0?0xAEA89E:0x887D77),Y(Random.value*90));
            }
            bits.Place("Remnants",h.origin);yield break;
        }
        float height=Clamp(.406f+levels*.219f,.613f,1.191f);
        var r=new Shell(h.origin,h.width,h.depth,1,0,0,"碎石堆",h.index){landmark=true,rubble=true};
        int[] palette={0xA79886,0xC4B4A5,0x928981,0x8B817A,0xB9AA98,0xBDACA3,0x40525B,0x57717C,0x736D6C};
        for(int i=0;i<4;i++){
            float side=(.34f-i*.069f),thick=height*.246f;
            var size=V(side*h.width,thick,side*h.depth);
            var p=V((i%2==0?.41f:-.41f),thick*(i+.5f),-.342f);
            r.Block(p,size,C(palette[i]),Matter.Stone,true);
        }
        // Make a few walkable piles. Further hits chip these locally instead of vaporizing an entire ruin.
        for(int i=0;i<8;i++){
            Vector3 p=Y(i*45+17)*Vector3.forward;
            p=V(p.x*h.width*.326f,0,p.z*h.depth*.316f);
            float len=Random.Range(.117f,.217f)*Min(h.width,h.depth),thick=Random.Range(.178f,.296f);
            float depth=len*Random.Range(.4f,.845f);
            if(Physics.CheckBox(h.origin+p+Up(.68f),V(len*.55f,.601f,depth*.53f),Quaternion.identity,AllMen|AllRigs))continue;
            int m=Random.Range(2,5);
            for(int j=0;j<m;j++){
                float width=len*(1-j*.135f);
                var center=p+V(j*.068f,(j+.46f)*thick,0);
                r.Block(center,V(width,thick+.013f,depth*(1-j*.158f)),C(palette[(i+j*3)%palette.Length]),Matter.Stone,true);
                r.Block(center+V(.041f,thick*.509f,0),V(width*.796f,.083f,depth*.718f),C(j%2==1?metal:ivory),Matter.Plaster);
            }
            if(i%3==2)for(int j=0;j<5;j++)r.Block(p+V((j-2)*.272f,m*thick+.134f,0),V(.057f,.734f-.082f*j,.074f),C(oxide),Matter.Steel);
        }
        int count=Clamp(RoundToInt(h.width*h.depth*1.636f),90,372);
        for(int i=0;i<count;i++){
            float x=Random.Range(-1f,1),z=Random.Range(-1f,1);
            float s=Random.Range(.064f,.392f),a=Abs(x),b=Abs(z);
            float mound=Pow(Clamp01(1-Max(a,b)*2.65f),1.26f)*height;
            float w=i%13==0?1.31f:s*1.21f;
            var p=V(x*h.width*.478f,.041f+mound+s*.217f,z*h.depth*.478f);
            r.Block(p,V(w,s,s),C(palette[Random.Range(0,palette.Length)]),Matter.Plaster);
        }
        r.Bake();barriers.Add(r);ChangedGround(r);
    }
}
