using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // All dimensions are in the axes of the surveyed hotel. The rows of
    // small shops follow the 33.8 degree frontages in StripPassages.json.
    const int Jade67=0x164954,Onyx67=0x1C2934,Walnut67=0x693D32,Champagne67=0xF2CA79;
    readonly struct ShopSite67 {
        internal readonly string label;
        internal readonly float x,z,u,v;
        internal readonly int tone;
        internal ShopSite67(string label,float x,float z,int tone){
            this.label=label;this.x=x;this.z=z;this.tone=tone;
            u=.82903757f*(x+68)+.5591929f*(z+52);
            v=-.5591929f*(x+68)+.82903757f*(z+52);
        }
        internal bool Attached=>v> -24&&Abs(u)<38;
        internal float Back=>Attached?-15.5f-v:4.13f;
        internal Vector3 World(float px,float y,float pz)=>XZ(x,z)+Y(-34)*V(px,y,pz);
    }
    static readonly ShopSite67[] boulevard67={
        new ShopSite67("咖啡廊",-28.5f,-48.6f,0x20605A),
        new ShopSite67("花艺店",-61.1f,-92.1f,0x703547),
        new ShopSite67("行李寄存",-92.8f,-91.7f,0x304659),
        new ShopSite67("钟表廊",-86.4f,-87.4f,0x735038),
        new ShopSite67("旅行书屋",-33,-73.3f,0x225A64)
    };
    static bool MarketCut67(float s,float t,float y){
        // The detached baggage shop projects past the rear edge of the
        // two shops built into the hotel. Clear its back doorstep as well.
        if(t> -13.35f||t< -43||y>=5.86f)return false;
        foreach(var shop in boulevard67){
            float u=Abs(s-shop.u),v=t-shop.v;
            if(u<3.43f&&v> -4.43f&&v<shop.Back+.23f)return true;
            if(y<3.65f&&u<1.55f&&Abs(v)<5.67f)return true;
        }
        return false;
    }

    // Plan the same frames we will install, before decoding the old hotel.
    // A rectangular building cut alone leaves the original wall or a second
    // pane just outside a new window, particularly on the rotated facades.
    readonly List<(LobbyStone shell,string name,Vector3 at,float yaw)> stripFronts67=
        new List<(LobbyStone,string,Vector3,float)>();
    Dictionary<Vector2Int,ulong> windowColumns67;

    void PlanFronts67(){
        windowColumns67=new Dictionary<Vector2Int,ulong>(12288);
        PlanGalleries67();
        PlanShops67();
    }
    void PlanFront67(LobbyStone shell,string name,Vector3 at,float yaw){
        stripFronts67.Add((shell,name,at,yaw));
        shell.MarkWindowColumns(windowColumns67,at,Y(yaw));
    }
    void InstallFronts67(){
        foreach(var plan in stripFronts67)plan.shell.Place(plan.name,plan.at,plan.yaw);
        stripFronts67.Clear();
    }
    bool ReplaceStripCell67(float x,float y,float z,int finish){
        if(LobbyCut(x,y,z,finish))return true;
        if(x>30||y<0||y>=16)return false;
        var cell=new Vector2Int(FloorToInt(x*4),FloorToInt(z*4));
        return windowColumns67.TryGetValue(cell,out ulong rows)&&(rows&(1UL<<FloorToInt(y*4)))!=0;
    }

    sealed partial class LobbyStone {
        readonly List<(Vector3 p,bool along,float w,float h,int sign)> panes=
            new List<(Vector3,bool,float,float,int)>();
        // Positive widths cut a walk-through portal. Negative widths are
        // glazed lights, with real masonry under the sill and above the head.
        // Draw identical trim on both faces of a wall. Side and end walls
        // overlap at their corners by half a block so oblique views stay sealed.
        internal void Front(bool along,float fix,float a,float b,float y,float top,int tint,
                            int outer,params (float at,float span)[] cuts){
            const float depth=.32f;
            void B(float u,float cy,float w,float h,float d,int color,bool solid=false,float alpha=1){
                if(w<=.001f||h<=.001f)return;
                var p=along?V(u,cy,fix):V(fix,cy,u);
                var size=along?V(w,h,d):V(d,h,w);
                if(solid)Block(p.x,p.y,p.z,size.x,size.y,size.z,color);
                else art.Box(p,size,C(color,alpha));
            }
            void Panel(float lo,float hi){
                float w=hi-lo,c=(lo+hi)*.5f;
                if(w<.001f)return;
                B(c,(y+top)*.5f,w,top-y,depth,Travertine,true);
                B(c,y+.52f,w,1.04f,.348f,tint);
                B(c,y+.14f,w,.28f,.405f,Onyx67);
                B(c,y+1.07f,w,.071f,.396f,Brass);
                if(w<1.32f)return;
                // Fluted pilasters with inset mirrored fans, a dark stepped
                // plinth and a narrow illuminated keystone.
                int bays=Max(1,RoundToInt(w/2.65f));
                for(int j=0;j<bays;j++){
                    float center=lo+w*(j+.5f)/bays;
                    float width=w/bays-.32f,ht=top-y-1.82f;
                    B(center,y+1.29f+ht*.5f,width,ht,.373f,Brass);
                    B(center,y+1.29f+ht*.5f,width-.105f,ht-.116f,.393f,tint);
                    for(int k=-2;k<=2;k++){
                        float h=ht*(.74f-.17f*Abs(k));
                        B(center+k*.135f*width,y+1.54f+h*.5f,width*.068f,h,.416f,
                            k==0?Opal:Champagne67,false,k==0?.16f:1);
                    }
                }
            }
            float cursor=a;
            foreach(var cut in cuts){
                bool glass=cut.span<0;
                float u=cut.at,width=Abs(cut.span),half=width*.5f;
                float head=Min(top-.73f,y+(glass?3.51f:3.67f));
                if(u-half<cursor-.001f||u+half>b+.001f)throw new System.InvalidOperationException("Overlapping hotel openings");
                Panel(cursor,u-half);cursor=u+half;
                B(u,(head+top)*.5f,width,top-head,depth,Travertine,true);
                B(u,head+.19f,width+.18f,.32f,.441f,tint);
                B(u,head+.044f,width+.28f,.084f,.51f,Brass);
                B(u,head+.21f,width-.18f,.066f,.46f,Opal,false,.13f);
                for(int k=-1;k<=1;k+=2){
                    B(u+k*(half+.026f),(head+y)*.5f,.18f,head-y,.45f,Onyx67);
                    B(u+k*(half+.04f),(head+y)*.5f,.055f,head-y,.485f,Brass);
                    B(u+k*(half+.03f),y+.17f,.23f,.34f,.5f,Brass);
                }
                if(glass){
                    const float sill=1.12f;
                    B(u,y+sill*.5f,width,sill,depth,Travertine,true);
                    B(u,y+.54f,width,.99f,.342f,tint);
                    B(u,y+.14f,width,.28f,.405f,Onyx67);
                    B(u,y+1.058f,width+.064f,.113f,.48f,Brass);
                    float cy=(y+sill+head)*.5f;
                    panes.Add((along?V(u,cy,fix):V(fix,cy,u),along,width,head-y-sill,outer));
                }else{
                    // Top relief over a door leaves the full capsule lane free.
                    for(int i=-2;i<3;i++)B(u+i*.16f,head+.429f,.132f,.256f-.068f*Abs(i),.491f,Brass);
                }
            }
            Panel(cursor,b);
            B((a+b)*.5f,top-.136f,b-a,.272f,.41f,Onyx67);
            B((a+b)*.5f,top-.288f,b-a,.063f,.458f,Brass);
        }

        // Record 25 cm cells inside each reveal. A bit per height keeps the
        // two floors independent. Keep the sill, head and existing piers.
        internal void MarkWindowColumns(Dictionary<Vector2Int,ulong> columns,Vector3 at,Quaternion q){
            const float reach=2.25f;
            foreach(var pane in panes){
                var center=at+q*pane.p;
                var along=q*(pane.along?Vector3.right:Vector3.forward);
                var normal=q*(pane.along?Vector3.forward:Vector3.right)*pane.sign;
                float half=pane.w*.5f+.17f;
                int low=FloorToInt((center.y-pane.h*.5f)*4);
                int high=CeilToInt((center.y+pane.h*.5f)*4);
                ulong rows=(1UL<<high)-(1UL<<low);
                float radius=Sqrt(half*half+reach*reach);
                for(int x=FloorToInt((center.x-radius)*4);x<=FloorToInt((center.x+radius)*4);x++)
                for(int z=FloorToInt((center.z-radius)*4);z<=FloorToInt((center.z+radius)*4);z++){
                    var delta=XZ(x*.25f+.125f,z*.25f+.125f)-center;
                    float depth=Vector3.Dot(normal,delta);
                    if(depth<-.25f||depth>reach||Abs(Vector3.Dot(along,delta))>half)continue;
                    var key=new Vector2Int(x,z);
                    columns.TryGetValue(key,out ulong old);
                    columns[key]=old|rows;
                }
            }
        }

        void InstallPanes(Transform root){
            foreach(var pane in panes){
                var p=pane.p;float w=pane.w,h=pane.h;
                var o=Node("酒店窗",p,root,Detail);
                var box=Solid(o,default,pane.along?V(w,h,.068f):V(.068f,h,w));
                const int tint=0x95CBCE;
                region.scenery.Add(box,new Prop{go=o,box=box,pos=o.transform.position,hp=.3f,id="CampWindow",tint=C(tint)});
                var mesh=new Batch();var u=pane.along?Vector3.right:Vector3.forward;
                var normal=(pane.along?Vector3.forward:Vector3.right)*pane.sign;
                mesh.Face(-u*(w*.5f)-Up(h*.5f),u*w,Up(h),normal,w,h,C(tint));
                mesh.Place("镜面玻璃",default,false,o.transform,Mat("CampGlass67"));
                var bars=new Batch();
                void Bar(float x,float y,float width,float height){
                    bars.Box(u*x+Up(y),pane.along?V(width,height,.062f):V(.062f,height,width),C(Brass));
                }
                Bar(0,h*.268f,w,.061f);
                for(int s=-1;s<=1;s+=2)Bar(s*w*.32f,0,.051f,h);
                if(w>2.85f)Bar(0,0,.045f,h);
                bars.Place("镶金细格",default,false,o.transform);
            }
        }
    }
}
