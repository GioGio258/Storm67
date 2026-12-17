using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // All dimensions are metres. World space gives continuous strokes across district tiles.
    // A shell stroke is local to one named building, so editing a shutter never cuts a neighbour.
    const int MaxPartEdits=4096;
    const string DistrictBrush="district";
    enum BuildMode { Select, Add, Remove, Replace }
    [System.Serializable] sealed class PartEdit {
        public int map,ordinal;
        public string lot;
        public BuildMode action;
        public Matter material;
        public Vector3 center,size;
        public Bounds Box=>new Bounds(center,size);
    }
    static readonly Matter[] panelKinds={
        Matter.Glass,Matter.Plaster,Matter.Timber,Matter.Masonry,Matter.Stone,Matter.Steel
    };
    static readonly int[] panelColors={0x548AA6,0xF2E6D1,0xB57848,0xB8543E,0x929890,0x455D6D};
    static int SwatchNumber(Matter m)=>Max(0,System.Array.IndexOf(panelKinds,m));
    static Color PanelTint(Matter m)=>C(panelColors[SwatchNumber(m)],m==Matter.Glass?.55f:1);
    static ushort PanelCode(Matter m){
        int rgb=panelColors[SwatchNumber(m)];
        return (ushort)(((int)m<<12)|(((rgb>>20)&15)<<8)|(((rgb>>12)&15)<<4)|((rgb>>4)&15));
    }
    static bool ValidParts(List<PartEdit> parts){
        if(parts==null||parts.Count>MaxPartEdits)return false;
        foreach(var e in parts){
            if(e==null||e.map<0||e.map>1||string.IsNullOrEmpty(e.lot)||e.lot.Length>80||
                (int)e.action<1||(int)e.action>3||System.Array.IndexOf(panelKinds,e.material)<0)return false;
            if(e.ordinal<0||e.ordinal>0&&(e.lot==DistrictBrush||e.action==BuildMode.Add))return false;
            for(int i=0;i<3;i++)if(!(e.size[i]>0&&e.size[i]<=(e.ordinal>0?40:6.01f)&&Abs(e.center[i])<330))return false;
            if(e.center.y< -8||e.center.y>210||Abs(e.center.z)>261)return false;
        }
        return true;
    }
    readonly List<PartEdit> plan=new List<PartEdit>();
    readonly Dictionary<string,Shell> editTargets=new Dictionary<string,Shell>();
    readonly Dictionary<Shell,Piece[]> unedited=new Dictionary<Shell,Piece[]>();
    readonly List<Piece> slicePass=new List<Piece>(1024);
    static void CutPart(List<Piece> dst,Piece original,Vector3 low,Vector3 high,Matter change=Matter.Air){
        var dimensions=high-low;
        if(dimensions.x<.001f||dimensions.y<.001f||dimensions.z<.001f)return;
        bool paint=change!=Matter.Air;
        dst.Add(new Piece{p=(low+high)*.5f,s=dimensions,band=original.band,solid=original.solid,
            c=paint?PanelTint(change):original.c,matter=paint?change:original.matter,
            userPiece=paint||original.userPiece,serial=original.serial,role=original.role,assembly=original.assembly});
    }
    bool ShapePiece(Shell h,PartEdit edit){
        Vector3 center=edit.center-h.origin,half=edit.size*.5f,low=center-half,high=center+half;
        var list=h.pieces;
        if(edit.ordinal>0){
            bool SamePart(Piece p)=>(p.p-center).sqrMagnitude<.000001f&&(p.s-edit.size).sqrMagnitude<.000001f;
            int k=edit.ordinal-1;
            if(k>=list.Count||!SamePart(list[k]))k=list.FindIndex(SamePart);
            if(k<0)return false;
            var b=list[k];
            if(edit.action==BuildMode.Remove)list.RemoveAt(k);
            else list[k]=new Piece{p=b.p,s=b.s,band=b.band,solid=b.solid,c=PanelTint(edit.material),
                matter=edit.material,serial=b.serial,userPiece=true,role=b.role,assembly=b.assembly};
            return true;
        }
        bool touched=false;
        slicePass.Clear();
        foreach(var part in list){
            Vector3 a=part.p-part.s*.5f,b=part.p+part.s*.5f;
            Vector3 c=Vector3.Max(a,low),d=Vector3.Min(b,high);
            if(d.x-c.x<.0005f||d.y-c.y<.0005f||d.z-c.z<.0005f){
                slicePass.Add(part);continue;
            }
            touched=true;
            // Disjoint pairs of slabs. Narrow the remaining interval before each new axis.
            for(int i=0;i<3;i++){
                var l=b;var r=a;l[i]=c[i];r[i]=d[i];
                CutPart(slicePass,part,a,l);CutPart(slicePass,part,r,b);
                a[i]=c[i];b[i]=d[i];
            }
            if(edit.action==BuildMode.Replace)CutPart(slicePass,part,c,d,edit.material);
        }
        if(edit.action==BuildMode.Add){
            touched=true;
            slicePass.Add(new Piece{p=center,s=edit.size,c=PanelTint(edit.material),
                band=Clamp(FloorToInt(center.y/(h.gameFrame?BuildingGeometry67.Storey:h.style==4?3.376f:4)),0,h.floors-1),
                solid=true,matter=edit.material,userPiece=true,serial=list.Count});
        }
        if(touched){list.Clear();list.AddRange(slicePass);}
        slicePass.Clear();return touched;
    }
    void IndexPartTargets(){
        if(editTargets.Count!=0)return;
        foreach(var h in blocks)if(!h.pavement&&!h.rubble&&!h.span)editTargets[StudioId(h)]=h;
        foreach(var h in barriers)if(!h.pavement&&!h.rubble&&!h.span)editTargets[StudioId(h)]=h;
    }
    void PutShellBack(Shell h){
        if(!unedited.TryGetValue(h,out var source)){unedited[h]=h.pieces.ToArray();return;}
        h.pieces.Clear();h.pieces.AddRange(source);
    }
    void FinishPartWork(Shell h){
        h.shell=null;
        System.Array.Clear(h.baseline,0,h.baseline.Length);
        foreach(var b in h.pieces)h.baseline[b.band]+=b.Weight;
        h.Bake(true);
    }
    void RefreshParts(IEnumerable<PartEdit> changed){
        IndexPartTargets();
        var owners=new HashSet<string>();
        var chunks=new HashSet<Vector3Int>();
        foreach(var e in changed)if(e.map==arena){
            if(e.lot==DistrictBrush)MarkPaintTiles(e,chunks);
            else if(editTargets.ContainsKey(e.lot))owners.Add(e.lot);
        }
        foreach(var key in owners){
            Shell h=editTargets[key];
            PutShellBack(h);
            foreach(var e in plan)if(e.map==arena&&e.lot==key)ShapePiece(h,e);
            FinishPartWork(h);
        }
        if(chunks.Count!=0)ApplyCityPlan(chunks);
        Physics.SyncTransforms();
        if(ready){labReload=true;holdGround=null;RefreshCharts();}
    }
    void LoadParts(){
        plan.Clear();
        if(Applied)plan.AddRange(profile.parts);
        if(plan.Count!=0)RefreshParts(plan);
    }
    void LoadDisabledParts(){
        if(Applied||profile.parts.Count==0)return;
        plan.AddRange(profile.parts);
        RefreshParts(plan);
    }
    void SwapPlan(PartEdit[] next){
        var changed=new HashSet<PartEdit>(plan);
        changed.SymmetricExceptWith(next);
        plan.Clear();plan.AddRange(next);
        RefreshParts(changed);
    }
}
