using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    const int Travertine=0xEDDCC0, Basalt=0x253137, Brass=0xDB9F45, Claret=0x852439, Opal=0xFFF1B9;
    // Architecture is fixed cover. Fixtures are separate damageable shells, so a
    // blast can clear a sight line without taking out an entire floor or a lift.
    sealed class LobbyStone {
        public readonly Batch art=new Batch(),contact=new Batch();
        readonly System.Collections.Generic.List<Bounds> frame=new System.Collections.Generic.List<Bounds>();
        public void Block(float x,float y,float z,float w,float h,float d,int tint){
            frame.Add(new Bounds(V(x,y,z),V(w,h,d)));
            art.B(x,y,z,w,h,d,tint);contact.B(x,y,z,w,h,d,tint);
        }
        public void Place(string name,Vector3 p,float yaw){
            var go=art.Place(name,p);
            go.transform.localRotation=Y(yaw);
            MeshSolid(go,contact.Bake());
            foreach(var box in frame)region.lobbyCores67.Add((box,p,yaw));
        }
        public void Pier(float x,float z,float top){
            var b=art;
            Block(x,top*.5f,z,1.25f,top,1.25f,Travertine);
            foreach(int s in new[]{-1,1})foreach(int k in new[]{-1,1}){
                b.B(x+s*.57f,top*.5f,z+k*.57f,.21f,top,.21f,Brass);
                b.B(x+s*.638f,top*.5f,z+k*.23f,.048f,top-.45f,.18f,0xBBA387);
                b.B(x+s*.23f,top*.5f,z+k*.638f,.18f,top-.45f,.048f,0xBBA387);
            }
            for(int j=0;j<4;j++){
                float w=1.9f-j*.14f;
                int tint=(j&1)==0?Basalt:Brass;
                b.B(x,.22f+j*.21f,z,w,.21f,w,tint);
                b.B(x,top-.14f-j*.24f,z,w,.25f,w,tint);
            }
            if(top<12)return;
            foreach(int s in new[]{-1,1}){
                b.B(x+s*.72f,4.05f,z,.26f,2.55f,.45f,Basalt);
                b.B(x+s*.86f,4.05f,z,.19f,2.14f,.3f,Opal,.14f);
                b.B(x,4.05f,z+s*.72f,.45f,2.55f,.26f,Basalt);
                b.B(x,4.05f,z+s*.86f,.3f,2.14f,.19f,Opal,.14f);
            }
        }
        // Door along local X, clear both ways, with a luminous lintel.
        public void Door(float x,float y,float z,float half,float top){
            for(int s=-1;s<=1;s+=2){
                Block(x,y+top/2,z+s*half,.68f,top,.37f,Basalt);
                art.B(x,y+top/2,z+s*(half-.18f),.72f,top,.12f,Brass);
            }
            Block(x,y+top,z,.74f,.32f,2*half+.68f,Brass);
            art.B(x,y+top+.26f,z,.64f,.21f,2*half+.12f,Basalt);
            art.B(x,y+top-.19f,z,.49f,.065f,2*half-.32f,Opal,.1f);
        }
        public void Rail(float x,float z,float length,float yaw=0){
            var q=Y(yaw);var p=V(x,GalleryLevel,z);
            void Trim(float y,float w,float h,float d,int color){
                art.Box(p+Up(y),V(w,h,d),C(color),q);
            }
            Trim(-.2f,length,.4f,.21f,Brass);
            Trim(.11f,length,.22f,.22f,Basalt);
            Trim(1,length,.1f,.18f,Brass);
            int count=CeilToInt(length/.56f);
            for(int j=0;j<=count;j++){
                var at=p+q*V(length*(j/(float)count-.5f),.56f,0);
                art.Box(at,V(.092f,.87f,.092f),C(j%5==0?Brass:Basalt),q);
            }
            contact.Box(p+Up(.5f),V(length,1,.19f),C(Basalt),q);
        }
        public void LightWell(float x,float z,float w,float d){
            art.B(x,5.1f,z,w,.16f,d,0x785831);
            art.B(x,4.99f,z,w-.28f,.1f,d-.28f,Opal,.16f);
            art.B(x,4.94f,z,w-.64f,.15f,d-.64f,0x503B35);
        }
        // Exposed steps around a continuous ramp. No isolated vertical lips at
        // the join with the gallery, even at low frame rates.
        public void Stair(float x,float z,float heading){
            const float rise=GalleryLevel-.12f,run=11;
            var q=Y(heading);var p=XZ(x,z);
            for(int j=0;j<32;j++){
                var at=p+q*V(0,.055f+rise*(j+1)/32,(j+.5f)*run/32);
                art.Box(at,V(3.2f,.155f,run/32+.012f),C(Travertine),q);
                art.Box(at+q*V(0,.02f,-.165f),V(3.21f,.062f,.044f),C(Brass),q);
            }
            var slope=q*Quaternion.Euler(-Atan2(rise,run)*Rad2Deg,0,0);
            var center=p+q*V(0,.12f+rise*.5f,run*.5f);
            float length=Sqrt(rise*rise+run*run);
            contact.Box(center-slope*Up(.16f),V(3.24f,.32f,length),C(Basalt),slope);
            for(int s=-1;s<=1;s+=2){
                art.Box(center+q*V(s*1.59f,-.11f,0),V(.16f,.58f,length),C(Basalt),slope);
                art.Box(center+q*V(s*1.6f,.17f,0),V(.18f,.05f,length),C(Brass),slope);
            }
        }
    }
    bool rotundaBuilt;
    void BuildLobbies(){
        var hall=new LobbyStone();var b=hall.art;
        hall.Block(0,0,2,81,.24f,37,Travertine);
        hall.Block(0,-.01f,-25.5f,21,.24f,18,Travertine);
        hall.Block(0,-.01f,22.6f,21,.24f,4.2f,Travertine);
        // Alternating stone panels, double brass borders and an eight-point
        // compass inset around the relay. Keep floor colors below the zone rim.
        for(int i=-19;i<20;i++)for(int j=-8;j<10;j++){
            b.Tile(2*i+1,.13f,2*j+1,1.96f,1.96f,(i+j)%2==0?0xDCCAB0:0xF8EDD3);
        }
        for(int s=-1;s<=1;s+=2){
            b.Tile(0,.14f,s*5,81,3.6f,Claret);
            for(int k=-1;k<=1;k+=2){
                b.Tile(0,.15f,s*5+k*1.51f,81,.106f,Brass);
                b.Tile(0,.15f,s*5+k*1.32f,81,.038f,Opal);
            }
            b.Tile(s*3,.152f,-5,.16f,58,Brass);
            b.Tile(s*3.29f,.152f,-5,.35f,58,Basalt);
        }
        for(int j=0;j<4;j++){
            b.Box(Up(.124f+j*.009f),V(8.12f,.065f,8.12f),C(j<2?Basalt:Brass),Y(j<2?45*j:45*j+22.5f));
        }
        for(int j=0;j<8;j++){
            var q=Y(j*45);
            b.Box(q*V(0,.179f,2.63f),V(2.06f,.039f,2.06f),C(Claret),q*Y(45));
            b.Box(q*V(0,.19f,2.63f),V(.84f,.043f,.84f),C(Opal),q*Y(45));
        }
        // New annular roof around the oculus replaces the old service well.
        // Match the collision radius to the visible stepped circumference.
        for(int j=-34;j<34;j++){
            float x=(j+.5f)*.25f,d=Sqrt(Oculus*Oculus-x*x);
            hall.Block(x,16.77f,(-16-d)*.5f,.25f,.46f,16-d,0xBCA58F);
            hall.Block(x,16.77f,(20+d)*.5f,.25f,.46f,20-d,0xBCA58F);
        }
        for(int i=0;i<72;i++){
            var q=Y(i*5);
            b.Box(q*V(0,16.53f,8.68f),V(.8f,.38f,.62f),C(Brass),q);
            b.Box(q*V(0,16.29f,8.69f),V(.8f,.12f,.45f),C(Opal,.11f),q);
        }
        for(int s=-1;s<=1;s+=2){
            hall.Block(s*24.75f,16.77f,2,32.5f,.46f,36,0xBCA58F);
            // Rebuild the side elevations down to the new pavement. Narrow
            // high windows keep the colonnade lit above both ground entrances.
            hall.Block(s*42.75f,-.03f,2,4.5f,.28f,36,Travertine);
            float face=s*40.58f;
            hall.Block(face,14.86f,2,.88f,3.7f,36,Basalt);
            hall.Block(face,6.12f,2,.88f,2.12f,36,Travertine);
            hall.Block(face,2.55f,0,.88f,5.1f,4.9f,Travertine);
            hall.Block(face,2.55f,-11.77f,.88f,5.1f,8.46f,Travertine);
            hall.Block(face,2.55f,13.77f,.88f,5.1f,12.46f,Travertine);
            b.B(face,7.04f,2,1.03f,.24f,36,Brass);
            b.B(face,13.17f,2,1.03f,.24f,36,Brass);
            b.B(face,15.89f,2,1.09f,.21f,36,Brass);
            for(int j=0;j<=6;j++){
                float z=-15.5f+j*5.78f;
                hall.Block(face,10.1f,z,1.04f,5.98f,1.05f,Travertine);
                b.B(face,10.1f,z,1.15f,5.98f,.24f,Brass);
                if(j==6)continue;
                for(int k=1;k<=3;k++)b.B(face,10.1f,z+k*1.44f,.19f,6,.14f,Basalt);
            }
            for(int j=-1;j<=1;j++){
                b.B(face,3.56f,j*10,1.08f,6.8f,4.33f,Basalt);
                foreach(int k in new[]{-1,1})
                    b.B(face,3.56f,j*10+1.72f*k,1.21f,6.74f,.12f,Brass);
            }
            float pavilion=s<0?-26:27;
            for(int k=-1;k<=1;k+=2){
                hall.Door(s*40.9f,.1f,k*5,2.54f,4.85f);
                hall.Door(pavilion+k*6.03f,17,0,1.89f,3.22f);
                b.Tile(pavilion,17.015f,k*1.21f,13,.13f,Brass);
                for(int j=0;j<4;j++)hall.Pier(s*(10+j*8),k*9.1f,16.55f);
                // Recessed soffits and pilasters running down each arcade.
                b.B(s*24,15.87f,k*9.1f,31.8f,1.47f,1.84f,Travertine);
                b.B(s*24,15.05f,k*9.1f,31.8f,.21f,2.04f,Brass);
                b.B(s*24,14.88f,k*9.1f,31.8f,.13f,1.76f,Opal,.15f);
                for(int j=0;j<4;j++){
                    float x=s*(13.8f+j*7.38f),z=k<0?-15.7f:20.22f;
                    hall.Block(x,8.25f,z,7.39f,16.5f,.52f,0xBB9872);
                    b.B(x,7.8f,z-k*.32f,6.9f,14.4f,.18f,Brass);
                    b.B(x,7.8f,z-k*.45f,6.58f,14.1f,.19f,0x283B41);
                    for(int bar=-3;bar<=3;bar++)
                        b.B(x+bar*.84f,7.8f,z-k*.6f,.17f,11.5f-Abs(bar)*1.76f,.14f,bar==0?Opal:Brass,bar==0?.13f:1);
                }
            }
            for(int j=0;j<5;j++){
                float x=s*(11+6.45f*j);
                b.B(x,16.38f,2,.24f,.39f,35.8f,Brass);
                b.B(x,16.15f,2,.12f,.08f,35.8f,Opal,.2f);
            }
        }
        hall.Place("穹顶礼堂 · 金色回廊",Palace(0,0,0),-10);
        BuildGalleries();
        FurnishLobbies();
        rotundaBuilt=true;
        Debug.Log("S67_ROTUNDA 2B gold hall, oculus and original furnishings built");
    }

    void BuildGalleries(){
        var west=new LobbyStone();
        west.Block(0,0,-6.75f,76,.24f,17.5f,Travertine);
        west.Block(0,0,-23.75f,17.5f,.24f,16.5f,Travertine);
        west.Block(0,10.64f,-6.75f,76,.3f,17.5f,0x584437);
        west.Block(0,10.64f,-21.75f,17.5f,.3f,12.5f,0x584437);
        west.Block(0,5.32f,-4.5f,76,.36f,13,Basalt);
        west.Block(0,5.32f,-23.5f,17.5f,.36f,16,Basalt);
        west.Block(0,5.32f,-13.25f,17.5f,.36f,4.5f,Basalt);
        for(int j=-4;j<=4;j++)west.LightWell(j*8,-6.75f,7.86f,5.85f);
        west.LightWell(0,-17,11.8f,6.8f);
        west.LightWell(0,-25,11.8f,6.8f);
        for(int s=-1;s<=1;s+=2){
            west.Rail(s*5.22f,-31.95f,6.97f);
            west.Rail(s*8.65f,-19.9f,8.6f,90);
            west.Rail(s*8.65f,-30.2f,3.45f,90);
            west.Rail(s*15.43f,-11.08f,13.2f);
            west.Rail(s*30,-15.41f,15.9f);
            west.Rail(s*18.9f,1.89f,37.8f);
            west.Pier(s*30,-14.44f,10.75f);
            // Panel the wall behind the main entrance; leave the central exit
            // and the two lateral passages clear.
            for(int j=0;j<3;j++){
                float x=s*(5.36f+j*6.46f);
                west.Block(x,5.34f,1.45f,6.46f,10.68f,.36f,0x543934);
                foreach(float y in new[]{2.68f,7.86f}){
                    west.art.B(x,y,1.2f,5.96f,4.32f,.14f,Brass);
                    west.art.B(x,y,1.11f,5.69f,4.02f,.09f,0x194651);
                    for(int k=-2;k<=2;k++)west.art.B(x+.71f*k,y,1.03f,.14f,3.66f-Abs(k)*.85f,.13f,k==0?Opal:Brass,k==0?.15f:1);
                }
            }
            west.Block(s*30,5.32f,-13.25f,16,.36f,4.5f,Basalt);
            west.Stair(11*s,-13.24f,90*s);
            west.Pier(s*7,-29,10.75f);
            west.Pier(s*7,-18,10.75f);
            for(int i=0;i<4;i++)west.Pier(s*(7+8*i),-2,10.75f);
            foreach(float y in new[]{.14f,5.52f}){
                west.art.Tile(0,y,-6.75f,76,3.4f,0x154751);
                west.art.Tile(s*1.84f,y+.01f,-18,.16f,27,Brass);
                west.art.Tile(0,y+.01f,-6.75f+s*1.58f,76,.12f,Brass);
            }
            // Gilded directional bars lead from the stairs to the street balcony.
            west.art.Tile(s*4.3f,5.53f,-25.99f,8.4f,.1f,Brass);
            west.art.B(s*18,5.06f,-11,36,.15f,.19f,Opal,.14f);
        }
        west.Place("酒店 · 双梯门廊",Hotel(0,0,0),-34);
        var east=new LobbyStone();
        east.Block(0,0,0,22,.24f,23,Travertine);
        east.Block(-2.25f,5.32f,0,17.5f,.36f,23,Basalt);
        east.Block(8.75f,5.32f,8,4.5f,.36f,7,Basalt);
        east.Block(8.75f,5.32f,-9,4.5f,.36f,5,Basalt);
        east.Stair(8.75f,-6.5f,0);
        east.Block(0,10.62f,0,22,.34f,23,0x584437);
        east.Rail(-15.86f,-.6f,4.65f,90);
        east.Rail(-15.86f,4.96f,1.89f,90);
        east.Rail(6.45f,-1,11,90);
        for(int j=-1;j<=1;j++)east.LightWell(-2.25f,7.42f*j,12.32f,6.79f);
        east.Block(-13.46f,5.32f,-.5f,4.96f,.36f,13,Basalt);
        for(int s=-1;s<=1;s+=2){
            east.Pier(-14.9f,s*5.88f-.5f,5.2f);
            east.Rail(-2.25f,s*11.4f,17.3f);
            east.Rail(-13.46f,-.5f+s*6.4f,4.87f);
            east.Pier(-5.5f,s*6,10.7f);
            east.Pier(4,s*6,10.7f);
            foreach(float y in new[]{.14f,5.52f}){
                east.art.Tile(-2.25f,y,0,17.5f,3.3f,0x154751);
                east.art.Tile(-2.25f,y+.01f,s*1.48f,17.5f,.11f,Brass);
            }
            east.art.B(-13.46f,5.07f,-.5f+s*6.5f,5,.11f,.11f,Opal,.14f);
        }
        east.Place("东塔 · 临街挑廊",XZ(5,-57.5f),0);
    }
}
