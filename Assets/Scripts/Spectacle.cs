using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    class Jet {
        public Transform t;
        public Renderer r;
        public int col;
        public Vector3 v;
        public float end,born,radius,length,opacity=1;
        public bool live;
        public void Show(bool value){
            if(live==value)return;
            t.gameObject.SetActive(value);live=value;
        }
    }
    readonly List<Jet> beams=new List<Jet>(),smoke=new List<Jet>(),flashes=new List<Jet>(),rings=new List<Jet>();
    const float MuzzleDim=.4f;
    int nextBeam,nextSmoke,nextFlash,nextRing;
    GameObject[] cuffs=new GameObject[equipment.Length];
    Transform hand,energyBar,pack,spark,feedMesh;
    bool feedMoving,heardReloadSeat;
    Vector3 barOrigin,packOrigin;
    float previousYaw,previousPitch,leanLead,leanLift,sprintBlend;
    GameObject hold;
    GameObject glove,exhibition,avatar,wingman,flyer;
    Transform lArm,rArm,lh,rh,helm,showcaseKit;
    readonly List<Vector3> portraitCorners=new List<Vector3>(256);
    Bounds portraitCore,portraitExtent,portraitProjection;
    float portraitWidth;
    static readonly Quaternion portraitNeutral=Quaternion.Euler(7,-78,-5);
    readonly Transform[] rotors=new Transform[2],tails=new Transform[2];
    Mesh pulseMesh;
    float equipTime;
    int cuff=-1,showRole=-1,showSide=-1,gloveSide,showPrimary=-1;
    Material wrist;
    Jet AddEffect(string name,List<Jet> set,Mesh model,Material material){
        var go=Node(name,default,null,Effect);
        var item=new Jet{t=go.transform,r=RenderMesh(go,model,false,material)};
        go.SetActive(false);set.Add(item);return item;
    }
    void SetupFx(){
        BuildAsh();
        var view=new Batch();
        for(int i=0;i<60;i++){
            var rot=Y(i*6);
            view.Box(rot*V(0,0,1),V(.091f,.016f,.034f),Color.white,rot);
        }
        pulseMesh=view.Bake();
        for(int i=0;i<219;i++)AddEffect("粒子束",beams,cube,Mat("Jet"));
        for(int i=0;i<243;i++)AddEffect("方雾",smoke,cube,Mat("Jet"));
        for(int i=0;i<43;i++)AddEffect("极光",flashes,halo,Mat("Aura"));
        for(int i=0;i<57;i++)AddEffect("脉冲圈",rings,pulseMesh,Mat("Jet"));
    }
    void Beam(Vector3 a,Vector3 b,int c,float w,float life){
        var d=b-a;if(d.sqrMagnitude<.000021f)return;
        var q=beams[nextBeam++%beams.Count];q.Show(true);
        q.t.SetPositionAndRotation((a+b)*.5f,Quaternion.LookRotation(d));
        q.length=d.magnitude;q.t.localScale=V(w,w,q.length);
        q.col=c;q.born=Time.time;q.end=Time.time+life;q.radius=w;
        Tint(q.r,C(c,.971f));
    }
    void Lightning(Vector3 p){
        var a=p;
        for(int j=0;j<20;j++){
            Vector3 b=p+Up((j+1)*4.84f)+XZ(Random.Range(-3.76f,3.76f),Random.Range(-2.87f,2.77f));
            Beam(a,b,0xCCFCFF,.278f,.328f);Beam(a,b,0x4382FF,.616f,.253f);
            if(j%4==0)Beam(a,b+Random.insideUnitSphere*11,0x8FCFFF,.144f,.186f);
            a=b;
        }
        flash=.791f;Sound("storm",.45f);
    }
    void FlashAt(Vector3 p,float radius,int c){
        var f=flashes[nextFlash++%flashes.Count];f.Show(true);
        f.t.SetPositionAndRotation(p,cam.transform.rotation);
        f.t.localScale=Vector3.one*radius;f.opacity=1;f.end=Time.time+.241f;f.born=Time.time;f.col=c;f.radius=radius;
        Tint(f.r,C(c,.953f));
    }
    void SmallVehicleFlash(Vector3 p,bool air){
        var f=flashes[nextFlash++%flashes.Count];f.Show(true);
        f.t.SetPositionAndRotation(p,cam.transform.rotation);
        f.radius=air?.086f:.118f;f.opacity=.24f;f.col=0xF4B77E;
        f.t.localScale=Vector3.one*f.radius;f.born=Time.time;f.end=f.born+.034f;
        Tint(f.r,C(f.col,f.opacity));
    }
    void RingFX(Vector3 p,int c,float radius,float height,float life){
        var f=rings[nextRing++%rings.Count];f.Show(true);
        f.t.position=p;f.end=Time.time+life;f.born=Time.time;f.col=c;f.radius=radius;
        f.t.localScale=V(.036f,height,.036f);Tint(f.r,C(c,.88f));
    }
    void Cloud(Vector3 p,float radius,int count){
        if(Distance(cam.transform.position,p)>146)return;
        for(int i=0;i<count;i++){
            var q=smoke[nextSmoke++%smoke.Count];
            q.Show(true);
            var noise=Random.insideUnitSphere;
            noise.y=Abs(noise.y);
            q.t.SetPositionAndRotation(p+noise*radius*.38f,Random.rotation);
            q.v=noise*radius*Random.Range(.28f,.814f)+Up(.42f);
            q.born=Time.time;q.end=Time.time+Random.Range(.85f,2.539f);
            q.col=i%3==0?0x857964:i%2==0?0x5D6056:0x9D8F7B;
            q.radius=Random.Range(.41f,1.31f)*radius;
            q.t.localScale=Vector3.one*radius*.251f;
            Tint(q.r,C(q.col,.33f));
        }
    }
    static bool Fade(Jet q,float now,out float ratio){
        ratio=0;if(!q.live)return false;
        if(now>=q.end){q.Show(false);return false;}
        ratio=(q.end-now)/Max(.001f,q.end-q.born);return true;
    }
    readonly Vector4[] poolsFx=new Vector4[4];
    readonly Vector4[] hueFx=new Vector4[4];
    void EffectFrame(float dt){
        float now=Time.time;UpdateVisualShots(now);
        foreach(var q in beams)if(Fade(q,now,out float a)){
            float w=q.radius*(.53f+.47f*a);
            q.t.localScale=V(w,w,q.length);Tint(q.r,C(q.col,a*.87f));
        }
        foreach(var q in smoke)if(Fade(q,now,out float a)){
            q.t.position+=(q.v+V(.81f,.46f,.113f))*dt;
            q.t.localScale=Vector3.one*(q.radius*(1.16f-.92f*a));
            q.t.Rotate(8*dt,27*dt,6*dt);
            Tint(q.r,C(q.col,.34f*a*a));
        }
        foreach(var q in rings)if(Fade(q,now,out float a)){
            float r=q.radius*Max(.022f,1-a*a);
            q.t.localScale=V(r,Min(q.radius,11f),r);Tint(q.r,C(q.col,a*.81f));
        }
        var eye=cam.transform.position;var facing=cam.transform.rotation;
        for(int k=0;k<4;k++){poolsFx[k]=default;hueFx[k]=default;}
        foreach(var q in flashes)if(Fade(q,now,out float a)){
            var p=q.t.position;q.t.rotation=facing;
            float d=(eye-p).sqrMagnitude;
            float fade=Clamp01((d-.067f)/.5f);
            Tint(q.r,C(q.col,q.opacity*fade*Min(1,a*2)));
            if(d>56*56||q.radius<1.6f)continue;
            int k=0;float low=10000;
            for(int j=0;j<4;j++)if(hueFx[j].w<low){low=hueFx[j].w;k=j;}
            float f=a*q.radius/(13+Sqrt(d));
            if(f<=low)continue;
            poolsFx[k]=new Vector4(p.x,p.y,p.z,q.radius*.763f);
            var c=C(q.col);hueFx[k]=new Vector4(c.r*a,c.g*a,c.b*a,f);
        }
        Shader.SetGlobalVectorArray("FX_Spots",poolsFx);Shader.SetGlobalVectorArray("FX_Hues",hueFx);
        AshFrame(dt);
    }
    GameObject Sleeve(string id){
        var go=Make(id,default,0,cam.transform,Coat(side));
        foreach(var g in go.GetComponentsInChildren<Renderer>()){
            g.sharedMaterial=wrist;g.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            if(!vr)g.gameObject.layer=PersonalLayer;
        }
        go.SetActive(false);return go;
    }
    void SetupGloves(){
        gloveSide=side;wrist=new Material(vr?brick:Mat("Foreground67"));
        if(vr)wrist.renderQueue=2563;
        wrist.SetFloat("_Hand",1);
        for(int k=0;k<equipment.Length;k++)
            cuffs[k]=k==Knife&&blade67!=null?blade67.Instance(equipment[k],cam.transform,true,PersonalLayer):
                Sleeve(vr?equipment[k]:HandKitModel(k));
        if(vr){glove=Sleeve("LeadHand");hold=Sleeve("HoldHand");return;}
        // Keep the existing animation sockets. All visible hands now use
        // skinned fingers, including the frame in which equipment changes.
        glove=Node("Lead socket",default,cam.transform,PersonalLayer);
        hold=Node("Grip socket",default,cam.transform,PersonalLayer);
        glove.SetActive(false);hold.SetActive(false);
        BuildReloadGloves();
    }
    void HideGloves(){
        HideArmView();ShowToolSkin(false);HideBlade67();
        HideFirstBody();ResetViewReload();
        foreach(var o in cuffs)o.SetActive(false);
        glove.SetActive(false);hold.SetActive(false);
    }
    void SetGloves(){
        HideGloves();
        if(gloveSide!=side){
            foreach(var o in cuffs)Destroy(o);
            Destroy(glove);Destroy(hold);Destroy(wrist);if(tubeRoundMesh)Destroy(tubeRoundMesh);if(revolverRoundsMesh)Destroy(revolverRoundsMesh);SetupGloves();
        }
        cuff=CurrentViewItem;hand=cuffs[cuff].transform;
        energyBar=hand.Find("glint");pack=hand.Find("power");spark=hand.Find("spark");
        feedMesh=cuff<FirearmCount?hand.Find("reload67"):null;feedMoving=feedMesh!=null;heardReloadSeat=false;
        newFeed=cuff<FirearmCount?reserveFeeds[cuff]:null;
        boltView=hand.Find("bolt67");boltHome=JointOrigin(equipment[cuff],"bolt67");
        barOrigin=JointOrigin(equipment[cuff],"glint");packOrigin=JointOrigin(equipment[cuff],"power");
        previousYaw=yaw;previousPitch=pitch;leanLead=leanLift=0;
        equipTime=Time.time;sprintBlend=0;
    }
    static Vector3 JointOrigin(string id,string name){
        foreach(var j in models[id].joints)if(j.key==name)return j.Offset;
        return default;
    }
    void PoseGloves(float dt,float amount){
        if(cuff<0)return;
        if(active&&cuff!=CurrentViewItem)SetGloves();
        if(player.cable!=null&&!FirearmReady(player)){HideArmView();HideBlade67();ClimbingHands();PoseToolSkin();return;}
        if(ArmFrame(dt,amount))return;
        float bolt=BoltAnimation;
        BoltFilmSound(bolt);
        bool on=active&&!third&&Seat==null&&(!player.swimming||WaterKit(player.kit))&&!player.glide&&!GlassView;
        if(on&&!vr&&throwEnd>Time.time&&(cuff==Frag||cuff==Smoke)&&Characters!=null&&heroIndex>=0){
            if(hand.gameObject.activeSelf)hand.gameObject.SetActive(false);
            FingerView67();
            float follow=Clamp01(1-(throwEnd-Time.time)/.412f);
            bladeLeft67.FollowThrough(follow);bladeRight67.FollowThrough(follow);
            return;
        }
        if(hand.gameObject.activeSelf!=on){hand.gameObject.SetActive(on);glove.SetActive(on);hold.SetActive(on);}
        if(!on){ShowToolSkin(false);HideBlade67();if(bolt<=0)ResetViewReload();return;}
        if(cuff==Knife&&blade67!=null){PoseBlade67(dt,amount);return;}
        float start=throwEnd>Time.time?0:Clamp01(1-(Time.time-equipTime)*4.57f);
        float cycling=player.recharge<=0?0:Sin(PI*Clamp01((player.recharge-Time.time)/ReloadPeriod(player,cuff)));
        bool feeding=cuff<FirearmCount&&player.recharge>Time.time;
        float progress=feeding?ReloadFraction(player,cuff):0;
        ReloadPose film=feeding?FilmReload(cuff,progress):default;
        if(!vr)film=ViewReload(cuff,film,progress,feeding);
        float boltBrace=ReloadMotion67.BoltBrace(bolt),boltImpact=ReloadMotion67.BoltClack(bolt);
        float boltLift=ReloadMotion67.BoltLift(bolt),boltPull=ReloadMotion67.BoltTravel(bolt);
        if(boltView){
            boltView.localPosition=boltHome+V(.006f*boltLift,.015f*boltLift,-.121f*boltPull);
            boltView.localRotation=Quaternion.Euler(4*boltLift,-11*boltLift,-78*boltLift);
        }
        if(!feeding)heardReloadSeat=false;
        else if(!heardReloadSeat&&progress>=reloadArt[cuff].seat){
            heardReloadSeat=true;Sound("ready",.24f);
        }
        float propCycle=feeding?0:cycling;
        float focus=SmoothStep(0,1,zoom)*(1-cycling)*(1-.94f*boltLift);
        float swing=Sin(moveBob*.5f)*amount*(1-.83f*focus);
        float bob=Cos(moveBob)*amount*(1-.85f*focus);
        float weight=cuff==2?1.25f:cuff==4?.75f:1;
        float damp=1-Exp(-dt*12/weight);
        leanLead=Lerp(leanLead,Clamp(DeltaAngle(previousYaw,yaw)/Max(.001f,dt)*-.014f,-4,4),damp);
        leanLift=Lerp(leanLift,Clamp(DeltaAngle(previousPitch,pitch)/Max(.001f,dt)*.015f,-3,3),damp);
        previousYaw=yaw;previousPitch=pitch;
        sprintBlend=MoveTowards(sprintBlend,player.sprinting&&blow<.07f&&!aiming?1:0,dt*6.79f);
        float run=SmoothStep(0,1,sprintBlend);
        float f=1-focus;
        float breath=Sin(Time.time*1.891f)*.0032f*f;
        Vector3 rest=V(cuff==4?.138f:.174f,cuff==2?-.193f:-.177f,cuff==4?.355f:.438f);
        if(Compact(cuff))rest=V(.158f,-.176f,.386f);
        if(cuff==Satchel)rest=V(.119f,-.231f,.516f);
        if(cuff==Pads)rest=V(.116f,-.174f,.463f);
        if(!vr&&(cuff==Rover||cuff==ScoutToy))rest=V(.121f,-.275f,.466f);
        if(cuff==Rocket||cuff==1)rest=V(.201f,-.201f,.465f);
        if(player.swimming)rest+=V(.027f,-.034f,.047f);
        var aim=V(0,cuff==4?-.092f:cuff==11?-.117f:-.155f,cuff==4?.299f:.323f);
        float hop=Clamp(player.vy*.0023f,-.027f,.022f)*f;
        Vector3 sway=V(swing*.025f+leanLead*.0024f*f,bob*.013f+breath-hop,.009f*bob);
        Vector3 offset=V(.054f,-.036f,-.034f)*propCycle+film.offset+V(-.04f,-.462f,-.08f)*start;
        Vector3 sprint=V(-.012f,-.039f-.029f*Cos(moveBob),-.034f)*run;
        float kick=blow*(.71f+.29f*f);
        hand.localPosition=Vector3.Lerp(rest,aim,focus)+offset+sway+sprint+V(.0012f,.0095f,-.051f)*kick;
        float angleX=(-4.8f+leanLift)*f+start*39-19*propCycle-3.41f*kick-1.6f*swing+run*12;
        float angleY=(-8+leanLead)*f-17*propCycle-34*run;
        float angleZ=(-4.3f+2*swing+leanLead*.78f)*f-39*propCycle+run*(14+swing*5);
        if(!vr&&(cuff==Rover||cuff==ScoutToy)){angleX-=24;angleY+=2;}
        var itemPosition=hand.localPosition;
        if(bolt>0)itemPosition+=V(.025f,-.037f,-.016f)*boltBrace+
            V(-.012f,.011f,-.036f)*boltPull+V(.009f,-.019f,-.025f)*boltImpact;
        var itemRotation=Quaternion.Euler(V(angleX,angleY,angleZ)+film.turn+V(-11,-17,23)*boltBrace+V(8,3,-9)*boltImpact);
        AnimateFirstPerson(cuff,ref itemPosition,ref itemRotation);
        hand.localPosition=itemPosition;hand.localRotation=itemRotation;hand.localScale=Vector3.one;
        if(energyBar){
            energyBar.localPosition=barOrigin-Up(cycling*.033f);
            energyBar.localScale=V(1,1,Clamp((float)player.Remaining/Max(1,allocations[player.role]),.14f,1));
        }
        if(pack){
            pack.localPosition=packOrigin+V(.014f,-.15f,-.028f)*cycling;
            pack.localRotation=Quaternion.Euler(12*cycling,0,9*cycling);
        }
        if(vr&&feedMesh&&(feeding||feedMoving)){PoseFeed(feedMesh,cuff,film);feedMoving=feeding;}
        if(spark)spark.localScale=Vector3.one*(1+2.85f*blow);
        if(vr)PicoHand(cycling,start,kick);
        Grasp(cuff,cycling,feeding,film,boltLift,boltPull,progress,boltBrace);
        if(player.cable!=null&&player.recharge<=0)ClimbingHands(true);
        PoseToolSkin();
    }
    static void FindGrip(Transform arm,Transform fore,Vector3 target,int side){
        // Two-bone pose in the body frame. Keep the elbow on the character's own side.
        Vector3 origin=arm.localPosition;
        Vector3 diff=target-origin;
        float reach=Clamp(diff.magnitude,.101f,.588f);
        var unit=diff.normalized;
        float along=(.292f*.292f-.307f*.307f+reach*reach)/Max(.001f,2*reach);
        float away=Sqrt(Max(0,.292f*.292f-along*along));
        var normal=Vector3.ProjectOnPlane(V(side*.62f,-1,-.38f),unit).normalized;
        var mid=unit*along+normal*away;
        arm.localRotation=Quaternion.FromToRotation(fore.localPosition,mid);
        fore.localRotation=Quaternion.Inverse(arm.localRotation)*Quaternion.FromToRotation(Vector3.down,diff-mid);
    }
    static void Grip(Transform gear,Transform l,Transform left,Transform r,Transform right,bool compact){
        Vector3 aim=gear.localPosition;Quaternion q=gear.localRotation;
        FindGrip(l,left,aim+q*(compact?V(-.045f,-.086f,.063f):V(-.051f,-.052f,.288f)),-1);
        FindGrip(r,right,aim+q*V(.021f,-.084f,-.045f),1);
    }
    // The lobby has its own copy of the weapon. Measure renderer OBBs in
    // that copy's local coordinates, never change shared meshes or hit sizes.
    void MeasureWeaponPortrait(){
        portraitCorners.Clear();
        Bounds full=default,body=default,projection=default,front=default;
        bool any=false,core=false;
        var space=showcaseKit.worldToLocalMatrix;
        foreach(var r in showcaseKit.GetComponentsInChildren<Renderer>()){
            if(!r.enabled||r.forceRenderingOff)continue;
            var b=r.localBounds;
            if(b.size.sqrMagnitude<.000001f)continue;
            bool accessory=false;
            for(var node=r.transform;node!=showcaseKit;node=node.parent)
                if(node.name=="Sight"){accessory=true;break;}
            var matrix=space*r.localToWorldMatrix;
            for(int n=0;n<8;n++){
                var vertex=b.center+Vector3.Scale(b.extents,V((n&1)==0?-1:1,(n&2)==0?-1:1,(n&4)==0?-1:1));
                var p=matrix.MultiplyPoint3x4(vertex);
                if(float.IsNaN(p.x+p.y+p.z)||float.IsInfinity(p.x+p.y+p.z))continue;
                // Framing is relative to the camera, including the title
                // character's usual yaw. Hands use points in local rifle space.
                var q=Y(196.5f)*portraitNeutral*p;
                portraitCorners.Add(p);
                if(!any){full=new Bounds(p,default);projection=new Bounds(q,default);any=true;}
                else {full.Encapsulate(p);projection.Encapsulate(q);}
                if(accessory)continue;
                if(!core){body=new Bounds(p,default);front=new Bounds(q,default);core=true;}
                else{body.Encapsulate(p);front.Encapsulate(q);}
            }
        }
        portraitExtent=full;
        portraitCore=core?body:full;
        portraitProjection=projection;
        portraitWidth=core?front.size.x:projection.size.x;
    }
    void PoseWeaponPortrait(float t){
        if(vr||portraitCorners.Count==0){
            showcaseKit.localPosition=V(.112f,1.267f+.012f*Sin(t*2.35f),.335f);
            showcaseKit.localRotation=Quaternion.Euler(13+1.58f*Sin(t*2),-72+2*Cos(t*1.25f),-5);
            Grip(showcaseKit,lArm,lh,rArm,rh,false);
            return;
        }
        bool compact=Compact(showPrimary);
        var r=portraitNeutral*Quaternion.Euler(.92f*Sin(t*1.8f),1.21f*Cos(t*1.26f),0);
        float size=WeaponPortrait67.Scale(portraitWidth,portraitProjection.size.x,portraitProjection.size.y,cam.aspect,compact);
        var anchor=V(.091f,1.345f+.009f*Sin(t*2.2f),compact?.492f:.454f);
        var eye=cam.transform;
        var screenAnchor=eye.InverseTransformPoint(avatar.transform.TransformPoint(anchor));
        var screenRotation=Quaternion.Inverse(eye.rotation)*avatar.transform.rotation*r;
        float range=Tan(cam.fieldOfView*.5f*Deg2Rad),wide=range*cam.aspect;
        for(int i=0;i<8;i++){
            var b=portraitExtent;
            var corner=b.center+Vector3.Scale(b.extents,V((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1));
            var step=screenRotation*(corner-portraitCore.center);
            size=WeaponPortrait67.LimitProjection(size,screenAnchor.x,screenAnchor.z,step.x,step.z,-.25f*wide,.934f*wide);
            size=WeaponPortrait67.LimitProjection(size,screenAnchor.y,screenAnchor.z,step.y,step.z,-.45f*range,.620f*range);
        }
        showcaseKit.localScale=Vector3.one*size;
        showcaseKit.localRotation=r;
        showcaseKit.localPosition=anchor-r*(portraitCore.center*size);
        // Keep knuckles beside/below the receiver rather than in its centre.
        // The independent menu copy uses smaller foreguards; gameplay is untouched.
        lh.localScale=rh.localScale=Vector3.one*.79f;
        Vector3 GripAt(bool offHand){
            float length=portraitCore.size.z;
            float tip=Lerp(portraitCore.min.z,portraitCore.max.z,WeaponPortrait67.GripFraction(offHand,compact));
            return anchor+r*V((offHand?-.093f:.064f),
                (offHand?-.097f:-.134f)-Min(.031f,portraitExtent.size.y*size*.057f),
                length>.01f?(tip-portraitCore.center.z)*size:0);
        }
        FindGrip(lArm,lh,GripAt(true),-1);FindGrip(rArm,rh,GripAt(false),1);
    }
    void Showcase(){
        exhibition=Node("序幕 · 67");
        flyer=Make("Cyclone",default,0,exhibition.transform,0);
        wingman=Make("Cyclone",default,0,exhibition.transform,0);
        for(int i=0;i<2;i++){
            var body=(i==0?flyer:wingman).transform;
            rotors[i]=body.Find("rotorMain");tails[i]=body.Find("tailFan");
        }
        PreviewSoldier();
    }
    void PreviewSoldier(){
        if(showRole==selected&&showSide==side&&showPrimary==picks[selected])return;
        showPrimary=picks[selected];
        if(avatar){avatar.SetActive(false);Destroy(avatar);}
        showRole=selected;showSide=side;
        avatar=Make(bodies[selected],default,0,exhibition.transform,Coat(side));
        var t=avatar.transform;helm=t.Find("head");lArm=t.Find("armL");rArm=t.Find("armR");lh=t.Find("foreL");rh=t.Find("foreR");
        lh.SetParent(lArm,true);rh.SetParent(rArm,true);
        showcaseKit=WeaponDisplay(showPrimary,t,Coat(side),true);
        if(!vr)MeasureWeaponPortrait();
        var lighting=new MaterialPropertyBlock();lighting.SetFloat("_Portrait",1f);
        foreach(var g in t.GetComponentsInChildren<Renderer>()){
            g.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            g.SetPropertyBlock(lighting);
        }
    }
    void MenuCamera(bool pose=true){
        float t=menuAge;
        var origin=(arena==0?V(-36,13,-73):V(-43,12,-14))+V(Sin(t*.17f)*3.3f,Sin(t*.219f)*1.12f,Sin(t*.13f)*2.1f);
        cam.transform.position=origin;cam.transform.LookAt(arena==0?V(-78,9,20):V(56,15,4));
        cam.fieldOfView=47;
        var q=cam.transform.rotation;
        PreviewSoldier();
        var tform=avatar.transform;
        tform.position=cam.ViewportToWorldPoint(new Vector3(vr?.715f:WeaponPortrait67.AnchorX(cam.aspect),-.169f,2.069f));
        tform.rotation=Y(cam.transform.eulerAngles.y+196.5f+Sin(t*.45f)*2.1f);
        if(pose)PoseDisplay(0);
        float offset=Repeat(t*3.94f,154)-77;
        flyer.transform.position=origin+q*V(offset,12.363f+Sin(t*.48f),46+Cos(t*.21f)*5);
        flyer.transform.rotation=q*Quaternion.Euler(2,106,-10);
        wingman.transform.position=origin+q*V(offset-21,18.3f+Cos(t*.44f),59.7f);
        wingman.transform.rotation=q*Quaternion.Euler(-3,107,-8);
    }
    void PoseDisplay(float dt){
        if(!avatar||!exhibition.activeSelf)return;
        PreviewSoldier();
        float t=menuAge;
        helm.localRotation=Quaternion.Euler(1+Sin(t*1.41f)*2.4f,17.1f+7.13f*Sin(t*.583f),-1.6f);
        PoseWeaponPortrait(t);
        for(int i=0;i<2;i++){
            if(rotors[i])rotors[i].Rotate(0,911*dt,0);
            if(tails[i])tails[i].Rotate(-1352*dt,0,0);
        }
    }
}
