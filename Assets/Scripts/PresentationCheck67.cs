using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    IEnumerator PresentationTrial(){
        Check(page==Page.Lobby&&!playing,"starts in main menu");
        WeatherChange(3,true);
        Check(Abs(rainSound.volume-(inside?.124f:.31f)*(arena==0?.42f*.20f:1))<.001f,
            "Wake menu rain bed is one fifth of its former menu gain");

        QuietTest();
        var p=TestRoad(5);var look=p+V(8,1.65f,0);
        yield return Dress(0,p,look);
        WeatherChange(3,true);
        Check(page==Page.Play&&Abs(rainSound.volume-(inside?.124f:.31f)*.20f)<.001f,
            "same downpour in game uses one fifth of its former sound gain");

        Vector2 Turn(bool scope){
            testAim=scope;testMouse=new Vector2(.65f,.42f);
            var prior=new Vector2(yaw,pitch);
            HumanControl(1f/32f);
            testMouse=default;
            return new Vector2(DeltaAngle(prior.x,yaw),pitch-prior.y);
        }
        var free=Turn(false);var scoped=Turn(true);var returned=Turn(false);
        Check(free.x>0&&free.y<0&&scoped.x>0&&scoped.y<0&&scoped.magnitude<free.magnitude*.60f,
            "ADS immediately slows both player camera axes");
        Check((free-returned).sqrMagnitude<.00001f&&!aiming,"ADS release immediately restores old aim sensitivity");

        player.rounds[0]=capacity[player.Spell]-1;Recharge(player);
        Check(player.recharge>0&&(Turn(true)-free).sqrMagnitude<.00001f&&!aiming,"ineligible reload does not slow the camera");

        var tank=PictureDriver(1,player,p+XZ(8,4),90);
        free=Turn(false);scoped=Turn(true);
        Check(aiming&&scoped.x>0&&Abs(scoped.x/free.x-.58f)<.004f,"mounted view uses one ADS multiplier");
        Turn(false);Leave(player,true);

        var center=tank.pos;
        Observe(center+V(7,3.3f,-8.5f),center+Up(1.2f),53);
        int Puffs()=>System.Array.FindAll(ash,a=>a.damagedRig==tank&&a.age<a.life).Length;
        tank.hp=tank.max*.8f;
        RigDamagePlume(tank);
        Check(Puffs()==0,"healthy rig does not smoke");
        Dent(tank,null,tank.max*.51f,tank.pos,true);
        yield return null;yield return null;
        Check(Puffs()>0&&ashRenderer.enabled,"live vehicle damage produces a pooled trail without firing");
        yield return Snap(SectorKey+"DamagePlume",false);

        tank.lastHit=Time.time-20;tank.hp=tank.max*.345f;tank.serviced=false;
        ServicePools(tank,1);
        yield return null;yield return null;
        Check(tank.hp>tank.max*.35f&&Puffs()==0,"repair stops and clears the damage trail");
        Dent(tank,null,tank.max*.22f,tank.pos,true);
        yield return new WaitForSeconds(.48f);
        Check(Puffs()>0,"smoke can restart after a new hit");
        Dent(tank,null,tank.max,tank.pos,true);
        yield return null;yield return null;
        Check(tank.blocked&&Puffs()==0,"wreck keeps its explosion effect but no damage-trail puffs");
    }
}
