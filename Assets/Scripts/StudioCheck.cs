using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    static int labCell,labSample,labSampleBase,labTestSite;
    static string labKey;
    IEnumerator OpenByMark(){
        yield return Tap(W-45,47);
        Check(page==Page.Lobby,"first mark does not reveal the editor");
        yield return Tap(W-45,47);yield return Tap(W-45,47);
        Check(page==Page.Studio&&!playing&&lab==LabTab.Terrain,"hidden editor from title screen");
    }
    IEnumerator OpenLabTab(int tab){
        yield return Tap(116,178+56*tab);
        Check(lab==(LabTab)tab,"open "+labNames[tab]);
    }
    bool CheckStudioFloor(int expected){
        int x=labCell%TerrainSize-Center,z=labCell/TerrainSize-Center;
        var start=XZ(x,z)+Up(150);
        return elevations[labCell]==expected&&undisturbed[labCell]==expected&&
            Physics.Raycast(start,Vector3.down,out var hit,260,1<<15)&&Abs(hit.point.y-expected*.01f)<.017f;
    }
    void CheckStudioGestures(Shell primary){
        int first=designBuildings.IndexOf(primary);
        int second=designBuildings.FindIndex(h=>h!=primary&&(!h.permanent||h.customLock));
        var pivot=primary.bounds.center;
        var pixel=LabPoint(pivot);
        selectOrigin=new Vector2(pixel.x-12,pixel.y-12);selectEnd=new Vector2(pixel.x+12,pixel.y+12);
        selectStroke=StudioSelect.Box;
        Check(InSelectShape(primary.bounds),"screen rectangle intersects real building");
        selectOrigin=new Vector2(pixel.x,pixel.y);selectEnd=selectOrigin+Vector2.right*12;
        selectStroke=StudioSelect.Circle;
        Check(InSelectShape(primary.bounds),"screen circle contains real building");
        selectPath.Clear();
        selectPath.Add(PickPoint(selectOrigin-new Vector2(12,12)));
        selectPath.Add(PickPoint(selectOrigin+new Vector2(12,-12)));
        selectPath.Add(PickPoint(selectOrigin+new Vector2(12,12)));
        selectPath.Add(PickPoint(selectOrigin+new Vector2(-12,12)));
        selectStroke=StudioSelect.Lasso;
        Check(InSelectShape(primary.bounds),"drawn lasso contains real building");
        ClearStudioSelection();
        if(first>=0&&second>=0){
            studioSelection.Add(first);studioSelection.Add(second);
            int steps=past.Count;SetLot(50);
            Check(past.Count==steps+1&&LotChange(working,StudioId(primary))?.strength==50&&
                LotChange(working,StudioId(designBuildings[second]))?.strength==50,"batch strength saves both in one undo step");
            ChangeHistory(false);
            Check(LotChange(working,StudioId(primary))?.strength==200&&
                LotChange(working,StudioId(designBuildings[second]))==null,"one undo restores both buildings");
        }
        ClearStudioSelection();
        var before=cam.transform.rotation;var after=Quaternion.Euler(24,38,0);
        var camera=cam.transform.position;var offset=V(.12f,.012f,-1);
        var center=StudioOrbitCenter(pivot,camera,before,after,offset,labRange);
        var orbited=center+after*offset*labRange;
        var originalRay=Quaternion.Inverse(before)*(pivot-camera);
        Check((Quaternion.Inverse(after)*(pivot-orbited)-originalRay).magnitude<.001f,
            "orbit preserves the clicked world point under the cursor");
    }
    static float labDefaultResistance;
    IEnumerator StudioCheck(){
        if(loadStep!=0){checks=roundChecks;errors=roundErrors;}
        if(loadStep==1){
            var z=sites[labTestSite];var spec=stockItems[0];var h=blocks.Find(b=>StudioId(b)==labKey);
            Check(!profileUnreadable&&Applied&&ModifiedGame,"active changes read from JSON");
            Check(CheckStudioFloor(labSample),"edited surface and MeshCollider after reload");
            Check(h!=null&&h.hardnessScale==2&&h.resistance>.24f,"selected building is strengthened");
            Check(blocks.Exists(b=>StudioId(b)!=labKey&&b.hardnessScale==1),"changes scoped to one building");
            Check(Abs(impact[0]-spec.power*1.5f)<.001f&&capacity[0]==ClipFor(profile.rules.items[0],spec)&&
                lenses[0].hip<stockLenses[0].hip,"in-game item table and spread are live");
            var data=layout.points[labTestSite];
            bool matches=true;
            for(int n=0;n<data.outline.Length;n+=2)
                matches&=Abs(data.outline[n]-data.x-(originalLines[labTestSite][n]-data.x)*1.5f)<.0001f;
            Check(matches&&z.layered&&z.tolerance==5&&InFlag(z,z.pos+Up(4.99f))&&!InFlag(z,z.pos+Up(5.01f)),
                "extended site outline and selected elevation threshold");
            bool gained=false;
            for(int x=-58;x<59&&!gained;x++)for(int j=-53;j<=53&&!gained;j++){
                var p=z.pos+XZ(x,j);
                if(!InFootprint(z,p))continue;
                var raw=data.outline;data.outline=originalLines[labTestSite];
                gained=!InFootprint(z,p);
                data.outline=raw;
            }
            Check(gained,"new vertices change capture eligibility in play");
            Check(dustGain==.5f&&rigFactor==1.5f&&pathSpan==1.25f&&
                fleet.TrueForAll(r=>Abs(r.max-armor[r.type]*1.5f)<.002f),"particles, AI and vehicles adopt saved values");
            var tank=fleet.Find(r=>r.Heavy);var plane=fleet.Find(r=>r.Wing);
            Check(tank!=null&&Abs(tank.mainScale-1.6f)<.001f&&Abs(tank.period-1.77f)<.001f&&
                tank.coolScale==2&&plane!=null&&Abs(plane.auxScale-1.4f)<.001f&&
                fleet.TrueForAll(r=>!r.Boat||r.auxScale==1),"vehicle-specific overrides survive reloading");
            if(tank!=null){
                tank.heat=.5f;tank.cooldown=0;Vent(tank,.25f);
                Check(Abs(tank.heat-(.5f-.5f*BurstCooling))<.001f,"applied vehicle cooling reaches simulation");
            }
            Check(feet[labTestSite][Nearest(SiteAt(labTestSite))]<INF,"navigation rebuilt with profile");
            Debug.Log($"S67_STUDIO loaded {SectorKey} site={z.id} h={z.tolerance} factor={h?.hardnessScale} cells={profile.wake.Length/2+profile.strip.Length/2}");
            yield return OpenByMark();
            yield return Tap(620,39);
            Check(!working.enabled&&ChangesPending,"disable without deleting");
            yield return Tap(W-209,38);
            Check(!ChangesPending&&!profile.rules.enabled,"replaced local profile in place");
            loadStep=2;roundChecks=checks;roundErrors=errors;
            tapLocation=new Vector2(95,H-26);injectTap=true;
            yield return new WaitForEndOfFrame();yield return null;
            if(!transition)Check(false,"return and reload after disable");
            yield break;
        }
        if(loadStep==2){
            Check(!Applied&&CheckStudioFloor(labSampleBase),"stock terrain and physics when switched off");
            Check(impact[0]==stockItems[0].power&&lenses[0].hip==stockLenses[0].hip&&fleet.TrueForAll(r=>r.max==armor[r.type]),"global tables and lenses restored after reload");
            Check(sites[labTestSite].layered==sites[labTestSite].natural&&
                blocks.Exists(h=>StudioId(h)==labKey&&h.hardnessScale==1&&!h.customLock&&Abs(h.resistance-labDefaultResistance)<.0001f)&&!ModifiedGame,"building and site defaults restored");
            yield return OpenByMark();
            Check(!working.enabled&&painted.Count>0&&CheckStudioFloor(labSample),"disabled changes still editable");
            yield return Tap(InspectorX+157,H-111);
            Check(pendingLab==LabAction.Reset,"per-page reset asks first");
            yield return Tap(px+121,py+62);
            Check(painted.Count==0&&working.items.Count==1&&working.rides.Count==2&&working.zones.Count==1&&working.lots.Count==1,
                "reset only cleared active page");
            yield return Tap(W-419,39);
            Check(CheckStudioFloor(labSample)&&painted.Count>0,"undo after terrain reset");
            Check(File.Exists(StudioPath)&&!File.Exists(StudioPath+".tmp"),"atomic save leaves one file");
            File.Delete(StudioPath);
            Debug.Log($"S67_STUDIO complete {SectorKey} {mode} base={labSampleBase} new={labSample} passed={checks-errors}/{checks}");
            yield break;
        }
        yield return OpenByMark();
        if(page!=Page.Studio)yield break;
        float xAnchor=InspectorX+22;
        var spot=LabPoint(labCenter);
        hoverPoint=new Vector2(spot.x,spot.y);
        yield return null;
        Check(showBrush&&!GroundLocked(RoundToInt(hoverLand.x),RoundToInt(hoverLand.z)),"editable visible spawn "+hoverLand);
        Check(GroundLocked(315,242)&&GroundLocked(RoundToInt(HQ(0).x),RoundToInt(HQ(0).z)),"edges and spawn floor reserved");
        yield return Snap(SectorKey+"Studio");
        int x0=RoundToInt(hoverLand.x),z0=RoundToInt(hoverLand.z);
        labCell=Corner(x0,z0);labSampleBase=elevations[labCell];
        yield return Tap(spot.x,spot.y);
        labSample=elevations[labCell];
        Check(labSample>labSampleBase&&CheckStudioFloor(labSample)&&painted.Count>10,"raise actual mesh and floor "+labSampleBase+" to "+labSample);
        yield return Tap(W-421,37);Check(CheckStudioFloor(labSampleBase)&&painted.Count==0,"undo gesture");
        yield return Tap(W-347,37);Check(CheckStudioFloor(labSample),"redo gesture");
        int count=painted.Count;
        for(int i=1;i<5;i++){
            int revision=currentAction;
            yield return Tap(xAnchor+(i<3?i*96:(i-3)*144)+42,i<3?212:252);
            Check(brushType==i,"brush "+brushNames[i]);
            yield return Tap(spot.x,spot.y);
            if(currentAction!=revision)yield return Tap(W-419,37);
            Check(painted.Count==count&&CheckStudioFloor(labSample),"reversible "+brushNames[i]);
        }
        studioTipUntil=0;brushType=0;
        var peak=AtGround(x0,z0);
        for(int i=0;i<8;i++)BrushAt(peak,i==0);
        RefreshLand();EndStroke();
        Check(elevations[labCell]>labSample+60,"repeat brush into raised terrain");
        yield return Snap(SectorKey+"Terrain");
        ChangeHistory(false);
        Check(CheckStudioFloor(labSample),"drag stroke is one undo step");
        yield return OpenLabTab(1);RestoreLabView();
        hoverPoint=new Vector2(-1,-1);
        var h0=LabShell;
        labKey=StudioId(h0);labDefaultResistance=h0.resistance;
        Check(!LabReadOnly&&h0!=null&&blocks.Contains(h0),"focus an editable building "+labKey);
        var pick=LabPoint(h0.bounds.center);
        yield return Tap(pick.x,pick.y);
        Check(LabLotId==labKey,"select a building in world space");
        yield return Tap(xAnchor+239,476);
        Check(LotStrength()==200&&working.lots.Count==1,"individual building override");
        CheckStudioGestures(h0);
        studioTipUntil=0;
        yield return Snap(SectorKey+"Builder");
        yield return OpenLabTab(2);RestoreLabView();
        labTestSite=labZone;
        float At(int value,int min,int max)=>xAnchor+37+209*(value-min)/(float)(max-min);
        yield return Tap(At(150,40,200),325);
        yield return Tap(xAnchor+239,456);
        yield return Tap(At(50,10,180),524);
        var point=ZoneChange(working,labZone);
        Check(point!=null&&point.wide==150&&point.deep==100&&point.level==50,"edit flag size and height");
        yield return Snap(SectorKey+"Zone");
        yield return OpenLabTab(3);
        yield return Tap(SceneX,115);
        Check(focusedBody&&labPreviewTexture&&labPreviewCamera,"independent equipment preview");
        yield return Tap(At(150,10,300),251);
        yield return Tap(At(150,25,300),358);
        yield return Tap(At(75,10,250),464);
        Check(working.items.Count==1&&working.items[0].power==150&&working.items[0].clip==150&&
            working.items[0].hip==75,"per-item changes from sliders");
        yield return Snap(SectorKey+"Params");
        yield return Tap(169,H-228);
        Check(labItem==1&&exhibit,"view second item in the model inspector");
        for(int n=0;n<FirearmCount;n++){
            yield return Tap(77+(n%2)*92,H-228+(n/2)*26);
            Check(!labVehicle&&labItem==n&&exhibit&&tourParts>0,"inspect "+ItemLabel(n));
            StudioMotion(0);
            float left=W,right=0,top=H,bottom=0;
            for(int j=0;j<displayCenters.Length;j++){
                for(int corner=0;corner<8;corner++){
                    var ext=displayHalf[j];
                    var v=V((corner&1)==0?-ext.x:ext.x,(corner&2)==0?-ext.y:ext.y,(corner&4)==0?-ext.z:ext.z);
                    var world=exhibit.TransformPoint(exhibitPivot+displayCenters[j]+v);
                    var p=ModelPreviewPoint(world);
                    left=Min(left,p.x);right=Max(right,p.x);top=Min(top,p.y);bottom=Max(bottom,p.y);
                }
            }
            Check(left>227&&right<InspectorX-4&&top>85&&bottom<H-110,"fit "+n+" x="+left+".."+right+" y="+top+".."+bottom);
            if(n==3)yield return Snap(SectorKey+"Fit");
        }
        yield return Tap(166,H-260);
        Check(labVehicle&&labType==0&&exhibit,"vehicle tab and 3D model");
        for(int n=0;n<vehicles.Length;n++){
            yield return Tap(77+(n%2)*92,H-219+(n/2)*48);
            Check(labVehicle&&labType==n&&exhibit&&tourParts>0,"inspect "+vehicles[n]);
            if(n==1){
                yield return Tap(At(160,10,300),252);
                yield return Tap(At(75,25,250),426);
                yield return Tap(At(200,25,300),484);
                yield return Snap(SectorKey+"RideEdit");
            }
            if(n==WingIndex){
                yield return Tap(At(140,10,300),368);
                yield return Snap(SectorKey+"JetEdit");
            }
        }
        Check(working.rides.Count==2&&working.rides[0].first==160&&working.rides[0].cooling==200&&
            working.rides[1].crew==140&&working.rides[1].key==4,"independent vehicle and fixed wing profiles");
        yield return OpenLabTab(4);
        yield return Tap(At(150,25,300),294);
        yield return Tap(At(125,20,170),354);
        yield return Tap(At(50,0,200),414);
        Check(working.endurance==150&&working.spacing==125&&working.haze==50,"rules page values");
        yield return Snap(SectorKey+"Rules");
        yield return Tap(84,H-29);
        Check(pendingLab==LabAction.Lobby&&ChangesPending,"dirty exit prompts before discard");
        yield return Snap(SectorKey+"Unsaved");
        yield return Tap(px-162,py+64);
        Check(pendingLab==LabAction.None&&ChangesPending,"keep unsaved work");
        yield return Tap(W-226,40);
        Check(!ChangesPending&&!profileUnreadable&&File.Exists(StudioPath),"persist design in test directory");
        var bad=CopyStudio(profile);bad.rules.haze=922;
        Check(!ValidStudio(bad)&&ValidStudio(profile),"reject invalid settings");
        Debug.Log($"S67_STUDIO saved {SectorKey} {mode} vertices={painted.Count} steps={past.Count} lots={designBuildings.Count}");
        if(errors!=0&&profile.rules.items.Count==0)yield break;
        loadStep=1;roundChecks=checks;roundErrors=errors;
        tapLocation=new Vector2(W-90,36);injectTap=true;
        yield return new WaitForEndOfFrame();yield return null;
        if(!transition)Check(false,"save and play leaves studio");
    }
}
