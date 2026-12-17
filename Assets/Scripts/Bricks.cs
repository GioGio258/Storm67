using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static Clay;

// Assets exported by Blender use metres, +Y up, +Z forward. Shared geometry per livery.
public static class Clay
{
    public const float Grid=.05f;
    public const int RoadLayer=6, Detail=7, ChipLayer=8, CollapseLayer=9, Vehicle=10, Human=11, Effect=12;
    public const int Walls=1|(1<<Detail), Terrain=(1<<RoadLayer)|(1<<15), Streets=Walls|Terrain|(1<<Vehicle);
    public static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
    public static Vector3 XZ(float x,float z)=>new Vector3(x,0,z);
    public static Vector3 Flat(Vector3 p)=>V(p.x,0,p.z);
    public static Vector3 Up(float h)=>new Vector3(0,h,0);
    public static Quaternion Y(float a)=>Quaternion.Euler(0,a,0);
    public static float Heading(Vector3 d)=>Mathf.Atan2(d.x,d.z)*Mathf.Rad2Deg;
    public static Color C(int rgb,float alpha=1)=>new Color((rgb>>16&255)/255f,(rgb>>8&255)/255f,(rgb&255)/255f,alpha);
    public static Color Shade(Color c,float v)=>new Color(c.r*v,c.g*v,c.b*v,c.a);
    public static GameObject Node(string name,Vector3 p=default,Transform parent=null,int layer=0) {
        GameObject go=new GameObject(name){layer=layer};
        go.transform.SetParent(parent,false);go.transform.localPosition=p;
        return go;
    }
    public static BoxCollider Solid(GameObject obj,Vector3 p,Vector3 size) {
        var box=obj.AddComponent<BoxCollider>();box.center=p;box.size=size;return box;
    }
    public static Material brick;
    public static Mesh cube;
    public static int[] coats={0x206EA6,0xAB3D37,0x96BB42,0xECE2C7,0x394550,0x276453,0x733996,0xFB762F,0xE2B033};
    public static readonly int[] glow={0x45CEFF,0xFF454B,0xC9FF61,0xFDF7E6,0x88DAF4,0x6CE79B,0xDD73FC,0xFF8A28,0xFFBE29};
    [Serializable] public class Kit {public Model[] models;}
    [Serializable] public class Model {public string name;public Joint[] joints;}
    [Serializable] public class Joint {
        public string key;public float[] pivot;public Part[] blocks;
        public Vector3 Offset=>V(pivot[0],pivot[1],pivot[2]);
    }
    [Serializable] public class Part {
        public string c;public float[] p,s;
        public Vector3 Pos=>V(p[0],p[1],p[2]);
        public Vector3 Size=>V(s[0],s[1],s[2]);
        public Color Paint(int coat) {
            switch(c){
                case "D8304B":return C(coats[coat]);
                case "49F3CA":return C(glow[coat],.113f);
                case "A8A9AA":return Shade(C(coats[coat]),1.24f);
                case "941E43":return Shade(C(coats[coat]),.69f);
                case "2A5977":case "367895":case "4582A4":return C(Convert.ToInt32(c,16),.55f);
                case "FFF7AF":case "FF323A":case "FF213A":case "209DFF":case "90FAFF":case "46EFCD":return C(Convert.ToInt32(c,16),.12f);
            }
            return C(Convert.ToInt32(c,16));
        }
    }
    public static Dictionary<string,Model> models=new Dictionary<string,Model>();
    static Dictionary<string,Mesh> meshes=new Dictionary<string,Mesh>();
    static Dictionary<string,Material> materials=new Dictionary<string,Material>();
    public static Material Mat(string key){
        if(!materials.TryGetValue(key,out var result)||!result){
            var shader=Resources.Load<Shader>(key);
            if(!shader)throw new InvalidOperationException("Missing shader "+key);
            result=materials[key]=new Material(shader){name=key};
        }
        return result;
    }
    public static void Init(){
        if(brick!=null)return;
        brick=Mat("Brick");models.Clear();meshes.Clear();
        var m=new Batch();m.Box(Vector3.zero,Vector3.one,Color.white);cube=m.Bake();
        foreach(var model in JsonUtility.FromJson<Kit>(Resources.Load<TextAsset>("Tide/Storm").text).models)
            models[model.name]=model;
    }
    static Mesh ModelMesh(string key,Joint j,int coat){
        string id=key+"."+j.key+"."+coat;
        if(!meshes.TryGetValue(id,out var mesh)||!mesh){
            var m=new Batch();
            foreach(var part in j.blocks)m.Box(part.Pos-j.Offset,part.Size,part.Paint(coat));
            mesh=m.Bake();mesh.name=id;
            meshes[id]=mesh;
        }
        return mesh;
    }
    public static MeshRenderer RenderMesh(GameObject obj,Mesh mesh,bool cast=true,Material mat=null){
        obj.AddComponent<MeshFilter>().sharedMesh=mesh;
        var r=obj.AddComponent<MeshRenderer>();r.sharedMaterial=mat??brick;
        r.lightProbeUsage=LightProbeUsage.Off;r.reflectionProbeUsage=ReflectionProbeUsage.Off;
        r.motionVectorGenerationMode=MotionVectorGenerationMode.ForceNoMotion;
        if(!cast)r.shadowCastingMode=ShadowCastingMode.Off;
        return r;
    }
    public static GameObject Make(string key,Vector3 p,float yaw=0,Transform parent=null,int coat=0) {
        var go=Node(key,p,parent);go.transform.localRotation=Y(yaw);
        foreach(var j in models[key].joints){
            GameObject target=j.key=="body"?go:Node(j.key,j.Offset,go.transform);
            RenderMesh(target,ModelMesh(key,j,coat));
        }
        return go;
    }
    public static void Paint(GameObject obj,string key,int coat){
        foreach(var j in models[key].joints){
            Transform root=j.key=="body"?obj.transform:obj.transform.Find(j.key);
            if(!root)root=obj.transform.Find("crown/"+j.key);
            if(root&&root.TryGetComponent<MeshFilter>(out var body))body.sharedMesh=ModelMesh(key,j,coat);
        }
    }
    static MaterialPropertyBlock props;
    public static void Tint(Renderer renderer,Color c) {
        if(props==null)props=new MaterialPropertyBlock();
        props.Clear();props.SetColor("_Tint",c);renderer.SetPropertyBlock(props);
    }
    public static void Tint(GameObject obj,Color c)=>Tint(obj.GetComponent<Renderer>(),c);
    public static MeshCollider MeshSolid(GameObject obj,Mesh mesh){
        var col=obj.AddComponent<MeshCollider>();
        col.cookingOptions=MeshColliderCookingOptions.UseFastMidphase;
        col.sharedMesh=mesh;
        return col;
    }
}

// One mesh per batch. UV0.zw records face size for the near-field cell and bevel shader.
public sealed class Batch
{
    public readonly List<Vector3> pos=new List<Vector3>();
    readonly List<Vector3> normals=new List<Vector3>();
    readonly List<Color32> colors=new List<Color32>();
    readonly List<Vector4> coords=new List<Vector4>();
    readonly List<int> indices=new List<int>();
    public int Count=>pos.Count;
    public void ReserveBoxes(int count){
        // Fixed grids use six quads per block. Reserve once instead of copying
        // successively larger arrays as tens of thousands of blocks are appended.
        int vertices=checked(24*count),elements=checked(36*count);
        if(pos.Capacity<vertices)pos.Capacity=vertices;
        if(normals.Capacity<vertices)normals.Capacity=vertices;
        if(colors.Capacity<vertices)colors.Capacity=vertices;
        if(coords.Capacity<vertices)coords.Capacity=vertices;
        if(indices.Capacity<elements)indices.Capacity=elements;
    }
    public void Reset(){pos.Clear();normals.Clear();colors.Clear();coords.Clear();indices.Clear();}
    public void Face(Vector3 o,Vector3 a,Vector3 b,Vector3 normal,float w,float h,Color32 c) {
        int i=pos.Count;
        pos.Add(o);pos.Add(o+a);pos.Add(o+a+b);pos.Add(o+b);
        for(int j=0;j<4;j++){normals.Add(normal);colors.Add(c);}
        coords.Add(new Vector4(0,0,w,h));coords.Add(new Vector4(w,0,w,h));
        coords.Add(new Vector4(w,h,w,h));coords.Add(new Vector4(0,h,w,h));
        indices.Add(i);indices.Add(i+1);indices.Add(i+2);indices.Add(i+2);indices.Add(i+3);indices.Add(i);
    }
    public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,Color color){
        int i=Count;
        var axis=Vector3.Cross(b-a,d-a).normalized;
        Face(a,b-a,d-a,axis,(b-a).magnitude,(d-a).magnitude,color);
        pos[i+2]=c;
    }
    public void Box(Vector3 p,Vector3 s,Color c,bool topOnly=false){
        Vector3 o=p-s*.5f,x=Vector3.right*s.x,y=Vector3.up*s.y,z=Vector3.forward*s.z;
        Face(o+y,z,x,Vector3.up,s.z,s.x,c);
        if(topOnly)return;
        Face(o,x,z,Vector3.down,s.x,s.z,c);
        Face(o+z,x,y,Vector3.forward,s.x,s.y,c);
        Face(o+x,-x,y,Vector3.back,s.x,s.y,c);
        Face(o+x+z,-z,y,Vector3.right,s.z,s.y,c);
        Face(o,z,y,Vector3.left,s.z,s.y,c);
    }
    public void B(float x,float y,float z,float w,float h,float d,int rgb,float alpha=1)=>Box(V(x,y,z),V(w,h,d),C(rgb,alpha));
    public void Tile(float x,float y,float z,float w,float d,int rgb,float alpha=1)=>Box(V(x,y-.05f,z),V(w,.1f,d),C(rgb,alpha),true);
    public void AddModel(string key,Vector3 p,float yaw=0,int coat=0,float scale=1){
        Quaternion rot=Y(yaw);
        foreach(var j in models[key].joints)foreach(var b in j.blocks){
            Box(p+rot*b.Pos*scale,b.Size*scale,b.Paint(coat),rot);
        }
    }
    public void Box(Vector3 p,Vector3 s,Color c,Quaternion rot){
        Vector3 o=p-rot*s*.5f,x=rot*Vector3.right*s.x,y=rot*Vector3.up*s.y,z=rot*Vector3.forward*s.z;
        Vector3 a=rot*Vector3.up,b=rot*Vector3.forward,d=rot*Vector3.right;
        Face(o+y,z,x,a,s.z,s.x,c);Face(o,x,z,-a,s.x,s.z,c);
        Face(o+z,x,y,b,s.x,s.y,c);Face(o+x,-x,y,-b,s.x,s.y,c);
        Face(o+x+z,-z,y,d,s.z,s.y,c);Face(o,z,y,-d,s.z,s.y,c);
    }
    public Mesh Bake(Mesh mesh=null){
        if(mesh==null)mesh=new Mesh();else mesh.Clear();
        mesh.name="Microbrick";
        if(pos.Count>65534)mesh.indexFormat=IndexFormat.UInt32;
        mesh.SetVertices(pos);mesh.SetNormals(normals);mesh.SetUVs(0,coords);mesh.SetColors(colors);
        mesh.SetTriangles(indices,0,false);mesh.RecalculateBounds();return mesh;
    }
    public GameObject Place(string name,Vector3 p=default,bool cast=true,Transform parent=null,Material mat=null){
        var go=Node(name,p,parent);RenderMesh(go,Bake(),cast,mat);return go;
    }
}
