using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    sealed class BridgeRail {
        public Shell owner;
        public BoxCollider collider;
        public Vector3 local,p,size;
        public int bay;
    }
    readonly Dictionary<Collider,BridgeRail> bridgeRails=new Dictionary<Collider,BridgeRail>();
    static readonly Batch railArt=new Batch();
    int railsCrushed;

    // Independent contact bays, one combined draw mesh per deck segment.
    // Breaking a rail never touches the deck mesh, health or repair pattern.
    void MakeBridgeRails(Shell h){
        bool city=arena==1;
        float length=city?h.depth:h.width,width=city?h.width:h.depth;
        int count=Clamp(RoundToInt(length/2.12f),3,7);
        float step=length/count;
        h.rails=new List<BridgeRail>(2*count);
        for(int side=-1;side<=1;side+=2)for(int i=0;i<count;i++){
            float along=(i+.5f)*step-length*.5f;
            var p=city?V(side*3.26f,0,along):V(along,0,side*(width*.5f-.245f));
            var size=V(step-.018f,1.177f,city?.229f:.388f);
            if(city)size=V(size.z,size.y,size.x);
            var box=Solid(h.go,p+Up(.72f),size);
            var rail=new BridgeRail{owner=h,collider=box,local=p,p=h.origin+p+Up(.72f),size=size,bay=i};
            bridgeRails.Add(box,rail);h.rails.Add(rail);
        }
        DrawBridgeRails(h);
    }

    void DrawBridgeRails(Shell h){
        bool city=arena==1;
        railArt.Reset();
        foreach(var rail in h.rails){
            if(!rail.collider||!rail.collider.enabled)continue;
            float span=city?rail.size.z:rail.size.x;
            void Rail(float x,float y,float w,float ht,float d,int col,float a=1){
                Vector3 p=city?V(0,y,x):V(x,y,0),s=city?V(d,ht,w):V(w,ht,d);
                railArt.Box(rail.local+p,s,C(col,a));
            }
            Rail(0,.243f,span,.223f,city?.24f:.388f,city?0x687F86:0x725F51);
            Rail(0,1.23f,span,.112f,.158f,city?ivory:h.depth>8?ivory:amber);
            if(city){
                Rail(0,.725f,span-.073f,.918f,.058f,0x4B8D9F,.54f);
                Rail(0,.358f,span,.091f,.125f,metal);
            }else Rail(0,.791f,span,.101f,.16f,dark);
            for(int j=-1;j<=1;j+=2){
                float u=j*span*.348f;
                Rail(u,.712f,.139f,1.1f,.185f,metal);
                Rail(u,.227f,.291f,.181f,.281f,j==1?amber:dark);
            }
            if((rail.bay&1)==0)Rail(span*.21f,1.28f,.162f,.078f,.191f,0xFFECA8,.156f);
        }
        if(h.railMesh)railArt.Bake(h.railMesh);
        else{
            h.railMesh=railArt.Bake();
            h.railView=RenderMesh(Node("分段栏杆",default,h.go.transform,RoadLayer),h.railMesh);
        }
    }

    void DropRail(BridgeRail rail,Vector3 at,bool ram,bool redraw=true){
        if(!rail.collider||!bridgeRails.Remove(rail.collider))return;
        if(ram)railsCrushed++;
        rail.collider.enabled=false;
        if(redraw)DrawBridgeRails(rail.owner);
        if((Focus-rail.p).sqrMagnitude<155*155){
            At("snap",rail.p,.47f);Burst(rail.p,C(0x928C75),12,3.37f,.042f,.133f);
            var push=Flat(rail.p-at).normalized;
            for(int i=0;i<3;i++)
                Chip(rail.p+V((i-1)*rail.size.x*.29f,.22f,(i-1)*rail.size.z*.29f),
                    C(i==1?0xAAA095:metal),push*2.5f+Random.insideUnitSphere*1.3f+Up(1.3f),.112f+i*.029f);
        }
        FlagNavigation(rail.p,Max(rail.size.x,rail.size.z)*.6f);
        Destroy(rail.collider);
    }

    void DropSpanRails(Shell h){
        if(h.rails==null)return;
        foreach(var rail in h.rails)DropRail(rail,h.origin,false,false);
        h.rails.Clear();
        if(h.railView)h.railView.enabled=false;
    }
    void RailImpact(Vector3 point,float r,float force,ref HitStats hit){
        if(force<1.19f||r<.26f)return;
        float reach=r*Clamp01(1-1.06f/(force+.001f));
        if(reach<.061f)return;
        foreach(var h in bridges){
            if(h.ruin||h.rails==null||h.bounds.SqrDistance(point)>(reach+1.3f)*(reach+1.3f))continue;
            bool changed=false;
            foreach(var rail in h.rails){
                if(!rail.collider||!rail.collider.enabled||!rail.collider.gameObject.activeInHierarchy)continue;
                if(new Bounds(rail.p,rail.size).SqrDistance(point)>reach*reach||AcrossDeck(point,rail.p))continue;
                DropRail(rail,point,false,false);hit.props++;changed=true;
            }
            if(changed)DrawBridgeRails(h);
        }
    }
    void FreeBridgeRails(){
        foreach(var h in bridges)if(h.railMesh)Destroy(h.railMesh);
        bridgeRails.Clear();
    }
}
