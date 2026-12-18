using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    BuildMode build;
    readonly string[] buildLabels={"选取","添加","拆除","换材"};
    int partWidth=100,partHeight=100,partDepth=50,paintKind=3;
    bool singlePiece,fineParts;
    PartEdit[] partBefore;
    readonly HashSet<Vector3Int> stamped=new HashSet<Vector3Int>();
    struct BrushSurface {
        public Vector3 anchor,normal;
        public int axis,ordinal;
        public Shell owner;
        public Piece piece;
        public bool soil;
        public string key;
        public Matter kind;
    }
    PartEdit previewPart;
    BrushSurface brushFace;
    string previewReason;
    bool WholePart=>singlePiece&&build!=BuildMode.Add;
    static int Dominant(Vector3 v){
        int i=Abs(v.x)>Abs(v.z)?0:2;
        return Abs(v.y)>Abs(v[i])?1:i;
    }
    static Vector3 FaceNormal(Vector3 local,Vector3 size){
        Vector3 normal=Vector3.zero;
        int axis=Dominant(V(local.x/size.x,local.y/size.y,local.z/size.z));
        normal[axis]=SignOf(local[axis]);return normal;
    }
    static float SignOf(float n)=>n<0?-1:1;
    bool FindSurface(Ray ray,out BrushSurface face){
        face=default;
        bool found=Physics.Raycast(ray,out var hit,742,Scenery&~(1<<Detail),QueryTriggerInteraction.Ignore);
        float depth=found?hit.distance+.003f:742;
        // Include glass, trim and other non-colliding details, but never select through another wall.
        foreach(var h in designBuildings){
            if(h.ruin||h.span||!h.bounds.IntersectRay(ray,out float d)||d>depth)continue;
            var localRay=new Ray(ray.origin-h.origin,ray.direction);
            for(int i=0;i<h.pieces.Count;i++){
                var p=h.pieces[i];
                if(!new Bounds(p.p,p.s).IntersectRay(localRay,out float dist)||dist<=.002f||dist>depth)continue;
                depth=dist;face.owner=h;face.ordinal=i+1;face.piece=p;
            }
        }
        if(face.owner!=null){
            var p=face.piece;
            face.anchor=ray.GetPoint(depth);
            face.normal=FaceNormal(face.anchor-face.owner.origin-p.p,p.s);
            face.axis=Dominant(face.normal);face.kind=p.matter;
            face.key=StudioId(face.owner);return true;
        }
        if(!found)return false;
        face.anchor=hit.point;face.normal=hit.normal;
        var go=hit.collider.gameObject;
        face.soil=go.layer==15;
        if(!face.soil){
            var c=hit.point-hit.normal*.07f;
            var key=PlanTile(c);
            if(field.TryGetValue(key,out var tile)&&tile.collider==hit.collider){
                if(!TryCellMaterial(tile,c,out face.kind))return false;
            }else if(highBlocks.TryGetValue(TowerTile(key),out var upper)&&upper.collider==hit.collider){
                face.kind=Matter.Masonry;
            }else{
                // The graded pad is an immutable floor and supports new work.
                if(hit.normal.y<.88f||go.name!="观测站地基")return false;
                face.soil=true;
            }
        }
        face.axis=face.soil?1:Dominant(hit.normal);
        face.normal=(Vector3)tileAxes[face.axis]*SignOf(hit.normal[face.axis]);
        face.key=DistrictBrush;
        return true;
    }
    bool TryCellMaterial(Facade tile,Vector3 point,out Matter kind){
        OpenTile(tile);
        int id=CityCell(Vector3Int.Min(Vector3Int.one*63,Vector3Int.Max(Vector3Int.zero,Vector3Int.FloorToInt((point-tile.origin)*4))));
        kind=buildingKind[tile.grid[id]>>12];
        return kind!=Matter.Air;
    }
    PartEdit StampAt(BrushSurface face,Vector3 point){
        if(WholePart&&face.piece!=null){
            return new PartEdit{map=arena,lot=face.key,action=build,ordinal=face.ordinal,
                center=face.owner.origin+face.piece.p,size=face.piece.s,material=panelKinds[paintKind]};
        }
        float step=fineParts&&face.owner!=null?.05f:.25f;
        float Align(float input)=>Max(step,Round(input*.01f/step)*step);
        var size=V(Align(partWidth),Align(partHeight),Align(partDepth));
        int axis=face.axis;
        if(axis==0)size=V(size.z,size.y,size.x);
        var basePt=face.owner!=null?face.owner.origin:default;
        var p=point-size*.5f;
        for(int i=0;i<3;i++)p[i]=basePt[i]+step*Round((p[i]-basePt[i])/step);
        p+=size*.5f;
        float plane=face.anchor[axis];
        if(face.owner==null){
            if(face.soil)plane=Floor((point.y+.018f)*4)*.25f;
            else plane=Round(plane*4)*.25f;
        }
        p[axis]=plane+(build==BuildMode.Add?1:-1)*face.normal[axis]*size[axis]*.5f;
        return new PartEdit{map=arena,lot=face.key,action=build,center=p,size=size,material=panelKinds[paintKind]};
    }
    string CheckPart(PartEdit e){
        var a=e.Box.min;var b=e.Box.max;
        if(a.y< -8||b.y>208||a.x< -320||b.x>320||a.z< -256||b.z>256)return "已到地图编辑边界";
        if(plan.Count>=MaxPartEdits)return "方案已满，请先还原不需要的改动";
        if(arena==0){
            foreach(var f in crossings)if(b.x>=f[0]&&a.x<=f[1]&&b.z>=f[2]-f[4]*.5f&&a.z<=f[2]+f[4]*.5f&&
                b.y>f[3]-2&&a.y<f[3]+4)return "保留桥面通道";
        }else if(UpperLane(e.center)&&a.y<3.6f&&b.y>-.51f)return "保留上层车道";
        return null;
    }
    void EnterSection(Vector3 point){
        var k=PlanTile(point);
        sectionKey=DistrictId(k.x,k.z);
        int low=k.y,high=k.y;
        for(int i=0;i<=13;i++)if(field.ContainsKey(new Vector3Int(k.x,i,k.z))){low=Min(low,i);high=Max(high,i);}
        sectionBox=new Bounds(V(k.x*16-312,8*(low+high),k.z*16-248),V(16,16*(high-low+1),16));
    }
    void FocusSurface(BrushSurface face){
        if(face.owner!=null){
            sectionKey=null;labStructure=designBuildings.IndexOf(face.owner);
        }else EnterSection(face.anchor-face.normal*.08f);
    }
    void EndConstruction(){
        if(partBefore==null)return;
        if(plan.Count!=partBefore.Length)
            Remember(new StudioStep{title=buildLabels[(int)plan[plan.Count-1].action]+"构件",oldPlan=partBefore,newPlan=plan.ToArray()});
        partBefore=null;stamped.Clear();
    }
    bool PartInSelection(PartEdit e){
        if(e.map!=arena)return false;
        if(studioSelection.Count!=0){
            foreach(int n in studioSelection){
                var h=designBuildings[n];
                if((!h.permanent||h.customLock)&&e.lot==StudioId(h))return true;
            }
            return false;
        }
        if(e.lot!=DistrictBrush)return sectionKey==null&&e.lot==LabLotId;
        var p=PlanTile(e.center);
        return sectionKey==DistrictId(p.x,p.z);
    }
    void ResetParts(bool all){
        CompleteGesture();
        var s=new StudioStep{before=JsonUtility.ToJson(working),oldPlan=plan.ToArray(),title=all?"恢复全部建筑":"恢复所选建筑"};
        if(all)working.lots.RemoveAll(l=>l.map==arena);
        else ChangeLot(100);
        var left=new List<PartEdit>(plan);
        left.RemoveAll(e=>all?e.map==arena:PartInSelection(e));
        s.after=JsonUtility.ToJson(working);s.newPlan=left.ToArray();
        if(s.before==s.after&&s.oldPlan.Length==s.newPlan.Length)return;
        SwapPlan(s.newPlan);Remember(s);
        LabInfo("已还原    ·    可撤销");
    }
    void AddToPlan(PartEdit edit){
        if(partBefore==null){partBefore=plan.ToArray();stamped.Clear();}
        // One drag stays on its starting plane. Adjacent cells never stack by accident.
        var pos=Vector3Int.RoundToInt(edit.center*100);
        pos[brushFace.axis]=0;
        if(!stamped.Add(pos))return;
        if(edit.lot!=DistrictBrush){
            Shell h=brushFace.owner;
            if(!unedited.ContainsKey(h))unedited[h]=h.pieces.ToArray();
            if(!ShapePiece(h,edit))return;
            plan.Add(edit);FinishPartWork(h);
            holdGround=null;labReload=true;
            Physics.SyncTransforms();
        }else{
            plan.Add(edit);RefreshParts(new[]{edit});
            EnterSection(edit.center);
        }
    }
    void ConstructionInput(bool scene){
        previewPart=null;previewReason=null;
        bool down=HeldClick(0);
        if(!down||!scene)EndConstruction();
        if(!scene)return;
        bool first=MayPress;
        if(build==BuildMode.Select&&first){pressed=false;PointLot();return;}
        var ray=LabRay;Vector3 contact;
        if(partBefore!=null){
            if(WholePart)return;
            var plane=new Plane(brushFace.normal,brushFace.anchor);
            if(!plane.Raycast(ray,out float dist)||dist>650)return;
            contact=ray.GetPoint(dist);
            if((contact-brushFace.anchor).sqrMagnitude>24*24)return;
            if(brushFace.soil)contact.y=Height(contact);
        }else{
            if(!FindSurface(ray,out brushFace)){
                if(first){pressed=false;LabInfo("请点选建筑、墙体或空地");}
                return;
            }
            contact=brushFace.anchor;
        }
        if(vr&&Click(2)){
            labCenter=contact;labRange=Clamp(labRange*.51f,3.6f,36);StudioMotion(0);return;
        }
        if(build==BuildMode.Select)return;
        if(first)pressed=false;
        if(brushFace.soil&&build!=BuildMode.Add){
            if(first)LabInfo("地面可添加构件，调整高度请用地形笔刷");return;
        }
        if(!first&&!down&&partBefore!=null)return;
        previewPart=StampAt(brushFace,contact);
        previewReason=CheckPart(previewPart);
        if(first&&previewReason!=null)LabInfo(previewReason);
        if((first||down&&partBefore!=null)&&previewReason==null){
            if(first)FocusSurface(brushFace);
            AddToPlan(previewPart);
            if(!down||WholePart)EndConstruction();
        }
        DrawPartPreview(previewPart);
    }
    void RotatePart(){
        int d=partDepth;partDepth=partWidth;partWidth=d;
    }
    readonly Vector3[] stampView=new Vector3[8];
    void DrawPartPreview(PartEdit e){
        int tone=previewReason!=null||build==BuildMode.Remove?coral:build==BuildMode.Add?teal:gold;
        var b=e.Box;
        for(int i=0;i<8;i++){
            var p=b.min;
            for(int k=0;k<3;k++)if((i&(1<<k))!=0)p[k]=b.max[k];
            stampView[i]=LabPoint(p);
            if(stampView[i].z<=.1f)return;
        }
        int rgb=build==BuildMode.Remove||previewReason!=null?coral:panelColors[paintKind];
        for(int k=0;k<3;k++){
            int m=1<<k,u=1<<((k+1)%3),v=1<<((k+2)%3);
            int a=cam.transform.position[k]>b.center[k]?m:0;
            ui.Shape(stampView[a],stampView[a+u],stampView[a+u+v],stampView[a+v],C(rgb,.34f));
            for(int i=0;i<8;i++)if((i&m)==0){
                var x=stampView[i];var y=stampView[i+m];
                Line(x.x,x.y,y.x,y.y,3.2f,ink,.7f);Line(x.x,x.y,y.x,y.y,1.75f,tone);
            }
        }
        Ring(pointer.x,pointer.y,5,1.5f,paper);
        string label=previewReason??(buildLabels[(int)build]+"   "+(build==BuildMode.Remove?Solids.Names[(int)brushFace.kind]:Solids.Names[(int)e.material])+
            "   "+e.size.x.ToString("0.##")+" × "+e.size.y.ToString("0.##")+" × "+e.size.z.ToString("0.##")+" m");
        float width=Max(202,Min(344,60+label.Length*8.2f));
        float tx=Clamp(pointer.x+19,241,InspectorX-width-13),ty=Clamp(pointer.y-47,94,H-139);
        Box(tx,ty,width,30,ink,.94f);Box(tx,ty,3,30,tone);Bold(label,tx+11,ty+15,13,paper);
    }
}
