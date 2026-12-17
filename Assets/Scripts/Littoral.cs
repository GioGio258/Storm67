using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // A small rolling mesh cache. Only close-up grass, broken coral and pebbles use
    // geometry. These details have no colliders and use an independent random stream.
    sealed class CoastPatch {
        public int x,z,quality;
        public bool built,dirty;
        public int stalks;
        public Mesh mesh;
        public GameObject go;
    }
    const int PatchSide=12;
    readonly CoastPatch[] shoreDetail=new CoastPatch[25];
    readonly Batch coastBatch=new Batch();
    int coastWork;
    float TriangleHeight(float x,float z){
        int i=FloorToInt(x),j=FloorToInt(z),k=Corner(i,j);
        float a=x-i,b=z-j;
        // Match the exact diagonal of the collision and render grid.
        if(a+b<=1)return .01f*((1-a-b)*elevations[k]+a*elevations[k+1]+b*elevations[k+TerrainSize]);
        return .01f*((a+b-1)*elevations[k+TerrainSize+1]+(1-a)*elevations[k+TerrainSize]+(1-b)*elevations[k+1]);
    }
    void GrowShore(CoastPatch t,int x,int z){
        t.x=x;t.z=z;t.quality=detail;t.built=true;t.dirty=false;t.stalks=0;
        var rng=new System.Random(unchecked(x*736483+z*15485863+67));
        float Rand()=> (float)rng.NextDouble();
        int rgbGreen=0x789F4A,rgbGold=0xD5B465;
        var m=coastBatch;m.Reset();
        int count=detail==2?425:239;
        for(int j=0;j<count;j++){
            float u=x+Rand()*PatchSide,w=z+Rand()*PatchSide;
            int k=Corner(RoundToInt(u),RoundToInt(w));
            if(routes[k]!=0||undisturbed[k]-elevations[k]>1||BridgeFoot(u,w)||Foundation(XZ(u,w),.3f))continue;
            float y=TriangleHeight(u,w);
            if(y<WaterY+.057f||Abs(y-TriangleHeight(u+.32f,w-.12f))>.198f)continue;
            float green=albedo[3*k+1]-albedo[3*k];
            float noise=PerlinNoise(107+u*.318f,191+w*.318f);
            float small=Rand();
            var pos=V(u,y,w);
            if(green>4&&y> -1.53f&&noise>.345f&&small<Min(.912f,noise*1.12f)){
                float height=(.108f+Rand()*.162f)*SmoothStep(.31f,1,InverseLerp(.3f,.714f,noise));
                var baseCol=Color.Lerp(C(rgbGreen),C(0x9DAE45),Rand());
                if(Rand()<.115f)baseCol=Color.Lerp(baseCol,C(rgbGold),.68f);
                // Keep the same sample sequence after cutting so adjacent plants never move.
                bool hidden=GrassCut(u,w);
                int stalks=3+(int)(Rand()*4);
                for(int s=0;s<stalks;s++){
                    float angle=360*Rand();
                    var q=Quaternion.Euler(12+38*Rand(),angle,2);
                    var root=pos+Y(angle)*XZ(0,.009f+Rand()*.104f);
                    root.y=TriangleHeight(root.x,root.z)-.027f;
                    float h=height*(.527f+Rand()*.704f);
                    var tone=Color.Lerp(baseCol,C(0x58713A),Rand()*.407f);
                    float width=.019f+Rand()*.026f;
                    if(hidden)continue;
                    t.stalks++;
                    m.Box(root+q*Up(h*.47f),V(width,h,.018f),tone,q);
                    if(s==0&&h>.143f&&small<.291f)
                        m.Box(root+q*Up(h),V(.017f,.047f,.018f),C(rgbGold),q);
                }
            }else if(green<12&&small<(y< -1.68f?.278f:.136f)*(.47f+noise)){
                float scale=.026f+Pow(Rand(),3)*.116f;
                bool shell=y< -1.06f&&Rand()>.58f;
                var stone=shell?Color.Lerp(C(0xC9957A),C(0xF9ECD1),Rand()):Color.Lerp(C(0x726953),C(0xBAA482),Rand());
                var q=Quaternion.Euler(Rand()*17,Rand()*360,-11+20*Rand());
                m.Box(pos+Up(scale*.049f),V(scale,.337f*scale,.742f*scale),stone,q);
                if(shell){
                    m.Box(pos+q*V(.043f*scale,.219f*scale,0),V(.448f*scale,.11f*scale,.52f*scale),C(0xF3E4CD),q);
                }
            }
        }
        if(m.Count==0){if(t.go)t.go.SetActive(false);return;}
        if(!t.go){
            t.go=m.Place("潮间带细节",default,true);
            t.mesh=t.go.GetComponent<MeshFilter>().sharedMesh;
        }else{m.Bake(t.mesh);t.go.SetActive(true);}
    }
    void RefreshShore(Vector3 eye){
        if(arena!=0)return;
        if(detail==0||eye.y>21||Abs(eye.x)>339||Abs(eye.z)>277){
            if(coastWork==0)return;
            foreach(var t in shoreDetail)if(t!=null){
                t.built=false;if(t.go)t.go.SetActive(false);
            }
            coastWork=0;return;
        }
        int cx=FloorToInt(eye.x/PatchSide),cz=FloorToInt(eye.z/PatchSide);
        float best=1e6f;
        int target=-1,nx=0,nz=0;
        var forward=Flat(cam.transform.forward);
        for(int i=-2;i<=2;i++)for(int j=-2;j<=2;j++){
            int b=((cx+i+1000)%5)+5*((cz+j+1000)%5);
            int x=(cx+i)*PatchSide,z=(cz+j)*PatchSide;
            var t=shoreDetail[b];
            if(t!=null&&t.built&&!t.dirty&&t.x==x&&t.z==z&&detail==t.quality)continue;
            var p=XZ(x+PatchSide*.5f,z+PatchSide*.5f)-Flat(eye);
            float priority=p.sqrMagnitude-Vector3.Dot(p,forward)*8;
            if(priority<best){best=priority;target=b;nx=x;nz=z;}
        }
        if(target<0)return;
        if(shoreDetail[target]==null)shoreDetail[target]=new CoastPatch();
        GrowShore(shoreDetail[target],nx,nz);coastWork++;
    }
    void ClearShore(Vector3 p,float r){
        if(arena==0)foreach(var t in shoreDetail){
            if(t==null||!t.built||Abs(p.x-t.x-PatchSide*.5f)>r+7||Abs(p.z-t.z-PatchSide*.5f)>r+7)continue;
            if(t.go)t.go.SetActive(false);t.built=false;
        }
    }
}
