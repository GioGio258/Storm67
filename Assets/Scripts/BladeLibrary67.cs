using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using UnityEngine;
using static Clay;
using static UnityEngine.Mathf;
using static ArmLibrary67;
using Object=UnityEngine.Object;

// A single mesh and material serve the first person, world actors and exhibit.
// The pose stream is camera-space, metres, 60 Hz. No GameObjects per frame.
internal sealed class BladeLibrary67 : IDisposable
{
    internal const int Last=453, Landmarks=44;
    internal readonly Vector3[] pivot=new Vector3[Last],joints=new Vector3[Last*Landmarks];
    internal readonly Quaternion[] rotation=new Quaternion[Last];
    internal bool Local {get;private set;}
    internal Mesh mesh;
    Material finish;
    Texture2D surface,normal;
    readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
    internal void Install(Dictionary<string,AudioClip> fx){
        foreach(var cue in clips)fx[cue.Key]=cue.Value;
        clips.Clear(); // Lifetime now belongs to the round audio mixer.
    }
    public void Dispose(){
        Object.Destroy(mesh);Object.Destroy(finish);Object.Destroy(surface);Object.Destroy(normal);
        foreach(var c in clips.Values)Object.Destroy(c);
        clips.Clear();
    }
    internal static BladeLibrary67 Open(bool stock){
        foreach(var name in stock?new[]{"PatrolBlade67.pack"}:new[]{"LocalBlade67.pack","PatrolBlade67.pack"}){
            string path=Path.Combine(Application.streamingAssetsPath,name);
            if(!File.Exists(path))continue;
            var result=new BladeLibrary67();
            try{
                result.Load(path,name=="LocalBlade67.pack");
                Debug.Log("S67_BLADE "+name+" vertices="+result.mesh.vertexCount);
                return result;
            }catch(Exception e){
                result.Dispose();Debug.LogWarning(name+" disabled: "+e.Message);
            }
        }
        return null;
    }
    void Load(string path,bool local){
        using var archive=new ZipArchive(File.OpenRead(path),ZipArchiveMode.Read);
        byte[] Bytes(string name,int limit){
            var entry=archive.GetEntry(name);
            if(entry==null||entry.Length<4||entry.Length>limit)throw new InvalidDataException(name);
            using var r=new BinaryReader(entry.Open());
            var buf=r.ReadBytes((int)entry.Length);
            if(buf.Length!=entry.Length)throw new EndOfStreamException();
            return buf;
        }
        using(var r=new BinaryReader(new MemoryStream(Bytes("blade.mesh",4000000)))){
            if(r.ReadUInt32()!=0x3736424B)throw new InvalidDataException("KB67 header");
            int n=Count(r,65000),m=Count(r,240000);
            if(n<3||m<3||m%3!=0)throw new InvalidDataException("Knife triangles");
            var points=new Vector3[n];var normals=new Vector3[n];var uv=new Vector2[n];var faces=new int[m];
            for(int i=0;i<n;i++){
                points[i]=Vec(r);normals[i]=Vec(r);uv[i]=new Vector2(r.ReadSingle(),r.ReadSingle());
            }
            for(int i=0;i<m;i++)faces[i]=Count(r,n-1);
            mesh=new Mesh{name="Karambit 67"};
            mesh.vertices=points;mesh.normals=normals;mesh.uv=uv;mesh.triangles=faces;
            mesh.RecalculateTangents();mesh.RecalculateBounds();
        }
        var shader=Resources.Load<Shader>("ImportedArms67");
        if(!shader||!shader.isSupported)throw new InvalidDataException("Knife surface");
        finish=new Material(shader){name="Karambit · Steel",enableInstancing=true};
        finish.SetFloat("_Blade67",1);
        surface=new Texture2D(2,2,TextureFormat.RGBA32,true,false){anisoLevel=4};
        if(!surface.LoadImage(Bytes("surface.png",4194304),true))throw new InvalidDataException("Knife albedo");
        finish.mainTexture=surface;
        if(local){
            normal=new Texture2D(2,2,TextureFormat.RGBA32,true,true){anisoLevel=4};
            if(!normal.LoadImage(Bytes("normal.png",4194304),true))throw new InvalidDataException("Knife normal map");
            finish.SetTexture("_NormalTex",normal);finish.SetFloat("_Detail",1);
        }
        using(var r=new BinaryReader(new MemoryStream(Bytes("performance",Last*(7+3*Landmarks)*4)))){
            for(int i=0;i<Last;i++){
                pivot[i]=Vec(r);rotation[i]=Rot(r).normalized;
                for(int j=0;j<Landmarks;j++)joints[Landmarks*i+j]=Vec(r);
                if(i>=13&&i<274&&!(pivot[i].z>.11f&&pivot[i].z<.78f))
                    throw new InvalidDataException("Invalid inspect trajectory");
            }
        }
        if(local){
            foreach(string key in new[]{"bladeDraw","bladeAway","bladeTurn","bladeReturn"}){
                var bytes=Bytes(key+".pcm",512000);int hz=BitConverter.ToInt32(bytes,0);
                if(hz<8000||hz>96000||bytes.Length<100)throw new InvalidDataException(key);
                var pcm=new float[(bytes.Length-4)/2];
                for(int i=0;i<pcm.Length;i++)pcm[i]=BitConverter.ToInt16(bytes,4+2*i)/32768f;
                var sound=AudioClip.Create(key,pcm.Length,1,hz,false);
                clips.Add(key,sound);sound.SetData(pcm,0);
            }
        }
        Local=local;
    }
    internal void Sample(float frame,out Vector3 point,out Quaternion q,Vector3[] hands){
        float at=Clamp(frame-1,0,Last-1);int a=(int)at,b=Min(Last-1,a+1);float f=at-a;
        q=Quaternion.Slerp(rotation[a],rotation[b],f);
        point=Vector3.Lerp(pivot[a],pivot[b],f);
        // In the supplied rig the weapon socket is offset from the ring.
        // Apply it after interpolation, in the rotating grip basis.
        if(Local)point+=q*V(.004f,-.014f,.081f);
        if(hands==null)return;
        for(int j=0;j<Landmarks;j++)hands[j]=Vector3.Lerp(joints[a*Landmarks+j],joints[b*Landmarks+j],f);
    }
    internal GameObject Instance(string name,Transform parent,bool fp=false,int layer=0){
        var go=Clay.Node(name,default,parent,layer);
        var obj=fp?go:Clay.Node("Karambit",default,go.transform,layer);
        if(!fp){
            // Match the hand attachment of existing block soldiers, whose
            // gear socket is above the right fist and faces local +Z.
            obj.transform.localRotation=Quaternion.Euler(95,0,0);
            obj.transform.localPosition=V(0,-.053f,-.010f);
            obj.transform.localScale=Vector3.one*1.24f;
        }
        var r=RenderMesh(obj,mesh,!fp,finish);
        if(fp){
            var props=new MaterialPropertyBlock();props.SetFloat("_View",3);r.SetPropertyBlock(props);
            var bounds=r.localBounds;bounds.Expand(.55f);r.localBounds=bounds;
            r.receiveShadows=false;go.SetActive(false);
        }
        return go;
    }
}
