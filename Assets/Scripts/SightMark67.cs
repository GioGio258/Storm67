using UnityEngine;
using static UnityEngine.Mathf;

public partial class Frontline {
    // Scale the display only. The camera, spread and ballistics use their own units.
    float StockAperture(float power,float size){
        float baseRadius=power>=3.5f?.376f:power<2.32f?.322f:.347f;
        return Min(.432f,baseRadius*(1+.38f*(size-1)));
    }
    void SightMark(int gun,SightSetup config,float x,float y,float height,float opening,float alpha=1){
        var option=sightList[gun][config.index];
        int style=config.mark,colour=markColours[config.tint];
        if(style==0)style=option.iron?1:option.power>=3?3:
            (option.id=="eotechxps3_base"||option.title=="EOTech XPS3"||Approximately(option.power,1.25f)?2:1);
        float u=height/768f;
        float stroke=Max(1.1f,1.65f*u),outline=Max(.72f,u);
        float reach=opening>0?opening*height*.925f:19*u;
        float r=Min(13*u,reach*.80f);
        void LinePair(float a,float b,float c,float d){
            Line(x+a,y+b,x+c,y+d,stroke+2*outline,0x070E13,.87f*alpha);
            Line(x+a,y+b,x+c,y+d,stroke,colour,alpha);
        }
        if(style==2){
            Ring(x,y,r+outline,stroke+2*outline,0x070E13,1,.92f*alpha);
            Ring(x,y,r,stroke,colour,1,alpha);
        }
        if(style==3){
            for(int i=-1;i<=1;i+=2){
                float edge=reach*i;
                if(opening>0&&option.power>=3){
                    Line(x+6*u*i,y,x+edge,y,stroke,0x061016,.94f*alpha);
                    Line(x,y+6*u*i,x,y+edge,stroke,0x061016,.94f*alpha);
                    for(int j=1;j<=3;j++){
                        float v=edge*j*.222f;
                        float tick=(j==2?4:2.8f)*u;
                        Line(x+v,y-tick,x+v,y+tick,stroke,0x061016,alpha);
                        Line(x-tick,y+v,x+tick,y+v,stroke,0x061016,alpha);
                    }
                    edge=Min(13*u,.2f*reach)*i;
                }
                LinePair(5*u*i,0,edge,0);
                LinePair(0,5*u*i,0,edge);
            }
        }else if(style==4){
            LinePair(-9*u,8*u,0,0);LinePair(0,0,9*u,8*u);
            return;
        }
        if(option.iron&&gun==4&&config.mark==0){
            // Index marks sit on either side of the revolver's rear notch.
            for(int side=-1;side<=1;side+=2){
                float dx=side*height*config.Size*.021f,dy=height*config.Size*.008f;
                float rr=Max(1,2.25f*u*config.Size);
                Ring(x+dx,y+dy,rr+.8f,rr+.8f,0x141D21,1,alpha);
                Ring(x+dx,y+dy,rr,rr,0xDEF0D6,1,alpha);
            }
        }
        float dot=Max(1.35f,(style==1?2.35f:1.95f)*u);
        Ring(x,y,dot+outline,dot+outline,0x070E13,1,.95f*alpha);
        Ring(x,y,dot,dot,colour,1,alpha);
    }
}
