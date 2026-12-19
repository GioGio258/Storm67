using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Different silhouettes frame the road, water and sky without moving the reticle.
    void Windshield(Rig r,Batch m,int pad,int edge){
        const int carbon=0x122126,black=0x09161E,steel=0x7C8580,pale=0xDFE1C7;
        void Link(Vector3 a,Vector3 b,float w,float depth,int paint){
            m.Box((a+b)*.5f,V(w,(a-b).magnitude,depth),C(paint),Quaternion.FromToRotation(Vector3.up,b-a));
        }
        for(int s=-1;s<=1;s+=2){
            float x=s*1.001f;
            // Captive bolts, vent combs and marker diodes.
            for(int i=0;i<9;i++){
                m.B(x+s*.031f*(i-4),-.759f,1.055f,.022f,.041f,.111f,carbon);
                m.B(x+s*.031f*(i-4),-.74f,1.051f,.016f,.007f,.092f,steel);
            }
            if(r.Heavy){
                if(s<0)m.B(0,.841f,1.18f,3.664f,.184f,.194f,pad);
                if(s<0)m.B(0,.745f,1.122f,3.592f,.043f,.126f,carbon);
                if(s<0)m.B(0,.711f,1.197f,3.641f,.038f,.139f,0x6B6850);
                Link(V(s*1.543f,-.89f,1.126f),V(s*1.33f,.871f,1.147f),.273f,.188f,pad);
                Link(V(s*1.38f,-.91f,1.176f),V(s*1.171f,.761f,1.192f),.055f,.161f,carbon);
                for(int i=0;i<8;i++){
                    m.B(s*(1.315f+i*.022f),.683f-.178f*i,1.034f,.041f,.042f,.037f,steel);
                    m.B(s*(1.321f+i*.022f),.685f-.178f*i,1.013f,.02f,.017f,.016f,black);
                }
                for(int i=0;i<11;i++)m.B(s*(.226f+i*.096f),.827f,1.061f,.046f,.024f,.014f,i%3==2?steel:carbon);
                m.B(s*1.19f,-.673f,1.082f,.42f,.162f,.225f,pad);
                for(int j=0;j<6;j++)m.B(s*(1.061f+.046f*j),-.647f,.96f,.028f,.049f,.026f,j<4?0x96E4A2:0xCC873C,.159f);
            }else if(r.Wing){
                Link(V(1.79f*s,-.61f,1.299f),V(s*1.25f,.672f,1.253f),.104f,.151f,carbon);
                Link(V(s*1.25f,.672f,1.253f),V(s*.58f,1.18f,1.232f),.104f,.151f,carbon);
                Link(V(s*1.224f,.682f,1.17f),V(s*.55f,1.19f,1.15f),.021f,.064f,edge);
                m.B(.646f*s,-.755f,1.121f,.479f,.332f,.173f,carbon);
                m.B(.646f*s,-.747f,1.027f,.44f,.289f,.03f,0x062936);
                for(int i=0;i<15;i++){
                    float t=.458f+i*.027f;
                    float step=.079f+.085f*Sin(i*.549f+.413f*s);
                    m.B(t*s,-.786f+step*.42f,.998f,.014f,Max(.023f,step),.023f,i%5==0?gold:teal,.24f);
                    m.B(t*s,-.849f,.996f,.018f,.012f,.021f,i%3==0?paper:steel,.43f);
                }
                Link(V(.237f*s,-.603f,1.162f),V(.284f*s,-.312f,1.236f),.034f,.051f,steel);
                Link(V(.284f*s,-.312f,1.236f),V(.178f*s,-.259f,1.244f),.018f,.021f,edge);
                for(int k=0;k<6;k++)m.B(s*(.275f+k*.033f),-.655f,1.041f,.017f,.038f,.012f,k>3?teal:0x398498,.138f);
            }else if(r.Rotor){
                Link(V(1.48f*s,.221f,1.213f),V(s*.63f,1.084f,1.258f),.118f,.158f,carbon);
                Link(V(1.495f*s,.249f,1.164f),V(s*.647f,1.113f,1.214f),.046f,.113f,steel);
                Link(V(1.733f*s,-.067f,1.213f),V(s*1.084f,.977f,1.258f),.061f,.131f,pad);
                m.B(.816f*s,.994f,1.136f,.864f,.263f,.138f,carbon);
                m.B(.742f*s,.88f,1.083f,.692f,.042f,.089f,pad);
                for(int i=0;i<10;i++)m.B((.41f+i*.067f)*s,.882f,1.018f,.038f,.03f,.056f,i%3==2?0x479396:steel);
                m.B(s*.776f,-.75f,1.116f,.362f,.317f,.164f,carbon);
                m.B(s*.776f,-.746f,1.021f,.317f,.269f,.031f,0x0B222F);
                for(int i=0;i<11;i++){
                    float a=Sin(i*.784f)*.037f;
                    m.B(s*(.647f+i*.026f),-.745f+a,.991f,.016f,.109f+2*a,.029f,i>7?gold:0x7BD69D,.162f);
                }
            }else if(r.Boat){
                Link(V(1.36f*s,-.744f,1.17f),V(s*1.818f,.839f,1.269f),.078f,.09f,steel);
                Link(V(.681f*s,-.777f,1.28f),V(s*1.878f,-.425f,1.276f),.035f,.086f,carbon);
                m.B(s*1.32f,-.856f,1.208f,.283f,.285f,.242f,pale);
                m.B(s*1.321f,-.761f,1.199f,.295f,.05f,.256f,edge);
                m.B(s*1.313f,-.681f,1.217f,.198f,.114f,.172f,steel);
                for(int k=0;k<4;k++)m.B(s*1.315f,-.668f+.036f*k,1.216f,.215f,.02f,.189f,carbon);
                m.B(s*1.309f,-.564f,1.218f,.266f,.052f,.166f,steel);
                m.B(.694f*s,-.649f,1.252f,.19f,.174f,.137f,carbon);
                m.B(.694f*s,-.554f,1.251f,.135f,.062f,.129f,s==1?0x47D9A2:0xFF6950,.135f);
            }else{
                float mt=0;
                m.B(s*1.508f,.14f,1.104f,.215f,.396f,.107f,black);
                m.B(s*1.516f,.151f,1.048f,.195f,.353f,.042f,0x40535D);
                m.B(s*1.526f,.232f,1.016f,.174f,.116f,.023f,0x748891);
                Link(V(s*(1.409f-mt),-.68f,1.093f),V(s*(1.266f-mt),.705f,1.131f),.057f,.079f,carbon);
                Link(V(s*(1.438f-mt),-.68f,1.101f),V(s*(1.295f-mt),.705f,1.142f),.039f,.134f,edge);
                for(int j=0;j<2;j++){
                    m.B((1.385f+j*.059f-mt)*s,-.113f-.45f*j,1.046f,.105f,.068f,.061f,pad);
                    m.B((1.385f+j*.059f-mt)*s,-.113f-.45f*j,1.009f,.026f,.027f,.026f,pale);
                }
                m.B(s*.822f,.949f,1.137f,.708f,.176f,.142f,pad);
                m.B(s*.818f,.869f,1.103f,.738f,.049f,.132f,carbon);
                for(int i=0;i<6;i++)m.B(s*(.618f+.067f*i),.851f,1.041f,.047f,.011f,.068f,i==0?edge:steel);
                Link(V(s*1.17f,-.825f,1.301f),V(s*.492f,-.684f,1.274f),.018f,.04f,black);
                Link(V(s*1.25f,-.782f,1.307f),V(s*.245f,-.726f,1.277f),.038f,.045f,carbon);
            }
        }
        if(!r.Heavy&&!r.Air&&!r.Boat){
            m.B(0,.913f,1.13f,.106f,.182f,.088f,pad);
            m.B(0,.822f,1.081f,.54f,.116f,.084f,carbon);
            m.B(0,.829f,1.036f,.466f,.084f,.022f,0x425560);
            m.B(0,.84f,1.021f,.434f,.022f,.024f,0x678098);
        }
    }

    void Wheel(Rig r,Batch m,int pad,int edge){
        const int carbon=0x141E27,steel=0x657077,leather=0x202B2C;
        bool rim=!r.Air&&!r.Heavy;
        float radius=r.Boat?.37f:.388f;
        if(rim){
            for(int j=0;j<40;j++){
                var q=Quaternion.Euler(0,0,(j-20)*9);
                bool knot=j%10==0;
                m.Box(q*Up(radius),V(.069f,.053f,.063f),C(j==20?edge:leather),q);
                if(knot)m.Box(q*Up(radius),V(.058f,.044f,.069f),C(j==20?gold:steel),q);
            }
        }
        for(int s=-1;s<=1;s+=2){
            float x=radius*s;
            var q=Quaternion.Euler(0,0,s*(rim?8:26));
            m.Box(V(x*.668f,.043f,.009f),V(.27f,.072f,.071f),C(steel),q);
            m.Box(V(x*.716f,.048f,-.027f),V(.16f,.061f,.029f),C(carbon),q);
            m.B(x,.029f,0,.074f,rim?.201f:.348f,.085f,pad);
            m.B(x,.186f,-.02f,.079f,.057f,.078f,carbon);
            if(!rim){
                m.B(x,.214f,-.011f,.121f,.079f,.091f,carbon);
                m.B(x,.239f,-.046f,.054f,.027f,.04f,s<0?teal:edge);
                m.B(x+.041f*s,.182f,-.059f,.025f,.032f,.037f,amber);
            }
            // On desktop the control and the driver's hands are separate meshes.
            if(vr){
                m.B(x,.08f,-.043f,.113f,.184f,.117f,leather);
                m.B(x+s*.014f,.081f,-.101f,.092f,.135f,.035f,0x434A3B);
                for(int i=0;i<4;i++){
                    m.B(x-s*.012f,.026f+i*.039f,.014f,.131f,.035f,.101f,0x313D38);
                    m.B(x+s*.059f,.026f+i*.039f,-.05f,.018f,.033f,.072f,0x70705A);
                }
                m.Box(V(x-s*.066f,.094f,-.06f),V(.057f,.135f,.064f),C(0x474E42),Quaternion.Euler(0,0,31*s));
                m.B(x,-.032f,-.078f,.139f,.061f,.138f,carbon);
                m.Box(V(x+s*.019f,-.141f,-.104f),V(.141f,.163f,.142f),C(0x555943),Quaternion.Euler(12,0,14*s));
            }
        }
        m.B(0,0,0,.387f,.125f,.096f,carbon);
        m.B(0,.039f,-.046f,.117f,.029f,.029f,edge);
        cabin.stick=m.Place("方向控制",V(0,rim?-.878f:-.769f,.865f),false,cabin.root,wrist).transform;
        DriverHands67(radius,false,rim);
    }
    readonly Batch readout=new Batch();
    readonly int[] codes={63,6,91,79,102,109,125,7,127,111};
    void Speedometer(Rig r){
        int speed=RoundToInt(r.Speed*3.6f);
        if(cabin.value==speed)return;
        cabin.value=speed;
        var m=readout;m.Reset();
        int col=r.Heavy?0xFFCE75:r.Boat?0x80DFEC:r.Air?teal:0xE9F4DE;
        for(int j=2;j>=0;j--){
            int mask=codes[speed%10];
            for(int k=0;k<7;k++){
                bool wide=k==0||k==3||k==6,lit=(mask&(1<<k))!=0;
                float x=(j-1)*.063f+(wide?0:k<3?.021f:-.021f);
                float y=k==0?.04f:k==3?-.04f:k==6?0:k==1||k==5?.02f:-.02f;
                m.B(x,y,0,wide?.035f:.009f,wide?.009f:.034f,.009f,lit?col:0x233640,lit?.116f:1);
            }
            speed/=10;
        }
        if(!cabin.speed){
            var go=m.Place("数字仪表",V(0,-.71f,.956f),false,cabin.root,wrist);
            cabin.speed=go.GetComponent<MeshFilter>().sharedMesh;cabin.speed.MarkDynamic();
        }else m.Bake(cabin.speed);
    }

}
