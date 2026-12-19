using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    static Vector3 labSeam,labTower,labStreet;
    static ushort towerShade;
    PartEdit CityBrush(Vector3 center,Vector3 extent,Matter ink,BuildMode operation=BuildMode.Add){
        return new PartEdit{center=center,size=extent,lot=DistrictBrush,map=arena,action=operation,material=ink};
    }
    void TrialEdit(PartEdit edit){
        var before=plan.ToArray();plan.Add(edit);RefreshParts(new[]{edit});
        Remember(new StudioStep{title="街区测试",oldPlan=before,newPlan=plan.ToArray()});
    }
    Vector3 FindBoundary(){
        for(int x=-208;x<240;x+=16)for(int z=-180;z<201;z+=7){
            var p=AtGround(x,z);
            if(Height(p)<-1.1f||RoadAt(x,z)||Foundation(p,2)||BridgeFoot(x,z)||UpperLane(p))continue;
            p.y=Round(p.y*4)*.25f+1.5f;
            if(!Physics.CheckBox(p,V(2,1.32f,1.31f),Quaternion.identity,Walls))return p;
        }
        return default;
    }
    bool Exterior(out Vector3 position){
        foreach(var t in field.Values){
            if(t.type!=0||t.origin.y>=24||t.runs.Length<750||!t.collider)continue;
            var raw=t.runs;
            for(int k=0;k<raw.Length;k+=36){
                int index=(raw[k]<<12)+(raw[k+1]<<6)+raw[k+2];
                var p=t.origin+CubeCenter(index);
                if(p.y<Soil(p.x,p.z)+2||p.y>17||Abs(p.x)>265||Abs(p.z)>210||BridgeFoot(p.x,p.z)||UpperLane(p))continue;
                if(Physics.Raycast(p-Vector3.forward*6,Vector3.forward,out var hit,6.3f,Scenery)&&hit.collider==t.collider&&
                   hit.normal.z<-.95f&&Abs(hit.point.z-p.z)<.24f){
                    position=hit.point;return true;
                }
            }
        }
        position=default;return false;
    }
    bool ColorAt(Vector3 point,out ushort shade){
        shade=0;
        if(!field.TryGetValue(PlanTile(point),out var t))return false;
        OpenTile(t);
        var c=Vector3Int.FloorToInt((point-t.origin)*4);
        shade=t.grid[CityCell(c)];return true;
    }

    void TestCityPartData(){
        Check(HasCell(labSeam+Vector3.right*.4f,Matter.Steel)&&HasCell(labSeam-Vector3.right*.4f,Matter.Steel),"steel addition on both sides of 16m seam");
        Check(Physics.Raycast(labSeam+Up(2),Vector3.down,out _,2.25f,Walls),"rebuilt district collider");
        Check(HasCell(labStreet,Matter.Air),"removed original facade cell");
        if(labTower!=default)Check(HasCell(labTower,Matter.Glass),"modified high rise");
    }
    IEnumerator CityTrial(){
        if(loadStep==1){
            checks=roundChecks;errors=roundErrors;
            Check(Applied&&ModifiedGame&&plan.Count==(labTower==default?4:5),"district edits read from save");
            CommitSectors(true);Physics.SyncTransforms();
            TestCityPartData();
            Check(HasCell(labSeam+V(0,-1,1),Matter.Timber)&&HasCell(labSeam+V(0,.5f,1),Matter.Air),
                "loading the saved cut drops the cap and preserves the foot");
            Check(playing&&navReady&&page==Page.Deploy,"district available at deployment");
            Debug.Log($"S67_CITY {SectorKey} seam={labSeam} building={labStreet} high={labTower} edits={plan.Count}");
            System.IO.File.Delete(StudioPath);
            yield break;
        }
        yield return OpenByMark();
        yield return OpenLabTab(1);
        labSeam=FindBoundary();
        Check(labSeam!=default,"two adjacent tiles available "+labSeam);
        if(labSeam==default)yield break;
        // A grounded pier straddling two 16 m districts. Leave a separate
        // cap, then remove its footing before saving the design.
        TrialEdit(CityBrush(labSeam-Up(.75f),V(2,2.5f,1),Matter.Steel));
        Check(HasCell(labSeam-Vector3.right*.4f,Matter.Steel)&&HasCell(labSeam+Vector3.right*.4f,Matter.Steel),"cross-tile preview");
        ChangeHistory(false);
        Check(!HasCell(labSeam+Vector3.right*.4f,Matter.Steel)&&!HasCell(labSeam-Vector3.right*.4f,Matter.Steel),"undo across chunk seam");
        ChangeHistory(true);
        bool found=Exterior(out var face);
        Check(found,"original exterior available "+face);
        if(!found)yield break;
        labStreet=face+Vector3.forward*.125f;
        Check(ColorAt(labStreet,out var shade)&&shade!=0,"street material "+shade);
        TrialEdit(CityBrush(face+Vector3.forward*.25f,Vector3.one*.5f,Matter.Masonry,BuildMode.Remove));
        Check(HasCell(labStreet,Matter.Air),"make half-metre recess");
        ChangeHistory(false);
        Check(ColorAt(labStreet,out var restored)&&restored==shade,"exact street colour after undo");
        ChangeHistory(true);
        labTower=default;
        foreach(var t in highBlocks.Values){
            if(t.full<120||t.origin.y>145||Abs(t.center.x)>251||Abs(t.center.z)>190)continue;
            var volume=UnpackTower(t);
            int cell=System.Array.FindIndex(volume,c=>c!=0&&c!=PanelCode(Matter.Glass));
            if(cell<0)continue;
            var place=t.origin+CubeCenter(cell)*2;
            if(place.y>=199)continue;
            labTower=place;towerShade=volume[cell];break;
        }
        if(arena==1)Check(labTower!=default,"Vegas upper storey data");
        if(labTower!=default){
            TrialEdit(CityBrush(labTower,Vector3.one*.5f,Matter.Glass,BuildMode.Replace));
            Check(HasCell(labTower,Matter.Glass),"replace upper wall "+labTower);
            ChangeHistory(false);
            Check(ColorAt(labTower,out var was)&&was==towerShade,"restore original tower colour "+was+" / "+towerShade);
            ChangeHistory(true);
            var slot=field[PlanTile(labTower)];
            int n=0;
            foreach(var t in field.Values)if(t!=slot&&t.runs.Length>0){OpenTile(t);if(++n>32)break;}
            Check(slot.grid==null,"evict modified grid");
        }
        TestCityPartData();
        TrialEdit(CityBrush(labSeam+V(0,-.25f,1),V(1,2.5f,.5f),Matter.Timber));
        TrialEdit(CityBrush(labSeam+V(0,-.25f,1),V(1,.5f,.5f),Matter.Timber,BuildMode.Remove));
        Check(HasCell(labSeam+V(0,.5f,1),Matter.Timber),"unseated top is editable in studio");
        yield return StudioTransition(1,W-80,39);
    }
}
