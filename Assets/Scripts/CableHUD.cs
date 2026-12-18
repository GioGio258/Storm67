using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    bool cableLayer;
    Cable waypoint;
    bool waypointTop;
    const int transit=0x75E1D2;
    readonly Vector2[] cableButtons=new Vector2[12+CableSlots];
    void CableIcon(Vector2 p,int color,float size,bool both=true){
        float x=p.x,y=p.y;
        Box(x-size-1,y-size-2,size*2+2,size*2+4,ink,.94f);
        Line(x-size*.57f,y-size*.162f,x,y-size*.786f,1.93f,color);
        Line(x,y-size*.786f,x+size*.57f,y-size*.162f,1.93f,color);
        if(!both)return;
        Line(x-size*.57f,y+size*.162f,x,y+size*.786f,1.93f,color);
        Line(x,y+size*.786f,x+size*.57f,y+size*.162f,1.93f,color);
    }
    static bool InChart(Vector2 p,float x,float y,float w,float h,float inset)=>
        Abs(p.x-x)<w*.5f-inset&&Abs(p.y-y)<h*.5f-inset;
    static bool ClipCable(ref Vector2 a,ref Vector2 b,float x,float y,float w,float h){
        var d=b-a;
        float low=0,high=1;
        for(int axis=0;axis<2;axis++){
            float k=axis==0?d.x:d.y,p=axis==0?a.x-x:a.y-y,half=(axis==0?w:h)*.5f-6;
            if(Abs(k)<.0001f){if(Abs(p)>half)return false;continue;}
            float from=(-half-p)/k,to=(half-p)/k;
            low=Max(low,Min(from,to));high=Min(high,Max(from,to));
            if(low>high)return false;
        }
        b=a+d*high;a+=d*low;return true;
    }
    void CableChart(float x,float y,float zoom,Vector3 center,float w,float h,bool mini){
        foreach(var c in cables){
            bool pinned=c==waypoint;
            int color=pinned?gold:c.Occupied?muted:transit;
            var a=ChartPoint(c.a,x,y,zoom,center);var b=ChartPoint(c.b,x,y,zoom,center);
            if(c.crossing&&(mini||pinned||c.slot<0)){
                var from=a;var to=b;
                if(ClipCable(ref from,ref to,x,y,w,h)){
                    Line(from.x,from.y,to.x,to.y,mini?1.64f:2,hoist,pinned?1:.62f);
                }
            }
            if(!mini&&!pinned&&c.slot>=0)continue;
            if(InChart(a,x,y,w,h,9)){
                if(pinned)Ring(a.x,a.y,12,1.91f,gold);
                CableIcon(a,color,mini?5.36f:8.51f);
            }
            if(c.crossing&&InChart(b,x,y,w,h,9)){
                if(pinned)Ring(b.x,b.y,12,1.91f,gold);
                CableIcon(b,color,mini?5.36f:8.51f);
            }
        }
    }
    void CablePrompts(){
        if(cables.Count==0||Seat!=null)return;
        if(player.cable!=null){
            var r=player.cable;var line=r.line;
            float y=H-168;
            Box(px-154,y-20,308,37,ink,.87f);
            Bold(line.label,px-138,y-2,16,teal);
            string label=line.Action(r.sign<0)+"  "+CeilToInt(line.run*(1-r.Fraction))+" m";
            Bold(label,px+138,y-2,15,gold,2);
            Bar(px-154,y+14,308,4,gold,r.Fraction);
            return;
        }
        foreach(var c in cables){
            bool pinned=c==waypoint;
            if(!pinned&&c.crossing&&Min(Distance(c.a,Focus),Distance(c.b,Focus))>25)continue;
            bool upper=pinned?waypointTop:(c.b-Focus).sqrMagnitude<(c.a-Focus).sqrMagnitude;
            var p=c.Landing(upper);
            float d=(p-Focus).magnitude;
            if(!pinned&&(d>(c.crossing?13:32)||Abs(Focus.y-p.y)>7||!FreeLine(player.Eye,p+Up(1.05f))))continue;
            if(pinned&&d<2.66f){waypoint=null;pinned=false;}
            int hue=c.Occupied?muted:pinned?gold:transit;
            if(!ScreenOf(p+Up(2.26f),out var pt)||pt.y<105||pt.y>H-184){
                if(!pinned)continue;
                int turn=DeltaAngle(yaw,Heading(p-Focus))<0?-1:1;
                pt=new Vector2(turn>0?W-98:98,H*.346f);
                Tri(pt.x+turn*81,pt.y,7,turn*90,gold);
            }
            float clear=SightClearance;
            if(clear>0&&Abs(pt.x-px)<clear+(pinned?80:55)&&Abs(pt.y-py)<clear+18){
                if(!pinned)continue;
                pt.x=px+(pt.x<px?-1:1)*(clear+92);
            }
            if(Abs(pt.x-px)<63&&Abs(pt.y-py)<49)pt.y=py-81;
            if(d<2.64f)continue;
            if(d>18&&!pinned){CableIcon(pt,hue,8.35f);continue;}
            string tag=c.crossing?"滑索":upper?"下降":"上升";
            if(c.Occupied)tag="搭乘 "+c.riders.Count;else if(pinned)tag=c.label;
            float width=pinned?152:104;
            Box(pt.x-width*.5f,pt.y-13,width,26,ink,.902f);
            CableIcon(new Vector2(pt.x-width*.5f+13,pt.y),hue,7.83f);
            Bold(tag+" "+RoundToInt(d)+"m",pt.x+9,pt.y,13,hue,1);
        }
    }
    void SetWaypoint(Cable c,bool top=false){
        if(walking){WalkJump(c.index,top);return;}
        waypoint=waypoint==c&&waypointTop==top?null:c;waypointTop=top;cableLayer=false;
        PageTo(Page.Play);
        Notify(waypoint==null?"缆绳标记已取消":"缆绳已标记    /    "+c.label,1.65f);
    }
    void CableOverlay(float x,float y,float zoom,float w,float h){
        Box(x-w*.5f,y-h*.5f,w,h,ink,.416f);
        chartLimit=new Rect(x-w*.5f+6,y-h*.5f+6,w-12,h-12);
        textExclusions.Clear();
        foreach(var c in cables){
            var a=ChartPoint(c.a,x,y,zoom,ChartCenter);
            ReserveLabel(a,19,21);
            if(c.crossing){
                var b=ChartPoint(c.b,x,y,zoom,ChartCenter);
                ReserveLabel(b,19,21);
                var t=a;var u=b;
                if(ClipCable(ref t,ref u,x,y,w,h)){
                    Line(t.x,t.y,u.x,u.y,5,ink);
                    Line(t.x,t.y,u.x,u.y,2.1f,c==waypoint?gold:hoist);
                }
            }
        }
        foreach(var s in sites)if(!s.closed){
            var p=ChartPoint(s.pos,x,y,zoom,ChartCenter);
            Diamond(p.x,p.y,10,TintOf(s.owner));Bold(Letter(s.id),p.x,p.y,11,ink,1);
            ReserveLabel(p,21,21);
        }
        var mark=ChartPoint(Focus,x,y,zoom,ChartCenter);Tri(mark.x,mark.y,8.66f,yaw,gold);
        foreach(var c in cables){
            var p=ChartPoint(c.a,x,y,zoom,ChartCenter);
            var end=ChartPoint(c.b,x,y,zoom,ChartCenter);
            bool top=c.crossing&&Over(end.x-9,end.y-9,18,18);
            bool atStart=Over(p.x-9,p.y-9,18,18);
            var q=FindLabel(p,c.slot<0&&c.crossing?173:c.crossing?143:111,25,false);
            // Labels never change hit area when selection changes.
            cableButtons[c.index]=q;
            float half=c.slot<0&&c.crossing?86:c.crossing?71:55;
            bool hot=atStart||top||Over(q.x-half,q.y-12,half*2,24);
            bool on=c==waypoint||hot;
            int accent=on?gold:c.crossing?hoist:teal;
            Line(p.x,p.y,q.x,q.y,1.42f,accent,.91f);
            CableIcon(p,accent,8.153f);
            if(c.crossing)CableIcon(end,accent,8.153f);
            if(c==waypoint)Ring(p.x,p.y,13.21f,2,gold);
            Box(q.x-half,q.y-12,half*2,24,on?gold:ink,.976f);
            Box(q.x-half,q.y-12,3,24,on?gold:accent);
            Bold(c.label,q.x-half+8,q.y,c.crossing?12:13,on?ink:paper);
            Bold(RoundToInt(c.crossing?c.run:c.vertical)+"m",q.x+half-5,q.y,12,on?ink:accent,2);
            if(hot&&MayPress){SetWaypoint(c,top);return;}
        }
        Bold("N",x+w*.5f-15,y-h*.5f+17,14,white,1);
        Bold("缆绳路线",x-w*.5f+21,y-h*.5f+28,20,paper);
        Bold("升降标高度 · 滑索标长度",x-w*.5f+21,y-h*.5f+54,14,muted);
    }
    void CableLegend(float x,float y){
        const float width=169;
        int lifts=0;
        foreach(var c in cables)if(!c.crossing)lifts++;
        Box(x,y,width,4,teal);
        Bold("高低通路",x,y+27,20);
        CableIcon(new Vector2(x+10,y+61),teal,8.44f);
        Bold("升降缆绳   × "+lifts,x+29,y+61,15,teal);
        Line(x+3,y+94,x+19,y+85,2.64f,hoist);
        Bold("横渡滑索   × "+(cables.Count-lifts),x+29,y+89,15,hoist);
        Text(vr?"B   挂接或反向":"E   挂接或反向",x,y+124,15,paper);
        Text(vr?"A   中途跳离":"空格   中途跳离",x,y+150,15,paper);
        if(Button(cableLayer?"返回据点图":"查看缆绳","L",x,y+173,width,cableLayer,41))cableLayer=!cableLayer;
        if(waypoint!=null){
            Bold("已标记   /   "+waypoint.label,x+1,y+245,14,gold);
            if(Button("清除标记","",x,y+266,width,false,38))waypoint=null;
        }
    }

}
