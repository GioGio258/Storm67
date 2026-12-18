using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;
using static VoxelSupport67;

public partial class Frontline
{
    struct SupportVoxel {
        public Facade tile;
        public ushort code,kind;
        public int local;
        public MicroVolume edge;
    }
    readonly Dictionary<long,SupportVoxel> supportVoxels=new Dictionary<long,SupportVoxel>(2048);
    readonly HashSet<long> supportSeeds=new HashSet<long>();
    readonly VoxelSupport67 support=new VoxelSupport67();
    int looseGroups;
    Vector3 looseImpact;
    int looseRemoved,looseFx;
    static long SupportAddress(Facade t,int cell){
        var k=PlanTile(t.origin+Vector3.one*.001f);
        return VoxelSupport67.Key(k.x*64+(cell>>12),k.y*64+((cell>>6)&63),k.z*64+(cell&63));
    }
    SupportVoxel ReadSupport(long key){
        if(supportVoxels.TryGetValue(key,out var saved))return saved;
        int x=X(key),y=VoxelSupport67.Y(key),z=Z(key);
        var k=new Vector3Int(x>>6,y>>6,z>>6);
        var cell=default(SupportVoxel);
        if(field.TryGetValue(k,out var t)){
            int at=VoxelSupport67.Index(x&63,y&63,z&63);
            ushort code;
            MicroVolume edge=null;
            if(t.colours!=null&&t.colours.TryGetValue(at,out code))t.edges.TryGetValue(at,out edge);
            else if(t.grid!=null)code=t.grid[at];
            else code=t.removed!=null&&t.removed[at]?(ushort)0:ColdCell(t.runs,at);
            if(code!=0){
                var p=t.origin+CubeCenter(at);
                bool anchored=NativeRole(p,code>>12,t.keepDesign>=0)==BuildingGeometry67.Role.Core||
                    t.hardnessScale==0||p.y<=Soil(p.x,p.z)+.243f||BridgeFoot(p.x,p.z);
                // The highest tiles can meet the coarse scenery with no volume
                // stream. Keep such a join; ordinary neighboring bricks are
                // inspected across all six faces, including horizontal seams.
                if(!anchored&&(y&63)==63&&!field.ContainsKey(k+Vector3Int.up))
                    anchored=highBlocks.ContainsKey(TowerTile(k+Vector3Int.up));
                cell=new SupportVoxel{tile=t,code=code,local=at,edge=edge,kind=anchored?Grounded:Present};
            }
        }
        supportVoxels.Add(key,cell);return cell;
    }
    ushort SupportKind(long id)=>ReadSupport(id).kind;
    bool SupportBond(long a,int face,long b){
        var first=ReadSupport(a).edge;
        var second=ReadSupport(b).edge;
        if(first==null&&second==null)return true;
        uint mask=first==null?uint.MaxValue:first.ContactFace(face);
        return second==null?mask!=0:(mask&second.ContactFace(face^1))!=0;
    }
    void DropLooseMasonry(IReadOnlyList<long> group){
        var first=ReadSupport(group[0]);
        Color col=Swatch(first.code);
        Vector3 lead=first.tile.origin+CubeCenter(first.local);
        Bounds bounds=new Bounds(lead,smallCell);
        for(int i=1;i<group.Count;i++){
            var v=ReadSupport(group[i]);
            bounds.Encapsulate(new Bounds(v.tile.origin+CubeCenter(v.local),smallCell));
        }
        var center=bounds.center;
        bool nearby=(Focus-center).sqrMagnitude<132*132;
        bool body=group.Count>=5&&group.Count<=1024&&nearby&&falling.Count<MaxFalling-12&&looseFx<4;
        crackMesh.Reset();
        var sources=body?new List<Facade>(4):null;
        for(int i=0;i<group.Count;i++){
            var v=ReadSupport(group[i]);var t=v.tile;
            OpenTile(t);
            if(body){
                if(!sources.Contains(t))sources.Add(t);
                if(v.edge!=null)v.edge.Merge(crackMesh,null,Swatch(v.code),center-t.origin);
                else crackMesh.Box(t.origin+CubeCenter(v.local)-center,smallCell,Swatch(v.code));
            }
            looseRemoved+=v.edge==null?125:v.edge.count;
            if(v.edge!=null){t.edges.Remove(v.local);t.colours.Remove(v.local);}
            RemoveCell(t,v.local);
            if(!t.pending){t.pending=true;dirtyTiles.Enqueue(t);}
        }
        if(body){
            var part=crackMesh.Place("脱落构件",center);part.layer=CollapseLayer;
            Solid(part,default,Vector3.Max(smallCell*.66f,Vector3.Min(bounds.size,V(3.21f,3.21f,3.21f))*.79f));
            var rb=DynamicPiece(part,Clamp(group.Count*.163f,.79f,23));
            var away=(center-looseImpact).normalized;
            float energy=Lerp(3.77f,.87f,rb.mass/23);
            rb.isKinematic=true;rb.detectCollisions=false;
            part.SetActive(false);
            falling.Add(new DebrisBlock{body=rb,mesh=part.GetComponent<MeshFilter>().sharedMesh,
                c=col,split=Time.time+.45f,expires=Time.time+2.92f,release=Time.time,awaitingContact=sources.ToArray(),
                velocity=away*energy-Up(.85f),
                angular=Vector3.Cross(Vector3.up,away)*energy*.73f+Random.insideUnitSphere*1.06f});
            looseFx++;
        }else if(nearby&&looseFx<5){
            Burst(center,col,Min(group.Count+2,24),3.7f,.053f,.143f);looseFx++;
        }
        looseGroups++;
        if(group.Count>8)FlagNavigation(center,.51f*bounds.size.magnitude);
    }
    int DetachUnsupported(Vector3 impact,bool targeted=false){
        if(supportSeeds.Count==0)return 0;
        supportVoxels.Clear();
        looseImpact=impact;looseRemoved=looseFx=0;
        support.Scan(supportSeeds,SupportKind,SupportBond,DropLooseMasonry,targeted?1700:13500,targeted?490:3500);
        supportSeeds.Clear();supportVoxels.Clear();
        return looseRemoved;
    }
}
