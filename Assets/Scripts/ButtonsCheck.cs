using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Exercise the same hit-testing path as the mouse without moving the system pointer.
    bool injectTap;
    Vector2 tapLocation,hoverPoint=new Vector2(-1,-1);
    IEnumerator Tap(float x,float y){
        // The hidden runner can exceed 1000 Hz. Wait for the page's actual input gate.
        float limit=Time.realtimeSinceStartup+2;
        while(Time.unscaledTime-lastChange<.177f&&Time.realtimeSinceStartup<limit)yield return null;
        Debug.Log($"S67_MENU {page} {x:F0} {y:F0} delta={Time.unscaledTime-lastChange:F3}");
        tapLocation=new Vector2(x,y);injectTap=true;
        yield return new WaitForEndOfFrame();yield return null;
        Check(!injectTap,"button event processed "+x.ToString("F0")+" "+y.ToString("F0"));
        // Allow one more LateUpdate to establish the next panel layout.
        yield return null;
    }
    IEnumerator MenuPortraitCheck(){
        Check(page==Page.Lobby&&!playing,"weapon portrait uses actual title page");
        if(vr)yield break;
        int original=selected,key=picks[selected];
        float aspect=cam.aspect;var old=(SightSetup[])installed.Clone();
        try{
            foreach(float display in new[]{4f/3,16f/9,21f/9}){
                cam.aspect=display;
                for(int k=0;k<FirearmCount;k++){
                    picks[selected]=k;MenuCamera();
                    Inspect(k,display);
                }
                int high=System.Array.FindIndex(sightList,v=>v.power>=8);
                if(armLib!=null&&high>=0){
                    foreach(int k in new[]{3,6,7}){
                        var option=installed[k];option.index=high;
                        if(!ApplySight(k,option))continue;
                        picks[selected]=k;MenuCamera();
                        Inspect(k,display);
                    }
                }
            }
            void Inspect(int k,float display){
                Check(portraitCorners.Count>0&&showPrimary==k&&showcaseKit.IsChildOf(avatar.transform),
                    "rendering the selected weapon copy "+k);
                Vector2 lo=Vector2.one,hi=default;
                foreach(var p in portraitCorners){
                    var screen=cam.WorldToViewportPoint(showcaseKit.TransformPoint(p));
                    lo=Vector2.Min(lo,(Vector2)screen);hi=Vector2.Max(hi,(Vector2)screen);
                }
                var center=(lo+hi)*.5f;
                Check(lo.x>.30f&&hi.x<.99f&&lo.y>.25f&&hi.y<.81f&&hi.x-lo.x>(Compact(k)?.12f:.155f)&&
                    center.x>.54f&&center.x<.85f,"full gun sits within chest composition "+k+" "+display+" "+lo+" "+hi);
            }
        }finally{
            for(int k=0;k<old.Length;k++)ApplySight(k,old[k]);
            selected=original;picks[selected]=key;cam.aspect=aspect;MenuCamera();
        }
        if(Command("-photos"))yield return Snap("LobbyWeapons");
    }
    IEnumerator MenuCheck(){
        if(Command("-score")){yield return ScoreCheck();yield break;}
        if(Command("-portrait")){yield return MenuPortraitCheck();yield break;}
        int originArena=arena,originSide=side,originSize=scale;
        Check(W>=1365.9f&&H>=767.9f,"minimum menu area");
        float x=192,b=py-52;
        yield return Tap(W-213,H-79);
        Check(selected==1,"choose medic by icon");
        yield return Tap(x,b+151);
        Check(page==Page.Record,"open career");
        yield return Tap(mx+975,my+46);
        Check(page==Page.Lobby,"return from records");
        yield return Tap(x,b+209);
        Check(page==Page.Guide,"field guide");
        yield return Tap(mx+975,my+46);
        yield return Tap(x,b+266);
        Check(page==Page.Options,"open settings");
        yield return Tap(mx+381,my+143);
        Check(detail==0,"change graphics");
        Check(!lockVehicle,"public crew by default");
        yield return Tap(mx+513,my+190);
        Check(lockVehicle,"settings lock enabled");
        yield return Snap("CrewLock");
        if(!vr){
            int before=Application.targetFrameRate;
            yield return Tap(mx+250,my+588);
            Check(frameLimits[limitIndex]==60&&Application.targetFrameRate==before,"desktop cap selector; runner stays uncapped");
            yield return Tap(mx+755,my+588);
            Check(frameLimits[limitIndex]==-1,"desktop cap selector: unlimited");
        }
        yield return Tap(mx+906,my+591);
        Check(vr||frameLimits[limitIndex]==120,"reset restores the default desktop cap");
        Check(detail==1&&!lockVehicle,"restore defaults including crew lock");
        yield return Tap(mx+970,my+47);
        yield return Tap(x,b+92);
        Check(page==Page.Setup,"enter custom match");
        yield return Tap(mx+896,my+134);yield return Tap(mx+803,my+219);
        yield return Tap(mx+852,my+344);yield return Tap(mx+900,my+285);
        Check(Assault&&tempArena==1&&side==1&&scale==2,"mode arena side size selectors");
        yield return Tap(mx+974,my+47);
        Check(page==Page.Lobby&&!Assault&&side==originSide&&scale==originSize&&arena==originArena,"setup cancel");
        yield return Tap(x,b+95);
        yield return Tap(mx+887,my+341);
        yield return Tap(mx+324,my+294);
        yield return Tap(mx+378,my+393);
        yield return Tap(mx+371,my+452);
        yield return Tap(mx+391,my+589);
        Check(mode==Battle.Conquest&&side==1&&scale==0&&challenge==0&&length==0&&selected==2,"apply all match fields");
        yield return Tap(mx+858,my+589);
        Check(page==Page.Deploy&&actors.Count==24&&Time.timeScale==0,"menu enters deployment");
        if(page!=Page.Deploy||transition)yield break;
        Check(side==1&&TintOf(1)==blue&&TintOf(0)==foeRed&&fleet.TrueForAll(r=>r.source.name.EndsWith(".body."+Coat(r.team))),"switch sides recolours every chassis");
        bool signs=paintedSites.Count>0;
        foreach(var site in paintedSites){
            Color32 wanted=C(TintOf(site.team));
            signs&=System.Array.Exists(site.mesh.colors32,c=>c.r==wanted.r&&c.g==wanted.g&&c.b==wanted.b);
        }
        Check(signs,"switch sides recolours team facilities");
        float l=px-626,v=py-354;
        yield return Tap(l+49,v+657);
        Check(deployId==-1,"choose HQ");
        yield return Tap(l+448,v+657);
        Check(flightDrop,"choose aerial insertion");
        yield return Tap(l+1021,v+333);
        Check(selected==3,"switch to scout");
        int pick=picks[selected];yield return Tap(l+1235,v+379);
        Check(pick!=picks[selected],"cycle primary by click");
        yield return Tap(l+878,v+379);Check(pick==picks[selected],"restore primary");
        yield return Tap(l+1141,v+467);
        Check(!flightDrop&&deployCar==1,"choose tracked vehicle by click");
        yield return Tap(l+1051,v+653);
        Check(page==Page.Play&&active&&Seat!=null&&Seat.Heavy&&player.role==3&&player.team==1,"deploy in chosen ride and class");
        if(!active)yield break;
        PageTo(Page.Orders);int goal=1;
        float w=Min(W-384,(H-124)*1.25f);
        var point=ChartPoint(sites[goal].pos,px,py,OverviewZoom(w,w/1.25f),ChartCenter);
        yield return Tap(point.x,point.y);
        Check(page==Page.Play&&order==goal,"click tactical order");
        if(!active)yield break;
        yield return new WaitForSeconds(.45f);yield return Snap("NightCrew");
        Pause();float top=py-293;
        yield return Tap(239,top+230);
        Check(page==Page.Guide&&returnTo==Page.Pause,"pause opens guide");
        yield return Tap(mx+958,my+52);
        yield return Tap(239,top+365);
        Check(page==Page.Pause&&confirm&&confirmWhat==2,"request recall");
        yield return Tap(239,top+307);
        Check(!confirm&&page==Page.Pause,"cancel confirmation");
        yield return Tap(239,top+365);yield return Tap(239,top+366);
        Check(page==Page.Deploy&&!player.Live&&Seat==null,"confirm recall");
        if(page!=Page.Deploy||Time.timeScale<=0)yield break;
        yield return new WaitForSeconds(3.21f);yield return Tap(l+981,v+145);yield return Tap(l+1090,v+659);
        Check(active&&player.role==0&&Seat==null,"on-foot return");
        Pause();yield return Tap(251,top+166);
        Check(active&&Time.timeScale>0,"pause button returns to game");
    }
}
