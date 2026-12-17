using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    Light sunLight;
    Transform closeSea;
    Vector4[] ripples=new Vector4[8];
    float clockHour=15.42f,night,frameStep;
    int rippleIndex;
    
    Mesh halo,shoreMesh,seaMesh;
    Texture2D coast;
    Material shoreMat;
    int activeHalos;
    readonly List<MeshRenderer> halos=new List<MeshRenderer>(34);
    void ReleaseAtmosphere(){
        if(halo)Destroy(halo);
        if(shoreMesh)Destroy(shoreMesh);
        if(seaMesh)Destroy(seaMesh);
        if(shoreMat)Destroy(shoreMat);
        Shader.SetGlobalVector("AM_Volume67",Vector4.zero);
        if(coast){Mat("Sea").SetTexture("_Coast",null);Destroy(coast);}
    }
    void Daylight(){
        sunLight=Node("西海日光").AddComponent<Light>();
        sunLight.type=LightType.Directional;sunLight.shadows=LightShadows.Soft;
        sunLight.shadowBias=.026f;sunLight.shadowNormalBias=.29f;sunLight.shadowStrength=.91f;
        RenderSettings.sun=sunLight;
        RenderSettings.skybox=Mat("Skies");
        var b=new Batch();b.Face(V(-.5f,-.5f,0),Vector3.right,Vector3.up,Vector3.forward,1,1,Color.white);
        halo=b.Bake();
        for(int i=0;i<34;i++){
            var go=Node("Light haze",default,null,Effect);
            halos.Add(RenderMesh(go,halo,false,Mat("Aura")));go.SetActive(false);
        }
        SetTime();
    }
    void SetTime(){
        float phase=(clockHour-6)/12*PI;
        float altitude=Sin(phase);
        float dusk=1-SmoothStep(0,1,Abs(altitude)*2.82f);
        night=1-SmoothStep(0,1,Clamp01((altitude+.235f)*3.66f));
        float angle=Max(.102f,Abs(altitude)*.91f);
        Vector3 direction=V(Cos(phase)*.91f,angle,.39f).normalized;
        if(altitude<-.104f)direction=V(-.61f,.48f,-.316f).normalized;
        sunLight.transform.rotation=Quaternion.LookRotation(-direction);
        Color sky=Color.Lerp(Color.Lerp(C(0x2786D2),C(0x735BA6),dusk),C(0x101833),night);
        Color haze=Color.Lerp(Color.Lerp(C(0xB9E6F3),C(0xFFAF80),dusk),C(0x374268),night);
        Color amb=Color.Lerp(Color.Lerp(C(0xA7BED3),C(0xAD9EBC),dusk),C(0x6470A1),night);
        Color sun=Color.Lerp(Color.Lerp(C(0x918066),C(0xF09C63),dusk),C(0x293F65),night);
        sky=Color.Lerp(sky,Color.Lerp(C(0x60819B),C(0x13182B),night),overcast);
        haze=Color.Lerp(haze,Color.Lerp(C(0xBDCAD1),C(0x2F425D),night),overcast);
        amb=Color.Lerp(amb,Color.Lerp(C(0x95AEBC),C(0x58638A),night),overcast*.87f);
        sun=Color.Lerp(sun,sun*.27f,overcast);
        var spark=C(0xB2DDFF)*flash;
        sky+=spark*.81f;haze+=spark*.73f;amb+=spark*.42f;sun+=spark*.5f;
        sunLight.shadowStrength=Lerp(.91f,.38f,overcast);
        Shader.SetGlobalVector("AM_Sky",sky);Shader.SetGlobalVector("AM_Haze",haze);
        Shader.SetGlobalVector("AM_Ambient",amb);Shader.SetGlobalVector("AM_Sun",sun);
        Shader.SetGlobalVector("AM_SunDir",direction);Shader.SetGlobalFloat("AM_Night",night);
        Shader.SetGlobalFloat("AM_WaterY",WaterY);
        float volume=.0035f+overcast*.0032f+seaMist*.013f;
        Shader.SetGlobalVector("AM_Volume67",new Vector4(detail==0?0:volume,arena==0?WaterY+3.7f:2.2f,detail,arena==0?1:0));
        Shader.SetGlobalFloat("AM_SeaLine67",WaterY);
        Shader.SetGlobalVector("AM_Scatter67",direction);
        Shader.SetGlobalFloat("AM_Far",Lerp(viewRange+36,104,seaMist));Shader.SetGlobalFloat("AM_Dusk",dusk*(1-night));
    }
    void Atmosphere(){
        if(Time.time>=frameStep){SetTime();frameStep=Time.time+.066f;}
        if(cam==null)return;
        Vector3 p=cam.transform.position;
        int n=0;
        if(lightsOn>.152f||clockHour>17&&clockHour<19){
            var facing=cam.transform.rotation;
            var color=C(0xFFD59C,.21f+lightsOn*.386f);
            foreach(var pos in lanterns){
                if(n>=halos.Count)break;
                float d=(pos-p).sqrMagnitude;
                if(d>5350)continue;
                var r=halos[n];if(n++>=activeHalos)r.gameObject.SetActive(true);
                var h=r.transform;
                h.SetPositionAndRotation(pos,facing);
                h.localScale=Vector3.one*(4.44f+Min(.3f,d*.0002f));
                Tint(r,color);
            }
        }
        for(int i=n;i<activeHalos;i++)halos[i].gameObject.SetActive(false);
        activeHalos=n;
    }
    void SeaSetup(){
        if(arena==1){lens.nearBay=false;return;}
        coast=new Texture2D(1024,1024,TextureFormat.R8,false,true){wrapMode=TextureWrapMode.Clamp};
        var bytes=new byte[1024*1024];
        for(int j=0;j<1024;j++)for(int k=0;k<1024;k++){
            float y=elevations[Corner(k-512,j-512)]*.01f;
            bytes[j*1024+k]=(byte)Clamp(255+99*(y-WaterY),0,255);
        }
        coast.LoadRawTextureData(bytes);coast.Apply(false,true);
        var oceanMat=Mat("Sea");oceanMat.SetTexture("_Coast",coast);oceanMat.SetFloat("_Cull",0);
        var m=new Batch();m.Tile(0,WaterY-.082f,0,2300,2300,0x55BBD6);
        var farSea=m.Place("外海",default,false,null,oceanMat);farSea.layer=14;
        seaMesh=farSea.GetComponent<MeshFilter>().sharedMesh;
        const int half=70,boxes=4*half*half;const float resolution=.0625f;
        m.Reset();m.ReserveBoxes(boxes);
        var anchors=new List<Vector2>(24*boxes);
        for(int x=-half;x<half;x++)for(int z=-half;z<half;z++){
            float a=(x+.5f)*resolution,b=(z+.5f)*resolution;
            m.B(a,-.127f,b,resolution,.254f,resolution,0x21C9D0);
            for(int k=0;k<24;k++)anchors.Add(new Vector2(a,b));
        }
        shoreMat=new Material(oceanMat);shoreMat.SetFloat("_Close",1);shoreMat.SetFloat("_Cull",2);
        var sea=m.Place("近岸波面",Up(WaterY),false,null,shoreMat);
        sea.layer=14;
        shoreMesh=sea.GetComponent<MeshFilter>().sharedMesh;
        shoreMesh.SetUVs(1,anchors);
        shoreMesh.bounds=new Bounds(default,V(10.3f,3,10.3f));closeSea=sea.transform;
        // Motion is shader-driven. Never upload or read these vertices on the CPU again.
        shoreMesh.UploadMeshData(true);
        Shader.SetGlobalVectorArray("AM_Waves",ripples);
    }
    void Ripple(Vector3 p,float power){
        ripples[rippleIndex++%ripples.Length]=new Vector4(p.x,p.z,Time.time,Min(.389f,power*.028f));
        Shader.SetGlobalVectorArray("AM_Waves",ripples);
    }
    float wake;
    void WaterStep(){
        if(arena==1)return;
        var p=Focus;
        var e=cam.transform.position;
        lens.nearBay=e.y>5||!Land(e)||Abs(e.x)<64||Abs(e.z)>78||Abs(e.x)>142;
        bool active=playing&&(Wet(p)||!Land(p+XZ(8,0))||!Land(p-XZ(8,0))||!Land(p+XZ(0,8))||!Land(p-XZ(0,8)))&&p.y<14;
        if(player!=null&&player.Submerged)active=false;
        if(active!=closeSea.gameObject.activeSelf)closeSea.gameObject.SetActive(active);
        if(active)closeSea.position=V(Round(p.x),WaterY,Round(p.z));
        if(Time.time>wake&&active&&player!=null&&player.Live&&(player.swimming&&!player.Submerged||Seat!=null&&Seat.Boat)&&player.speed>1){
            wake=Time.time+.083f;bool riding=Seat!=null;
            Vector3 dir=Y(riding?Seat.yaw:yaw)*Vector3.forward;
            var stern=Flat(p-dir*(riding?2.48f:.27f))+Up(WaterY);
            Ripple(stern,riding?4.5f:2);
            for(int s=-1;s<=1;s+=2){
                var v=Vector3.Cross(dir,Vector3.up)*s;
                for(int k=0;k<(riding?12:3);k++)Speck(stern+v*(riding?1.034f:.24f),v*2+Up(Random.Range(.3f,3.8f)),C(0xC5FFF8),Random.Range(.022f,.071f),.44f);
            }
        }
    }
}
