using static Clay;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Frontline {
    // Draw a separate, inert copy of the first-person rig. Its camera only runs
    // when the model, pose or framing changes. No animation, ammo or live FOV changes.
    Camera benchCamera;
    RenderTexture benchTexture;
    ArmView67 benchGun;
    int previewSlot=-1;
    SightSetup previewSetup;
    bool previewHip,previewFailed;
    float previewOpening;
    void ReleaseSightPreview(){
        if(ui!=null)ui.sightPreview=null;
        if(benchCamera){
            benchCamera.targetTexture=null;
            Destroy(benchCamera.gameObject);
        }
        if(benchTexture){benchTexture.Release();Destroy(benchTexture);}
        benchTexture=null;benchCamera=null;benchGun=null;
        previewSlot=-1;previewFailed=false;
    }
    bool RenderSightPreview(){
        if(armLib==null)return false;
        var config=draft[benchSlot];
        bool changed=benchSlot!=previewSlot;
        if(!changed&&config.index==previewSetup.index&&config.scale==previewSetup.scale&&benchHip==previewHip&&
           (previewFailed||benchTexture&&benchTexture.IsCreated()))return !previewFailed;
        try{
            if(!benchCamera){
                const int layer=31;
                benchCamera=new GameObject("Sight preview").AddComponent<Camera>();
                benchCamera.enabled=false;benchCamera.gameObject.layer=layer;
                benchCamera.clearFlags=CameraClearFlags.SolidColor;benchCamera.backgroundColor=Color.clear;
                benchCamera.cullingMask=1<<layer;benchCamera.nearClipPlane=.005f;benchCamera.farClipPlane=4;
                benchCamera.aspect=16f/9;benchCamera.fieldOfView=68;benchCamera.useOcclusionCulling=false;
                benchCamera.allowHDR=false;
                benchTexture=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32){
                    name="Sight bench",antiAliasing=2,filterMode=FilterMode.Bilinear};
                benchCamera.targetTexture=benchTexture;
            }
            string id=sightList[benchSlot][config.index].id;
            if(changed||benchGun==null){
                if(benchGun!=null)Destroy(benchGun.root.gameObject);
                benchGun=null;
                InfantryTuning67.Get(benchSlot,out var profile);
                var model=ArmLibrary67.Node(profile.key,benchCamera.transform);
                try{benchGun=new ArmView67(armLib,profile.key,model,false,id);}
                catch{model.gameObject.SetActive(false);Destroy(model.gameObject);throw;}
            }else if(config.index!=previewSetup.index||previewFailed)benchGun.Mount(id,false);
            benchGun.root.gameObject.SetActive(true);
            benchGun.Frame(benchHip?"射击":"开镜",benchHip?0:.45f,benchHip?0:1,Vector3.zero,Quaternion.identity,config.Size);
            previewOpening=benchGun.Opening;
            benchCamera.Render();
            ui.sightPreview=benchTexture;
            previewFailed=false;
        }catch(System.Exception e){
            Debug.LogWarning("Sight preview: "+e.Message);previewFailed=true;
        }finally{
            if(benchGun!=null)benchGun.root.gameObject.SetActive(false);
            ArmView67.ResetLens();
            previewSlot=benchSlot;previewSetup=config;previewHip=benchHip;
        }
        return !previewFailed;
    }
    // The target scales with the real optical power, while the gun keeps
    // the same framing as the first-person camera.
    void BenchRange(float x,float y,float w,float h,float power){
        float cx=x+w*.5f,cy=y+h*.5f;
        float zoom=Min(power,4);
        Box(x,y,w,h,0x415961);
        Gradient(x,y,w,h*.63f,0x9DAFAF,.17f,.64f,true);
        float horizon=cy+h*.13f;
        Box(x,horizon,w,h*.37f,0x233238);
        Gradient(x,horizon,w,h*.37f,0x7C8A8C,.71f,0,true);
        for(int i=1;i<6;i++){
            float from=horizon+i*i*h*.014f;
            Line(x,from,x+w,from,1,0x111F29,.45f);
        }
        float rib=.088f*w*zoom;
        for(int side=-1;side<=1;side+=2){
            for(int i=1;i<=8;i++){
                float d=rib*(i-.5f);
                if(d>=w*.49f)break;
                float col=cx+side*d;
                Line(col,y,col,horizon,1,0x1A3038,.34f);
                Line(col+1,y,col+1,horizon,1,0xCCD3D3,.25f);
                Line(cx+side*d*.24f,horizon,col,y+h,1,0xBDCCCA,.19f);
            }
            float inner=Min(.445f,.182f*zoom)*w;
            float wallX=cx+side*inner,wallEnd=cx+side*w*.5f;
            float front=cy+.42f*h;
            ui.Shape(new Vector2(wallX,y),new Vector2(wallEnd,y),new Vector2(wallEnd,front),
                new Vector2(wallX,horizon),C(0x2A3C43));
            for(int i=0;i<5;i++){
                float s=i/5f;
                float edge=Lerp(wallX,wallEnd,s);
                Line(edge,y,edge,Lerp(horizon,front,s),2,0x192B32,.8f);
                Line(edge+side*2,y,edge+side*2,Lerp(horizon,front,s),1.2f,0x597175);
            }
            Line(wallX,cy+h*.085f,wallEnd,cy+h*.29f,h*.009f,0xBB9341);
            Line(wallX,horizon,wallEnd,front,2,0x16282C);
            Line(wallX,y,wallX,horizon,3,0x1F3137);
            Line(wallX,cy-.26f*h,wallEnd-side*8,y+.02f*h,5,0xB7DAD8,.87f);
            Line(wallX,cy-.26f*h,wallEnd-side*8,y+.02f*h,14,0xBBF7E6,.12f);
        }
        Box(x,y,w,h*.15f,0x1C2E36);
        Gradient(x,y+h*.15f,w,h*.14f,ink,.45f,0,true);
        Box(cx-w*.126f,y+h*.116f,w*.252f,h*.012f,0xC4DAD8);
        Box(cx-w*.16f,y+h*.105f,w*.32f,h*.04f,0xD7FFFA,.09f);
        void Target(float at,float r){
            // Leave a plain, neutral centre so the reticle is easy to judge.
            float top=cy-1.58f*r,bottom=cy+1.9f*r;
            Box(at-r*.045f,bottom,.09f*r,Max(0,horizon-bottom),0x20333C);
            Box(at-1.22f*r,top,2.44f*r,bottom-top,0x374B52);
            Box(at-1.12f*r,top+.1f*r,2.24f*r,bottom-top-.2f*r,0xD6DACF);
            Box(at-.345f*r,cy-1.14f*r,.69f*r,.74f*r,0x465962);
            Box(at-.83f*r,cy-.21f*r,1.66f*r,1.65f*r,0x465962);
            ui.Shape(new Vector2(at-.83f*r,cy-.20f*r),new Vector2(at-.36f*r,cy-.52f*r),
                new Vector2(at+.36f*r,cy-.52f*r),new Vector2(at+.83f*r,cy-.20f*r),C(0x465962));
            Ring(at,cy,r*.59f,Max(.85f,r*.014f),0xA6BAB9,1,.47f);
        }
        float unit=h*.022f*power;
        if(zoom<2.6f){
            Target(cx-w*.13f*zoom,unit*.86f);Target(cx+w*.13f*zoom,unit*.86f);
        }
        Target(cx,unit);
        Gradient(x,y,w*.16f,h,ink,.52f,0);
        Gradient(x+.84f*w,y,w*.16f,h,ink,0,.52f);
        Gradient(x,y,w,h*.12f,ink,.62f,0,true);
    }
    void DrawBenchPreview(float x,float y,float w){
        var config=draft[benchSlot];
        var option=sightList[benchSlot][config.index];
        float h=w*9/16,cx=x+w*.5f,cy=y+h*.5f;
        BenchRange(x,y,w,h,benchHip?1:option.power);
        bool live=RenderSightPreview();
        float opening=live?previewOpening:StockAperture(option.power,config.Size);
        if(live)ui.SightPreview(x,y,w,h);
        else if(!benchHip){
            float r=h*opening;
            var c=new Vector2(cx,cy);
            bool wide=option.power<2.32f||benchSlot==9;
            for(int i=0;i<96;i++){
                var a=GlassAxis(i,96,wide);var b=GlassAxis(i+1,96,wide);
                void Band(float lo,float hi,int colour){
                    ui.Shape(c+a*(r+lo),c+a*(r+hi),c+b*(r+hi),c+b*(r+lo),C(colour));
                }
                Band(0,10,0x0A141C);Band(3,7,0x304650);Band(1,2,0x95BAC2);
            }
        }
        if(!benchHip)SightMark(benchSlot,config,cx,cy,h,opening);
        Box(x+12,y+12,live?94:108,26,ink,.8f);
        Box(x+21,y+22,6,6,live?teal:gold);
        Bold(live?"实装预览":"分划预览",x+35,y+25,14,paper);
        float u=x+w-140;
        if(live){
            if(BenchTab("开镜",u,y+11,62,29,!benchHip))benchHip=false;
            if(BenchTab("腰射",u+64,y+11,62,29,benchHip))benchHip=true;
        }
        Gradient(x,y+h-49,w,49,ink,0,.94f,true);
        Bold(option.title,x+16,y+h-19,17,paper);
        Bold(option.Label,x+w-16,y+h-19,19,gold,2);
        bool hot=Over(x,y+42,w,h-42);
        if(hot||!fullSight){
            Box(cx-56,y+h-34,112,28,ink,.86f);
            Bold(fullSight?"缩小预览":"放大预览",cx,y+h-20,14,hot?gold:paper,1);
        }
        if(Clicked(x,y+42,w,h-42))fullSight=!fullSight;
    }
}
