using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // The Olympus hotel, the east arcade and the five ground-floor shops
    // are built once per Strip load. Neither the layout nor its cover depends
    // on whether the active flag is A or 1A.
    const float Mezz67=5.5f;
    static void Marble67(Batch b,float x,float z,float floor,int nx,int nz,float w,float d){
        float a=w/nx,c=d/nz;
        for(int i=0;i<nx;i++)for(int k=0;k<nz;k++){
            float u=x+(i-(nx-1)*.5f)*a,v=z+(k-(nz-1)*.5f)*c;
            b.Tile(u,floor+.008f,v,a-.021f,c-.021f,(i+k)%2==0?0xECDDC7:0xDAC4A5);
            if((i+k)%2==0){
                b.Tile(u,floor+.012f,v,.144f,.144f,Brass);
                b.Tile(u,floor+.014f,v,.089f,.089f,Onyx67);
            }
        }
    }

    static void Sunburst67(Batch b,float x,float y,float z,float size,int tone){
        for(int k=0;k<16;k++){
            var q=Y(k*22.5f);
            var center=V(x,y,z);
            b.Box(center+q*XZ(0,1.26f*size),V(.52f*size,.014f,.17f*size),C(Champagne67),q);
            float span=(k%2==0?1.065f:.71f)*size;
            b.Box(center+q*XZ(0,.16f*size+span*.5f),V(.14f*size,.018f,span),C(k%2==0?Brass:tone),q);
        }
        b.Box(V(x,y+.012f,z),V(.58f*size,.025f,.58f*size),C(Onyx67),Y(45));
        b.Box(V(x,y+.029f,z),V(.34f*size,.011f,.34f*size),C(Champagne67),Y(45));
    }

    static void Coffer67(Batch b,float x,float top,float z,float w,float d){
        b.B(x,top-.091f,z,w,.16f,d,Walnut67);
        b.B(x,top-.189f,z,w-.32f,.084f,d-.32f,Champagne67);
        b.B(x,top-.258f,z,w-.56f,.089f,d-.56f,Opal,.14f);
        b.B(x,top-.326f,z,w-.78f,.068f,d-.78f,Onyx67);
        for(int j=-1;j<=1;j+=2){
            b.B(x+j*(w*.5f-.64f),top-.379f,z,.048f,.04f,d-1.21f,Brass);
            b.B(x,top-.379f,z+j*(d*.5f-.64f),w-1.21f,.04f,.048f,Brass);
        }
    }

    static void OlympusEntry67(LobbyStone hall){
        var b=hall.art;
        // Recessed upper terrace and a stone apron. Keep the centre line
        // clear all the way up so a lift can meet the open section of rail.
        hall.Block(0,-.044f,-32.89f,17.6f,.33f,2.22f,Travertine);
        Marble67(b,0,-32.88f,.121f,14,2,17.54f,2.19f);
        b.Tile(0,.156f,-32.704f,3.53f,2.584f,Claret);
        b.Tile(0,.142f,-33.95f,17.52f,.082f,Onyx67);
        for(int s=-1;s<=1;s+=2){
            b.Tile(1.83f*s,.161f,-32.704f,.12f,2.584f,Champagne67);
            b.Tile(2.02f*s,.157f,-32.704f,.19f,2.584f,Onyx67);
            float x=s*8.1f;
            hall.Block(x,2.59f,-31.92f,.78f,4.94f,.62f,Onyx67);
            for(int i=-2;i<=2;i++){
                float ht=3.62f-.38f*Abs(i);
                b.B(x+i*.145f,2.36f,-32.248f,.095f,ht,.092f,Brass);
                b.B(x+i*.145f,2.36f,-32.302f,.053f,ht-.084f,.024f,Opal,.21f);
            }
            b.B(x,.365f,-31.964f,.93f,.46f,.86f,Brass);
            b.B(x,4.64f,-31.964f,1.08f,.168f,.868f,Brass);
            b.B(x,4.84f,-31.964f,1.46f,.224f,.921f,Onyx67);
            for(int k=0;k<3;k++){
                b.B(s*5.84f,4.85f+.17f*k,-31.924f,6.37f,.18f,.73f+.13f*k,k==1?Brass:Onyx67);
                if(k==0)b.B(s*5.84f,4.795f,-32.311f,6.34f,.064f,.078f,Opal,.15f);
            }
        }
        b.B(0,4.72f,-31.94f,5.68f,.96f,.59f,Brass);
        b.B(0,4.72f,-32.25f,5.55f,.83f,.08f,Onyx67);
        for(int j=-9;j<=9;j++){
            float h=.15f+.56f*Pow(1-Abs(j)/9f,1.85f);
            b.B(.278f*j,4.414f+h*.5f,-32.31f,.143f,h,.072f,j%3==0?Opal:Champagne67,j%3==0?.135f:1);
        }
        for(int k=0;k<3;k++)
            b.B(0,10.07f+k*.183f,-28.07f,17.79f+.28f*k,.189f,.55f+.16f*k,k==1?Brass:Onyx67);
    }

    static void WestHotel67(LobbyStone hall){
        OlympusEntry67(hall);
        var b=hall.art;
        for(int level=0;level<2;level++){
            float y=level==0?.12f:Mezz67,top=level==0?5.14f:10.49f;
            Marble67(b,0,-4.5f,y,38,7,76,13);
            Marble67(b,0,-21.25f,y,9,11,17.5f,20.5f);
            if(level==0){
                hall.Front(true,1.81f,-38,38,y,top,Jade67,1,
                    (-33,-4),(-24,4.64f),(-14,-4),(-6,-2.9f),(0,4.84f),(6,-2.9f),(14,-4),(24,4.64f),(33,-4));
                hall.Front(true,-31.53f,-8.75f,8.75f,y,top,Claret,-1,(-4.9f,-3.45f),(0,5.12f),(4.9f,-3.45f));
            }else{
                hall.Front(true,1.81f,-38,38,y,top,Claret,1,(-30,-4),(-22,-3.74f),(-12,-4),(0,-5.55f),(12,-4),(22,-3.74f),(30,-4));
                hall.Front(true,-27.79f,-8.75f,8.75f,y,top,Jade67,-1,(-4.875f,-3.36f),(0,5.28f),(4.875f,-3.36f));
            }
            for(int s=-1;s<=1;s+=2){
                float lo=s<0?-38:8.75f,hi=s<0?-8.75f:38;
                if(s<0){
                    if(level==0)hall.Front(true,-15.32f,lo,hi,y,top,Claret,-1,
                        (-34.88f,3.17f),(-29.36f,-3.63f),(-24,4.84f),(-17.91f,-3.38f),(-12.13f,-3.15f));
                    else hall.Front(true,-15.32f,lo,hi,y,top,Claret,-1,
                        (-34.8f,-3.68f),(-28,-3.4f),(-22,-3.4f),(-15.7f,-3.4f));
                }else{
                    if(level==0)hall.Front(true,-15.32f,lo,hi,y,top,Claret,-1,
                        (12.13f,-3.15f),(17.91f,-3.38f),(24,4.84f),(29.36f,-3.63f),(34.62f,3.17f));
                    else hall.Front(true,-15.32f,lo,hi,y,top,Claret,-1,
                        (15.7f,-3.4f),(22,-3.4f),(28,-3.4f),(34.8f,-3.68f));
                }
                if(level==0){
                    hall.Front(false,s*37.83f,-15.34f,1.86f,y,top,Onyx67,s,
                        (-12.37f,-3.22f),(-6.75f,4.9f),(-1.31f,-3.45f));
                    hall.Front(false,s*8.58f,-31.64f,-15.15f,y,top,Jade67,s,
                        (-28.49f,-2.65f),(-23.1f,4.78f),(-18.29f,-2.76f));
                }else{
                    hall.Front(false,s*37.83f,-15.34f,1.86f,y,top,Onyx67,s,
                        (-12.31f,-3.24f),(-6.75f,-4.44f),(-1.37f,-3.29f));
                    hall.Front(false,s*8.58f,-27.91f,-15.15f,y,top,Jade67,s,
                        (-24.55f,-3.58f),(-18.38f,-3.17f));
                }
                // Each suite has two paths to the long public corridor
                // plus a separate service route along the rear wall.
                hall.Front(false,s*8.73f,-10.98f,1.83f,y,top,Walnut67,s,(-6.75f,4.5f),(-1.16f,2.54f));
                hall.Front(false,s*26.91f,-10.98f,1.83f,y,top,Jade67,s,(-6.75f,4.3f),(-1.16f,2.54f));
                if(s<0)hall.Front(true,-3.9f,-21.5f,-8.72f,y,top,Claret,-1,(-18.65f,2.47f),(-12f,2.57f));
                else hall.Front(true,-3.9f,8.72f,21.5f,y,top,Claret,-1,(12f,2.57f),(18.65f,2.47f));
                // Continuous runner and narrow inlays between the two entrances.
                b.Tile(s*19,y+.026f,-6.75f,38,3.38f,Jade67);
                b.Tile(0,y+.032f,-6.75f+s*1.51f,76,.085f,Brass);
                b.Tile(0,y+.032f,-6.75f+s*1.34f,76,.046f,Champagne67);
                b.Tile(s*24,y+.021f,-6.75f,3.74f,17.5f,Claret);
                b.Tile(s*1.83f,y+.038f,-19.2f,.12f,24.5f,Champagne67);
                b.Tile(s*2.02f,y+.036f,-19.2f,.19f,24.5f,Onyx67);
                for(int j=-4;j<=4;j++)b.Tile(j*7.76f,y+.034f,-6.75f+s*1.06f,.38f,.08f,Brass);
                foreach(float z in new[]{-11.1f,-2.52f}){
                    b.Tile(s*25.68f,y+.028f,z,.064f,8.6f,Champagne67);
                    b.Tile(s*22.32f,y+.028f,z,.064f,8.6f,Champagne67);
                }
                if(level==1)Marble67(b,s*30,-13.25f,y,8,2,16,4.5f);
            }
            b.Tile(0,y+.028f,-19.76f,3.53f,23.34f,Claret);
            Sunburst67(b,0,y+.048f,-6.75f,1.13f,Opal);
            Sunburst67(b,0,y+.041f,-21.78f,1.12f,Champagne67);
            for(int i=-4;i<=4;i++)Coffer67(b,i*8.28f,top,-6.73f,7.85f,5.76f);
            Coffer67(b,0,top,-16.43f,10.2f,7.42f);
            Coffer67(b,0,top,-24.06f,10.2f,7.25f);
        }
        // A stepped brass fascia wraps the balcony. Do not close the central
        // rail gap; it is the editor's landing for a vertical zipline.
        for(int s=-1;s<=1;s+=2){
            for(int j=0;j<3;j++){
                b.B(s*23.34f,5.22f+j*.14f,-15.55f,29.34f,.155f,.38f+j*.11f,j==1?Brass:Onyx67);
                b.B(s*23.34f,10.25f+j*.19f,-15.59f,29.34f,.21f,.43f+j*.13f,j==1?Brass:Travertine);
            }
            b.B(s*8.75f,5.33f,-23.48f,.35f,.38f,16.36f,Onyx67);
            b.B(s*8.82f,5.18f,-23.48f,.39f,.092f,16.36f,Brass);
            b.B(s*5.66f,5.21f,-31.73f,6.52f,.37f,.41f,Brass);
        }
    }

    static void EastHotel67(LobbyStone h){
        for(int level=0;level<2;level++){
            float y=level==0?.12f:Mezz67,top=level==0?5.14f:10.45f;
            Marble67(h.art,-2.25f,0,y,9,12,17.5f,23);
            if(level==0){
                h.Front(false,-10.83f,-11.5f,11.5f,y,top,Claret,-1,
                    (-8.02f,-3.87f),(-.5f,5.06f),(6.52f,-4.36f));
                h.Front(false,10.82f,-11.5f,11.5f,y,top,Claret,1,(-7.52f,-3.9f),(-.5f,4.47f),(7.51f,-3.88f));
            }else{
                h.Front(false,-10.83f,-11.5f,11.5f,y,top,Jade67,-1,
                    (-8.49f,-2.81f),(-4.36f,3.16f),(0,-2.52f),(3.87f,2.98f),(8.14f,-3.31f));
                h.Front(false,10.82f,-11.5f,11.5f,y,top,Jade67,1,(-7.51f,-3.9f),(-.5f,-4.47f),(7.51f,-3.88f));
            }
            for(int s=-1;s<=1;s+=2){
                h.Front(true,s*11.33f,-10.95f,10.95f,y,top,Walnut67,s,
                    (-6.08f,-4.99f),(0,level==0?4.37f:-4.37f),(6.8f,-4.4f));
                h.Front(true,s*2.88f,-10.84f,-2.87f,y,top,Claret,s,(-8.47f,2.28f),(-4.73f,2.11f));
                h.art.Tile(s*1.77f,y+.032f,0,.09f,22.87f,Champagne67);
                h.art.Tile(-2.25f,y+.038f,s*1.48f,17.5f,.103f,Brass);
            }
            h.art.Tile(0,y+.021f,0,3.75f,22.81f,Claret);
            h.art.Tile(-2.25f,y+.027f,0,17.5f,3.26f,Jade67);
            Sunburst67(h.art,0,y+.048f,0,1.14f,Opal);
            for(int j=-1;j<=1;j++)Coffer67(h.art,-2.25f,top,j*7.42f,12.32f,6.79f);
        }
    }
}
