using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Meshes and trails are presentation only. They never own a collider, and
    // neither their lifetime nor their size participates in any hit check.
    enum RoundShape { Slug,Pod,Seeker,Camera,Beacon,Arc,Lob,Drop }
    readonly Dictionary<RoundShape,Mesh> roundMeshes=new Dictionary<RoundShape,Mesh>();
    struct RoundLook {
        public int body,band,tail;
        public float belly,length,width,life;
        public RoundLook(int body,int band,int tail,float belly,float length,float width,float life){
            this.body=body;this.band=band;this.tail=tail;this.belly=belly;this.length=length;this.width=width;this.life=life;
        }
    }
    static readonly RoundLook[] roundLooks={
        new RoundLook(0x686A59,0xD2AD65,0xFFD482,.102f,.54f,.081f,.158f),
        new RoundLook(0x535C71,0xF1BE6D,0xFFC55B,.152f,.73f,.114f,.204f),
        new RoundLook(0x476E83,0xB4E7FF,0xA6E8FF,.179f,.79f,.115f,.233f),
        new RoundLook(0x4B4E5E,0xDCC6F7,0xC4B0FF,.174f,.81f,.113f,.228f),
        new RoundLook(0x56686E,0xF3DEAD,0xFF343B,.218f,.94f,.175f,.323f),
        new RoundLook(0x586554,0xEDD09A,0xFFD68B,.167f,.51f,.098f,.189f),
        new RoundLook(0x595C59,0xF1A866,0xFFDAD2,.197f,.62f,.111f,.216f),
        new RoundLook(0x3F5A68,0xF3C567,0xD4D4BE,.321f,1.31f,.165f,.187f)
    };
    static RoundShape ShapeFor(int kind)=>kind switch {
        PodType=>RoundShape.Pod,TrackedType=>RoundShape.Seeker,TeleType=>RoundShape.Camera,
        CursorType=>RoundShape.Beacon,DeckType=>RoundShape.Arc,LobType=>RoundShape.Lob,
        WingDropType=>RoundShape.Drop,Lob=>RoundShape.Lob,_=>RoundShape.Slug
    };
    static readonly Vector2[] octagon={
        new Vector2(1,.414f),new Vector2(.414f,1),new Vector2(-.414f,1),new Vector2(-1,.414f),
        new Vector2(-1,-.414f),new Vector2(-.414f,-1),new Vector2(.414f,-1),new Vector2(1,-.414f)
    };
    static void Band(Batch b,float start,float end,float lo,float hi,int col,float lit=1){
        for(int i=0;i<8;i++){
            var a=octagon[i];var q=octagon[(i+1)&7];
            b.Quad(V(a.x*lo,a.y*lo,start),V(q.x*lo,q.y*lo,start),
                   V(q.x*hi,q.y*hi,end),V(a.x*hi,a.y*hi,end),C(col,lit));
        }
    }
    Mesh RoundModel(RoundShape shape){
        if(roundMeshes.TryGetValue(shape,out var cached)&&cached)return cached;
        var style=roundLooks[(int)shape];
        var b=new Batch();float r=style.belly,l=style.length;
        Band(b,-l*.5f,-l*.39f,r*.74f,r,style.body);
        Band(b,-l*.39f,-l*.31f,r,r,style.band);
        Band(b,-l*.31f,l*.19f,r,r,style.body);
        Band(b,l*.19f,l*.25f,r,r*.95f,style.band);
        Band(b,l*.25f,l*.5f,r*.95f,r*.19f,style.body);
        b.B(0,0,l*.49f,r*.3f,r*.3f,l*.045f,style.band);
        b.B(0,0,-l*.502f,r*1.2f,r*.68f,l*.037f,0x242B2D);
        if(shape==RoundShape.Pod||shape==RoundShape.Seeker||shape==RoundShape.Camera||
           shape==RoundShape.Beacon||shape==RoundShape.Drop){
            for(int i=0;i<4;i++){
                Quaternion turn=Quaternion.Euler(0,0,i*90);
                b.Box(turn*V(0,r*1.1f,-l*.342f),V(r*.22f,r*.77f,l*.22f),C(style.band),turn);
            }
        }
        if(shape==RoundShape.Beacon){
            // A saturated red marker built into the tail, rather than a world light.
            b.B(0,0,-l*.525f,r*.96f,r*.96f,l*.043f,0xA91422,.15f);
            b.B(0,0,-l*.553f,r*.51f,r*.51f,l*.031f,0xFF393F,.14f);
            b.B(0,0,-l*.573f,r*.24f,r*.24f,l*.022f,0xFFD4CE,.14f);
        }
        var m=b.Bake();m.name="弹体 · "+shape;m.UploadMeshData(true);
        roundMeshes[shape]=m;return m;
    }
    static readonly AnimationCurve roundTaper=AnimationCurve.Linear(0,1,1,.13f);
    TrailRenderer AttachRoundRibbon(Transform t,RoundShape shape){
        RoundLook style=roundLooks[(int)shape];
        var node=Node("飞行色带",V(0,0,-style.length*.54f),t,Effect);
        var trail=node.AddComponent<TrailRenderer>();
        trail.sharedMaterial=Mat("RoundRibbon");trail.time=style.life;trail.widthMultiplier=style.width;
        trail.widthCurve=roundTaper;trail.minVertexDistance=.22f;
        trail.startColor=C(style.tail,.92f);trail.endColor=C(style.tail,0);
        trail.numCapVertices=0;trail.numCornerVertices=1;
        trail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        trail.receiveShadows=false;
        trail.Clear();return trail;
    }
    Transform NewRoundLook(int kind,Vector3 p,Vector3 direction,out TrailRenderer stripe,out MeshRenderer body){
        var shape=ShapeFor(kind);
        var go=Node("在途弹体",p,null,Effect);
        if(direction.sqrMagnitude>.001f)go.transform.rotation=Quaternion.LookRotation(direction);
        body=RenderMesh(go,RoundModel(shape),false);
        stripe=AttachRoundRibbon(go.transform,shape);
        return go.transform;
    }
    sealed class VisualShot {
        public Transform go;
        public TrailRenderer ribbon;
        public Vector3 origin,end;
        public float born,until;
    }
    readonly VisualShot[] displayShots=new VisualShot[16];
    int nextDisplayShot;
    void VisibleShell(Vector3 a,Vector3 b){
        var delta=b-a;float length=delta.magnitude;
        if(length<1.6f)return;
        int k=nextDisplayShot++&(displayShots.Length-1);
        var shot=displayShots[k];
        if(shot==null){
            var go=Node("炮弹飞行示意",a,transform,Effect);
            RenderMesh(go,RoundModel(RoundShape.Slug),false);
            shot=displayShots[k]=new VisualShot{go=go.transform,ribbon=AttachRoundRibbon(go.transform,RoundShape.Slug)};
        }
        shot.go.gameObject.SetActive(true);
        shot.go.SetPositionAndRotation(a,Quaternion.LookRotation(delta));
        shot.ribbon.Clear();shot.ribbon.emitting=true;
        shot.origin=a;shot.end=b;shot.born=Time.time;
        shot.until=shot.born+Clamp(.08f+length*.0022f,.14f,.48f);
    }
    void UpdateVisualShots(float now){
        foreach(var shot in displayShots){
            if(shot==null||shot.until<=0)continue;
            if(now>=shot.until){
                shot.go.gameObject.SetActive(false);shot.ribbon.emitting=false;shot.ribbon.Clear();shot.until=0;
            }else shot.go.position=Vector3.Lerp(shot.origin,shot.end,InverseLerp(shot.born,shot.until,now));
        }
    }
    void ReleaseRoundArt(){
        foreach(var m in roundMeshes.Values)if(m)Destroy(m);
        roundMeshes.Clear();
    }
}
