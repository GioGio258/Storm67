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
    IEnumerator StudioSwitch(){
        if(loadStep!=0){checks=roundChecks;errors=roundErrors;}
        if(loadStep==0){
            Check(arena==0&&!Assault&&page==Page.Lobby,"start profile switch check");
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
            yield return Tap(507,39);
            Check(pendingLab==LabAction.ChangeMode,"switch with unsaved design");
            yield return StudioTransition(1,px+117,py+60);
        }else if(loadStep==1){
            Check(Assault&&arena==0&&page==Page.Studio&&lab==LabTab.Zone,"return to current tab after changing mode");
            Check(CheckStudioFloor(labSample)&&painted.Count>0,"shared terrain on the same map");
            Check(blocks.Exists(h=>StudioId(h)==labKey&&h.customLock&&h.permanent),"building lock carried into breach");
            Check(ZoneChange(working,labTestSite)==null&&working.zones.Count==1,"conquest edits isolated from breakthrough");
            var h0=blocks.Find(h=>StudioId(h)==labKey);var hit=new HitStats();
            if(h0!=null)h0.Damage(this,h0.bounds.center,15,15,ref hit);
            Check(hit.cells==0&&h0!=null&&!h0.damaged,"locked shell ignores damage in the runtime");
            yield return StudioTransition(2,317,36);
        }else if(loadStep==2){
            Check(Assault&&arena==1&&page==Page.Studio&&lab==LabTab.Zone,"map button preserves editor mode");
            Check(painted.Count==0&&blocks.TrueForAll(h=>!h.customLock)&&working.items.Count==1,"map changes remain independent while items are shared");
            EditRules("new sector",()=>SetZone(75,120,-1));
            yield return StudioTransition(3,W-93,38);
        }else if(loadStep==3){
            Check(page==Page.Deploy&&playing&&arena==1&&Assault,"save and play arrives at live deployment");
            Check(profile.wake.Length>0&&profile.rules.zones.Count==2&&ZoneChange(profile.rules,0).wide==75&&
                !sites[0].layered,"two modes persisted together");
            float expected=166*(.54f+teamSize*.023f)*1.5f;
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
