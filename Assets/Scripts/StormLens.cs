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
        if(lake){lake.Release();Destroy(lake);lake=null;}
        Shader.SetGlobalFloat("AM_Mirror",0);
        if(puddle){puddle.Release();Destroy(puddle);puddle=null;}
        Shader.SetGlobalFloat("AM_RoadMirror",0);
    }
    void OnPreCull(){
        var e=eye.transform;
        bool road=surfaceWater>.014f&&e.position.y<16&&e.position.y>.22f;
        Shader.SetGlobalFloat("AM_RoadMirror",0);
        if(quality==0||!nearBay&&!road||level>=e.position.y-.02f||!reflection||!reflection.isSupported){
            Shader.SetGlobalFloat("AM_Mirror",0);return;
        }
        if(!mirror){
            mirror=Node("镜中海湾").AddComponent<Camera>();mirror.enabled=false;
            mirror.clearFlags=CameraClearFlags.Skybox;mirror.allowMSAA=false;
            mirror.allowHDR=false;mirror.depthTextureMode=DepthTextureMode.None;
            mirror.useOcclusionCulling=false;mirror.renderingPath=RenderingPath.Forward;
            mirror.nearClipPlane=.1f;
        }
        if(!lake){
            int w=quality==2?832:512;
            lake=new RenderTexture(w,RoundToInt(w/eye.aspect),16,RenderTextureFormat.ARGB32){name="海面倒影",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            lake.Create();mirror.targetTexture=lake;
        }
        // Render into an upright virtual camera below the water line. The sea projects its position
        // into this exact view, including when a distant mirror is only refreshed every other frame.
        if(quality==2||lastCapture<0||Time.frameCount-lastCapture>=2||eye.targetTexture){
            lastCapture=Time.frameCount;
            Vector3 p=e.position; p.y=2*level-p.y;
            Vector3 f=e.forward,u=e.up;f.y=-f.y;u.x=-u.x;u.z=-u.z;
            mirror.transform.SetPositionAndRotation(p,Quaternion.LookRotation(f,u));
            mirror.fieldOfView=eye.fieldOfView;mirror.aspect=eye.aspect;
            mirror.farClipPlane=quality==2?360:261;
            mirror.cullingMask=eye.cullingMask&~((1<<OceanLayer)|(1<<ChipLayer)|(1<<Effect)|(1<<13));
            Shader.SetGlobalFloat("AM_Surface",level);
            mirror.targetTexture=lake;
            if(nearBay)mirror.RenderWithShader(reflection,"RenderType");
            Matrix4x4 vp=GL.GetGPUProjectionMatrix(mirror.projectionMatrix,false)*mirror.worldToCameraMatrix;
            Shader.SetGlobalMatrix("AM_MirrorVP",vp);Shader.SetGlobalTexture("AM_Bay",lake);
            if(road){
                if(!puddle){
                    puddle=new RenderTexture(lake.width,lake.height,16,RenderTextureFormat.ARGB32){name="街景映射",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                    puddle.Create();
                }
                Shader.SetGlobalFloat("AM_Surface",.141f);
                p.y=.081f-e.position.y;mirror.transform.position=p;
                mirror.targetTexture=puddle;mirror.farClipPlane=148;
                mirror.RenderWithShader(reflection,"RenderType");
                vp=GL.GetGPUProjectionMatrix(mirror.projectionMatrix,false)*mirror.worldToCameraMatrix;
                Shader.SetGlobalMatrix("AM_RoadVP",vp);Shader.SetGlobalTexture("AM_Pavement",puddle);
                mirror.targetTexture=lake;
            }
        }
        Shader.SetGlobalFloat("AM_Mirror",nearBay?1:0);
        if(road&&puddle)Shader.SetGlobalFloat("AM_RoadMirror",1);
    }
    public Slate67 overlay;
    public bool visible=true;
    void OnRenderImage(RenderTexture src,RenderTexture output){
        if(!visible||overlay==null){Finish(src,output);return;}
        var combined=RenderTexture.GetTemporary(src.width,src.height,0,RenderTextureFormat.ARGB32);
        Finish(src,combined);
        overlay.Draw(combined);
        Graphics.Blit(combined,output);
        RenderTexture.ReleaseTemporary(combined);
    }
    void Finish(RenderTexture src,RenderTexture output){
        if(!finish||!finish.shader.isSupported||quality==0){Graphics.Blit(src,output);return;}
        int w=Max(1,src.width/3),h=Max(1,src.height/3);
        float slope=Tan(eye.fieldOfView*Deg2Rad*.5f);
        finish.SetVector("_Frustum",new Vector4(slope*eye.aspect,slope,src.width,src.height));
        var a=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
        var b=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
        a.filterMode=b.filterMode=FilterMode.Bilinear;
        Graphics.Blit(src,a,finish,0);
        finish.SetVector("_Step",new Vector4(1f/w,0,0,0));
        Graphics.Blit(a,b,finish,1);
        finish.SetVector("_Step",new Vector4(0,1f/h,0,0));
        Graphics.Blit(b,a,finish,1);
        finish.SetTexture("_Light",a);
        Graphics.Blit(src,output,finish,2);
        RenderTexture.ReleaseTemporary(a);RenderTexture.ReleaseTemporary(b);
    }
    void OnDestroy(){
        if(lake){lake.Release();Destroy(lake);}
        if(puddle){puddle.Release();Destroy(puddle);}
        if(mirror)Destroy(mirror.gameObject);
    }
}
