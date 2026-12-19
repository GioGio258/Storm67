using System;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
using System.Security.Cryptography;

// Replace only the measured native tile records while the normal sector reader
// streams them. Terrain, spawns, palette and distant tiles come from the base file.
internal sealed class PointRepairStream67 : Stream {
    internal readonly struct Feature {
        internal readonly int kind;
        internal readonly float x,z,y,w,h,yaw;
        internal Feature(BinaryReader r){
            kind=r.ReadByte(); x=r.ReadSingle();z=r.ReadSingle();y=r.ReadSingle();
            w=r.ReadSingle();h=r.ReadSingle();yaw=r.ReadSingle();
        }
    }
    sealed class SpanTile {internal long at,end;internal int pos,outLen,packed;}
    readonly Stream stock;
    readonly byte[] pack;
    readonly List<SpanTile> spans=new List<SpanTile>();
    readonly long size;
    long pos;
    int next,used;
    byte[] decoded,previousRecord;
    long repairedEnd=-1;

    // The loader applies mode-specific openings before it carves rooms.
    // Retain a single unpatched record so the support pass sees both cuts.
    // Only the reader at the exact end of this tile can retrieve its runs.
    internal byte[] TakeOriginalRuns(){
        if(pos!=repairedEnd||previousRecord==null)return null;
        byte[] raw=previousRecord;
        previousRecord=null;
        int count=BitConverter.ToInt32(raw,36);
        if((uint)count>64*64*64||count*6>raw.Length-40)
            throw new InvalidDataException("Original objective runs");
        var runs=new byte[count*6];
        Buffer.BlockCopy(raw,raw.Length-runs.Length,runs,0,runs.Length);
        return runs;
    }
    internal PointRepairStream67(Stream stock,byte[] pack,Predicate<Feature> accept,List<Feature> accepted){
        this.stock=stock;this.pack=pack;size=stock.Length;
        if(!stock.CanSeek||stock.Position!=0||pack==null)return;
        using var r=new BinaryReader(new MemoryStream(pack,false));
        if(r.ReadUInt32()!=0x37364450||r.ReadInt64()!=size)return;
        int groups=r.ReadUInt16();
        using var sha=SHA256.Create();
        var verified=new List<Feature>();
        try{
            for(int i=0;i<groups;i++){
                int f=r.ReadUInt16(),t=r.ReadUInt16(); var features=new Feature[f]; bool ok=true;
                for(int k=0;k<f;k++){features[k]=new Feature(r);if(!accept(features[k]))ok=false;}
                var local=new List<SpanTile>(t);
                for(int k=0;k<t;k++){
                    long at=r.ReadInt64();int old=r.ReadInt32(),actual=r.ReadInt32(),compressed=r.ReadInt32();
                    var hash=r.ReadBytes(32);
                    if(at<0||old<40||at+old>stock.Length||actual<40||compressed<=0||
                       actual>32*1024*1024||old>32*1024*1024||compressed>pack.Length-r.BaseStream.Position)
                        throw new InvalidDataException("Objective tile index");
                    if(ok){
                        stock.Position=at;
                        var raw=new byte[old];ReadAll(stock,raw);
                        var digest=sha.ComputeHash(raw);
                        for(int b=0;b<digest.Length;b++)if(digest[b]!=hash[b]){ok=false;break;}
                    }
                    local.Add(new SpanTile{at=at,end=at+old,pos=(int)r.BaseStream.Position,outLen=actual,packed=compressed});
                    r.BaseStream.Position+=compressed;
                }
                if(!ok)continue;
                foreach(var s in local){spans.Add(s);size+=s.outLen-(s.end-s.at);}
                verified.AddRange(features);
            }
            if(r.BaseStream.Position!=pack.Length)throw new InvalidDataException("Objective tile tail");
            spans.Sort((a,b)=>a.at.CompareTo(b.at));
            for(int i=1;i<spans.Count;i++)if(spans[i].at<spans[i-1].end)throw new InvalidDataException("Overlapping objective records");
            accepted.AddRange(verified);
        }finally{stock.Position=0;}
    }
    static void ReadAll(Stream s,byte[] b){
        for(int done=0;done<b.Length;){int n=s.Read(b,done,b.Length-done);if(n<=0)throw new EndOfStreamException();done+=n;}
    }
    public override int Read(byte[] b,int offset,int count){
        int total=0;
        while(total<count){
            var s=next<spans.Count?spans[next]:null;
            if(s==null||decoded==null&&stock.Position<s.at){
                int n=stock.Read(b,offset+total,(int)Math.Min(count-total,s==null?count-total:s.at-stock.Position));
                if(n==0)break;total+=n;continue;
            }
            if(decoded==null){
                using var zip=new GZipStream(new MemoryStream(pack,s.pos,s.packed,false),CompressionMode.Decompress);
                var source=new byte[checked((int)(s.end-s.at))];ReadAll(stock,source);
                decoded=new byte[s.outLen];using var ops=new BinaryReader(zip);
                for(int k=0;k<decoded.Length;){
                    int op=ops.ReadInt32();if(op==0||op==int.MinValue||Math.Abs(op)>decoded.Length-k)throw new InvalidDataException("Objective span");
                    int n=Math.Abs(op);
                    if(op>0){int from=ops.ReadInt32();if(from<0||from>source.Length-n)throw new InvalidDataException("Objective copy");Buffer.BlockCopy(source,from,decoded,k,n);}
                    else for(int j=0;j<n;){int got=zip.Read(decoded,k+j,n-j);if(got==0)throw new EndOfStreamException();j+=got;}
                    k+=n;
                }
                if(zip.ReadByte()!=-1)throw new InvalidDataException("Objective tile length");
                previousRecord=source;
                repairedEnd=pos+total+decoded.Length;
                stock.Position=s.end;used=0;
            }
            int take=Math.Min(count-total,decoded.Length-used);Buffer.BlockCopy(decoded,used,b,offset+total,take);
            used+=take;total+=take;
            if(used==decoded.Length){decoded=null;next++;}
        }
        pos+=total;return total;
    }
    public override long Position{get=>pos;set=>throw new NotSupportedException();}
    public override long Length=>size;
    public override bool CanRead=>true;public override bool CanSeek=>false;public override bool CanWrite=>false;
    public override void Flush(){} public override long Seek(long p,SeekOrigin o)=>throw new NotSupportedException();
    public override void SetLength(long n)=>throw new NotSupportedException();
    public override void Write(byte[] b,int o,int n)=>throw new NotSupportedException();
    protected override void Dispose(bool disposing){if(disposing)stock.Dispose();base.Dispose(disposing);}
}
