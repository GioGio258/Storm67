using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    readonly Transform[] reserveFeeds=new Transform[FirearmCount];
    Transform newFeed,boltView,tubeRound;
    Vector3 boltHome;
    const int VisualBolt=ReloadMotion67.BoltItem;
    static readonly Vector3 actionPivot=V(.054f,.031f,-.054f);
    float BoltAnimation {
        get{
            if(vr||!active||Seat!=null||player.glide||player.swimming||CurrentViewItem!=VisualBolt||Reviewing)return 0;
            float elapsed=Time.time-player.visualBoltAt;
            float reload=player.recharge>Time.time?ReloadFraction(player,VisualBolt):0;
            return ReloadMotion67.BoltPhase(elapsed,player.visualBoltSpan,reload,
                reloadArt[VisualBolt].seat,player.reloadWasEmpty);
        }
    }
    // Reveal the moving view model while holding a scope without changing aim
    // input or the internal value used by the normal spread calculation.
    bool BoltReveal=>!third&&BoltAnimation>0;
    void BuildReloadGloves(){
        for(int k=0;k<FirearmCount;k++){
            reserveFeeds[k]=null;
            if(!ReloadMotion67.Magazine(k))continue;
            var old=cuffs[k].transform.Find("reload67");
            if(!old||!old.TryGetComponent<MeshFilter>(out var mesh))continue;
            var go=Node("freshFeed67",old.localPosition,cuffs[k].transform);
            RenderMesh(go,mesh.sharedMesh,false,wrist);go.SetActive(false);
            reserveFeeds[k]=go.transform;
        }
        var art=new Batch();
        art.B(0,0,0,.024f,.025f,.068f,0xBA8C58);
        art.B(0,0,.026f,.023f,.023f,.018f,0xC3AA7C);
        var part=Node("tubeRound67",default,cuffs[11].transform);
        tubeRound=part.transform;
        // This small cosmetic mesh is reused for the entire scene.
        tubeRoundMesh=art.Bake();
        RenderMesh(part,tubeRoundMesh,false,wrist);part.SetActive(false);
    }
    Mesh tubeRoundMesh;
    void ResetViewReload(){
        if(cuff>=0&&cuff<FirearmCount&&feedMesh)PoseFeed(feedMesh,cuff,default);
        if(newFeed){newFeed.gameObject.SetActive(false);newFeed.localRotation=Quaternion.identity;}
        if(boltView){boltView.localPosition=boltHome;boltView.localRotation=Quaternion.identity;}
        if(tubeRound)tubeRound.gameObject.SetActive(false);
    }
    ReloadPose ViewReload(int k,ReloadPose film,float t,bool feeding){
        if(!feeding){
            if(newFeed&&newFeed.gameObject.activeSelf)newFeed.gameObject.SetActive(false);
            if(tubeRound&&tubeRound.gameObject.activeSelf)tubeRound.gameObject.SetActive(false);
            if(feedMesh&&feedMoving)PoseFeed(feedMesh,k,default);
            feedMoving=false;return film;
        }
        feedMoving=true;
        if(k==11&&tubeRound){
            float lift=ReloadMotion67.TubeRound(t);
            var aim=reloadArt[k].reach;
            tubeRound.gameObject.SetActive(lift>.001f);
            tubeRound.localPosition=Vector3.Lerp(aim+V(-.089f,-.13f,-.024f),aim+V(.009f,.021f,.03f),lift);
            tubeRound.localRotation=Quaternion.Euler(18*(1-lift),28*(1-lift),-6);
            PoseFeed(feedMesh,k,film);
            return lift>.001f?new ReloadPose(film.offset,film.turn,film.feed,film.feedTurn,tubeRound.localPosition,false,.92f):film;
        }
        if(!newFeed){PoseFeed(feedMesh,k,film);return film;}
        var a=reloadArt[k];
        var change=ReloadMotion67.Swap(t,a.extract,a.returnAt,a.seat,a.recover);
        bool seated=t>=a.seat;
        var outPos=a.pivot+(a.pull+V(-.025f,-.011f,.016f))*change.extract+
            V(-.065f,-.147f,-.05f)*change.discard;
        var inPos=Vector3.Lerp(a.pivot+V(-.158f,a.act==ReloadAct.TopFeed?.192f:-.145f,-.092f),
            a.pivot,change.insert);
        var outTurn=a.angle*change.extract+V(13,-25,17)*change.discard;
        var inTurn=(a.angle*.57f+V(-6,28,-9))*(1-change.insert);
        feedMesh.gameObject.SetActive(change.oldVisible);
        feedMesh.localPosition=seated?a.pivot:outPos;
        feedMesh.localRotation=seated?Quaternion.identity:Quaternion.Euler(outTurn);
        newFeed.gameObject.SetActive(change.newVisible);
        newFeed.localPosition=inPos;newFeed.localRotation=Quaternion.Euler(inTurn);
        var handPoint=change.oldVisible&&!seated?outPos:change.newVisible?inPos:
            seated?Vector3.Lerp(a.pivot,a.reach,Cue(t,a.seat,a.recover)):
            Vector3.Lerp(outPos,inPos,Cue(t,a.extract+.065f,a.returnAt-.055f));
        return new ReloadPose(film.offset,film.turn,film.feed,change.newVisible?inTurn:outTurn,
            handPoint,false,change.hand);
    }
}
