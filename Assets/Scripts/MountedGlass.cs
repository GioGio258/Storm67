using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // All glyphs share one unobstructed aim pixel. The four diagonal lanes
    // around it stay free for hit feedback. Dark keylines survive pale sky.
    void Stroke(float a,float b,float c,float d,int tone=paper,float thick=1.72f){
        Line(px+a,py+b,px+c,py+d,thick+2.42f,ink,.79f);
        Line(px+a,py+b,px+c,py+d,thick,tone,.98f);
    }
    void SightArc(float radius,float from,float fraction,int color,float stroke=2){
        if(fraction<=.001f)return;
        Ring(px,py,radius+1.21f,stroke+2.42f,ink,fraction,.79f,from);
        Ring(px,py,radius,stroke,color,fraction,.99f,from);
    }
    void Caption(string phrase,float offset,int tone,float width=202){
        Box(px-width*.5f,py+offset-14,width,28,ink,.79f);
        Box(px-width*.5f,py+offset-14,3,28,tone);
        Bold(phrase,px,py+offset,14,tone,1);
    }
    void MarkCells(int n,int remaining,float y,float spacing=13){
        for(int j=0;j<n;j++){
            float x=px+(j-(n-1)*.5f)*spacing;
            Box(x-spacing*.46f,py+y-4,spacing*.92f,8,ink,.87f);
            Box(x-spacing*.31f,py+y-2,spacing*.62f,4,j<remaining?teal:0x627882);
        }
    }
    void HeatGlyph(Rig r,MountMode mode){
        float heat=Clamp01(r.heat);
        bool hot=Time.time<r.cooldown;
        int tint=hot?coral:heat>.76f?gold:teal;
        if(mode==MountMode.Belt){
            float spread=7.5f+heat*5;
            for(int s=-1;s<=1;s+=2){
                Stroke(s*spread,0,s*(spread+12),0,paper,2);
                Stroke(0,s*spread,0,s*(spread+8));
                Stroke(26*s,-2,26*s,2,teal);
            }
            SightArc(32,PI*.645f,.355f,mid);
            if(heat>.005f)SightArc(32,PI*(1-.355f*heat),.355f*heat,tint,2.65f);
        }else if(mode==MountMode.WingAuto){
            // Banked wings and a heat scale read independently of the horizon.
            float bank=-r.roll*Deg2Rad,cos=Cos(bank),sin=Sin(bank);
            void WingLine(float a,float b,float c,float d,int col){
                Stroke(a*cos-b*sin,b*cos+a*sin,c*cos-d*sin,d*cos+c*sin,col,1.95f);
            }
            for(int s=-1;s<=1;s+=2){
                SightArc(24,PI*(s*.5f-.262f),.262f,paper);
                WingLine(s*30,0,s*52,0,teal);WingLine(s*52,0,s*63,-7,teal);
                WingLine(s*34,4,s*41,4,paper);
            }
            Stroke(0,-25,0,-34,teal);
            SightArc(36,.76f*PI,.24f,mid,3);
            SightArc(36,.76f*PI,.24f*heat,tint,3);
        }else{
            for(int i=0;i<3;i++){
                float rad=i*2*PI/3;
                SightArc(23,rad+.119f,.294f,paper);
                Stroke(25*Sin(rad),-25*Cos(rad),36*Sin(rad),-36*Cos(rad),teal,2.24f);
            }
            SightArc(31,.68f*PI,.32f,mid,2.5f);
            SightArc(31,.68f*PI,.32f*heat,tint,2.5f);
        }
        if(hot)Caption("冷却中   "+(r.cooldown-Time.time).ToString("F1")+" s",66,coral,135);
    }
    bool CoversVehicleSight(Vector2 screen,float halfWidth,float halfHeight){
        if(Seat==null)return false;
        var w=Mounted(Seat,player.seat);
        if(w==MountMode.Transport)return false;
        float w2=w==MountMode.Tracker?111:w==MountMode.Television?134:w==MountMode.Cursor?89:65;
        float h2=w==MountMode.Tracker?114:w==MountMode.Television||w==MountMode.Cursor?94:55;
        return Abs(screen.x-px)<w2+halfWidth&&screen.y>py-74-halfHeight&&screen.y<py+h2+halfHeight;
    }
    void DropCue(){
        // A moving gold ring is the only sight during preview. Never paint a
        // plausible-looking fallback at screen centre when no surface was found.
        if(!ShowDropCue){Caption("暂无预判落点",71,muted,171);return;}
        var point=cam.WorldToViewportPoint(dropPreviewPoint);
        float x=point.x*W,y=(1-point.y)*H;
        if(point.z<=0||x<36||x>W-36||y<36||y>H-36){
            Caption("预判落点在视野外",71,gold,186);return;
        }
        Ring(x,y,18,5.5f,ink,1,.93f);Ring(x,y,18,2.5f,gold);
        Diamond(x,y,5.3f,ink);Diamond(x,y,3.3f,gold);
        for(int i=0;i<4;i++){
            float u=i==0?-1:i==1?1:0,v=i==2?-1:i==3?1:0;
            Line(x+u*13,y+v*13,x+u*24,y+v*24,4.5f,ink,.95f);
            Line(x+u*13,y+v*13,x+u*24,y+v*24,2,gold);
        }
        float labelX=Clamp(x,83,W-83),labelY=y>H-101?y-47:y+47;
        Box(labelX-72,labelY-13,144,26,ink,.87f);
        Bold(vr?"预判落点":"预判落点  ·  左键",labelX,labelY,14,gold,1);
    }
    void MountedSight(Rig r){
        var b=r.bay;
        var w=Mounted(r,player.seat);
        if(w==MountMode.Transport)return;
        int dot=gold;
        switch(w){
            case MountMode.Cannon:{
                bool ready=Time.time>=r.shotAt&&r.shells>0;
                float loaded=r.shells>0?1-Clamp01((r.shotAt-Time.time)/r.period):Clamp01(r.supply);
                for(int s=-1;s<=1;s+=2){
                    Stroke(s*11,0,s*52,0);
                    Stroke(s*55,0,s*62,-6,teal);
                    for(int k=0;k<3;k++){
                        float d=(21+k*12)*s;
                        Stroke(d,-3,d,3,k==1?teal:paper,1.4f);
                    }
                    Stroke(s*8,8,s*2,3,ready?teal:gold,2.3f);
                    for(int j=0;j<3;j++)Stroke(s*3,18+j*11,s*(13-3*j),18+j*11);
                }
                if(!ready){
                    SightArc(29,-PI*.289f,.289f,mid,2.8f);
                    SightArc(29,-PI*.289f,.289f*loaded,gold,2.8f);
                }else Stroke(0,-17,0,-8,teal,2);
                break;
            }
            case MountMode.Belt:case MountMode.Auto:case MountMode.WingAuto:
                HeatGlyph(r,w);break;
            case MountMode.Cluster:{
                int count=b.cued>0?b.cued:Time.time<r.shotAt?0:Min(4,r.shells);
                for(int s=-1;s<=1;s+=2){
                    Stroke(10*s,-6,17*s,-6);Stroke(10*s,6,17*s,6);
                    Stroke(23*s,-14,31*s,-8,teal);Stroke(31*s,-8,31*s,8,teal);
                    Stroke(31*s,8,23*s,14,teal);
                    Stroke(0,s*9,0,s*17);
                }
                for(int i=0;i<4;i++){
                    int slot=(i+b.port)&3;
                    float u=((slot&1)==0?-1:1)*(41+9*(slot/2));
                    Stroke(u,-7,u,7,i<count?teal:0x627882,4.4f);
                }
                if(count==0)SightArc(27,.72f*PI,.28f*(r.shells>0?1-Clamp01((r.shotAt-Time.time)/r.period):r.supply),gold);
                break;
            }
            case MountMode.Lobber:case MountMode.Mortar:{
                bool high=w==MountMode.Mortar;
                int n=RapidCount(r);
                int count=b.salvo>0?b.salvo:Time.time<b.auxAt?0:Min(n,b.auxiliary);
                if(high){
                    SightArc(31,-PI*.556f,.158f,paper);
                    SightArc(31,PI*.241f,.158f,paper);
                    for(int j=-1;j<=1;j+=2){
                        Stroke(0,11*j,0,23*j,teal);
                        for(int k=0;k<4;k++)Stroke(37*j,k*9, (k%2==0?47:42)*j,k*9,paper,1.46f);
                    }
                }else{
                    for(int j=-1;j<=1;j+=2){
                        Stroke(9*j,0,29*j,0);
                        Stroke(29*j,0,38*j,-9,teal);
                        Stroke(29*j,0,38*j,9,teal);
                        for(int k=0;k<3;k++)Stroke(3*j,13+k*9,(14-k*3)*j,13+k*9,paper,1.4f);
                    }
                }
                MarkCells(n,count,high?-38:45,high?21:12);
                break;
            }
            case MountMode.Cursor:{
                bool guiding=b.cursor!=null&&b.cursor.active;
                int tint=guiding?teal:Time.time>=b.seekAt&&b.seek>0?paper:gold;
                float extent=guiding?29:36;
                for(int s=-1;s<=1;s+=2)for(int j=-1;j<=1;j+=2){
                    Stroke(9*s,(extent-9)*j,(extent-9)*s,9*j,tint,2.08f);
                    Stroke(5*s,(extent+1)*j,16*s,(extent-10)*j,teal,1.3f);
                }
                for(int s=-1;s<=1;s+=2){
                    Stroke(s*31,0,s*46,0,tint);Stroke(0,s*10,0,s*16,tint);
                }
                Caption(guiding?"引导中":b.seek==0?"陶氏导弹补充":Time.time<b.seekAt?"装填":"左键 发射",65,tint,173);
                dot=guiding?teal:gold;
                break;
            }
            case MountMode.WingDrop:{
                if(DropView){DropCue();return;}
                int paint=b.drop>0?teal:gold;
                for(int s=-1;s<=1;s+=2){
                    for(int n=0;n<3;n++)Stroke(0,s*(18+14*n),0,s*(25+14*n),paper,1.6f);
                    Stroke(s*8,0,s*23,0,paint,2);
                    Stroke(s*17,-5,s*17,5,paint,1.6f);
                    SightArc(31,(.5f*s-.16f)*PI,.16f,paint,2);
                }
                Caption(b.drop>0?(vr?"500 磅炸弹   /   瞄准预览":"500 磅炸弹   /   右键预览"):"已投放   /   返航",71,paint,234);
                dot=paint;break;
            }
            case MountMode.Tracker:{
                bool ready=b.progress>=1;
                int tone=ready?coral:b.target!=null?gold:paper;
                float size=Lerp(71,35,b.progress);
                Bracket(px,py,size,17,ink,4.6f);Bracket(px,py,size,17,tone,2);
                if(b.target!=null&&ScreenOf(b.target.pos+Up(b.target.height*.52f),out var t)){
                    Bracket(t.x,t.y,18,8,ink,3.9f);Bracket(t.x,t.y,18,8,tone,1.9f);
                    SightArc(27,0,b.progress,tone,3.1f);
                }else SightArc(13,0,1,teal,1.5f);
                string hint=b.seek==0?"制导导弹补充":Time.time<b.seekAt?"装填":!aiming?"右键 瞄准":
                    b.target==null?(b.scan.y<.25f?"平视":b.scan.y>90?"后下方":"机腹"):ready?"已锁定  左键发射":"锁定  "+Min(HoldCourse-.1f,b.progress*HoldCourse).ToString("F1")+" / "+HoldCourse.ToString("F1")+" s";
                Caption(hint,95,tone,211);
                if(aiming){
                    float u=px-76,v=py+117;
                    Box(u-3,v-3,158,9,ink,.74f);
                    Box(u,v,152,2,blue,.5f);
                    for(int j=0;j<=4;j++)Box(u+38*j-1,v-2,2,6,paper,.9f);
                    Box(px+b.scan.x/ScanPan*76-2,v-4,4,10,teal);
                }
                dot=ready?coral:gold;break;
            }
            case MountMode.Television:{
                Bracket(px,py,31,12,ink,4.39f);Bracket(px,py,31,12,teal);
                for(int s=-1;s<=1;s+=2){
                    Stroke(10*s,0,23*s,0);Stroke(0,10*s,0,18*s);
                }
                if(InLink){
                    for(int i=-1;i<=1;i+=2)for(int j=-1;j<=1;j+=2){
                        float u=px+i*W*.348f,v=py+j*H*.286f;
                        Line(u,v,u-i*41,v,3,teal,.81f);Line(u,v,u,v-j*24,3,teal,.81f);
                    }
                    Caption("TV  "+Max(0,remote.end-Time.time).ToString("F1")+" s",-H*.29f,teal);
                    Caption("右键 返回",78,paper,120);
                }else Caption("TV",56,teal,80);
                break;
            }
        }
        Diamond(px,py,4.12f,ink,.98f);
        Diamond(px,py,2.62f,dot);
    }
}
