using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    static bool ClearRoadEdge67(Shell h){
        // Survey actual solids at street height, including projecting stairs
        // and trim. A room's empty courtyard is not its collision footprint.
        foreach(var b in h.pieces){
            if(!b.solid)continue;
            Vector3 p=h.origin+b.p,extent=b.s*.5f;
            // The route raster has one-metre, centre-sampled cells. Only a
            // positive overlap enters the lane. A shared boundary has no area.
            for(int x=FloorToInt(p.x-extent.x-.5f)+1;x<CeilToInt(p.x+extent.x+.5f);x++)
                for(int z=FloorToInt(p.z-extent.z-.5f)+1;z<CeilToInt(p.z+extent.z+.5f);z++){
                    if(!RoadAt(x,z))continue;
                    float grade=Soil(x,z);
                    if(p.y+extent.y<=grade+.08f||p.y-extent.y>=grade+3.7f)continue;
                    Debug.Log($"S67_SETBACK {h.label} solid={p} extent={extent} lane={x},{z} grade={grade}");
                    return false;
                }
        }
        return true;
    }
    // Independent samples of the marked line on the user's 1 m plan.
    // Use both the grid and the actual vehicles; a clear texture alone
    // would not detect a projecting collision mesh on the bend.
    static Vector3[] NorthRoute67()=>new[]{
        XZ(50,156.1f),XZ(60,158),XZ(70,159.7f),XZ(80,160.35f),XZ(100,160),
        XZ(120,159.7f),XZ(140,159.55f),XZ(150,159.55f),XZ(160,158.6f),
        XZ(170,154.47f),XZ(180,147.1f),XZ(185,142.2f),XZ(189,137),
        XZ(192.1f,131),XZ(194.4f,125),XZ(196.1f,116),XZ(197.1f,108)
    };
    void NorthGridCheck67(){
        var route=NorthRoute67();
        int missing=0,stray=0,open=0,covered=0;
        for(int z=108;z<=250;z++)for(int x=50;x<=240;x++){
            var p=XZ(x,z);
            float d=1e8f;
            for(int i=1;i<route.Length;i++){
                var a=route[i-1];var v=route[i]-a;
                var close=a+v*Clamp01(Vector3.Dot(p-a,v)/v.sqrMagnitude);
                d=Min(d,(p-close).sqrMagnitude);
            }
            bool road=RoadAt(x,z);
            if(road){
                open++;
                if(d>(z<118?69f:32f))stray++;
            }else if(d<5.2f)missing++;
            if(InFootprint(sites[Assault?2:1],p)||SitePalaceAt(x,z,1.45f)){
                int k=3*Corner(x,z);
                if(road||albedo[k+1]-albedo[k]<40)covered++;
            }
        }
        Check(open>0&&missing==0&&stray==0,"one marked lane, no branch or gaps "+missing+"/"+stray);
        Check(covered==0,"grass beneath wings and across B courtyard "+covered);
        Debug.Log($"S67_NORTH_GRID road={open} missing={missing} extra={stray} notGrass={covered}");
    }
    IEnumerator StreetCheck(){
        if(arena==0)NorthGridCheck67();
        int checkedLots=0;
        foreach(var h in blocks){
            Check(ClearRoadEdge67(h),"setback "+h.label+" "+h.origin);
            checkedLots++;
        }
        foreach(var box in barriers)if(box.style==1&&!box.span){
            Check(RoadFree(box.origin,3.24f,1.46f),"road clear of cargo "+box.origin);
            checkedLots++;
        }
        foreach(var s in shelters)if(!Drain(s.site)){
            bool axial=Abs(s.axis.z)>.5f;
            Check(RoadFree(s.point,axial?2.01f:.57f,axial?.57f:2.01f),"road clear of cover "+s.point);
            checkedLots++;
        }
        var source=arena==0?XZ(-108,-96):XZ(-143,-25);
        Check(!blocks.Exists(h=>h.label.StartsWith("观测站 ")),"no numbered stations at relocated or old lots");
        var a=arena==0?XZ(-112,-87):XZ(-166,-60);
        var b=arena==0?XZ(-92,-107):XZ(-126,-7);
        var dir=(b-a).normalized;
        int samples=0;
        for(int j=0;j<=24;j++){
            var pos=Vector3.Lerp(a,b,j/24f);
            pos.y=Height(pos);
            var colliders=Physics.OverlapBox(pos+Up(1.43f),V(1.56f,1.06f,1.21f),Y(Heading(dir)),Scenery&~(1<<15),QueryTriggerInteraction.Ignore);
            if(colliders.Length>0)Debug.Log("S67_STREET obstruction "+pos+" "+colliders[0].name);
            if(colliders.Length==0)samples++;
        }
        Check(samples==25,"free vehicle corridor "+samples+"/25");
        Debug.Log($"S67_STREET {SectorKey} lots={checkedLots} samples={samples} mode={mode} original={source}");
        yield return OpenByMark();
        yield return OpenLabTab(1);
        labYaw=arena==0?53:234;labRange=arena==0?60:59;
        labCenter=AtGround(source.x,source.z)+Up(2.43f);
        labPitch=43;StudioMotion(0);
        hoverPoint=new Vector2(-1,-1);
        yield return Snap(SectorKey+"Junction");
    }
}
