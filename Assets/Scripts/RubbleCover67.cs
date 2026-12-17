using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;
using static BuildingGeometry67;

public partial class Frontline
{
    int groundedRuins;
    void LeaveStationRubble(Shell old,int levels){
        // Only grounded, connected piles persist. Falling pieces are short
        // lived and never get converted into static cover at their last pose.
        var rubble=new Shell(old.origin,old.width,old.depth,1,6,0,"观测站废墟",old.index){
            gameFrame=true,rubble=true,resistance=.4f};
        var rng=new System.Random(6767+old.index*97+arena*13);
        int[] tones={0x8E938A,0x7E8984,0xAFAD9D,0x8D7C65,0x687876};
        float height=Clamp(.84f+levels*.17f,1.0f,1.41f);
        int good=0;
        for(int i=0;i<11&&good<6;i++){
            var offset=i==0?Vector3.zero:Y(17+i*137.5f)*XZ(old.width*.302f,old.depth*.028f);
            float w=Lerp(1.42f,2.24f,(float)rng.NextDouble()),d=Lerp(.851f,1.59f,(float)rng.NextDouble());
            if(i==0){w*=1.63f;d*=1.48f;}
            var at=old.origin+offset;
            float low=Soil(at.x,at.z),high=low;
            for(int sx=-1;sx<=1;sx+=2)for(int sz=-1;sz<=1;sz+=2){
                float ground=Soil(at.x+sx*w*.5f,at.z+sz*d*.5f);
                low=Min(low,ground);high=Max(high,ground);
            }
            if(high-low>.62f||arena==0&&low<WaterY+.21f)continue;
            float bottom=low-.10f-old.origin.y,thick=height*(i==0?.83f:.72f)-i*.012f;
            var p=V(offset.x,bottom+thick*.5f,offset.z);
            if(Physics.CheckBox(old.origin+p+Up(.41f),V(w*.57f,thick*.5f+.5f,d*.58f),
                    Quaternion.identity,AllMen|AllRigs,QueryTriggerInteraction.Ignore))continue;
            bool overlap=false;
            foreach(var b in rubble.pieces)if(b.role==Role.Core&&Abs(b.p.x-p.x)<(b.s.x+w)*.57f&&
                    Abs(b.p.z-p.z)<(b.s.z+d)*.57f){overlap=true;break;}
            if(overlap)continue;
            // The lower stone contacts the lowest surveyed corner. Offsets of
            // plates decrease their footprints at every level: no free overhang.
            rubble.Block(p,V(w,thick,d),C(tones[i%tones.Length]),Matter.Stone,true);
            rubble.pieces[rubble.pieces.Count-1].role=Role.Core;
            for(int layer=0;layer<2;layer++){
                float lift=.16f+(layer==0?.11f:.02f),f=.87f-layer*.24f;
                var stone=V(offset.x+.06f*(i%3-1),bottom+thick+lift*.5f-.012f,offset.z+.042f*layer);
                rubble.Block(stone,V(w*f,lift+.012f,d*f),C(tones[(i+layer+2)%tones.Length]),Matter.Masonry,true);
                var piece=rubble.pieces[rubble.pieces.Count-1];
                piece.role=Role.UpperPanel;piece.assembly=good+1;
                thick+=lift-.01f;
            }
            for(int j=0;j<5;j++){
                float ox=Lerp(-.17f,.17f,(float)rng.NextDouble())*w,oz=Lerp(-.16f,.16f,(float)rng.NextDouble())*d;
                rubble.Block(V(offset.x+ox,bottom+thick+.038f,offset.z+oz),V(.21f,.101f,.137f),
                    C(tones[(j+i)%tones.Length]),Matter.Stone);
                var piece=rubble.pieces[rubble.pieces.Count-1];
                piece.role=Role.Fixture;piece.assembly=good+1;
            }
            good++;
        }
        if(good==0){rubble.Release();return;}
        rubble.Bake();barriers.Add(rubble);groundedRuins++;ChangedGround(rubble);
    }
}
