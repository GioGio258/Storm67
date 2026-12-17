using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // During use the graded foundation sits just below the first stair.
    // It belongs to the numbered shell and leaves with a complete collapse.
    void StationPad(Shell h,int trim){
        float w=h.width+.148f,d=h.depth+.148f;
        var q=new Batch();
        q.B(0,-.146f,0,w,.336f,d,0x4B5050);
        const int n=10;
        int[] cols=arena==0?new[]{0x7B8078,0x797D74,0x747A73}:new[]{0x8B8580,0x928C86,0x87827B};
        for(int x=0;x<n;x++)for(int j=0;j<n;j++)
            q.B(((x+.5f)/n-.5f)*w,.039f,((j+.5f)/n-.5f)*d,w/n-.021f,.034f,d/n-.021f,cols[(x*13+j*7+x*j)%3]);
        for(int s=-1;s<=1;s+=2){
            q.B(0,.067f,s*(d*.5f-.263f),3.26f,.031f,.447f,metal);
            q.B(0,.086f,s*(d*.5f-.356f),3.146f,.023f,.069f,amber);
            q.B(s*1.35f,.067f,0,.068f,.017f,d-.52f,0xC4BD9C);
            q.B(s*1.433f,.067f,0,.088f,.016f,d-.52f,trim);
            for(int j=0;j<7;j++){
                q.Box(V((j-3)*.295f,.07f,s*4.86f),V(.156f,.02f,.266f),C(ivory),Y(29));
            }
        }
        var pad=q.Place("观测站地基",default,false,h.go.transform);
        h.foundationSkin=pad.GetComponent<MeshFilter>().sharedMesh;
        Solid(pad,Up(-.125f),V(w,.361f,d));
    }
    // Interior fittings live in their own storey, so a damaged floor takes its furnishings with it.
    void Fittings(Shell h,int level,int code,int trim,float a,float b){
        float y=level*4;
        int accent=level%2==0?trim:amber;
        float xx=-a+1.236f;
        void Kit(float x,float up,float z,float w,float ht,float d,int color,bool solid=false,float emission=1){
            h.B(x,y+up,z,w,ht,d,color,emission<.65f?Matter.Glass:solid?Matter.Timber:Matter.Plaster,solid,emission);
        }
        // Racks by the corner. Keep both main axes and both ends of the stairs free.
        Kit(xx,1.553f,2.822f,1.813f,.113f,1.416f,dark);
        if((code+level)%3!=0){
            Kit(xx,1.707f,2.819f,.388f,.387f,.26f,metal);
            Kit(xx,2.182f,2.782f,1.679f,.93f,.208f,dark,true);
            Kit(xx,2.193f,2.658f,1.461f,.721f,.071f,0x214D55,false,.557f);
            for(int j=0;j<7;j++){
                float value=.084f+((j*13+3*code)%8)*.047f;
                Kit(xx-.537f+j*.124f,1.967f+value*.5f,2.606f,.089f,value,.063f,0x4AB6B7,false,.178f);
            }
            Kit(xx+.437f,2.416f,2.602f,.387f,.113f,.062f,0xFFD269,false,.143f);
            for(int j=0;j<3;j++)Kit(xx+.418f,2.261f-j*.092f,2.612f,.393f,.029f,.059f,0x58999D,false,.221f);
            Kit(xx,1.637f,2.301f,1.297f,.061f,.364f,0x142C39);
            for(int j=0;j<3;j++)Kit(xx,1.681f,2.198f+j*.093f,1.208f,.032f,.037f,0x67807D);
        }else{
            for(int j=-1;j<=1;j++){
                float x=xx+j*.57f;
                Kit(x,2.275f,2.876f,.527f,1.371f,1.22f,metal,true);
                Kit(x,2.359f,2.241f,.447f,1.085f,.088f,dark);
                for(int k=0;k<6;k++){
                    Kit(x,1.938f+.153f*k,2.185f,.391f,.064f,.039f,0x425560);
                    Kit(x+.121f,1.949f+.153f*k,2.156f,.057f,.031f,.024f,(k+j)%4==0?amber:teal,false,.174f);
                }
            }
        }
        if(level%2==0){
            for(int j=-1;j<=1;j+=2){
                Kit(xx+.614f*j,.751f,-3.466f,.121f,1.54f,1.729f,0x544B3D);
                Kit(xx,1.374f*j*.45f+.778f,-3.466f,1.802f,.103f,1.771f,0x7B532E);
            }
            Kit(xx+.132f,1.795f,-3.612f,.93f,.625f,.777f,trim,true);
            Kit(xx+.132f,2.124f,-3.612f,.98f,.078f,.838f,dark);
            Kit(xx+.132f,1.822f,-3.202f,.371f,.19f,.048f,ivory);
        }
        if(level>0){
            // Central operations panel with shelves under the opposite window.
            Kit(0,1.067f,b-.594f,2.793f,1.06f,.326f,metal,true);
            Kit(0,1.549f,b-.895f,2.981f,.165f,.936f,trim,true);
            Kit(0,2.338f,b-.499f,2.381f,1.064f,.187f,0x164355,false,.561f);
            for(int j=0;j<7;j++){
                Kit(-.876f+j*.283f,2.227f+.126f*Sin(j*1.38f),b-.613f,.289f,.069f,.066f,0x4BCFCA,false,.138f);
            }
            Kit(0,2.713f,b-.645f,1.911f,.063f,.091f,0xE2B358,false,.184f);
            for(int j=0;j<3;j++)Kit(0,1.677f,b-.734f-j*.148f,2.36f,.063f,.091f,metal);
            Kit(-a+.736f,.485f,0,.736f,.924f,2.784f,0x84613A,true);
            Kit(-a+.644f,1.221f,0,.56f,1.527f,2.715f,dark,true);
            for(int j=0;j<3;j++)Kit(-a+.24f,.914f+j*.48f,0,.962f,.082f,2.792f,trim);
            for(int j=0;j<5;j++)Kit(-a+1.062f,1.165f,-.935f+j*.469f,.29f,.348f,.335f,j%2==0?amber:ivory);
        }
        // Two surface conduits and cross braces leave at least three metres of clearance.
        for(int s=-1;s<=1;s+=2){
            Kit(-.716f+s*.114f,3.546f,0,.156f,.165f,b*2-.971f,s==1?accent:metal);
            Kit(0,3.44f,s*(b-.368f),3.161f,.372f,.247f,dark);
            Kit(0,3.409f,s*(b-.226f),2.88f,.103f,.072f,accent,false,.133f);
            Kit(-1.343f,3.642f,s*(b*.392f),a*2-3.817f,.187f,.311f,metal);
            if(level==0)Kit(0,3.386f,s*(b-.513f),1.076f,.165f,.09f,0x49DEA3,false,.164f);
        }
        float x1=a-3.54f;
        // A low toe strip marks the stairwell. No collision against the player capsule.
        Kit(x1-.13f,.043f,0,.182f,.076f,7.912f,dark);
        for(int j=0;j<10;j++)Kit(x1-.13f,.093f,-3.576f+j*.784f,.184f,.043f,.486f,amber);
        for(int k=0;k<4;k++){
            Kit(a-2.27f,.019f,-4.238f-k*.077f,.277f+k*.279f,.03f,.084f,0xF9BC47);
        }
        for(int j=0;j<6;j++){
            Kit(a-.771f,1.164f+j*.387f,-2.16f+.716f*j,.094f,.123f,.591f,0xFFE9B8,false,.143f);
            Kit(a-.607f,1.118f+j*.387f,-2.16f+.716f*j,.232f,.29f,.739f,metal);
        }
    }
    void Cornice(Shell h,int n,int code,float a,float b,int trim){
        float y=n*4;
        // Distinct rooftop equipment, sunshades and utility lines break up the skyline.
        if((code&1)==0){
            h.B(-1.56f,y+.312f,2.82f,1.461f,.636f,2.346f,dark,Matter.Timber,true);
            h.B(-1.56f,y+.696f,2.82f,1.492f,.163f,2.448f,ivory,Matter.Timber);
            for(int j=0;j<7;j++)h.B(-1.56f,y+.806f,1.86f+j*.311f,1.291f,.11f,.214f,metal);
            h.B(-2.992f,y+.226f,2.497f,2.841f,.341f,.306f,trim,Matter.Timber);
            h.B(-4.419f,y+.229f,.977f,.317f,.363f,3.317f,trim,Matter.Timber);
        }
        if(code%3==1){
            int count=arena==1?7:4;
            for(int j=0;j<count;j++){
                float z=-2.56f+j*.813f;
                h.B(-2.677f,y+2.644f-j*.097f,z,5.49f,.193f,.758f,0x254972,Matter.Glass,true,.522f);
                h.B(-2.677f,y+2.659f-j*.097f,z+.389f,5.54f,.115f,.093f,ivory);
                for(int k=-1;k<=1;k++)h.B(-2.64f+1.531f*k,y+2.758f-j*.097f,z,.049f,.059f,.76f,metal);
            }
            for(int i=-1;i<=1;i+=2){
                h.B(-2.67f+i*2.35f,y+1.319f,-2.351f,.182f,2.674f,.192f,metal,Matter.Steel,true);
                h.B(-2.67f+i*2.35f,y+1.088f,-2.79f+count*.811f,.176f,2.235f,.187f,metal,Matter.Steel,true);
            }
        }else if(code%3==2){
            for(int s=-1;s<=1;s+=2){
                h.B(s*1.161f,y+1.678f,b-.611f,.127f,3.414f,.144f,dark,Matter.Timber);
                h.B(s*1.163f,y+3.377f,b-.611f,.149f,.251f,.157f,0xFC481A,Matter.Glass,false,.18f);
            }
            h.B(0,y+2.339f,b-.621f,3.424f,1.771f,.249f,trim,Matter.Timber,true);
            h.B(0,y+2.309f,b-.461f,3.216f,1.576f,.116f,metal);
            Number(h,code,0,y+2.347f,b-.368f,.229f,ivory,1);
        }
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<n;j++){
                h.Floor(j);h.B(s*(a-.706f),j*4+1.995f,b+.179f,.183f,3.98f,.214f,metal);
                h.B(s*(a-.706f),j*4+.716f,b+.171f,.249f,.144f,.279f,ivory);
            }
            if(n>=2)for(int j=1;j<n;j++){
                h.Floor(j);
                float y0=j*4;
                for(int t=-1;t<=1;t+=2){
                    float x=s*(a*.5f+.569f);
                    if(code%3==0||arena==1){
                        h.B(x,y0+3.213f,(b+.529f)*t,a-1.397f,.137f,1.247f,trim,Matter.Timber);
                        h.B(x,y0+3.28f,(b+1.099f)*t,a-1.347f,.155f,.232f,dark);
                        for(int k=0;k<4;k++)h.B(x,y0+3.131f,(b+.118f+k*.249f)*t,a-1.779f,.068f,.093f,ivory);
                    }
                    h.B(s*(a+.11f),y0+1.131f,t*.943f,.421f,1.137f,.724f,metal);
                    for(int k=0;k<4;k++)h.B(s*(a+.347f),y0+.739f+k*.207f,t*.945f,.062f,.102f,.573f,dark);
                }
            }
        }
        h.Floor(n-1);
    }
}
