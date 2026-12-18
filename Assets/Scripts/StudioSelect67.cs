using System.Collections.Generic;
using UnityEngine;
using N2=System.Numerics.Vector2;
using static UnityEngine.Mathf;

public partial class Frontline
{
    enum StudioSelect { Point, Box, Circle, Lasso }
    StudioSelect studioSelect,selectStroke;
    bool studioSelecting;
    Vector2 selectOrigin,selectEnd;
    readonly List<N2> selectPath=new List<N2>(128);
    static N2 PickPoint(Vector2 p)=>new N2(p.x,p.y);
    readonly HashSet<int> studioSelection=new HashSet<int>();
    bool AddSelection=>Held(KeyCode.LeftShift)||Held(KeyCode.RightShift);
    bool CancelStudioSelection(){
        if(!studioSelecting)return false;
        studioSelecting=false;selectPath.Clear();return true;
    }
    void ClearStudioSelection(){CancelStudioSelection();studioSelection.Clear();}
    bool SelectionEditable(){
        foreach(int n in studioSelection)if(!designBuildings[n].permanent||designBuildings[n].customLock)return true;
        return false;
    }
    bool InSelectShape(Bounds bounds){
        var center=LabPoint(bounds.center);
        if(center.z<=.1f)return false;
        if(selectStroke!=StudioSelect.Box)
            return DesktopRules67.InSelection(selectStroke==StudioSelect.Circle,PickPoint(selectOrigin),PickPoint(selectEnd),selectPath,PickPoint(center));
        Vector2 lo=new Vector2(float.PositiveInfinity,float.PositiveInfinity),hi=-lo;
        for(int j=0;j<8;j++){
            var d=bounds.extents;
            var p=LabPoint(bounds.center+new Vector3((j&1)==0?-d.x:d.x,(j&2)==0?-d.y:d.y,(j&4)==0?-d.z:d.z));
            if(p.z<=.1f)continue;
            lo=Vector2.Min(lo,p);hi=Vector2.Max(hi,p);
        }
        return hi.x>=Min(selectOrigin.x,selectEnd.x)&&lo.x<=Max(selectOrigin.x,selectEnd.x)&&
               hi.y>=Min(selectOrigin.y,selectEnd.y)&&lo.y<=Max(selectOrigin.y,selectEnd.y);
    }
    void FinishStudioSelection(){
        if((selectEnd-selectOrigin).sqrMagnitude<16&&selectPath.Count<3){
            if(!AddSelection&&!StudioCtrl)PointLot();
            CancelStudioSelection();return;
        }
        bool subtract=StudioCtrl;
        if(!subtract&&!AddSelection)studioSelection.Clear();
        for(int i=0;i<designBuildings.Count;i++)if(InSelectShape(designBuildings[i].bounds)){
            if(subtract)studioSelection.Remove(i);
            else studioSelection.Add(i);
        }
        if(studioSelection.Count>0){
            if(!studioSelection.Contains(labStructure))
                for(int i=0;i<designBuildings.Count;i++)
                    if(studioSelection.Contains(i)){labStructure=i;break;}
            sectionKey=null;
        }
        LabInfo("已选择 "+studioSelection.Count+" 座建筑");
        CancelStudioSelection();
    }
    bool StudioSelectInput(bool scene){
        if(vr||build!=BuildMode.Select||pendingLab!=LabAction.None){CancelStudioSelection();return false;}
        if(!studioSelecting){
            if(!scene||!MayPress||studioSelect==StudioSelect.Point)return false;
            selectStroke=studioSelect;studioSelecting=true;
            selectOrigin=selectEnd=pointer;selectPath.Clear();selectPath.Add(PickPoint(pointer));
            pressed=false;
            if(exam){CancelStudioSelection();return false;}
        }
        selectEnd=new Vector2(Clamp(pointer.x,228,InspectorX-10),Clamp(pointer.y,84,H-66));
        if(selectStroke==StudioSelect.Lasso&&
            (PickPoint(selectEnd)-selectPath[selectPath.Count-1]).LengthSquared()>=9){
            // Bound long gestures without losing the rest of the drawn contour.
            if(selectPath.Count>=768)for(int j=selectPath.Count-2;j>0;j-=2)selectPath.RemoveAt(j);
            selectPath.Add(PickPoint(selectEnd));
        }
        if(!HeldClick(0)){FinishStudioSelection();return true;}
        if(selectStroke==StudioSelect.Box){
            float x=Min(selectOrigin.x,selectEnd.x),y=Min(selectOrigin.y,selectEnd.y);
            float r=Max(selectOrigin.x,selectEnd.x),b=Max(selectOrigin.y,selectEnd.y);
            Box(x,y,r-x,b-y,teal,.1f);
            Line(x,y,r,y,1.5f,teal);Line(r,y,r,b,1.5f,teal);
            Line(r,b,x,b,1.5f,teal);Line(x,b,x,y,1.5f,teal);
        }else if(selectStroke==StudioSelect.Circle)
            Ring(selectOrigin.x,selectOrigin.y,(selectEnd-selectOrigin).magnitude,1.5f,teal);
        else{
            for(int j=1;j<selectPath.Count;j++){
                var a=selectPath[j-1];var b=selectPath[j];
                Line(a.X,a.Y,b.X,b.Y,1.5f,teal);
            }
            var c=selectPath[selectPath.Count-1];
            Line(c.X,c.Y,selectOrigin.x,selectOrigin.y,1.5f,teal,.5f);
        }
        return true;
    }
    void BatchOutlines(){
        if(studioSelection.Count==0){if(sectionKey!=null||LabShell!=null)LotOutline();return;}
        foreach(int n in studioSelection){
            var h=designBuildings[n];
            LotOutline(h.bounds,h.permanent&&!h.customLock?gold:teal);
        }
    }
    void StudioSelectTools(float x){
        string[] shortcuts={"点选","矩形 B","圆形 C","套索 L"};
        for(int j=0;j<4;j++)if(LabButton(shortcuts[j],x+j*72,550,67,30,(int)studioSelect==j)){
            CancelStudioSelection();studioSelect=(StudioSelect)j;
        }
        Text("Shift 加选    ·    Ctrl 减选",x,603,13,muted);
    }
}
