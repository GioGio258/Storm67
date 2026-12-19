using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    static Vector3 testSocket,testFill,testWorld,cutSide;
    static int expectedEdits;
    static bool ShellContact(Shell h,Vector3 point,Vector3 inward,float distance){
        return h.go.GetComponent<MeshCollider>().Raycast(new Ray(point,inward),out _,distance);
    }
    void LookAtWorkshop(Vector3 p,float yawAngle,float down,float range){
        labCenter=p;labYaw=yawAngle;labPitch=down;labRange=range;
        studioTipUntil=0;StudioMotion(0);
    }
    IEnumerator TapAt(Vector3 at){
        var pt=LabPoint(at);
        Check(pt.z>0&&pt.x>228&&pt.x<InspectorX&&pt.y>84&&pt.y<H-66,"editable screen point "+pt);
        hoverPoint=new Vector2(pt.x,pt.y);
        yield return null;
        yield return Tap(pt.x,pt.y);
    }
    bool HasCell(Vector3 point,Matter expected){
        if(!field.TryGetValue(PlanTile(point),out var t))return expected==Matter.Air;
        TryCellMaterial(t,point,out var kind);return kind==expected;
    }
    IEnumerator MasonryTrial(){
        if(loadStep!=0){checks=roundChecks;errors=roundErrors;}
        if(loadStep==1){
            var h=blocks.Find(s=>StudioId(s)==labKey);
            Check(Applied&&ModifiedGame&&!profileUnreadable&&plan.Count==expectedEdits,"construction JSON reloaded");
            Check(h!=null&&h.pieces.Exists(p=>p.userPiece&&p.matter==Matter.Glass),"glass edit in active map");
            Check(!ShellContact(h,testSocket+cutSide,-cutSide,1.81f),"cut survives reloading");
            Check(ShellContact(h,testFill+cutSide,-cutSide,1.85f),"new collider in active map");
            Check(HasCell(testWorld,Matter.Timber),"district material persisted");
            Check(Physics.Raycast(testWorld+Up(2),Vector3.down,out var top,2.5f,Walls),"district collision after sector loading");
            Check(navReady&&feet[0]!=null&&playing&&page==Page.Deploy,"deployment uses authored geometry");
            Deploy();yield return null;
            Check(player.Live&&page==Page.Play,"enter game through save and play");
            var hit=new HitStats();
            h.Damage(this,testFill,.25f,1,ref hit);
            Check(hit.cells>0&&hit.material==Matter.Glass,"new glass can fracture");
            Debug.Log($"S67_CRAFT {SectorKey} edits={plan.Count} glass={hit.cells} world={testWorld} gate={testSocket}");
            System.IO.File.Delete(StudioPath);
            yield break;
        }
        yield return OpenByMark();
        yield return OpenLabTab(1);
        // Use an existing bay with room on both sides of the opening.
        // The former 12 m wide numbered house is no longer part of the map.
        bool AimAt(Shell h,float direction){
            var origin=h.origin;
            if(!h.gameFrame||h.width<6.4f||h.permanent)return false;
            var center=origin+V(0,1.27f,direction*h.depth*.5f);
            LookAtWorkshop(center,direction<0?0:180,6,5.72f);
            for(int sign=-1;sign<=1;sign+=2){
                var point=origin+V(sign*1.62f,.86f,direction*h.depth*.5f);
                var camera=cam.transform.position;
                if(!FindSurface(new Ray(camera,(point-camera).normalized),out var faceHit)||faceHit.owner!=h||
                   faceHit.axis!=2||Abs(faceHit.anchor.z-point.z)>.48f)return false;
            }
            cutSide=direction*Vector3.forward;
            return true;
        }
        labStructure=designBuildings.FindIndex(h=>AimAt(h,-1)||AimAt(h,1));
        Check(labStructure>=0,"an unobstructed editable wall can be selected on the active map");
        if(labStructure<0){labStructure=0;yield break;}
        var house=LabShell;labKey=LabLotId;
        Debug.Log($"S67_SHELL {house.label} {house.origin} W={house.width}");
        float x=InspectorX+22;
        Vector3 face=house.origin+V(-1.62f,.86f,cutSide.z*house.depth*.5f);
        hoverPoint=new Vector2(-1,-1);
        yield return Snap(SectorKey+"Wall");
        // A local cubic cut through the base of a real window.
        testSocket=face;
        Check(ShellContact(house,face+cutSide,-cutSide,1.81f),"original masonry collision");
        yield return Tap(x+174,231);
        Check(build==BuildMode.Remove,"demolish tab");
        yield return Tap(x+267,501);
        yield return Tap(x+267,501);
        Check(partDepth==100,"depth handle");
        var uv=LabPoint(face);
        hoverPoint=new Vector2(uv.x,uv.y);
        yield return null;
        yield return Snap(SectorKey+"CutMark");
        yield return TapAt(face);
        hoverPoint=new Vector2(-1,-1);
        Check(plan.Count==1&&!ShellContact(house,face+cutSide,-cutSide,1.81f),"remove a local piece");
        Check(ShellContact(house,face+cutSide+Vector3.left*.95f,-cutSide,1.81f),"adjacent masonry retained");
        yield return Snap(SectorKey+"Cut");
        yield return Tap(W-419,38);
        Check(plan.Count==0&&ShellContact(house,face+cutSide,-cutSide,1.81f),"undo recooks wall collider");
        yield return Tap(W-341,38);
        Check(plan.Count==1&&!ShellContact(house,face+cutSide,-cutSide,1.81f),"redo reopens wall");
        // Add a block on the same wall, then replace only the new piece.
        yield return Tap(x+105,232);
        yield return Tap(x+42,339);
        yield return Tap(x+35,389);
        Check(build==BuildMode.Add&&paintKind==3&&partWidth==100,"masonry preset");
        yield return Tap(x+239,542);
        yield return Tap(x+265,430);
        Check(fineParts&&partWidth==105,"five centimetre width increment");
        yield return Tap(x+239,302);
        Check(paintKind==2,"wood swatch");
        yield return TapAt(face+Vector3.right*3.24f);
        Check(plan.Count==2&&plan[1].material==Matter.Timber&&plan[1].lot==labKey,"place custom block on selected shell");
        if(plan.Count!=2)yield break;
        var plank=plan[1];testFill=plank.center;
        Check(ShellContact(house,testFill+cutSide,-cutSide,1.85f),"add collision immediately");
        hoverPoint=new Vector2(-1,-1);
        yield return Snap(SectorKey+"Addition");
        yield return Tap(x+250,230);
        yield return Tap(x+42,301);
        yield return Tap(x+225,386);
        Check(WholePart&&paintKind==0&&build==BuildMode.Replace,"whole piece glass replacement");
        yield return TapAt(testFill+cutSide*.5f);
        hoverPoint=new Vector2(-1,-1);
        Check(plan.Count==3&&house.pieces.Exists(p=>p.userPiece&&p.matter==Matter.Glass&&
            (p.p+house.origin-testFill).sqrMagnitude<.001f),"replace whole block with glass");
        yield return Snap(SectorKey+"Glazing");
        yield return Tap(x+180,231);
        yield return TapAt(testFill+cutSide*.5f);
        Check(!house.pieces.Exists(p=>p.userPiece&&p.matter==Matter.Glass),"remove one whole piece");
        yield return Tap(W-419,38);
        yield return Tap(x+33,231);
        yield return Tap(x+211,529);
        Check(plan.Count==0&&ShellContact(house,face+cutSide,-cutSide,1.81f),"per-building restore");
        yield return Tap(W-419,38);
        Check(plan.Count==3,"undo local restore");
        // An independent authored block is stored in the streamed district, not in the terrain.
        var floor=StartingLand();
        LookAtWorkshop(floor,18,59,11);
        yield return Tap(x+104,231);
        yield return Tap(x+237,305);
        yield return Tap(x+152,542);
        yield return Tap(x+35,389);
        yield return TapAt(floor);
        Check(plan.Count==4&&plan[3].lot==DistrictBrush,"free placement on ground "+floor);
        if(plan.Count!=4)yield break;
        testWorld=plan[3].center;
        Check(HasCell(testWorld,Matter.Timber),"authored tile is live");
        hoverPoint=new Vector2(-1,-1);yield return Snap(SectorKey+"Plot");
        yield return Tap(W-419,38);
        Check(!HasCell(testWorld,Matter.Timber),"undo free placement");
        yield return Tap(W-346,38);
        Check(HasCell(testWorld,Matter.Timber),"redo free placement");
        // Exercise a full page reset, checking that the result can be undone in one step.
        yield return Tap(x+142,H-113);
        yield return Tap(px+110,py+60);
        Check(plan.Count==0&&!HasCell(testWorld,Matter.Timber)&&ShellContact(house,face+cutSide,-cutSide,1.81f),"reset all parts");
        yield return Tap(W-419,38);
        Check(plan.Count==4&&HasCell(testWorld,Matter.Timber),"undo complete building reset");
        expectedEdits=plan.Count;
        yield return StudioTransition(1,W-80,39);
    }
}
