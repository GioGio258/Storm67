using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // The cockpit is assembled in camera space. Two mechanical pointers move with the drive model.
    class Cabin{
        public Transform root,needle,power,stick;
        public Rig host;
        public Renderer[] hull;
        public int style=-1,value=-1;
        public Mesh speed;
    }
    readonly Cabin cabin=new Cabin();
    void ClearCabin(){
        if(cabin.root)cabin.root.gameObject.SetActive(false);
        if(cabin.host!=null&&cabin.hull!=null)foreach(var x in cabin.hull)if(x)x.forceRenderingOff=false;
        cabin.host=null;cabin.hull=null;
    }
    void BuildCabin(Rig r){
        if(cabin.root){
            foreach(var filter in cabin.root.GetComponentsInChildren<MeshFilter>(true))Destroy(filter.sharedMesh);
            Destroy(cabin.root.gameObject);
        }
        cabin.value=-1;cabin.speed=null;
        cabin.root=Node("驾驶舱",default,cam.transform).transform;
        cabin.style=r.type;
        int pad=r.Heavy?0x3B4D50:r.Wing?0x263746:r.Rotor?0x404C5C:r.Boat?0xB6BAA8:0x554937;
        int edge=r.Heavy?0xC09046:r.Wing?0x64E7D7:r.Rotor?0x5FA9B9:r.Boat?0xDE612E:0xF5A039;
        const int carbon=0x101D23,steel=0x627279;
        var b=new Batch();
        void Tube(Vector3 u,Vector3 v,float w,float dep,int col,float alpha=1){
            var rot=Quaternion.FromToRotation(Vector3.up,v-u);
            b.Box((u+v)*.5f,V(w,(v-u).magnitude,dep),C(col,alpha),rot);
        }
        b.B(0,-1.03f,1.291f,4.994f,.442f,.377f,pad);
        b.B(0,-.872f,1.389f,4.889f,.092f,.192f,steel);
        b.B(0,-.87f,1.359f,3.862f,.083f,.147f,carbon);
        b.B(0,-.921f,1.183f,1.388f,.412f,.208f,carbon);
        b.B(0,-.718f,1.179f,1.341f,.04f,.23f,steel);
        b.B(0,-.728f,1.177f,1.201f,.012f,.28f,carbon);
        b.B(0,-.832f,1.043f,.454f,.189f,.071f,0x293F47);
        b.B(0,-.826f,.998f,.41f,.145f,.031f,0x09212B);
        for(int k=-6;k<=6;k++){
            b.B(k*.029f,-.864f,.979f,.021f,.017f,.011f,k>3?amber:teal,.143f);
            if(Abs(k)>3)b.B(k*.029f,-.79f,.979f,.013f,k%3==0?.043f:.014f,.011f,0x80DFE2,.18f);
        }
        for(int s=-1;s<=1;s+=2){
            float x=.434f*s;
            // Bezels, segmented scales, peripheral switches and canopy braces.
            b.B(x,-.811f,1.073f,.349f,.206f,.063f,pad);
            b.B(x,-.813f,1.027f,.33f,.175f,.037f,carbon);
            for(int j=-7;j<=7;j++){
                var q=Quaternion.Euler(0,0,j*9);
                var p=V(x,-.867f,1.003f)+q*Up(.126f);
                b.Box(p,V(.012f,j%3==0?.035f:.019f,.017f),C(j< -4?0xFF7042:0xB4E5DC,.188f),q);
            }
            b.B(x,-.867f,.968f,.064f,.056f,.032f,steel);
            b.B(s*.948f,-.924f,1.162f,.53f,.218f,.126f,pad);
            b.B(s*.942f,-.849f,1.11f,.501f,.066f,.067f,carbon);
            for(int i=0;i<6;i++){
                b.B(s*(.747f+.075f*i),-.85f,1.068f,.048f,.031f,.044f,i<2?edge:i%2==0?teal:dark,i%3==0?.151f:1);
                b.B(s*(.748f+.075f*i),-.931f,1.043f,.049f,.073f,.054f,i==0?amber:steel);
            }
            Tube(V(s*.669f,-.778f,1.216f),V(s*1.168f,-.854f,1.278f),.081f,.136f,pad);
            if(!r.Boat){
                float top=r.Wing?1.53f:r.Rotor?1.27f:1.41f;
                Tube(V(s*1.81f,-1.01f,1.266f),V(s*top,1.191f,1.297f),r.Heavy?.213f:.152f,.149f,pad);
                Tube(V(s*1.723f,-1.01f,1.211f),V(s*(top-.078f),1.191f,1.222f),.032f,.066f,carbon);
                Tube(V(s*1.816f,-1.001f,1.18f),V(s*(top+.017f),1.187f,1.202f),.027f,.028f,edge);
                b.B(s*1.397f,1.041f,1.351f,1.169f,.298f,.113f,pad);
                b.B(s*1.299f,.892f,1.304f,.866f,.044f,.058f,carbon);
                for(int j=0;j<4;j++)b.B(s*(1.135f+j*.094f),.961f,1.234f,.057f,.044f,.041f,j==3?amber:steel);
            }else{
                Tube(V(s*1.03f,-.868f,1.344f),V(s*1.692f,-.33f,1.156f),.089f,.102f,steel);
                Tube(V(s*1.674f,-.348f,1.136f),V(s*2.091f,-.348f,1.136f),.082f,.09f,edge);
            }
        }
        if(!r.Boat){
            b.B(0,1.119f,1.284f,2.77f,r.Heavy?.376f:.248f,.197f,pad);
            b.B(0,1.007f,1.228f,1.918f,.069f,.087f,carbon);
            if(r.Heavy)b.B(0,.957f,1.173f,1.71f,.032f,.086f,edge);
        }
        Windshield(r,b,pad,edge);
        b.Place("仪表台",Up(.074f),false,cabin.root,wrist);b.Reset();
        b.B(0,.066f,0,.013f,.119f,.012f,0xFFD05A,.125f);
        cabin.needle=b.Place("时速",V(-.434f,-.793f,.98f),false,cabin.root,wrist).transform;
        cabin.power=b.Place("动力",V(.434f,-.793f,.98f),false,cabin.root,wrist).transform;
        b.Reset();Wheel(r,b,pad,edge);
    }
    bool MountZoom=>Seat!=null&&!InLink&&(zoom>.38f||Seat.Wing&&aiming)&&Mounted(Seat,player.seat)!=MountMode.Transport;
    void CabinMotion(){
        if(!cockpit&&!MountZoom||Seat==null||!active||InLink){
            if(cabin.host!=null)ClearCabin();
            return;
        }
        var r=Seat;
        if(cabin.host!=r){
            ClearCabin();
            if(cabin.style!=r.type)BuildCabin(r);
            cabin.host=r;cabin.hull=r.go.GetComponentsInChildren<Renderer>(true);
            foreach(var x in cabin.hull)x.forceRenderingOff=true;
            cabin.root.gameObject.SetActive(true);
        }
        if(cabin.root.gameObject.activeSelf==MountZoom)cabin.root.gameObject.SetActive(!MountZoom);
        if(MountZoom)return;
        float travel=Clamp01(r.Speed/(throttle[r.type]*1.3f));
        float angle=Clamp(r.turnSpeed/95,-1,1);
        cabin.needle.localRotation=Quaternion.Euler(0,0,Lerp(62,-62,travel));
        cabin.power.localRotation=Quaternion.Euler(0,0,Lerp(62,-62,Clamp01(.72f*r.heat+.28f*Abs(r.gas))));
        Speedometer(r);
        cabin.stick.localRotation=Quaternion.Euler(3-r.bank*.16f,0,-angle*(r.Air?21:r.Heavy?17:48));
        float ratio=Tan(cam.fieldOfView*.5f*Deg2Rad)/.824f;
        cabin.root.localScale=V(.448f*ratio*cam.aspect/(16f/9),.448f*ratio,.448f);
        cabin.root.localPosition=V(0,.0027f*Sin(Time.time*11)*travel+.023f*ratio-.022f*zoom,0);
        cabin.root.localRotation=Quaternion.Euler(0,0,-angle*(r.Air?3.5f:r.Boat?2.54f:1.31f));
    }
    float CompassY=>Max(H*.18f,overtime?156:138);
    void Instruments(){
        Rig r=Seat;if(r==null||InLink||!cockpit&&!r.Air)return;
        float w=314,y=CompassY;
        int c=0xB5FFF0;
        Box(px-w*.5f,y-18,w,35,ink,.554f);
        float lo=Repeat(r.yaw,360),heading=r.Wing?lo:Repeat(yaw,360);
        string[] cardinals={"北","东北","东","东南","南","西南","西","西北"};
        for(int i=-42;i<=42;i++){
            int d=RoundToInt(heading)+i;
            if(d%5!=0)continue;
            float x=px+DeltaAngle(heading,d)*3.49f;
            Box(x,y+5,1.77f,d%15==0?9:5,c,.776f);
            if(d%15==0&&Abs(x-px)>28){
                int f=(d+720)%360;
                Bold(f%45==0?cardinals[f/45]:f.ToString("000"),x,y-6,11,c,1);
            }
        }
        Box(px-24,y-15,48,30,ink,.85f);Bold(RoundToInt(heading%360).ToString("000")+"°",px,y,15,gold,1);
        float pointerX=px+Clamp(DeltaAngle(heading,lo)*3.49f,-w*.5f,w*.5f);
        Tri(pointerX,y+16,6.3f,0,gold);
        if(!r.Air)return;
        for(int j=-1;j<=1;j+=2){
            float x=px+j*303;
            Box(x-37,py-13,74,26,ink,.747f);
            Bold(j==-1?RoundToInt(r.Speed*3.6f)+" km/h":RoundToInt(r.pos.y-WaterY)+" m",x,py,14,c,1);
            for(int i=-6;i<=6;i++){
                if(i==0)continue;
                Box(x-((i%3==0)?15:8),py+19*i,i%3==0?30:16,1.5f,ink,.83f);
                Box(x-((i%3==0)?15:8),py+19*i-1.6f,i%3==0?30:16,1.5f,c,.835f);
            }
            float level=py+Clamp(-Tan(pitch*Deg2Rad)*(.5f*H)/Tan(cam.fieldOfView*.5f*Deg2Rad),-149,149);
            float a=px+j*91,b=px+j*171;
            float bank=r.Wing?Tan(-r.roll*.51f*Deg2Rad)*j:0;
            float y1=level+bank*91,y2=level+bank*171;
            Line(a,y1,b,y2,3.2f,ink,.29f);
            Line(a,y1,b,y2,1.5f,c,.852f);
            Line(b,y2,b,y2+9,1.5f,c,.852f);
            if(r.Wing){
                for(int i=0;i<4;i++){
                    float next=a+j*(19+i*17);
                    float u=y1+bank*(19+i*17);
                    Line(next,u,next,u-4,1.38f,c,.84f);
                }
                if(j>0&&r.yVel!=0){
                    var depth=Clamp(-r.yVel*3.65f,-105,105);
                    Tri(x-24,py+depth,4.6f,90,Abs(r.yVel)>18?gold:c);
                }
            }
        }
    }
}
