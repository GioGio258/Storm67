using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // A garden is still one draw call. A bit per tuft segment records cuts for the entire round.
    struct LeafBox {
        public Bounds shape;
        public Color tint;
        public ulong loss;
    }
    sealed class Plant {
        public int kind;
        public float scale,lift;
        public Vector3 root;
        public Quaternion turn,inv;
        public bool sunk;
        public ulong gone;
        public LeafBox[] parts;
        public ulong complete=>(1UL<<parts.Length)-1;
    }
    readonly LeafBox[][] leafKinds=new LeafBox[8][];
    readonly Queue<GardenPatch> gardenQueue=new Queue<GardenPatch>();
    int leafLoss,plantsCleared,grassLoss,plantsHit,patchChanges,leafBudget,lastLeafFrame;
    LeafBox[] GardenModel(int k){
        if(leafKinds[k]!=null)return leafKinds[k];
        var parts=models[plantKinds[k]].joints[0].blocks;
        var boxes=new List<LeafBox>();
        void Append(Vector3 pos,Vector3 size,Color col,int together){
            ulong mask=((1UL<<together)-1)<<boxes.Count;
            boxes.Add(new LeafBox{shape=new Bounds(pos,size),tint=col,loss=mask});
        }
        if(k==5){
            // A hedge is nine small uprights and nine individual crowns. Breaking a
            // lower section removes its upper leaves but doesn't fell the entire row.
            var hedge=parts[0];float w=hedge.Size.x/9,h=hedge.Size.y/3;
            for(int j=0;j<9;j++){
                for(int row=0;row<3;row++)
                    Append(hedge.Pos+V((j-4)*w,(row-1)*h,0),V(w,h,hedge.Size.z),hedge.Paint(0),4-row);
                Append(parts[j+1].Pos,parts[j+1].Size,parts[j+1].Paint(0),1);
            }
        }else{
            for(int n=0;n<parts.Length;n++){
                var b=parts[n];
                // A frond grows outwards in groups of five. A flower follows its stalk.
                int span=k==4?5-n%5:n%3==0?2:1;
                Append(b.Pos,b.Size,b.Paint(0),Min(span,parts.Length-n));
            }
        }
        return leafKinds[k]=boxes.ToArray();
    }
    Plant SeedPlant(float[] f){
        int kind=(int)f[0];
        return new Plant{kind=kind,scale=f[4],lift=f[5]-.115f,root=XZ(f[1],f[2]),
            turn=Y(f[3]),inv=Y(-f[3]),parts=GardenModel(kind)};
    }
    void DrawPlant(Plant p){
        if(p.gone==p.complete)return;
        p.root.y=Height(p.root)+p.lift;
        int index=Corner(RoundToInt(p.root.x),RoundToInt(p.root.z));
        p.sunk=baseHeight!=null&&arena==0&&p.root.y<WaterY-.39f&&elevations[index]<baseHeight[index];
        if(p.sunk)return;
        for(int i=0;i<p.parts.Length;i++){
            if((p.gone&(1UL<<i))!=0)continue;
            var b=p.parts[i];
            greenBatch.Box(p.root+p.turn*b.shape.center*p.scale,b.shape.size*p.scale,b.tint,p.turn);
        }
    }
    void CommitGardens(bool all=false){
        int budget=detail==0?2:4;
        while(gardenQueue.Count>0&&(all||budget-->0)){
            var patch=gardenQueue.Dequeue();patch.pending=false;
            PaintGarden(patch);patchChanges++;
        }
    }
    void LeafBits(Vector3 p,Color color,Vector3 away,bool heavy){
        if(lastLeafFrame!=Time.frameCount){lastLeafFrame=Time.frameCount;leafBudget=detail==0?45:112;}
        if(leafBudget<=0||(p-Focus).sqrMagnitude>105*105)return;
        int count=Min(leafBudget,heavy?4:3);leafBudget-=count;
        for(int i=0;i<count;i++){
            var scatter=Random.insideUnitSphere;
            var v=away*(heavy?3.8f:1.65f)+scatter*(heavy?4.26f:2.5f)+Up(heavy?3.82f:1.67f);
            Speck(p+scatter*.1f,v,Shade(color,Random.Range(.84f,1.28f)),Random.Range(.043f,.138f),Random.Range(.56f,1.485f),true);
        }
    }
    static bool TouchesLeaf(Bounds box,Ray ray,float span,float r){
        if(span<.001f)return box.SqrDistance(ray.origin)<=r*r;
        box.Expand(r*2);
        return box.Contains(ray.origin)||box.IntersectRay(ray,out float a)&&a<=span;
    }
    int ShakePlants(Vector3 from,Vector3 to,float r,bool heavy=false){
        var difference=to-from;
        float length=difference.magnitude;
        var forward=length<.001f?Vector3.up:difference/length;
        var ray=new Ray(from,forward);
        float wide=3.18f+r;
        int x0=FloorToInt((Min(from.x,to.x)-wide)/17),x1=FloorToInt((Max(from.x,to.x)+wide)/17);
        int z0=FloorToInt((Min(from.z,to.z)-wide)/17),z1=FloorToInt((Max(from.z,to.z)+wide)/17);
        int affectedPlants=0;
        var saved=Random.state;
        for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++){
            if(!gardens.TryGetValue(new Vector2Int(x,z),out var g))continue;
            if(length>12&&!TouchesLeaf(new Bounds(XZ(g.x+8.5f,g.z+8.5f),V(17,100,17)),ray,length,wide))continue;
            foreach(var p in g.plants){
                if(p.sunk||p.gone==p.complete)continue;
                var near=from+forward*Clamp(Vector3.Dot(p.root-from,forward),0,length);
                if((near-p.root).sqrMagnitude>wide*wide||AcrossDeck(near,p.root))continue;
                var local=new Ray(p.inv*(from-p.root)/p.scale,p.inv*forward);
                ulong broken=0;
                for(int j=0;j<p.parts.Length;j++){
                    if(((p.gone|broken)&(1UL<<j))!=0)continue;
                    var b=p.parts[j];
                    if(TouchesLeaf(b.shape,local,length/p.scale,r/p.scale))broken|=b.loss;
                }
                broken&=~p.gone;
                if(broken==0)continue;
                p.gone|=broken;affectedPlants++;plantsHit++;
                int bits=0;
                for(int i=0;i<p.parts.Length;i++)if((broken&(1UL<<i))!=0){
                    leafLoss++;
                    if(bits++>11)continue;
                    var b=p.parts[i];
                    var at=p.root+p.turn*b.shape.center*p.scale;
                    LeafBits(at,b.tint,length<.001f?(at-from).normalized:forward,heavy);
                }
                if(p.gone==p.complete)plantsCleared++;
                if(!g.pending){g.pending=true;gardenQueue.Enqueue(g);}
            }
        }
        // Cosmetic debris must never change the random sequence used by the match.
        Random.state=saved;
        return affectedPlants;
    }
    void GardenImpact(Vector3 at,float radius,ref HitStats hit){
        int count=ShakePlants(at,at,radius,radius>1);
        hit.props+=count;
        if(count>0&&hit.cells==0){hit.material=Matter.Leaves;hit.integrity=0;}
        if(arena==0&&Abs(Soil(at.x,at.z)-at.y)<radius+.36f)CutGrass(at,Max(.31f,radius));
    }
    void GardenTravel(Vector3 center,Vector3 side,float width,float depth){
        if(Abs(center.y-Soil(center.x,center.z))>1.77f)return;
        float r=Clamp(depth*.72f,.49f,1.16f);
        var reach=side*Max(0,width-r*.65f);
        ShakePlants(center+Up(.41f)-reach,center+Up(.41f)+reach,r,true);
        if(arena==0){
            var tread=side*(width*.68f);
            CutGrass(center-tread,r*.92f);
            CutGrass(center+tread,r*.92f);
        }
    }
    // Half metre patches survive eviction from the moving near-field grass cache.
    BitArray mown;
    const int TurfStride=1472;
    static int GrassCell(float x,float z){
        int u=FloorToInt(2*x)+736,v=FloorToInt(2*z)+640;
        return u<0||u>=TurfStride||v<0||v>=1280?-1:u+TurfStride*v;
    }
    bool GrassCut(float x,float z){
        if(mown==null)return false;
        int index=GrassCell(x,z);return index>=0&&mown[index];
    }
    void CutGrass(Vector3 p,float r){
        if(arena!=0||r<.08f)return;
        bool changed=false;
        int x0=FloorToInt((p.x-r)*2),x1=FloorToInt((p.x+r)*2);
        int z0=FloorToInt((p.z-r)*2),z1=FloorToInt((p.z+r)*2);
        for(int x=x0;x<=x1;x++)for(int z=z0;z<=z1;z++){
            var q=XZ(x*.5f+.25f,z*.5f+.25f);
            if(Flat(q-p).sqrMagnitude>(r+.13f)*(r+.13f)||RoadAt(q.x,q.z)||BridgeFoot(q.x,q.z))continue;
            int id=GrassCell(q.x,q.z);if(id<0)continue;
            if(mown==null)mown=new BitArray(TurfStride*1280);
            if(mown[id])continue;
            mown[id]=true;changed=true;grassLoss++;
        }
        if(!changed)return;
        foreach(var t in shoreDetail){
            if(t==null||!t.built||Abs(p.x-t.x-6)>r+6.63f||Abs(p.z-t.z-6)>r+6.63f)continue;
            t.dirty=true;
        }
    }
}
