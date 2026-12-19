using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    LoadPath67 loadPath;
    int failedSpans,failedBlocks;
    Vector3 lastFootingHit;
    // One lazily expanded page is 16 x 16 x 16 metres. A coarse upper
    // cell occupies 2 x 2 x 2 fine cells in the solver, but is drawn once.
    Facade BearingTile(int x,int y,int z){
        if((uint)x>=40||(uint)z>=32||(uint)y>=16)return null;
        var key=new Vector3Int(x,y,z);
        if(field.TryGetValue(key,out var tile))return tile;
        if(y<2||!highBlocks.TryGetValue(TowerTile(key),out var high)||!high.renderer.gameObject.activeSelf)return null;
        return high;
    }
    ulong[] BearingBits(int x,int y,int z){
        var t=BearingTile(x,y,z);
        if(t?.runs==null)return null;
        bool coarse=t.type==1;
        int dx=coarse?(x&1)*32:0,dy=coarse?(y&1)*32:0,dz=coarse?(z&1)*32:0;
        int size=coarse?32:64;
        var a=t.runs;
        ulong[] column=null;
        for(int i=0;i<a.Length;i+=6){
            int u=a[i]-dx,v=a[i+1]-dy;
            if((uint)u>=size||(uint)v>=size)continue;
            int first=Max(a[i+2],dz),stop=Min(a[i+2]+a[i+3],dz+size);
            if(first>=stop)continue;
            if(column==null)column=new ulong[4096];
            for(int w=first;w<stop;w++){
                int k=(a[i]<<12)|(a[i+1]<<6)|w;
                if(t.removed!=null&&t.removed[k]&&(!t.edges.TryGetValue(k,out var chip)||chip.count<16))continue;
                if(coarse){
                    ulong bits=3UL<<(v*2);
                    int c=(u<<7)|((w-dz)<<1);
                    column[c]|=bits;column[c+1]|=bits;column[c+64]|=bits;column[c+65]|=bits;
                }else column[(u<<6)|w]|=1UL<<v;
            }
        }
        return column;
    }
    bool Footing67(int x,int y,int z){
        float u=x*.25f-319.875f,v=z*.25f-255.875f,h=y*.25f-8;
        if(h<=Max(-4.32f,Soil(u,v))+.205f)return true;
        var tile=BearingTile(x>>6,y>>6,z>>6);
        if(tile!=null&&tile.hardnessScale==0)return true;
        // A bridge can carry a small fitting at the surface. Lobby and
        // hangar contacts are tested on the actual occupied spans.
        if(arena==0&&h<=Soil(u,v)+.69f&&BridgeFoot(u,v))return true;
        return false;
    }
    LoadPath67 BearingSolver67()=>loadPath??=new LoadPath67(BearingBits,Footing67,DropSpan67,FixedContact67);
    void InvalidateBearing(Facade t,int index){
        if(t.edges.TryGetValue(index,out var chip)&&chip.count>=16)return;
        var a=Vector3Int.RoundToInt((t.origin-cityCorner)*4);
        BearingSolver67().Cut(a.x+(index>>12),a.y+((index>>6)&63),a.z+(index&63));
    }
    void FootingChanged67(int x,int z,int cm){
        if(x<-320||x>=320||z<-256||z>=256)return;
        int y=Clamp(RoundToInt(cm*.04f)+32,0,127);
        var solver=BearingSolver67();
        for(int dx=-3;dx<4;dx++)for(int dz=-3;dz<4;dz++)
            solver.Cut((x+320)*4+dx,y,(z+256)*4+dz,false);
    }
    sealed class SpanLoss67 {
        internal Bounds extent;
        internal Vector3 origin,hit;
        internal int removed,piles;
        internal readonly Dictionary<Vector3Int,List<Piece>> parts=new Dictionary<Vector3Int,List<Piece>>();
    }
    readonly Queue<SpanLoss67> failures67=new Queue<SpanLoss67>();
    void DropSpan67(List<LoadPath67.Strip> bands){
        var extent=new Bounds();bool started=false;
        foreach(var b in bands){
            float x=LoadPath67.X(b.key)*.25f-319.875f,z=LoadPath67.Z(b.key)*.25f-255.875f;
            var p=V(x,(LoadPath67.Y(b.key)+LoadPath67.Low(b.mask))*.25f-7.875f,z);
            if(!started){extent=new Bounds(p,smallCell);started=true;}
            else extent.Encapsulate(p);
            ulong bits=b.mask;
            int last=0;
            while(bits!=0){last=LoadPath67.Low(bits);bits&=bits-1;}
            extent.Encapsulate(V(x,(LoadPath67.Y(b.key)+last)*.25f-7.875f,z));
        }
        var drop=new SpanLoss67{extent=extent,hit=lastFootingHit,origin=V(extent.center.x,extent.min.y,extent.center.z)};
        float size=extent.size.magnitude;
        bool near=(Focus-extent.ClosestPoint(Focus)).sqrMagnitude<240*240;
        // Limit rigid body count, not the extent of a structural check.
        // Every cell is still removed from the draw and contact streams.
        float stride=size>72?1.5f:size>37?.75f:size>15?.50f:.25f;
        float chunk=Max(3f,size/6);
        var samples=new HashSet<Vector3Int>();
        Facade previous=null;
        foreach(var b in bands){
            int x=LoadPath67.X(b.key),z=LoadPath67.Z(b.key),y0=LoadPath67.Y(b.key);
            var t=BearingTile(x>>6,y0>>6,z>>6);
            if(t==null)continue;
            bool coarse=t.type==1;
            if(coarse&&((x|z)&1)!=0)continue;
            if(previous!=t){OpenTile(t);previous=t;}
            int u=coarse?(x>>1)&63:x&63,w=coarse?(z>>1)&63:z&63;
            ulong rest=b.mask;
            while(rest!=0){
                int bit=LoadPath67.Low(rest);rest&=rest-1;
                if(coarse&&(bit&1)!=0)continue;
                int v=coarse?((y0+bit-128)>>1)&63:bit;
                int k=(u<<12)|(v<<6)|w;
                ushort code=t.grid[k];
                bool edge=t.edges.TryGetValue(k,out var fragment);
                if(edge){code=t.colours[k];t.edges.Remove(k);t.colours.Remove(k);}
                if(code==0)continue;
                RemoveCell(t,k,false);
                if(!t.pending){t.pending=true;dirtyTiles.Enqueue(t);}
                long volume=edge?fragment.count:coarse?1000:125;
                drilled+=volume;lostCells+=(int)volume;drop.removed++;
                if(!near||samples.Count>21000)continue;
                var center=t.origin+V(u+.5f,v+.5f,w+.5f)*t.scale;
                var local=center-drop.origin;
                var unit=Max(stride,t.scale);
                var sample=Vector3Int.FloorToInt(local/stride);
                if(!samples.Add(sample))continue;
                var section=Vector3Int.FloorToInt(local/chunk);
                if(!drop.parts.TryGetValue(section,out var pack))drop.parts.Add(section,pack=new List<Piece>());
                pack.Add(new Piece{p=local,s=Vector3.one*unit,c=Swatch(code),matter=buildingKind[code>>12],solid=true});
            }
        }
        if(drop.removed==0)return;
        failedBlocks+=drop.removed;
        if(drop.removed>=80&&size>=2.1f){
            failedSpans++;collapseCount+=Max(1,CeilToInt(extent.size.y/4));
            chartDirty=true;
        }
        if(drop.removed>=5)FlagNavigation(extent.center,.7f+Flat(extent.size).magnitude*.54f);
        if(near&&drop.parts.Count!=0)failures67.Enqueue(drop);
    }
    // Hand off to gravity only after stale static colliders have gone.
    void ReleaseSpans67(bool flush){
        int available=flush?int.MaxValue:6;
        while(failures67.Count!=0&&available-- > 0){
            var drop=failures67.Dequeue();
            var s=drop.extent.size;
            if(drop.removed<5){
                Burst(drop.extent.center,C(0xA8A397),6,2f,.035f,.097f);
                continue;
            }
            int levels=Max(1,CeilToInt(s.y/4));
            var h=new Shell(drop.origin,Max(s.x,2),Max(s.z,2),levels,0,0,"坍塌构件",0){damageOrigin=drop.hit};
            if(drop.removed>=80&&s.magnitude>=2.1f){
                BuildingDust(h,0,levels);
                At("collapse",drop.origin,.78f);
                Cloud(drop.origin,Clamp(s.magnitude*.17f,1.25f,5.5f),11);
                Jolt(drop.origin,Clamp(s.magnitude*.028f,.096f,.53f));
            }
            int packed=0;
            foreach(var pack in drop.parts.Values){
                if(falling.Count>=MaxFalling-4||packed>=88)break;
                int band=Max(0,FloorToInt(pack[0].p.y/3.68f));
                FallGroup(h,pack,band,false,drop);
                packed++;
            }
            drop.parts.Clear();
            Destroy(h.go);
        }
    }
    void TraceLoads67(bool flush){
        if(loadPath==null||!loadPath.Busy)return;
        float end=Time.realtimeSinceStartup+.0016f;
        do{loadPath.Step(320);}
        while(loadPath.Busy&&(flush||Time.realtimeSinceStartup<end));
    }
}
