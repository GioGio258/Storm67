using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

// Game coefficients. Only surfaces intersecting a tool effect acquire explicit 3D occupancy.
public enum Matter:byte { Air, Leaves, Glass, Plaster, Timber, Masonry, Frame, Steel, Stone, Tile, Paving, Aggregate }
public static class Solids
{
    public static readonly float[] Hardness={0,.28f,.47f,.73f,.84f,1.12f,1.61f,1.92f,1.41f,1.31f,2.32f,3.38f};
    public static readonly float[] Bearing={0,0,.03f,.25f,.38f,1f,1.87f,1.39f,1.1f,.075f,0,0};
    public static readonly string[] Names={"空气","植被","玻璃","饰面","木材","砌块","框架","合金","石材","地板","沥青","碎石层"};
}

// Local axes are permuted so one 64-bit word holds a whole column across the shortest dimension.
// Each set bit is a solid cell. Small blocks have at least one cell. Long spans stay merged.
public sealed class MicroVolume
{
    readonly int u,v,d,nx,ny,nz;
    readonly float stepX,stepY,stepZ;
    readonly Vector3 corner;
    readonly ulong[] columns;
    static ulong[] pass=new ulong[0];
    public int count {get;private set;}
    public int capacity=>nx*ny*nz;
    public MicroVolume(Vector3 p,Vector3 s,float cell=Clay.Grid){
        d=s.x<=s.y&&s.x<=s.z?0:s.y<=s.z?1:2;u=(d+1)%3;v=(d+2)%3;
        nx=Max(1,RoundToInt(s[u]/cell));ny=Max(1,RoundToInt(s[v]/cell));nz=Clamp(RoundToInt(s[d]/cell),1,64);
        stepX=s[u]/nx;stepY=s[v]/ny;stepZ=s[d]/nz;
        corner=p-s*.5f;
        columns=new ulong[nx*ny];count=capacity;
        ulong full=LowBits(nz);
        for(int i=0;i<columns.Length;i++)columns[i]=full;
    }
    static ulong LowBits(int length)=>length==64?ulong.MaxValue:(1UL<<length)-1;
    static int Bits(ulong n){
        n-=n>>1 & 0x5555555555555555UL;
        n=(n&0x3333333333333333UL)+((n>>2)&0x3333333333333333UL);
        return (int)((((n+(n>>4))&0x0F0F0F0F0F0F0F0FUL)*0x0101010101010101UL)>>56);
    }
    public int Excise(Vector3 p,float radius,bool road=false){
        Vector3 l=p-corner;
        int x0=Max(0,FloorToInt((l[u]-radius)/stepX)-1),x1=Min(nx,CeilToInt((l[u]+radius)/stepX)+1);
        int y0=Max(0,FloorToInt((l[v]-radius)/stepY)-1),y1=Min(ny,CeilToInt((l[v]+radius)/stepY)+1);
        float rr=radius*radius;
        int removed=0;
        for(int y=y0;y<y1;y++){
            float dy=(y+.5f)*stepY-l[v];
            for(int x=x0;x<x1;x++){
                int k=y*nx+x;ulong old=columns[k];if(old==0)continue;
                float dx=(x+.5f)*stepX-l[u];
                // Locally correlated chipped edge instead of a perfectly smooth circle.
                int grit=(((x/2*1361)^(y/3*967))&15)-7;
                float depth2=rr-dy*dy-dx*dx+grit*.0038f*radius;
                if(road&&radius>.12f&&depth2<rr*.49f){
                    // Two scales of aggregate tear out together, sharing the same edge across adjacent tiles.
                    float ridge=PerlinNoise(32+dx*1.225f,41+dy*1.225f);
                    float grit2=PerlinNoise(83+dx*5.641f,72+dy*5.641f);
                    depth2-=rr*Clamp(.113f+(ridge-.5f)*.51f+(grit2-.5f)*.239f,.002f,.46f);
                }
                if(depth2<0)continue;
                float dz=Sqrt(depth2);
                int start=Max(0,CeilToInt((l[d]-dz)/stepZ-.5f));
                int end=Min(nz,FloorToInt((l[d]+dz)/stepZ-.5f)+1);
                if(end<=start)continue;
                ulong lost=old& (LowBits(end)^LowBits(start));
                columns[k]=old^lost;removed+=Bits(lost);
            }
        }
        count-=removed;
        return removed;
    }
    // Used only by the 25 cm district cells (5³ microvoxels).
    // Both sides enumerate the same global axes in the same order.
    public uint ContactFace(int face){
        int a=face>>1,b=(a+1)%3,c=(a+2)%3;
        uint bits=0;
        Vector3Int p=default;
        p[a]=(face&1)==0?0:4;
        for(int i=0;i<5;i++)for(int j=0;j<5;j++){
            p[b]=i;p[c]=j;
            if((columns[p[u]+p[v]*nx]&(1UL<<p[d]))!=0)bits|=1u<<(i*5+j);
        }
        return bits;
    }
    public void Merge(Batch dst,Batch collider,Color c,Vector3 offset){
        if(count==0)return;
        if(pass.Length<columns.Length)pass=new ulong[columns.Length];
        System.Array.Copy(columns,pass,columns.Length);
        for(int y=0;y<ny;y++)for(int x=0;x<nx;x++){
            int k=x+y*nx;ulong field=pass[k];if(field==0)continue;
            int w=1,h=1;
            while(x+w<nx&&pass[k+w]==field)w++;
            while(y+h<ny){
                int a=0;
                for(;a<w;a++)if(pass[k+h*nx+a]!=field)break;
                if(a!=w)break;h++;
            }
            for(int j=0;j<h;j++)for(int i=0;i<w;i++)pass[k+nx*j+i]=0;
            Vector3 size=default,baseP=corner-offset;
            size[u]=stepX*w;size[v]=stepY*h;
            baseP[u]+=stepX*(x+w*.5f);baseP[v]+=stepY*(y+h*.5f);
            int z=0;
            while(field!=0){
                while((field&1UL)==0){field>>=1;z++;}
                int first=z;
                while((field&1UL)!=0){field>>=1;z++;}
                size[d]=stepZ*(z-first);
                Vector3 p=baseP;p[d]+=stepZ*(z+first)*.5f;
                dst.Box(p,size,c);collider?.Box(p,size,c);
            }
        }
    }
}

public partial class Frontline
{
    public struct HitStats {
        public int cells,buildingCount,collapses,props;
        public float integrity;public Matter material;
        public bool Changed=>cells>0||props>0;
    }
    sealed class Piece {
        public Vector3 p,s;
        public Color c;
        public int band,serial,assembly;
        public BuildingGeometry67.Role role;
        public bool solid,userPiece;
        public Matter matter;
        public MicroVolume damage;
        public float Weight=>s.x*s.y*s.z*Solids.Bearing[(int)matter];
        public void Draw(Batch view,Batch collision,Vector3 offset){
            if(damage!=null)damage.Merge(view,solid?collision:null,c,offset);
            else {view.Box(p-offset,s,c);if(solid)collision?.Box(p-offset,s,c);}
        }
    }
    sealed class Shell
    {
        public readonly List<Piece> pieces=new List<Piece>(256);
        public Vector3 origin,damageOrigin;
        public float width,depth;
        public int floors,style,index,front;
        public string label;
        public bool damaged,ruin,landmark,rubble,pavement;
        public bool span,permanent,guarded;
        public bool customLock,gameFrame,clearable;
        public float resistance=.235f,hardnessScale=1;
        public float[] baseline,lost,shell;
        public Bounds bounds;
        public GameObject go;
        public List<BridgeRail> rails;
        public Mesh railMesh,foundationSkin;
        public MeshRenderer railView;
        public MeshRenderer detailed,simple;
        Mesh mesh,physics,silhouette;
        MeshCollider walls;
        int working,visibleLod=-1;
        static readonly Batch surface=new Batch(),collider=new Batch(),lod=new Batch();
        public Shell(Vector3 p,float w,float d,int n,int design,int entry,string text,int id){
            index=id;origin=p;width=w;depth=d;floors=n;style=design;front=entry;label=text;
            baseline=new float[n];lost=new float[n];
            go=Node(text+" "+id,p);
        }
        public void Floor(int i){working=Clamp(i,0,floors-1);}
        public void Block(Vector3 p,Vector3 s,Color c,Matter m=Matter.Plaster,bool solid=false){
            var b=new Piece{p=p,s=s,c=c,band=working,matter=m,solid=solid,serial=pieces.Count};
            baseline[working]+=b.Weight;pieces.Add(b);
        }
        public void B(float x,float y,float z,float w,float h,float d,int rgb,Matter m=Matter.Plaster,bool solid=false,float a=1)
            =>Block(V(x,y,z),V(w,h,d),C(rgb,a),m,solid);
        public void Bake(bool designing=false){
            if(floors<=0){ruin=true;go.SetActive(false);Release();return;}
            surface.Reset();collider.Reset();lod.Reset();
            foreach(var b in pieces){
                b.Draw(surface,collider,default);
                if(!pavement&&!damaged&&(b.solid||b.s.sqrMagnitude>6&&b.s.y>.36f))lod.Box(b.p,b.s,b.c);
            }
            if(surface.Count==0){
                if(designing){go.SetActive(false);bounds=new Bounds(origin+Up(1),V(width,2,depth));return;}
                ruin=true;go.SetActive(false);Release();return;
            }
            if(designing&&!go.activeSelf)go.SetActive(true);
            if(!detailed){
                mesh=surface.Bake();physics=collider.Bake();detailed=RenderMesh(go,mesh);
                if(!pavement){
                    silhouette=lod.Bake();
                    simple=RenderMesh(Node("Distant",default,go.transform),silhouette,false);
                    simple.enabled=false;
                }
                walls=MeshSolid(go,physics);
            }else{
                walls.sharedMesh=null;
                surface.Bake(mesh);
                if(collider.Count!=0){collider.Bake(physics);walls.sharedMesh=physics;}
                if(designing&&silhouette)lod.Bake(silhouette);
                else if(silhouette){Destroy(silhouette);silhouette=null;simple.enabled=false;}
                if(simple)simple.enabled=false;
                detailed.enabled=true;
            }
            visibleLod=0;
            bounds=mesh.bounds;bounds.center+=origin;
        }
        public void Release(){
            Destroy(go);Destroy(mesh);Destroy(physics);if(silhouette)Destroy(silhouette);
            if(railMesh)Destroy(railMesh);if(foundationSkin)Destroy(foundationSkin);
        }
        public void Cull(Vector3 eye,float far){
            // Pavement and empty editor lots do not necessarily have a distant mesh.
            if(ruin||visibleLod<0)return;
            float d=bounds.SqrDistance(eye);
            int level=d>=far*far?2:damaged||!silhouette||d<118*118?0:1;
            if(visibleLod==level)return;
            visibleLod=level;
            detailed.enabled=level==0;
            if(simple)simple.enabled=level==1;
            if(railView)railView.enabled=level<2;
        }
        public static bool Skeleton(Piece b)=>!b.userPiece&&(b.matter==Matter.Frame||b.matter==Matter.Steel);
        public void EnsureShell(){
            if(shell!=null||span)return;
            shell=new float[floors];
            foreach(var b in pieces)
                if(gameFrame?b.role!=BuildingGeometry67.Role.Core:clearable||!Skeleton(b))shell[b.band]+=b.Weight;
        }
        public float Health(int band){
            if(ruin||band>=floors)return 0;
            float mass=shell!=null?shell[band]:baseline[band];
            return Clamp01(1-lost[band]/Max(.001f,mass*(landmark?.36f:resistance)));
        }
        bool BehindUpperCover(Vector3 world){
            // Do the test on the intact geometry of this blast. At an elevated edge,
            // a shell can land beside a covered post even if the centre hit its roof.
            // The post's own geometry and direct impacts must still take damage.
            if(!guarded||span||world.y<=bounds.max.y+.1f||bounds.SqrDistance(world)<.16f)return false;
            // A direct hit over the footprint still transfers force to the roof.
            if(Abs(world.x-bounds.center.x)<=bounds.extents.x&&Abs(world.z-bounds.center.z)<=bounds.extents.z)return false;
            var start=world+Up(.12f);
            var ray=new Ray(start,bounds.center-start);
            if(!bounds.IntersectRay(ray,out float entry)||entry<=.08f)return false;
            return Physics.Raycast(ray,out var cover,entry-.035f,Scenery,QueryTriggerInteraction.Ignore)
                &&cover.collider!=walls&&Abs(cover.normal.y)<.56f;
        }
        public void Damage(Frontline game,Vector3 world,float r,float force,ref HitStats hit){
            if(ruin||permanent||bounds.SqrDistance(world)>r*r||AcrossDeck(world,bounds.center)||BehindUpperCover(world))return;
            EnsureShell();
            if(gameFrame){game.ChipRoom(this,world,r,force,ref hit);return;}
            Vector3 p=world-origin;
            int before=hit.cells,changed=0,at=0;
            float closest=1000;
            int minPieces=Min(Max(3,baseline.Length+2),Max(1,pieces.Count-2));
            for(int i=pieces.Count-1;i>=0;i--){
                Piece b=pieces[i];
                // Protected frames provide durable tactical cover near objectives.
                if(!span&&!clearable&&Skeleton(b))continue;
                if(!span&&!clearable&&!b.userPiece&&pieces.Count<=minPieces)continue;
                float hardness=hardnessScale*Solids.Hardness[(int)b.matter];
                float effective=r*Clamp01(1-hardness/(force+.001f));
                if(pavement&&!b.solid&&effective>.03f)effective+=.067f;
                float separation=new Bounds(b.p,b.s).SqrDistance(p);
                if(effective<.03f||separation>effective*effective)continue;
                if(b.damage==null)b.damage=new MicroVolume(b.p,b.s);
                int cells=b.damage.Excise(p,effective,pavement);
                if(cells==0)continue;
                float part=(float)cells/b.damage.capacity;
                lost[b.band]+=b.Weight*part;
                hit.cells+=cells;
                if(separation<closest&&b.solid){closest=separation;at=b.band;hit.material=b.matter;}
                if(changed++<(pavement?16:54))game.ChipsFrom(new Bounds(b.p+origin,b.s).ClosestPoint(world),world,b.c,r,cells,b.matter);
                if(b.damage.count<1)pieces.RemoveAt(i);
            }
            if(hit.cells==before)return;
            damageOrigin=world;
            if(pavement){
                if(!damaged)game.brokenRoads++;
                damaged=true;hit.integrity=.71f;Bake();return;
            }
            hit.buildingCount++;damaged=true;
            hit.integrity=Health(at);
            bool collapsed=false;
            for(int j=0;j<floors&&!rubble;j++)if(Health(j)<=0){
                if(span){game.BreakFloors(this,j);hit.integrity=0;}
                else if(j>0){game.BreakFloors(this,j);hit.integrity=Health(j-1);}
                else if(clearable){game.BreakFloors(this,0);hit.integrity=0;}
                else {game.CollapseWalls(this);hit.integrity=Health(0);}
                hit.collapses++;collapsed=true;break;
            }
            if(collapsed&&!span&&!clearable&&floors<=0)floors=1;
            Bake();
            game.ChangedGround(this);
        }
    }
    readonly List<Shell> blocks=new List<Shell>();
    int felled,broken,collapseCount,brokenRoads;
    long drilled;
    struct DebrisBlock {
        public Rigidbody body;public Mesh mesh;
        public Color c;public float expires,split,crack,peakFall,release,nextHaze;
        public Vector3 velocity,angular;
        public bool landed;
        public SpanLoss67 sourceSpan;
        public List<Piece> shape;public Vector3 source;
        public Facade[] awaitingContact;
    }
    readonly List<DebrisBlock> falling=new List<DebrisBlock>();
    void BreakFloors(Shell h,int band){
        if(h.permanent)return;
        if(h.span)DropSpanRails(h);
        int n=h.floors;
        // Transfer remaining geometry to independent falling quadrants instead of cloning whole storeys.
        var groups=new List<Piece>[(n-band)*4];
        for(int i=h.pieces.Count-1;i>=0;i--){
            var b=h.pieces[i];if(b.band<band)continue;
            int k=(b.band-band)*4+(b.p.x<0?1:0)+(b.p.z<0?2:0);
            if(groups[k]==null)groups[k]=new List<Piece>();
            groups[k].Add(b);h.pieces.RemoveAt(i);
        }
        BuildingDust(h,band,n-band);
        h.floors=band;collapseCount+=n-band;if(band==0&&!h.span&&blocks.Contains(h))felled++;
        At("collapse",h.origin,.89f);Cloud(h.origin+Up(1),5,16);Jolt(h.origin,.52f);
        // Only roofed cargo may form persistent ground cover. A chair or
        // upper-storey chandelier must not spawn a pile below the building.
        SpanLoss67 debris=null;
        if(h.style==1&&h.clearable&&!h.span&&band==0){
            debris=new SpanLoss67{extent=h.bounds,hit=h.damageOrigin,origin=h.origin};
            foreach(var pack in groups)if(pack!=null)foreach(var b in pack)
                if(b.solid)debris.removed+=b.damage==null?RoundToInt(64*b.s.x*b.s.y*b.s.z):b.damage.count/125;
        }
        for(int a=0;a<groups.Length;a++)FallGroup(h,groups[a],a/4,false,debris);
    }
    void FractureStep(){
        int budget=3,plumes=6;
        for(int i=falling.Count-1;i>=0;i--){
            var a=falling[i];
            if(!a.body){falling.RemoveAt(i);continue;}
            if(a.awaitingContact!=null){
                bool done=true;
                foreach(var tile in a.awaitingContact)if(tile.pending){done=false;break;}
                if(!done)continue;
                float lag=Time.time-a.release;
                a.expires+=lag;a.split+=lag;
                a.awaitingContact=null;a.release=Time.time;
                a.body.gameObject.SetActive(true);
                falling[i]=a;
            }
            if(a.body.isKinematic){
                if(Time.time<a.release)continue;
                a.body.detectCollisions=true;a.body.isKinematic=false;
                a.body.velocity=a.velocity;a.body.angularVelocity=a.angular;
                Burst(a.body.position,a.c,19,3.36f,.027f,.096f);
            }
            var p=a.body.position;
            if(arena==0&&p.y<WaterY-.124f&&Wet(p)){
                debrisWet++;
                if(plumes-->0)Splash(p,Clamp(a.body.velocity.magnitude,1.2f,8.8f));
                Destroy(a.mesh);Destroy(a.body.gameObject);falling.RemoveAt(i);continue;
            }
            var velocity=a.body.velocity;
            float speedSq=velocity.sqrMagnitude;
            a.peakFall=Max(a.peakFall,-velocity.y);
            FragmentTrail(ref a,p);
            bool impact=!a.landed&&Time.time>=a.split&&a.peakFall>=3.47f&&velocity.y> -a.peakFall*.273f;
            if(impact){
                a.landed=true;debrisLandings++;
                if(a.sourceSpan!=null)SettleSpan67(a.sourceSpan,p,a.c);
                if(plumes-->0){
                    float height=Min(3.7f,a.mesh.bounds.extents.y+.6f);
                    var contact=TraceGround(p,out var floor,.46f,height)?floor.point:p-Up(height*.71f);
                    ContactPlume(a,contact,a.peakFall>5.19f);
                }
            }
            falling[i]=a;
            bool midair=!a.landed&&Time.time>=a.crack&&Time.time<a.expires&&speedSq>5;
            if(a.shape!=null&&budget>0&&falling.Count<MaxFalling-2&&(a.landed||midair)){
                if(a.landed)impactCracks++;
                budget--;falling.RemoveAt(i);DivideMass(a);continue;
            }
            // Let fragments come to rest. Fade them below the dust in a short
            // final interval instead of firing an extra burst on deletion.
            if(a.landed&&speedSq<.48f&&Time.time>a.split+.35f&&a.expires>Time.time+.64f){
                a.expires=Time.time+.64f;falling[i]=a;
            }
            float left=a.expires-Time.time;
            if(left>.41f)continue;
            if(left>0){
                a.body.transform.localScale=Vector3.one*Max(.025f,SmoothStep(0,1,left/.41f));continue;
            }
            Destroy(a.mesh);Destroy(a.body.gameObject);falling.RemoveAt(i);
        }
    }
}
