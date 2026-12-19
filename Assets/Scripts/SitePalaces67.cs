using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Rebuilt Wake barracks ring around the 北岸营区 courtyard. The three long
    // multi-storey blocks are carved out of the imported map (both Conquest and
    // Breakthrough share the same island) and replaced by furnished barracks
    // with permanent partitions, breakable windows and destructible furnishings.
    sealed class WakeCampBlock67 {
        public string name;
        public float x,z,yaw,hx,hz,floorY;
        public int variant;
        public const float Storey=3.4f, Wall=.40f, Divider=.20f, Aisle=1.33f;
        public const float StairX=4.11f, StepWidth=1.86f, Flight=2.70f;
        public readonly List<float> bays=new List<float>();
        public float Deck=>floorY+.021f;
        public float Split(int i)=>.5f*(bays[i-1]+bays[i]);
        public int Landing(int side)=>side<0?1:bays.Count-1;
        public float Mid(int side)=>Split(Landing(side));
        public Vector3 World(float u,float y,float v)=>V(x,Deck+y,z)+Y(yaw)*V(u,0,v);
        public Transform root;
        public void Local(float wx,float wz,out float lx,out float lz){
            float a=yaw*Deg2Rad,c=Cos(a),s=Sin(a),dx=wx-x,dz=wz-z;
            lx=dx*c-dz*s;lz=dx*s+dz*c;
        }
        public bool Inside(float wx,float wz,float m=0f){
            Local(wx,wz,out float lx,out float lz);
            return Abs(lx)<=hx+m&&Abs(lz)<=hz+m;
        }
    }
    enum CampSign67 { Passage, Stair, Aid, Dining, Radio, Bunk, Stores }
    sealed class CampPartBuilder {
        public readonly Batch b=new Batch();
        public Vector3 min=V(1e5f,1e5f,1e5f),max=V(-1e5f,-1e5f,-1e5f);
        public void P(float x,float y,float z,float w,float h,float d,int c,float a=1f){
            b.B(x,y,z,w,h,d,c,a);
            min=Vector3.Min(min,V(x-w*.5f,y-h*.5f,z-d*.5f));
            max=Vector3.Max(max,V(x+w*.5f,y+h*.5f,z+d*.5f));
        }
    }
    static readonly List<WakeCampBlock67> wakeCamp67=new List<WakeCampBlock67>();
    static WakeCampBlock67 WakeCampAt(float x,float z,float m=0f){
        foreach(var b in wakeCamp67)if(b.Inside(x,z,m))return b;
        return null;
    }
    static bool WakeCampCut(float x,float y,float z,int finish){
        if(finish==0||finish==10||finish==11)return false;
        foreach(var b in wakeCamp67){
            if(!b.Inside(x,z,4.2f))continue;
            // Remove the old block completely below the new slab so no low voxels
            // poke through the floor tiles, and clear native props and leftovers
            // pressed against the walls and door aprons.
            if(y>b.floorY-1.25f)return true;
        }
        return false;
    }
    void PlanSitePalaces(){
        wakeCamp67.Clear();
        if(arena!=0)return; // Wake only; Conquest and Breakthrough share the same camp.
        // Align the long wings with the eight original transverse walks.
        // The old north corner cut several metres into the west stair room.
        void Wing(string name,float x,float z,float yaw,float hz,int variant){
            var b=new WakeCampBlock67{name=name,x=x,z=z,yaw=yaw,hx=5.44f,hz=hz,variant=variant};
            foreach(var r in roomRoutes){
                b.Local(r.x,r.z,out float u,out float v);
                if(Abs(u)>.48f||Abs(v)>hz)continue;
                b.bays.Add(v);
            }
            b.bays.Sort();
            if(b.bays.Count!=(variant==1?2:3))throw new System.IO.InvalidDataException("Missing Wake barracks walk in "+name);
            b.floorY=elevations[Corner(RoundToInt(x),RoundToInt(z))]*.01f;
            wakeCamp67.Add(b);
        }
        Wing("西营房",123.9f,201,30,14.45f,0);
        Wing("北营房",148.4f,209.3f,-60,9.65f,1);
        Wing("东营房",157.5f,181.1f,30,14.45f,2);
    }
    void SetSitePalaceGrounds(){
        foreach(var b in wakeCamp67){
            short y=(short)RoundToInt(b.floorY*100);
            float reach=Sqrt(b.hx*b.hx+b.hz*b.hz)+1.4f;
            for(int x=FloorToInt(b.x-reach);x<=CeilToInt(b.x+reach);x++)
            for(int z=FloorToInt(b.z-reach);z<=CeilToInt(b.z+reach);z++){
                if(!b.Inside(x,z,1.58f))continue;
                int k=Corner(x,z);
                elevations[k]=undisturbed[k]=y;
            }
        }
    }
    static byte[] CarveSitePalaces(Facade tile,byte[] runs){
        if(wakeCamp67.Count==0||tile.scale!=.25f)return runs;
        bool any=false;float x0=tile.origin.x,x1=x0+16,z0=tile.origin.z,z1=z0+16;
        foreach(var b in wakeCamp67){
            float reach=Sqrt(b.hx*b.hx+b.hz*b.hz)+5.6f;
            if(x1>=b.x-reach&&x0<=b.x+reach&&z1>=b.z-reach&&z0<=b.z+reach){any=true;break;}
        }
        if(!any)return runs;
        return BuildingGeometry67.FilterRuns(System.Array.Empty<BuildingGeometry67.Room>(),
            runs,tile.origin.x,tile.origin.y,tile.origin.z,0,WakeCampCut);
    }
    static bool SitePalaceAt(float x,float z,float m=0f)=>WakeCampAt(x,z,m)!=null;
    void BuildSitePalaces(){
        if(wakeCamp67.Count==0)return;
        var names=new System.Text.StringBuilder();
        foreach(var b in wakeCamp67){BuildWakeCampBlock(b);if(names.Length>0)names.Append(",");names.Append(b.name);}
        Physics.SyncTransforms();
        Debug.Log($"S67_WAKE_CAMP blocks={wakeCamp67.Count} names={names}");
    }

    bool CampLanding67(int goal,Vector3 p){
        int cell=Cell(p);
        if(footCost[cell]==0||footCost[cell]>=25||feet[goal][cell]>=INF||
            !SafeSpot(p,out var floor,.39f,false)||Abs(floor.y-p.y)>.19f)return false;
        // A grid cell on the far side of a wall is not a usable AI exit.
        Vector3 path=spot[cell]+Up(.072f)-floor;
        return path.sqrMagnitude<.0064f||!Physics.SphereCast(floor+Up(.87f),.342f,
            path.normalized,out _,path.magnitude,Scenery,QueryTriggerInteraction.Ignore);
    }
    void SeatCampLandings67(){
        if(wakeCamp67.Count==0)return;
        for(int goal=0;goal<layout.points.Length;goal++){
            var pads=layout.points[goal].spawns;
            int moved=0;
            for(int i=0;i<pads.Length;i+=2){
                var at=AtGround(pads[i],pads[i+1]);
                if(!SitePalaceAt(at.x,at.z,.63f)||CampLanding67(goal,at))continue;
                // Only remap obstructed local start positions. Keep the route
                // table, the control polygon and all unaffected points intact.
                int start=Cell(at);
                float best=6.5f*6.5f;
                Vector3 result=at;
                for(int j=-3;j<=3;j++)for(int k=-3;k<=3;k++){
                    var p=spot[start+NX*j+k];
                    float d=Flat(p-at).sqrMagnitude;
                    if(d>=best||!CampLanding67(goal,AtGround(p.x,p.z)))continue;
                    bool clear=true;
                    for(int n=0;n<pads.Length;n+=2)
                        if(n!=i&&Flat(p-XZ(pads[n],pads[n+1])).sqrMagnitude<2.25f){clear=false;break;}
                    if(clear){best=d;result=p;}
                }
                if(result==at)continue;
                pads[i]=result.x;pads[i+1]=result.z;moved++;
            }
            if(exam&&moved>0)Debug.Log($"S67_CAMP_PADS {layout.points[goal].id} reseated={moved}");
        }
    }

    void BuildWakeCampBlock(WakeCampBlock67 b){
        const int stone=0xE5D5B8,sand=0xD7C3A2,cream=0xF5EAD3,copper=0x3F7B74,copperDark=0x2F625D,
            brass=0xCFA14E,gold=0xF0C978,glass=0x7FB3C0,walnut=0x4B3527,mahog=0x5A3A2B,
            navy=0x2D5961,claret=0x84323F,opal=0xFFF0C4,dark=0x22282B,plaster=0xE4D5BA;
        var art=new Batch();var hit=new Batch();
        const float th=WakeCampBlock67.Wall,SH=WakeCampBlock67.Storey,WH=2*SH;
        float gy=b.Deck,hx=b.hx,hz=b.hz;
        var shelter=new MaterialPropertyBlock();
        shelter.SetVector("_CampDeck67",new Vector4(gy,SH,hx-th+.06f,hz-th+.06f));
        float inX=hx-th,inZ=hz-th;
        var root=Node("北岸营区 · "+b.name,V(b.x,0,b.z));
        b.root=root.transform;
        root.transform.rotation=Y(b.yaw);
        int partCount=0;
        void A(float x,float y,float z,float w,float h,float d,int c,float a=1f)=>art.B(x,y,z,w,h,d,c,a);
        void S(float x,float y,float z,float w,float h,float d,int c,float opacity=1f){
            art.B(x,y,z,w,h,d,c,opacity);hit.B(x,y,z,w,h,d,c);
            // Only masonry that is physically here may carry neighbouring
            // cuttable cells. A room or an open stairwell is not a footing.
            lobbyCores67.Add((new Bounds(V(x,y,z),V(w,h,d)),root.transform.position,b.yaw));
        }
        const float partT=WakeCampBlock67.Divider;
        // Colour and fitting details distinguish the wings without giant number plates.
        int wing=b.variant==0?0x176769:b.variant==1?0x234969:0x843C35;
        BoxCollider Fit(CampPartBuilder pb,string name){
            var go=pb.b.Place(name,V(0,0,0),true,root.transform);
            go.layer=Detail;
            go.GetComponent<Renderer>().SetPropertyBlock(shelter);
            var col=go.AddComponent<BoxCollider>();
            col.center=(pb.min+pb.max)*.5f;col.size=pb.max-pb.min;
            return col;
        }
        GameObject Part(CampPartBuilder pb,string kind,float hp,int tint,string name){
            var col=Fit(pb,name);
            scenery[col]=new Prop{go=col.gameObject,box=col,pos=root.transform.TransformPoint(col.center),hp=hp,id=kind,tint=C(tint)};
            partCount++;
            return col.gameObject;
        }
        void WA(bool ax,float fx,float u,float cy,float h,float len,float thick,int c,float a=1f){
            if(ax)A(u,cy,fx,len,h,thick,c,a);else A(fx,cy,u,thick,h,len,c,a);
        }
        // Axis: ax=true wall along local X at z=fx; ax=false wall along local Z at x=fx.
        void WallBox(bool ax,float fx,float u0,float u1,float y0,float y1,int c){
            if(u1-u0<.021f||y1-y0<.021f)return;
            float um=(u0+u1)*.5f,cy=(y0+y1)*.5f,len=u1-u0,h=y1-y0;
            if(ax)S(um,cy,fx,len,h,th,c);
            else S(fx,cy,um,th,h,len,c);
        }
        // Breakable window unit filling a wall gap.
        void WindowPart(bool ax,float fx,float u0,float u1,float y0,float y1){
            float um=(u0+u1)*.5f,w=u1-u0,h=y1-y0;
            var pb=new CampPartBuilder();
            void WP(float u,float cy,float len,float hh,float thick,int c,float a=1f){
                if(ax)pb.P(u,cy,fx,len,hh,thick,c,a);else pb.P(fx,cy,u,thick,hh,len,c,a);
            }
            // The surround stays on the wall. Only the glazing and the
            // fine muntins spanning its opening go with a broken window.
            WA(ax,fx,um,y0-.05f,.14f,w+.3f,th+.16f,gold);
            WA(ax,fx,um,y1+.07f,.16f,w+.34f,th+.2f,brass);
            WA(ax,fx,um,y1+.212f,.14f,w+.18f,th+.14f,stone);
            foreach(float k in new[]{-1f,1f})
                WA(ax,fx,um+k*(w*.5f+.02f),(y0+y1)*.5f,h+.14f,.13f,th+.14f,brass);
            int bars=Max(1,RoundToInt(w/.72f));
            for(int i=1;i<bars;i++)
                WP(u0+w*i/bars,(y0+y1)*.5f,.06f,h+.026f,th+.106f,brass);
            WP(um,y0+h*.62f,w-.082f,.07f,th+.118f,brass);
            WP(um,y0+h*.3f,w-.082f,.055f,th+.118f,brass);
            WA(ax,fx,um,y1+.01f,.07f,w-.25f,th+.24f,opal);
            var frame=Part(pb,"CampWindow",.30f,glass,"营地窗");
            var box=frame.GetComponent<BoxCollider>();
            box.center=ax?V(um,y0+h*.5f,fx):V(fx,y0+h*.5f,um);
            box.size=ax?V(w,h,.065f):V(.065f,h,w);
            scenery[box].pos=box.transform.TransformPoint(box.center);
            var pane=new Batch();
            float sign=Mathf.Sign(fx);
            var u=ax?Vector3.right:Vector3.forward;
            var n=(ax?Vector3.forward:Vector3.right)*sign;
            var o=ax?V(u0,y0,fx):V(fx,y0,u0);
            pane.Face(o,u*w,Up(h),n,w,h,C(glass));
            pane.Place("营房玻璃",default,false,frame.transform,Mat("CampGlass67"));
        }
        void Portal(bool ax,float fx,float um,float w,float top,float floorY){
            foreach(float k in new[]{-1f,1f}){
                float u=um+k*(w*.5f+.07f);
                WA(ax,fx,u,floorY+top*.5f+.12f,top-.24f,.25f,th+.26f,brass);
                WA(ax,fx,u,floorY+.2f,.32f,.38f,th+.28f,gold);
                WA(ax,fx,u,floorY+top+.22f,.34f,.4f,th+.3f,gold);
            }
            WA(ax,fx,um,floorY+top+.16f,.28f,w+.72f,th+.26f,brass);
            WA(ax,fx,um,floorY+top+.4f,.12f,w+.5f,th+.18f,gold);
            WA(ax,fx,um,floorY+top+.01f,.07f,w-.25f,th+.24f,opal);
            WA(ax,fx,um,floorY+top+.52f,.14f,w+1.1f,th+.2f,stone);
        }
        void WallRun(bool ax,float fx,float half,int floor,float floorY){
            var gaps=new List<(float a,float b,float y0,float y1,bool door)>();
            void Opening(float mid,float width,bool gate){
                gaps.Add((mid-width*.5f,mid+width*.5f,floorY+(gate?0:1.01f),
                          floorY+(gate?2.55f:2.63f),gate));
            }
            if(ax){
                if(floor==0)Opening(0,2.58f,true);
                else Opening(0,2.18f,false);
                Opening(-3.38f,1.86f,false);Opening(3.38f,1.86f,false);
            }else{
                foreach(float mid in b.bays){
                    Opening(mid,floor==0?2.38f:2.07f,floor==0);
                    for(int d=-1;d<=1;d+=2)
                        Opening(mid+d*2.92f,1.46f,false);
                }
            }
            gaps.Sort((p,q)=>p.a.CompareTo(q.a));
            float cursor=-half;
            void Pier(float a,float end){
                if(end-a<.01f)return;
                WallBox(ax,fx,a,end,floorY,floorY+SH,stone);
            }
            void Plinth(float a,float end){
                // Split the baseboard at doors too. A single trim strip across
                // the facade used to look like an ankle-high step in mid-air.
                if(end-a<.01f)return;
                WA(ax,fx,(a+end)*.5f,floorY+.151f,.302f,end-a,th+.057f,walnut);
                WA(ax,fx,(a+end)*.5f,floorY+.32f,.051f,end-a,th+.078f,brass);
            }
            foreach(var gap in gaps){
                Pier(cursor,gap.a);Plinth(cursor,gap.a);
                if(!gap.door){
                    WallBox(ax,fx,gap.a,gap.b,floorY,gap.y0,stone);
                    Plinth(gap.a,gap.b);
                }
                WallBox(ax,fx,gap.a,gap.b,gap.y1,floorY+SH,stone);
                if(gap.door)Portal(ax,fx,(gap.a+gap.b)*.5f,gap.b-gap.a,gap.y1-floorY,floorY);
                else WindowPart(ax,fx,gap.a,gap.b,gap.y0,gap.y1);
                cursor=gap.b;
            }
            Pier(cursor,half);Plinth(cursor,half);
            WA(ax,fx,0,floorY+SH-.17f,.22f,half*2,th+.22f,stone);
            WA(ax,fx,0,floorY+SH-.052f,.104f,half*2,th+.32f,brass);
        }

        // Foundation slab and stone apron.
        S(0,gy-.18f,0,2*hx+.95f,.36f,2*hz+.95f,sand);
        A(0,gy-.9f,0,2*hx+1.15f,1.25f,2*hz+1.15f,0xC4B08F);
        A(0,gy-.16f,0,2*hx+1.02f,.12f,2*hz+1.02f,brass);

        for(int f=0;f<2;f++){
            float fy=gy+f*SH;
            for(int s=-1;s<=1;s+=2){
                WallRun(true,s*(hz-th*.5f),hx,f,fy);
                WallRun(false,s*(hx-th*.5f),inZ,f,fy);
            }
        }
        foreach(float sx in new[]{-1f,1f})foreach(float sz in new[]{-1f,1f}){
            for(int k=0;k<12;k++)
                A(sx*(hx-.20f),gy+.30f+k*.55f,sz*(hz-.20f),.54f,.28f,.54f,k%2==0?sand:cream);
        }

        // Two independent flights, reached from opposite ends. The floor,
        // its collision and its finishes all use the same two slab cut-outs.
        const float sx0=WakeCampBlock67.StairX, stairW=WakeCampBlock67.StepWidth;
        const float halfRun=WakeCampBlock67.Flight, rail=sx0-stairW*.5f;
        const float hall=WakeCampBlock67.Aisle;
        float fy1=gy+SH;
        void FloorPlate(float x0,float x1,float z0,float z1,int f){
            if(x1<=x0||z1<=z0)return;
            float floor=gy+f*SH;
            if(f==1)S((x0+x1)*.5f,floor-.14f,(z0+z1)*.5f,x1-x0,.28f,z1-z0,stone);
            int nx=CeilToInt(x1-x0),nz=CeilToInt(z1-z0);
            float dx=(x1-x0)/nx,dz=(z1-z0)/nz;
            for(int i=0;i<nx;i++)for(int j=0;j<nz;j++)
                A(x0+(i+.5f)*dx,floor+.008f,z0+(j+.5f)*dz,dx-.016f,.018f,dz-.016f,
                    (i+j)%2==0?0xEDE0C7:0xDFD2B7);
        }
        FloorPlate(-inX,inX,-inZ,inZ,0);
        FloorPlate(-rail,rail,-inZ,inZ,1);
        for(int s=-1;s<=1;s+=2){
            float mid=b.Mid(s);
            float x0=s<0?-inX:rail,x1=s<0?-rail:inX;
            FloorPlate(x0,x1,-inZ,mid-halfRun,1);
            FloorPlate(x0,x1,mid+halfRun,inZ,1);
            float x=s*sx0,dir=-s,foot=mid-dir*halfRun;
            const int steps=18;
            const float rise=SH/steps,run=2*halfRun/steps;
            for(int k=0;k<steps;k++){
                float y=(k+1)*rise,z=foot+dir*(k+.5f)*run;
                // Solid stringer and riser. No daylight between the treads.
                S(x,gy+y*.5f,z,stairW,y,run,k%2==0?stone:sand);
                A(x,gy+y+.008f,z,stairW-.18f,.018f,run-.012f,wing);
                A(x,gy+y-.011f,z-dir*(run*.5f+.003f),stairW,.052f,.023f,gold);
                if(k%3==0||k==steps-1)
                    A(s*rail,gy+y+.396f,z,.074f,.816f,.074f,brass);
            }
            // A continuous inclined rail meets every post and leaves both
            // landings open. Nothing crosses the top step.
            float rake=-dir*Atan2(SH,2*halfRun)*Rad2Deg;
            art.Box(V(s*rail,gy+SH*.5f+.85f,mid),V(.10f,.084f,Sqrt(SH*SH+4*halfRun*halfRun)),
                C(walnut),Quaternion.Euler(rake,0,0));
            S(s*(rail-.025f),fy1+.483f,mid,.114f,.966f,halfRun*2,wing);
            A(s*(rail-.025f),fy1+.982f,mid,.19f,.086f,halfRun*2+.04f,gold);
            for(int j=-3;j<=3;j++)
                A(s*(rail-.093f),fy1+.52f,mid+j*.824f,.033f,.73f,.056f,brass);
            // At the low end, a guard protects the upstairs walking surface.
            S(x,fy1+.48f,foot-dir*.057f,inX-rail+.09f,.96f,.114f,wing);
            A(x,fy1+.975f,foot-dir*.057f,inX-rail+.12f,.087f,.176f,gold);
            // Side light at both landings, supported by the masonry.
            for(int k=0;k<2;k++){
                float z=mid+(k==0?-dir:dir)*(halfRun+.25f);
                float y=gy+k*SH;
                A(s*(inX-.047f),y+1.86f,z,.14f,.64f,.19f,walnut);
                A(s*(inX-.133f),y+1.86f,z,.08f,.49f,.125f,opal,.17f);
            }
        }
        // A coloured runner indicates the through route. Brass inlays turn
        // through each side door without extending past its threshold.
        for(int f=0;f<2;f++){
            float floor=gy+SH*f,soffit=floor+SH-(f==0?.28f:0);
            A(0,floor+.023f,0,2.24f,.014f,2*inZ,wing);
            for(int s=-1;s<=1;s+=2){
                A(s*1.045f,floor+.032f,0,.039f,.009f,2*inZ,gold);
                A(s*.96f,floor+.032f,0,.016f,.009f,2*inZ,cream);
                A(s*hall,soffit-.093f,0,.25f,.19f,2*inZ,walnut);
                A(s*hall,soffit-.197f,0,.23f,.045f,2*inZ,brass);
            }
            foreach(float z in b.bays){
                for(int d=-1;d<=1;d+=2){
                    A(0,floor+.032f,z+d*.861f,1.91f,.009f,.047f,gold);
                    if(f==0)
                        for(int side=-1;side<=1;side+=2)
                            A(side*(inX+1.12f)*.5f,floor+.021f,z+d*.83f,inX-1.12f,.012f,.068f,wing);
                }
                art.Box(V(0,floor+.034f,z),V(.706f,.012f,.706f),C(gold),Y(45));
                art.Box(V(0,floor+.042f,z),V(.541f,.009f,.541f),C(wing),Y(45));
                A(0,floor+.048f,z,.194f,.006f,.194f,cream);
            }
            for(int k=1;k<b.bays.Count;k++){
                float z=b.Split(k);
                A(0,soffit-.108f,z,2*hall+.3f,.234f,.29f,walnut);
                A(0,soffit-.233f,z,2*hall+.26f,.035f,.253f,brass);
            }
        }

        // The stepped crown is solid. Each tier bears on the one below it,
        // from the lantern through the copper steps to the outer wall piers.
        float top=gy+WH,roofW=hx+.55f,roofD=hz+.55f;
        S(0,top+.12f,0,roofW*2,.24f,roofD*2,copper);
        S(0,top+.27f,0,roofW*2+.1f,.12f,roofD*2+.1f,brass);
        float r1w=roofW-.9f,r1d=roofD-.9f;
        S(0,top+.481f,0,r1w*2,.338f,r1d*2,copperDark);
        S(0,top+.69f,0,r1w*2+.08f,.09f,r1d*2+.08f,brass);
        float r2w=Max(1.1f,r1w-1.1f),r2d=Max(1.6f,r1d-1.1f);
        S(0,top+.88f,0,r2w*2,.32f,r2d*2,copper);
        S(0,top+1.06f,0,r2w*2+.08f,.08f,r2d*2+.08f,gold);
        float lw=Min(1.5f,r2w-.35f),ld=Max(1.4f,r2d-1.8f),ly=top+1.094f;
        S(0,ly+.14f,0,lw*2+.3f,.28f,ld*2+.5f,copperDark);
        S(0,ly+.64f,0,lw*2-.2f,.742f,ld*2-.2f,glass,.3f);
        A(0,ly+.62f,0,lw*2-.2f,1.12f,.16f,brass);A(0,ly+.62f,0,.16f,1.12f,ld*2-.2f,brass);
        S(0,ly+1.08f,0,lw*2+.5f,.16f,ld*2+.5f,gold);
        S(0,ly+1.2f,0,lw*2+.1f,.16f,ld*2+.1f,copper);
        A(0,ly+.56f,0,lw*2-1.1f,.26f,ld*2-1.1f,opal);
        foreach(float sx in new[]{-1f,1f})foreach(float sz in new[]{-1f,1f}){
            A(sx*(roofW-.28f),top+.55f,sz*(roofD-.28f),.22f,.75f,.22f,brass);
            A(sx*(roofW-.28f),top+.98f,sz*(roofD-.28f),.34f,.22f,.34f,gold);
        }

        // All infill, including the jambs, belongs to its destructible panel.
        // Build the solid intervals around a real aperture once. Ends meet at
        // the exact same coordinate in the render mesh and the collider.
        const float jambX=hall+partT*.5f,roomX0=hall+partT;
        // Mark each destination on its fixed lintel. The high
        // contrast symbols can be read from either approach without a HUD.
        void DoorBadge(System.Action<float,float,float,float,float,int> layer,
                float mid,float y,CampSign67 mark){
            float baseDepth=partT+.049f;
            layer(mid,y,.691f,.352f,baseDepth,brass);
            layer(mid,y,.665f,.323f,baseDepth+.014f,wing);
            void Stroke(float u,float v,float w,float h)=>layer(mid+u,y+v,w,h,baseDepth+.033f,cream);
            for(int j=-1;j<=1;j+=2)layer(mid+j*.258f,y,.035f,.035f,baseDepth+.038f,gold);
            switch(mark){
                case CampSign67.Stair:
                    for(int j=0;j<4;j++)Stroke(-.132f+.088f*j,-.084f+.056f*j,.09f,.047f);
                    break;
                case CampSign67.Aid:
                    Stroke(0,0,.231f,.082f);Stroke(0,.078f,.082f,.074f);Stroke(0,-.078f,.082f,.074f);
                    break;
                case CampSign67.Dining:
                    for(int j=0;j<3;j++)Stroke(-.136f+.046f*j,.066f,.027f,.094f);
                    Stroke(-.09f,0,.12f,.047f);Stroke(-.09f,-.062f,.038f,.081f);
                    Stroke(.085f,.044f,.067f,.139f);Stroke(.1f,-.065f,.037f,.079f);
                    break;
                case CampSign67.Radio:
                    for(int j=-2;j<=2;j++)Stroke(.077f*j,0,.043f,.243f-.082f*Abs(j));
                    break;
                case CampSign67.Bunk:
                    Stroke(-.153f,.012f,.039f,.179f);Stroke(.151f,-.03f,.038f,.1f);
                    Stroke(0,-.011f,.265f,.048f);Stroke(-.082f,.04f,.077f,.041f);
                    Stroke(.055f,.042f,.15f,.054f);
                    break;
                case CampSign67.Stores:
                    Stroke(0,.078f,.312f,.044f);Stroke(0,-.03f,.059f,.133f);
                    for(int k=-1;k<=1;k+=2)Stroke(.103f*k,-.03f,.092f,.133f);
                    break;
                default:
                    for(int k=-1;k<=1;k+=2){
                        Stroke(k*.084f,0,.167f,.038f);
                        for(int j=-1;j<=1;j+=2){
                            Stroke(k*.121f,j*.039f,.05f,.041f);Stroke(k*.08f,j*.078f,.05f,.041f);
                        }
                    }
                    break;
            }
        }
        CampSign67 Destination(int floor,int k,int s){
            int stair=b.Landing(s)-(s<0?1-floor:floor);
            if(k==stair)return CampSign67.Stair;
            if(b.variant==1)return CampSign67.Radio;
            if(floor==1)return k==1?CampSign67.Radio:CampSign67.Bunk;
            if(b.variant==0)return k==1?CampSign67.Aid:CampSign67.Stores;
            return k==0&&s>0?CampSign67.Stores:CampSign67.Dining;
        }
        void Panel(bool across,float at,float start,float end,float floor,float ceiling,
                bool left,bool right,bool lintel,string name,CampSign67 sign=CampSign67.Passage){
            float size=end-start,mid=(start+end)*.5f;
            if(size<=.001f)return;
            var pb=new CampPartBuilder();
            void Layer(float u,float y,float length,float height,float depth,int tint){
                if(across)pb.P(u,y,at,length,height,depth,tint);
                else pb.P(at,y,u,depth,height,length,tint);
            }
            float h=ceiling-floor;
            Layer(mid,(floor+ceiling)*.5f,size,h,partT,plaster);
            if(lintel){
                Layer(mid,floor+.052f,size+.012f,.124f,partT+.088f,mahog);
                Layer(mid,floor+.13f,size,.036f,partT+.091f,gold);
                DoorBadge(Layer,mid,floor+.351f,sign);
            }else{
                Layer(mid,floor+.487f,size,.974f,partT+.044f,walnut);
                Layer(mid,floor+.064f,size,.128f,partT+.082f,dark);
                Layer(mid,floor+.985f,size,.071f,partT+.093f,brass);
                Layer(mid,floor+1.046f,size,.056f,partT+.072f,mahog);
                int panels=Max(1,RoundToInt(size/1.07f));
                if(size>.55f)for(int k=0;k<panels;k++){
                    float unit=size/panels;
                    Layer(start+(k+.5f)*unit,floor+.55f,unit-.095f,.68f,partT+.052f,mahog);
                    Layer(start+(k+.5f)*unit,floor+.55f,unit-.16f,.585f,partT+.062f,walnut);
                }
                void Jamb(float u){
                    Layer(u,floor+1.18f,.122f,2.36f,partT+.098f,mahog);
                    Layer(u,floor+1.18f,.035f,2.36f,partT+.105f,brass);
                }
                if(left)Jamb(start+.051f);
                if(right)Jamb(end-.051f);
            }
            Layer(mid,ceiling-.107f,size,.212f,partT+.054f,cream);
            Layer(mid,ceiling-.215f,size,.048f,partT+.064f,brass);
            // Fixed walls, reveals and lintels share a collider. Never put
            // them in scenery, even when an explosion reaches through a door.
            var wall=Fit(pb,name);
            lobbyCores67.Add((new Bounds(wall.center,wall.size),root.transform.position,b.yaw));
        }
        void Partition(bool across,float at,float begin,float end,float center,float radius,float floor,float ceiling,CampSign67 sign=CampSign67.Passage){
            float a=center-radius,d=center+radius,head=floor+2.36f;
            string wall=across?"房间隔墙":"走廊隔墙";
            Panel(across,at,begin,a,floor,ceiling,false,true,false,wall);
            Panel(across,at,d,end,floor,ceiling,true,false,false,wall);
            Panel(across,at,a,d,head,ceiling,false,false,true,"营房门楣",sign);
        }

        // --- Breakable furniture builders (local coords; root carries yaw) ---
        void FurnBunk(float x,float z,float baseY,int accent){
            var pb=new CampPartBuilder();
            foreach(float sx in new[]{-1f,1f})foreach(float sz in new[]{-1f,1f})
                pb.P(x+sx*.44f,baseY+1.0f,z+sz*1.02f,.09f,2.0f,.09f,brass);
            pb.P(x,baseY+.55f,z,.98f,.12f,2.15f,walnut);
            pb.P(x,baseY+1.55f,z,.98f,.12f,2.15f,walnut);
            pb.P(x,baseY+.67f,z,.9f,.16f,2.02f,cream);
            pb.P(x,baseY+1.67f,z,.9f,.16f,2.02f,cream);
            pb.P(x,baseY+.76f,z+.27f,.88f,.08f,1.48f,accent);
            pb.P(x,baseY+1.76f,z+.27f,.88f,.08f,1.48f,accent);
            pb.P(x,baseY+.76f,z-.82f,.62f,.12f,.38f,0xFBF4E2);
            pb.P(x,baseY+1.76f,z-.82f,.62f,.12f,.38f,0xFBF4E2);
            float aisle=x>0?-1f:1f;
            foreach(float off in new[]{-.32f,0f,.32f})
                pb.P(x+aisle*.5f,baseY+1.02f,z-1.0f+off,.05f,2.0f,.05f,brass);
            for(int r=0;r<4;r++)pb.P(x+aisle*.5f,baseY+.42f+r*.38f,z-1.0f,.05f,.05f,.7f,brass);
            pb.P(x,baseY+.24f,z+1.4f,.7f,.48f,.4f,walnut);
            pb.P(x,baseY+.5f,z+1.4f,.74f,.06f,.44f,brass);
            pb.P(x,baseY+.6f,z+1.4f,.16f,.14f,.16f,opal);
            Part(pb,"CampFurniture",5.2f,accent,"营房上下铺");
        }
        void FurnMess(float x,float z,float baseY){
            var pb=new CampPartBuilder();
            pb.P(x,baseY+.76f,z,1.05f,.10f,2.3f,mahog);
            pb.P(x,baseY+.70f,z,1.15f,.07f,2.42f,gold);
            foreach(float sz in new[]{-.8f,.8f})pb.P(x,baseY+.36f,z+sz,.16f,.70f,.16f,walnut);
            foreach(float sx in new[]{-1f,1f}){
                float bx=x+sx*.88f;
                pb.P(bx,baseY+.46f,z,.34f,.09f,2.15f,walnut);
                pb.P(bx,baseY+.55f,z,.36f,.10f,2.2f,navy);
                foreach(float sz in new[]{-.82f,.82f})pb.P(bx,baseY+.23f,z+sz,.07f,.46f,.28f,brass);
            }
            pb.P(x,baseY+.86f,z+.5f,.34f,.08f,.5f,brass);
            pb.P(x,baseY+.9f,z+.5f,.28f,.06f,.4f,cream);
            pb.P(x,baseY+.86f,z-.45f,.4f,.08f,.34f,cream);
            Part(pb,"CampFurniture",4.8f,mahog,"营房餐桌");
        }
        void FurnDesk(float x,float z,float baseY,float side){
            var pb=new CampPartBuilder();
            pb.P(x,baseY+.76f,z,.95f,.10f,1.85f,mahog);
            pb.P(x,baseY+.70f,z,1.05f,.07f,1.95f,gold);
            foreach(float sx in new[]{-1f,1f}){
                pb.P(x+sx*.38f,baseY+.36f,z-.75f,.14f,.72f,.14f,walnut);
                pb.P(x+sx*.38f,baseY+.36f,z+.75f,.14f,.72f,.14f,walnut);
            }
            float ox=x+side*.22f;
            pb.P(ox,baseY+.5f,z-.36f,.46f,.72f,.66f,walnut);
            for(int r=0;r<3;r++){
                pb.P(ox-side*.24f,baseY+.34f+r*.22f,z-.36f,.04f,.05f,.44f,brass);
                pb.P(ox-side*.265f,baseY+.34f+r*.22f,z-.36f,.035f,.16f,.5f,cream);
            }
            float cx=x-side*.88f;
            pb.P(cx,baseY+.45f,z,.52f,.08f,.52f,navy);
            pb.P(cx-side*.24f,baseY+.74f,z,.09f,.56f,.5f,walnut);
            foreach(float sz in new[]{-.22f,.22f})foreach(float sx in new[]{-.2f,.2f})
                pb.P(cx+sx,baseY+.22f,z+sz,.055f,.44f,.055f,brass);
            pb.P(x-side*.08f,baseY+.86f,z,.3f,.07f,.46f,cream);
            pb.P(x-side*.08f,baseY+.9f,z,.24f,.045f,.38f,opal);
            pb.P(x+side*.18f,baseY+.87f,z-.6f,.24f,.09f,.32f,dark);
            Part(pb,"CampFurniture",4.4f,walnut,"营房办公桌");
        }
        void FurnLocker(float x,float z,float baseY,int col){
            var pb=new CampPartBuilder();
            float inward=x>0?-1f:1f;
            pb.P(x,baseY+.98f,z,.56f,1.9f,.78f,col);
            pb.P(x,baseY+1.96f,z,.62f,.1f,.84f,walnut);
            pb.P(x,baseY+.06f,z,.6f,.12f,.82f,brass);
            foreach(float sz in new[]{-.19f,.19f}){
                pb.P(x+inward*.29f,baseY+1.05f,z+sz,.035f,1.5f,.32f,cream);
                pb.P(x+inward*.31f,baseY+1.05f,z+sz,.03f,.16f,.05f,brass);
            }
            for(int r=0;r<5;r++)pb.P(x+inward*.31f,baseY+.45f+r*.1f,z,.025f,.035f,.5f,dark);
            Part(pb,"CampFurniture",4.6f,col,"储物柜");
        }
        void FurnShelf(float x,float z,float baseY,int col){
            var pb=new CampPartBuilder();
            float inward=x>0?-1f:1f;
            pb.P(x-inward*.268f,baseY+1.0f,z,.065f,2.0f,1.9f,col);
            foreach(float sz in new[]{-.9f,.9f})foreach(float sx in new[]{-.26f,.26f})
                pb.P(x+sx,baseY+1.0f,z+sz,.07f,2.06f,.07f,walnut);
            for(int r=0;r<4;r++){
                pb.P(x,baseY+.26f+r*.5f,z,.58f,.06f,1.84f,walnut);
                pb.P(x+inward*.29f,baseY+.302f+r*.5f,z,.047f,.059f,1.79f,brass);
            }
            pb.P(x,baseY+2.04f,z,.66f,.09f,1.98f,mahog);
            pb.P(x,baseY+.462f,z-.55f,.46f,.36f,.5f,0x8B6B42);
            pb.P(x,baseY+.462f,z+.5f,.46f,.36f,.56f,0x4E6B5A);
            pb.P(x,baseY+.962f,z-.4f,.46f,.36f,.66f,0x77806A);
            pb.P(x,baseY+.932f,z+.55f,.42f,.3f,.42f,0xA9603F);
            pb.P(x,baseY+1.44f,z+.15f,.44f,.32f,.72f,0x5D6B7A);
            Part(pb,"CampFurniture",5.6f,col,"营房置物架");
        }
        void FurnCrates(float x,float z,float baseY,int c1,int c2){
            var pb=new CampPartBuilder();
            pb.P(x,baseY+.33f,z,.72f,.66f,.74f,c1);
            pb.P(x,baseY+.69f,z,.76f,.08f,.78f,brass);
            pb.P(x+.06f,baseY+.94f,z-.05f,.62f,.54f,.64f,c2);
            pb.P(x+.06f,baseY+1.24f,z-.05f,.66f,.08f,.68f,gold);
            pb.P(x-.44f,baseY+.26f,z+.34f,.46f,.52f,.5f,c1);
            pb.P(x-.44f,baseY+.55f,z+.34f,.5f,.07f,.54f,brass);
            Part(pb,"CampFurniture",3.6f,c1,"营房木箱");
        }
        void FurnLamp(float x,float z,float ceiling,bool large){
            var pb=new CampPartBuilder();
            float half=large?.54f:.338f;
            pb.P(x,ceiling-.055f,z,half*.85f,.13f,.26f,walnut);
            pb.P(x,ceiling-.156f,z,.064f,.20f,.064f,brass);
            pb.P(x,ceiling-.265f,z,half*2+.08f,.09f,.54f,gold);
            pb.P(x,ceiling-.372f,z,half*2,.153f,.46f,opal,.17f);
            for(int j=-1;j<=1;j++)pb.P(x+half*j,ceiling-.37f,z,.043f,.167f,.49f,brass);
            pb.P(x,ceiling-.462f,z,half*2+.03f,.045f,.51f,walnut);
            Part(pb,"CampLamp",1.8f,opal,"营房罩灯");
        }

        // Two fit-outs for the watch and aid stations. Both are freestanding
        // so breaking a window or a nearby partition cannot suspend a prop.
        void Station(float x,float z,float y,int s,bool aid){
            var pb=new CampPartBuilder();
            void P(float u,float v,float w,float dx,float dy,float dz,int col,float a=1f)=>
                pb.P(x-s*u,y+v,z+w,dx,dy,dz,col,a);
            P(0,.076f,0,.88f,.152f,2.16f,dark);
            P(0,.54f,0,.791f,.87f,2.01f,aid?0xEFE6DA:navy);
            P(0,.977f,0,.963f,.093f,2.23f,brass);
            P(0,1.054f,0,1.01f,.084f,2.29f,aid?cream:mahog);
            for(int j=-1;j<=1;j++){
                P(.409f,.54f,j*.656f,.042f,.698f,.601f,aid?0x8EAEA9:0x315262);
                P(.439f,.784f,j*.656f,.05f,.046f,.24f,gold);
            }
            if(aid){
                P(-.05f,1.38f,.48f,.486f,.61f,.881f,0xEFE7D5);
                P(.203f,1.38f,.48f,.042f,.123f,.431f,claret);
                P(.205f,1.38f,.48f,.045f,.43f,.117f,claret);
                for(int i=0;i<3;i++){
                    float w=-.85f+i*.263f,h=i==0?.3f:.232f;
                    P(-.132f,1.095f+.5f*h,w,.138f,h,.138f,i==2?navy:0xB66832);
                    P(-.132f,1.094f+h,w,.123f,.061f,.123f,cream);
                    P(-.062f,1.199f,w,.012f,.097f,.139f,cream);
                    P(.19f,1.134f,w,.25f,.09f,.209f,i==1?0xB6CFCC:cream);
                }
            }else{
                P(-.092f,1.294f,.318f,.22f,.416f,.254f,walnut);
                P(-.041f,1.635f,.318f,.193f,.71f,1.26f,dark);
                P(.061f,1.638f,.318f,.032f,.59f,1.12f,0x12434D);
                for(int i=-4;i<=4;i++)
                    P(.084f,1.636f,.31f+i*.104f,.018f,.058f+.185f*(1+Cos(i*2.16f)),.054f,0x78C3A1,.17f);
                P(.275f,1.116f,.34f,.243f,.063f,.711f,0x212B30);
                P(-.038f,1.296f,-.716f,.557f,.428f,.559f,0x374D43);
                for(int j=0;j<3;j++)P(.25f,1.265f+j*.088f,-.716f,.048f,.03f,.421f,dark);
                P(-.108f,1.775f,-.924f,.029f,.54f,.029f,dark);
            }
            Part(pb,"CampFurniture",5.5f,aid?cream:navy,aid?"急救台":"通信台");
        }

        // Place each functional group off the surveyed east-west paths.
        // The inboard side of each room stays clear for a parallel flank.
        void FitBay(int f,int s,int k,float za,float zb){
            float y=gy+f*SH;
            // A terminal bay has a full-width useable end wall. Inner bays
            // alternate occupied alcoves with the two stair landings.
            for(int d=-1;d<=1;d+=2){
                int boundary=d<0?k:k+1;
                if(boundary==b.Landing(s))continue;
                float end=d<0?za:zb;
                float z=end-d*1.77f;
                int colour=s<0?wing:0x677653;
                if(f==1){
                    if(b.variant==1){
                        if(s==d)Station(s*4.23f,z,y,s,false);
                        else FurnDesk(s*4.32f,z,y,s);
                    }else if(k==0||k==b.bays.Count-1){
                        if(s==d||k==0&&d<0)FurnBunk(s*4.32f,z,y,colour);
                        else FurnLocker(s*4.52f,z,y,colour);
                    }else FurnDesk(s*4.32f,z,y,s);
                }else if(b.variant==0){
                    if(k==1)Station(s*4.14f,z,y,s,true);
                    else if(d==s)FurnCrates(s*4.04f,z,y,0x93683E,0x4A7264);
                    else FurnShelf(s*4.53f,z,y,0x536A63);
                }else if(b.variant==1){
                    if(s==d)Station(s*4.23f,z,y,s,false);
                    else FurnDesk(s*4.33f,z,y,s);
                }else{
                    if(k==0&&s>0)FurnShelf(s*4.57f,z,y,0x5B4B32);
                    else FurnMess(s*3.91f,z,y);
                }
                // Short ceiling fixtures leave standing clearance, even when
                // taller characters walk under them on the upper floor.
                FurnLamp(s*3.76f,z,y+SH-(f==0?.277f:0),false);
            }
        }

        for(int f=0;f<2;f++){
            float fy=gy+f*SH,ceiling=fy+SH-(f==0?.28f:0);
            for(int k=0;k<b.bays.Count;k++){
                float za=k==0?-inZ:b.Split(k);
                float zb=k==b.bays.Count-1?inZ:b.Split(k+1);
                float z=b.bays[k];
                FurnLamp(0,z,ceiling,true);
                for(int s=-1;s<=1;s+=2){
                    // Larger public thresholds and offset upper entries keep
                    // the ground floor porous and the upstairs rooms sheltered.
                    bool open=f==0&&(k==1||b.variant==1);
                    float roomDoor=z+(f==0?0:s*.466f);
                    Partition(false,s*jambX,za,zb,roomDoor,open?1.69f:1.018f,fy,ceiling,Destination(f,k,s));
                    if(k>0&&k!=b.Landing(s)){
                        // Single wall on the window side. The only break is
                        // a framed 1.52 m door beside the inner aisle.
                        float lo=s<0?-inX:roomX0,hi=s<0?-roomX0:inX;
                        Partition(true,za,lo,hi,s*2.427f,.76f,fy,ceiling);
                    }
                    FitBay(f,s,k,za,zb);
                }
            }
        }
        for(int s=-1;s<=1;s+=2){
            foreach(float z in b.bays)for(int d=-1;d<=1;d+=2){
                float x=s*(hx+.096f),u=z+d*1.66f;
                A(x,gy+2.183f,u,.24f,.622f,.216f,mahog);
                A(x+s*.132f,gy+2.19f,u,.164f,.453f,.194f,opal,.16f);
                A(x+s*.02f,gy+2.522f,u,.41f,.092f,.38f,brass);
            }
        }

        if(exam)Debug.Log($"S67_WING {b.name} z={string.Join(",",b.bays)} doors={b.bays.Count*2+2} stairs=2 parts={partCount}");
        RenderMesh(root,art.Bake()).SetPropertyBlock(shelter);
        MeshSolid(root,hit.Bake());
    }
}
