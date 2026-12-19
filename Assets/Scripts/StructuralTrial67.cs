using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // A compact audit of the actual loaded cells, including mode-specific
    // openings, removed door plugs and the terrain after the rim was joined.
    // Invoked only by the architecture test, never during ordinary play.
    IEnumerator SurveyTopology67(){
        string path=System.IO.Path.Combine(CapturePath,SectorKey+(Assault?"Breach":"Conquest")+".bearing");
        int tiles=0;
        using(var output=new System.IO.BinaryWriter(System.IO.File.Create(path))){
            output.Write(0x37425453);
            output.Write(TerrainSize);
            foreach(short height in elevations)output.Write(height);
            foreach(var t in facades){
                if(t.runs==null||t.runs.Length==0||t.type>1||!t.renderer.gameObject.activeSelf)continue;
                output.Write(t.type);
                output.Write(RoundToInt((t.origin.x+320)/t.scale));
                output.Write(RoundToInt((t.origin.y+(t.type==0?8:-24))/t.scale));
                output.Write(RoundToInt((t.origin.z+256)/t.scale));
                output.Write(t.runs.Length);
                output.Write(t.runs);
                tiles++;
            }
            output.Write(-1);
            output.Write(supportFaces67.Count);
            foreach(var contact in supportFaces67){
                output.Write(contact.Key);
                output.Write(contact.Value);
            }
        }
        Check(tiles>50,"captured real playable layers "+tiles);
        Debug.Log("S67_BEARING_AUDIT "+path);
        yield break;
    }
    // Reuse the production structures in both the film and the regression
    // checks. No test-only meshes or pre-scripted changes to their supports.
    Vector3 BreakTarget67=>arena==0?V(-150,0,-71.5f):V(124.36f,2.25f,46.28f);
    Vector3 BreakView67=>BreakTarget67+(arena==0?V(-6,10.7f,-24):V(39,16,-33));
    Vector3 BreakLook67=>BreakTarget67+Up(arena==0?2.8f:14);
    int BreakSteps67=>arena==0?12:6;
    void StrikeFoundation67(int step,bool cinematic){
        var center=BreakTarget67;
        void Charge(Vector3 p,float r){
            if(cinematic)Wave(player,p,r/.842f,135,16,true,amber);
            else Displace(p,r,16,true);
        }
        if(arena==0){
            // West port shed. Blast tops at 3.37 m, below the 3.5 m roof.
            var along=Y(-67.5f);
            for(int j=-2;j<=2;j++)
                Charge(center+along*V(2.18f*j,1.36f,step*2.39f-12.35f),2.01f);
        }else{
            // The two plaza sign piers extend into the high-resolution
            // silhouette. No charge is allowed to hit the high cells.
            var axis=Y(-13.1f);
            for(int j=-1;j<=1;j++)
                Charge(center+axis*V(2.32f*j,3.36f,(step-2.5f)*2.56f),2.29f);
        }
    }
    IEnumerator StructuralTrial67(bool enter){
        if(enter)QuietTest();
        var at=BreakTarget67;
        PutPlayer(Landing(at+XZ(19,15),side,1,4,false),BreakLook67);
        player.invulnerable=Time.time+12;
        Observe(BreakView67,BreakLook67,arena==0?54:58);
        Physics.SyncTransforms();
        string prefix=SectorKey+"Bearing";
        int roof(){
            int n=0;
            for(int i=-4;i<=4;i++)for(int j=-4;j<=4;j++){
                var p=at+V(i*.58f,arena==0?6.9f:42,j*.58f);
                if(Physics.Raycast(p,Vector3.down,out var hit,arena==0?3.45f:32,Scenery,QueryTriggerInteraction.Ignore))n++;
            }
            return n;
        }
        int before=roof(),active=failedSpans,blocksBefore=failedBlocks,landed=debrisLandings,cracked=secondCracks;
        Check(before>=5,"can stand on surveyed roof or raised plaza structure "+before);
        yield return Snap(prefix+"Before",false,1280,720);
        StrikeFoundation67(0,false);
        CommitSectors(true);Physics.SyncTransforms();
        int partial=roof();
        Check(partial>0,"surviving piers still carry the upper section "+partial);
        for(int step=1;step<BreakSteps67;step++)StrikeFoundation67(step,false);
        // Let the normal frame budget run. There must be no unbounded stall
        // and the result must not depend on explicitly flushing the solver.
        float begin=Time.realtimeSinceStartup;
        int ticks=0;
        while((loadPath!=null&&loadPath.Busy||dirtyTiles.Count!=0||failures67.Count!=0)
            &&Time.realtimeSinceStartup-begin<6&&ticks<800){
            ticks++;yield return null;
        }
        Physics.SyncTransforms();
        int after=roof(),moving=falling.Count;
        Debug.Log($"S67_BEARING {SectorKey} before={before} partial={partial} after={after} spans={failedSpans-active} blocks={failedBlocks-blocksBefore} falling={moving} frames={ticks} elapsed={Time.realtimeSinceStartup-begin:F3}");
        Check(loadPath!=null&&!loadPath.Busy&&dirtyTiles.Count==0,"component graph and all mesh queues drained");
        Check(failedSpans>active&&failedBlocks-blocksBefore>500,"large native component released");
        Check(after==0,"orphaned roof collider cleared "+after);
        Check(moving>0||debrisLandings>landed,"released debris enters physical simulation");
        yield return new WaitForSeconds(.315f);
        yield return Snap(prefix+"Drop",false,1280,720);
        yield return new WaitForSeconds(4.85f);
        yield return Snap(prefix+"After",false,1280,720);
        Debug.Log($"S67_SETTLED {SectorKey} contacts={debrisLandings-landed} secondary={secondCracks-cracked} active={falling.Count} piles={groundedRuins}");
        Check(debrisLandings>landed&&secondCracks>cracked,"physical contacts and secondary fractures");
        Check(falling.Count==0,"debris finishes and returns its rigid body budget");
        var pile=barriers.Find(h=>h.rubble&&!h.ruin&&h.label=="坍塌残骸");
        Check(pile!=null,"at least one clear impact settles as cover");
        if(pile!=null){
            Check(pile.bounds.min.y<=Soil(pile.origin.x,pile.origin.z)+.1f&&!RoadAt(pile.origin.x,pile.origin.z),
                "settled cover touches the ground and avoids vehicle lanes");
            foreach(var b in barriers){
                if(b.ruin||!b.rubble||b.label!="坍塌残骸")continue;
                float grade=float.PositiveInfinity;
                bool clear=true;
                for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++){
                    float x=b.origin.x+dx*b.width*.53f,z=b.origin.z+dz*b.depth*.53f;
                    grade=Min(grade,Soil(x,z));
                    clear&=!RoadAt(x,z);
                }
                Check(b.bounds.min.y<=grade+.001f,$"bed reaches terrain {b.origin:F3} bed={b.bounds.min.y:F3} grade={grade:F3}");
                Check(clear,"entire rubble footprint clears vehicle lanes "+b.origin);
                bool touching=true;
                for(int j=1;j<b.pieces.Count;j++){
                    bool joins=false;
                    var piece=b.pieces[j];var box=new Bounds(piece.p,piece.s);
                    for(int i=0;i<j&&!joins;i++){
                        var support=b.pieces[i];
                        joins=box.Intersects(new Bounds(support.p,support.s));
                    }
                    touching&=joins;
                }
                Check(touching,"all fragments connect to the bed "+b.origin);
            }
            var stats=new HitStats();
            pile.Damage(this,pile.origin+Up(.18f),1.42f,6.5f,ref stats);
            Check(pile.ruin&&stats.cells>0,"a follow-up explosion breaks the entire pile");
        }
        // A shipping container is separate from a protected objective
        // frame. Its top and corner posts must fall with a destroyed box.
        var cargo=barriers.Find(item=>item.style==1&&!item.span&&!item.ruin&&!item.permanent);
        Check(cargo!=null,"available container for roof regression");
        if(cargo!=null){
            var impact=new HitStats();
            cargo.Damage(this,cargo.origin+V(.31f,1.12f,1.32f),.24f,2.2f,ref impact);
            Check(!cargo.ruin,"chips do not bring down the container");
            for(int k=0;k<6&&!cargo.ruin;k++)
                cargo.Damage(this,cargo.origin+V((k%3-1)*2.14f,.54f,k<3?1.19f:-1.19f),1.65f,9f,ref impact);
            Physics.SyncTransforms();
            Check(cargo.ruin&&cargo.floors==0&&cargo.pieces.Count==0&&(!cargo.go||!cargo.go.activeInHierarchy),
                "destroyed cargo releases its roof after losing the base");
        }
    }
}
