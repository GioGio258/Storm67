using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline {
    // All measurements are relative to the rendered image, including the small bench preview.
    float StockAperture(float power,float size){
        if(power==1)return 0;
        float baseRadius=power>=8?.342f:power>=3?.303f:power==1.5f?.254f:.223f;
        return Min(.409f,baseRadius*(1+.38f*(size-1)));
    }
    float SightClearance {
        get{
            if(!GlassView||vr||player.Spell>=FirearmCount)return 0;
            int k=player.Spell;
            if(!ActiveArmView)return H*Max(.115f,StockAperture(LensPower(k),installed[k].Size));
            return H*Max(.118f*installed[k].Size,shownArm.Opening);
        }
    }
    void Receiver(float x,float y,float height,float start,float width,float alpha){
        float end=height*.5f,depth=end-start;
        if(depth<=0)return;
        float foot=width+depth*.29f;
        Vector2 P(float s,float d)=>new Vector2(x+s*Lerp(width,foot,d),y+start+d*depth);
        ui.Four(P(-1,0),P(1,0),P(1,1),P(-1,1),C(0x28353D,alpha),C(0x202C33,alpha),C(0x070F16,alpha),C(0x101D25,alpha));
        for(int side=-1;side<=1;side+=2){
            ui.Shape(P(.74f*side,0),P(.95f*side,0),P(.95f*side,1),P(.74f*side,1),C(0x111B23,alpha));
            Line(x+side*width,y+start,x+side*foot,y+end,1.3f,0x5C6870,.71f*alpha);
        }
        for(int j=0;j<6;j++){
            float d=(j+1)/8f;
            ui.Shape(P(-.65f,d),P(.65f,d),P(.65f,d+.058f),P(-.65f,d+.058f),C(0x0E1820,alpha));
            var a=P(-.65f,d);var b=P(.65f,d);
            Line(a.x,a.y,b.x,b.y,1,0x54646B,.87f*alpha);
        }
    }
    void SightGlyph(int i,float x,float y,int col){
        if(i==0){
            for(int s=-1;s<=1;s+=2)Line(x+s*10,y-2,x+s*10,y+6,3,col);
            Line(x-10,y+6,x+10,y+6,2,col);Line(x,y-6,x,y+3,3,col);
            return;
        }
        if(i==1||i==2||i==5){
            if(i==2)for(int j=0;j<4;j++)Ring(x,y,8,1.6f,col,.205f,1,(j*.5f+.045f)*PI);
            else Ring(x,y,10,1.9f,col,i==1?.59f:.75f,1,(i==1?-.59f:-.75f)*PI);
        }
        for(int s=-1;s<=1;s+=2){
            if(i==3||i==5)Line(x+5*s,y+4,x,y-1,1.8f,col);
            if(i==2||i>=4&&i!=5)Line(x+4*s,y,x+11*s,y,i==6?2.5f:1.5f,col);
            if(i>=6&&i!=7)Line(x,y+4*s,x,y+11*s,1.5f,col);
            if(i==8)Line(x+7*s,y-3,x+7*s,y+3,1.3f,col);
        }
        if(i==4)Line(x,y+4,x,y+10,1.6f,col);
        if(i==7||i==9)for(int j=1;j<=3;j++){
            float d=i==7?6-j:j+1;
            Line(x-d,y+j*3,x+d,y+j*3,1.2f,col);
        }
        if(i!=3&&i!=5)Ring(x,y,i==1?2.3f:1.6f,1.6f,col);
    }
    void VoxelIron(float x,float y,float height,float size,float alpha){
        float u=height*size*.001f;
        void Face(float x0,float y0,float x1,float y1,float lean,int tone){
            ui.Shape(new Vector2(x+x0*u,y+y0*u),new Vector2(x+x1*u,y+y0*u),
                new Vector2(x+(x1+lean)*u,y+y1*u),new Vector2(x+(x0-lean)*u,y+y1*u),C(tone,alpha));
        }
        Receiver(x,y,height,111*u,85*u,alpha);
        Face(-4,1,4,42,3,0x0F181D);Face(-15,41,15,69,12,0x162128);
        Face(-2,3,2,15,0,0xCCD9C4);
        Face(-81,64,81,126,13,0x1C292E);
        Face(-88,99,88,113,4,0x101B21);
        Face(-82,103,82,106,1,0x4C5C64);
        for(int s=-1;s<=1;s+=2){
            float c=s*55;
            Face(c-29,5,c+29,63,10,0x0F191F);
            Face(c-28,5,c+28,9,1,0x5F7379);
            Face(c-22,11,c+22,58,6,0x26333B);
            for(int j=0;j<5;j++)Face(c-12+s*8,19+j*6,c+12+s*8,21+j*6,0,0x172127);
            Ring(x+s*39*u,y+20*u,4.1f*u,4.1f*u,0xE1EEDB,1,alpha);
        }
    }
    // Shared lens treatment for the bench and live ADS. The outer shading terminates
    // at the preview rectangle so it cannot bleed onto adjacent controls.
    void SightHousing(SightSetup config,float x,float y,float width,float height,float opening,bool model,float alpha){
        var opt=sightList[config.index];
        if(opt.iron){
            if(!model)VoxelIron(x,y,height,config.Size,alpha);
            return;
        }
        if(opening<=0||alpha<=0)return;
        float radius=height*opening;
        bool tube=opt.power>=3;
        float rim=height*(model?.005f:tube?.032f:.021f);
        float shade=tube?(opt.power>=8?.76f:opt.power>=5?.49f:.29f):0;
        bool square=opt.power==1.5f||opt.power==1.25f;
        var center=new Vector2(x,y);
        var shadow=C(0x030A10,shade*alpha);
        var edge=C(0x071119,alpha);
        const int count=112;
        Vector2 Border(Vector2 v)=>center+v*(.5f*Min(width/Max(.0001f,Abs(v.x)),height/Max(.0001f,Abs(v.y))));
        Vector2 Axis(int i){
            var a=GlassAxis(i,count,square);
            if(opt.power==1.25f)a.y*=.87f;
            return a;
        }
        Vector2 a=Axis(0);
        for(int i=1;i<=count;i++){
            var b=Axis(i);
            void Band(float lo,float hi,Color c,Color d){
                ui.Four(center+a*lo,center+a*hi,center+b*hi,center+b*lo,c,d,d,c);
            }
            float light=Clamp01(.42f-a.y*.65f-a.x*.31f);
            var rimLight=Color.Lerp(C(0x16242A,alpha),C(0x758388,alpha),light);
            Band(radius*.77f,radius,C(0x132637,0),C(0x133442,.31f*alpha));
            Band(radius,radius+rim*.23f,edge,edge);
            Band(radius+rim*.23f,radius+rim*.36f,rimLight,edge);
            Band(radius+rim*.36f,radius+rim,C(0x202C33,alpha),edge);
            if(!model){
                Band(radius+rim*.85f,radius+rim,rimLight,edge);
                if(tube&&i%3==0)Band(radius+rim*.48f,radius+rim*.78f,C(0x3A494E,alpha),edge);
            }
            if(tube)ui.Shape(center+a*(radius+rim),Border(a),Border(b),center+b*(radius+rim),shadow);
            a=b;
        }
        if(model)return;
        float foot=radius*(square?(opt.power==1.25f?.72f:.837f):1)+rim*.73f;
        float depth=Min(height*.5f-foot,.064f*height);
        Receiver(x,y,height,foot+depth*.86f,radius*.4f,alpha);
        Box(x-radius*.41f,y+foot,radius*.82f,depth,0x111C23,alpha);
        Box(x-radius*.31f,y+foot+depth*.27f,radius*.62f,depth*.17f,0x34464B,alpha);
        for(int s=-1;s<=1;s+=2){
            float dx=radius*.334f*s;
            Ring(x+dx,y+foot+.54f*depth,depth*.145f,depth*.145f,0x56666B,1,alpha);
            Line(x+dx-depth*.09f,y+foot+.54f*depth,x+dx+depth*.09f,y+foot+.54f*depth,1.2f,0x09141A,alpha);
        }
    }

    void SightMark(int gun,SightSetup config,float x,float y,float height,float opening,float alpha=1){
        if(alpha<=0)return;
        var opt=sightList[config.index];
        int style=config.mark,colour=markColours[config.tint];
        float u=height/768f;
        float w=Max(1.14f,1.52f*u),edge=Max(.61f,.87f*u);
        float reach=opening>0?opening*height*.98f:22*u;
        int dark=0x061015;
        void Lit(float a,float b,float c,float d){
            var p=new Vector2(x+a*u,y+b*u);var q=new Vector2(x+c*u,y+d*u);
            ui.ReticleStroke(p,q,w+2*edge,C(dark,.87f*alpha));
            ui.ReticleStroke(p,q,w,C(colour,alpha));
        }
        void Arc(float r,float first,float span){
            r*=u;
            Ring(x,y,r+edge,w+2*edge,dark,span,.86f*alpha,first*PI);
            Ring(x,y,r,w,colour,span,alpha,first*PI);
        }
        void Etch(float a,float b,float c,float d,float thickness=1.14f){
            float pen=Max(1.23f,thickness*u*1.26f);
            var p=new Vector2(x+a,y+b);var q=new Vector2(x+c,y+d);
            ui.ReticleStroke(p,q,pen+Max(1.45f,u),C(0xDFEFEB,.28f*alpha));
            ui.ReticleStroke(p,q,pen,C(dark,.98f*alpha));
        }
        void Chevron(){
            Lit(-7,6,0,0);Lit(0,0,7,6);
        }
        if(style==0&&opt.iron&&gun==4){
            for(int side=-1;side<=1;side+=2){
                float dx=side*height*config.Size*.021f,dy=height*config.Size*.008f;
                float rr=Max(1,2.25f*u*config.Size);
                Ring(x+dx,y+dy,rr+.8f,rr+.8f,0x141D21,1,alpha);
                Ring(x+dx,y+dy,rr,rr,0xDEF0D6,1,alpha);
            }
        }
        if(style==4){Chevron();return;}
        if(style==2)Arc(13,0,1);
        if(style==0){
            switch(config.index){
                case 1: Arc(12,-.61f,.61f);break;
                case 2:
                    for(int j=0;j<4;j++)Arc(16,j*.5f+.035f,.215f);
                    for(int s=-1;s<=1;s+=2){Lit(15*s,0,21*s,0);Lit(0,15*s,0,21*s);}
                    break;
                case 3: Chevron();return;
                case 4: Lit(-20,0,-10,0);Lit(10,0,20,0);Lit(0,10,0,19);break;
                case 5:
                    Arc(21,-.744f,.744f);Chevron();
                    for(int s=-1;s<=1;s+=2)Etch(29*u*s,0,reach*s,0,1.7f);
                    for(int j=1;j<=4;j++){
                        float b=(5+j*11)*u;
                        Etch((j-6)*u,b,(6-j)*u,b);
                    }
                    return;
                case 6: case 7: case 8: case 9:
                    float pitch=Min(reach*.137f, (opt.power>=8?17:16)*u);
                    for(int s=-1;s<=1;s+=2){
                        float end=reach*s;
                        Etch(7*u*s,0,end,0);
                        if(config.index!=7)Etch(0,7*u*s,0,end);
                        if(config.index==6){
                            Etch(end*.48f,0,end,0,4.6f);
                            if(s>0)Etch(0,end*.48f,0,end,4.6f);
                        }
                        for(int j=1;j<=(config.index>=8?6:3);j++){
                            float v=s*j*pitch;
                            float tick=u*(j%2==0?5:3);
                            Etch(v,-tick,v,tick);
                            if(config.index!=7)Etch(-tick,v,tick,v);
                            if(config.index<8)continue;
                            Etch(v-.5f*s*pitch,-1.6f*u,v-.5f*s*pitch,1.6f*u);
                            if(config.index==9&&j>1&&j<=5){
                                for(int m=1;m<j;m++){
                                    float dx=s*m*pitch;
                                    Etch(dx-1.25f*u,j*pitch,dx+1.25f*u,j*pitch,1.45f);
                                }
                            }
                        }
                    }
                    if(config.index==7){
                        for(int j=1;j<=5;j++){
                            float at=j*pitch,half=(13-1.6f*j)*u;
                            Etch(-half,at,half,at);Etch(0,at-3*u,0,at+2*u);
                        }
                    }
                    break;
            }
        }
        if(style==3||style==0&&config.index==6){
            for(int s=-1;s<=1;s+=2){
                if(style==3&&opt.power>=3){Etch(11*u*s,0,reach*s,0);Etch(0,11*u*s,0,reach*s);}
                Lit(4*s,0,12*s,0);Lit(0,4*s,0,12*s);
            }
        }
        float dot=Max(1.28f,(style==1?2.25f:opt.power>=8?1.65f:opt.iron?1.58f:1.89f)*u);
        ui.ReticleDot(new Vector2(x,y),dot+edge,C(dark,.94f*alpha));
        ui.ReticleDot(new Vector2(x,y),dot,C(colour,alpha));
    }
}
