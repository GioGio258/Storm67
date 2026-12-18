using System;
using System.Collections.Generic;

// A small overlay for the surveyed Wake hangar. Coordinates are in the game's
// imported map space; this is not a model of real structural engineering.
internal static partial class BuildingGeometry67
{
    internal enum Role : byte { Stock, Core, GroundPanel, UpperPanel, Fixture }
    internal enum ReferenceUse : byte { None, Signal, Locker, Cargo, Pump, Dock, Reception, Gallery, Utility }
    internal enum Finish : byte { Concrete, Frame, Brick, Glass, Timber, Steel, Tile, Paint, Light }
    internal readonly struct Room
    {
        internal readonly string name;
        internal readonly float x,z,width,depth;
        internal readonly int kind,trim,levels,entries;
        internal readonly float ground;
        internal readonly ReferenceUse theme;
        internal bool OriginalHangar=>kind<5;
        internal Room(string name,float x,float z,float width,float depth,int kind,int trim,int levels=2,float ground=5.22f,int entries=3,ReferenceUse theme=ReferenceUse.None)
        {this.name=name;this.x=x;this.z=z;this.width=width;this.depth=depth;this.kind=kind;this.trim=trim;this.levels=levels;this.ground=ground;this.entries=entries;this.theme=theme;}
        internal Room Dress(ReferenceUse use)=>new Room(name,x,z,width,depth,kind,trim,levels,ground,entries,use);
        internal float Left=>x-width*.5f;
        internal float Right=>x+width*.5f;
        internal float South=>z-depth*.5f;
        internal float North=>z+depth*.5f;
        internal bool Opens(int sign)=>(entries&(sign<0?1:2))!=0;
        internal bool Workshop=>kind==0;
        internal bool Overlaps(float x0,float y0,float z0,float x1,float y1,float z1)=>
            x1>Left-.25f&&x0<Right+.25f&&z1>South-1.25f&&z0<North+1.25f&&y1>ground-.21f&&y0<ground+levels*Storey+.78f;
        internal bool Replaces(float x,float y,float z,int finish){
            float low=OriginalHangar?5.25f:ground-.16f;
            float high=OriginalHangar?(Workshop?10.25f:12f):ground+levels*Storey+.26f;
            if(finish==10||finish==11||y<low||y>=high)return false;
            if(x>=Left-.25f&&x<Right+.25f&&z>=South-.25f&&z<North+.25f)return true;
            // Short, floor-level aprons clear the new doors of nearby small
            // imported fixtures, without touching the hangar's outer walls.
            return !Workshop&&Opens(z<this.z?-1:1)&&y<(OriginalHangar?7.72f:ground+2.48f)&&Math.Abs(x-this.x)<1.03f&&z>=South-1.25f&&z<North+1.25f;
        }
    }
    // The West workshop replaces a freestanding imported building. The other
    // four floor-edge rooms replace fittings only, inside the original hangar.
    // They do not replace its perimeter, roof, wider doorways or aircraft aisle.
    internal static readonly Room[] WakeRooms={
        new Room("西侧机修楼",196,-36.125f,6.75f,11.75f,0,0x386C72),
        new Room("器材间",219.25f,-36.75f,6.5f,8,1,0x6B7E53),
        new Room("值班室",243.25f,-37.5f,6.5f,8,2,0xBB7851),
        new Room("勤务间",217.75f,-55.625f,6.5f,8.25f,3,0x847965),
        new Room("飞行简报室",239.75f,-55.625f,6.5f,8.25f,4,0x426F85)
    };
    internal const float Storey=3.08f, StepRise=Storey/16, StairX=1.81f, StairBottom=-2.52f, StairRun=4.73f,
        StairWidth=1.43f, StairHead=StairBottom+StairRun, DoorHalf=.89f, DoorTop=2.24f;
    internal readonly struct Box
    {
        internal readonly float x,y,z,w,h,d,alpha;
        internal readonly int tint,group,level;
        internal readonly Role role;
        internal readonly Finish finish;
        internal readonly bool solid;
        internal Box(float x,float y,float z,float w,float h,float d,int tint,Finish finish,bool solid,
            Role role,int group,int level,float alpha)
        {this.x=x;this.y=y;this.z=z;this.w=w;this.h=h;this.d=d;this.tint=tint;this.finish=finish;this.solid=solid;this.role=role;this.group=group;this.level=level;this.alpha=alpha;}
    }

    // The layout has two end exits, a straight central passage, and one staircase
    // along the right-hand wall. Wide landings keep the top step off the doorway.
    internal static List<Box> RoomLayout(Room room)
    {
        const int beam=0x505A58,slab=0x888779,col=0xC3BEA8,baseWall=0xA39F8A,grey=0x515B5C,
            wood=0x876747,woodTop=0xAF8D5C,glass=0x568495,paint=0xEFDA9A,chalk=0xEAE9D1;
        const float wall=.25f;
        bool publicRoom=room.theme==ReferenceUse.Reception||room.theme==ReferenceUse.Gallery;
        var parts=new List<Box>(260);
        int level=0,group=0;
        void B(float x,float y,float z,float w,float h,float d,int tint,Finish finish=Finish.Brick,bool solid=true,
            Role role=Role.Core,float alpha=1)
            =>parts.Add(new Box(x,y,z,w,h,d,tint,finish,solid,role,role==Role.Core?0:group,level,alpha));
        float a=room.width*.5f,b=room.depth*.5f;
        B(0,room.OriginalHangar?-.13f:-.255f,0,room.width,room.OriginalHangar?.32f:.57f,room.depth,slab,Finish.Concrete);
        for(level=0;level<room.levels;level++){
            float y=level*Storey;
            int inside=publicRoom?(room.theme==ReferenceUse.Reception?0xBAAA95:0xCEC1AB):level==0?baseWall:col;
            // Frame, floor and stair remain the same geometry after damage.
            for(int sx=-1;sx<=1;sx+=2)for(int sz=-1;sz<=1;sz+=2){
                B(sx*(a-.223f),y+Storey*.5f,sz*(b-.227f),.415f,Storey,.433f,
                    level==0?grey:beam,Finish.Frame);
            }
            for(int s=-1;s<=1;s+=2){
                B(s*(a-.168f),y+Storey-.183f,0,.336f,.28f,room.depth,beam,Finish.Frame);
                B(0,y+Storey-.178f,s*(b-.195f),room.width-.48f,.3f,.39f,beam,Finish.Frame);
                float z=s*(b-wall*.5f);
                // Keep the rough openings in the main collision mesh. Only the
                // leaf, handle and signage share one breakable door assembly.
                if(level==0&&!room.Opens(s)){
                    B(0,1.34f,z,room.width-.48f,2.68f,wall,inside);
                    B(0,1.51f,z+s*.13f,room.width-.83f,.102f,.041f,room.trim,Finish.Paint,false);
                }else if(level==0){
                    float jamb=(a-.37f-DoorHalf);
                    for(int k=-1;k<=1;k+=2){
                        B(k*(DoorHalf+jamb*.5f),y+1.34f,z,jamb,2.68f,wall,inside);
                        B(k*(DoorHalf+.071f),1.117f,z,.142f,2.234f,.304f,grey,Finish.Frame);
                    }
                    B(0,(DoorTop+2.695f)*.5f,z,1.78f,2.695f-DoorTop,wall,beam,Finish.Frame);
                    group++;
                    float leafSide=s>0?1:-1;
                    B(leafSide*1.164f,1.121f,z+s*.166f,.671f,2.13f,.094f,wood,Finish.Timber,true,Role.Fixture);
                    for(int d=0;d<6;d++)B(leafSide*1.164f,.31f+d*.324f,z+s*.221f,.622f,.037f,.022f,
                        d%2==0?woodTop:grey,Finish.Paint,false,Role.Fixture);
                    B(leafSide*.932f,1.1f,z+s*.231f,.067f,.255f,.073f,grey,Finish.Steel,false,Role.Fixture);
                    B(0,2.48f,z+s*.18f,1.08f,.231f,.049f,room.trim,Finish.Paint,false,Role.Fixture);
                }else{
                    // Both upper corners have removable wall/roof skirts, not
                    // load-bearing posts. The low sill remains usable as cover.
                    float w=room.width-1.05f;
                    B(0,y+.433f,z,w,.866f,wall,inside);
                    B(0,y+2.605f,z,w,.29f,wall,inside);
                    group++;
                    B(0,y+1.677f,z,w-.05f,1.617f,.052f,glass,Finish.Glass,true,Role.Fixture,.54f);
                    for(int k=-2;k<=2;k++)B(k*w/5,y+1.677f,z,.067f,1.667f,.101f,
                        grey,Finish.Steel,false,Role.Fixture);
                    for(int k=-1;k<=1;k+=2){
                        group++;
                        B(k*(a-.752f),y+1.781f,z,.657f,1.902f,.299f,room.trim,Finish.Brick,true,Role.UpperPanel);
                        B(k*(a-.88f),y+Storey+.162f,z+.061f*s,1.1f,.327f,.403f,
                            room.trim,Finish.Paint,false,Role.UpperPanel);
                        B(k*(a-.56f),y+1.779f,z+s*.161f,.068f,1.906f,.056f,beam,Finish.Paint,false,Role.UpperPanel);
                    }
                }

                float x=s*(a-wall*.5f);
                float band=room.depth*.33f,span=room.depth-.9f-2*band;
                // Lower sides have one small replaceable bay apiece. The long
                // end panels and jambs always stay together with the frame.
                for(int k=-1;k<=1;k+=2){
                    float z0=k*(span+band)*.5f;
                    if(level==0)B(x,y+1.38f,z0,wall,2.76f,band,inside);
                    else{
                        float lip=Math.Min(band*.39f,.94f);
                        B(x,y+1.38f,z0-k*lip*.5f,wall,2.76f,band-lip,inside);
                        group++;
                        B(x,y+1.38f,z0+k*(band-lip)*.5f,wall,2.76f,lip,room.trim,
                            Finish.Brick,true,Role.UpperPanel);
                    }
                }
                float partial=level==0?.98f:.79f;
                if(level>0)B(x,y+(.36f+partial)*.5f,0,wall,partial-.36f,span,inside);
                B(x,y+2.665f,0,wall,.283f,span,inside);
                group++;
                B(x,y+1.776f,0,.056f,1.465f,span-.05f,glass,Finish.Glass,true,Role.Fixture,.53f);
                for(int j=-1;j<=1;j++)B(x,y+1.776f,j*span*.282f,.116f,1.59f,.069f,
                    grey,Finish.Steel,false,Role.Fixture);
                if(level==0){
                    group++;
                    B(x,.178f,0,wall,.356f,span,room.trim,Finish.Brick,true,Role.GroundPanel);
                    B(x+s*.142f,.199f,0,.038f,.094f,span-.03f,paint,Finish.Paint,false,Role.GroundPanel);
                    group++;
                    B(x,.693f,0,wall,.643f,span,inside,Finish.Brick,true,Role.GroundPanel);
                    // The permanent sill is omitted from the replaceable bay:
                    // after the two panels go, the low side opening is clear.
                }else B(x,y+.177f,0,wall,.354f,span,inside);
            }
            if(level+1<room.levels){
                // The hole follows the head of the straight flight; the west
                // half and the two landings use ordinary floor collision.
                float stair0=StairX-StairWidth*.5f-.14f,stair1=StairX+StairWidth*.5f+.14f;
                float hole0=StairBottom+.52f,hole1=StairHead-.038f;
                void Floor(float x0,float x1,float z0,float z1){
                    B((x0+x1)*.5f,Storey-.106f,(z0+z1)*.5f,x1-x0,.212f,z1-z0,slab,Finish.Tile);
                }
                Floor(-a,stair0,-b,b);Floor(stair1,a,-b,b);
                Floor(stair0,stair1,-b,hole0);Floor(stair0,stair1,hole1,b);
                for(int k=0;k<16;k++){
                    float top=(k+1)*StepRise,z=StairBottom+StairRun*(k+.5f)/16;
                    B(StairX,top-.091f,z,StairWidth,.182f,StairRun/16+.008f,k%2==0?slab:0x79847F,Finish.Tile);
                    float support=top-.173f;
                    B(StairX+StairWidth*.431f,support*.5f,z,.194f,support,StairRun/16+.01f,beam,Finish.Frame);
                    B(StairX-StairWidth*.44f,top+.015f,z,.081f,.03f,StairRun/16,
                        paint,Finish.Paint,false);
                    if(k%4==0){
                        B(StairX+StairWidth*.47f,top+.396f,z,.076f,.797f,.076f,beam,Finish.Steel,false);
                        B(StairX+StairWidth*.47f,top+.78f,z,.088f,.071f,StairRun/16,
                            room.trim,Finish.Steel,false);
                    }
                }
                B(stair0+.012f,Storey+.4f,(hole0+hole1)*.5f,.08f,.8f,hole1-hole0,beam,Finish.Steel);
            }else{
                const float corner=1.1f;
                float roof=(level+1)*Storey;
                int top=room.Workshop?0x787E71:0x8B8C7C;
                B(0,roof-.116f,0,room.width-2*corner,.232f,room.depth,top,Finish.Tile);
                for(int l=-1;l<=1;l+=2){
                    B(l*(a-corner*.5f),roof-.116f,0,corner,.232f,room.depth-2*corner,top,Finish.Tile);
                    for(int s=-1;s<=1;s+=2){
                        group++;
                        float x=l*(a-corner*.5f),z=s*(b-corner*.5f);
                        B(x,roof-.116f,z,corner,.232f,corner,top,Finish.Tile,true,Role.UpperPanel);
                        B(x,roof+.099f,z,1.31f,.198f,1.36f,room.trim,Finish.Paint,false,Role.UpperPanel);
                        B(x,roof+.181f,z,1.15f,.137f,.087f,beam,Finish.Steel,false,Role.UpperPanel);
                    }
                }
            }

            // The wall-side aisle is intentionally clear of the stair and both
            // exits. The five room uses have different removable furniture.
            float fy=y+(level==0?.03f:0),fx=-a+.84f;
            int use=(room.kind+level)%5;
            void Furn(float x,float dy,float z,float w,float h,float d,int c,Finish f=Finish.Timber,bool solid=true,float alpha=1)
                =>B(x,fy+dy,z,w,h,d,c,f,solid,Role.Fixture,alpha);
            void Table(float x,float z,float d,bool computer){
                group++;
                Furn(x,.985f,z,1.14f,.144f,d,woodTop);
                for(int sx=-1;sx<=1;sx+=2)for(int sz=-1;sz<=1;sz+=2)
                    Furn(x+sx*.467f,.464f,z+sz*(d*.5f-.12f),.109f,.928f,.119f,grey,Finish.Steel);
                if(computer){
                    Furn(x-.253f,1.33f,z,.096f,.49f,.693f,grey,Finish.Steel);
                    Furn(x-.195f,1.348f,z,.019f,.365f,.584f,0x63C5B8,Finish.Light,false,.15f);
                    Furn(x+.092f,1.087f,z,.292f,.063f,.553f,grey,Finish.Steel,false);
                }else for(int j=0;j<4;j++){
                    Furn(x-.21f+.082f*j,1.085f,z-.36f+.218f*j,.19f,.04f,.155f,
                        j%2==0?room.trim:beam,Finish.Steel,false);
                }
            }
            if(room.theme!=ReferenceUse.None){
                // All furniture stays in the surveyed wall-side bay. The core,
                // stairs, both exits and the adjacent circulation lanes are unchanged.
                switch(room.theme){
                    case ReferenceUse.Signal:
                        Table(fx,-.59f,2.14f,true);
                        group++;Furn(fx,1.088f,1.78f,1.1f,2.17f,1.17f,0x3F5364,Finish.Steel);
                        for(int i=0;i<5;i++){
                            Furn(fx+.565f,.45f+i*.322f,1.75f,.034f,.117f,.84f,grey,Finish.Steel,false);
                            Furn(fx+.60f,.45f+i*.322f,2.06f,.022f,.033f,.031f,0x84E2C3,Finish.Light,false,.17f);
                        }
                        break;
                    case ReferenceUse.Locker:
                        Table(fx,-1.23f,1.42f,false);
                        for(int i=0;i<3;i++){
                            float u=.99f+i*.60f;
                            group++;Furn(fx,.913f,u,1.03f,1.82f,.538f,0x787B69,Finish.Steel);
                            Furn(fx+.529f,.998f,u,.035f,1.61f,.453f,0x47585A,Finish.Steel,false);
                            Furn(fx+.553f,1.06f,u-.122f,.038f,.19f,.041f,chalk,Finish.Steel,false);
                        }
                        break;
                    case ReferenceUse.Cargo:
                    case ReferenceUse.Dock:
                        Table(fx,1.70f,room.theme==ReferenceUse.Dock?1.95f:1.67f,false);
                        for(int i=0;i<2;i++){
                            float z=-1.01f-i*.92f;
                            group++;Furn(fx,.066f,z,1.19f,.132f,.854f,wood,Finish.Timber);
                            Furn(fx,.413f,z,1.105f,.632f,.787f,0x8B7D5B,Finish.Timber);
                            if(i==0)Furn(fx,.994f,z,.989f,.519f,.743f,room.trim,Finish.Timber);
                            for(int d=-1;d<=1;d+=2)Furn(fx+.558f,.425f,z+d*.285f,.035f,.63f,.085f,0xBBA77B,Finish.Paint,false);
                        }
                        if(room.theme==ReferenceUse.Dock){
                            group++;Furn(-a+.084f,1.74f,1.74f,.08f,1.08f,1.23f,0x42555E,Finish.Steel,false);
                            Furn(fx,.1f,2.18f,.42f,.198f,.49f,0x46565A,Finish.Steel);
                            for(int i=0;i<3;i++)Furn(-a+.159f,1.73f,1.35f+i*.33f,.084f,.67f,.083f,0xD7A35B,Finish.Steel,false);
                        }
                        break;
                    case ReferenceUse.Pump:
                    case ReferenceUse.Utility:
                        for(int i=0;i<2;i++){
                            float z=-1.24f+i*2.32f;
                            group++;Furn(fx,.437f,z,1.06f,.87f,room.theme==ReferenceUse.Pump?.99f:1.20f,
                                room.theme==ReferenceUse.Pump?0x546463:0x465463,Finish.Steel);
                            Furn(fx,.993f,z,.63f,.253f,.71f,0x273C40,Finish.Steel);
                            Furn(fx+.53f,.67f,z,.06f,.27f,.368f,room.theme==ReferenceUse.Pump?0xCAA760:room.trim,Finish.Paint,false);
                            Furn(-a+.11f,1.54f,z,.16f,1.39f,.141f,0x6E7471,Finish.Steel,false);
                        }
                        break;
                    default:
                        if(room.theme==ReferenceUse.Reception&&level==0){
                            group++;Furn(fx,.432f,1.46f,1.26f,.862f,2.29f,0x463734);
                            Furn(fx,.915f,1.46f,1.36f,.12f,2.38f,0xB99563,Finish.Tile);
                            Furn(fx+.21f,1.087f,1.69f,.23f,.23f,.39f,grey,Finish.Steel,false);
                            for(int i=0;i<7;i++)Furn(fx+.624f,.478f,.56f+i*.30f,.031f,.66f,.092f,0xBD9653,Finish.Steel,false);
                        }else{
                            group++;Furn(fx,.482f,1.64f,1.26f,.958f,1.29f,wood,Finish.Timber);
                            Furn(fx,.992f,1.64f,1.33f,.10f,1.35f,0xBCA884,Finish.Tile);
                            Furn(fx,1.214f,1.64f,.212f,.37f,.343f,room.trim,Finish.Glass,false,.70f);
                            Furn(-a+.10f,1.669f,1.6f,.089f,1.1f,1.15f,0xBB9552,Finish.Paint,false);
                        }
                        group++;Furn(fx,.3f,-1.39f,1.17f,.61f,1.83f,0x62504A);
                        Furn(fx,.665f,-1.39f,1.17f,.185f,1.81f,0x743F4D);
                        Furn(-a+.235f,.95f,-1.39f,.284f,.58f,1.81f,0x743F4D);
                        break;
                }
                group++;Furn(-1.41f,2.813f,.31f,1.48f,.13f,.213f,publicRoom?0xBDA572:beam,Finish.Steel,false);
                Furn(-1.41f,2.728f,.31f,1.36f,.066f,.17f,publicRoom?0xFFE7AA:0xDFEAD3,Finish.Light,false,.14f);
                continue;
            }
            Table(fx,-.66f,use==0?2.33f:1.647f,use==2||use==4);
            if(use==3){
                group++;
                Furn(fx,.35f,1.78f,1.2f,.66f,1.98f,wood);
                Furn(fx,.755f,1.78f,1.29f,.158f,1.99f,0xADB392);
                Furn(fx,.884f,2.398f,.998f,.115f,.536f,chalk);
            }else{
                group++;
                Furn(fx,.823f,1.87f,1.16f,1.64f,1.201f,use==4?room.trim:grey,Finish.Steel);
                for(int j=0;j<4;j++){
                    Furn(fx+.587f,.287f+j*.368f,1.87f,.028f,.282f,1.079f,room.trim,Finish.Paint,false);
                    Furn(fx+.626f,.287f+j*.368f,1.87f,.043f,.044f,.267f,chalk,Finish.Steel,false);
                }
                if(use==1){
                    group++;
                    Furn(fx,.276f,-2.79f,1.05f,.552f,.758f,woodTop);
                    Furn(fx,.581f,-2.79f,1.08f,.058f,.794f,grey,Finish.Steel,false);
                }
            }
            if(use==2||use==4){
                group++;
                Furn(-a+.181f,1.754f,1.9f,.07f,.711f,1.66f,use==2?grey:0x4B6162,Finish.Paint,false);
                for(int j=0;j<4;j++)Furn(-a+.227f,1.61f+.104f*j,1.93f,.017f,.022f,
                    1.159f-.091f*j,paint,Finish.Paint,false);
            }
            group++;
            Furn(-1.41f,2.815f,.31f,1.481f,.131f,.184f,beam,Finish.Steel,false);
            Furn(-1.41f,2.733f,.31f,1.413f,.052f,.154f,0xFFF0B8,Finish.Light,false,.14f);
        }
        return parts;
    }

    // Original hangar: preserve its perimeter columns, wide doors' headers and
    // roof centre. Designate small edge panels, glazing and fittings as game props.
    internal static Role Hangar(float x,float y,float z,int finish)
    {
        if(x<208.75f||x>=248.75f||z< -62.25f||z>= -29.25f||y<5.25f||y>=28)return Role.Stock;
        if(finish==10||finish==11||y<5.52f)return Role.Core;
        bool corner=(x<213||x>244.75f)&&(z< -58.75f||z> -32.75f);
        bool post=(x<210.6f||x>246.75f)&&(z< -60.8f||z> -30.45f);
        if(corner&&!post&&y>10.8f&&y<17.6f)return Role.UpperPanel;
        if(finish==2||finish==12||finish==15)return Role.Fixture;
        bool side=(x<211.6f||x>245.65f)&&((z> -57.5f&&z< -55.7f)||(z> -36.6f&&z< -34.8f));
        if(side&&y<7.68f)return Role.GroundPanel;
        if(y<9.3f&&x>211.5f&&x<246.5f&&z> -60&&z< -31.1f&&(finish==3||finish==4||finish==13||finish==14))
            return Role.Fixture;
        return Role.Core;
    }

    // Packed runs are immutable. Edits preserve run order and all cells
    // outside the selected survey boxes (including paving below the rooms).
    internal static byte[] FilterRuns(byte[] runs,float x,float y,float z,int roomMask)=>
        FilterRuns(WakeRooms,runs,x,y,z,(ulong)roomMask);
    internal static byte[] FilterRuns(Room[] rooms,byte[] runs,float x,float y,float z,ulong roomMask,
                                      Func<float,float,float,int,bool> carve=null){
        List<byte> output=null;
        for(int i=0;i<runs.Length;i+=6){
            int count=runs[i+3],finish=runs[i+5]>>4;
            float wx=x+(runs[i]+.5f)*.25f,wy=y+(runs[i+1]+.5f)*.25f;
            float wz0=z+(runs[i+2]+.5f)*.25f,wz1=wz0+count*.25f;
            ulong cut=0;
            if(carve!=null)for(int k=0;k<count;k++)if(carve(wx,wy,wz0+k*.25f,finish))cut|=1UL<<k;
            for(int j=0;j<rooms.Length;j++){
                if((roomMask&(1UL<<j))==0)continue;
                var room=rooms[j];
                if(wz1<=room.South-1.25f||wz0>=room.North+1.25f)continue;
                for(int k=0;k<count;k++)
                    if(room.Replaces(wx,wy,wz0+k*.25f,finish))cut|=1UL<<k;
            }
            if(cut==0){
                if(output!=null)for(int q=0;q<6;q++)output.Add(runs[i+q]);
                continue;
            }
            if(output==null){
                output=new List<byte>(runs.Length);
                for(int q=0;q<i;q++)output.Add(runs[q]);
            }
            for(int k=0;k<count;){
                if(((cut>>k)&1)!=0){k++;continue;}
                int first=k++;
                while(k<count&&((cut>>k)&1)==0)k++;
                output.Add(runs[i]);output.Add(runs[i+1]);output.Add((byte)(runs[i+2]+first));
                output.Add((byte)(k-first));output.Add(runs[i+4]);output.Add(runs[i+5]);
            }
        }
        return output==null?runs:output.ToArray();
    }

    // A motor can push at zero measured speed; parked/braked rigs with no
    // remaining travel must not repeatedly clear their surroundings.
    internal static bool CanCrushRoadside(bool land,bool pushing,float distance)
        =>land&&(pushing||distance>0);
    internal static bool CrushableContact(float castDistance,float hardStop,float along)
        =>castDistance<=hardStop+.008f&&(castDistance>=.001f||along>=-.052f);
    internal static bool IsCrushableRoadside(string id)
        =>id=="Marker"||id=="Reel"||id=="Case"||id=="Barrel";
}
