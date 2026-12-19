using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    ParticleSystem particles,drops;
    int splashed,particleCount;
    float shake;

    class ChipBody { public GameObject go;public Rigidbody body;public Renderer view;public float size,end; }
    readonly List<ChipBody> chips=new List<ChipBody>();
    int nextChip;
    ParticleSystem Dust(string name,bool collide){
        var go=Node(name,default,null,Effect);
        var ps=go.AddComponent<ParticleSystem>();ps.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        var m=ps.main;
        m.loop=true;m.playOnAwake=false;m.maxParticles=collide?14000:7800;m.simulationSpace=ParticleSystemSimulationSpace.World;
        m.startSpeed=0;m.startSize=.048f;m.gravityModifier=collide?1:.86f;
        m.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
        m.startRotation3D=true;
        var em=ps.emission;em.enabled=false;var sh=ps.shape;sh.enabled=false;
        var col=ps.collision;col.enabled=collide;
        if(collide){
            col.type=ParticleSystemCollisionType.World;col.mode=ParticleSystemCollisionMode.Collision3D;
            col.quality=ParticleSystemCollisionQuality.Medium;col.collidesWith=Terrain|Walls;
            col.bounce=.237f;col.dampen=.44f;col.lifetimeLoss=.183f;col.radiusScale=.9f;
            col.enableDynamicColliders=false;col.maxCollisionShapes=96;
        }
        var shrink=ps.sizeOverLifetime;shrink.enabled=true;
        shrink.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,1),new Keyframe(.65f,.91f),new Keyframe(1,0)));
        var spin=ps.rotationOverLifetime;spin.enabled=true;spin.separateAxes=true;
        spin.x=new ParticleSystem.MinMaxCurve(-5,5);spin.y=new ParticleSystem.MinMaxCurve(-5,5);spin.z=new ParticleSystem.MinMaxCurve(-6,6);
        var r=go.GetComponent<ParticleSystemRenderer>();
        r.renderMode=ParticleSystemRenderMode.Mesh;r.mesh=cube;r.sharedMaterial=Mat("Sparks");r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows=false;ps.Play();return ps;
    }
    void EffectsSetup(){
        particles=Dust("Microcell particles",true);drops=Dust("Foam particles",false);
        for(int i=0;i<96;i++){
            var o=Node("Loose microbrick",default,null,ChipLayer);
            var view=RenderMesh(o,cube,false);Solid(o,default,Vector3.one);
            var rb=o.AddComponent<Rigidbody>();rb.mass=.09f;rb.maxDepenetrationVelocity=4;
            o.SetActive(false);chips.Add(new ChipBody{body=rb,go=o,view=view});
        }
    }
    void Speck(Vector3 p,Vector3 velocity,Color c,float size,float life,bool solid=false){
        var e=new ParticleSystem.EmitParams{position=p,velocity=velocity,startColor=c,startSize=size,startLifetime=life,rotation3D=Random.insideUnitSphere*162};
        (solid?particles:drops).Emit(e,1);particleCount++;
    }
    void Burst(Vector3 p,Color c,int count,float speed,float lo,float hi){
        for(int i=0;i<count;i++){
            Vector3 v=Random.insideUnitSphere;
            Speck(p+v*.143f,v*speed+Up(speed*.412f),Shade(c,Random.Range(.76f,1.19f)),Random.Range(lo,hi),Random.Range(.56f,2.4f),true);
        }
    }
    void Chip(Vector3 p,Color c,Vector3 velocity,float size){
        var a=chips[nextChip++%chips.Count];a.go.SetActive(true);a.size=size;a.end=Time.time+Random.Range(2.84f,6.11f);
        a.go.transform.localScale=Vector3.one*size;a.body.mass=Clamp(size*size*size*15,.023f,.51f);a.body.WakeUp();a.body.position=p;a.body.rotation=Random.rotation;a.body.velocity=velocity;
        a.body.angularVelocity=Random.insideUnitSphere*11;Tint(a.view,c);
    }
    void ChipsFrom(Vector3 p,Vector3 center,Color c,float radius,int removed,Matter kind){
        var delta=(p-center).normalized;
        bool glass=kind==Matter.Glass,wood=kind==Matter.Timber;
        float heft=Clamp(Solids.Bearing[(int)kind],.09f,1.83f);
        float power=(glass?1.22f:wood?1.12f:1)/(1+.24f*heft);
        int n=Clamp(CeilToInt(Sqrt(removed)*(glass?.63f:.41f)),3,56);
        for(int i=0;i<n;i++){
            var a=Random.insideUnitSphere;
            var tint=glass&&i%5==0?C(0xB8EDFF):Shade(c,Random.Range(.77f,1.24f));
            Speck(p+a*Min(.42f,radius*.365f),(delta*3.46f+a*Random.Range(1.76f,7.52f)+Up(2.79f))*power,tint,
                Random.Range(.016f,glass?.046f:wood?.065f:.082f),Random.Range(.69f,2.142f),true);
        }
        if(removed>332&&kind!=Matter.Glass)Chip(p,c,delta*3+Random.insideUnitSphere*4+Up(4),Random.Range(.082f,.186f));
    }
    void Jolt(Vector3 p,float amount){
        shake=Max(shake,amount*Clamp01(24/Max(1,Vector3.Distance(p,Focus))));
    }
    void Splash(Vector3 p,float force){
        p.y=WaterY;splashed++;Ripple(p,force);At("splash",p,Clamp01(force*.109f));
        int n=RoundToInt(Clamp(force*26,60,550));
        for(int i=0;i<n;i++){
            float r=Random.Range(.18f,.89f);
            var dir=Y(Random.Range(0f,360f))*Vector3.right;
            float v=Random.Range(1.5f,force*.594f+1.6f)*(1.23f-r*.544f);
            Speck(p+dir*r,dir*Random.Range(.92f,5.03f)+Up(v),i%4==0?C(0xE4FFFE):i%2==0?C(0x35C7DF):C(0x6CEEE8),Random.Range(.025f,.117f),.146f*v+.113f);
        }
    }
    void StepFragments(){
        FractureStep();
        foreach(var a in chips){
            if(!a.go.activeSelf)continue;
            float left=a.end-Time.time;
            if(left<=0||arena==0&&a.body.position.y<WaterY&&Wet(a.body.position)){
                if(left>0)Ripple(a.body.position,1.56f);
                a.go.SetActive(false);
            }else if(left<.55f)a.go.transform.localScale=Vector3.one*a.size*Max(.02f,left/.55f);
        }
    }
    readonly List<Shell> barriers=new List<Shell>();
    sealed class Prop {
        public GameObject go;
        public string id;
        public Vector3 pos;
        public BoxCollider box;
        public float hp;
        public bool canopy;
        public Color tint;
    }
    readonly Dictionary<Collider,Prop> scenery=new Dictionary<Collider,Prop>();
    readonly List<Vector3> lanterns=new List<Vector3>();
    void Chop(Prop a,float force){
        if(!a.box||!a.box.enabled)return;
        a.hp-=force;if(a.hp>0)return;
        var impactBounds=a.box.bounds;
        a.box.enabled=false;scenery.Remove(a.box);broken++;
        if(a.id=="ObjectiveDoor67"){
            Burst(a.pos+Up(1),C(0x8D7558),23,2.7f,.031f,.092f);
            Destroy(a.go);FlagNavigation(a.pos,3);return;
        }
        if(a.id=="Marker")lanterns.RemoveAll(p=>Flat(p-a.pos).sqrMagnitude<2);
        if(a.id=="CampWindow"||a.id=="CampFurniture"||a.id=="CampLamp"||a.id=="CampWall"){
            // Interior/window fixtures of the rebuilt camp: break into chips and
            // remove the part; the outer walls, slabs and roof stay standing.
            var tc=a.tint;var box=impactBounds;
            int amount=a.id=="CampWindow"?26:a.id=="CampLamp"?10:a.id=="CampWall"?38:30;
            float speed=a.id=="CampWindow"?4.6f:a.id=="CampLamp"?3.0f:4.1f;
            Burst(a.pos,tc,amount,speed,.027f,.13f);
            if(a.id=="CampWindow"){
                for(int g=0;g<4;g++)
                    Burst(a.pos+Random.insideUnitSphere*.32f,C(0xC8E8F4),4,3.4f,.022f,.055f);
            }else{
                int pieces=Clamp(RoundToInt(box.size.x*box.size.z*1.6f),2,7);
                for(int g=0;g<pieces;g++)
                    Chip(a.pos+Random.insideUnitSphere*.25f,tc,Random.insideUnitSphere*2.1f+Up(2.4f),Random.Range(.06f,.16f));
            }
            Destroy(a.go);
            FlagNavigation(a.pos,1.6f);At("snap",a.pos,.46f);
            return;
        }
        var t=a.go.transform;
        var list=models[a.id].joints[0].blocks;
        int k=0;
        foreach(var b in list){
            Color c=b.Paint(0);var p=t.TransformPoint(b.Pos);
            Burst(p,c,3,4.35f,.036f,.137f);
            if(k++%7==0&&k<52)Chip(p,c,Random.insideUnitSphere*4+Up(3),Clamp(b.Size.magnitude*.216f,.09f,.211f));
        }
        if(a.canopy){
            Solid(a.go,Up(2.4f),V(.361f,4.751f,.351f));a.go.layer=CollapseLayer;
            var tree=a.go.AddComponent<Rigidbody>();tree.mass=3;tree.velocity=Up(1)+Random.insideUnitSphere*1.8f;
            tree.angularVelocity=V(2.496f,Random.value,-1.073f);Destroy(a.go,3.54f);
        }else Destroy(a.go);
        At("snap",a.pos,.447f);FlagNavigation(a.pos,2.1f);
    }
    float impactCooldown;
    readonly Collider[] affected=new Collider[64];
    HitStats Displace(Vector3 point,float radius,float force,bool local){
        var hit=new HitStats();
        if(point.y<WaterY+.152f&&Wet(point)){Splash(point,Clamp(force*2.7f,4,22));return hit;}
        GardenImpact(point,radius,ref hit);
        Scar(point,radius,force,ref hit);Scour(point,radius,force,ref hit);
        RailImpact(point,radius,force,ref hit);
        BreakShelters(point,radius,force,ref hit);
        foreach(var h in blocks)h.Damage(this,point,radius,force,ref hit);
        foreach(var h in barriers)h.Damage(this,point,radius,force,ref hit);
        int n=Physics.OverlapSphereNonAlloc(point,radius,affected,1<<Detail);
        for(int i=0;i<n;i++)if(scenery.TryGetValue(affected[i],out var prop)){
            Chop(prop,force*(radius>1?4:.45f));hit.props++;
        }
        if(hit.Changed){
            drilled+=hit.cells;
            if(local){
                personalCells+=hit.cells;
                if(hit.collapses>0)Merit(40,"结构坍塌");
                if(hit.cells>0){
                    cutLabel=Solids.Names[(int)hit.material]+"  /  "+hit.cells.ToString("N0")+" 格";
                    cutStrength=hit.integrity;cutExpires=Time.time+1.36f;
                }
            }
        }
        if(impactCooldown<Time.time){
            At(hit.cells>1300||hit.props>1?"hit":"snap",point,radius>1?.652f:.19f);impactCooldown=Time.time+.075f;
        }
        return hit;
    }
}
