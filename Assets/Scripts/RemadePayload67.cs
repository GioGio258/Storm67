using System;
using System.IO;
using System.IO.Compression;

internal static class RemadePayload67
{
    // Use the existing V67 reader for each independent rebuild. Gzip loads
    // into a bounded seekable stream, without an on-disk cache or old sector.
    internal static MemoryStream Open(int length,int parts,Func<int,byte[]> segment)
    {
        if(length<7_000_000||length>128_000_000||parts<1||parts>192)
            throw new InvalidDataException("重制地图包尺寸不合法");
        using var archive=new MemoryStream();
        for(int i=0;i<parts;i++){
            var block=segment(i);
            if(block==null||block.Length==0||block.Length>262_144)
                throw new InvalidDataException("重制地图包缺少数据段 "+i);
            archive.Write(block,0,block.Length);
        }
        archive.Position=0;
        using var zip=new GZipStream(archive,CompressionMode.Decompress);
        var data=new byte[length];
        int filled=0;
        while(filled<data.Length){
            int n=zip.Read(data,filled,data.Length-filled);
            if(n==0)throw new InvalidDataException("重制地图包已截断");
            filled+=n;
        }
        if(zip.ReadByte()!=-1)throw new InvalidDataException("重制地图包内容超出声明");
        return new MemoryStream(data,false);
    }
}
