using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Purely visual. The stream neither consumes gameplay RNG nor affects visibility tests.
    const int MaxAsh=640;
    struct Puff {
        public Vector3 pos,velocity;
        public float age,life,size,drag,lift,floor,swirl,stretch;
        public Color tint;
        public Rig damagedRig;
    }
    readonly Puff[] ash=new Puff[MaxAsh];
    readonly int[] ashOrder=new int[MaxAsh];
    readonly float[] ashDepth=new float[MaxAsh];
    readonly List<Vector3> ashPoints=new List<Vector3>(MaxAsh*4);
    readonly List<Vector4> ashUV=new List<Vector4>(MaxAsh*4);
    readonly List<Color32> ashTint=new List<Color32>(MaxAsh*4);
    readonly List<int> ashIndices=new List<int>(MaxAsh*6);
    Mesh ashMesh;
    MeshRenderer ashRenderer;
    Texture2D ashTexture;
    uint grit=0x47e61c2bu;
    float dustGain=1;
    int ashCursor,ashLive,ashMax,ashMuzzle,ashCrumble,ashContact,ashSpray,ashTrack;
    float Grain(){
        uint x=grit;x^=x<<13;x^=x>>17;x^=x<<5;grit=x;
        return (x&65535)/65536f;
    }
    void BuildAsh(){
        ashMesh=new Mesh{name="浮尘与飞沫"};ashMesh.MarkDynamic();
        ashRenderer=RenderMesh(Node("风尘",default,null,Effect),ashMesh,false,Mat("Particles67"));
        ashRenderer.enabled=false;
        const int n=64;
        var data=new Color32[n*n];
        for(int i=0;i<data.Length;i++)data[i]=new Color(Grain(),Grain(),Grain(),Grain());
        ashTexture=new Texture2D(n,n,TextureFormat.RGBA32,true,true);
        ashTexture.wrapMode=TextureWrapMode.Repeat;ashTexture.filterMode=FilterMode.Bilinear;
        ashTexture.SetPixels32(data);ashTexture.Apply(true,true);
        ashRenderer.sharedMaterial.SetTexture("_Grit",ashTexture);
    }
    bool DustNear(Vector3 p,float range=178){
        return dustGain>.001f&&ashMesh&&(p-cam.transform.position).sqrMagnitude<range*range;
    }
    void PuffAt(Vector3 p,Vector3 velocity,Color tint,float size,float life,float lift,
                float drag=2.4f,float stretch=1,float delay=0,Rig damagedRig=null){
        int n=ashCursor;
        ashCursor=(ashCursor+1)%(detail==0?320:MaxAsh);
        float variance=.85f+.26f*Grain();
        float shade=.91f+.16f*Grain();
        tint.r*=shade;tint.g*=shade;tint.b*=shade;
        tint.a=Min(.9f,tint.a*dustGain);
        float floor=arena==0?Max(Height(p),WaterY):Height(p);
        ash[n]=new Puff{pos=p,velocity=velocity,tint=tint,damagedRig=damagedRig,size=size*variance,age=-delay,
            life=life*(1.17f-.32f*Grain()),drag=drag,lift=lift,swirl=Grain()*6.28f,stretch=stretch,
            floor=Min(p.y,floor+.09f)};
    }
    void GroundWave(Vector3 p,float radius,int count,float speed,bool spray,float delay=0){
        if(!DustNear(p))return;
        if(spray)ashSpray++;
        float dry=1-.68f*wetness;
        float offset=Grain()*360;
        var tint=spray?C(0xC7F1FF,.54f):C(arena==0?0xC7B497:0xBAAD9C,.54f*dry);
        if(detail==0)count=Max(1,count*2/3);
        for(int j=0;j<count;j++){
            Vector3 v=Y(j*137.51f+offset)*Vector3.forward;
            var start=p+v*(radius*(.12f+.47f*Grain()))+Up(.06f+radius*.09f);
            var vel=v*(speed*(.63f+.56f*Grain()))+Up((spray?2.8f:.54f+radius*.23f)*(.46f+Grain()));
            PuffAt(start,vel,tint,radius*(.64f+Grain()*.48f),spray?.96f:1.96f+.31f*radius,
                spray?-4.5f:.26f,2.1f,spray?1.35f:.65f+.24f*Grain(),delay+.085f*Grain());
        }
    }
    void HotColumn(Vector3 p,float r,int count){
        if(!DustNear(p,226))return;
        if(detail==0)count=Max(2,count*2/3);
        for(int i=0;i<count;i++){
            Vector3 d=Y(Grain()*360)*Vector3.forward;
            bool darken=(i%3)!=0;
            var tint=darken?C(0x575456,.68f):C(0x898079,.6f);
            PuffAt(p+d*.26f*r+Up(r*.21f),d*(r*Grain()*1.78f)+Up(1.35f+Grain()*.87f*r),tint,
                (.68f+.57f*Grain())*r,2.17f+.45f*r,1.41f+.78f*Grain(),1.71f,1.13f,i*.041f);
        }
    }
    void PushBlast(Vector3 at,float r,bool big){
        if(!DustNear(at))return;
        bool wet=Wet(at)&&at.y<WaterY+1.34f;
        float radius=Clamp(.275f*r,.57f,2.71f);
        if(!wet&&big)HotColumn(at,radius*1.07f,8);
        if(!wet&&at.y-Height(at)>radius*1.8f){
            if(!big)PuffAt(at,Up(.63f),C(0x999189,.43f),radius,1.18f,.24f);
            return;
        }
        if(wet)at.y=WaterY;
        else at.y=Min(at.y,Height(at)+.33f);
        GroundWave(at,radius,big?15:5,radius*4.26f,wet);
    }
    bool DamagedRigVisible(Rig r)=>PresentationTuning67.DamageSmoke(r.hp,r.max,!r.blocked)&&r.go&&r.go.activeInHierarchy;
    void RigDamagePlume(Rig r){
        if(!DamagedRigVisible(r)||Time.time<r.nextDamageSmokeAt||!DustNear(r.pos,238))return;
        float health=r.hp/r.max;
        r.nextDamageSmokeAt=Time.time+PresentationTuning67.SmokeInterval(health);
        float severity=1-Clamp01(health/PresentationTuning67.SmokeThreshold);
        var source=r.go.transform.TransformPoint(V(r.width*.16f,r.height*.74f,-r.length*.32f));
        var tint=Color.Lerp(C(0x62666C,.76f),C(0x38373A,.86f),severity);
        PuffAt(source,Up(1.4f+severity)+r.v*.24f,tint,r.Air?.91f:.69f,2.05f+severity*.52f,
            1.81f+severity*.74f,1.29f,1.19f,damagedRig:r);
    }
    void GunSmoke(Rig r,Vector3 from,Vector3 dir,bool large){
        if(!DustNear(from,large?216:126))return;
        if(!large&&Time.time<r.nextSmokeAt)return;
        r.nextSmokeAt=Time.time+.102f;
        ashMuzzle++;
        float scale=large?(r.Heavy?1.46f:r.Air?.85f:1.09f):.46f;
        var sideward=Vector3.Cross(Vector3.up,dir).normalized;
        int count=large?10:3;
        for(int i=0;i<count;i++){
            var axes=sideward*((i%2==0?1:-1)*(.16f+Grain()));
            var p=from+(axes*.21f+dir*Grain())*scale;
            var vel=dir*(2.76f+Grain()*4)+axes*(2.55f+1.8f*Grain())+Up(.54f+Grain());
            PuffAt(p,vel*scale+r.v*.18f,i%4==0?C(0x858684,.56f):C(0xD0CDC6,.47f),
                scale*(.85f+Grain()*.37f),large?1.87f:.84f,.74f,3.19f,1,i*.007f);
        }
        if(!large)return;
        bool spray=Wet(from);
        float y=spray?WaterY:Height(from);
        if(from.y-y>5.3f||from.y<y-.5f)return;
        var contact=V(from.x,y+.03f,from.z);
        GroundWave(contact,scale*1.13f,16,6.4f*scale,spray,.024f);
    }
    void WakeDust(Rig r,Vector3 heading,Vector3 across){
        if(!DustNear(r.pos,90)||Time.time<r.wadeUntil)return;
        ashTrack++;
        var rear=r.pos-heading*(r.length*.42f*Mathf.Sign(r.speed));
        bool spray=Wet(rear);
        for(int j=-1;j<=1;j+=2){
            var p=rear+across*(j*r.width*.41f)+Up(.21f);
            var tint=spray?C(0xBCF4FF,.31f):C(0xB8AC97,.29f*(1-wetness*.84f));
            PuffAt(p,-r.v*.21f+Up(.91f)+across*j*1.2f,tint,.59f+Abs(r.speed)*.019f,
                1.27f,.27f,2.57f,.87f);
        }
    }
    void BuildingDust(Shell h,int band,int floors){
        var root=h.origin+Up(band*3.2f+.29f);
        if(!DustNear(root,233))return;
        ashCrumble++;
        int count=detail==0?16:34;
        float sz=Clamp((h.width+h.depth)*.139f,1.29f,4.1f);
        for(int i=0;i<count;i++){
            float side=i%2==0?1:-1;
            var outDir=i%4<2?XZ(side,0):XZ(0,side);
            float along=Grain()-.5f;
            var p=root+XZ(h.width*(outDir.x==0?along:.44f*outDir.x),h.depth*(outDir.z==0?along:.44f*outDir.z));
            float level=i%3==0?Grain()*Min(floors*3,12):.11f;
            var dust=C(i%3==0?0x988B7C:0xC4BBAD,.58f*(1-.36f*wetness));
            PuffAt(p+Up(level),outDir*(3.21f+Grain()*5.84f)+Up(Grain()*1.98f),dust,
                sz*(.78f+Grain()*.34f),3.28f+Grain()*1.57f,.33f,1.97f,1,.038f*level+.17f*Grain());
        }
    }
    void FragmentTrail(ref DebrisBlock b,Vector3 p){
        if(b.landed||b.nextHaze>Time.time||b.peakFall<3.4f||b.body.mass<2.2f||!DustNear(p,113))return;
        b.nextHaze=Time.time+.168f+Grain()*.14f;
        var vel=b.body.velocity;
        PuffAt(p+Up(.39f),vel*.18f,C(0xBCAFA1,.32f),Min(1.43f,.48f+b.body.mass*.047f),1.49f,.44f);
    }
    void SettleDust(DebrisBlock b,Vector3 at,bool hard){
        if(!DustNear(at))return;
        ashContact++;
        float strength=Clamp(Sqrt(b.body.mass)*.179f+b.peakFall*.086f,.42f,2.46f);
        var size=hard?strength:strength*.6f;
        bool spray=Wet(at)&&at.y<WaterY+.74f;
        GroundWave(at,size,hard?10:4,2.11f+size*3.17f,spray);
        if(!spray&&hard)PuffAt(at+Up(.42f),Up(3.47f),C(0xAD9F8D,.64f),size*1.48f,3.32f,.66f,1.6f);
    }
    void AshFrame(float dt){
        if(!ashMesh)return;
        var eye=cam.transform.position;
        var forward=cam.transform.forward;
        var right=cam.transform.right;var up=cam.transform.up;
        int visible=0;ashLive=0;
        var gust=V(.92f+rain*1.93f,0,.24f+.37f*Sin(Time.time*.89f));
        int n=ash.Length;
        for(int i=0;i<n;i++){
            ref var a=ref ash[i];
            if(a.age>=a.life)continue;
            if(a.damagedRig!=null&&!DamagedRigVisible(a.damagedRig)){
                a=default;continue;
            }
            a.age+=dt;
            if(a.age<0||a.age>=a.life)continue;
            ashLive++;
            var flow=gust+V(.24f*Cos(a.swirl+a.age*2),a.lift,.28f*Sin(a.swirl+a.age));
            a.velocity=Vector3.Lerp(a.velocity,flow,dt*a.drag);
            a.pos+=a.velocity*dt;
            if(a.pos.y<a.floor){
                a.pos.y=a.floor;
                a.velocity.y=Max(0,a.velocity.y);
                if(a.lift<0)a.age+=dt*2;
            }
            var delta=a.pos-eye;
            float depth=Vector3.Dot(delta,forward);
            if(depth<.28f||depth>262||Abs(Vector3.Dot(delta,right))>depth*2.3f+a.size*2)continue;
            // Back to front, stable across frames. No per-puff GameObject or GC.
            int j=visible++;
            while(j>0&&ashDepth[ashOrder[j-1]]<depth){ashOrder[j]=ashOrder[j-1];j--;}
            ashOrder[j]=i;ashDepth[i]=depth;
        }
        ashMax=Max(ashMax,ashLive);
        ashRenderer.enabled=visible!=0;
        if(visible==0)return;
        ashPoints.Clear();ashUV.Clear();ashTint.Clear();ashIndices.Clear();
        for(int k=0;k<visible;k++){
            int i=ashOrder[k];
            ref var a=ref ash[i];
            float f=Clamp01(a.age/a.life),grow=1-(1-f)*(1-f)*(1-f);
            float size=a.size*(.34f+1.13f*grow);
            float angle=a.swirl+.17f*Sin(a.swirl)*a.age;
            float c=Cos(angle)*size,s=Sin(angle)*size;
            var u=right*c+up*s*a.stretch;
            var v=up*c*a.stretch-right*s;
            float distance=ashDepth[i];
            Color color=a.tint;
            color.a*=Clamp01((distance-.31f)/(.42f+size*.87f))*Clamp01((264-distance)/64)
                 *Min(1,a.age*18+.13f)*(1-f*f)*(1-f*.58f);
            if(color.a<.004f)continue;
            int b=ashPoints.Count;
            ashPoints.Add(a.pos-u-v);ashPoints.Add(a.pos-u+v);ashPoints.Add(a.pos+u+v);ashPoints.Add(a.pos+u-v);
            for(int t=0;t<4;t++)ashTint.Add(color);
            ashUV.Add(new Vector4(-1,-1,a.swirl,f));ashUV.Add(new Vector4(-1,1,a.swirl,f));
            ashUV.Add(new Vector4(1,1,a.swirl,f));ashUV.Add(new Vector4(1,-1,a.swirl,f));
            ashIndices.Add(b);ashIndices.Add(b+1);ashIndices.Add(b+2);
            ashIndices.Add(b);ashIndices.Add(b+2);ashIndices.Add(b+3);
        }
        ashMesh.Clear();
        if(ashPoints.Count==0){ashRenderer.enabled=false;return;}
        ashMesh.SetVertices(ashPoints);ashMesh.SetUVs(0,ashUV);ashMesh.SetColors(ashTint);
        ashMesh.SetTriangles(ashIndices,0,true);
    }
}
