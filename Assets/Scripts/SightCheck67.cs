using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Frontline {
    IEnumerator SightTrial(){
        bool packed=armLib!=null;
        string prefix=packed?"Sight":"Stock";
        Check(Command("-stockarms")?!packed:!Command("-expectpack")||packed,"optics library");
        var prefs=new HashSet<string>();
        Check(sightList.Length==10&&sightList[0].iron&&sightList[9].power==10,"ten zoom levels");
        if(packed)foreach(var old in armLib.sights){
            var next=RestoreSight(0,old.id,2,4,1);
            Check(sightList[next.index].power==old.zoom&&next.mark==4&&next.tint==1&&next.scale==2,"legacy "+old.id);
        }
        foreach(var option in sightList){
            string legacy="zoom"+RoundToInt(100*option.power);
            Check(sightList[RestoreSight(0,legacy,3,1,0).index].id==option.id,"voxel legacy "+legacy);
        }
        for(int k=0;k<FirearmCount;k++){
            Check(prefs.Add(sightKeys[k]),"unique preference key "+k);
            Check(sightList[RestoreSight(k,"",1,0,0).index].power==lenses[k].power,"legacy tuned optic "+k);
            var invalid=RestoreSight(k,"absent",99,-10,55);
            Check(invalid.index==0&&invalid.scale==sightScale.Length-1&&invalid.mark==0&&
                invalid.tint==markColours.Length-1,"missing optic fallback "+k);
        }
        void TapBench(float x,float y){
            lastChange=Time.unscaledTime-1;
            injectTap=true;tapLocation=new Vector2(benchX+x,benchY+y);PrepareInterface();
        }
        yield return Snap(prefix+"Lobby",true,1366,768);
        lastChange=Time.unscaledTime-1;
        injectTap=true;tapLocation=new Vector2(W-416+328-95,H-167);PrepareInterface();
        Check(sightBench&&benchSlot==picks[selected],"open from loadout");
        yield return Snap(prefix+"Menu",true,1366,768);
        Check(!packed||!previewFailed&&benchTexture&&benchTexture.IsCreated(),"live preview");
        TapBench(562,305);Check(fullSight,"large preview");
        yield return Snap(prefix+"Large",true,1366,768);
        TapBench(562,305);Check(!fullSight,"return to editor");
        for(int i=0;i<sightList.Length;i++){
            TapBench(985,146+49.2f*i);
            Check(draft[0].index==i&&(!packed||!previewFailed),"bench row "+i);
            if(Command("-sight-gallery"))yield return Snap(prefix+"Bench"+i,true,1366,768);
        }
        TapBench(983,246);
        TapBench(702,485);TapBench(603,537);TapBench(508,588);
        Check(draft[0].index!=0&&draft[0].scale==2&&draft[0].mark==2&&draft[0].tint==1,"model size mark colour");
        Check(installed[0].Same(SightSetup.Iron),"preview isolated");
        yield return Snap(prefix+"Edit",true,1366,768);
        TapBench(848,656);
        Check(!sightBench&&!benchTexture&&installed[0].Same(SightSetup.Iron),"cancel and release");
        OpenSightBench();
        TapBench(1000,587);
        Check(sightList[draft[0].index].power==10,"high zoom selection");
        TapBench(727,484);TapBench(836,542);TapBench(692,590);
        var saved=draft[0];TapBench(65,143+4*41);
        Check(benchSlot==4&&draft[4].Same(SightSetup.Iron),"independent sidearm");
        TapBench(978,244);
        TapBench(1122,658);
        Check(!sightBench&&installed[0].Same(saved)&&installed[4].index!=0,"save several guns");
        Check(Approximately(LensPower(0),sightList[saved.index].power),"selected power");
        OpenSightBench();
        yield return Snap(prefix+"High",true,1366,768);
        if(packed){
            TapBench(840,110);yield return Snap(prefix+"Hip",true,1366,768);
            Check(benchHip&&!previewFailed,"hip preview");
            TapBench(768,110);
        }
        TapBench(131,662);TapBench(65,143+4*41);TapBench(131,662);
        TapBench(1119,658);
        Check(installed[0].Same(SightSetup.Iron)&&installed[4].Same(SightSetup.Iron),"reset selected guns");
        ShowSetup();yield return Snap(prefix+"Setup",true,1366,768);
        TapBench(mx+940-benchX,my+182-benchY);
        Check(sightBench&&page==Page.Setup,"access in match setup");
        CloseSightBench(false);PageTo(Page.Lobby);
        freezeAI=true;third=false;EnterRound();
        yield return Snap(prefix+"Deploy",true,1366,768);
        TapBench(859+394-98-2,378-2);
        Check(sightBench&&page==Page.Deploy,"access on deployment page");
        CloseSightBench(false);Deploy();
        yield return null;
        Pause();
        yield return Snap(prefix+"Pause",true,1366,768);
        TapBench(553-benchX,py-293+298-benchY);
        Check(sightBench&&page==Page.Pause,"access from pause");
        TapBench(987,247);TapBench(1122,658);
        Check(!sightBench&&installed[player.Spell].index>0,"save while paused");
        Resume();testAim=true;zoom=1;equipTime=Time.time-1;
        yield return Snap(prefix+"Resume",true,960,540);
        Check(GlassView&&(!packed||ActiveArmView),"resume with personalised sight");
        ApplySight(player.Spell,SightSetup.Iron);
        player.invulnerable=Time.time+600;
        yield return null;
        for(int k=0;k<FirearmCount;k++){
            InfantryTuning67.Get(k,out var gun);
            player.primary=k==4?0:k;player.kit=k==4?1:0;
            player.shotKey=-1;player.recharge=player.fireAt=player.boltReadyAt=player.runReady=0;
            player.Remaining=capacity[k];player.showItem=-1;SetGloves();equipTime=Time.time-1;
            testAim=true;zoom=1;noticeEnd=0;
            yield return Snap(prefix+gun.key,true,1280,720);
            Check(GlassView&&(!packed||ActiveArmView&&shownArm.key==gun.key),"ADS "+gun.key);
            var ids=new HashSet<string>();
            var opts=sightList;
            int ammo=player.Remaining;
            for(int j=0;j<opts.Length;j++){
                var item=opts[j];
                Check(ids.Add(item.id)&&item.power>0&&(j==0||opts[j-1].power<item.power),"unique sorted "+k+" "+j);
                var setup=new SightSetup{index=j,scale=j%4,mark=j%5,tint=(j+2)%5};
                Check(RestoreSight(k,item.id,setup.scale,setup.mark,setup.tint).Same(setup),"restore "+k+" "+j);
                Check(ApplySight(k,setup)&&Approximately(LensPower(k),item.power),"mount "+k+" "+j);
                if(Command("-sight-gallery")){
                    setup=new SightSetup{index=j,scale=1};
                    ApplySight(k,setup);
                }
                if(packed){
                    shownArm.Frame("开镜",.45f,1,Vector3.zero,Quaternion.identity,setup.Size);
                    Check(item.power>=3?shownArm.Opening>.14f:shownArm.Opening==0,"aperture "+k+" "+j);
                }
                if(Command("-sight-gallery")||k==0&&j>0||k==11&&j==3||k==7&&j==4||k==4&&j==6||item.power>=10){
                    // Allow the actual aim camera to settle before judging the projected scale.
                    if(k==0){
                        yield return new WaitForSeconds(.42f);
                        float ratio=Tan(fieldOfView*Deg2Rad*.5f)/Tan(cam.fieldOfView*Deg2Rad*.5f);
                        Check(Abs(ratio-item.power)<.025f,"projected "+item.Label+" actual="+ratio);
                    }
                    yield return Snap(prefix+gun.key+"Opt"+j,true,960,540);
                    if(packed&&item.power>=8){
                        var planes=GeometryUtility.CalculateFrustumPlanes(cam);
                        bool inside=true;
                        foreach(var r in shownArm.root.GetComponentsInChildren<MeshRenderer>())
                            inside&=GeometryUtility.TestPlanesAABB(planes,r.bounds);
                        Check(inside,"view-model culling "+k+" "+j);
                    }
                }
            }
            CycleSight(player,1);
            Check(CurrentSight(k)=="iron"&&player.Remaining==ammo,"wrap and preserve ammo "+gun.key);
            CycleSight(player,-1);
            Check(LensPower(k)==10,"reverse wrap "+gun.key);
            ApplySight(k,SightSetup.Iron);
            yield return null;
        }
        Check(invalidViews.Count==0,"no broken models");
        testAim=false;zoom=0;
    }
}
