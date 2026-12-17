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
                    h.B(0,.26f,z,length,.34f,.43f,main?0x674F3E:ivory,Matter.Timber,true);
                    h.B(0,.151f,z-.32f*t,length,.01f,.116f,amber,Matter.Plaster);
                    h.B(0,.806f,z,length,.126f,.163f,dark,Matter.Frame,true);
                    h.B(0,1.237f,z,length,.128f,.135f,main?ivory:amber,Matter.Frame,true);
                    for(int k=-2;k<=2;k++){
                        float x=k*length*.211f;
                        h.B(x,.816f,z,.166f,1.1f,.19f,metal,Matter.Frame,true);
                        if(k%2==0){
                            h.B(x,.41f,z,.229f,.51f,.27f,amber,Matter.Plaster);
                            h.B(x,1.356f,z,.151f,.122f,.17f,0xFFE581,Matter.Glass,false,.123f);
                        }
                    }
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
                h.B(s*3.29f,1.23f,0,.136f,.115f,span,ivory,Matter.Steel,true);
                h.B(s*3.5f,-.037f,0,.053f,.116f,span,0x5DFFDF,Matter.Glass,false,.13f);
                h.B(s*3.515f,-.5f,0,.07f,.257f,span,0xED4873,Matter.Glass,false,.144f);
                for(int j=0;j<7;j++){
                    float a=(j-3)*span/7;
                    h.B(3.21f*s,.671f,a,.135f,1.08f,span/7-.092f,0x498999,Matter.Glass,true,.495f);
                    h.B(3.26f*s,.778f,a+span/14,.13f,1.333f,.137f,dark,Matter.Frame,true);
                }
            }
            RegisterSpan(h);
        }
    }
    static readonly string[] digits={"75557","26227","71747","71717","55711","74717","74757","71111","75757","75717"};
    static void Number(Shell h,int val,float x,float y,float z,float unit,int color,int face=-1){
        string code=val.ToString("00");
        for(int j=0;j<code.Length;j++){
            string f=digits[code[j]-'0'];
            for(int r=0;r<5;r++)for(int k=0;k<3;k++){
                if(((f[r]-'0')&(4>>k))==0)continue;
                h.B(x-face*unit*((j-(code.Length-1)*.5f)*4+k-1),y+(2-r)*unit,z,unit*1.013f,unit*1.012f,.056f,color,Matter.Plaster,false,.16f);
            }
        }
    }
    Shell Station(float x,float z,int n,int trim,int code,float width=14,float depth=14){
        var h=new Shell(AtGround(x,z),width,depth,n,0,0,"观测站 "+code,blocks.Count){guarded=ProtectedLot(x,z)};
        float a=width*.5f,b=depth*.5f;
        StationPad(h,trim);
        int roof=arena==0?0xBBC1BB:0xCDB99A;
        int wall=arena==0?0xDADDD2:0xDCC197;
        for(int i=0;i<n;i++){
            h.Floor(i);
            float y=i*4;
            int cl=i==0?0x697771:wall;
            for(int s=-1;s<=1;s+=2){
                for(int t=-1;t<=1;t+=2){
                    h.B((a-.179f)*s,y+1.991f,(b-.179f)*t,.581f,3.98f,.58f,metal,Matter.Frame,true);
                    h.B((a+.09f)*s,y+1.844f,(b-.18f)*t,.218f,3.696f,.657f,trim,Matter.Plaster);
                    h.B((a-.22f)*s,y+.468f,(b-.226f)*t,.792f,.914f,.815f,dark,Matter.Stone,true);
                }
                for(int axis=0;axis<2;axis++){
                    float extent=axis==0?a:b,plane=axis==0?b:a;
                    void Panel(float u,float lift,float outwards,float w,float ht,float d,int c,Matter m,bool solid=false,float tag=1){
                        if(axis==0)h.B(u,y+lift,(plane+outwards)*s,w,ht,d,c,m,solid,tag);
                        else h.B((plane+outwards)*s,y+lift,u,d,ht,w,c,m,solid,tag);
                    }
                    bool door=i==0&&(axis==0||s==-1);
                    Panel(0,3.457f,-.176f,extent*2-.5f,.579f,.371f,cl,Matter.Masonry,true);
                    Panel(0,3.814f,.013f,extent*2+.22f,.219f,.488f,metal,Matter.Tile,true);
                    Panel(0,3.625f,.136f,extent*2+.375f,.171f,.241f,trim,Matter.Plaster);
                    float gap=1.64f,side=(extent-gap-.417f);
                    for(int q=-1;q<=1;q+=2){
                        float mid=q*(gap+side*.5f);
                        Panel(mid,.576f,-.177f,side,1.151f,.371f,cl,Matter.Masonry,true);
                        Panel(mid,1.203f,-.106f,side,.143f,.549f,metal,Matter.Tile,true);
                        Panel(q*gap,1.632f,-.162f,.373f,3.267f,.485f,trim,Matter.Frame,true);
                        Panel(q*gap,1.648f,.097f,.145f,3.291f,.082f,dark,Matter.Plaster);
                        int bays=side>5?3:2;
                        for(int k=0;k<bays;k++){
                            float u=q*(gap+side*(k+.5f)/bays);
                            float w=side/bays;
                            bool tint=k==0||((q+s+axis+i+code)%3==0);
                            if(tint){
                                Panel(u,2.211f,-.172f,w-.093f,1.901f,.114f,0x315062,Matter.Glass,true,.522f);
                                Panel(u,2.821f,-.103f,w-.099f,.267f,.055f,0x81A6B0,Matter.Glass,false,.582f);
                            }
                            if(k>0)Panel(u-q*w*.5f,2.213f,-.176f,.125f,1.91f,.165f,dark,Matter.Steel,true);
                            Panel(u,3.061f,-.079f,w,.166f,.317f,trim,Matter.Timber);
                        }
                        Panel(mid,.218f,.022f,side,.334f,.076f,metal,Matter.Masonry);
                    }
                    if(!door){
                        Panel(0,1.623f,-.151f,gap*2-.231f,3.244f,.462f,i==0?trim:cl,Matter.Masonry,true);
                        for(int k=0;k<4;k++)Panel(0,2.034f+.163f*k,.106f,1.886f,.091f,.213f,metal,Matter.Steel);
                    }else{
                        Panel(0,3.155f,.441f,3.862f,.152f,1.716f,dark,Matter.Frame,true);
                        Panel(0,3.174f,1.275f,3.891f,.176f,.221f,trim,Matter.Timber);
                        Panel(0,3.019f,.731f,2.246f,.125f,.163f,0xFFF2C0,Matter.Glass,false,.129f);
                        for(int k=-1;k<=1;k+=2)Panel(k*1.831f,1.566f,.193f,.118f,1.281f,.106f,0xC7FEFF,Matter.Glass,false,.15f);
                    }
                }
            }
            // Stack parallel flights and leave a full-height gallery for the return path.
            Fittings(h,i,code,trim,a,b);
            float stairX=a-2.27f;
            float margin=1.23f;
            float floorY=y+3.872f,slot=3.973f;
            int slab=i==n-1?roof:0x838981;
            h.B((stairX-margin-a)*.5f,floorY,0,a+stairX-margin,.256f,depth,slab,Matter.Tile,true);
            h.B((stairX+margin+a)*.5f,floorY,0,a-stairX-margin,.256f,depth,slab,Matter.Tile,true);
            for(int s=-1;s<=1;s+=2){
                h.B(stairX,floorY,s*(b+slot)*.5f,margin*2,.256f,b-slot,slab,Matter.Tile,true);
                h.B(-2.2f,y+3.631f,s*b*.61f,3.363f,.151f,.329f,0xFFEAC1,Matter.Glass,false,.137f);
            }
            for(int k=0;k<18;k++){
                float q=slot*(2f*(k+.5f)/18-1);
                h.B(stairX,y+(k+1)*4f/18-.126f,q,2.348f,.252f,slot/9+.008f,k%2==0?0x8B9696:0x737E81,Matter.Tile,true);
                h.B(stairX-1.11f,y+(k+1)*4f/18+.014f,q,.135f,.047f,slot/9,amber,Matter.Plaster);
            }
            h.B(-a+1.246f,y+.734f,2.804f,1.812f,1.485f,1.372f,metal,Matter.Timber,true);
            for(int k=0;k<5;k++)h.B(-a+1.252f,y+.249f+k*.238f,2.103f,1.331f,.108f,.031f,k%3==0?amber:dark,Matter.Plaster);
            if(i%2==0)h.B(-a+1.22f,y+.755f,-3.464f,1.73f,1.473f,1.664f,0xA07C4F,Matter.Timber,true);
            if(i==n-1){
                for(int s=-1;s<=1;s+=2){
                    h.B(0,y+4.348f,b*s,width+.291f,.697f,.405f,trim,Matter.Masonry,true);
                    h.B(a*s,y+4.348f,0,.369f,.697f,depth,wall,Matter.Masonry,true);
                    h.B(0,y+4.72f,b*s,width+.457f,.091f,.479f,ivory,Matter.Tile);
                    h.B(0,y+2.113f,(b+.244f)*s,3.12f,2.721f,.219f,dark,Matter.Timber);
                    Number(h,code,0,y+2.174f,(b+.39f)*s,.357f,ivory,s);
                }
            }
        }
        h.Floor(n-1);
        float top=n*4;
        Cornice(h,n,code,a,b,trim);
        h.B(-a+2.14f,top+.773f,-1.62f,2.573f,1.546f,3.283f,metal,Matter.Steel,true);
        for(int k=0;k<9;k++)h.B(-a+2.107f,top+1.563f,-2.924f+k*.338f,2.283f,.094f,.169f,dark,Matter.Steel);
        h.B(-a+1.2f,top+2.49f,b-1.227f,.153f,4.986f,.174f,metal,Matter.Frame,true);
        for(int i=0;i<5;i++)h.B(-a+1.2f,top+2.81f+i*.458f,b-1.227f,2.67f-i*.342f,.097f,.171f,metal,Matter.Steel);
        h.B(-a+1.2f,top+5.057f,b-1.227f,.175f,.387f,.182f,0xFF3726,Matter.Glass,false,.116f);
        h.Bake();blocks.Add(h);
        return h;
    }
    Shell Container(float x,float z,int color,bool across=false,float y=0){
        RepositionCargo(ref x,ref z);
        float w=across?6.26f:2.73f,d=across?2.73f:6.26f;
        var h=new Shell(AtGround(x,z,y),w,d,1,1,0,"中转箱",barriers.Count){resistance=.162f};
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
        var h=new Shell(AtGround(x,z),across?broad:thick,across?thick:broad,1,2,0,fort?"临时壁垒":"防浪墙",barriers.Count){resistance=fort?.41f:.34f,fort=fort};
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
        int k=0;
        foreach(var lot in houses){
            int[] colours=arena==0?new[]{0x377884,0xC4673A,0x5E736B,0xCCA53E}:new[]{0x823952,0x459295,0xCD6940,0x38556A};
            Station(lot[0],lot[1],(int)lot[2],colours[k],67+k,13.7f,13.7f);
            k++;
        }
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
        Fortify();
    }
}
