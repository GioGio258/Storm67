using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    readonly Transform[] reserveFeeds=new Transform[FirearmCount];
    Transform newFeed,boltView,tubeRound,revolverRounds;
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
    // In an active scope the physical rifle is hidden, but the same motion is
    // shown in a small peripheral action window without interrupting the sight.
    void ScopedBolt(){
        float t=BoltAnimation;
        if(!GlassView||t<=0||vr)return;
        float brace=ReloadMotion67.BoltBrace(t),pull=ReloadMotion67.BoltTravel(t);
        float lift=ReloadMotion67.BoltLift(t),clack=ReloadMotion67.BoltClack(t);
        if(brace<=.006f)return;
        float x=px+H*.301f,y=py+H*.297f;
        Box(x-11,y-11,105,38,0x13191D);
        Box(x-9,y-9,101,34,0x242D34);
        Box(x+2,y+10,81,10,0x45515A);
        Box(x+5,y+12,75,5,0x12171B);
        float runner=x+51-pull*26;
        Box(runner-8,y+7,39,11,0x606F77);
        Box(runner-6,y+7,35,2,0x98A6A9);
        Line(runner+7,y+12,runner+7+12*(1-lift),y+21-lift*22,6,0x879499);
        Box(runner+5+12*(1-lift),y+18-lift*22,8,7,0xA4B0B2);
        if(clack>.03f)Box(runner+33,y+10,2+2*clack,9,0xDEB685);
    }
    byte boltCues;
    void BoltFilmSound(float phase){
        if(phase<=0){boltCues=0;return;}
        if(phase>=.17f&&(boltCues&1)==0){boltCues|=1;Sound(boltClips[VisualBolt]??"equip",.32f);}
        if(phase>=.72f&&(boltCues&2)==0){boltCues|=2;Sound("ready",.39f);}
    }
    void BuildReloadGloves(){
        for(int k=0;k<FirearmCount;k++){
            reserveFeeds[k]=null;
            if(!ReloadMotion67.Magazine(k))continue;
            var old=cuffs[k].transform.Find("reload67");
            if(!old||!old.TryGetComponent<MeshFilter>(out var mesh))continue;
            var go=Node("freshFeed67",old.localPosition,cuffs[k].transform,PersonalLayer);
            RenderMesh(go,mesh.sharedMesh,false,wrist);go.SetActive(false);
            reserveFeeds[k]=go.transform;
        }
        var art=new Batch();
        art.B(0,0,0,.024f,.025f,.068f,0xBA8C58);
        art.B(0,0,.026f,.023f,.023f,.018f,0xC3AA7C);
        var part=Node("tubeRound67",default,cuffs[11].transform,PersonalLayer);
        tubeRound=part.transform;
        // This small cosmetic mesh is reused for the entire scene.
        tubeRoundMesh=art.Bake();
        RenderMesh(part,tubeRoundMesh,false,wrist);part.SetActive(false);
        var roundArt=new Batch();
        for(int i=0;i<ReloadMotion67.RevolverCapacity;i++){
            float angle=2*PI*i/ReloadMotion67.RevolverCapacity;
            float x=.011f*Cos(angle),y=.011f*Sin(angle);
            roundArt.B(x,y,.009f,.0054f,.0054f,.028f,0xC6A06A);
            roundArt.B(x,y,.023f,.0048f,.0048f,.006f,0xDDC29B);
        }
        var spare=Node("wheelRounds67",default,cuffs[ReloadMotion67.RevolverItem].transform,PersonalLayer);
        revolverRounds=spare.transform;revolverRoundsMesh=roundArt.Bake();
        RenderMesh(spare,revolverRoundsMesh,false,wrist);spare.SetActive(false);
    }
    Mesh tubeRoundMesh,revolverRoundsMesh;
    void ResetViewReload(){
        boltCues=0;
        if(cuff>=0&&cuff<FirearmCount&&feedMesh)PoseFeed(feedMesh,cuff,default);
        if(newFeed){newFeed.gameObject.SetActive(false);newFeed.localRotation=Quaternion.identity;}
        if(boltView){boltView.localPosition=boltHome;boltView.localRotation=Quaternion.identity;}
        if(tubeRound)tubeRound.gameObject.SetActive(false);
        if(revolverRounds)revolverRounds.gameObject.SetActive(false);
    }
    ReloadPose ViewReload(int k,ReloadPose film,float t,bool feeding){
        if(!feeding){
            if(newFeed&&newFeed.gameObject.activeSelf)newFeed.gameObject.SetActive(false);
            if(tubeRound&&tubeRound.gameObject.activeSelf)tubeRound.gameObject.SetActive(false);
            if(revolverRounds&&revolverRounds.gameObject.activeSelf)revolverRounds.gameObject.SetActive(false);
            if(feedMesh&&feedMoving)PoseFeed(feedMesh,k,default);
            feedMoving=false;return film;
        }
        feedMoving=true;
        if(k==ReloadMotion67.RevolverItem){
            var drum=ReloadMotion67.Revolver(t);
            var move=V(.023f,-.072f,-.009f)*drum.carry+V(0,.012f,-.014f)*drum.settle;
            var turn=V(11,16,13)*drum.carry+V(-7,0,5)*drum.settle;
            var offset=V(-.062f,-.022f,-.011f)*drum.open;
            var spin=V(360*drum.roll,-9*drum.open,-61*drum.open);
            if(revolverRounds){
                revolverRounds.gameObject.SetActive(t>=.49f&&t<.607f&&drum.insert>.03f);
                revolverRounds.localPosition=reloadArt[k].pivot+offset+V(-.011f,-.009f,-.091f+.06f*drum.insert);
                revolverRounds.localRotation=Quaternion.Euler(0,-16*(1-drum.insert),-13);
            }
            var pose=new ReloadPose(move,turn,offset,spin,default,false,drum.lead);
            PoseFeed(feedMesh,k,pose);
            return pose;
        }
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
