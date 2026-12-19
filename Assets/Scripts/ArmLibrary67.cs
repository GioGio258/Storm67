using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;
using Object=UnityEngine.Object;

// Local mesh and motion archives. Only open files under StreamingAssets.
internal sealed class ArmLibrary67 : IDisposable {
    [Serializable] internal sealed class Rail {
        public string key,mount;
        public Vector3 position,aim,front,railForward,railUp,lowSightRail;
        public float scale,lowSightPitch;
        public bool ironSights,autoSeat;
    }
    [Serializable] internal sealed class Sight {
        public bool tube;
        public string id,title;
        public float zoom,diameter,eyeRelief,riserHeight;
        public Vector3 aim;
    }
    [Serializable] sealed class Rails { public Rail[] items; }
    [Serializable] sealed class Sights { public Sight[] items; }
    internal readonly Sight[] sights;
    internal readonly Rail[] rails;
    readonly ZipArchive file;
    readonly Shader shader;
    readonly Dictionary<int,Texture2D> textures=new Dictionary<int,Texture2D>();
    readonly Dictionary<(int,int,float,bool),Material> materials=new Dictionary<(int,int,float,bool),Material>();
    readonly Dictionary<string,Surface[]> geometry=new Dictionary<string,Surface[]>();
    readonly List<Object> owned=new List<Object>();
    internal T Own<T>(T asset) where T:Object {owned.Add(asset);return asset;}
    internal ArmLibrary67(string path,bool charactersOnly=false){
        shader=Resources.Load<Shader>("ImportedArms67");
        if(!shader||!shader.isSupported)throw new InvalidDataException("Shader unsupported");
        file=new ZipArchive(File.OpenRead(path),ZipArchiveMode.Read);
        try{
            if(!Has(charactersOnly?"storm67-actors-v1":"storm67-armory-v1"))throw new InvalidDataException("Archive version");
            players=Encoding.UTF8.GetString(Bytes("players")).Split('\n');
            if(players.Length<1||players.Length>5||!charactersOnly&&(players.Length!=5||!Has("Travel.anim")))
                throw new InvalidDataException("First-person rigs");
            foreach(var hero in players)if(!Has("Arms"+hero+".mesh")||!Has("Legs"+hero+".mesh"))
                throw new InvalidDataException("Player "+hero);
            actor=players[0];
            if(charactersOnly)return;
            rails=JsonUtility.FromJson<Rails>(Encoding.UTF8.GetString(Bytes("Optics.json"))).items;
            sights=JsonUtility.FromJson<Sights>(Encoding.UTF8.GetString(Bytes("SightCatalog.json"))).items;
            var keys=Encoding.UTF8.GetString(Bytes("storm67-armory-v1")).Split('\n');
            if(keys.Length!=12)throw new InvalidDataException("Incorrect weapon count");
            for(int index=0;index<keys.Length;index++){
                string k=keys[index];
                if(!InfantryTuning67.Get(index,out var profile)||profile.key!=k)throw new InvalidDataException("Slot "+index);
                if(!Has(k+".mesh")||!Has(k+".anim")||!Has(k+"Fire.pcm"))throw new InvalidDataException(k);
            }
        }catch{file.Dispose();throw;}
    }
    public void Dispose(){
        file.Dispose();
        foreach(var asset in owned)if(asset)Object.Destroy(asset);
        owned.Clear();
    }
    internal bool Has(string key)=>file.GetEntry(key)!=null;
    byte[] Bytes(string key){
        var e=file.GetEntry(key);
        if(e==null||e.Length<1||e.Length>128*1024*1024)throw new InvalidDataException(key);
        var data=new byte[(int)e.Length];
        using(var stream=e.Open()){
            int at=0;
            while(at<data.Length){
                int n=stream.Read(data,at,data.Length-at);
                if(n<=0)throw new EndOfStreamException(key);
                at+=n;
            }
        }
        return data;
    }
    internal BinaryReader Reader(string name)=>new BinaryReader(new MemoryStream(Bytes(name),false));
    internal static string Name(BinaryReader r)=>Encoding.UTF8.GetString(r.ReadBytes(Count(r,4096)));
    internal static int Count(BinaryReader r,int max){
        int n=r.ReadInt32();
        if(n<0||n>max)throw new InvalidDataException("Array length "+n);
        return n;
    }
    internal static Vector3 Vec(BinaryReader r)=>new Vector3(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    internal static Quaternion Rot(BinaryReader r)=>new Quaternion(r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
    internal AudioClip Clip(string key){
        byte[] data=Bytes(key+".pcm");
        int channels=BitConverter.ToInt32(data,0),rate=BitConverter.ToInt32(data,4);
        if(channels<1||channels>8||rate<8000||rate>192000)throw new InvalidDataException(key);
        var pcm=new float[(data.Length-8)/2];
        for(int i=0;i<pcm.Length;i++)pcm[i]=BitConverter.ToInt16(data,8+2*i)/32768f;
        var clip=AudioClip.Create(key,pcm.Length/channels,channels,rate,false);
        clip.SetData(pcm,0);return clip;
    }
    Texture2D Image(int id,bool normal){
        if(textures.TryGetValue(id,out var t))return t;
        if(!normal&&Has(id+".png")){
            t=Own(new Texture2D(2,2,TextureFormat.RGBA32,true,false));
            if(!t.LoadImage(Bytes(id+".png"),true))throw new InvalidDataException("Cloth texture "+id);
            t.name="Fabric "+id;t.filterMode=FilterMode.Trilinear;t.anisoLevel=4;
            textures.Add(id,t);return t;
        }
        using(var r=Reader(id+".tex")){
            int w=Count(r,8192),h=Count(r,8192);
            var format=(TextureFormat)r.ReadInt32();int mips=Count(r,16);
            t=Own(new Texture2D(w,h,format,mips,normal));
            t.name="Local texture "+id;
            t.LoadRawTextureData(r.ReadBytes((int)r.BaseStream.Length-16));
            t.filterMode=FilterMode.Trilinear;t.anisoLevel=4;t.Apply(false,true);
            textures.Add(id,t);return t;
        }
    }
    internal Material MaterialFor(int main,int normal,float cut,bool view){
        var key=(main,normal,cut,view);
        if(materials.TryGetValue(key,out var m))return m;
        m=Own(new Material(shader){enableInstancing=true});
        m.SetFloat("_Cut",cut);m.SetFloat("_View",view?1:0);
        if(main!=0)m.mainTexture=Image(main,false);
        if(main!=0&&Has(main+".png"))m.SetFloat("_Actor67",1);
        if(normal!=0){m.SetTexture("_NormalTex",Image(normal,true));m.SetFloat("_Detail",1);}
        materials.Add(key,m);return m;
    }
    // Receivers shipped without iron sights share a rail-mounted open notch and post.
    // Build once in millimetres, with a single draw call for both bases and their inlays.
    Mesh ironMesh;
    readonly Material[] ironFinish=new Material[2];
    internal void IronMount(Transform parent,bool view){
        if(!ironMesh){
            var points=new List<Vector3>();
            var faces=new List<int>();
            var uv=new List<Vector2>();
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int tone){
                int i=points.Count;
                points.Add(a*.001f);points.Add(b*.001f);points.Add(c*.001f);points.Add(d*.001f);
                for(int j=0;j<4;j++)uv.Add(new Vector2((tone+.5f)/4,.5f));
                faces.Add(i);faces.Add(i+1);faces.Add(i+2);faces.Add(i);faces.Add(i+2);faces.Add(i+3);
            }
            void Piece(float x,float z,float bottom,float top,float width,float depth,int tone,float taper=1){
                var a=new Vector3(x-width/2,bottom,z-depth/2);
                var b=new Vector3(x+width/2,bottom,z-depth/2);
                var c=new Vector3(x+width*taper/2,top,z-depth/2);
                var d=new Vector3(x-width*taper/2,top,z-depth/2);
                var k=Vector3.forward*depth;
                Quad(a,d,c,b,tone);Quad(a+k,b+k,c+k,d+k,tone);
                Quad(d,d+k,c+k,c,tone);Quad(a,b,b+k,a+k,tone);
                Quad(a,a+k,d+k,d,tone);Quad(b,c,c+k,b+k,tone);
            }
            foreach(float z in new[]{-44f,127f}){
                Piece(0,z,-1,6,27,26,0,.87f);
                Piece(0,z,6,10,22,19,2,.81f);
                Piece(0,z,10,25,15,12,1,.69f);
            }
            Piece(0,-44,23,29,26,10,0);
            Piece(0,-44,29,32,31,9,1);
            Piece(0,127,23,30,22,11,0);
            Piece(0,127,30,38,4,4,1,.62f);
            Piece(0,124.8f,35,38,1.45f,.5f,3);
            for(int side=-1;side<=1;side+=2){
                Piece(9.8f*side,-44,32,38,12,9,1,.77f);
                Piece(9.8f*side,-44,38,38.45f,9.2f,9,2);
                Piece(7.4f*side,-48.8f,34.8f,36.5f,1.7f,.7f,3);
                Piece(10*side,127,28,42,3.3f,10,1,.59f);
                for(int i=0;i<3;i++)Piece(12.6f*side,-48.7f,32.8f+i*1.4f,33.3f+i*1.4f,3,.5f,0);
            }
            ironMesh=Own(new Mesh{name="Rail irons"});
            ironMesh.SetVertices(points);ironMesh.SetUVs(0,uv);ironMesh.SetTriangles(faces,0);
            ironMesh.RecalculateNormals();
            var palette=Own(new Texture2D(4,1,TextureFormat.RGBA32,false){filterMode=FilterMode.Point});
            palette.SetPixels32(new[]{new Color32(23,29,33,255),new Color32(48,56,60,255),
                new Color32(84,95,100,255),new Color32(224,242,201,255)});
            palette.Apply(false,true);
            for(int j=0;j<2;j++)ironFinish[j]=Own(new Material(MaterialFor(0,0,0,j==1)){mainTexture=palette});
        }
        var node=Node("Rear notch and front blade",parent).gameObject;
        node.AddComponent<MeshFilter>().sharedMesh=ironMesh;
        var renderer=node.AddComponent<MeshRenderer>();
        renderer.sharedMaterial=ironFinish[view?1:0];
        renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
    }
    internal sealed class Surface {
        internal string group,name;
        internal Vector3 pos,scale;
        internal Quaternion rot;
        internal int main,normal;
        internal float cut;
        internal Mesh mesh;
        internal string[] bones;
    }
    static T[] ArrayData<T>(BinaryReader r,int n,int stride) where T:struct {
        var buffer=r.ReadBytes(n*stride);
        if(buffer.Length!=n*stride)throw new EndOfStreamException();
        var result=new T[n];
        var pin=System.Runtime.InteropServices.GCHandle.Alloc(result,System.Runtime.InteropServices.GCHandleType.Pinned);
        try{System.Runtime.InteropServices.Marshal.Copy(buffer,0,pin.AddrOfPinnedObject(),buffer.Length);}
        finally{pin.Free();}
        return result;
    }
    Surface[] ReadSurfaces(string key){
        if(geometry.TryGetValue(key,out var saved))return saved;
        using(var r=Reader(key+".mesh")){
            var result=new Surface[Count(r,2048)];
            for(int index=0;index<result.Length;index++){
                ref var s=ref result[index];
                s=new Surface{group=Name(r),name=Name(r),pos=Vec(r),rot=Rot(r),scale=Vec(r),
                    main=r.ReadInt32(),normal=r.ReadInt32()};
                int n=Count(r,1000000);
                s.cut=r.ReadSingle();int count=Count(r,6000000);
                var mesh=s.mesh=Own(new Mesh{name=s.name});
                if(n>65535)mesh.indexFormat=IndexFormat.UInt32;
                mesh.vertices=ArrayData<Vector3>(r,n,12);
                mesh.normals=ArrayData<Vector3>(r,n,12);
                mesh.uv=ArrayData<Vector2>(r,n,8);
                mesh.triangles=ArrayData<int>(r,count,4);
                if(s.normal!=0)mesh.RecalculateTangents();
                if(key.StartsWith("Arms",StringComparison.Ordinal)||key.StartsWith("Legs",StringComparison.Ordinal)){
                    s.bones=new string[Count(r,2048)];
                    var bind=new Matrix4x4[s.bones.Length];
                    for(int j=0;j<bind.Length;j++){
                        s.bones[j]=Name(r);
                        for(int x=0;x<4;x++)for(int y=0;y<4;y++)bind[j][x,y]=r.ReadSingle();
                    }
                    int head=Array.IndexOf(s.bones,"頭");
                    if(head>=0)heights[key.Substring(4)]=-bind[head].m13+.065f;
                    mesh.bindposes=bind;
                    var weights=new BoneWeight[n];
                    for(int j=0;j<n;j++){
                        weights[j].boneIndex0=r.ReadInt32();weights[j].boneIndex1=r.ReadInt32();
                        weights[j].boneIndex2=r.ReadInt32();weights[j].boneIndex3=r.ReadInt32();
                    }
                    for(int j=0;j<n;j++){
                        weights[j].weight0=r.ReadSingle();weights[j].weight1=r.ReadSingle();
                        weights[j].weight2=r.ReadSingle();weights[j].weight3=r.ReadSingle();
                    }
                    mesh.boneWeights=weights;
                }
            }
            if(r.BaseStream.Position!=r.BaseStream.Length)throw new InvalidDataException(key);
            geometry[key]=result;return result;
        }
    }
    internal static Transform Node(string name,Transform parent){
        var t=new GameObject(name).transform;
        t.SetParent(parent,false);
        if(parent)t.gameObject.layer=parent.gameObject.layer;
        return t;
    }
    internal static Transform Joint(Dictionary<string,Transform> joints,string name,Transform root){
        if(!joints.TryGetValue(name,out var t))joints.Add(name,t=Node(name,root));
        return t;
    }
    internal string actor;
    internal readonly string[] players;
    readonly Dictionary<string,float> heights=new Dictionary<string,float>();
    internal float Height(string character)=>heights.TryGetValue(character,out var h)?h:1.47f;
    readonly Dictionary<Mesh,Mesh> shortSleeves=new Dictionary<Mesh,Mesh>();
    Mesh ToolMesh(Surface s){
        if(shortSleeves.TryGetValue(s.mesh,out var cached))return cached;
        var original=s.mesh;
        var skin=original.boneWeights;
        var triangles=original.triangles;
        var trimmed=new List<int>(triangles.Length);
        var keep=Array.ConvertAll(s.bones,b=>b.Contains("手")||b.Contains("ひじ")||b.Contains("指"));
        bool Forearm(int i){
            var w=skin[i];
            float amount=(keep[w.boneIndex0]?w.weight0:0)+(keep[w.boneIndex1]?w.weight1:0)+
                (keep[w.boneIndex2]?w.weight2:0)+(keep[w.boneIndex3]?w.weight3:0);
            return amount>.91f;
        }
        for(int j=0;j<triangles.Length;j+=3){
            int a=triangles[j],b=triangles[j+1],c=triangles[j+2];
            if(Forearm(a)&&Forearm(b)&&Forearm(c)){trimmed.Add(a);trimmed.Add(b);trimmed.Add(c);}
        }
        Mesh copy=null;
        if(trimmed.Count>0){
            copy=Own(Object.Instantiate(original));copy.SetTriangles(trimmed,0);
        }
        shortSleeves[original]=copy;return copy;
    }
    internal void Model(string key,Transform root,Dictionary<string,Transform> joints,bool view,bool tool=false,Dictionary<string,(Vector3 p,Quaternion q)> skinRest=null){
        foreach(var s in ReadSurfaces(key)){
            var mesh=tool?ToolMesh(s):s.mesh;
            if(!mesh)continue;
            var group=Joint(joints,s.group,root);
            var t=Node(s.name,group);
            t.localPosition=s.pos;t.localRotation=s.rot;t.localScale=s.scale;
            Renderer renderer;
            if(s.bones!=null){
                var skin=t.gameObject.AddComponent<SkinnedMeshRenderer>();
                if(skinRest!=null){
                    // Resolve each skinned alias, including MMD *_D, helper
                    // and twist bones omitted from the shared travel film.
                    var bind=mesh.bindposes;
                    for(int i=0;i<s.bones.Length;i++){
                        string name=s.bones[i];
                        var node=Joint(joints,name,root);
                        if(skinRest.ContainsKey(name))continue;
                        var rest=bind[i].inverse;
                        Vector3 point=rest.GetColumn(3);
                        var position=s.pos+s.rot*Vector3.Scale(s.scale,point);
                        var rotation=s.rot*rest.rotation;
                        skinRest.Add(name,(position,rotation));
                        node.SetLocalPositionAndRotation(position,rotation);
                    }
                }
                skin.bones=Array.ConvertAll(s.bones,k=>joints.TryGetValue(k,out var b)?b:root);
                skin.rootBone=root;skin.sharedMesh=mesh;skin.updateWhenOffscreen=true;
                skin.quality=SkinQuality.Bone4;
                renderer=skin;
            }else{
                t.gameObject.AddComponent<MeshFilter>().sharedMesh=s.mesh;
                renderer=t.gameObject.AddComponent<MeshRenderer>();
            }
            // Arms are projected with a fixed field of view. A 10x world
            // frustum otherwise drops the receiver while retaining the optic.
            // Enlarge only the active view's culling bounds, never shared meshes.
            if(view&&!tool&&renderer is MeshRenderer){
                var bounds=renderer.localBounds;
                bounds.Expand(2f);
                renderer.localBounds=bounds;
            }
            renderer.sharedMaterial=MaterialFor(s.main,s.normal,s.cut,view);
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
    }
}
