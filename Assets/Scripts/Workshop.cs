using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    IEnumerator Benchmark(){
        Time.captureDeltaTime=1f/52;
        bool storm=Command("-squall");if(storm)climate=2;
        EnterRound(true);
        // Wait for contact before measuring: the teams can start well beyond sight in heavy weather.
        while(botShots==0&&elapsed<26&&winner<0)yield return null;
        int beforeShots=botShots;
        Debug.Log($"S67_WARMUP gameTime={elapsed:F2} opening={beforeShots}");
        var rt=new RenderTexture(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32){antiAliasing=detail==0?1:detail==2?4:2};
        rt.Create();
        var lags=new List<float>(420);
        var elapsedTime=System.Diagnostics.Stopwatch.StartNew();
        var sync=new Texture2D(1,1,TextureFormat.RGB24,false);
        var before=RenderTexture.active;
        var endFrame=new WaitForEndOfFrame();
        int submitted=0;
        for(int i=0;i<408;i++){
            if(page==Page.Down)player.downUntil=Time.time;
            if(page==Page.Deploy)Deploy();
            if(i%131==0){
                int pass=i/131;
                var launch=new[]{TestRoad(),TestRoad(18),Entry(2,0),Entry(1,1)};
                Teleport(player,launch[pass]+Up(.179f));
            }
            if(i%77==0)player.orbAt=0;
            if(i%77==10)Orb(player,LookDirection);
            if(storm&&i%123==61){
                Vector3 strike=arena==0?AtGround(i<200?5:37,156.15f,.6f):AtGround(i<200?80:151,86,.6f);
                StartCoroutine(EchoStorm(strike,player));
            }
            testFire=i%49<33;testMove=XZ(1,0);testRun=i%49>=33;
            yaw=90+9*Sin(i*.037f);pitch=2+5*Sin(i*.021f);
            yield return endFrame;
            cam.targetTexture=rt;cam.Render();
            submitted++;
            if(i%12==11){
                RenderTexture.active=rt;
                sync.ReadPixels(new Rect(0,0,1,1),0,0);sync.Apply();RenderTexture.active=before;
                if(i>23)lags.Add((float)elapsedTime.Elapsed.TotalMilliseconds/12);
                elapsedTime.Restart();
            }
            cam.targetTexture=null;
        }
        Destroy(sync);rt.Release();Destroy(rt);
        testFire=false;testMove=default;testRun=false;
        lags.Sort();float mean=0;foreach(float x in lags)mean+=x/lags.Count;
        Debug.Log($"S67_RENDER preset={detail} size={teamSize*2} resolution={Screen.width}x{Screen.height} renders={submitted} meanMs={mean:F2} meanFPS={1000/mean:F1} medianMs={lags[lags.Count/2]:F2} p95batchMs={lags[(int)(lags.Count*.95f)]:F2} realTime={Time.realtimeSinceStartup:F1} memoryMB={System.GC.GetTotalMemory(false)/1048576}");
        Check(submitted==408&&mean>0,"render and readback");
        Check(actors.Count==teamSize*2&&botShots>beforeShots,"active during benchmark "+(botShots-beforeShots));
        if(storm)Check(!mast.ruin&&weather==3&&rain>.88f,"severe conditions during frame test");
        yield return Snap(SectorKey+(storm?"StormLoad":"Load")+teamSize+"x"+detail);
    }
    static int loadStep,roundChecks,roundErrors;
    IEnumerator ResetCheck(){
        if(loadStep==0){
            QuietTest();
            var a=blocks.Find(h=>!h.permanent&&!h.landmark&&!h.ruin);
            if(a!=null){BreakFloors(a,0);a.Bake();}
            Check(a!=null&&a.ruin&&playing,"made change before reset");
            loadStep=1;roundChecks=checks;roundErrors=errors;
            Restart(false);yield break;
        }
        checks=roundChecks;errors=roundErrors;
        if(loadStep==1){
            Check(ready&&!playing&&page==Page.Lobby&&blocks.TrueForAll(b=>!b.ruin),"fresh map after leaving round");
            Check(collapseCount==0&&felled==0&&actors.Count==0,"reset simulation");
            selected=3;side=1;mode=Battle.Breach;climate=1;
            loadStep=3;roundChecks=checks;roundErrors=errors;
            TourNext();yield break;
        }
        if(loadStep==3){
            Check(ready&&!playing&&page==Page.Lobby&&arena==1&&bridges.Count==4&&shelters.Count==3*SiteCount,"lobby map switch loads city");
            Check(selected==3&&side==1&&Assault&&climate==1,"switch keeps lobby selections");
            loadStep=2;roundChecks=checks;roundErrors=errors;
            Restart(true);yield break;
        }
        Check(ready&&arena==1&&side==1&&selected==3&&Assault,"changed map and side survived restart");
        if(quickRestart){quickRestart=false;EnterRound();}
        Check(page==Page.Deploy&&Time.timeScale==0,"deployment before combat");
        Deploy();Check(player.team==1&&player.role==3&&gloveSide==1,"player uses correct livery");
        yield return new WaitForSeconds(.7f);yield return Snap("Strip");
        Pause();float value=elapsed;
        for(int i=0;i<17;i++)yield return null;
        Check(Abs(value-elapsed)<.00001f,"pause stops capture and clock");Resume();
        yield return new WaitForSeconds(.41f);Check(elapsed>value,"pause resumes correctly");
        Pause();Recall();
        Check(!player.Live&&page==Page.Deploy&&Time.timeScale>0,"voluntary redeploy");
        selected=2;deployCar=2;Deploy();Check(page==Page.Deploy,"recall delay");
        yield return new WaitForSeconds(3.21f);Deploy();
        Check(Seat!=null&&Seat.Air&&player.Driver&&player.role==2,"return in aircraft with different class");
        Pause();Recall();Check(Seat==null&&page==Page.Deploy,"recall from vehicle");
        loadStep=0;
    }

}
