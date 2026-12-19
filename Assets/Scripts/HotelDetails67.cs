using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Local coordinates are shared by meshes and colliders. Separating a
    // dresser from a structural wall also keeps explosions from unseating it.
    enum HotelItem67 { Desk, Rack, Sofa, Divider, Pendant, Planter, TeaTable, BellCart, Timepiece }
    int hotelFixtures67,hotelPanes67;
    void HotelItemAt67(HotelItem67 type,Vector3 at,float yaw,int fabric,float scale=1){
        const int bronze=0x9D6835,leather=0x513237,paper=0xFFF3D5,shadow=0x23252B;
        var part=new CampPartBuilder();
        void B(float x,float y,float z,float w,float h,float d,int c,float a=1)=>part.P(x,y,z,w,h,d,c,a);
        void Vase(float x,float y,float z){
            B(x,y+.087f,z,.18f,.174f,.18f,Champagne67);
            B(x,y+.23f,z,.081f,.12f,.081f,Brass);
            for(int j=-2;j<=2;j++){
                B(x+j*.06f,y+.315f,z,.093f,.16f,.093f,0x286053);
                B(x+j*.075f,y+.426f-.04f*Abs(j),z,.116f,.115f,.134f,j%2==0?0xBF4249:paper);
            }
        }
        string title;
        switch(type){
        case HotelItem67.Desk:
            title="礼宾台";
            B(0,.14f,0,3.79f,.28f,1.07f,shadow);
            B(0,.67f,0,3.66f,.856f,.99f,fabric);
            for(int j=-8;j<=8;j++){
                B(j*.21f,.665f,0,.062f,.82f,1.043f,bronze);
                B(j*.21f,.64f,0,.035f,.54f,1.064f,Brass);
            }
            B(0,1.089f,0,3.87f,.08f,1.16f,Brass);
            B(0,1.194f,0,3.98f,.148f,1.24f,Travertine);
            B(-.36f,1.29f,0,.7f,.062f,.52f,Walnut67);
            B(-.36f,1.33f,-.018f,.61f,.03f,.439f,paper);
            B(.35f,1.298f,-.105f,.24f,.08f,.24f,bronze);
            B(.35f,1.369f,-.105f,.178f,.101f,.168f,Champagne67);
            B(.35f,1.443f,-.105f,.062f,.05f,.065f,Brass);
            B(-1.4f,1.329f,0,.35f,.14f,.35f,Brass);
            B(-1.4f,1.695f,0,.075f,.64f,.076f,Brass);
            B(-1.4f,1.98f,0,.59f,.32f,.43f,Opal,.11f);
            B(-1.4f,2.16f,0,.62f,.07f,.46f,Brass);
            Vase(1.34f,1.27f,0);
            break;
        case HotelItem67.Rack:
            title="陈列架";
            B(0,1.26f,.28f,2.8f,2.52f,.12f,fabric);
            for(int k=-1;k<=1;k++)B(1.37f*k,1.26f,0,.126f,2.52f,.71f,Walnut67);
            for(int n=0;n<5;n++){
                B(0,n*.57f+.137f,0,2.82f,.101f,.697f,Walnut67);
                B(0,n*.57f+.137f,-.354f,2.82f,.054f,.037f,Brass);
                if(n==4)break;
                for(int i=-6;i<=6;i++){
                    if(i==0)continue;
                    float high=.265f+.033f*((i*i+n*2)%6);
                    int c=(Abs(i)+n)%4;
                    B(i*.191f,n*.57f+.186f+high*.5f,-.042f,.16f,high,.34f,c==0?Claret:c==1?0x29635C:c==2?leather:0xAD8756);
                    B(i*.191f,n*.57f+.252f,-.216f,.126f,.026f,.018f,Champagne67);
                }
            }
            break;
        case HotelItem67.Sofa:
            title="沙龙卡座";
            B(0,.14f,0,3.5f,.28f,1.14f,Walnut67);
            B(0,.295f,0,3.53f,.079f,1.17f,Brass);
            for(int s=-1;s<=1;s++){
                B(1.03f*s,.511f,-.16f,.997f,.36f,.9f,fabric);
                B(1.03f*s,.976f,.402f,.997f,1.06f,.35f,fabric);
                for(int i=-1;i<=1;i++)B(1.03f*s+i*.28f,1.09f,.21f,.054f,.061f,.062f,Champagne67);
            }
            for(int s=-1;s<=1;s+=2){
                B(s*1.645f,.645f,-.04f,.23f,.74f,1.17f,fabric);
                B(s*1.645f,1.025f,-.04f,.245f,.062f,1.17f,Brass);
            }
            break;
        case HotelItem67.Divider:
            title="鎏金屏风";
            B(0,.144f,0,3.2f,.286f,.627f,Onyx67);
            B(0,.56f,0,3.06f,.552f,.304f,fabric);
            B(0,.857f,0,3.16f,.094f,.386f,Brass);
            for(int j=-6;j<=6;j++){
                float high=1.6f-.14f*(Abs(j)%3);
                B(j*.24f,.9f+high*.5f,0,.114f,high,.142f,j%3==0?Brass:Walnut67);
                B(j*.24f,.92f+high,0,.135f,.093f,.16f,Champagne67);
            }
            break;
        case HotelItem67.Pendant:
            title="穗形水晶吊灯";
            B(0,-.34f,0,.074f,.68f,.074f,Brass);
            for(int k=0;k<3;k++){
                float r=.32f+.19f*k,y=-1.2f+.217f*k;
                B(0,y,0,r*2,.107f,r*2,Brass);
                B(0,y-.075f,0,r*1.9f,.07f,r*1.9f,Opal,.15f);
                for(int s=-1;s<=1;s+=2)for(int n=-2;n<=2;n++){
                    float x=n*r*.382f,drop=.249f+.04f*(n%2);
                    B(x,y-drop*.5f,s*r,.077f,drop,.091f,Opal,.13f);
                    B(s*r,y-drop*.5f,x,.092f,drop,.077f,paper,.14f);
                }
            }
            break;
        case HotelItem67.Planter:
            title="花艺陈列";
            B(0,.35f,0,1.078f,.7f,1.078f,fabric);
            B(0,.71f,0,1.152f,.135f,1.15f,Brass);
            B(0,.792f,0,1.035f,.05f,1.035f,leather);
            for(int j=0;j<8;j++){
                for(int n=0;n<4;n++){
                    Vector3 p=Y(j*45)*XZ(.143f*n,0);
                    B(p.x,.944f+.224f*n,p.z,.205f,.26f,.215f,j%2==0?0x1F6857:0x619442);
                    if(n==3)B(p.x,1.79f,p.z,.173f,.16f,.184f,j%3==0?paper:0xBD414B);
                }
            }
            break;
        case HotelItem67.TeaTable:
            title="大理石茶桌";
            B(0,.1f,0,1.03f,.2f,.69f,Onyx67);
            B(0,.35f,0,.538f,.3f,.4f,Brass);
            B(0,.502f,0,1.516f,.076f,.92f,Brass);
            B(0,.59f,0,1.52f,.124f,.934f,Travertine);
            Vase(-.333f,.65f,0);
            B(.36f,.679f,0,.36f,.06f,.299f,leather);
            B(.36f,.72f,0,.299f,.037f,.166f,paper);
            break;
        case HotelItem67.BellCart:
            title="行李推车";
            B(0,.22f,0,1.425f,.123f,.85f,Brass);
            for(int s=-1;s<=1;s+=2){
                for(int d=-1;d<=1;d+=2)B(s*.54f,.095f,d*.33f,.15f,.19f,.16f,shadow);
                B(s*.645f,1.015f,0,.07f,1.548f,.07f,Brass);
                B(s*.531f,1.81f,0,.296f,.142f,.071f,Brass);
                B(s*.368f,.668f,0,.53f,.778f,.59f,s<0?leather:fabric);
                B(s*.368f,1.095f,0,.266f,.119f,.074f,Brass);
                B(s*.368f,.83f,0,.544f,.111f,.609f,Champagne67);
            }
            B(0,1.923f,0,.91f,.144f,.077f,Brass);
            break;
        default:
            title="钟表展示柜";
            B(0,.51f,0,2.41f,1.02f,1.079f,Walnut67);
            B(0,1.068f,0,2.49f,.122f,1.12f,Brass);
            B(0,1.185f,0,2.39f,.117f,1.01f,fabric);
            for(int i=-2;i<=2;i++){
                B(i*.45f,1.314f,0,.246f,.168f,.183f,leather);
                B(i*.45f,1.397f,-.02f,.192f,.046f,.178f,Champagne67);
            }
            break;
        }
        bool light=type==HotelItem67.Pendant;
        var item=part.b.Place("奥林匹斯 · "+title,at);
        item.transform.localRotation=Y(yaw);item.transform.localScale=Vector3.one*scale;item.layer=Detail;
        var col=Solid(item,(part.min+part.max)*.5f,part.max-part.min);
        scenery.Add(col,new Prop{go=item,box=col,hp=light?1.8f:4.5f,
            pos=item.transform.TransformPoint(col.center),id=light?"CampLamp":"CampFurniture",tint=C(light?Opal:fabric)});
        hotelFixtures67++;
    }

    void PlanShops67(){
        for(int i=0;i<boulevard67.Length;i++){
            var site=boulevard67[i];
            const float a=3.19f,front=-4.14f,y=.12f,top=5.59f;
            float back=site.Back,mid=(front+back)*.5f,depth=back-front;
            var wall=new LobbyStone();var b=wall.art;
            wall.Block(0,-.07f,mid,a*2+.32f,.38f,depth+.32f,Travertine);
            wall.Block(0,5.747f,mid,a*2+.32f,.314f,depth+.32f,Travertine);
            wall.Front(true,front,-a-.16f,a+.16f,y,top,site.tone,-1,(-2.39f,-1.16f),(0,2.98f),(2.39f,-1.16f));
            if(!site.Attached)
                wall.Front(true,back,-a-.16f,a+.16f,y,top,site.tone,1,(-2.39f,-1.16f),(0,2.98f),(2.39f,-1.16f));
            for(int s=-1;s<=1;s+=2){
                wall.Front(false,s*a,front,back,y,top,site.tone,s,(-2.31f,-1.84f),(2.14f,-1.85f));
                b.B(0,5.45f,mid+s*depth*.5f,6.84f,.2f,.49f,Brass);
                b.B(0,5.206f,mid+s*depth*.5f,6.87f,.31f,.667f,site.tone);
                b.B(0,5,mid+s*depth*.5f,6.81f,.101f,.734f,Opal,.17f);
                b.Tile(s*.984f,y+.021f,mid,.093f,depth,Champagne67);
            }
            b.Tile(0,y+.016f,mid,2.16f,depth,site.tone);
            Marble67(b,0,mid,y,6,8,6.4f,depth);
            Coffer67(b,0,top,mid,5.75f,depth-.55f);
            PlanFront67(wall,"奥林匹斯 · "+site.label,site.World(0,0,0),-34);
        }
    }

    void FitOlympus67(){
        for(int level=0;level<2;level++){
            float y=level==0?.138f:Mezz67+.02f,top=level==0?5.14f:10.45f;
            void West(HotelItem67 kind,float x,float z,int color,float turn=0){
                HotelItemAt67(kind,Hotel(x,kind==HotelItem67.Pendant?top:y,z),-34+turn,color);
            }
            void East(HotelItem67 kind,float x,float z,int color,float turn=0){
                HotelItemAt67(kind,V(5+x,kind==HotelItem67.Pendant?top:y,-57.5f+z),turn,color);
            }
            for(int s=-1;s<=1;s+=2){
                West(level==0?HotelItem67.Desk:HotelItem67.Sofa,s*5.56f,-20.04f,s<0?Claret:Jade67,90*s);
                West(HotelItem67.Planter,s*4.59f,-28.93f,Jade67);
                West(HotelItem67.Pendant,s*4.1f,-23.48f,Opal);
                West(HotelItem67.BellCart,s*5.14f,-15.4f,Claret,45*s);
                West(HotelItem67.Sofa,5.36f*s,-9.8f,Claret,180);
                West(HotelItem67.TeaTable,5.36f*s,-8.56f,Jade67);
                West(HotelItem67.Divider,4.64f*s,-3.3f,Jade67);
                // Leave standing room behind the glazing. The two levels
                // have different jambs, so align each rack to its solid bay.
                West(level==0?HotelItem67.Rack:HotelItem67.Desk,s*(level==0?18.55f:17f),.97f,Jade67);
                West(HotelItem67.Planter,10.17f*s,-2.01f,Claret);
                West(HotelItem67.Pendant,15*s,-6.77f,Opal);
                West(HotelItem67.Pendant,30*s,-6.77f,Opal);
                West(HotelItem67.Sofa,30*s,-9.81f,Jade67,180);
                West(HotelItem67.TeaTable,30*s,-8.55f,Claret);
                West(level==0?HotelItem67.BellCart:HotelItem67.Planter,36.29f*s,-2.5f,Claret);
                West(HotelItem67.Rack,(level==0?29.31f:34.22f)*s,.97f,Jade67);
                East(HotelItem67.Pendant,-2.13f,s*6.55f,Opal);
                East(HotelItem67.Sofa,-5.7f,s*9.56f,Claret,s>0?0:180);
                East(HotelItem67.TeaTable,-5.7f,s*8.32f,Jade67);
                East(level==0?HotelItem67.BellCart:HotelItem67.Planter,3.9f,s*3.08f,Jade67);
            }
            if(level==0)East(HotelItem67.Rack,-10.14f,-4.58f,Jade67,-90);
            else East(HotelItem67.Rack,-8.52f,7.18f,Jade67,-90);
            East(HotelItem67.Desk,4.19f,-9.75f,Claret,180);
            West(HotelItem67.Pendant,0,-6.75f,Opal);
            West(HotelItem67.Pendant,0,-16.22f,Opal);
        }
        for(int i=0;i<boulevard67.Length;i++){
            var site=boulevard67[i];
            const float y=.12f,top=5.59f;
            float mid=(-4.14f+site.Back)*.5f;
            HotelItemAt67(HotelItem67.Pendant,site.World(0,top,mid),-34,Opal);
            HotelItemAt67(i==0?HotelItem67.Desk:i==1?HotelItem67.Planter:i==2?HotelItem67.BellCart:
                i==3?HotelItem67.Timepiece:HotelItem67.Rack,site.World(2.23f,y+.016f,i==0?0:-.42f),56,site.tone,i==0?.8f:1);
            HotelItemAt67(i==0?HotelItem67.Sofa:i==1?HotelItem67.Planter:i==2?HotelItem67.BellCart:
                i==3?HotelItem67.Rack:HotelItem67.Sofa,site.World(-2.23f,y+.016f,.67f),-124,site.tone);
        }
        foreach(var prop in scenery.Values)if(prop.id=="CampWindow")hotelPanes67++;
        Debug.Log($"S67_OLYMPUS {ModeName} hotels=2 shops={boulevard67.Length} fixtures={hotelFixtures67} windows={hotelPanes67}");
    }
}
