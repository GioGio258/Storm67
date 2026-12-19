using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;
using static BuildingGeometry67;

public partial class Frontline
{
    int groundedRuins;
    // Settle a few actual impact positions into cover. Reject sloping or
    // obstructed ground, submerged impacts, roof edges, doors and roads.
    // The stack is one destructible assembly so losing its bottom cannot
    // leave a floating layer. No persisted geometry is attached to a body.
    void SettleSpan67(SpanLoss67 span,Vector3 at,Color colour){
        if(groundedRuins>=72||span.removed<950||span.piles>=Mathf.Clamp(span.removed/1450,1,9))return;
        if(Wet(at)||BridgeFoot(at.x,at.z)||UpperLane(at))return;
        if(!TraceGround(at,out var floor,.32f,3.8f)||floor.normal.y<.944f)return;
        var p=floor.point;
        if(Abs(p.y-Soil(p.x,p.z))>.29f||arena==0&&p.y<WaterY+.23f)return;
        foreach(var route in roomRoutes){
            if(!route.Overlaps(p.x,p.z,2))continue;
            var offset=p-V(route.x,0,route.z);
            if(Abs(Vector3.Dot(offset,route.Side))<2.28f||
               route.CrossDoors&&Abs(Vector3.Dot(offset,route.Along))<2.03f)return;
        }
        foreach(var site in layout.points){
            if(Distance(XZ(site.x,site.z),p)<3.35f)return;
            for(int j=0;j<site.spawns.Length;j+=2)
                if(Distance(XZ(site.spawns[j],site.spawns[j+1]),p)<1.89f)return;
            for(int j=0;j<site.entries.Length;j+=2)
                if(Distance(XZ(site.entries[j],site.entries[j+1]),p)<1.92f)return;
        }
        foreach(var b in barriers)if(b.rubble&&!b.ruin&&Distance(p,b.origin)<2.1f)return;
        // Derive the fracture pattern from the impact. Don't advance the
        // random state used by weapons or bot decisions to dress rubble.
        int cut=Abs(RoundToInt(at.x*23+at.z*19)+span.piles*17);
        bool longX=(span.extent.size.x>span.extent.size.z)^(cut%5==0);
        float length=1.49f+.083f*(cut%5),depth=1.05f+.063f*(cut%4);
        float w=longX?length:depth,d=longX?depth:length;
        float bottom=p.y;
        for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++){
            float x=p.x+dx*w*.53f,z=p.z+dz*d*.53f;
            if(RoadAt(x,z))return;
            float y=Soil(x,z);
            if(Abs(y-p.y)>.32f||!TraceGround(V(x,p.y,z),out var q,.41f,.44f)||
               Abs(q.point.y-p.y)>.29f||q.normal.y<.91f)return;
            // A thin loading pad can sit above the terrain and be lost
            // in the next blast. Embed the bed through that pad down to
            // grade across the footprint, keeping the top at the impact.
            bottom=Min(bottom,Min(y,q.point.y));
        }
        if(Physics.CheckBox(p+Up(.87f),V(w*.55f,.59f,d*.55f),Quaternion.identity,
            Scenery|AllMen|AllRigs,QueryTriggerInteraction.Ignore))return;
        var pile=new Shell(p,w,d,1,6,0,"坍塌残骸",barriers.Count){
            gameFrame=true,rubble=true,resistance=.36f};
        var shade=Color.Lerp(C(0x7D776D),colour,.31f);shade.a=1;
        float mirror=(cut&1)==0?1:-1;
        void Shard(float u,float v,float from,float to,float size,float across,int tint,bool steel=false){
            // Coordinates follow the long axis of the fallen panel. Pieces
            // overlap at the bed joints and stay inside the tested footprint.
            float x=u*length*mirror,z=v*depth;
            var offset=longX?V(x,(from+to)/2,z):V(z,(from+to)/2,x);
            var box=V(size*length,to-from+.012f,across*depth);
            if(!longX)box=V(box.z,box.y,box.x);
            pile.Block(offset,box,Color.Lerp(shade,C(tint),steel?.89f:.44f),
                steel?Matter.Steel:Matter.Masonry,!steel);
            var part=pile.pieces[pile.pieces.Count-1];part.role=Role.GroundPanel;part.assembly=1;
        }
        float bed=.298f+.029f*(cut%3),shelf=bed+.191f+.032f*(cut%4);
        float cap=shelf+.21f+.069f*(cut%3);
        Shard(0,0,bottom-p.y-.06f,bed,.94f,.87f,0x534B45);
        Shard(-.12f,.14f,bed,shelf,.69f,.61f,0xB19C84);
        Shard(.333f,.041f,bed,shelf-.07f,.194f,.492f,0x685E56);
        Shard(-.237f,-.299f,bed,shelf-.122f,.347f,.245f,0x938477);
        Shard(.195f,-.324f,bed,bed+.128f,.429f,.191f,0x4E5150);
        Shard(-.049f,.072f,shelf,cap,.516f,.49f,0x786F63);
        Shard(-.37f,.203f,shelf,shelf+.112f,.113f,.302f,0x515554);
        Shard(.107f,.118f,cap,cap+.107f,.251f,.352f,0xC9BBA7);
        Shard(-.168f,.008f,cap,cap+.068f,.149f,.163f,0x63574D);
        for(int j=0;j<2;j++)
            Shard(-.235f,.177f+j*.079f,cap-.038f,cap+.013f,.424f-j*.068f,.039f,0x574737,true);
        pile.Bake();
        barriers.Add(pile);groundedRuins++;span.piles++;
        ChangedGround(pile);
    }
}
