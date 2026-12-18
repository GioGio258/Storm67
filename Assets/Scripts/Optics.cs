using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Original profiles for the twelve voxel tools. Magnification is the ratio
    // of projected sizes at screen centre, independent of the chosen base FOV.
    readonly struct LensSpec {
        public readonly float power,hip,ads,rise,cap,settle,walk;
        public readonly int tone;
        public LensSpec(float zoom,float free,float sight,float bloom,float maximum,float decay,float movement,int colour){
            power=zoom;hip=free*.001f;ads=sight*.001f;rise=bloom*.001f;
            cap=maximum*.001f;settle=decay*.001f;walk=movement*.001f;tone=colour;
        }
    }
    static readonly LensSpec[] lenses={
        new LensSpec(2.5f, 9.2f,1.08f,2.1f,15.2f,21,8.7f,0xFF743F),
        new LensSpec(3.6f,15.8f,1.52f,1.85f,21.8f,15,12.4f,0xFFBD49),
        new LensSpec(2.3f, 7.8f,1.23f,1.71f,16.3f,26,6.8f,0x75FFCB),
        new LensSpec(7.5f,29.3f,.145f,5.2f,24,17,19.1f,0xFF5836),
        new LensSpec(2, 6.2f,1.37f,3.54f,15.7f,33,5.9f,0xF9D55B),
        new LensSpec(2.1f, 5.7f,1.98f,1.48f,13.1f,28,5.4f,0x71F7FA),
        new LensSpec(2.2f,22.4f,9.12f,4.23f,19.4f,24,10.6f,0xFF9054),
        new LensSpec(3,14.4f,.42f,3.34f,15.3f,18,14.3f,0xF77B63),
        new LensSpec(2.15f,6.5f,1.76f,1.65f,14.2f,26,5.8f,0x9EFF9B),
        new LensSpec(2.65f,8.4f,1.19f,1.97f,16.7f,26,7.3f,0xFF7238),
        new LensSpec(2.9f,13.7f,.77f,3.12f,18.3f,17,10.1f,0x84E7FF),
        new LensSpec(2.05f,25.8f,11.38f,4.87f,20.6f,23,11.6f,0xE2F942)
    };
    static bool Launcher(int k)=>k==Lob||k==Rocket;
    static bool HasLens(int k)=>k>=0&&(k<FirearmCount||Launcher(k));
    static float LensPower(int k)=>k==Lob?2:k==Rocket?2.45f:k>=0&&k<FirearmCount?lenses[k].power:1;
    static string LensLabel(int k)=>LensPower(k).ToString("0.##")+"×";
    static float LensFov(float standard,int k)=>2*Rad2Deg*Atan(Tan(standard*Deg2Rad*.5f)/LensPower(k));
    bool GlassView=>Seat==null&&player!=null&&HasLens(player.Spell)&&zoom>.405f&&!BoltReveal&&!Reviewing&&Time.time>=throwEnd;
    float SpreadOf(Unit a,float ads){
        if(a.kit>1)return 0;
        var s=lenses[a.Spell];
        float bloom=Max(0,a.bloom-s.settle*Max(0,Time.time-a.settleAt));
        float posture=a.prone?.63f:a.duck?.81f:1;
        float motion=a.sprinting?1.69f:Clamp01(a.speed/5.38f);
        float free=s.hip+bloom+s.walk*motion;
        float steady=s.ads+bloom*.268f+s.walk*motion*.29f;
        return Lerp(free,steady,ads)*posture;
    }
    Vector3 Deviate(Unit a,Quaternion q,Vector3 direction,bool local){
        var s=lenses[a.Spell];
        float spread=SpreadOf(a,local?SmoothStep(0,1,zoom):.52f);
        float remaining=Max(0,a.bloom-s.settle*Max(0,Time.time-a.settleAt));
        float rise=s.rise;
        if(InfantryTuning67.Get(a.Spell,out var tune)&&tune.hipBloom>0)
            rise*=Lerp(1,tune.bloom/tune.hipBloom,local?SmoothStep(0,1,zoom):.52f);
        a.bloom=Min(s.cap,remaining+rise);
        a.settleAt=Time.time+(InfantryTuning67.Get(a.Spell,out _)?0:Min(.26f,delay[a.Spell]+.074f));
        Vector2 v=Random.insideUnitCircle*spread;
        return (direction+q*V(v.x,v.y,0)).normalized;
    }
    void DrawGlass(int k){
        if(!GlassView)return;
        float t=SmoothStep(0,1,InverseLerp(.405f,.93f,zoom));
        int tint=Launcher(k)?k==Lob?0xFFCF5A:teal:lenses[k].tone;
        float power=LensPower(k);
        bool high=power>=3.5f,wide=power<2.32f;
        float radius=H*(high?.376f:wide?.322f:.347f)*Lerp(.843f,1,t);
        int n=120;
        Vector2 c=new Vector2(px,py);
        float outer=radius+(high?26:18);
        float limit=Sqrt(px*px+py*py)+6;
        float shadow=high?k==3?.953f:.711f:.337f;
        var zero=C(0x051721,0);var vignette=C(0x123947,.347f*t);
        var edge=C(0x050D12,.975f*t);var back=C(0x02070A,t*shadow);
        for(int i=0;i<n;i++){
            Vector2 Axis(int j){
                float a=j*(2*PI/n);
                var unit=new Vector2(Cos(a),Sin(a));
                if(wide||k==Lob||k==9){
                    float x=unit.x*unit.x,y=unit.y*unit.y;
                    unit*=Pow(x*x+y*y,-.25f);
                    unit.y*=.837f;
                }
                return unit;
            }
            Vector2 u=Axis(i),v=Axis(i+1);
            void Band(float inner,float extent,Color from,Color to){
                ui.Four(c+u*inner,c+u*extent,c+v*extent,c+v*inner,from,to,to,from);
            }
            Band(.747f*radius,radius,zero,vignette);
            Band(radius,radius+4,edge,edge);
            float light=Clamp01(.51f-.5f*u.y-u.x*.276f);
            var ridge=Color.Lerp(C(0x172327,t),C(0x576469,t),light);
            Band(radius+4,radius+6,C(0x213540,t),ridge);
            Band(radius+6,outer-3,C(0x151F24,t),C(0x263138,t));
            Band(outer-3,outer,ridge,edge);
            Band(outer,limit,back,back);
            if((high||k==7)&&i%3==0)
                Line(px+u.x*(outer-11),py+u.y*(outer-11),px+u.x*(outer-5),py+u.y*(outer-5),2.1f,0x859497,.59f*t);
        }
        float top=py+radius*(wide||k==Lob||k==9?.837f:1)-25;
        Box(px-43,top-12,86,24,ink,.862f*t);
        Bold(LensLabel(k),px,top,15,tint,1);
        for(int side=-1;side<=1;side+=2){
            float u=px+side*(radius+10);
            Box(u-8,py-26,16,52,0x152229,t);
            for(int j=-1;j<=1;j++)Box(u-4,py+j*9-1,8,2,0x657580,t*.78f);
        }
    }
    void OpticReticle(int k,float x,float y){
        int paint=Launcher(k)?k==Lob?0xFFCC46:0x72FFE4:lenses[k].tone;
        float alpha=SmoothStep(.36f,1,zoom);
        void Stroke(float a,float b,float c,float d,float w=1.5f,bool bright=true){
            Line(x+a,y+b,x+c,y+d,w+2.06f,0x07121A,alpha*.818f);
            Line(x+a,y+b,x+c,y+d,w,bright?paint:0xD5E5D9,alpha);
        }
        void Arc(float r,float angle,float part,float w=2){
            Ring(x,y,r+1.18f,w+2.36f,0x0B181E,part,.82f*alpha,angle);
            Ring(x,y,r,w,paint,part,alpha,angle);
        }
        if(k==3||k==7){
            float reach=H*(k==3?.377f:.348f);
            for(int s=-1;s<=1;s+=2){
                Line(x+s*reach,y,x+s*9,y,1.55f,ink);
                float endV=s>0?reach-41:reach;
                Line(x,y+s*endV,x,y+s*9,1.55f,ink);
                Line(x+s*reach,y,x+s*reach*.574f,y,5,ink);
                if(k==3)Line(x,y+s*endV,x,y+s*reach*.64f,4.5f,ink);
                for(int j=1;j<=7;j++){
                    float tick=s*j*(k==3?18:14);
                    float d=j%2==0?6:3;
                    Line(x+tick,y-d,x+tick,y+d,1.72f,ink);
                    Line(x-d,y+tick,x+d,y+tick,1.72f,ink);
                }
            }
            if(k==7)Arc(31,PI*.591f,.82f,1.4f);
        }else if(k==1||k==10||k==Rocket){
            for(int s=-1;s<=1;s+=2){
                Stroke(s*6,7,0,1,2.3f);
                Stroke(s*18,0,s*(k==1?111:67),0,1.69f,false);
                Stroke(s*37,0,s*37,-6,1.2f,false);
                if(k==10)Stroke(s*24,-12,s*15,-4);
            }
            for(int j=1;j<=(k==1?4:3);j++)Stroke(-3-j*2,15*j,3+j*2,15*j,1.35f,j==1);
            if(k==Rocket){Bracket(x,y,74,16,paint);Arc(31,-.68f,.217f);}
        }else if(k==Lob){
            for(int s=-1;s<=1;s+=2){
                Stroke(9*s,0,40*s,0);Stroke(29*s,-6,29*s,6,1.69f);
                Stroke(12*s,12*s,17*s,17*s,1.3f,false);
            }
            Arc(25,PI*.598f,.4f);Arc(25,-PI*.397f,.392f);
            for(int j=1;j<=3;j++)Stroke(-j*4,25+12*j,j*4,25+12*j,1.7f,false);
        }else if(k==6||k==11){
            int count=k==6?4:6;
            for(int i=0;i<count;i++)Arc(k==6?29:37,(i+.16f)*PI*2/count,.68f/count,2.86f);
            if(k==11)Arc(13,0,1,1.2f);
        }else if(k==4){
            Stroke(-16,7,0,14,2);Stroke(16,7,0,14,2);
        }else if(k==5||k==8){
            for(int s=-1;s<=1;s+=2){
                if(k==5){Stroke(21*s,0,8*s,0,2);Stroke(21*s,-4,21*s,4);}
                else {Stroke(s*16,-9,s*10,-3,2);Stroke(s*16,9,s*10,3,2);}
            }
            if(k==5)Stroke(0,10,0,22,2);
        }else if(k==9){
            Arc(20,PI*.19f,.81f,2.56f);Stroke(0,-29,0,-12);
        }else{
            for(int s=-1;s<=1;s+=2){
                if(k==2)Arc(19,PI*(.29f+s*.5f),.415f,2.39f);
                else Stroke(s*35,0,s*15,0);
            }
            if(k==0){Arc(12,0,1,1.53f);Stroke(0,15,0,35);}
        }
        float dot=k==3?1.45f:2;
        Box(x-dot-1,y-dot-1,dot*2+2,dot*2+2,ink,.852f);
        Box(x-dot,y-dot,dot*2,dot*2,paint);
    }
}
