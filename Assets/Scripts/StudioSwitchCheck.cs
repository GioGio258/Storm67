using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    IEnumerator StudioTransition(int next,float x,float y){
        // Match the input gate in Tap() after a fresh scene has just opened.
        float limit=Time.realtimeSinceStartup+2;
        while(Time.unscaledTime-lastChange<.177f&&Time.realtimeSinceStartup<limit)yield return null;
        loadStep=next;roundChecks=checks;roundErrors=errors;
        tapLocation=new Vector2(x,y);injectTap=true;
        yield return new WaitForEndOfFrame();yield return null;
        if(!transition)Check(false,"studio switch did not run "+next);
    }
    IEnumerator VerifyLabCamera(){
        labCenter=AtGround(arena==0?-37:-51,arena==0?107:-61)+Up(4.6f);
        labPitch=-7;labYaw=271;labRange=3.1f;StudioMotion(0);
        var where=cam.transform.position;var angle=cam.transform.rotation;float fov=cam.fieldOfView;
        var scene=district;var heights=elevations;var previous=LabSites;
        void StaticView(string step){
            Check(!transition&&pendingLab==LabAction.None&&page==Page.Studio&&scene==district&&heights==elevations,
                "same editor session "+step);
            Check((cam.transform.position-where).sqrMagnitude<.00001f&&Quaternion.Angle(angle,cam.transform.rotation)<.03f&&
                cam.fieldOfView==fov&&Abs(labRange-3.1f)<.001f,"preserve viewpoint "+step);
        }
        for(int t=0;t<labNames.Length;t++){
            yield return OpenLabTab(t);
            StaticView(labNames[t]);
            if(t==(int)LabTab.Item){
                yield return Tap(SceneX,115);
                Check(focusedBody&&labPreviewCamera&&exhibit,"preview independently of navigation");
                StaticView("preview");
            }
        }
        yield return OpenLabTab(2);
        int steps=past.Count;
        for(int i=0;i<3;i++){
            var old=LabSites;yield return Tap(507,39);StaticView("ruleset "+i);
            Check(past.Count==steps&&old!=LabSites&&System.Array.TrueForAll(old,s=>!s.post.activeSelf&&!s.glow.activeSelf)
                &&System.Array.TrueForAll(LabSites,s=>s.post.activeSelf)&&LabSites.Length==(arena==0?(labGame==Battle.Breach?10:7):(labGame==Battle.Breach?6:5)),
                "only the chosen flag markers are visible");
            Check(i==1?previous==LabSites:otherMarkers==LabSites,"reuse cached marker objects");
            if(arena==1)Check(rotundaBuilt&&LabSites[3].natural&&Distance(LabSites[3].pos,Palace(0,0,0))<1,
                "D and 2B share the rotunda");
        }
        Debug.Log($"S67_STUDIO_VIEW {SectorKey} mode={labGame} markers={LabSites.Length} tabs={labNames.Length} range={labRange} steps={steps}");
    }
    IEnumerator StudioSwitch(){
        int firstMap=Command("-strip")?1:0;
        bool firstBreach=Command("-breach");
        var nextMode=firstBreach?Battle.Conquest:Battle.Breach;
        if(loadStep!=0){checks=roundChecks;errors=roundErrors;}
        if(loadStep==0){
            Check(arena==firstMap&&Assault==firstBreach&&page==Page.Lobby,"start profile switch check");
            yield return OpenByMark();
            var p=labCenter;labCell=Corner(RoundToInt(p.x),RoundToInt(p.z));
            BrushAt(p,true);EndStroke();RefreshLand();
            labSample=elevations[labCell];
            yield return OpenLabTab(1);
            labKey=LabLotId;
            yield return Tap(InspectorX+218,356);
            Check(LotStrength()==0,"lock a single building");
            yield return OpenLabTab(2);
            labTestSite=labZone;
            EditRules("test mode",()=>{
                SetZone(140,80,40);
                working.items.Add(new StudioItem{id=0,clip=150,power=135});
                working.tickets=150;
            });
            yield return VerifyLabCamera();
            Check(labGame==nextMode&&arena==firstMap&&lab==LabTab.Zone&&ChangesPending,"change mode with unsaved edits");
            Check(CheckStudioFloor(labSample)&&painted.Count>0,"shared terrain on the same map");
            Check(LotChange(working,labKey)?.strength==0,"unsaved building lock carried into other ruleset");
            Check(LabZoneEdit(labZone)==null&&working.zones.Count==1,"conquest ranges isolated from breakthrough");
            EditRules("second zone",()=>SetZone(70,70,-1));ChangeHistory(false);
            Check(LabZoneEdit(labZone)==null&&working.zones.Count==1,"independent undo within a mode");
            ChangeHistory(true);Check(LabZoneEdit(labZone)?.wide==70,"redo restores other mode's zone");
            ChangeHistory(false);
            yield return Tap(317,36);
            Check(pendingLab==LabAction.ChangeMap,"real map changes still ask to save");
            yield return StudioTransition(2,px+117,py+60);
        }else if(loadStep==2){
            Check(Assault!=firstBreach&&arena==1-firstMap&&page==Page.Studio&&lab==LabTab.Zone,"map button preserves editor mode");
            Check(painted.Count==0&&blocks.TrueForAll(h=>!h.customLock)&&working.items.Count==1,"map changes remain independent while items are shared");
            labTestSite=labZone;
            yield return VerifyLabCamera();
            yield return Tap(507,39);
            Check(labGame==nextMode&&labZone==labTestSite,"selected zone on the second map restored");
            EditRules("new sector",()=>SetZone(75,120,-1));
            yield return StudioTransition(3,W-93,38);
        }else if(loadStep==3){
            Check(page==Page.Deploy&&playing&&arena==1-firstMap&&Assault!=firstBreach,"save and play arrives at live deployment");
            Check((firstMap==0?profile.wake:profile.strip).Length>0&&profile.rules.zones.Count==2&&ZoneChange(profile.rules,labTestSite)?.wide==75&&
                !sites[labTestSite].layered,"two modes persisted together");
            float expected=(firstBreach?265:166)*(.54f+teamSize*.023f)*1.5f;
            Check(Abs(initialTickets-expected)<.01f,"new match applies tickets "+initialTickets);
            Deploy();yield return null;
            Check(page==Page.Play&&player.Live&&player.Remaining==capacity[0]&&capacity[0]==ClipFor(profile.rules.items[0],stockItems[0]),
                "deployment receives configured magazine");
            Check(elapsed>0&&navReady&&Abs(impact[0]-stockItems[0].power*1.35f)<.001f,"modified round is running");
            Debug.Log($"S67_STUDIO map switch complete map={Location} mode={ModeName} infantry={actors.Count} tests={checks}");
            if(StudioQA)System.IO.File.Delete(StudioPath);
        }
    }
}
