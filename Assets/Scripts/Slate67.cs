using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

// Render the same ordered batch to the play window, the in-game camera and offscreen QA captures.
public sealed class Slate67 {
    readonly Mesh mesh=new Mesh(){name="Frontline vector interface"};
    readonly List<Vector3> pos=new List<Vector3>(19600),uv=new List<Vector3>(19600);
    readonly List<Color32> colors=new List<Color32>(19600);
    readonly List<int> indices=new List<int>(29600);
    readonly Material mat;
    readonly Font[] type=new Font[3];
    readonly int[] pixels={32,42,128};
    readonly FrameGlyphs67[] wanted={new FrameGlyphs67(),new FrameGlyphs67(),new FrameGlyphs67()};
    readonly CharacterInfo[][] metrics={new CharacterInfo[128],new CharacterInfo[128],new CharacterInfo[128]};
    struct Run { public string s;public int face,start;public float x,y,size,slant;public int align; }
    readonly List<Run> runs=new List<Run>(128);
    readonly CharacterInfo[] buffer=new CharacterInfo[512];
    public Texture2D map,front;
    public Texture sightPreview;
    public void SightPreview(float x,float y,float w,float h){
        Shape(new Vector2(x,y),new Vector2(x+w,y),new Vector2(x+w,y+h),new Vector2(x,y+h),Color.white);
        int k=uv.Count-4;
        uv[k]=V(0,1,5);uv[k+1]=V(1,1,5);uv[k+2]=V(1,0,5);uv[k+3]=V(0,0,5);
    }
    public Vector4 frontParams,frontScale;
    public float w,h;
    public Slate67(){
        mesh.MarkDynamic();mesh.indexFormat=UnityEngine.Rendering.IndexFormat.UInt32;
#if UNITY_ANDROID && !UNITY_EDITOR
        type[0]=Resources.Load<Font>("Storm67SCBook");
        type[1]=type[2]=Resources.Load<Font>("Storm67SCBold");
#else
        type[0]=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei UI","Microsoft YaHei","SimHei","Arial"},32);
        type[1]=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","Microsoft YaHei UI","SimHei","Arial"},42);
        type[2]=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},128);
#endif
        mat=Mat("Slate");
    }
    public void Start(float width,float height){
        pos.Clear();uv.Clear();colors.Clear();indices.Clear();runs.Clear();
        for(int i=0;i<3;i++)wanted[i].Clear();
        w=width;h=height;
    }
    void Index(){
        int a=pos.Count;
        indices.Add(a);indices.Add(a+1);indices.Add(a+2);indices.Add(a+2);indices.Add(a+3);indices.Add(a);
    }
    public void Four(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color ca,Color cb,Color cc,Color cd){
        Index();pos.Add(a);pos.Add(b);pos.Add(c);pos.Add(d);
        colors.Add(ca);colors.Add(cb);colors.Add(cc);colors.Add(cd);
        uv.Add(default);uv.Add(default);uv.Add(default);uv.Add(default);
    }
    public void Shape(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Color color)=>Four(a,b,c,d,color,color,color,color);
    // Distance from a stroke's centreline in canvas units. Expand the quad for
    // antialiasing, then let the pixel shader resolve coverage at the actual output size.
    public void ReticleStroke(Vector2 a,Vector2 b,float width,Color color){
        float layer=6+width*.5f,span=width*.5f+2;
        var n=Vector2.Perpendicular((b-a).normalized)*span;
        Shape(a-n,b-n,b+n,a+n,color);
        int k=uv.Count-4;
        uv[k]=uv[k+1]=V(-span,0,layer);uv[k+2]=uv[k+3]=V(span,0,layer);
    }
    public void ReticleDot(Vector2 center,float radius,Color color){
        float layer=6+radius,s=radius+2;
        Shape(center+new Vector2(-s,-s),center+new Vector2(s,-s),center+new Vector2(s,s),center+new Vector2(-s,s),color);
        int k=uv.Count-4;
        uv[k]=V(-s,-s,layer);uv[k+1]=V(s,-s,layer);uv[k+2]=V(s,s,layer);uv[k+3]=V(-s,s,layer);
    }
    public void Chart(float x,float y,float a,float b,float left,float right,float lo,float hi,Color col){
        Shape(new Vector2(x,y),new Vector2(x+a,y),new Vector2(x+a,y+b),new Vector2(x,y+b),col);
        int k=uv.Count-4;
        uv[k]=V(left,hi,4);uv[k+1]=V(right,hi,4);uv[k+2]=V(right,lo,4);uv[k+3]=V(left,lo,4);
    }
    public void Text(string s,float x,float y,float size,Color c,int face,int align,float slant=0){
        if(string.IsNullOrEmpty(s))return;
        if(s.Length>buffer.Length)s=s.Substring(0,buffer.Length);
        wanted[face].Add(s);
        runs.Add(new Run{s=s,face=face,start=pos.Count,x=x,y=y,size=size,align=align,slant=slant});
        for(int k=0;k<s.Length;k++){
            Index();
            for(int j=0;j<4;j++){pos.Add(default);uv.Add(default);colors.Add(c);}
        }
    }
    public void Build(){
        for(int i=0;i<3;i++){
            if(wanted[i].Count>0)type[i].RequestCharactersInTexture(wanted[i].Request(),pixels[i],i>0?FontStyle.Bold:FontStyle.Normal);
        }
        // Faces 1 and 2 share a font on Android. Finish *all* requests before
        // reading UVs in case a later request rebuilds that shared atlas.
        for(int face=0;face<3;face++){
            var set=wanted[face];
            if(metrics[face].Length<set.Count)metrics[face]=new CharacterInfo[NextPowerOfTwo(set.Count)];
            for(int j=0;j<set.Count;j++)
                type[face].GetCharacterInfo(set.Character(j),out metrics[face][j],pixels[face],face>0?FontStyle.Bold:FontStyle.Normal);
        }
        foreach(var run in runs){
            float width=0;
            int pixel=pixels[run.face];float scale=run.size/pixel;
            for(int i=0;i<run.s.Length;i++){
                buffer[i]=metrics[run.face][wanted[run.face].Index(run.s[i])];
                width+=buffer[i].advance*scale;
            }
            float cursor=run.x-(run.align==1?width*.5f:run.align==2?width:0);
            float baseline=run.y+run.size*.357f;
            for(int i=0;i<run.s.Length;i++){
                var ch=buffer[i];int j=run.start+i*4;
                float left=cursor+ch.minX*scale,right=cursor+ch.maxX*scale;
                float top=baseline-ch.maxY*scale,bottom=baseline-ch.minY*scale;
                float a=(run.y-top)*run.slant,b=(run.y-bottom)*run.slant;
                pos[j]=V(left+a,top,0);pos[j+1]=V(right+a,top,0);pos[j+2]=V(right+b,bottom,0);pos[j+3]=V(left+b,bottom,0);
                float layer=run.face+1;
                uv[j]=V(ch.uvTopLeft.x,ch.uvTopLeft.y,layer);uv[j+1]=V(ch.uvTopRight.x,ch.uvTopRight.y,layer);
                uv[j+2]=V(ch.uvBottomRight.x,ch.uvBottomRight.y,layer);uv[j+3]=V(ch.uvBottomLeft.x,ch.uvBottomLeft.y,layer);
                cursor+=ch.advance*scale;
            }
        }
        mesh.Clear();mesh.SetVertices(pos);mesh.SetColors(colors);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0,false);
        mesh.bounds=new Bounds(default,Vector3.one*9000);
    }
    public Mesh PanelMesh=>mesh;
    public void BindPanel(Material sheet){
        sheet.SetTexture("_A",type[0].material.mainTexture);sheet.SetTexture("_B",type[1].material.mainTexture);
        sheet.SetTexture("_C",type[2].material.mainTexture);
        ChartMaterial(sheet);
        sheet.SetVector("_Extent",new Vector4(1/w,1/h,w,h));
    }
    void ChartMaterial(Material sheet){
        sheet.SetTexture("_SightView",sightPreview);sheet.SetTexture("_Chart",map);sheet.SetTexture("_FrontMask",front);
        sheet.SetVector("_Front",frontParams);sheet.SetVector("_FrontScale",frontScale);
    }
    public void Release(){
        if(mesh)Object.Destroy(mesh);
        if(map)Object.Destroy(map);
#if !UNITY_ANDROID || UNITY_EDITOR
        // Only the desktop fonts were created here. Android uses shared assets.
        foreach(var font in type)if(font)Object.Destroy(font);
#endif
    }
    bool logged;
    public void Draw(RenderTexture dest){
        if(!mat||mesh.vertexCount==0)return;
        Graphics.SetRenderTarget(dest);
        mat.SetTexture("_A",type[0].material.mainTexture);mat.SetTexture("_B",type[1].material.mainTexture);
        mat.SetTexture("_C",type[2].material.mainTexture);
        ChartMaterial(mat);
        mat.SetVector("_Extent",new Vector4(2/w,2/h,w,h));
        GL.Viewport(new Rect(0,0,dest.width,dest.height));
        bool ok=mat.SetPass(0);
        Graphics.DrawMeshNow(mesh,Matrix4x4.identity,0);
        if(!logged){logged=true;Debug.Log($"S67_SLATE pass={ok} {w} {h} v={mesh.vertexCount} indices={indices.Count} rt={dest.width}x{dest.height} type={type[1].name}");}
    }
}
