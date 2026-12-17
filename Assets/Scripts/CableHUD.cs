using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    bool cableLayer;
    Cable waypoint;
    const int transit=0x75E1D2;
    readonly Vector2[] cableButtons=new Vector2[12];
    void CableIcon(Vector2 p,int color,float size,bool both=true){
        float x=p.x,y=p.y;
        Box(x-size-1,y-size-2,size*2+2,size*2+4,ink,.94f);
        Line(x-size*.57f,y-size*.162f,x,y-size*.786f,1.93f,color);
        Line(x,y-size*.786f,x+size*.57f,y-size*.162f,1.93f,color);
        if(!both)return;
        Line(x-size*.57f,y+size*.162f,x,y+size*.786f,1.93f,color);
        Line(x,y+size*.786f,x+size*.57f,y+size*.162f,1.93f,color);
    }
    void CableChart(float x,float y,float zoom,Vector3 center,float w,float h,bool mini){
        foreach(var c in cables){
            if(c.crossing)continue;
            var at=ChartPoint(c.a,x,y,zoom,center);
            if(Abs(at.x-x)>w*.5f-9||Abs(at.y-y)>h*.5f-9)continue;
            bool pinned=c==waypoint;
            if(!mini&&cableLayer)continue;
            if(!mini&&!pinned)continue;
            int color=pinned?gold:c.rider!=null?muted:transit;
            if(pinned)Ring(at.x,at.y,12,1.91f,gold);
            CableIcon(at,color,mini?5.36f:8.51f);
        }
    }
    void CablePrompts(){
        if(arena!=1||Seat!=null)return;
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
            if(c.crossing&&Min(Distance(c.a,Focus),Distance(c.b,Focus))>17)continue;
            bool pinned=c==waypoint;
            bool upper=(c.b-Focus).sqrMagnitude<(c.a-Focus).sqrMagnitude;
            var p=c.Landing(upper);
            float d=(p-Focus).magnitude;
            if(!pinned&&(d>(c.crossing?13:32)||Abs(Focus.y-p.y)>7||!FreeLine(player.Eye,p+Up(1.05f))))continue;
            if(pinned&&d<2.66f){waypoint=null;pinned=false;}
            int hue=c.rider!=null?muted:pinned?gold:transit;
            if(!ScreenOf(p+Up(2.26f),out var pt)||pt.y<105||pt.y>H-184){
                if(!pinned)continue;
                int turn=DeltaAngle(yaw,Heading(p-Focus))<0?-1:1;
                pt=new Vector2(turn>0?W-98:98,H*.346f);
                Tri(pt.x+turn*81,pt.y,7,turn*90,gold);
            }
            if(Abs(pt.x-px)<63&&Abs(pt.y-py)<49)pt.y=py-81;
            if(d<2.64f)continue;
            if(d>18&&!pinned){CableIcon(pt,hue,8.35f);continue;}
            string tag=c.crossing?"滑索":upper?"下降":"上升";
            if(c.rider!=null)tag="使用中";else if(pinned)tag=c.label;
            float width=pinned?152:104;
            Box(pt.x-width*.5f,pt.y-13,width,26,ink,.902f);
            CableIcon(new Vector2(pt.x-width*.5f+13,pt.y),hue,7.83f);
            Bold(tag+" "+RoundToInt(d)+"m",pt.x+9,pt.y,13,hue,1);
        }
    }
    void SetWaypoint(Cable c){
        if(walking){WalkJump(c.index);return;}
        waypoint=waypoint==c?null:c;cableLayer=false;
        PageTo(Page.Play);
        Notify(waypoint==null?"缆绳标记已取消":"缆绳已标记    /    "+c.label,1.65f);
    }
    void CableOverlay(float x,float y,float zoom,float w,float h){
        var at=new Vector2[cables.Count];
        Box(x-w*.5f,y-h*.5f,w,h,ink,.416f);
        chartLimit=new Rect(x-w*.5f+6,y-h*.5f+6,w-12,h-12);
        textExclusions.Clear();
        for(int i=0;i<cables.Count;i++){
            var c=cables[i];
            at[i]=ChartPoint(c.a,x,y,zoom,default);
            if(c.crossing){
                var end=ChartPoint(c.b,x,y,zoom,default);
                Line(at[i].x,at[i].y,end.x,end.y,5,ink);
                Line(at[i].x,at[i].y,end.x,end.y,2.1f,hoist);
            }else ReserveLabel(at[i],19,21);
        }
        foreach(var s in sites)if(!s.closed){
            var p=ChartPoint(s.pos,x,y,zoom,default);
            Diamond(p.x,p.y,10,TintOf(s.owner));Bold(Letter(s.id),p.x,p.y,11,ink,1);
            ReserveLabel(p,21,21);
        }
        for(int i=0;i<cables.Count;i++){
            var c=cables[i];if(c.crossing)continue;
            var p=at[i];var target=FindLabel(p,111,25,false);
            cableButtons[i]=target;
            bool pin=c==waypoint;
            bool hot=Over(target.x-55,target.y-12,110,24)||Over(p.x-8,p.y-8,16,16);
            int hue=hot||pin?gold:transit;
            Line(p.x,p.y,target.x,target.y,1.42f,hue,.91f);
            if(pin)Ring(p.x,p.y,13.21f,2,gold);
            CableIcon(p,hue,8.153f);
        }
        var mark=ChartPoint(Focus,x,y,zoom,default);Tri(mark.x,mark.y,8.66f,yaw,gold);
        foreach(var c in cables){
            if(c.crossing)continue;
            var q=cableButtons[c.index];var p=at[c.index];
            bool hot=Over(q.x-55,q.y-12,110,24)||Over(p.x-8,p.y-8,16,16);
            bool on=c==waypoint||hot;
            Box(q.x-55,q.y-12,110,24,on?gold:ink,.976f);
            Box(q.x-55,q.y-12,3,24,on?gold:teal);
            Bold(c.label,q.x-47,q.y,13,on?ink:paper);
            Bold(RoundToInt(c.vertical)+"m",q.x+50,q.y,12,on?ink:teal,2);
            if(hot&&MayPress){SetWaypoint(c);return;}
        }
        Bold("N",x+w*.5f-15,y-h*.5f+17,14,white,1);
        Bold("缆绳路线",x-w*.5f+21,y-h*.5f+28,20,paper);
        Bold("标注高度为两端落差",x-w*.5f+21,y-h*.5f+54,14,muted);
    }
    void CableLegend(float x,float y){
        const float width=169;
        Box(x,y,width,4,teal);
        Bold("高低通路",x,y+27,20);
        CableIcon(new Vector2(x+10,y+61),teal,8.44f);
        Bold("升降缆绳   × 12",x+29,y+61,15,teal);
        Line(x+3,y+94,x+19,y+85,2.64f,hoist);
        Bold("楼间滑索   × 3",x+29,y+89,15,hoist);
        Text(vr?"B   挂接或反向":"E   挂接或反向",x,y+124,15,paper);
        Text(vr?"A   中途跳离":"空格   中途跳离",x,y+150,15,paper);
        if(Button(cableLayer?"返回据点图":"查看缆绳","L",x,y+173,width,cableLayer,41))cableLayer=!cableLayer;
        if(waypoint!=null){
            Bold("已标记   /   "+waypoint.label,x+1,y+245,14,gold);
            if(Button("清除标记","",x,y+266,width,false,38))waypoint=null;
        }
    }

}
