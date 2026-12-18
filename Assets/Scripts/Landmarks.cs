using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{

    string Landmark=>arena==0?"雷达穹顶":"星环灯塔";
    void Spinner(Shell h,float y,bool hotel){
        var spin=Node("风向标",h.origin+Up(y)).transform;
        var m=new Batch();
        if(hotel){
            m.B(0,0,0,.4f,3.54f,.4f,metal);
            for(int s=-1;s<=1;s+=2){
                for(int k=0;k<8;k++){
                    m.B((.3f+k*.351f)*s,.032f,0,.39f,2.52f-k*.273f,.29f,0xF9B241,.13f);
                    m.B(0,0,(.3f+k*.258f)*s,.29f,1.81f-k*.183f,.29f,0xA1FFFC,.12f);
                }
            }
        }else{
            m.B(0,.01f,0,.176f,2.12f,.189f,0x59707E);
            m.B(0,1.16f,0,2.78f,.15f,.23f,0xCB6429);
            m.B(.201f,1.39f,0,.173f,.353f,.175f,0xFF493A,.13f);
        }
        m.Place("标志",default,true,spin);sweeps.Add(spin);
    }
    // The north station lost its lower drum in the old shore approach.
    // Rebuild the bearings under the surveyed shell, keeping four entrances
    // around the ground-level flag instead of filling the capture point.
    void NorthRadarBase(){
        var b=new Batch();var contacts=new Batch();
        for(int i=0;i<32;i++){
            var q=Y(i*11.25f);
            void Panel(float radius,float y,float w,float h,float d,int color,bool solid=false,float alpha=1){
                var p=q*V(0,y,radius);var size=V(w,h,d);
                b.Box(p,size,C(color,alpha),q);
                if(solid)contacts.Box(p,size,C(color),q);
            }
            Panel(4.65f,7.37f,1.11f,.72f,1.29f,0x596875,true);
            Panel(5.16f,7.66f,1.1f,.16f,.47f,0xABB5B6);
            Panel(4.91f,16.03f,1.05f,1.51f,.57f,0x61707D,true);
            Panel(5.18f,16.57f,1.09f,.17f,.28f,0xAEBCC6);
            Panel(5.18f,15.35f,1.09f,.18f,.28f,0x3A4654);
            if(i%4==2){
                // Offset paired bearings from the entrances on the cardinal axes.
                var bearing=q;
                q*=Y(i%8==2?14.5f:-14.5f);
                Panel(4.63f,3.74f,1.19f,6.91f,1.27f,0x808989,true);
                Panel(4.63f,1.46f,1.49f,2.62f,1.54f,0x667174,true);
                Panel(4.63f,6.56f,1.83f,1.04f,1.56f,0x495762,true);
                Panel(5.32f,4.88f,.48f,2.31f,.17f,0xADBCC3);
                Panel(5.46f,6.46f,1.31f,.2f,.14f,0xFFBD46,false,.3f);
                q=bearing;
            }
            if(i%8==4)Panel(4.69f,4.49f,2.46f,5.08f,.81f,0x596775,true);
            if(i%4==0)Panel(5.19f,15.93f,.42f,.18f,.17f,0xFEECA3,false,.19f);
        }
        var station=b.Place("北岸雷达站 · 承台",XZ(-64.75f,203));
        MeshSolid(station,contacts.Bake());
    }
    void Radome(){
        NorthRadarBase();
        // Survey 17, west radar. Foundation +5.60, lip +17.40, crown +34.20.
        var h=new Shell(V(-71.09f,5.6f,169.32f),19.2f,19.2f,7,3,0,Landmark,blocks.Count){landmark=true,permanent=true};
        for(int j=0;j<3;j++){
            h.Floor(j);
            for(int i=0;i<32;i++){
                float a=i*PI/16;int x=RoundToInt(Sin(a)*10.4f),z=RoundToInt(Cos(a)*10.4f);
                float y=4*j;
                bool rib=i%4==0;
                h.B(x*.59f,y+2,z*.59f,1.45f,4,1.45f,rib?0x758087:j==1?0xADAE9F:0xBBBBA9,
                    rib?Matter.Frame:Matter.Masonry,true);
                h.B(x*.641f,y+3.68f,z*.641f,1.67f,.42f,1.67f,j==2?oxide:0x687372,Matter.Tile,true);
                if(j==1&&i%2==0)h.B(x*.657f,y+2,z*.657f,1.298f,.963f,1.298f,0x3B6879,Matter.Glass,false,.554f);
            }
        }
        for(int s=-1;s<=1;s+=2)Number(h,67,0,2,7*s,.43f,ivory,s);
        // Hollow stepped courses with independent quadrants so the shell breaks apart.
        for(int j=0;j<34;j++){
            float y=12+j*.49f;
            float radius=Sqrt(Max(0,9.54f*9.54f-(y-19.04f)*(y-19.04f)));
            h.Floor(Min(6,FloorToInt(y/4)));
            int n=CeilToInt(radius/.48f);
            for(int k=-n;k<=n;k++){
                float z=k*.48f;
                float outer=Round(Sqrt(Max(0,radius*radius-z*z))/.48f)*.48f;
                float inner=Round(Sqrt(Max(0,(radius-.622f)*(radius-.622f)-z*z))/.48f)*.48f;
                int col=(j+k+63)%8==0?0xD6DED9:(j-k+52)%12==0?0xD1D8D6:0xECEBE0;
                if(inner<.24f)h.B(0,y,z,Max(.49f,outer*2+.48f),.49f,.48f,col,Matter.Plaster,true);
                else for(int s=-1;s<=1;s+=2)h.B(s*(outer+inner)*.5f,y,z,outer-inner+.48f,.49f,.48f,col,Matter.Plaster,true);
            }
        }
        h.B(0,28.402f,0,4,.361f,4,ivory,Matter.Plaster,true);
        h.Bake();blocks.Add(h);mast=h;Spinner(h,29.24f,false);
    }
    void NeonTower(){
        // Survey 19, hotel sign spanning +10.1 to +37.9 m above the fountain plaza.
        var h=new Shell(V(124.36f,10.05f,46.28f),16,10,7,3,0,Landmark,blocks.Count){landmark=true,permanent=true};
        for(int j=0;j<7;j++){
            h.Floor(j);float y=j*4+2;
            float w=j==0?9:j==1?7:j==6?10:13;
            h.B(0,y,0,w,4,3.46f,0x274551,Matter.Frame,true);
            for(int s=-1;s<=1;s+=2){
                h.B(s*w*.5f,y,0,.38f,4,3.8f,0xD4863C,Matter.Frame,true);
                for(int e=-1;e<=1;e+=2){
                    h.B(s*(w*.5f-.31f),y,e*1.897f,.296f,4,.254f,0xFF4962,Matter.Glass,false,.132f);
                    h.B(s*(w*.5f+.31f),y,e*1.832f,.214f,4,.184f,0x42EFF2,Matter.Glass,false,.131f);
                }
                for(int col=0;col<6;col++)h.B(s*(w*.5f+.266f),y-1.6f+.61f*col,0,.39f,.21f,3.41f,0xFFD570,Matter.Glass,false,.137f);
                h.B(0,y,s*1.764f,w-.76f,3.96f,.116f,0x401F3E,Matter.Glass,true);
            }
            if(j==3||j==4)for(int e=-1;e<=1;e+=2){
                h.B(e*7.111f,y,0,1.126f,4,1.94f,0x2F6871,Matter.Steel,true);
                h.B(e*7.771f,y,0,.181f,4,1.746f,0x78F7D6,Matter.Glass,false,.135f);
            }
        }
        h.Floor(4);
        for(int s=-1;s<=1;s+=2){
            Number(h,67,0,16.3f,s*1.951f,1.37f,0xFFCA64,s);
            for(int j=0;j<3;j++){
                h.B(0,11.4f-j*.58f,s*1.927f,9-j*1.4f,.26f,.18f,0xFF517A,Matter.Glass,false,.125f);
                h.B(0,21+j*.54f,s*1.927f,9-j*1.4f,.28f,.184f,0x3AECFA,Matter.Glass,false,.14f);
            }
        }
        h.Bake();blocks.Add(h);mast=h;Spinner(h,29.85f,true);
    }
}
