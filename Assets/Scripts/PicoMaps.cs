using System;
using System.IO;
using System.IO.Compression;
using UnityEngine;

public partial class Frontline
{
    string sectorProblem;
    // The installed ARM64 player is a single signed APK. Streaming directly from
    // the ZIP avoids a second 214 MB map cache and needs no network or storage permissions.
    sealed class PackagedMap : Stream {
        readonly ZipArchive package;
        readonly Stream source;
        readonly long length;
        long cursor;
        public PackagedMap(string file,string mapName){
            var input=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.Read,131072);
            try{
                package=new ZipArchive(input,ZipArchiveMode.Read,false);
                var entry=package.GetEntry("assets/"+mapName);
                if(entry==null||entry.Length<4096)throw new InvalidDataException(mapName);
                length=entry.Length;
                source=new BufferedStream(entry.Open(),131072);
            }catch{
                package?.Dispose();input.Dispose();throw;
            }
        }
        public override bool CanRead=>true;
        public override bool CanSeek=>false;
        public override bool CanWrite=>false;
        public override long Length=>length;
        public override long Position {get=>cursor;set=>throw new NotSupportedException();}
        public override int Read(byte[] buffer,int offset,int count){
            int n=source.Read(buffer,offset,count);
            cursor+=n;return n;
        }
        public override int ReadByte(){int n=source.ReadByte();if(n>=0)cursor++;return n;}
        protected override void Dispose(bool disposing){
            if(disposing){source?.Dispose();package?.Dispose();}
            base.Dispose(disposing);
        }
        public override void Flush(){}
        public override void Write(byte[] buffer,int offset,int count)=>throw new NotSupportedException();
        public override long Seek(long offset,SeekOrigin where)=>throw new NotSupportedException();
        public override void SetLength(long size)=>throw new NotSupportedException();
    }
    Stream OpenSector(string mapName){
        try{
#if UNITY_ANDROID && !UNITY_EDITOR
            string package=Application.dataPath;
#else
            string package=null;
            if(vr&&exam){
                var args=Environment.GetCommandLineArgs();
                int at=Array.IndexOf(args,"-s67-package");
                if(at>=0&&at+1<args.Length)package=args[at+1];
            }
#endif
            if(!string.IsNullOrEmpty(package)){
                var stream=new PackagedMap(package,mapName);
                Debug.Log("S67_APK_MAP "+mapName+" bytes="+stream.Length);
                return stream;
            }
            return new FileStream(Path.Combine(Application.streamingAssetsPath,mapName),FileMode.Open,FileAccess.Read,FileShare.Read,262144);
        }catch(Exception e){
            Debug.LogError("S67_MAP_OPEN "+e.Message);
            sectorProblem="无法读取地图，请检查安装包是否完整";
            return null;
        }
    }
}
