using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Rasterise only solid parts of the permanent tactical frames. Keeping
    // these separate from the cuttable volume avoids both double rendering
    // and treating a complete 16 m tile as a foundation.
    readonly List<(Bounds box,Vector3 at,float yaw)> lobbyCores67=
        new List<(Bounds,Vector3,float)>();
    readonly Dictionary<int,ulong> supportFaces67=new Dictionary<int,ulong>();
    void IndexCores67(){
        supportFaces67.Clear();
        foreach(var b in lobbyCores67)FrameVolume67(b.box,b.at,b.yaw);
        foreach(var room in blocks){
            if(!room.gameFrame||room.ruin)continue;
            foreach(var p in room.pieces)
                if(p.solid&&p.role==BuildingGeometry67.Role.Core)
                    FrameVolume67(new Bounds(p.p,p.s),room.origin,0);
        }
    }
    void FrameVolume67(Bounds b,Vector3 origin,float yaw){
        float c=Cos(yaw*Deg2Rad),s=Sin(yaw*Deg2Rad);
        var center=origin+Y(yaw)*b.center;
        var e=b.extents;
        float dx=Abs(c)*e.x+Abs(s)*e.z,dz=Abs(c)*e.z+Abs(s)*e.x;
        int left=FloorToInt((center.x-dx+320)*4),right=CeilToInt((center.x+dx+320)*4);
        int rear=FloorToInt((center.z-dz+256)*4),front=CeilToInt((center.z+dz+256)*4);
        int lo=Max(0,FloorToInt((center.y-e.y+8)*4+.001f)),hi=CeilToInt((center.y+e.y+8)*4-.001f);
        for(int x=left;x<right;x++)for(int z=rear;z<front;z++){
            float u=x*.25f-319.875f-center.x,v=z*.25f-255.875f-center.z;
            if(Abs(c*u-s*v)>e.x+.032f||Abs(s*u+c*v)>e.z+.032f)continue;
            for(int y=lo;y<hi;){
                int end=Min((y|63)+1,hi);
                ulong bits=(ulong.MaxValue<<(y&63))&(ulong.MaxValue>>(63-((end-1)&63)));
                int key=LoadPath67.Key(x,y,z);
                supportFaces67.TryGetValue(key,out ulong old);
                supportFaces67[key]=old|bits;
                y=end;
            }
        }
    }
    bool FixedContact67(int key,ulong band){
        if(supportFaces67.Count==0)return false;
        bool Touch(int k,ulong bits)=>supportFaces67.TryGetValue(k,out ulong m)&&(m&bits)!=0;
        return Touch(key,band|(band>>1)|(band<<1))||
            Touch(key-16,band)||Touch(key+16,band)||Touch(key-65536,band)||Touch(key+65536,band)||
            ((key&15)>0&&(band&1)!=0&&Touch(key-1,1UL<<63))||
            ((key&15)<15&&(band>>63)!=0&&Touch(key+1,1UL));
    }
}
