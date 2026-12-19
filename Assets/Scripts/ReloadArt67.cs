using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // These are key poses in units of our voxel art, not weapon dimensions or
    // behavior. All timing is normalized to the item's existing reload timer.
    enum ReloadAct { Swap, Swing, LongBox, Sliding, RoundTurn, TopFeed, Rock, TapFeed }
    readonly struct ReloadArt {
        public readonly ReloadAct act;
        public readonly Vector4 clip;
        public readonly Vector3 pivot,pull,angle,tilt,reach;
        public readonly float extract,returnAt,seat,recover;
        public ReloadArt(ReloadAct act,Vector4 clip,Vector3 pivot,Vector3 pull,Vector3 angle,
            Vector3 tilt,Vector3 reach,float extract,float returnAt,float seat,float recover){
            this.act=act;this.clip=clip;this.pivot=pivot;this.pull=pull;this.angle=angle;
            this.tilt=tilt;this.reach=reach;this.extract=extract;this.returnAt=returnAt;this.seat=seat;this.recover=recover;
        }
    }
    // Region y-min, y-max, z-min, z-max in the repository's model space.
    static readonly ReloadArt[] reloadArt={
        new ReloadArt(ReloadAct.Rock, new Vector4(-.19f,-.02f,.01f,.118f),V(0,-.047f,.056f),V(-.034f,-.172f,.058f),V(21,9,-27),V(-25,-9,-28),V(-.035f,.04f,.09f),.36f,.54f,.78f,.91f), // Drift
        new ReloadArt(ReloadAct.LongBox,new Vector4(-.201f,-.067f,.091f,.234f),V(0,-.077f,.155f),V(-.07f,-.128f,.031f),V(32,16,6),V(-33,-12,-31),V(-.069f,.083f,.14f),.41f,.61f,.83f,.94f), // Pulse
        new ReloadArt(ReloadAct.Swap, new Vector4(-.22f,-.031f,.039f,.162f),V(0,-.035f,.091f),V(-.052f,-.15f,-.028f),V(8,0,21),V(-14,21,-43),V(-.034f,.071f,-.053f),.31f,.49f,.72f,.88f), // Delta
        new ReloadArt(ReloadAct.Sliding,new Vector4(-.106f,-.014f,-.064f,.051f),V(0,-.037f,-.012f),V(-.044f,-.148f,-.03f),V(9,15,-18),V(-19,-18,-29),V(-.036f,.117f,-.026f),.37f,.55f,.76f,.92f), // Vista
        new ReloadArt(ReloadAct.RoundTurn,new Vector4(.004f,.075f,.045f,.136f),V(-.017f,.038f,.073f),V(-.029f,-.021f,0),V(0,0,-87),V(-5,26,-31),V(-.022f,.04f,.054f),.27f,.64f,.84f,.93f), // Dash
        new ReloadArt(ReloadAct.TopFeed,new Vector4(.012f,.079f,.213f,.432f),V(0,.043f,.296f),V(-.056f,.112f,-.094f),V(-16,-8,16),V(-16,-13,34),V(-.046f,.096f,.274f),.34f,.58f,.81f,.94f), // Mist
        new ReloadArt(ReloadAct.Swing,new Vector4(-.126f,.008f,.152f,.264f),V(0,-.012f,.201f),V(.014f,-.176f,.071f),V(24,0,35),V(-32,13,-21),V(-.043f,.066f,.243f),.35f,.56f,.82f,.94f), // Lynx
        new ReloadArt(ReloadAct.Sliding,new Vector4(-.092f,.025f,-.034f,.081f),V(0,.012f,.031f),V(-.038f,-.143f,.028f),V(-11,-16,21),V(-24,8,-36),V(-.047f,.084f,.115f),.34f,.53f,.77f,.92f), // Brook
        new ReloadArt(ReloadAct.Swap,new Vector4(-.144f,-.022f,.158f,.253f),V(0,-.028f,.207f),V(-.053f,-.144f,.043f),V(10,24,-16),V(-15,11,-28),V(-.039f,.072f,.206f),.31f,.48f,.73f,.9f), // Kite
        new ReloadArt(ReloadAct.Rock,new Vector4(-.24f,-.023f,.102f,.27f),V(0,-.033f,.15f),V(-.041f,-.143f,.074f),V(35,-13,22),V(-18,17,-35),V(-.042f,.072f,.107f),.34f,.51f,.78f,.92f), // Reed
        new ReloadArt(ReloadAct.Rock,new Vector4(-.133f,-.02f,.075f,.185f),V(0,-.019f,.123f),V(-.059f,-.154f,.073f),V(42,20,-31),V(-35,0,-24),V(-.058f,.045f,.178f),.38f,.58f,.76f,.89f), // Flint
        new ReloadArt(ReloadAct.TapFeed,new Vector4(-.053f,.024f,.167f,.365f),V(0,-.004f,.264f),V(0,0,-.121f),V(0,0,0),V(12,-16,24),V(-.045f,-.029f,.119f),.28f,.69f,.83f,.95f) // Cedar
    };
    static bool handArtReady;
    static void PrepareHandArt(){
        if(handArtReady)return;
        handArtReady=true;
        for(int i=0;i<reloadArt.Length;i++){
            var a=reloadArt[i];
            SplitFeed(equipment[i],a);
            SplitFeed(equipment[i]+"LOD",a);
        }
        if(models.TryGetValue("Vista",out var sniper)){
            // Stylized charging detail on the first-person brick model.
            AddArtJoint(sniper,"bolt67",actionPivot,new List<Part>{
                ArtBlock(actionPivot+V(.008f,.007f,0),V(.047f,.019f,.091f),"526165"),
                ArtBlock(actionPivot+V(.034f,-.008f,-.031f),V(.023f,.037f,.025f),"83928F"),
                ArtBlock(actionPivot+V(.046f,-.021f,-.035f),V(.035f,.028f,.032f),"43565B")
            });
        }
        AddBrookGlass("Brook",true);AddBrookGlass("BrookLOD",false);
    }
    static Part ArtBlock(Vector3 p,Vector3 size,string tone)=>new Part{
        p=new[]{p.x,p.y,p.z},s=new[]{size.x,size.y,size.z},c=tone
    };
    static void AddArtJoint(Model model,string key,Vector3 pivot,List<Part> parts){
        System.Array.Resize(ref model.joints,model.joints.Length+1);
        model.joints[model.joints.Length-1]=new Clay.Joint{
            key=key,pivot=new[]{pivot.x,pivot.y,pivot.z},blocks=parts.ToArray()
        };
    }
    static void SplitFeed(string id,ReloadArt a){
        if(!models.TryGetValue(id,out var model)||model.joints.Length==0)return;
        var body=model.joints[0];var box=a.clip;
        var fixedParts=new List<Part>(body.blocks.Length);
        var moving=new List<Part>();
        foreach(var part in body.blocks){
            var p=part.Pos;
            if(p.y>=box.x&&p.y<=box.y&&p.z>=box.z&&p.z<=box.w)moving.Add(part);
            else fixedParts.Add(part);
        }
        if(moving.Count==0||fixedParts.Count==0)return;
        body.blocks=fixedParts.ToArray();
        AddArtJoint(model,"reload67",a.pivot,moving);
    }
    static void AddBrookGlass(string id,bool detailed){
        if(!models.TryGetValue(id,out var model))return;
        var optic=new List<Part>();
        void Block(float x,float y,float z,float w,float h,float d,string c)=>
            optic.Add(ArtBlock(V(x,y,z),V(w,h,d),c));
        Block(0,.093f,.067f,.056f,.027f,.225f,"36444B");
        Block(0,.122f,-.021f,.060f,.048f,.039f,"2A333A");
        Block(0,.121f,.135f,.060f,.046f,.043f,"2A333A");
        Block(0,.166f,.061f,.063f,.063f,.221f,"465255");
        Block(0,.205f,.054f,.036f,.025f,.038f,"26333A");
        Block(.039f,.168f,.069f,.016f,.036f,.034f,"27343A");
        if(detailed)for(int n=-2;n<=2;n++){
            Block(0,.218f,.054f+n*.007f,.039f,.009f,.004f,"58646A");
            Block(0,.184f,-.069f+n*.006f,.068f,.024f,.003f,"596569");
        }
        for(int end=-1;end<=1;end+=2){
            float z=.062f+end*.122f;
            Block(0,.166f,z,.075f,.072f,.031f,"262F34");
            Block(0,.166f,z+end*.018f,.061f,.057f,.007f,"314451");
            Block(0,.170f,z+end*.022f,.042f,.041f,.005f,"367895");
            Block(-.008f,.179f,z+end*.026f,.019f,.009f,.003f,"90FAFF");
        }
        AddArtJoint(model,"Optic67",default,optic);
    }
    readonly struct ReloadPose {
        public readonly Vector3 offset,turn,feed,feedTurn,left;
        public readonly bool hidden;
        public readonly float handWeight;
        public ReloadPose(Vector3 offset,Vector3 turn,Vector3 feed,Vector3 feedTurn,Vector3 left,bool hidden,float handWeight=-1){
            this.offset=offset;this.turn=turn;this.feed=feed;this.feedTurn=feedTurn;this.left=left;this.hidden=hidden;this.handWeight=handWeight;
        }
    }
    static float Cue(float t,float a,float b)=>SmoothStep(0,1,Clamp01((t-a)/Max(.001f,b-a)));
    static ReloadPose FilmReload(int k,float t){
        var a=reloadArt[k];
        float show=Cue(t,0,.225f)*(1-Cue(t,a.seat,a.recover));
        float piece=Cue(t,.15f,a.extract)*(1-Cue(t,a.returnAt,a.seat));
        float swap=Sin(PI*Cue(t,a.extract,a.returnAt));
        float settle=Cue(t,a.seat-.035f,a.seat+.025f)*(1-Cue(t,a.seat+.025f,a.recover));
        float latch=Cue(t,a.seat,a.recover-.049f)*(1-Cue(t,a.recover-.049f,1));
        Vector3 feed=a.pull*piece,turn=a.angle*piece,left;
        bool hidden=false;
        switch(a.act){
            case ReloadAct.RoundTurn:
                // Swing out, turn the little model drum, close with a snappy catch.
                turn.x+=180*Cue(t,a.extract,a.returnAt)*(1-Cue(t,a.returnAt,a.seat));
                left=a.pivot+feed+V(-.034f,-.013f,.011f);
                break;
            case ReloadAct.TapFeed:
                // Three short animation beats, then a single forward snap.
                float taps=Pow(Abs(Sin(Cue(t,.205f,a.returnAt)*PI*3)),2);
                float rack=Cue(t,.705f,.812f)*(1-Cue(t,.821f,.961f));
                feed=a.pull*rack;turn=default;
                left=Vector3.Lerp(a.reach+V(-.01f,-.09f,.02f)*taps,a.pivot+feed,rack);
                break;
            default:
                feed+=a.act==ReloadAct.TopFeed?V(-.04f,.019f,-.02f)*swap:V(-.023f,-.071f,-.035f)*swap;
                left=Vector3.Lerp(a.pivot+feed,a.reach,latch);
                hidden=t>a.extract+.027f&&t<a.returnAt-.026f&&a.act!=ReloadAct.Sliding;
                break;
        }
        Vector3 offset=V(.021f,-.051f,-.026f)*show+V(-.014f,.024f,.019f)*settle;
        return new ReloadPose(offset,a.tilt*show+V(12,-4,-9)*settle,feed,turn,left,hidden);
    }
    static float ReloadFraction(Unit a,int k)=>Clamp01(1-(a.recharge-Time.time)/Max(.001f,ReloadPeriod(a,k)));
    static void PoseFeed(Transform feed,int k,ReloadPose pose){
        if(!feed)return;
        feed.localPosition=reloadArt[k].pivot+pose.feed;
        feed.localRotation=Quaternion.Euler(pose.feedTurn);
        if(feed.gameObject.activeSelf==pose.hidden)feed.gameObject.SetActive(!pose.hidden);
    }
    void BodyReload(Unit u,Transform kit,float amount){
        int k=u.Spell;
        if(k>=FirearmCount)return;
        if(u.poseGear!=kit){
            if(u.bodyFeed&&u.poseGear&&u.poseGear!=kit){
                u.bodyFeed.localPosition=u.bodyFeedHome;u.bodyFeed.localRotation=Quaternion.identity;u.bodyFeed.gameObject.SetActive(true);
            }
            u.poseGear=kit;u.bodyFeed=kit.Find("reload67");
            if(u.bodyFeed)u.bodyFeedHome=reloadArt[k].pivot;u.bodyFeedMotion=u.bodyFeed!=null;
        }
        bool play=u.recharge>Time.time;
        if(!play&&!u.bodyFeedMotion)return;
        var film=play?FilmReload(k,ReloadFraction(u,k)):default;
        PoseFeed(u.bodyFeed,k,film);u.bodyFeedMotion=play;
        if(play){
            kit.localPosition+=film.offset*.72f;
            kit.localRotation*=Quaternion.Euler(film.turn*.66f);
            Grip(kit,u.armL,u.handL,u.armR,u.handR,Compact(k));
            var hold=Vector3.Lerp(V(-.046f,-.05f,k==4?.063f:.289f),film.left,Clamp01(amount*1.32f));
            FindGrip(u.armL,u.handL,kit.localPosition+kit.localRotation*hold,-1);
        }
    }
    static readonly Vector3 bladeRing=V(0,-.053f,-.01f);
    Quaternion HookSpin(float t)=>Quaternion.AngleAxis(360*ReloadMotion67.InspectTurns*Cue(t,.52f,2.03f),Vector3.right)*
        Quaternion.Euler(0,0,14*Sin(PI*Cue(t,.46f,2.26f)));
    static float HookBlend(float t)=>Cue(t,.23f,.58f)*(1-Cue(t,2.07f,2.42f));
    void Flourish(float t,ref Vector3 position,ref Quaternion rotation){
        float blend=InspectPulse();
        float curve=HookBlend(t);
        var pivot=V(.112f,-.055f,.366f)+V(-.034f,.039f,.035f)*curve;
        Quaternion wrist=Quaternion.Euler(9,-77+11*Sin(t*1.91f),-18+32*curve);
        var pose=wrist*HookSpin(t);
        // The ring stays on the index finger while the blade makes its loops.
        position=Vector3.Lerp(position,pivot-pose*bladeRing,blend);
        rotation=Quaternion.Slerp(rotation,pose,blend);
    }
    System.Collections.IEnumerator ReloadFilmCheck(){
        QuietTest();
        var p=Landing(HQ(side),side);
        PutPlayer(p,p+Vector3.forward);
        Check(models["Brook"].joints.Length>=3&&models["BrookLOD"].joints.Length>=3,
            "SVCh sight is attached to first person and LOD art");
        int old=picks[0];
        Check(capacity[ReloadMotion67.RevolverItem]==6&&player.rounds[1]==6&&player.reserve[1]==30,
            "revolver stocks six rounds and five spare fills");
        pitch=47;WeatherChange(3,true);
        yield return null;yield return null;
        Check(ShowingBody67&&!player.rig.gameObject.activeSelf&&
            travelBody.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial.renderQueue<=2500&&
            hand.GetComponent<MeshRenderer>().sharedMaterial.renderQueue<=2500,
            "rainy first-person view has opaque equipment and independent skinned body");
        yield return Snap("OpaqueFrontBody");
        third=true;yield return null;yield return null;
        Check(!ShowingBody67&&player.rig.gameObject.activeSelf,"third-person uses original model only");
        third=false;pitch=0;ApplyClimate();
        for(int k=0;k<FirearmCount;k++){
            player.primary=k==4?old:k;player.kit=k==4?1:0;player.recharge=0;
            player.rounds[player.kit]=capacity[k]-1;player.reserve[player.kit]=2;
            SetGloves();Recharge(player);
            Check(feedMesh&&player.recharge>Time.time,"joint and reload started "+k);
            if(!feedMesh)continue;
            float duration=ReloadPeriod(player,k);
            var start=reloadArt[k].pivot;
            yield return new WaitForSeconds(duration*.36f);
            bool moved=(feedMesh.localPosition-start).sqrMagnitude>.0002f||
                Quaternion.Angle(feedMesh.localRotation,Quaternion.identity)>5;
            if(k==11){
                Check(player.Remaining==capacity[k]-1&&tubeRound&&tubeRound.gameObject.activeSelf,"shell visible before insertion");
                yield return new WaitForSeconds(duration*.415f);
                Check(player.Remaining==capacity[k]&&(feedMesh.localPosition-start).sqrMagnitude>.0002f,"pump after insertion");
            }else Check(player.rounds[player.kit]==capacity[k]-1&&moved,"pose before ammo is issued "+k);
            if(k==ReloadMotion67.RevolverItem){
                var gripScreen=cam.WorldToViewportPoint(glove.transform.position);
                var holdScreen=cam.WorldToViewportPoint(hold.transform.position);
                Check(gripScreen.z>0&&gripScreen.y<.35f&&holdScreen.y<.36f,
                    "revolver reload grip and supporting arm stay under the sight line");
            }
            if(k==1||k==4||k==5||k==7||k==11)yield return Snap("Reload"+k);
            if(ReloadMotion67.Magazine(k)){
                float freshAt=(reloadArt[k].returnAt+reloadArt[k].seat)*.5f;
                float until=player.recharge-duration*(1-freshAt);
                while(Time.time<until)yield return null;
                Check(newFeed&&newFeed!=feedMesh&&newFeed.gameObject.activeSelf&&!feedMesh.gameObject.activeSelf&&
                    player.rounds[player.kit]==capacity[k]-1,"distinct replacement in hand before seating "+k);
                if(k==5){
                    third=true;yield return null;
                    Check(!newFeed.gameObject.activeSelf,"third-person switch hides the first-person replacement");
                    third=false;yield return null;
                    Check(newFeed.gameObject.activeSelf,"first person restores the current animation phase");
                }
                if(k==3||k==9)yield return Snap("ReloadFresh"+k);
            }
            yield return new WaitForSeconds(Max(.045f,player.recharge-Time.time+.085f));
            Check(player.rounds[player.kit]==capacity[k]&&player.reserve[player.kit]==1&&
                (feedMesh.localPosition-start).sqrMagnitude<.000001f&&feedMesh.gameObject.activeSelf,"commit and reset "+k);
        }
        // Drive the same fire and reload transitions as a normal round.
        player.primary=VisualBolt;player.kit=0;player.fireAt=0;
        player.rounds[0]=2;player.reserve[0]=capacity[VisualBolt];SetGloves();
        CastPulse(player,LookDirection);
        float ready=player.boltReadyAt;
        CastPulse(player,LookDirection);
        Check(player.rounds[0]==1,"second shot blocked during bolt action");
        SelectKit(player,1);SelectKit(player,0);player.fireAt=0;CastPulse(player,LookDirection);
        Check(player.rounds[0]==1&&player.boltReadyAt==ready,"weapon switching does not bypass the bolt action");
        yield return new WaitForSeconds(delay[VisualBolt]*.36f);
        Check(boltView&&boltView.localPosition.z<boltHome.z-.012f&&player.rounds[0]==1,
            "sniper bolt moves after firing without changing the shot schedule");
        yield return new WaitForSeconds(delay[VisualBolt]+.09f);
        Check((boltView.localPosition-boltHome).sqrMagnitude<.00001f,"shot action returns to rest");
        testAim=true;
        yield return new WaitForSeconds(.64f);
        float scopedFov=cam.fieldOfView;
        player.rounds[0]=1;player.fireAt=0;
        CastPulse(player,LookDirection);
        yield return new WaitForSeconds(delay[VisualBolt]*.40f);
        Check(GlassView&&Abs(cam.fieldOfView-scopedFov)<.09f&&aiming&&BoltAnimation>.17f&&
            player.rounds[0]==0&&player.recharge==0&&player.queuedBoltReload,
            "last shot retains ADS and FOV while bolt cycles before auto-reload");
        yield return Snap("ScopedBolt67");
        yield return new WaitForSeconds(delay[VisualBolt]*.72f);
        Check(player.recharge>Time.time&&!player.queuedBoltReload,"auto-reload begins only after the last bolt cycle");
        testAim=false;SelectKit(player,1);SelectKit(player,0);
        player.rounds[0]=0;Recharge(player);
        yield return new WaitForSeconds(ReloadPeriod(player,VisualBolt)*.55f);
        var replacement=newFeed;int ammo=player.rounds[0],stock=player.reserve[0];
        SelectKit(player,1);
        Check(player.recharge==0&&player.rounds[0]==ammo&&player.reserve[0]==stock&&replacement&&!replacement.gameObject.activeSelf,
            "switching equipment removes the loose replacement without issuing ammo");
        SelectKit(player,0);
        Recharge(player);
        yield return new WaitForSeconds(ReloadPeriod(player,VisualBolt)*.86f);
        Check(boltView.localPosition.z<boltHome.z-.017f&&player.rounds[0]==0,
            "empty sniper reload visibly cycles after seating and before ammo is issued");
        yield return new WaitForSeconds(Max(.045f,player.recharge-Time.time+.085f));
        Check(player.rounds[0]==capacity[VisualBolt]-1&&(boltView.localPosition-boltHome).sqrMagnitude<.00001f,
            "empty rifle reload returns to rest and only commits ammo on time");
        SelectKit(player,4);
        InspectGear(player);
        yield return new WaitForSeconds(.72f);
        var one=hand.localRotation;
        yield return new WaitForSeconds(1.12f);
        Check(Reviewing&&Quaternion.Angle(one,hand.localRotation)>35,"ring flourish is animated");
        yield return Snap("BladeHook");
        yield return new WaitForSeconds(Max(.05f,examineEnd-Time.time+.13f));
        Check(!Reviewing,"inspection returned to rest");
    }

}
