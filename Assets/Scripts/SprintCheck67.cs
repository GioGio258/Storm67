using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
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
        Teleport(a,site+Up(4.5f));a.vy=-11.5f;
        yield return new WaitForSeconds(.74f);
        Check(normalLandingVoices==heard+1,"ordinary hard landing still plays once");
        Check(a.legBlend.Slide<.06f&&a.legBlend.Air<.16f,"leg pose recovers toward standing after slide and landing");
        Destroy(floor);
    }
}
