using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{

    readonly List<Shell> bridges=new List<Shell>();
    void BuildBridges(){
        foreach(var c in crossings){
            int count=RoundToInt(c[5]);float length=(c[1]-c[0])/count,wide=c[4];
            bool main=wide>8;
            for(int j=0;j<count;j++){
                var pos=V(c[0]+(j+.5f)*length,c[3]-.14f,c[2]);
                string label=new[]{"雷达栈桥","北湾西桥","北湾东桥","西港木桥","沉船连桥"}[bridges.Count/4];
                var h=new Shell(pos,length,wide,1,0,0,label,bridges.Count){span=true,permanent=arena==0,resistance=main?.198f:.175f};
                h.go.layer=RoadLayer;
                h.B(0,-.214f,0,length,.488f,wide,main?0x685F50:metal,main?Matter.Timber:Matter.Frame,true);
                h.B(0,.079f,0,length,.122f,wide-.16f,main?0x957958:0x636256,Matter.Timber,true);
                int boards=RoundToInt(length/.34f);
                for(int k=0;k<boards;k++)
                    h.B((k+.5f)*length/boards-length*.5f,.14f,0,length/boards-.02f,.017f,wide-.55f,
                        k%5==1?0xAF906C:k%3==0?0x88715D:0x9C8061,Matter.Timber);
                for(int t=-1;t<=1;t+=2){
                    float z=t*(wide*.5f-.25f);
                    h.B(0,.151f,z-.32f*t,length,.01f,.116f,amber,Matter.Plaster);
                    if(main){
                        h.B(-length*.466f,-4.546f,z*.88f,.462f,9.08f,.52f,0x745846,Matter.Timber);
                        h.B(-length*.466f,-1.28f,0,.544f,.292f,wide,metal,Matter.Steel);
                    }else{
                        h.B(0,-.668f,z*.85f,length-.32f,.92f,.683f,0xD17D3E,Matter.Steel);
                        for(int k=-2;k<=2;k++)h.B(k*length*.192f,-.692f,z*.85f,.216f,.966f,.752f,metal,Matter.Frame);
                    }
                }
                RegisterSpan(h);
            }
        }
        if(arena==1){
            Walkway();StormDrain();
            // The voxelised escalator sometimes has two risers in adjacent 25 cm columns.
            // A continuous collision surface over the treads keeps avatars grounded.
            Approach(43.16f,54.65f);
            Approach(140.22f,128.59f);
        }else BridgePiers();
    }
    void Approach(float a,float b){
        float rise=7.49f;
        Vector3 u=V(179.07f,.04f,a),v=V(179.07f,rise+.04f,b);
        var go=Node("天桥踏步",(u+v)*.5f,null,RoadLayer);
        go.transform.rotation=Quaternion.LookRotation(v-u,Vector3.up);
        Solid(go,V(0,-.093f,0),V(6.26f,.186f,(v-u).magnitude));
    }
    void BridgePiers(){
        // Two permanent abutments retain the banks even if the full deck has fallen.
        var b=new Batch();var v=crossings[0];
        for(int s=-1;s<=1;s+=2){
            float a=s<0?v[0]:v[1];
            float z=v[2],x=a-s*.57f,ground=v[3];
            b.B(x,ground-5.77f,z,2.77f,10.05f,9.78f,0x806F5F);
            Solid(Node("桥台基础",V(x,ground-5.77f,z),null,RoadLayer),default,V(3.14f,10.15f,9.78f));
            for(int j=-4;j<=4;j++){
                float h=ground-1.42f;
                b.B(x-s*1.41f,h-4.34f,z+j*1.066f,.297f,8.85f,1.022f,(j&1)==0?0xA29B86:0x847E6C);
                b.B(x-s*1.537f,WaterY+.16f,z+j*1.066f,.172f,1.407f,1.045f,0x536860);
            }
            b.B(x,ground-1.47f,z,3.575f,.369f,9.96f,dark);
            b.B(x,ground-.97f,z,3.498f,.688f,10.14f,0x9E998E);
            for(int t=-1;t<=1;t+=2){
                float sz=z+t*4.44f;
                b.B(x,ground-5.34f,sz,3.89f,8.84f,.982f,0x88816E);
                b.B(x,ground-1.482f,sz,4.145f,.647f,1.204f,0x625E54);
                b.B(x,ground-.358f,sz,3.784f,1.676f,1.096f,0x9A9281);
                b.B(x,ground+.522f,sz,3.807f,.129f,1.137f,ivory);
                for(int j=-1;j<=1;j++){
                    b.B(x+j*1.279f,ground+.158f,sz,.747f,.52f,1.118f,j==0?amber:dark);
                }
                var support=Node("桥头护墩",V(x,ground-.417f,sz),null,RoadLayer);
                Solid(support,default,V(3.802f,2.095f,1.094f));
            }
        }
        b.Place("混凝土桥台",default);
    }
    void Walkway(){
        const float span=10.75f;
        for(int k=0;k<4;k++){
            var h=new Shell(V(179.07f,7.36f,70+span*(k+.5f)),7,span,1,0,0,"霓虹天桥",k){span=true,resistance=.16f};
            h.go.layer=RoadLayer;
            h.B(0,-.294f,0,6.51f,.76f,span,0x6C777B,Matter.Masonry,true);
            h.B(0,.103f,0,6.77f,.073f,span,0xBCB1AA,Matter.Tile,true);
            for(int s=-1;s<=1;s+=2){
                h.B(s*3.23f,-.28f,0,.51f,1.08f,span,0x4C6369,Matter.Frame,true);
                h.B(s*3.5f,-.037f,0,.053f,.116f,span,0x5DFFDF,Matter.Glass,false,.13f);
                h.B(s*3.515f,-.5f,0,.07f,.257f,span,0xED4873,Matter.Glass,false,.144f);
            }
            RegisterSpan(h);
        }
    }
    static readonly string[] digits={"75557","26227","71747","71717","55711","74717","74757","71111","75757","75717"};
    Shell Container(float x,float z,int color,bool across=false,float y=0){
        RepositionCargo(ref x,ref z);
        float w=across?6.26f:2.73f,d=across?2.73f:6.26f;
        var h=new Shell(AtGround(x,z,y),w,d,1,1,0,"中转箱",barriers.Count){clearable=true,resistance=.275f};
        void B(float a,float b,float c,float u,float v,float l,int col,bool solid=false,Matter kind=Matter.Timber){
            if(across)h.B(a,b,c,u,v,l,col,kind,solid);
            else h.B(c,b,a,l,v,u,col,kind,solid);
        }
        B(0,2.597f,0,6.23f,.186f,2.759f,color,true,Matter.Frame);
        B(0,.141f,0,6.212f,.241f,2.698f,dark,true,Matter.Frame);
        for(int s=-1;s<=1;s+=2){
            B(0,1.321f,1.286f*s,6.13f,2.429f,.154f,color,true,Matter.Masonry);
            for(int j=-7;j<=7;j++)B(j*.39f,1.327f,1.379f*s,.108f,2.196f,.067f,j%5==1?metal:color);
            for(int i=-1;i<=1;i+=2){
                B(3.017f*s,1.314f,.647f*i,.155f,2.414f,1.311f,color,true,Matter.Masonry);
                B(3.162f*s,1.341f,.474f*i,.135f,2.125f,.096f,metal);
                B(3.048f*s,1.34f,1.291f*i,.21f,2.699f,.215f,dark,true,Matter.Frame);
            }
            B(-1.869f,1.594f,1.437f*s,1.265f,.719f,.07f,ivory);
            for(int i=0;i<6;i++)B(-2.307f+i*.17f,1.621f,1.487f*s,.074f,.346f,.053f,i%2==1?oxide:dark);
        }
        h.Bake();barriers.Add(h);return h;
    }
    Shell ScreenWall(float x,float z,bool across,float broad=5,float high=1.243f,bool fort=false,int paint=0){
        float thick=fort?.486f:.82f;
        int col=paint==0?(arena==0?0xA29F8B:0xBE8A62):paint;
        var h=new Shell(AtGround(x,z),across?broad:thick,across?thick:broad,1,2,0,fort?"临时壁垒":"防浪墙",barriers.Count){resistance=fort?.41f:.34f,clearable=!fort};
        int n=Max(1,RoundToInt(broad/2));
        for(int i=0;i<n;i++){
            float w=broad/n,p=(i+.5f)*w-broad*.5f;
            void Bar(float offset,float lift,float u,float v,float d,int c,bool solid=false){
                if(across)h.B(p,lift,offset,u,v,d,c,solid?Matter.Masonry:Matter.Plaster,solid,fort&&!solid?.161f:1);
                else h.B(offset,lift,p,d,v,u,c,solid?Matter.Masonry:Matter.Plaster,solid,fort&&!solid?.161f:1);
            }
            Bar(0,high*.5f,w,high,thick*.662f,col,true);
            Bar(0,.15f,w,.298f,thick,col,true);
            Bar(0,high-.024f,w-.045f,.084f,thick*.718f,fort?paper:metal);
            for(int s=-1;s<=1;s+=2){
                Bar(s*thick*.346f,high*.718f,w-.105f,.174f,.044f,fort?skyLite:i%2==0?amber:dark);
                Bar(s*thick*.378f,high*.718f,w*.335f,.179f,.031f,ivory);
            }
        }
        h.Bake();barriers.Add(h);return h;
    }
    Shell mast;
    void Pad(float x,float z,int team){
        var b=new Batch();int c=TintOf(team);
        b.B(0,.039f,0,15,.08f,15,0x414F58);
        for(int i=0;i<60;i++){
            var rot=Y(i*6);
            b.Box(rot*V(0,.085f,6.14f),V(.571f,.021f,.23f),C(ivory),rot);
        }
        for(int i=-1;i<=1;i+=2){
            b.B(1.861f*i,.091f,0,.81f,.024f,5.941f,c);
            for(int j=-1;j<=1;j+=2){
                b.B(7.25f*i,.197f,7.25f*j,.354f,.361f,.369f,amber);
                b.B(7.25f*i,.421f,7.25f*j,.278f,.191f,.303f,0xFFE99C,.121f);
            }
        }
        b.B(0,.093f,0,3.911f,.028f,.833f,c);
        var go=b.Place("升降坪",AtGround(x,z),false);go.layer=RoadLayer;TeamSurface(go,team);
        Solid(go,Up(.041f),V(15,.082f,15));
    }

    void BuildOutposts(){
        ReadStreetPlan();
        if(arena==0){
            Radome();
            Container(75,184,0xAD5C36,true);
            Container(127,177,0x417273,true);
            Container(216,-90,0x8B6B42,true);
            Container(59,-138,0x70896A,true);
            Container(-159,-76,0xC9823A,true);
        }else{
            NeonTower();
            Container(61,94,0x2F6F72,true);
            Container(135,97,0x91434F,true);
            Container(213,71,0x416174,true);
            Container(-6,62,0xB87347,true);
        }
        Physics.SyncTransforms();Fortify();
    }
}
