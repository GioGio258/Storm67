using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    bool RoadFree(Vector3 at,float w,float d){
        for(int u=RoundToInt(at.x-w);u<=RoundToInt(at.x+w);u++)
            for(int v=RoundToInt(at.z-d);v<=RoundToInt(at.z+d);v++)
                if(RoadAt(u,v))return false;
        return true;
    }
    IEnumerator StreetCheck(){
        int checkedLots=0;
        foreach(var h in blocks){
            if(h.style==4&&System.Array.Exists(watchposts,p=>p==h)&&Drain(System.Array.IndexOf(watchposts,h)))continue;
            float w=h.style==4?2.825f:h.style==0?8:arena==0?7:8;
            float d=h.style==4?2.51f:h.style==0?8:arena==0?7:2;
            Check(RoadFree(h.origin,w,d),"setback "+h.label+" "+h.origin);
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
        int k=arena==0?3:0;
        var station=blocks[k];
        var source=arena==0?XZ(-108,-96):XZ(-143,-25);
        Check(Flat(ParcelHome(station)-source).magnitude<.05f&&Distance(station.origin,source)>16&&
            StudioId(station)==(arena==0?"lot.-1080.-960.137.137":"lot.-1430.-250.137.137"),"strength records follow relocated station");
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
        Debug.Log($"S67_STREET {SectorKey} lots={checkedLots} samples={samples} mode={mode} original={source} moved={station.origin}");
        yield return OpenByMark();
        yield return OpenLabTab(1);
        labStructure=designBuildings.IndexOf(station);
        FrameLot();labYaw=arena==0?53:234;labRange=arena==0?60:59;
        labCenter=Vector3.Lerp(station.origin,AtGround(source.x,source.z),.36f)+Up(2.43f);
        labPitch=43;StudioMotion(0);
        hoverPoint=new Vector2(-1,-1);
        yield return Snap(SectorKey+"Junction");
    }
}
