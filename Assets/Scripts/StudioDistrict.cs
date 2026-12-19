using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    static readonly Vector3 cityCorner=V(-320,-8,-256);
    static readonly Vector3Int[] tileAxes={Vector3Int.right,Vector3Int.up,new Vector3Int(0,0,1)};
    readonly Dictionary<Vector3Int,Facade> highBlocks=new Dictionary<Vector3Int,Facade>();
    readonly Dictionary<Facade,byte[]> originalRuns=new Dictionary<Facade,byte[]>();
    readonly List<byte> runBuffer=new List<byte>(16384);
    static Vector3Int PlanTile(Vector3 p)=>Vector3Int.FloorToInt((p-cityCorner)/16);
    static Vector3Int TowerTile(Vector3Int p)=>new Vector3Int(p.x>>1,(p.y-2)>>1,p.z>>1);
    static int CityCell(Vector3Int c)=>(c.x<<12)+(c.y<<6)+c.z;
    static void MarkPaintTiles(PartEdit e,HashSet<Vector3Int> results){
        var b=e.Box;var lo=PlanTile(b.min+Vector3.one*.001f);var hi=PlanTile(b.max-Vector3.one*.001f);
        for(int x=Max(0,lo.x);x<=Min(39,hi.x);x++)
        for(int z=Max(0,lo.z);z<=Min(31,hi.z);z++)
        for(int y=Max(0,lo.y);y<=hi.y;y++)results.Add(new Vector3Int(x,y,z));
    }
    // Retain a run stream for the edited volume. It can leave the hot grid cache just
    // like an original block and still restore every addition and cut when reopened.
    byte[] PackCells(ushort[] grid){
        runBuffer.Clear();
        for(int i=0;i<grid.Length;){
            ushort value=grid[i];
            if(value==0){i++;continue;}
            int j=i+1;
            while((j&63)!=0&&grid[j]==value)j++;
            runBuffer.Add((byte)(i>>12));runBuffer.Add((byte)((i>>6)&63));runBuffer.Add((byte)(i&63));
            runBuffer.Add((byte)(j-i));runBuffer.Add((byte)(value&255));runBuffer.Add((byte)(value>>8));i=j;
        }
        return runBuffer.ToArray();
    }
    Facade MakePlanTile(Vector3Int k,byte[] source){
        var p=cityCorner+(Vector3)k*16;
        var view=Node("自建地块",p,district);
        var t=new Facade{origin=p,scale=.25f,center=p+Vector3.one*8,type=0,runs=source,
            renderer=RenderMesh(view,null,true,sectorMat),filter=view.GetComponent<MeshFilter>()};
        t.renderer.enabled=false;field.Add(k,t);facades.Add(t);
        return t;
    }
    // The distant storeys have no volume stream. Decode their closed, axis-aligned
    // faces once on first edit. Pairs of X faces give spans, then recover every
    // visible surface colour. Only the touched tower is promoted to the 25 cm grid.
    ushort[] UnpackTower(Facade t){
        var data=new int[t.full*2];
        facePools[t.pool].GetData(data,0,t.first,data.Length);
        var packed=new byte[data.Length*4];
        System.Buffer.BlockCopy(data,0,packed,0,packed.Length);
        var g=new ushort[64*64*64];
        for(int i=0;i<packed.Length;i+=8){
            int face=packed[i+3]&7,axis=face/2;
            var start=new Vector3Int(packed[i],packed[i+1],packed[i+2]);
            if((face&1)==1)start-=tileAxes[axis];
            ushort c=(ushort)(packed[i+6]|packed[i+7]<<8);
            for(int a=0;a<packed[i+4];a++)
            for(int b=0;b<packed[i+5];b++){
                var loc=start+tileAxes[(axis+1)%3]*a+tileAxes[(axis+2)%3]*b;
                int index=CityCell(loc);
                g[index]=c;
            }
        }
        // Each run begins at a negative face and ends at the cell just before a
        // positive face, even for hollow walls with several gaps in the same row.
        var intervals=new sbyte[g.Length];
        for(int i=0;i<packed.Length;i+=8){
            int face=packed[i+3]&7;
            if(face>1||packed[i]>=64)continue;
            for(int a=0;a<packed[i+4];a++)
            for(int b=0;b<packed[i+5];b++){
                int id=(packed[i]<<12)+((packed[i+1]+a)<<6)+packed[i+2]+b;
                intervals[id]=(sbyte)(face==0?1:-1);
            }
        }
        for(int row=0;row<4096;row++){
            ushort fill=0;
            for(int k=row;k<g.Length;k+=4096){
                if(intervals[k]!=0)fill=intervals[k]>0?g[k]:(ushort)0;
                if(g[k]==0)g[k]=fill;
            }
        }
        return g;
    }
    void PromoteTower(Vector3Int key,Facade parent,HashSet<Vector3Int> chunks){
        ushort[] source;
        if(parent.runs!=null){OpenTile(parent);source=parent.grid;}
        else source=UnpackTower(parent);
        var sub=new ushort[64*64*64];
        parent.renderer.gameObject.SetActive(false);
        for(int piece=0;piece<8;piece++){
            int x=(piece>>2)*32,y=((piece>>1)&1)*32,z=(piece&1)*32;
            bool any=false;
            for(int a=0,j=0;a<64;a++)for(int b=0;b<64;b++)for(int d=0;d<64;d++,j++){
                int src=((x+a/2)<<12)+((y+b/2)<<6)+z+d/2;
                sub[j]=source[src];any|=sub[j]!=0;
            }
            if(!any)continue;
            var id=key*2+new Vector3Int(x/32,y/32+2,z/32);
            if(!field.ContainsKey(id))MakePlanTile(id,PackCells(sub));
            chunks.Add(id);
        }
    }
    void ResetTile(Facade t,byte[] stream){
        t.runs=stream;
        if(t.grid!=null){openGrid.Remove(t);System.Array.Clear(t.grid,0,t.grid.Length);t.grid=null;t.occupied=null;}
        OpenTile(t);
    }
    static void EditCityTile(Facade t,PartEdit e){
        var b=e.Box;
        Vector3Int a=Vector3Int.Max(Vector3Int.zero,Vector3Int.RoundToInt((b.min-t.origin)*4));
        Vector3Int z=Vector3Int.Min(Vector3Int.one*64,Vector3Int.RoundToInt((b.max-t.origin)*4));
        ushort ink=PanelCode(e.material);
        for(int u=a.x;u<z.x;u++)for(int v=a.y;v<z.y;v++)for(int w=a.z;w<z.z;w++){
            int index=(u<<12)+(v<<6)+w;
            if(e.action!=BuildMode.Add&&t.grid[index]==0)continue;
            t.grid[index]=e.action==BuildMode.Remove?(ushort)0:ink;
        }
    }
    void ApplyCityPlan(HashSet<Vector3Int> chunks){
        loadPath=null; // authoring can add support as well as remove it
        foreach(var id in new List<Vector3Int>(chunks))if(id.y>=2){
            var key=TowerTile(id);
            if(highBlocks.TryGetValue(key,out var high)&&high.renderer.gameObject.activeSelf)
                PromoteTower(key,high,chunks);
        }
        foreach(var id in chunks){
            if(!field.TryGetValue(id,out var t)){
                if(!plan.Exists(e=>e.map==arena&&e.lot==DistrictBrush&&e.action==BuildMode.Add&&
                   new Bounds(cityCorner+(Vector3)id*16+Vector3.one*8,Vector3.one*15.999f).Intersects(e.Box)))continue;
                t=MakePlanTile(id,System.Array.Empty<byte>());
            }
            if(!originalRuns.TryGetValue(t,out var stock))originalRuns[t]=stock=t.runs;
            ResetTile(t,stock);
            int baseCount=t.total;
            var bounds=new Bounds(t.center,Vector3.one*15.999f);
            bool touched=false;
            foreach(var e in plan)if(e.map==arena&&e.lot==DistrictBrush&&bounds.Intersects(e.Box)){
                EditCityTile(t,e);touched=true;
            }
            if(touched)ResetTile(t,PackCells(t.grid));
            t.keepDesign=touched?Min(baseCount,t.total)*3/10:-1;
            Refresh(t);
        }
    }
}
