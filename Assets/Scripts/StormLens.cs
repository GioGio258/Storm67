using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

// Built-in renderer. The low preset skips both the secondary view and the depth prepass.
[RequireComponent(typeof(Camera))]
public sealed class StormLens : MonoBehaviour
{
    const int OceanLayer=14;
    Camera eye,mirror;
    RenderTexture lake,puddle;
    Shader reflection;
    Material finish;
    int quality;
    int lastCapture=-1;
    bool capturedBay,capturedRoad;
    public bool nearBay=true;
    public float level,surfaceWater;
    void Awake(){
        eye=GetComponent<Camera>();
        finish=Mat("Finish");
        reflection=Resources.Load<Shader>("Mirror");
    }
    public void SetLevel(int preset){
        quality=preset;
        eye.depthTextureMode=quality>0?DepthTextureMode.Depth:DepthTextureMode.None;
        FreeTargets();
    }
    static void Discard(ref RenderTexture target,string property){
        if(!target)return;
        Shader.SetGlobalTexture(property,null);
        target.Release();Destroy(target);target=null;
    }
    void FreeTargets(){
        lastCapture=-1;capturedBay=capturedRoad=false;
        Shader.SetGlobalFloat("AM_Mirror",0);
        Shader.SetGlobalFloat("AM_RoadMirror",0);
        if(mirror)mirror.targetTexture=null;
        Discard(ref lake,"AM_Bay");
        Discard(ref puddle,"AM_Pavement");
    }
    bool EnsureTarget(ref RenderTexture target,int w,int h,string name,string property){
        if(target&&(target.width!=w||target.height!=h))Discard(ref target,property);
        if(target&&target.IsCreated())return true;
        if(!target)target=new RenderTexture(w,h,16,RenderTextureFormat.ARGB32){
            name=name,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp
        };
        lastCapture=-1;
        return target.Create();
    }
    void OnPreCull(){
        var e=eye.transform;
        var origin=e.position;
        bool road=surfaceWater>.014f&&origin.y<16&&origin.y>.22f;
        Shader.SetGlobalFloat("AM_RoadMirror",0);
        Shader.SetGlobalFloat("AM_Mirror",0);
        if(quality==0||!nearBay&&!road||level>=origin.y-.02f||!reflection||!reflection.isSupported){
            lastCapture=-1;return;
        }
        if(!mirror){
            mirror=Node("镜中海湾").AddComponent<Camera>();mirror.enabled=false;
            mirror.clearFlags=CameraClearFlags.Skybox;mirror.allowMSAA=false;
            mirror.allowHDR=false;mirror.depthTextureMode=DepthTextureMode.None;
            mirror.useOcclusionCulling=false;mirror.renderingPath=RenderingPath.Forward;
            mirror.nearClipPlane=.1f;
        }
        // The city only needs the road texture. Recreate missing targets on a
        // window resize or device reset; don't display a stale frame after a change.
        int w=quality==2?832:512;
        int h=Clamp(RoundToInt(w/Max(.1f,eye.aspect)),1,2048);
        bool bay=nearBay&&EnsureTarget(ref lake,w,h,"海面倒影","AM_Bay");
        road=road&&EnsureTarget(ref puddle,w,h,"街景映射","AM_Pavement");
        if(!bay&&!road)return;
        if(quality==2||lastCapture<0||Time.frameCount-lastCapture>=2||eye.targetTexture||
           (bay&&!capturedBay)||(road&&!capturedRoad)){
            Vector3 p=origin;p.y=2*level-p.y;
            Vector3 f=e.forward,u=e.up;f.y=-f.y;u.x=-u.x;u.z=-u.z;
            mirror.transform.SetPositionAndRotation(p,Quaternion.LookRotation(f,u));
            mirror.fieldOfView=eye.fieldOfView;mirror.aspect=eye.aspect;
            mirror.cullingMask=eye.cullingMask&~((1<<OceanLayer)|(1<<ChipLayer)|(1<<Effect)|(1<<13)|(1<<Frontline.PersonalLayer));
            try{
                if(bay){
                    mirror.farClipPlane=quality==2?360:261;
                    Capture(lake,level,"AM_MirrorVP","AM_Bay");
                }
                if(road){
                    p.y=.081f-origin.y;mirror.transform.position=p;
                    mirror.farClipPlane=148;
                    Capture(puddle,.141f,"AM_RoadVP","AM_Pavement");
                }
                lastCapture=Time.frameCount;
            }finally{mirror.targetTexture=null;}
        }
        capturedBay=bay;capturedRoad=road;
        if(bay)Shader.SetGlobalFloat("AM_Mirror",1);
        if(road)Shader.SetGlobalFloat("AM_RoadMirror",1);
    }
    void Capture(RenderTexture target,float surface,string matrix,string texture){
        Shader.SetGlobalFloat("AM_Surface",surface);
        mirror.targetTexture=target;
        mirror.RenderWithShader(reflection,"RenderType");
        var vp=GL.GetGPUProjectionMatrix(mirror.projectionMatrix,false)*mirror.worldToCameraMatrix;
        Shader.SetGlobalMatrix(matrix,vp);Shader.SetGlobalTexture(texture,target);
    }
    public Slate67 overlay;
    public bool visible=true;
    void OnRenderImage(RenderTexture src,RenderTexture output){
        if(!visible||overlay==null){Finish(src,output);return;}
        var combined=RenderTexture.GetTemporary(src.width,src.height,0,RenderTextureFormat.ARGB32);
        try{
            Finish(src,combined);
            overlay.Draw(combined);
            Graphics.Blit(combined,output);
        }finally{RenderTexture.ReleaseTemporary(combined);}
    }
    void Finish(RenderTexture src,RenderTexture output){
        if(!finish||!finish.shader.isSupported||quality==0){Graphics.Blit(src,output);return;}
        int w=Max(1,src.width/3),h=Max(1,src.height/3);
        float slope=Tan(eye.fieldOfView*Deg2Rad*.5f);
        finish.SetVector("_Frustum",new Vector4(slope*eye.aspect,slope,src.width,src.height));
        var a=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
        RenderTexture b=null;
        try{
            b=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
            a.filterMode=b.filterMode=FilterMode.Bilinear;
            Graphics.Blit(src,a,finish,0);
            finish.SetVector("_Step",new Vector4(1f/w,0,0,0));
            Graphics.Blit(a,b,finish,1);
            finish.SetVector("_Step",new Vector4(0,1f/h,0,0));
            Graphics.Blit(b,a,finish,1);
            finish.SetTexture("_Light",a);
            Graphics.Blit(src,output,finish,2);
        }finally{
            finish.SetTexture("_Light",null);
            if(b)RenderTexture.ReleaseTemporary(b);
            RenderTexture.ReleaseTemporary(a);
        }
    }
    void OnDestroy(){
        FreeTargets();
        if(mirror)Destroy(mirror.gameObject);
    }
}
