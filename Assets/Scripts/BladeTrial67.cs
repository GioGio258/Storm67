using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // -s67-arms -blade [-stockarms] [-bladefilm]
    bool testHoldBlade67;
    IEnumerator BladeTrial67(){
        QuietTest();third=autoView=false;
        Check(blade67!=null&&blade67.mesh&&blade67.mesh.vertexCount>1000,"smooth karambit installed");
        if(blade67==null)yield break;
        if(Command("-expectpack"))Check(blade67.Local&&SourceActors67,"source knife and skins");
        if(Command("-stockarms"))Check(!blade67.Local,"public blade independent of optional assets");
        if(blade67.Local)foreach(var key in new[]{"bladeDraw","bladeAway","bladeTurn","bladeReturn"})
            Check(fx.TryGetValue(key,out var cue)&&cue&&cue.length>.6f,"blade cue "+key);
        Check(wakeCamp67.Count>0,"blade route uses the island");
        var b=wakeCamp67[0];
        float z=b.bays[0]+2.92f;
        var target=b.World(5.25f,1.74f,z);
        var place=b.World(6.63f,.038f,z);
        yield return Dress(0,place,target);
        player.invulnerable=Time.time+120;
        string prefix=blade67.Local?"Knife":"PatrolKnife";
        int frameCount=0;
        float prior=Time.captureDeltaTime;Time.captureDeltaTime=1f/60;
        if(Command("-bladefilm")){
            ChooseLocalPlayer(0);SelectKit(player,0);SetGloves();equipTime=Time.time-2;
            Physics.SyncTransforms();
            editTrack=new float[7*Rate*2];
            bool filmedPane=Physics.Raycast(player.Eye,LookDirection,out var front,1.91f,Scenery,QueryTriggerInteraction.Ignore)&&
                scenery.TryGetValue(front.collider,out var prop)&&prop.id=="CampWindow";
            var filmedBox=front.collider;
            Check(filmedPane,"blade film starts facing real glazing");
            for(;frameCount<420;frameCount++){
                filmCursor=frameCount/2;
                testHoldBlade67=frameCount>=18&&frameCount<=46;
                if(frameCount==18)KnifeKey(player,true,true);
                if(frameCount==51)InspectGear(player);
                if(frameCount==331){
                    Check(filmedBox&&filmedBox.enabled,"glazing survives inspection");
                    Swipe(player);
                    Check(filmedBox&&filmedBox.enabled,"knife starts winding up before contact");
                }
                if(frameCount==342)Check(filmedPane&&!filmedBox,"melee breaks window in the recorded shot");
                if(frameCount==386)SelectKit(player,0);
                yield return Snap(prefix+"Film"+frameCount.ToString("0000"),false,1280,720);
            }
            filmCursor=-1;
            SaveTakeAudio(System.IO.Path.Combine(CapturePath,prefix+"Film.wav"),false);
            Check(!Reviewing&&player.kit==0&&!bladeArms67.gameObject.activeSelf,"film returns to weapon");
            Debug.Log($"S67_BLADE_FILM frames={frameCount}");
        }
        SelectKit(player,0);SetGloves();equipTime=Time.time-2;
        yield return new WaitForSeconds(.59f);
        testHoldBlade67=true;KnifeKey(player,true,true);
        yield return new WaitForSeconds(.346f);
        testHoldBlade67=false;
        Check(cuff==Knife&&player.kit==4&&quickSlot<0,"long F holds the knife");
        Check(hand.GetComponent<MeshFilter>().sharedMesh==blade67.mesh&&hand.gameObject.activeInHierarchy,
            "knife and glove view share active camera");
        var world=Presented(player).GetComponentInChildren<MeshFilter>(true);
        Check(world&&world.sharedMesh==blade67.mesh,"world knife shares the curved model");
        InspectGear(player);
        Check(Reviewing&&Abs(examineEnd-Time.time-4.35f)<.01f,"full inspection span");
        float minZ=1,maxX=-1,minX=1,maxAngle=0,spike=0,maxRingGap=0;
        var previous=hand.localRotation;
        var p=hand.localPosition;
        int frames=0,cueCount=0;
        var keys=new[]{1,6,14,22,30,39,49,57,67,76,87,101,116,127,142,155,167,182,196,206,217,230,246,260};
        while(Reviewing&&frames<275){
            if(System.Array.IndexOf(keys,frames)>=0)yield return Snap(prefix+frames.ToString("000"),false,1280,720);
            else yield return null;
            maxAngle=Max(maxAngle,Quaternion.Angle(hand.localRotation,previous));previous=hand.localRotation;
            spike=Max(spike,Distance(p,hand.localPosition));p=hand.localPosition;
            minZ=Min(minZ,p.z);maxX=Max(maxX,p.x);minX=Min(minX,p.x);
            if(bladeRight67!=null)maxRingGap=Max(maxRingGap,Distance(bladeRight67.Index.localPosition,p));
            cueCount=Max(cueCount,turnCue67);
            frames++;
        }
        Check(!Reviewing&&frames>=258&&frames<=264&&cueCount==2,"full inspection and synchronized audio markers "+frames);
        Check(minX<-.02f&&maxX>.09f&&minZ>.132f&&maxAngle<58&&spike<.13f,"continuous blade sweep");
        Check(maxRingGap<.01f,"index follows ring throughout inspection "+maxRingGap);
        Debug.Log($"S67_BLADE_TRIAL frames={frames} ring={maxRingGap:F4} ends={minX:F3}..{maxX:F3} near={minZ:F3} maxdeg={maxAngle:F1} step={spike:F3}");
        for(int j=0;j<Characters.players.Length;j++){
            ChooseLocalPlayer(j);SetGloves();equipTime=Time.time-1;
            yield return Snap(prefix+"Ready"+j,false,1280,720);
            Check(bladeArms67&&bladeArms67.gameObject.activeSelf&&!usingToolSkin&&
                bladeArms67.GetComponentInChildren<SkinnedMeshRenderer>(),"active matching sleeve "+j);
            InspectGear(player);
            examineEnd=Time.time+BladeInspection67-.92f;
            yield return Snap(prefix+"Grip"+j,false,1280,720);
            if(bladeRight67==null){Check(false,"right hand bound");yield break;}
            var gap=Distance(bladeRight67.Index.localPosition,hand.localPosition);
            Debug.Log($"S67_BLADE_GRIP {Characters.actor} ring={gap:F4}");
            Check(gap<.033f,"index stays at ring "+j+" "+gap);
            InspectGear(player);yield return new WaitForSeconds(.20f);
            Check(!Reviewing&&cancelCut67<=Time.time,"cancel inspect without sticking "+j);
        }
        pitch=78;yield return Snap(prefix+"Down",false,1280,720);
        Face(target);third=true;yield return Snap(prefix+"World",false,1280,720);
        Check(!bladeArms67.gameObject.activeSelf&&!hand.gameObject.activeSelf,"third person hides camera knife");
        third=false;Face(target);
        yield return null;
        InspectGear(player);
        yield return new WaitForSeconds(.38f);
        Swipe(player);bool first=alternateCut67;
        yield return new WaitForSeconds(.108f);
        Check(!Reviewing&&knifeEnd>Time.time,"attack interrupts inspection");
        yield return Snap(prefix+"Cut1",false,1280,720);
        yield return new WaitForSeconds(.5f);
        Swipe(player);yield return new WaitForSeconds(.105f);
        Check(alternateCut67!=first,"alternate blade strike");
        yield return Snap(prefix+"Cut2",false,1280,720);
        yield return new WaitForSeconds(.49f);
        InspectGear(player);yield return new WaitForSeconds(.35f);
        SelectKit(player,0);yield return null;
        Check(!Reviewing&&!bladeArms67.gameObject.activeSelf&&!cuffs[Knife].activeSelf,"switch weapon interrupts inspection");
        KnifeKey(player,true,true);KnifeKey(player,false,false);
        yield return new WaitForSeconds(.47f);KnifeKey(player,false,false);
        Check(player.kit==0&&quickSlot<0,"tap F returns to prior item");
        Time.captureDeltaTime=prior;
    }
}
