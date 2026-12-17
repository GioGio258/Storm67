using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Markers stay on the imported polygons. Only their text is displaced from busy corners.
    readonly List<Rect> textExclusions=new List<Rect>(36);
    readonly Vector2[] rallyButtons=new Vector2[12];
    Rect chartLimit;
    void ReserveLabel(Vector2 at,float w,float h){
        textExclusions.Add(new Rect(at.x-w*.5f,at.y-h*.5f,w,h));
    }
    bool AvailableLabel(Vector2 p,float w,float h){
        var box=new Rect(p.x-w*.5f,p.y-h*.5f,w,h);
        if(!chartLimit.Contains(box.min)||!chartLimit.Contains(box.max))return false;
        foreach(var q in textExclusions)if(q.Overlaps(box))return false;
        return true;
    }
    void LabelSheet(float x,float y,float zoom,float w,float h){
        chartLimit=new Rect(x-w*.5f+2,y-h*.5f+2,w-4,h-4);
        textExclusions.Clear();
        for(int i=0;i<2;i++)ReserveLabel(ChartPoint(HQ(i),x,y,zoom,ChartCenter),i==side?69:45,34);
        foreach(var s in sites){
            var v=ChartPoint(s.pos,x,y,zoom,ChartCenter);
            if(Assault&&s.closed&&s.owner!=0)ReserveLabel(v,14,14);
            else ReserveLabel(v,45,46);
        }
        foreach(var g in garages)if(g[3]==2)ReserveLabel(ChartPoint(Mark(g),x,y,zoom,ChartCenter),20,20);
    }
    Vector2 FindLabel(Vector2 at,float w,float h,bool tag){
        Vector2 choice=at;
        float cost=float.PositiveInfinity;
        for(int i=0;i<=7;i++){
            int across=i==0?1:16;
            for(int j=0;j<across;j++){
                float angle=j*PI*.125f;
                var p=at+new Vector2(Sin(angle)*16*i,Cos(angle)*12*i);
                if(tag&&i==0)p=at+Vector2.up*38;
                float weight=(p-at).sqrMagnitude;
                if(tag&&p.y<at.y)weight+=132;
                if(weight>=cost||!AvailableLabel(p,w+5,h+5))continue;
                cost=weight;choice=p;
            }
            if(cost==0)break;
        }
        if(float.IsPositiveInfinity(cost))choice=at+(tag?Vector2.up*37:Vector2.zero);
        ReserveLabel(choice,w+4,h+4);
        return choice;
    }
    void RenderHQ(float x,float y,float z,bool interactive){
        for(int t=0;t<2;t++){
            var p=ChartPoint(HQ(t),x,y,z,ChartCenter);
            bool mine=t==side;
            if(mine&&interactive&&deployId==-1&&deployCar<0)Box(p.x-24,p.y-18,68,36,gold);
            Box(p.x-21,p.y-15,42,30,TintOf(t));Bold("HQ",p.x,p.y-1,16,ink,1);
            if(mine){
                Box(p.x+21,p.y-15,20,30,ink,.94f);
                Cross(p.x+31,p.y,6,teal);
                if(interactive&&Clicked(p.x-25,p.y-17,67,34)){deployId=-1;deployCar=-1;}
            }
        }
    }

}
