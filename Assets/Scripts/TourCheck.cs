using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    bool SurveyShowsDamage(int k)=>RemoveWakePost(k)?!shelters.Exists(s=>s.site==k&&s.Standing):
        SurveyPost.damaged&&!SurveyPost.ruin&&SurveyPost.floors>0&&SurveyPost.pieces.Count>0;
    bool DisplayOnScreen(){
        // Independently project mesh vertices through Unity, including the near side of thick models.
        float panelDistance=stagePanel.transform.localPosition.z-.02f;
        foreach(var f in exhibit.GetComponentsInChildren<MeshFilter>()){
            foreach(var local in f.sharedMesh.vertices){
                var p=cam.WorldToViewportPoint(f.transform.TransformPoint(local));
                if(p.x<.135f||p.x>.865f||p.y<.262f||p.y>.86f||p.z<cam.nearClipPlane||p.z>=panelDistance)return false;
            }
        }
        return true;
    }
    IEnumerator RemadeSurveyCheck(){
        // Click the lobby control and the preview's actual HUD controls. Space
        // and the main action button enter the same TriggerExhibit method.
        yield return Tap(832,H-41);
        Check(page==Page.Survey&&tourTab==0&&!playing,"open rebuilt survey from lobby");
        yield return Tap(W-325,H-87);
        Check(tourTab==1&&ExhibitIndex==0&&SurveyBridge==null&&SurveyBridgeCount==(arena==0?4:3),
            "overview enters the real read-only bridge preview");
        for(int i=0;i<SurveyBridgeCount;i++){
            Check(tourTab==1&&ExhibitIndex==i&&!tourDirty&&
                Vector3.Distance(cam.transform.position,V(SurveyRemadeBridge.deck.x,SurveyRemadeBridge.deck.top,SurveyRemadeBridge.deck.z))<40,
                "camera frames generated deck "+i);
            TriggerExhibit();
        }
        Check(tourTab==1&&ExhibitIndex==0&&!tourDirty&&scarCount==0,"Space cycles bridge camera without fabricating damage");
        yield return Tap(W-113,H-148);
        Check(ExhibitIndex==1,"bridge HUD next item");
        yield return Tap(px,52);
        Check(tourTab==3&&mast==null&&cam.fieldOfView>0,"reconstructed landmark without a legacy landmark shell");
        yield return Tap(px-188,52);
        Check(tourTab==1&&ExhibitIndex==1,"direct bridge tab restores the selected deck");
        yield return Tap(W-108,52);
        Check(page==Page.Lobby&&!playing&&exhibition.activeSelf&&!tourDirty,"exit without reloading or dirtying the map");
    }

    // Exercise live late-update hit areas, not an offline mock of the tour.
    IEnumerator SurveyCheck(){
        if(Remade){yield return RemadeSurveyCheck();yield break;}
        if(loadStep!=0){
            checks=roundChecks;errors=roundErrors;
            if(loadStep==1){
                Check(page==Page.Survey&&!tourDirty&&tourTab==2&&ExhibitIndex==2,"reset restores same part of tour");
                Check(blocks.TrueForAll(h=>!h.ruin)&&bridges.TrueForAll(h=>!h.ruin),"reset repairs the whole exhibit");
                TriggerExhibit();
                Check(SurveyShowsDamage(ExhibitIndex),"repeated damage after reset");
                loadStep=2;roundChecks=checks;roundErrors=errors;
                RefreshSurvey(true);yield break;
            }
            if(loadStep==2){
                Check(page==Page.Survey&&arena==(Command("-strip")?0:1)&&tourTab==2&&ExhibitIndex==2,"switch maps in place");
                Check(!playing&&!tourDirty&&collapseCount==0&&actors.Count==0,"new location clean and no player spawned");
                TriggerExhibit();
                loadStep=3;roundChecks=checks;roundErrors=errors;
                ExitSurvey(true);yield break;
            }
            Check(page==Page.Lobby&&ready&&quickRestart&&collapseCount==0,"deployment gets a clean map");
            if(quickRestart){quickRestart=false;EnterRound();}
            Check(page==Page.Deploy&&(watchposts[2].floors>0||RemoveWakePost(2))&&actors.Count==teamSize*2,"real match is unaffected");
            Deploy();
            yield return new WaitForSeconds(.3f);
            Check(active&&!autoView&&Time.timeScale>0&&actors.Count>1,"normal gameplay after tour");
            yield break;
        }
        var tag=SectorKey+"Tour";
        yield return Snap(tag+"Lobby");
        yield return Tap(832,H-41);
        Check(page==Page.Survey&&!playing&&!exhibition.activeSelf&&actors.Count==0,"survey from main menu");
        yield return Snap(tag+"World");
        for(int j=1;j<=3;j++){
            yield return Tap(W-108,H-150);
            Check(tourTab==0&&ExhibitIndex==j%3,"panorama "+j);
            if(j<3)yield return Snap(tag+"Vista"+j);
        }
        yield return Tap(W-108,52);
        Check(page==Page.Lobby&&exhibition.activeSelf&&!playing,"leave an unmodified survey");
        yield return Tap(838,H-43);
        yield return Tap(W-325,H-87);
        Check(page==Page.Survey&&tourTab==1,"view crossings");
        int paths=ExhibitCount;
        for(int i=0;i<paths;i++){
            int n=bridgeFixes;
            yield return Snap(tag+"Span"+i);
            yield return Tap(W-325,H-87);
            Check(tourDirty&&(arena==0?SurveyBridge.permanent&&!SurveyBridge.damaged&&scarCount==0:SurveyBridge.ruin&&scarCount>0),"cut in live survey "+i);
            yield return new WaitForSeconds(1.81f);
            yield return Snap(tag+"Gap"+i);
            yield return Tap(W-325,H-87);
            yield return new WaitForSeconds(1.88f);
            Check(!SurveyBridge.ruin&&(arena==0?bridgeFixes==n:bridgeFixes>n)&&mending.Count==0,"repair live survey "+i);
            if(i+1<paths)yield return Tap(W-113,H-148);
        }
        yield return Tap(px-93,52);
        Check(tourTab==2&&ExhibitIndex==2,"initial point C");
        for(int i=0;i<SiteCount;i++){
            int k=ExhibitIndex;
            yield return Snap(tag+"Spot"+k);
            yield return Tap(W-323,H-85);
            yield return new WaitForSeconds(1.87f);
            Check(SurveyShowsDamage(k),"damage displayed at "+k);
            yield return Snap(tag+"Lost"+k);
            yield return Tap(W-110,H-151);
        }
        yield return Tap(px,52);
        Check(tourTab==3&&!mast.ruin,"go to active landmark");
        yield return Snap(tag+"Marker");
        yield return Tap(W-327,H-85);
        yield return new WaitForSeconds(.64f);
        yield return new WaitForSeconds(2.42f);
        Check(weather==3&&rain>.9f&&!mast.ruin&&mast.floors==mast.baseline.Length&&actors.Count==0&&!playing&&personalRepairs==0&&personalCells==0,"weather preview leaves landmark intact");
        yield return Snap(tag+"Squall");
        for(int tab=4;tab<6;tab++){
            yield return Tap(px-279+93*tab,52);
            Check(tourTab==tab&&exhibit!=null,"switch displays");
            Check((stagePanel!=null&&stagePanel.activeSelf)==(tab==5),"model display background");
            Check(Abs(cam.nearClipPlane-.042f)<.001f,"standard near plane after zone display");
            for(int j=0;j<ExhibitCount;j++){
                yield return new WaitForSeconds(.155f);
                Check(ExhibitIndex==j&&tourParts>10,"showcase model "+tab+"/"+j+" parts="+tourParts);
                if(tab==5){
                    bool fits=DisplayOnScreen();
                    turntable=-102;pitchTable=38;SurveyMotion(0);
                    fits&=DisplayOnScreen();
                    turntable=81;pitchTable=-11;SurveyMotion(0);
                    fits&=DisplayOnScreen();
                    turntable=pitchTable=0;SurveyMotion(0);
                    Check(fits,"model clears header, footer and background at three angles "+j);
                }
                yield return Snap(tag+(tab==4?"Vehicle":"Kit")+j);
                yield return Tap(W-331,H-88);
            }
            turntable=tab==4?114:-36;inspectZoom=.814f;
            yield return Snap(tag+"Spin"+tab);
        }
        yield return Tap(px-93,52);
        Check(!exhibit&&!stagePanel.activeSelf&&tourTab==2&&ExhibitIndex==2&&SurveyShowsDamage(2),"return to damaged C");
        loadStep=1;roundChecks=checks;roundErrors=errors;
        RefreshSurvey(false);
    }
}
