using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline {
    Transform travelBody,toolBody;
    ArmFilm67 travelFilm,toolFilm;
    readonly Dictionary<string,Transform> travelBones=new Dictionary<string,Transform>();
    readonly Dictionary<string,(Vector3 p,Quaternion q)> travelRest=new Dictionary<string,(Vector3 p,Quaternion q)>();
    readonly Dictionary<string,(Vector3 p,Quaternion q)> travelRaw=new Dictionary<string,(Vector3 p,Quaternion q)>();
    readonly Dictionary<string,Transform> toolBones=new Dictionary<string,Transform>();
    int heroIndex=-1;
    float travelSettle,travelSlide;
    bool travelCalibrated,travelMoving,travelRunning,travelAir,travelSliding,travelCrouch;
    int travelHeading;
    Vector3 travelCentre;
    Renderer[] stockHands;
    bool usingToolSkin;
    void WarmLocalWalker(){
        if(armLib!=null&&heroIndex<0)ChooseLocalPlayer(exam?0:Random.Range(0,armLib.players.Length));
    }
    void ResetLocalActor(){
        HideArmView();HideFirstBody();ShowToolSkin(false);
        foreach(var view in armViews.Values)Destroy(view.root.gameObject);
        armViews.Clear();invalidViews.Clear();
        if(travelBody)Destroy(travelBody.gameObject);
        if(toolBody)Destroy(toolBody.gameObject);
        travelBody=toolBody=null;
        travelCalibrated=travelMoving=travelRunning=travelAir=travelSliding=travelCrouch=false;
        travelHeading=0;travelSettle=travelSlide=0;
        travelBones.Clear();travelRest.Clear();travelRaw.Clear();toolBones.Clear();
        heroIndex=-1;
    }
    void ChooseLocalPlayer(int index){
        if(armLib==null||heroIndex==index)return;
        ResetLocalActor();
        heroIndex=index;armLib.actor=armLib.players[index];
        Debug.Log("S67_LOCAL_PLAYER "+index);
    }
    bool TravelView(Unit a,float dt){
        if(armLib==null||heroIndex<0)return false;
        if(!travelBody){
            travelBody=ArmLibrary67.Node("First-person legs",null);
            travelBody.gameObject.layer=PersonalLayer;
            travelFilm=new ArmFilm67(armLib,"Travel",travelBody,travelBones,false);
            armLib.Model("Legs"+armLib.actor,travelBody,travelBones,false,skinRest:travelRest);
            var skinProps=new MaterialPropertyBlock();
            foreach(var r in travelBody.GetComponentsInChildren<Renderer>(true)){
                r.GetPropertyBlock(skinProps);skinProps.SetFloat("_LowerBody67",1);r.SetPropertyBlock(skinProps);
            }
        }
        if(!travelBody.gameObject.activeSelf)travelBody.gameObject.SetActive(true);
        var blend=a.legBlend;
        Vector3 dir=Quaternion.Inverse(Y(yaw))*a.legDir;
        travelAir=blend.Air>(travelAir?.21f:.29f)&&!blend.Grounded||travelAir&&blend.Air>.37f;
        travelSliding=blend.Slide>(travelSliding?.24f:.30f);
        travelMoving=blend.Speed>(travelMoving?.22f:.48f);
        travelRunning=a.sprinting&&blend.Speed>(travelRunning?5.1f:6.05f);
        travelCrouch=blend.Crouch>(travelCrouch?.29f:.49f);
        if(Abs(dir.x)>Abs(dir.z)+.19f)travelHeading=dir.x<0?-2:2;
        else if(Abs(dir.z)>Abs(dir.x)+.19f)travelHeading=dir.z<0?-1:0;
        // The imported running-crouch film contains a high single-leg lift.
        // A low stance solve stays on the ground in both idle and moving crouch.
        bool pelvicCrouch=!travelSliding&&!travelAir&&travelCrouch;
        string clip=travelAir?"原地跳跃":travelSliding?"蹲跑":pelvicCrouch||!travelMoving?null:travelRunning?"冲刺":
            travelHeading==-2?"向左侧移":travelHeading==2?"向右侧移":travelHeading<0?"后退":"前行";
        bool loop=!travelAir&&!travelSliding&&!pelvicCrouch&&travelMoving;
        float phase=travelAir?Clamp01(.48f-a.vy*.037f):travelSliding?.27f:loop?a.legCycle:.25f;
        travelFilm.Travel(travelSliding?"slide":pelvicCrouch?"ground-crouch":clip??"idle",clip,phase,dt,loop);
        float crouch=LegMotion67.Soft(blend.Crouch)*(1-LegMotion67.Soft(blend.Slide))*(1-LegMotion67.Soft(blend.Air));
        RetargetTravel();
        if(crouch>.001f)CrouchImportedLegs(a,dir,crouch);
        var left=TravelJoint("左","足首");var right=TravelJoint("右","足首");
        var pelvis=TravelJoint("","下半身");
        if(!left||!right||!pelvis){travelBody.gameObject.SetActive(false);return false;}
        float bottom=Min(left.localPosition.y,right.localPosition.y);
        float restBottom=Min(HomeTravel(left).y,HomeTravel(right).y);
        var centre=pelvis.localPosition;
        var rotation=Y(yaw);
        float height=Clamp(armLib.Height(armLib.actor),1.36f,1.72f),scale=1.65f/height;
        if(!travelCalibrated){
            travelCentre=centre;travelSettle=0;travelSlide=0;travelCalibrated=true;
        }
        travelCentre=Vector3.Lerp(travelCentre,centre,1-Exp(-dt*13));
        // The rig root follows the player, not the lowest ankle on every frame.
        // Make only a small ground correction, leaving swing and jump poses intact.
        float contactCorrection=(1-blend.Air)*Clamp(restBottom-bottom,-.065f,.065f);
        travelSettle=LegMotion67.Damp(travelSettle,contactCorrection,dt,13);
        travelSlide=LegMotion67.Soft(blend.Slide);
        // Translate the whole body for framing: do not distort adjacent skin
        // influences independently, which exposed triangular thigh interiors.
        float back=LegMotion67.LocalCrouchBack(pitch,crouch);
        travelBody.localScale=Vector3.one*scale;
        travelBody.SetPositionAndRotation(a.Pos+rotation*V(-travelCentre.x*scale,
            .094f+(travelSettle-restBottom)*scale,-back-travelCentre.z*scale+.076f*travelSlide),rotation);
        return true;
    }
    Vector3 HomeTravel(Transform node)=>travelRest.TryGetValue(node.name,out var home)?home.p:travelFilm.Anchor(node.name);
    Transform TravelJoint(string side,string name){
        string key=side+name;
        if(travelRest.ContainsKey(key+"D")&&travelBones.TryGetValue(key+"D",out var alias))return alias;
        return travelBones.TryGetValue(key,out var joint)?joint:null;
    }
    void RetargetTravel(){
        travelRaw.Clear();
        foreach(var pair in travelBones)
            if(travelFilm.AnchorPose(pair.Key,out _,out _))travelRaw[pair.Key]=(pair.Value.localPosition,pair.Value.localRotation);
        foreach(var pair in travelRest){
            string src=pair.Key;
            if(!travelRaw.ContainsKey(src)&&src.EndsWith("D",System.StringComparison.Ordinal))src=src.Substring(0,src.Length-1);
            if(!travelRaw.ContainsKey(src)&&pair.Key.Length>1){
                string side=pair.Key.StartsWith("左")?"左":pair.Key.StartsWith("右")?"右":"";
                if(side.Length>0)src=pair.Key.Contains("足首")||pair.Key.Contains("足先")||pair.Key.Contains("つま先")?side+"足首":
                    pair.Key.Contains("ひざ")?side+"ひざ":pair.Key.StartsWith(side+"足",System.StringComparison.Ordinal)?side+"足":src;
                else if(pair.Key.Contains("腰")||pair.Key.Contains("スカート"))src="下半身";
            }
            var home=pair.Value;
            if(travelRaw.TryGetValue(src,out var pose)&&travelFilm.AnchorPose(src,out var origin,out var q)){
                var delta=pose.q*Quaternion.Inverse(q);
                travelBones[pair.Key].SetLocalPositionAndRotation(pose.p+delta*(home.p-origin),delta*home.q);
            }else travelBones[pair.Key].SetLocalPositionAndRotation(home.p,home.q);
        }
    }
    void CrouchImportedLegs(Unit a,Vector3 direction,float blend){
        float drop=LegMotion67.LocalCrouchDrop(blend);
        void Place(string side,int sign,float phase){
            var h=TravelJoint(side,"足");var k=TravelJoint(side,"ひざ");var f=TravelJoint(side,"足首");
            if(!h||!k||!f)return;
            Vector3 hip=h.localPosition,knee=k.localPosition,ankle=f.localPosition;
            var upper=knee-hip;var lower=ankle-knee;
            if(upper.sqrMagnitude<.015f||lower.sqrMagnitude<.015f)return;
            LegMotion67.Foot(phase,.116f,.70f,.024f,out float step,out float lift);
            var newHip=hip+V(0,-drop,-.066f*blend);
            float move=a.legBlend.Travel;
            var home=HomeTravel(f)+V(sign*.042f,0,.082f)+direction*(step*move)+Up(lift*move);
            var target=Vector3.Lerp(ankle,home,blend);
            var d=target-newHip;var u=d.normalized;
            LegMotion67.Joint(upper.magnitude,lower.magnitude,d.magnitude,out float reach,out float along,out float away);
            Vector3 forward=Vector3.ProjectOnPlane(V(.12f*sign,0,1),u).normalized;
            var upperNew=u*along+forward*away;
            var lowerNew=u*reach-upperNew;
            var bendA=Quaternion.FromToRotation(upper,upperNew);
            var bendB=Quaternion.FromToRotation(lower,lowerNew);
            foreach(var pair in travelBones){
                string joint=pair.Key;
                bool thisLeg=joint.StartsWith(side,System.StringComparison.Ordinal)||
                    joint.StartsWith("_",System.StringComparison.Ordinal)&&joint.Contains(side);
                if(!thisLeg)continue;
                var node=pair.Value;
                if(joint.Contains("足首")||joint.Contains("足先")||joint.Contains("つま先"))
                    node.localPosition+=newHip+u*reach-ankle;
                else if(joint.Contains("ひざ")||joint.Contains("膝"))
                    node.SetLocalPositionAndRotation(newHip+upperNew+bendB*(node.localPosition-knee),bendB*node.localRotation);
                else if(joint.Contains("足")&&!joint.Contains("IK"))
                    node.SetLocalPositionAndRotation(newHip+bendA*(node.localPosition-hip),bendA*node.localRotation);
            }
        }
        Place("左",-1,a.legCycle);Place("右",1,a.legCycle+.5f);
        foreach(var pair in travelBones){
            string n=pair.Key;
            if(n=="下半身"||n=="センター"||n.Contains("腰")||n.Contains("スカート"))
                pair.Value.localPosition+=V(0,-drop,-.066f*blend);
        }
    }
    void ShowToolSkin(bool on){
        if(usingToolSkin==on)return;
        usingToolSkin=on;
        if(toolBody)toolBody.gameObject.SetActive(on);
        if(stockHands!=null)foreach(var r in stockHands)if(r)r.enabled=!on;
    }
    void PoseToolSkin(){
        if(armLib==null||heroIndex<0||third||Seat!=null||!active||!hold.activeSelf&&!glove.activeSelf){
            ShowToolSkin(false);return;
        }
        if(!toolBody){
            toolBody=ArmLibrary67.Node("First-person equipment",cam.transform);
            toolBody.gameObject.layer=PersonalLayer;
            toolFilm=new ArmFilm67(armLib,"G36",toolBody,toolBones,false);
            armLib.Model("Arms"+armLib.actor,toolBody,toolBones,true,true);
            var block=new MaterialPropertyBlock();block.SetFloat("_View",2);
            foreach(var r in toolBody.GetComponentsInChildren<Renderer>())r.SetPropertyBlock(block);
        }
        ShowToolSkin(true);
        toolFilm.Play("射击",0);
        // Keep Storm's animated tool sockets and solve the two wrists in camera space.
        for(int i=0;i<2;i++){
            var socket=i==0?glove:hold;
            string side=i==0?"左":"右";
            var anchor=toolBones[side+"中指１"].localPosition;
            var wrist=toolBones[side+"手首"].localPosition;
            int sign=i==0?-1:1;
            var q=socket.transform.localRotation;
            var pos=socket.activeSelf?socket.transform.localPosition:V(sign*.65f,-.76f,.41f);
            var targetWrist=pos+q*(wrist-anchor);
            var elbow=V(sign*.39f,-.54f,.04f);
            var from=toolBones[side+"ひじ"].localPosition-wrist;
            var bend=Quaternion.FromToRotation(from,elbow-targetWrist);
            foreach(var pair in toolBones){
                if(!pair.Key.StartsWith(side,System.StringComparison.Ordinal))continue;
                var t=pair.Value;
                bool fore=pair.Key.Contains("ひじ")||pair.Key.Contains("腕")||pair.Key.Contains("手捩");
                var turn=fore?bend:q;
                t.SetLocalPositionAndRotation(targetWrist+turn*(t.localPosition-wrist),turn*t.localRotation);
            }
        }
    }
}
