using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{

    IEnumerator ScoutCheck(){
        string tag=arena==0?"Wake":"Strip";
        yield return Snap(tag+"Start");
        Check(facades.Count>400&&field.Count>10&&bridges.Count>0,"streamed sector");
        for(int i=0;i<SiteCount;i++){
            int l=feet[i][Nearest(HQ(0))],r=feet[i][Nearest(HQ(1))];
            int a=wheels[i][Nearest(HQ(0),true)],b=wheels[i][Nearest(HQ(1),true)];
            Check(l<INF&&r<INF,"both teams reach "+Letter(i)+" foot="+l+"/"+r+" vehicle="+a+"/"+b);
            Check(a<INF&&b<INF,"both motor routes "+Letter(i));
            Debug.Log($"S67_ROUTE {Letter(i)} infantry={l}/{r} vehicles={a}/{b} pads={wheels[i][Cell(fleet.Find(m=>m.homeTeam==0&&m.Land&&m.reserved).pos)]}/{wheels[i][Cell(fleet.Find(m=>m.homeTeam==1&&m.Land&&m.reserved).pos)]}");
        }
        var debugRows=new string[NZ];
        for(int j=0;j<NZ;j++){
            var row=new char[NX];
            for(int i=0;i<NX;i++){
                int k=i+j*NX;
                row[i]=carCost[k]==0?footCost[k]==56?'~':footCost[k]>0?'+':'#':wheels[0][k]<INF?'A':wheels[SiteCount-1][k]<INF?'E':wheels[2][k]<INF?'C':'.';
            }
            debugRows[NZ-1-j]=new string(row);
        }
        System.IO.File.WriteAllLines(System.IO.Path.Combine(CapturePath,tag+"Nav.txt"),debugRows);
        exhibition.SetActive(false);
        var views=arena==0?new[]{
            V(-89,204,-204),V(0,0,-12),V(-143,36,93),V(-71,12,168),V(-29,11,151),V(35,6,158),
            V(38,7,125),V(16,4,155),V(-42,14,-38),V(21,2,20),V(199,16,-24),V(241,3,-74),
            V(-182,8,-74),V(-121,4,-35),V(154,8,-161),V(184,-1,-209)
        }:new[]{
            V(-127,147,-149),V(19,5,4),V(-142,29,-107),V(-45,9,-21),V(65,2.1f,81),V(141,11,86),
            V(119,7,-66),V(91,16,-24),V(119,3,87),V(188,10,91),V(37,13,121),V(91,8,56),
            V(-179,5,-70),V(-56,10,-16),V(191,9,92),V(90,11,87)
        };
        for(int i=0;i<views.Length;i+=2){
            Observe(views[i],views[i+1],i==0?67:58);yield return Snap(tag+(i/2),false);
        }
        EnterRound();yield return Snap(tag+"Chart");
        Deploy();yield return new WaitForSeconds(.64f);
        autoView=false;yield return null;yield return Snap(tag+"View");
        ProgressLog();
        QuietTest();
        if(Command("-kit")){
            var stage=TestRoad();
            for(int j=0;j<5;j++){
                yield return Dress(j%4,stage,stage+V(40,1.6f,0));
                if(j==4){SelectKit(player,1);yield return new WaitForSeconds(.331f);}
                yield return Snap(tag+"Kit"+j);
                testAim=true;yield return new WaitForSeconds(.317f);
                yield return Snap(tag+"Zoom"+j);
                testAim=false;
            }
        }
        foreach(var s in new[]{1,-1}){
            var start=arena==0?AtGround(s==1?-27:59,156.15f,.15f):AtGround(s==1?119:217,86,.17f);
            PlaceFilmVehicle(s==1?0:1,start,90*s);yaw=90*s;pitch=6;
            var r=Seat;
            testGas=1;testRun=true;testTurn=0;
            yield return new WaitForSeconds(2.4f);
            yield return Snap(tag+"Drive"+s);
            yield return new WaitForSeconds(s==1?1.67f:4.7f);
            testGas=0;testRun=false;
            Debug.Log($"S67_DRIVE sign={s} at={r.pos} distance={Distance(start,r.pos):F1} speed={r.speed:F1}");
            Check((r.pos.x-start.x)*s>73,"vehicle crossing "+r.pos);
            Leave(player,true);r.blocked=true;r.respawn=1e6f;r.go.SetActive(false);
        }
    }
}
