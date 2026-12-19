using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;
using System.IO;
using UnityEngine.Rendering;

public partial class Frontline
{

    const float limitX=304,limitZ=238;
    const int metal=0x465964,dark=0x25363D,ivory=0xE7E1CA,amber=0xF5A530,oxide=0xCC5329,asphalt=0x525D5D;
    const int TerrainSize=1089,Center=544;
    static Frontline region;
    short[] elevations,undisturbed;
    byte[] routes,onChart,albedo;
    float[][] positions,berths,crossings,foliage;
    readonly List<Transform> buoys=new List<Transform>();
    static int Corner(int x,int z)=>Clamp(x+Center,0,1088)+TerrainSize*Clamp(z+Center,0,1088);
    static float Soil(float x,float z){
        if(arena==0&&(Abs(x)>543||Abs(z)>543))return WaterY-22;
        int a=FloorToInt(x),b=FloorToInt(z);
        int k=Clamp(a+Center,0,1087)+TerrainSize*Clamp(b+Center,0,1087);
        var h=region.elevations;
        return .01f*Lerp(Lerp(h[k],h[k+1],x-a),Lerp(h[k+TerrainSize],h[k+TerrainSize+1],x-a),z-b);
    }
    static bool OnDeck(float x,float z,out float top){
        top=0;
        if(arena==0&&(x< -445||z>385)){
            int deck=AtSea(x,z);
            if(deck>=0){top=region.fleetDecks[deck].origin.y;return true;}
        }
        if(arena!=0||x< -155||x>126||(Abs(z-215)>4&&Abs(z-156.15f)>5&&Abs(z+48)>4.1f&&Abs(z-32)>4))return false;
        foreach(var h in region.bridges){
            if(!h.ruin&&h.floors>0&&Abs(x-h.origin.x)<=h.width*.5f+.045f&&Abs(z-h.origin.z)<h.depth*.5f){
                top=h.origin.y+.14f;return true;
            }
        }
        return false;
    }
    static float Height(float x,float z)=>OnDeck(x,z,out var h)?h:Soil(x,z);
    static float Height(Vector3 p)=>Height(p.x,p.z);
    static Vector3 AtGround(float x,float z,float lift=0)=>V(x,Height(x,z)+lift,z);
    static Vector3 Mark(float[] point,float h=0)=>AtGround(point[0],point[1],h);
    static Vector3 HQ(int t)=>NavalHome(t)?InitialHQ(t):RoadBase(t);
    static Vector3 InitialHQ(int t)=>Naval?region.fleetDecks[t].At(-1,48,.075f):ShoreHQ(t);
    static Vector3 SiteAt(int k){var f=region.layout.points[k];return AtGround(f.x,f.z);}
    static bool Land(Vector3 p)=>arena==1||Height(p)>WaterY-.27f;
    static bool Wet(Vector3 p)=>!Land(p);
    static bool Sailable(Vector3 p)=>arena==0&&AtSea(p.x,p.z)<0&&Soil(p.x,p.z)<WaterY-.254f&&(!OnDeck(p.x,p.z,out var h)||h-WaterY>3.1f);
    static bool RoadAt(float x,float z)=>region.routes[Corner(RoundToInt(x),RoundToInt(z))]!=0;
    sealed class Square {
        public int x,z,spacing,count;
        public Mesh mesh;
        public MeshCollider floor;
        public Vector3[] verts;
        public Color32[] color;
    }
    readonly List<Square> groundTiles=new List<Square>();
    Material groundPaint;
    Texture2D wearAtlas;
    int craters;
    // Every terrain tile uses one of two fixed index patterns. Unity copies the
    // indices into each mesh, so only two managed arrays are needed per scene.
    int[] nearTerrainIndices,outerTerrainIndices;
    static int[] GroundIndices(int count){
        int row=count+1;
        var tri=new int[count*count*6];
        int i=0;
        for(int j=0;j<count;j++)for(int k=0;k<count;k++){
            int p=j*row+k;
            tri[i++]=p;tri[i++]=p+row;tri[i++]=p+1;
            tri[i++]=p+1;tri[i++]=p+row;tri[i++]=p+row+1;
        }
        return tri;
    }
    void Surface(Square g,bool create){
        int a=g.x,b=g.z,d=g.spacing,row=g.count+1;
        var mesh=g.mesh;
        for(int v=0;v<row;v++)for(int u=0;u<row;u++){
            int x=a+u*d,z=b+v*d;
            int k=Corner(x,z),j=v*row+u;
            float y=RenderGroundRim(x,z,.01f*elevations[k]);
            g.verts[j]=V(x,y,z);
            int i=k*3;
            int wear=Max(0,undisturbed[k]-elevations[k]);
            byte alpha=(byte)Max(0,255-wear*7);
            float light=Clamp(1-(undisturbed[k]-elevations[k])*.0095f,.44f,1);
            g.color[j]=new Color32((byte)(light*albedo[i]),(byte)(light*albedo[i+1]),(byte)(light*albedo[i+2]),alpha);
        }
        mesh.vertices=g.verts;mesh.colors32=g.color;
        if(create){
            var tri=g.spacing==1?(nearTerrainIndices??=GroundIndices(g.count)):(outerTerrainIndices??=GroundIndices(g.count));
            mesh.SetIndices(tri,MeshTopology.Triangles,0,false);
        }
        mesh.RecalculateNormals();mesh.RecalculateBounds();
        if(g.floor){g.floor.sharedMesh=null;g.floor.sharedMesh=mesh;}
    }
    void SetGround(){
        // New original terrain materials are defined in world units in the
        // shader. The atlas is a lane/wear mask only, not a colour texture.
        groundPaint=new Material(Mat("Shore"));
        groundPaint.SetTexture("_Sectors",wearAtlas);
        groundPaint.SetFloat("_Island",arena==0?1:0);
    }
    static bool GroundRim(int x,int z)=>(Abs(x)==320&&Abs(z)<=256)||(Abs(z)==256&&Abs(x)<=320);
    void JoinGroundRim(short[] samples){
        // The detailed tiles meet a four-metre grid at the outside shoreline.
        // A shared position on the coarse edge prevents visible water slivers
        // and a capsule passing between two differently triangulated colliders.
        void Join(int x,int z,int dx,int dz){
            float lo=samples[Corner(x,z)],hi=samples[Corner(x+4*dx,z+4*dz)];
            for(int i=1;i<4;i++)samples[Corner(x+i*dx,z+i*dz)]=(short)RoundToInt(Lerp(lo,hi,i*.25f));
        }
        for(int z=-256;z<256;z+=4){Join(-320,z,0,1);Join(320,z,0,1);}
        for(int x=-320;x<320;x+=4){Join(x,-256,1,0);Join(x,256,1,0);}
    }
    float RenderGroundRim(int x,int z,float identity){
        // Use exact interpolation in the mesh; centimetre-quantized lookup
        // above is only for gameplay ground queries.
        if(Abs(x)==320&&Abs(z)<256){
            int a=z&~3;
            return GroundSpikeFix67.RimHeight(elevations[Corner(x,a)],elevations[Corner(x,a+4)],z-a);
        }
        if(Abs(z)==256&&Abs(x)<320){
            int a=x&~3;
            return GroundSpikeFix67.RimHeight(elevations[Corner(a,z)],elevations[Corner(a+4,z)],x-a);
        }
        return identity;
    }
    void TerrainMesh(){
        const int edge=32;
        var parent=Node("实测地貌").transform;
        for(int z=-544;z<544;z+=edge)for(int x=-544;x<544;x+=edge){
            bool inner=x>=-320&&x<320&&z>=-256&&z<256;
            int stride=inner?1:4,count=edge/stride,size=(count+1)*(count+1);
            var g=new Square{x=x,z=z,spacing=stride,count=count,verts=new Vector3[size],color=new Color32[size],mesh=new Mesh{name="地表"}};
            Surface(g,true);
            var go=Node("地表",default,parent,15);
            RenderMesh(go,g.mesh,false,groundPaint);
            g.floor=MeshSolid(go,g.mesh);
            if(inner)groundTiles.Add(g);else g.mesh.UploadMeshData(true);
        }
    }
    void Scour(Vector3 p,float radius,float force,ref HitStats hit){
        if(force<=2.32f||radius<.96f||Abs(p.y-Soil(p.x,p.z))>radius*.73f||BridgeFoot(p.x,p.z))return;
        float r=Min(6.6f,radius)*.84f;
        bool paving=RoadAt(p.x,p.z);
        int loss=0;
        for(int x=FloorToInt(p.x-r);x<=p.x+r;x++)for(int z=FloorToInt(p.z-r);z<=p.z+r;z++){
            float u=(x-p.x)/r,v=(z-p.z)/r;
            float f=1-u*u-v*v;
            if(f<=0||GroundRim(x,z)||BridgeFoot(x,z)||Foundation(XZ(x,z),.89f))continue;
            int k=Corner(x,z);
            float raw=undisturbed[k];
            float depth=(paving?.31f:.53f)*Clamp01((force-2.32f)*.38f)*f*Min(1,r*.48f);
            int next=Max(RoundToInt(raw)-(paving?46:68),elevations[k]-RoundToInt(100*depth));
            if(next>=elevations[k])continue;
            FootingChanged67(x,z,elevations[k]);
            loss+=elevations[k]-next;elevations[k]=(short)next;
        }
        if(loss==0)return;
        ClearShore(p,r);
        foreach(var g in groundTiles)
            if(Abs(g.x+16-p.x)<=16+r&&Abs(g.z+16-p.z)<=16+r)Surface(g,false);
        craters++;hit.material=paving?Matter.Paving:Matter.Aggregate;
        hit.cells+=loss*80;hit.integrity=.61f;
        Burst(AtGround(p.x,p.z),C(paving?0x535959:0xAD9474),28,r*2,.031f,.143f);
        FlagNavigation(p,r);
    }

    sealed class Facade {
        public Vector3 origin,center;
        public int type,first,full,mid,far,lod=-5,pool;
        public float scale,hardnessScale=1;
        public byte[] runs;
        public MeshRenderer renderer;
        public MeshFilter filter;
        public MeshCollider collider;
        public Mesh solid;
        public int meshID;
        public ComputeBuffer replacement;
        public ushort[] grid;
        public int[] occupied;
        public bool pending;
        public GameObject seams;
        public Dictionary<int,MicroVolume> edges;
        public Dictionary<int,ushort> colours;
        public BitArray removed;
        public int openedAt,total,alive,keepDesign=-1;
    }
    readonly List<Facade> facades=new List<Facade>();
    readonly Dictionary<Vector3Int,Facade> field=new Dictionary<Vector3Int,Facade>();
    readonly Dictionary<int,Mesh> shells=new Dictionary<int,Mesh>();
    readonly Queue<Facade> dirtyTiles=new Queue<Facade>();
    MaterialPropertyBlock sectorProps;
    Transform district;
    Material sectorMat;
    readonly List<ComputeBuffer> facePools=new List<ComputeBuffer>();
    void PushFaces(uint[] packed,int count){
        if(count==0)return;
        var buffer=new ComputeBuffer(count,4,ComputeBufferType.Structured);
        facePools.Add(buffer);
        buffer.SetData(packed,0,0,count);
    }
    int loadedFaces,loadedContacts;
    Mesh Blank(int count){
        int n=(count+127)&~127;
        if(!shells.TryGetValue(n,out var mesh)){
            mesh=new Mesh{name="面片 × "+n,indexFormat=n>=16384?IndexFormat.UInt32:IndexFormat.UInt16};
            // Sector.shader uses SV_VertexID. Preserve zeroed positions for
            // replacement shaders, without allocating fresh arrays per size.
            EnsureQuadScratch(n);
            System.Array.Clear(quadVertices,0,4*n);
            mesh.SetVertices(quadVertices,0,4*n);
            mesh.SetIndices(quadIndices,0,n*6,MeshTopology.Triangles,0,false);
            mesh.bounds=new Bounds(Vector3.one*8,Vector3.one*16);
            mesh.UploadMeshData(true);shells[n]=mesh;
        }
        return mesh;
    }
    void DrawLevel(Facade t,int level){
        if(t.lod==level)return;
        t.lod=level;
        int n=level<0?0:level==0?t.full:level==1?t.mid:t.far;
        if(n==0){t.renderer.enabled=false;return;}
        int first=t.first+(level==0?0:level==1?t.full:t.full+t.mid)*2;
        t.renderer.enabled=true;
        t.filter.sharedMesh=Blank(n);
        t.renderer.localBounds=new Bounds(Vector3.one*(t.scale*32),Vector3.one*(t.scale*64+.28f));
        sectorProps.Clear();
        sectorProps.SetInt("_First",first);sectorProps.SetInt("_Count",n);
        sectorProps.SetFloat("_CellSize",t.scale);
        sectorProps.SetFloat("_Scenic",t.type==2?1:0);
        sectorProps.SetBuffer("_Faces",t.replacement??facePools[t.pool]);
        t.renderer.SetPropertyBlock(sectorProps);
    }
    Vector3 lastEye=Vector3.one*3400;
    float nextView;
    int lastGrade=-1;
    void ShowWorld(Vector3 eye){
        RefreshShore(eye);
        if((lastEye-eye).sqrMagnitude<9&&lastGrade==detail&&Time.unscaledTime<nextView)return;
        nextView=Time.unscaledTime+.26f;lastEye=eye;lastGrade=detail;
        float high=detail==0?56:detail==1?79:105;
        float medium=detail==0?114:detail==1?171:231;
        float distance=detail==0?336:detail==1?478:621;
        if(vr){
            float easing=1-.15f*vrPressure;
            high*=.58f*easing;medium*=.61f*easing;
            distance*=Seat!=null&&Seat.Air?.91f:Max(.55f,.69f*easing);
        }
        foreach(var t in facades){
            float d=(eye-t.center).sqrMagnitude;
            float far=t.type==2?distance+128:t.type==1?distance+46:distance;
            int level=d>far*far?-1:t.mid==0||d<high*high?0:t.far==0||d<medium*medium?1:2;
            DrawLevel(t,level);
        }
    }
    void FreeSector(){
        foreach(var t in shoreDetail)if(t!=null&&t.mesh)Destroy(t.mesh);
        foreach(var t in facades)t.replacement?.Release();
        foreach(var mesh in shells.Values)if(mesh)Destroy(mesh);
        shells.Clear();
        foreach(var buffer in facePools)buffer.Release();
        facePools.Clear();
        if(groundPaint)Destroy(groundPaint);
        if(wearAtlas)Destroy(wearAtlas);
        if(region==this)region=null;
    }
    static readonly Vector3[] basis={Vector3.right,Vector3.up,Vector3.forward};
    // Expand only the colour-independent rectangles needed by PhysX.
    // Upload only the occupied prefix. Unity owns the copies used by BakeMesh;
    // these buffers never leave the main thread or get referenced by the jobs.
    Vector3[] quadVertices=System.Array.Empty<Vector3>();
    int[] quadIndices=System.Array.Empty<int>();
    void EnsureQuadScratch(int n){
        if(quadVertices.Length<n*4){
            int capacity=NextPowerOfTwo(n);
            quadVertices=new Vector3[capacity*4];
            quadIndices=new int[capacity*6];
            for(int q=0,i=0;q<capacity;q++){
                int k=q*4;
                quadIndices[i++]=k;quadIndices[i++]=k+1;quadIndices[i++]=k+2;
                quadIndices[i++]=k+2;quadIndices[i++]=k+3;quadIndices[i++]=k;
            }
        }
    }
    Mesh ContactMesh(byte[] raw,int n,float scale,Mesh mesh=null){
        if(!mesh)mesh=new Mesh{name="接触面"};
        else mesh.Clear();
        var format=n>=16384?IndexFormat.UInt32:IndexFormat.UInt16;
        if(mesh.indexFormat!=format)mesh.indexFormat=format;
        EnsureQuadScratch(n);
        var verts=quadVertices;
        for(int q=0;q<n;q++){
            int j=q*8;
            Vector3 p=V(raw[j],raw[j+1],raw[j+2])*scale;
            int dir=raw[j+3],a=dir/2;
            if(a>=basis.Length)throw new InvalidDataException("Sector contact direction");
            Vector3 u=basis[(a+1)%3]*(raw[j+4]*scale);
            Vector3 v=basis[(a+2)%3]*(raw[j+5]*scale);
            int k=4*q;
            verts[k]=p;verts[k+2]=p+u+v;
            if((dir&1)==1){verts[k+1]=p+u;verts[k+3]=p+v;}
            else {verts[k+1]=p+v;verts[k+3]=p+u;}
        }
        mesh.SetVertices(verts,0,n*4);
        mesh.SetIndices(quadIndices,0,n*6,MeshTopology.Triangles,0,true);
        return mesh;
    }
    IEnumerator LoadSector(){
        region=this;
        string sectorName=arena==0?"Wake.v67":"Strip.v67";
        using(var loader=ReadSector(sectorName)){
            while(true){
                bool more;
                try{more=loader.MoveNext();}
                catch(System.Exception e) when(e is IOException||e is InvalidDataException){
                    Debug.LogError("S67_MAP_READ "+sectorName+" "+e.Message);
                    sectorProblem=e.Message=="Git LFS"?
                        sectorName+" 是 Git LFS 指针，请在工程目录执行 git lfs pull":
                        sectorName+" 读取失败，请检查地图版本和文件完整性";
                    break;
                }
                if(!more)break;
                yield return loader.Current;
            }
        }
        if(sectorProblem!=null&&exam){
            Debug.LogError("FAIL S67_MAP "+sectorName);
            Application.Quit(2);
        }
    }
    IEnumerator<object> ReadSector(string sectorName){
        var input=OpenSector(sectorName);
        if(input==null)yield break;
        var fs=RestoreObjectiveTiles67(input);
        sectorProps=new MaterialPropertyBlock();sectorMat=Mat("Sector");
        district=Node(Location+" · 06").transform;
        using(var rd=new SectorReader67(fs,vr,PushFaces)){
            rd.Header(arena,TerrainSize);
            const int count=TerrainSize*TerrainSize;
            elevations=new short[count];
            rd.Heights(elevations);
            var terrainOverride=Applied&&arena==1?profile.strip:System.Array.Empty<int>();
            System.Func<int,bool> customized=null;
            if(terrainOverride.Length!=0){
                var keep=new HashSet<int>();
                for(int i=0;i<terrainOverride.Length;i+=2)keep.Add(terrainOverride[i]);
                customized=keep.Contains;
            }
            var spikeFix=GroundSpikeFix67.Apply(arena,elevations,TerrainSize,customized);
            if(exam)Debug.Log($"S67_TERRAIN_SPIKES {Location} patches={spikeFix.patches} vertices={spikeFix.vertices}");
            undisturbed=(short[])elevations.Clone();
            ReadStudioGround();
            albedo=rd.Block(count*3);routes=rd.Block(count);onChart=rd.Block(CW*CH);
            positions=rd.Group(2);berths=rd.Group(2);rd.Group(3); // retired outpost slots
            crossings=rd.Group(6);foliage=rd.Group(6);objectives=rd.Group(6);garages=rd.Group(4);
            protectedPads=objectives;
            ReadPassages67();ReadPlacements();
            if(StripVenues)SetLobbyGround();
            PlanSitePalaces();SetSitePalaceGrounds();
            JoinGroundRim(elevations);JoinGroundRim(undisturbed);
            ProtectDistricts();PlaceServicesRoadside();SurveyWakeRooms();
            wearAtlas=new Texture2D(2,2,TextureFormat.RGBA32,true,true){wrapMode=TextureWrapMode.Clamp,anisoLevel=4,filterMode=FilterMode.Trilinear};
            if(!wearAtlas.LoadImage(rd.Atlas(),true))throw new InvalidDataException("Sector atlas");
            SetGround();
            progress=.131f;yield return null;
            TerrainMesh();progress=.161f;yield return null;
            var options=MeshColliderCookingOptions.UseFastMidphase;
            var contacts=new List<Facade>();
            var remodeled=new List<Facade>();
            if(StripVenues)PlanFronts67();
            while(rd.ReadTile(out var tile)){
                int type=tile.type;
                var t=new Facade{type=type,origin=V(tile.x,tile.y,tile.z),scale=tile.scale,
                                 full=tile.full,mid=tile.mid,far=tile.far,first=tile.first,pool=facePools.Count};
                loadedFaces+=t.full;loadedContacts+=tile.solid;
                t.center=t.origin+Vector3.one*(32*t.scale);
                var go=Node(type==0?"街区":type==1?"上层":"天际线",t.origin,district);
                t.renderer=RenderMesh(go,null,type==0||type==1&&t.origin.y<82,sectorMat);
                t.filter=go.GetComponent<MeshFilter>();t.renderer.enabled=false;
                byte[] contactData=tile.solid>0?rd.Contacts(tile.solid):null;
                bool adjusted=false;
                if(type==1&&tile.runs>0)t.runs=rd.Runs(tile.runs);
                else if(tile.runs>0){
                    var stock=rd.Runs(tile.runs);
                    t.runs=RemoveSurveyFittings(t,stock);
                    if(StripVenues)t.runs=CarveLobbies(t,t.runs);
                    if(wakeCamp67.Count>0)t.runs=CarveSitePalaces(t,t.runs);
                    adjusted=!ReferenceEquals(stock,t.runs);
                    var key=Vector3Int.RoundToInt((t.origin+V(320,8,256))/16);
                    if(field.ContainsKey(key))throw new InvalidDataException("Duplicate sector tile");
                    field.Add(key,t);
                    var original=(fs as PointRepairStream67)?.TakeOriginalRuns();
                    NoteCuts67(t,original??stock,key);
                }
                if(adjusted)remodeled.Add(t);
                else if(contactData!=null){
                    t.solid=ContactMesh(contactData,tile.solid,t.scale);
                    t.meshID=t.solid.GetInstanceID();contacts.Add(t);
                }
                if(type==1)highBlocks[Vector3Int.RoundToInt((t.origin+V(320,-24,256))/32)]=t;
                facades.Add(t);
                if(facades.Count%120==0){progress=.165f+.15f*(float)fs.Position/fs.Length;yield return null;}
            }
            windowColumns67=null;
            shoulders=rd.Finish();
            if(vr)Debug.Log("S67_PICO_PAGES "+facePools.Count);
            progress=.332f;yield return null;
            // Each job cooks a different, immutable mesh. Unity API object creation stays on the main thread.
            var task=System.Threading.Tasks.Task.Run(()=>System.Threading.Tasks.Parallel.For(0,contacts.Count,
                new System.Threading.Tasks.ParallelOptions{MaxDegreeOfParallelism=vr?3:6},
                i=>Physics.BakeMesh(contacts[i].meshID,false,options)));
            while(!task.IsCompleted){progress=MoveTowards(progress,.381f,Time.unscaledDeltaTime*.019f);yield return null;}
            if(task.IsFaulted)throw task.Exception;
            foreach(var t in contacts)t.collider=MeshSolid(t.renderer.gameObject,t.solid);
            float until=Time.realtimeSinceStartup+.0038f;
            foreach(var t in remodeled){
                OpenTile(t);Refresh(t);
                if(Time.realtimeSinceStartup>=until){yield return null;until=Time.realtimeSinceStartup+.0038f;}
            }
        }
        BuildBridges();
        Debug.Log($"S67_SECTOR {Location} tiles={facades.Count} destructible={field.Count} quads={loadedFaces} collision={loadedContacts} pads={berths.Length} vegetation={foliage.Length}");
        progress=.4f;yield return null;
    }
}
