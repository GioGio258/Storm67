using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Frontline {
    IEnumerator CheckArmLibrary(){
        freezeAI=true;third=false;EnterRound(true);
        player.invulnerable=Time.time+120;
        bool packed=armLib!=null;
        Check(Command("-stockarms")?!packed:!Command("-expectpack")||packed,"asset selection");
        yield return null;
        yield return Snap("ArmsOverview",false,800,450);
        for(int k=0;k<FirearmCount;k++){
            InfantryTuning67.Get(k,out var t);
            string tag=t.key;
            player.primary=k==4?0:k;player.kit=k==4?1:0;
            player.shotKey=-1;player.recharge=player.fireAt=player.boltReadyAt=player.runReady=0;
            player.shellCount=0;player.Remaining=capacity[k];player.reserve[player.kit]=5*capacity[k];
            player.queuedBoltReload=false;player.showItem=-1;SetGloves();equipTime=Time.time-1;
            testAim=false;zoom=0;
            yield return Snap(tag+"Hip",true,800,450);
            Check(packed?ActiveArmView&&shownArm.key==tag:hand.gameObject.activeSelf,"hip "+tag);
            if(packed)Check(shotSounds[k]=="localFire"+k&&reloadClips[k]=="localMag"+k,"sound "+tag);
            if(k==11&&packed&&ActiveArmView){
                var held=shownArm;
                var tipA=held.Muzzle(Vector3.zero);
                held.Frame("射击",0,0,Vector3.zero,Quaternion.identity,1);
                var tipB=held.Muzzle(Vector3.zero);
                held.Frame("射击",0,0,Vector3.zero,Quaternion.identity,1);
                Check((held.Muzzle(Vector3.zero)-tipB).sqrMagnitude<.000001f,
                    "M87A1 decorative muzzle correction does not accumulate between render frames");
                Debug.Log($"S67_CEDAR localPack=1 correction={held.CedarCorrected} tip={tipA}");
            }
            testAim=true;zoom=1;
            yield return Snap(tag+"ADS",true,800,450);
            Check(GlassView&&(!packed||ActiveArmView),"ads "+tag);
            testAim=false;zoom=0;
            if(k==0){
                for(int j=1;j<=sightList.Length;j++){
                    CycleSight(player,1);
                    Check(installed[k].index==j%sightList.Length,"cycle optic "+j);
                }
            }
            int before=projectiles67.Count;player.fireAt=0;CastPulse(player,LookDirection);
            Check(player.Remaining==capacity[k]-1&&projectiles67.Count-before==t.pellets,"trigger "+tag);
            player.boltReadyAt=0;player.fireAt=0;
            Recharge(player);
            Check(Abs(player.recharge-Time.time-ReloadPeriod(player,k))<.01f&&!player.reloadWasEmpty,"partial "+tag);
            player.recharge=Time.time+.001f;
            yield return null;yield return null;
            Check(player.Remaining==capacity[k],"top up "+tag);
            player.Remaining=0;player.reserve[player.kit]=capacity[k]*2;
            Recharge(player);
            float duration=ReloadPeriod(player,k);
            Check(player.reloadWasEmpty&&duration>=t.empty-.01f,"empty "+tag);
            player.recharge=Time.time+duration*.54f;
            yield return Snap(tag+"Load",true,800,450);
            if(k==11)Check(player.Remaining>0&&player.Remaining<capacity[k],"individual shells");
            player.recharge=Time.time+.001f;
            yield return null;yield return null;
            Check(player.Remaining==capacity[k]-(t.pump?0:t.chamber)&&
                player.Remaining+player.reserve[player.kit]==capacity[k]*2,"chamber and reserve "+tag);
        }
        Check(Abs(InfantryTuning67.Damage(3,82.5f)-90)<.1f,"distance curve");
        Check(invalidViews.Count==0,"all views loaded");
        // Interrupted tube loads retain only seated rounds and never switch film mid-load.
        player.Remaining=0;player.reserve[0]=7;player.boltReadyAt=0;Recharge(player);
        InfantryTuning67.Get(11,out var pump);
        player.recharge=Time.time+ReloadPeriod(player,11)-.60f*pump.empty;
        SeatShells(player);
        Check(player.Remaining==1&&player.reloadWasEmpty,"first empty-tube insertion");
        player.fireAt=0;CastPulse(player,LookDirection);
        Check(player.Remaining==0&&player.reserve[0]==6&&player.queuedBoltReload&&player.recharge==0,"interrupt and pump");
        player.boltReadyAt=0;player.queuedBoltReload=false;player.fireAt=0;
        if(packed){
            for(int i=0;i<armLib.players.Length;i++){
                ChooseLocalPlayer(i);player.primary=0;player.kit=0;player.recharge=0;player.shotKey=-1;
                player.Remaining=1;player.reserve[0]=capacity[0];SetGloves();equipTime=Time.time-1;
                pitch=5;zoom=0;Recharge(player);player.recharge=Time.time+ReloadPeriod(player,0)*.47f;
                yield return Snap("Actor"+i+"Reload",true,800,450);
                Check(ActiveArmView&&shownArm.root.GetComponentInChildren<SkinnedMeshRenderer>(),"player sleeves "+i);
                player.recharge=0;pitch=78;
                yield return Snap("Actor"+i+"Feet",true,800,450);
                Check(travelBody&&travelBody.gameObject.activeSelf,"first-person legs "+i);
                pitch=4;SelectKit(player,4);equipTime=Time.time-1;
                yield return Snap("Actor"+i+"Knife",true,800,450);
                InspectGear(player);examineEnd=Time.time+1.38f;
                yield return Snap("Actor"+i+"Spin",true,800,450);examineEnd=0;
                Check(blade67!=null?bladeArms67&&bladeArms67.gameObject.activeSelf:usingToolSkin&&toolBody&&toolBody.gameObject.activeSelf,"equipment hands "+i);
            }
        }
    }
}
