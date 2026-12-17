using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    IEnumerator HazeCheck(){
        Time.captureDeltaTime=1f/30;
        QuietTest();
        NewSet();
        var tank=PictureDriver(1,player,TestRoad(-17),90);
        yield return null;
        var start=tank.pos;
        Observe(start+V(5.7f,3.32f,-9.54f),start+V(2.16f,1.31f,.24f),47);
        var d=V(1,.07f,0).normalized;
        FireMain(tank,player,DriverPoint(tank),d,true);
        Check(ashMuzzle==1,"main fire adds a pressure wave");
        for(int n=0;n<26;n++){
            if(n==3)yield return Snap(SectorKey+"Muzzle",false);
            if(n==10)yield return Snap(SectorKey+"Drift",false);
            yield return null;
        }
        Check(ashRenderer.enabled&&ashLive>8&&ashMesh.vertexCount>30,"visible muzzle smoke and ground plume");
        CrewBurst(player,tank,DriverPoint(tank),d,true);
        Check(ashMuzzle==2,"second station has smaller plume");
        int landing=ashContact,seen=0;
        for(int f=0;f<160;f++){
            DemolitionTake(f,160);
            if(f==45)yield return Snap(SectorKey+"BreachDust",false);
            if(f==91)yield return Snap(SectorKey+"FallingDust",false);
            if(f==117)yield return Snap(SectorKey+"Settling",false);
            if(f==148)yield return Snap(SectorKey+"AfterDust",false);
            if(ashRenderer.enabled)seen++;
            yield return null;
        }
        Check(ashCrumble>0&&ashContact>landing&&seen>100,"release and impact each emit dust");
        if(arena==0){
            NewSet();
            var boat=PictureDriver(3,player,V(19,WaterY,96),0);
            yield return null;
            Observe(boat.pos+V(-11.5f,4.72f,6.88f),boat.pos+V(0,1.51f,2.46f),52);
            int first=ashSpray;
            FireMain(boat,player,DriverPoint(boat),V(0,.024f,1).normalized,true);
            yield return new WaitForSeconds(.245f);
            yield return Snap("WakeSpray",false);
            Check(ashSpray>first,"boat fire makes spray instead of sand");
        }
        Check(ashMax>48&&ashMax<=MaxAsh,"bounded windborne pool");
        NewSet();
        yield return new WaitForSeconds(7.3f);
        Check(ashLive==0&&!ashRenderer.enabled,"particles disperse and batch sleeps");
        Debug.Log($"S67_WIND {SectorKey} max={ashMax} end={ashLive} muzzle={ashMuzzle} collapse={ashCrumble} impacts={ashContact} spray={ashSpray}");
    }
}
