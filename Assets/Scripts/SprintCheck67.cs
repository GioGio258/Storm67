using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    void CheckFootContacts67(Unit a,string label){
        // Test full stride cycles against real collision geometry at the
        // current yaw, without moving the player or altering combat hitboxes.
        var body=Y(yaw);
        var left=personalLeft;var right=personalRight;
        var blend=a.legBlend;float phase=a.legCycle;
        var direction=a.legDir;bool stride=haveStride;
        var obstacle=Node("Contact sample",a.Pos,null,RoadLayer);
        obstacle.transform.rotation=body;
        a.legBlend=new LegBlend67{Speed=8.25f,Travel=1,Grounded=true};
        a.legDir=body*Vector3.forward;
        var box=Solid(obstacle,V(0,.76f,.493f),V(2,1.52f,.2f));
        Physics.SyncTransforms();
        float tip=0,free=1,stair=0,trail=0;
        for(int k=0;k<64;k++){
            a.legCycle=k/64f;PersonalStride67(a,1f/90);
            foreach(var leg in new[]{personalLeft,personalRight})
                tip=Max(tip,leg.ankle.z+leg.shape.Extent(Quaternion.Inverse(leg.boot)*Vector3.forward));
            free=Min(free,personalRight.ankle.x-personalLeft.ankle.x);
        }
        Check(tip<=.395f&&free>.14f,label+" toes stop at wall and remain separate");
        // Inspect the final deformed vertices as well as the two-bone target.
        // A bad skin weight can pass joint-space checks while the boot tears.
        var proxy=new Mesh();
        var samples=new System.Collections.Generic.List<Vector3>();
        float furthest=-5,lowest=10,deformError=0;
        string worst="";
        float ground=a.Pos.y;
        if(Physics.Raycast(a.Pos+Up(.27f),Vector3.down,out var floorContact,.48f,Scenery,QueryTriggerInteraction.Ignore))
            ground=floorContact.point.y;
        int tested=0;
        void ContactMesh(Mesh mesh,Transform renderer,SkinnedMeshRenderer actor=null){
            mesh.GetVertices(samples);
            int worstIndex=-1;
            for(int i=0;i<samples.Count;i++){
                // In Unity 2022 the baked snapshot includes the scale of
                // the parent rig. Verify against the actual bone transforms.
                var vertex=actor?renderer.position+renderer.rotation*samples[i]:renderer.TransformPoint(samples[i]);
                Vector3 at=Quaternion.Inverse(body)*(vertex-a.Pos);
                if(at.y>1.02f)continue;
                lowest=Min(lowest,a.Pos.y-ground+at.y);
                if(at.z>furthest) {
                    furthest=at.z;worstIndex=i;
                    if(at.z>.391f)worst=$"mesh={renderer.name} at={at} phase={a.legCycle:F3} slide={a.legBlend.Slide:F2} crouch={a.legBlend.Crouch:F2} L={personalLeft.knee},{personalLeft.ankle} R={personalRight.knee},{personalRight.ankle}";
                }
                tested++;
            }
            if(worstIndex>=0&&actor){
                var source=actor.sharedMesh;
                var v=source.vertices[worstIndex];
                var skin=source.boneWeights[worstIndex];var nodes=actor.bones;var bind=source.bindposes;
                Vector3 Place(int b)=>Quaternion.Inverse(body)*(nodes[b].TransformPoint(bind[b].MultiplyPoint3x4(v))-a.Pos);
                Vector3 manual=Place(skin.boneIndex0)*skin.weight0+Place(skin.boneIndex1)*skin.weight1+
                    Place(skin.boneIndex2)*skin.weight2+Place(skin.boneIndex3)*skin.weight3;
                var baked=Quaternion.Inverse(body)*(renderer.position+renderer.rotation*samples[worstIndex]-a.Pos);
                deformError=Max(deformError,Vector3.Distance(manual,baked));
            }
        }
        var slideDir=a.legSlideDir;
        a.legSlideDir=a.legDir;
        for(int frame=0;frame<36;frame++){
            if(frame==12)a.legBlend=new LegBlend67{Speed=2.75f,Crouch=1,Travel=1,Grounded=true};
            if(frame==24)a.legBlend=new LegBlend67{Speed=7.4f,Crouch=1,Slide=1,Grounded=true};
            a.legCycle=frame%12/12f;
            UpdateFirstBody(a,1f/60);
            foreach(var skin in travelBody.GetComponentsInChildren<SkinnedMeshRenderer>()){
                skin.BakeMesh(proxy,false);ContactMesh(proxy,skin.transform,skin);
            }
        }
        a.legSlideDir=slideDir;
        a.legBlend=new LegBlend67{Speed=8.25f,Travel=1,Grounded=true};
        Destroy(proxy);
        Debug.Log($"S67_SKIN {label} sampled={tested} heelAboveFloor={lowest:F3} wallGap={.393f-furthest:F3} poseError={deformError:F5} {worst}");
        Check(tested>100&&deformError<.003f&&furthest<=.396f&&lowest>=-.01f,label+" final rendered feet clear the ground and wall");
        box.center=V(-.215f,.095f,.48f);box.size=V(.405f,.19f,.39f);
        Physics.SyncTransforms();
        for(int k=0;k<64;k++){
            a.legCycle=k/64f;PersonalStride67(a,1f/90);
            if(personalLeft.ankle.z>.18f)stair=Max(stair,personalLeft.ankle.y-personalLeft.sole);
            trail=Max(trail,Abs(personalRight.floor));
        }
        Check(stair>.166f&&trail<.028f,label+" raised tread lifts only the supported boot");
        Debug.Log($"S67_FOOT {label} front={personalLeft.shape.front:F3} heel={personalLeft.shape.back:F3} sole={personalLeft.shape.sole:F3} toe={tip:F3} gap={free:F3} step={stair:F3} trailing={trail:F3}");
        obstacle.SetActive(false);Destroy(obstacle);Physics.SyncTransforms();
        personalLeft=left;personalRight=right;a.legBlend=blend;a.legDir=direction;a.legCycle=phase;haveStride=stride;
    }
    // -s67-sprint -legviews runs the actual controller and first-person camera.
    IEnumerator PersonalViews67(){
        QuietTest();
        var site=TestRoad(5)+Up(5);
        var floor=Node("Foot contact plane",site-Up(.18f),null,RoadLayer);
        Solid(floor,default,V(100,.36f,14));
        var mat=new Batch();
        for(int k=-49;k<50;k++)for(int r=-5;r<6;r++)
            mat.B(k,-.077f,r,.991f,.154f,.991f,(k+r)%2==0?0x717978:0x949A95);
        var surface=mat.Place("Surface",site);
        Physics.SyncTransforms();
        int n=Characters?.players.Length??0;
        Check(n>0&&(!Command("-expectbody")||SourceActors67),"first-person actor archive");
        for(int i=0;i<n;i++){
            ChooseLocalPlayer(i);
            yield return Dress(0,site+Up(.04f),site+V(18,1.65f,0));
            var a=player;
            third=false;autoView=false;pitch=82;
            yield return new WaitForSeconds(.34f);
            string label="Steps"+i;
            yield return Snap(label+"Stand",false,960,540);
            Check(skinLinks!=null&&ShowingBody67&&!a.rig.gameObject.activeSelf&&
                !hold.GetComponentInChildren<Renderer>(true)&&!glove.GetComponentInChildren<Renderer>(true)&&
                travelBody.GetComponentsInChildren<MeshFilter>().Length==0,label+" skinned body only");
            if(SourceActors67){
                var meshes=travelBody.GetComponentsInChildren<SkinnedMeshRenderer>();
                Check(System.Array.Exists(meshes,m=>m.sharedMesh.bounds.max.y*skinScale>1.05f)&&
                    System.Array.TrueForAll(meshes,m=>m.sharedMesh.name.StartsWith("Garment/"+Characters.actor+"/")),
                    label+" imported waist and clothing");
            }
            CheckFootContacts67(a,label);
            float sole=0,reach=0,hipClear=5,spread=5,lift=0;
            int samples=0,frames=0;
            testForward=true;testMove=XZ(1,0);testShift=true;HumanControl(1f/60);testShift=false;
            yield return new WaitForSeconds(.46f);
            float stop=Time.time+1.03f;
            while(Time.time<stop){
                yield return new WaitForEndOfFrame();
                foreach(var leg in new[]{personalLeft,personalRight}){
                    float above=leg.ankle.y-leg.sole;
                    sole=Min(sole,above);
                    lift=Max(lift,above);
                    reach=Max(reach,Abs((leg.knee-leg.hip).magnitude-leg.upper),Abs((leg.ankle-leg.knee).magnitude-leg.lower));
                    hipClear=Min(hipClear,cam.transform.position.y-a.Pos.y-leg.hip.y);
                }
                samples++;
                spread=Min(spread,personalRight.ankle.x-personalLeft.ankle.x);
                if(frames<4&&Time.time>=stop-1+frames*.17f){
                    yield return Snap(label+"Run"+frames,false,960,540);
                    frames++;
                }
            }
            Debug.Log($"S67_LEGS {label} stride={samples} low={sole:F3} lift={lift:F3} separation={spread:F3} lengthError={reach:F5} clearance={hipClear:F3}");
            Check(a.sprinting&&lift>.071f&&sole>-.024f&&reach<.001f&&spread>.14f&&hipClear>.55f,
                label+" both boots clear and limb lengths stable while sprinting");
            testCrouch=true;HumanControl(1f/60);testCrouch=false;
            yield return new WaitForSeconds(.20f);
            yield return Snap(label+"Slide",false,960,540);
            testForward=false;testMove=default;
            yield return new WaitForSeconds(.75f);
            if(!a.duck){testCrouch=true;HumanControl(1f/60);testCrouch=false;}
            yield return new WaitForSeconds(.36f);
            yield return Snap(label+"Low",false,960,540);
            Check(a.duck&&personalLeft.hip.y<.7f&&personalRight.hip.y<.7f,label+" low stance");
            testCrouch=true;HumanControl(1f/60);testCrouch=false;
            yield return new WaitForSeconds(.36f);
            testJump=true;HumanControl(1f/60);testJump=false;
            yield return new WaitForSeconds(.26f);
            yield return Snap(label+"Air",false,960,540);
            yield return new WaitForSeconds(.8f);
        }
        Destroy(surface);Destroy(floor);
    }
    // A continuous first-person run on an actual road, including the transition
    // from the skyline to the feet. Each take uses the live movement controller.
    IEnumerator FieldViews67(){
        QuietTest();third=false;autoView=false;
        Time.captureDeltaTime=1f/30;
        WeatherChange(0,true);
        Check(Characters!=null&&(!Command("-expectbody")||SourceActors67),"selected field models");
        if(Characters==null)yield break;
        for(int i=0;i<Characters.players.Length;i++){
            ChooseLocalPlayer(i);
            var at=TestRoad(1,.06f);
            yield return Dress(0,at,at+V(26,1.66f,0));
            equipTime=Time.time-1;player.invulnerable=Time.time+12;
            int visible=0,running=0;bool slid=false;
            for(int k=0;k<120;k++){
                float down=SmoothStep(0,1,(k-7)/24f)*(1-SmoothStep(0,1,(k-95)/22f));
                pitch=Lerp(7,81,down);
                testForward=k>=10&&k<87;
                testMove=testForward?XZ(1,0):default;
                testShift=k==35;testCrouch=(i%2==0&&k==79);
                testJump=i%2==1&&k==70;
                yield return Snap("Gait"+(i*120+k).ToString("0000"),false,1280,720);
                if(ShowingBody67&&!player.rig.gameObject.activeSelf)visible++;
                if(player.sprinting)running++;
                if(player.legBlend.Slide>.55f)slid=true;
            }
            testJump=testCrouch=testShift=testForward=false;testMove=default;
            Debug.Log($"S67_GAIT {Characters.actor} visible={visible} run={running} slide={slid} travel={Distance(at,player.Pos):F1}");
            Check(visible>65&&running>18&&player.Live&&Distance(at,player.Pos)>9&&(i%2!=0||slid),
                "road travel with animated model "+i);
        }
    }
    IEnumerator SprintTrial(){
        QuietTest();
        var site=TestRoad(5)+Up(4);
        var floor=Node("Sprint test floor",site-Up(.18f),null,RoadLayer);
        Solid(floor,default,V(84,.36f,10));
        Physics.SyncTransforms();
        yield return Dress(0,site+Up(.035f),site+V(18,1.65f,0));
        var a=player;
        Check(a.footL&&a.footR&&a.footL.parent==a.shinL&&a.footR.parent==a.shinR,"new ankle joints use the live body geometry");
        Pose(a,0,true);
        Check(Abs(a.footL.position.y-a.Pos.y-.155f)<.08f&&Abs(a.footR.position.y-a.Pos.y-.155f)<.08f,
            "both upright soles are level and near the floor");
        const float dt=1f/32f;
        testCrouch=true;HumanControl(dt);testCrouch=false;
        Check(a.duck&&a.slideUntil<=Time.time,"crouch while idle does not slide");
        yield return new WaitForSeconds(.35f);Pose(a,0,true);
        Check(a.rig.localPosition.y<-.23f&&Abs(a.footL.position.y-a.Pos.y-.155f)<.10f,"crouch lowers the hips without lifting the boot");
        testCrouch=true;HumanControl(dt);testCrouch=false;
        testForward=true;testMove=XZ(1,0);
        testBackMouse=true;HumanControl(dt);testBackMouse=false;
        yield return new WaitForSeconds(.38f);
        Check(a.sprinting&&footSprint.On&&a.speed>SprintSlide67.MinimumSpeed,"one side button press persists while W remains down");
        float x=a.Pos.x;
        testCrouch=true;HumanControl(dt);testCrouch=false;
        Check(a.duck&&a.slideUntil>Time.time&&!a.sprinting,"running crouch enters a finite slide");
        yield return new WaitForSeconds(.15f);
        Check(a.Pos.x-x>1&&a.slideUntil>Time.time,"slide uses the grounded movement controller");
        Pose(a,0,true);
        Check(Vector3.Dot(a.footR.position-a.rig.position,a.go.transform.forward)>.21f&&
            Abs(a.footR.position.y-a.Pos.y-.155f)<.14f,"slide projects the leading boot along the floor");
        var wall=Node("Slide test obstacle",V(a.Pos.x+1,site.y+1,a.Pos.z));
        Solid(wall,default,V(.24f,3,8));
        Physics.SyncTransforms();
        yield return new WaitForSeconds(.17f);
        Check(a.slideUntil<=Time.time&&a.Pos.x<wall.transform.position.x,"wall cancels slide without crossing it");
        Destroy(wall);
        testForward=false;testMove=default;HumanControl(dt);
        Check(!footSprint.On&&!a.sprinting,"releasing W clears the sprint latch");
        testCrouch=true;HumanControl(dt);testCrouch=false;
        testForward=true;testMove=XZ(1,0);HumanControl(dt);
        Check(!a.sprinting,"pressing W again does not re-arm the latch");
        testShift=true;HumanControl(dt);testShift=false;
        Check(a.sprinting&&footSprint.On,"Shift can arm a new run using the same latch");
        yield return new WaitForSeconds(.12f);
        Check(a.sprinting&&footSprint.On,"releasing Shift while holding W does not stop the run");
        testForward=false;testMove=default;HumanControl(dt);
        Check(!a.sprinting&&!footSprint.On,"releasing W also clears a Shift-initiated run");
        testForward=true;testMove=XZ(1,0);testShift=testBackMouse=true;
        HumanControl(dt);testShift=testBackMouse=false;
        Check(a.sprinting&&footSprint.On,"pressing both run inputs only arms one run");
        yield return new WaitForSeconds(.19f);
        Check(a.speed>=SprintSlide67.MinimumSpeed,"built up sprint speed before jumping");
        testJump=true;HumanControl(dt);testJump=false;
        Check(a.vy>0&&jumpSlide.Armed,"actual sprint takeoff opens air buffer");
        testCrouch=true;HumanControl(dt);testCrouch=false;
        Check(a.slideUntil<=Time.time&&!a.duck,"pressing crouch midair defers the slide");
        float deadline=Time.time+1.6f;
        while(a.slideUntil<=Time.time&&Time.time<deadline)yield return null;
        Check(a.slideUntil>Time.time&&a.duck&&!jumpSlide.Armed,"landing consumes the crouch once through HumanControl");
        Pause();
        Check(!footSprint.On&&!a.sprinting,"pause clears the foot sprint");
        Resume();
        testForward=false;testMove=default;
        int heard=normalLandingVoices;
        Teleport(a,site+Up(4.5f));
        // Update cached isGrounded after the scripted teleport, before the drop.
        a.cc.Move(Up(-.025f));a.vy=-11.5f;
        yield return new WaitForSeconds(.74f);
        Check(normalLandingVoices==heard+1,"ordinary hard landing still plays once");
        Check(a.legBlend.Slide<.06f&&a.legBlend.Air<.16f,"leg pose recovers toward standing after slide and landing");
        Destroy(floor);
    }
}
