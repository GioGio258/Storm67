using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    enum SalonPiece { Banquette, Console, Palm, Crystal }
    void FurnishLobbies(){
        for(int s=-1;s<=1;s+=2){
            for(int k=-1;k<=1;k+=2){
                // Maintain the east/west aisles at ±5 m, and the four lift aprons.
                foreach(int x in new[]{14,28}){
                    Furnish(Palace(s*x,.14f,k*8.1f),SalonPiece.Banquette,k);
                    Furnish(Palace(s*x,.14f,k*12.6f),SalonPiece.Console,k);
                    Furnish(Palace(s*x,9.65f,k*5),SalonPiece.Crystal,k);
                }
                Furnish(Palace(s*6,.14f,k*11.7f),SalonPiece.Palm,k);
                Furnish(Palace(s*21,.14f,k*1.96f),SalonPiece.Palm,k);
                Furnish(Palace(s*33,.14f,k*1.8f),SalonPiece.Banquette,k);
                Furnish(Palace(s*26.5f,17,k*4),SalonPiece.Console,k);
                Furnish(Hotel(s*16,k<0?.14f:5.52f,-2.1f),SalonPiece.Banquette,1);
                Furnish(Hotel(s*5,k<0?.14f:5.52f,-19),SalonPiece.Palm,k);
                Furnish(V(4+s*4,k<0?.14f:5.52f,-49),SalonPiece.Console,1);
            }
            Furnish(Palace(s*12,.14f,0),SalonPiece.Console,s);
        }
    }
    void Furnish(Vector3 at,SalonPiece kind,int side){
        bool high=kind==SalonPiece.Crystal;
        string title=high?"礼堂 · 水晶环灯":kind==SalonPiece.Palm?"鎏金棕榈盆景":
                     kind==SalonPiece.Banquette?"天鹅绒卡座":"黄铜镶边吧台";
        var h=new Shell(at,high?4.8f:4.1f,high?4.8f:2,1,5,0,title,blocks.Count){
            clearable=true,hardnessScale=.68f,resistance=.56f
        };
        if(kind==SalonPiece.Banquette){
            h.B(0,.13f,0,3.8f,.26f,1.42f,Basalt,Matter.Timber,true);
            h.B(0,.28f,0,3.85f,.09f,1.45f,Brass,Matter.Tile,true);
            for(int i=-1;i<=1;i++){
                h.B(i*1.13f,.49f,-side*.17f,1.1f,.37f,1.12f,0xBC4753,Matter.Plaster,true);
                h.B(i*1.13f,.9f,side*.56f,1.1f,1.04f,.37f,Claret,Matter.Timber,true);
                for(int j=-1;j<=1;j++)h.B(i*1.13f+j*.32f,1.14f,side*.368f,.067f,.067f,.04f,Brass,Matter.Glass);
            }
            for(int s=-1;s<=1;s+=2)h.B(s*1.83f,.66f,0,.26f,.74f,1.42f,Claret,Matter.Timber,true);
        }else if(kind==SalonPiece.Console){
            h.B(0,.6f,0,3.48f,1.2f,1.05f,0x462936,Matter.Timber,true);
            for(int j=-6;j<=6;j++)h.B(j*.26f,.63f,0,.053f,1.07f,1.092f,Brass,Matter.Timber);
            h.B(0,1.15f,0,3.68f,.13f,1.22f,Brass,Matter.Timber,true);
            h.B(0,1.28f,0,3.82f,.14f,1.31f,Travertine,Matter.Tile,true);
            for(int s=-1;s<=1;s+=2){
                h.B(s*1.39f,1.63f,0,.1f,.58f,.1f,Brass,Matter.Glass,true);
                h.B(s*1.39f,1.99f,0,.64f,.44f,.48f,Opal,Matter.Glass,true,.13f);
            }
        }else if(kind==SalonPiece.Palm){
            h.B(0,.49f,0,1.06f,.98f,1.06f,0x27524B,Matter.Tile,true);
            h.B(0,1,0,1.22f,.13f,1.22f,Brass,Matter.Tile,true);
            h.B(0,1.68f,0,.32f,1.46f,.32f,0x754532,Matter.Timber,true);
            for(int j=0;j<8;j++)for(int i=1;i<=3;i++){
                var p=Y(j*45)*V(0,2.72f-.14f*i*i+.33f*i+(j%2)*.24f,.36f*i);
                h.Block(p,V(.51f,.34f,.51f),C(i%2==0?0x4E915A:0x387554),Matter.Leaves);
            }
        }else{
            h.B(0,5.4f,0,.16f,3.08f,.16f,Brass,Matter.Steel,true);
            for(int j=0;j<24;j++){
                var q=Y(j*15);
                for(int i=0;i<3;i++){
                    var p=q*V(0,1.1f+i*1.28f,.46f+i*.69f);
                    float drop=.77f+(j%3)*.2f;
                    h.Block(p,V(.57f,.19f,.57f),C(Brass),Matter.Timber,true);
                    h.Block(p-Up(drop*.5f),V(.14f,drop,.14f),C(j%2==0?Opal:0xFFE1A4,.1f),Matter.Glass,true);
                    if(i==2&&j%6==0)for(int n=0;n<8;n++)
                        h.Block(p+q*V(0,n*.081f,-.23f*n),Vector3.one*.24f,C(Brass),Matter.Timber);
                }
            }
        }
        h.Bake();blocks.Add(h);
    }
}
