using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{

    // Only expand a 16 m tile after a hit. Unbroken cells stay in 25 cm runs.
    // The lip of each small hole is a true 5x5x5 microvolume with its own collider.
    static readonly Matter[] buildingKind={Matter.Air,Matter.Leaves,Matter.Glass,Matter.Plaster,Matter.Timber,
        Matter.Masonry,Matter.Frame,Matter.Steel,Matter.Stone,Matter.Tile,Matter.Paving,Matter.Aggregate,
        Matter.Glass,Matter.Plaster,Matter.Steel,Matter.Glass};
    static readonly Vector3 smallCell=Vector3.one*.25f;
    static Vector3 CubeCenter(int index)=>V((index>>12)+.5f,((index>>6)&63)+.5f,(index&63)+.5f)*.25f;
    static Color Swatch(ushort code){
        int kind=code>>12;
        return new Color(((code>>8)&15)/15f,((code>>4)&15)/15f,(code&15)/15f,kind==2?.55f:kind==12?.12f:1);
    }
    int woundedTiles,districtEdits,lostCells,contactUpdates;
    // Bound the working set. Retain the immutable runs plus a single bit per edited
    // cell and any partial edges. A later impact reopens the exact damaged shape.
    readonly List<Facade> openGrid=new List<Facade>();
    int gridClock;
    void OpenTile(Facade t){
        t.openedAt=++gridClock;
        if(t.grid!=null)return;
        byte[] raw=t.runs;
        int n=0;
        for(int i=0;i<raw.Length;i+=6)n+=raw[i+3];
        if(openGrid.Count>=24){
            Facade old=null;
            foreach(var q in openGrid)
                if(!q.pending&&(old==null||q.openedAt<old.openedAt))old=q;
            if(old!=null){
                openGrid.Remove(old);
                t.grid=old.grid;old.grid=null;System.Array.Clear(t.grid,0,t.grid.Length);
                if(old.occupied.Length>=n)t.occupied=old.occupied;
                old.occupied=null;
            }
        }
        openGrid.Add(t);
        if(t.grid==null)t.grid=new ushort[64*64*64];
        if(t.occupied==null)t.occupied=new int[n];
        if(t.edges==null){
            t.edges=new Dictionary<int,MicroVolume>();t.colours=new Dictionary<int,ushort>();
        }
        int at=0,cells=0,alive=0;
        for(int i=0;i<raw.Length;i+=6){
            int k=(raw[i]<<12)+(raw[i+1]<<6)+raw[i+2];
            ushort code=(ushort)(raw[i+4]|raw[i+5]<<8);
            cells+=raw[i+3];
            for(int j=0;j<raw[i+3];j++,k++){
                t.occupied[at++]=k;
                if(t.removed==null||!t.removed[k]){t.grid[k]=code;if(code!=0)alive++;}
            }
        }
        t.total=cells;t.alive=alive;
    }
    bool InsideImportedMasonry(Vector3 p){
        var key=PlanTile(p);
        if(!field.TryGetValue(key,out var tile))return false;
        var v=Vector3Int.FloorToInt((p-tile.origin)*4);
        if((uint)v.x>=64|| (uint)v.y>=64|| (uint)v.z>=64)return false;
        int index=VoxelSupport67.Index(v.x,v.y,v.z);
        if(tile.removed!=null&&tile.removed[index])return false;
        ushort value=tile.grid!=null?tile.grid[index]:VoxelSupport67.ColdCell(tile.runs,index);
        // Ignore shader foliage, grates and glass: production collision
        // intentionally differs from those visual recipes.
        int material=value>>12;
        return material>=3&&material<=11||material==13||material==14;
    }
    bool UnembedImportedPawn(Unit u,Vector3 previous){
        if(u.ride!=null||u.cable!=null||u.swimming||u.glide)return false;
        var at=u.Pos;
        bool Embedded(Vector3 p){
            float y=u.cc.height<1.06f?.33f:u.cc.height<1.5f?.46f:.60f;
            return InsideImportedMasonry(p+Up(y))&&InsideImportedMasonry(p+Up(y+.31f));
        }
        if(!Embedded(at))return false;
        if(!Embedded(previous)){Teleport(u,previous);u.v=default;return true;}
        for(int i=0;i<30;i++){
            var candidate=at+Y(i*137.50776f)*XZ(.43f+.31f*Sqrt(i),0);
            if(Embedded(candidate)||!TraceGround(candidate,out var floor,.56f,.69f)||floor.normal.y<.64f)continue;
            candidate=floor.point+Up(.061f);
            if(Embedded(candidate)||Physics.CheckCapsule(candidate+Up(.41f),candidate+Up(u.cc.height-.36f),.31f,
                Scenery|AllRigs,QueryTriggerInteraction.Ignore))continue;
            Teleport(u,candidate);u.v=default;return true;
        }
        return false;
    }
    static int KeepCells(Facade t)=>t.keepDesign>=0?t.keepDesign:Max(32,t.total*3/10);
    void RemoveCell(Facade t,int cell,bool notify=true){
        if(notify)InvalidateBearing(t,cell);
        if(t.removed==null){t.removed=new BitArray(64*64*64);woundedTiles++;}
        // A partially chipped cell can be hit repeatedly. It left the coarse
        // grid on the first chip; keep the count stable across cache eviction.
        if(t.removed[cell])return;
        t.removed[cell]=true;t.grid[cell]=0;if(t.alive>0)t.alive--;
    }
    void Scar(Vector3 point,float radius,float force,ref HitStats hit){
        Vector3 p=point+V(320,8,256);
        float extent=radius+.08f;
        Vector3Int lo=Vector3Int.FloorToInt((p-Vector3.one*extent)/16);
        Vector3Int hi=Vector3Int.FloorToInt((p+Vector3.one*extent)/16);
        int pieces=0;float best=1e5f;
        lastFootingHit=point;
        supportSeeds.Clear();
        int firstCells=hit.cells;
        for(int x=lo.x;x<=hi.x;x++)for(int y=lo.y;y<=hi.y;y++)for(int z=lo.z;z<=hi.z;z++){
            if(!field.TryGetValue(new Vector3Int(x,y,z),out var t))continue;
            Vector3 local=point-t.origin;
            var a=Vector3Int.Max(Vector3Int.zero,Vector3Int.FloorToInt((local-Vector3.one*extent)*4));
            var b=Vector3Int.Min(Vector3Int.one*63,Vector3Int.FloorToInt((local+Vector3.one*extent)*4));
            int removed=0;
            bool structural=radius>1.17f&&force>2.42f;
            if(t.hardnessScale==0)continue;
            OpenTile(t);
            for(int i=a.x;i<=b.x;i++)for(int j=a.y;j<=b.y;j++)for(int k=a.z;k<=b.z;k++){
                int cell=(i<<12)+(j<<6)+k;ushort code=t.grid[cell];
                if(code==0&&(t.colours.Count==0||!t.colours.TryGetValue(cell,out code)))continue;
                int finish=code>>12;
                Matter material=buildingKind[finish];
                float size=radius*Clamp01(1-t.hardnessScale*Solids.Hardness[(int)material]/(force+.001f));
                if(size<.028f)continue;
                Vector3 c=CubeCenter(cell);
                float d=(c-local).sqrMagnitude;
                var world=t.origin+c;
                if(d>(size+.214f)*(size+.214f))continue;
                var role=NativeRole(world,finish,t.keepDesign>=0);
                if(!CanCutCell(finish,world,role))continue;
                if((role==BuildingGeometry67.Role.GroundPanel||role==BuildingGeometry67.Role.UpperPanel)&&
                    (radius<.66f||force<2.28f*t.hardnessScale))continue;
                bool assigned=role!=BuildingGeometry67.Role.Stock;
                // The per-tile reserve used to leave a floating fraction of
                // the last storey. Only small cuts retain that reserve.
                if(!structural&&!assigned&&t.alive<=KeepCells(t))continue;
                int count;
                bool chipped=t.edges.TryGetValue(cell,out var fragment);
                if((chipped||!assigned&&size<.85f&&t.edges.Count<112)&&(size<.214f||d>Pow(size-.214f,2))){
                    if(!chipped)fragment=new MicroVolume(c,smallCell);
                    count=fragment.Excise(local,size);
                    if(count==0)continue;
                    if(fragment.count>0){
                        t.edges[cell]=fragment;t.colours[cell]=code;
                    }else if(chipped){t.edges.Remove(cell);t.colours.Remove(cell);}
                }else {
                    if(d>size*size)continue;
                    count=chipped?fragment.count:125;
                    if(chipped){t.edges.Remove(cell);t.colours.Remove(cell);}
                }
                RemoveCell(t,cell);removed+=count;
                // Small repeated cuts can sever a prop just as a single
                // bigger impact can. Only a whole-cell removal or a large
                // partial cut is added to the bounded support pass.
                if(structural||!t.edges.ContainsKey(cell))
                    supportSeeds.Add(SupportAddress(t,cell));
                if(d<best){best=d;hit.material=material;hit.integrity=1-Clamp01(count/125f);}
                if(pieces++<10)ChipsFrom(t.origin+c,point,Swatch(code),radius,count,material);
            }
            if(removed==0)continue;
            hit.cells+=removed;hit.buildingCount++;
            lostCells+=removed;districtEdits++;
            if(!t.pending){t.pending=true;dirtyTiles.Enqueue(t);}
        }
        int loose=DetachUnsupported(point,radius<=1.17f||force<=2.42f);
        hit.cells+=loose;lostCells+=loose;
        // The chart draws the pre-baked district base plus live shells and bridges.
        // Editing a facade alone cannot change any of those layers.
        if(firstCells<hit.cells)FlagNavigation(point,radius);
    }
    static readonly Batch splinters=new Batch();
    byte[] facesWork=new byte[32768*8];
    uint[] packedFaces=System.Array.Empty<uint>();
    static void PushFace(byte[] data,int j,int x,int y,int z,int d,ushort value){
        data[j]=(byte)x;data[j+1]=(byte)y;data[j+2]=(byte)z;data[j+3]=(byte)d;
        data[j+4]=data[j+5]=1;data[j+6]=(byte)value;data[j+7]=(byte)(value>>8);
    }
    void Refresh(Facade t){
        t.pending=false;contactUpdates++;
        int w=0;var g=t.grid;
        // A smaller tile can inherit a larger backing array after eviction.
        for(int i=0;i<t.total;i++){
            int k=t.occupied[i];ushort code=g[k];if(code==0)continue;
            int x=k>>12,y=(k>>6)&63,z=k&63;
            if(w+48>facesWork.Length)System.Array.Resize(ref facesWork,facesWork.Length*2);
            if(x==0||g[k-4096]==0){PushFace(facesWork,w,x,y,z,0,code);w+=8;}
            if(x==63||g[k+4096]==0){PushFace(facesWork,w,x+1,y,z,1,code);w+=8;}
            if(y==0||g[k-64]==0){PushFace(facesWork,w,x,y,z,2,code);w+=8;}
            if(y==63||g[k+64]==0){PushFace(facesWork,w,x,y+1,z,3,code);w+=8;}
            if(z==0||g[k-1]==0){PushFace(facesWork,w,x,y,z,4,code);w+=8;}
            if(z==63||g[k+1]==0){PushFace(facesWork,w,x,y,z+1,5,code);w+=8;}
        }
        t.full=w/8;t.first=0;t.mid=t.far=0;
        if(t.collider)t.collider.sharedMesh=null;
        if(w>0){
            int n=w/4;
            if(t.replacement==null||t.replacement.count<n){
                t.replacement?.Release();
                t.replacement=new ComputeBuffer(n+n/8+100,4,ComputeBufferType.Structured);
            }
            if(packedFaces.Length<n)packedFaces=new uint[NextPowerOfTwo(n)];
            System.Buffer.BlockCopy(facesWork,0,packedFaces,0,w);
            t.replacement.SetData(packedFaces,0,0,n);
            t.solid=ContactMesh(facesWork,t.full,t.scale,t.solid);
            if(!t.collider)t.collider=MeshSolid(t.renderer.gameObject,t.solid);
            else t.collider.sharedMesh=t.solid;
        }
        t.lod=-6;DrawLevel(t,0);
        if(t.edges.Count>0){
            splinters.Reset();
            foreach(var entry in t.edges)entry.Value.Merge(splinters,null,Swatch(t.colours[entry.Key]),default);
            if(!t.seams){
                t.seams=splinters.Place("切面 · 5 cm",default,true,t.filter.transform);
                MeshSolid(t.seams,t.seams.GetComponent<MeshFilter>().sharedMesh);
            }else{
                var c=t.seams.GetComponent<MeshCollider>();
                var m=t.seams.GetComponent<MeshFilter>().sharedMesh;
                c.sharedMesh=null;splinters.Bake(m);c.sharedMesh=m;t.seams.SetActive(true);
            }
        }else if(t.seams)t.seams.SetActive(false);
    }
    void CommitSectors(bool flush=false){
        TraceLoads67(flush);
        float until=Time.realtimeSinceStartup+.0031f;
        while(dirtyTiles.Count>0){
            Refresh(dirtyTiles.Dequeue());
            if(!flush&&Time.realtimeSinceStartup>until)break;
        }
        if(dirtyTiles.Count==0)ReleaseSpans67(flush);
    }
}
