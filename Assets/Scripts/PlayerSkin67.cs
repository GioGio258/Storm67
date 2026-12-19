using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline {
    Transform travelBody,toolBody;
    ArmFilm67 toolFilm;
    readonly Dictionary<string,Transform> travelBones=new Dictionary<string,Transform>();
    readonly Dictionary<string,(Vector3 p,Quaternion q)> travelRest=new Dictionary<string,(Vector3 p,Quaternion q)>();
    readonly Dictionary<string,Transform> toolBones=new Dictionary<string,Transform>();
    int heroIndex=-1;
    GripRig67 handGrip;
    bool usingToolSkin;
    void WarmLocalWalker(){
        if(Characters!=null&&heroIndex<0)ChooseLocalPlayer(exam?0:Random.Range(0,Characters.players.Length));
    }
    void ResetLocalActor(){
        HideArmView();HideFirstBody();ShowToolSkin(false);ReleaseBladeRig67();
        foreach(var view in armViews.Values)if(view.root)Destroy(view.root.gameObject);
        armViews.Clear();invalidViews.Clear();
        if(travelBody)Destroy(travelBody.gameObject);
        if(toolBody)Destroy(toolBody.gameObject);
        travelBody=toolBody=null;
        haveStride=false;skinLinks=null;toolFilm=null;handGrip=null;
        travelBones.Clear();travelRest.Clear();toolBones.Clear();
        heroIndex=-1;
    }
    void ChooseLocalPlayer(int index){
        if(Characters==null||heroIndex==index)return;
        ResetLocalActor();
        heroIndex=index;Characters.actor=Characters.players[index];
        if(armLib!=null)armLib.actor=Characters.actor;
        Debug.Log("S67_LOCAL_PLAYER "+index);
    }
    struct SkinLink67 {
        internal Transform node;
        internal int chain;
        internal Vector3 point;
        internal Quaternion rotation;
    }
    SkinLink67[] skinLinks;
    float skinScale;
    bool BindTravel67(){
        travelBody=ArmLibrary67.Node("First-person uniform",null);
        travelBody.gameObject.layer=PersonalLayer;
        Characters.Model("Legs"+Characters.actor,travelBody,travelBones,false,skinRest:travelRest);
        var properties=new MaterialPropertyBlock();
        float sole=1f;
        foreach(var r in travelBody.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
            r.GetPropertyBlock(properties);properties.SetFloat("_LowerBody67",1);r.SetPropertyBlock(properties);
            var mesh=r.sharedMesh;
            if(mesh)sole=Min(sole,r.transform.localPosition.y+mesh.bounds.min.y*r.transform.localScale.y);
        }
        // Each skin has its own bind pose. Do not drive a weighted joint
        // from the absolute positions of a different character's animation.
        skinScale=1;
        Vector3 Joint(string key){
            if(travelRest.TryGetValue(key+"D",out var rest)||travelRest.TryGetValue(key,out rest))return rest.p*skinScale;
            return default;
        }
        PersonalLeg67 Chain(string s){
            var ankle=Joint(s+"足首");
            return new PersonalLeg67(Joint(s+"足"),Joint(s+"ひざ"),ankle,ankle.y-sole*skinScale);
        }
        float hipHeight=(Joint("左足").y+Joint("右足").y)*.5f;
        skinScale=.91f/Clamp(hipHeight,.75f,1.1f);
        travelBody.localScale=Vector3.one*skinScale;
        personalLeft=Chain("左");personalRight=Chain("右");
        bool Valid(PersonalLeg67 leg)=>leg.upper>.24f&&leg.lower>.24f&&leg.sole>.035f;
        if(!Valid(personalLeft)||!Valid(personalRight)){travelBody.gameObject.SetActive(false);return false;}
        // Read the real bind mesh once. Different shoes have different heel
        // height, toe length and widths, even with identical ankle pivots.
        foreach(var r in travelBody.GetComponentsInChildren<SkinnedMeshRenderer>(true)){
            var mesh=r.sharedMesh;
            if(!mesh||!mesh.isReadable)continue;
            var vertices=mesh.vertices;var skin=mesh.boneWeights;var joints=r.bones;
            if(vertices.Length!=skin.Length)continue;
            var feet=new int[joints.Length];
            for(int i=0;i<joints.Length;i++){
                string key=joints[i].name;
                if(key.Contains("足首")||key.Contains("足先")||key.Contains("つま先")||key.Contains("ひざ"))
                    feet[i]=key.Contains("左")?-1:key.Contains("右")?1:0;
            }
            var matrix=travelBody.worldToLocalMatrix*r.transform.localToWorldMatrix;
            for(int i=0;i<vertices.Length;i++){
                int side=feet[skin[i].boneIndex0];
                if(side==0)continue;
                var at=matrix.MultiplyPoint3x4(vertices[i])*skinScale;
                if(side<0)personalLeft.shape.Add(at-personalLeft.restAnkle);
                else personalRight.shape.Add(at-personalRight.restAnkle);
            }
        }
        personalLeft.Fit();personalRight.Fit();
        skinLinks=new SkinLink67[travelRest.Count];
        int count=0;
        foreach(var bone in travelRest){
            string id=bone.Key;
            int side=id.Contains("左")?0:id.Contains("右")?3:-1;
            int chain=side<0?0:id.Contains("足首")||id.Contains("足先")||id.Contains("つま先")?side+3:
                id.Contains("ひざ")||id.Contains("膝")?side+2:id.Contains("足")?side+1:0;
            if(id=="衣摆")chain=10;
            if(id=="左布"||id=="右布")chain=side==0?7:8;
            if(id.StartsWith("上半身",System.StringComparison.Ordinal)||id=="首")chain=9;
            skinLinks[count++]=new SkinLink67{node=travelBones[id],chain=chain,point=bone.Value.p*skinScale,rotation=bone.Value.q};
        }
        haveStride=false;
        return true;
    }
    readonly Vector3[] skinShift=new Vector3[11];
    readonly Quaternion[] skinTurns=new Quaternion[11];
    void ApplyLeg67(PersonalLeg67 leg,int index){
        var upper=Quaternion.FromToRotation(leg.restKnee-leg.restHip,leg.knee-leg.hip);
        var lower=Quaternion.FromToRotation(leg.restAnkle-leg.restKnee,leg.ankle-leg.knee);
        skinTurns[index]=upper;skinShift[index]=leg.hip-upper*leg.restHip;
        skinTurns[index+1]=lower;skinShift[index+1]=leg.knee-lower*leg.restKnee;
        skinTurns[index+2]=leg.boot;skinShift[index+2]=leg.ankle-leg.boot*leg.restAnkle;
        int pleat=index==1?7:8;
        var lift=upper*Vector3.forward;
        skinTurns[pleat]=Quaternion.Slerp(Quaternion.identity,upper,.975f);
        skinShift[pleat]=leg.hip-skinTurns[pleat]*leg.restHip+lift*(.029f*Max(0,lift.y));
    }
    bool TravelView(Unit a,float dt){
        if(Characters==null||heroIndex<0)return false;
        if(!travelBody&&!BindTravel67()||skinLinks==null)return false;
        if(!travelBody.gameObject.activeSelf)travelBody.gameObject.SetActive(true);
        travelBody.SetPositionAndRotation(a.Pos,Y(yaw));
        PersonalStride67(a,dt);
        skinTurns[0]=Quaternion.identity;
        skinShift[0]=((personalLeft.hip-personalLeft.restHip)+(personalRight.hip-personalRight.restHip))*.5f;
        ApplyLeg67(personalLeft,1);ApplyLeg67(personalRight,4);
        // Keep the shoulder line behind the eye as the camera tilts down.
        // The whole garment still shares the hips with the two IK chains.
        var pivot=.5f*(personalLeft.restHip+personalRight.restHip)+Up(.045f);
        float wave=a.legBlend.Travel*Sin(a.legCycle*2*PI);
        skinTurns[9]=Quaternion.Euler(-15-11*LegMotion67.Soft((pitch-55)/25f),-4*wave,1.5f*wave);
        skinShift[9]=skinShift[0]+pivot-skinTurns[9]*pivot;
        skinTurns[10]=Quaternion.identity;
        skinShift[10]=skinShift[0];
        skinShift[10].y=Max(skinShift[0].y,Max(personalLeft.floor,personalRight.floor));
        skinShift[10].z-=.14f*a.legBlend.Crouch+.09f*a.legBlend.Slide;
        foreach(var link in skinLinks){
            var q=skinTurns[link.chain];
            link.node.SetLocalPositionAndRotation((skinShift[link.chain]+q*link.point)/skinScale,q*link.rotation);
        }
        return true;
    }
    void ShowToolSkin(bool on){
        if(usingToolSkin==on)return;
        usingToolSkin=on;
        if(toolBody)toolBody.gameObject.SetActive(on);
    }
    void PoseToolSkin(){
        if(Characters==null||heroIndex<0||third||Seat!=null||!active||!hold.activeSelf&&!glove.activeSelf){
            ShowToolSkin(false);return;
        }
        if(!toolBody){
            toolBody=ArmLibrary67.Node("First-person equipment",cam.transform);
            toolBody.gameObject.layer=PersonalLayer;
            if(armLib!=null){
                toolFilm=new ArmFilm67(armLib,"G36",toolBody,toolBones,false);
                Characters.Model("Arms"+Characters.actor,toolBody,toolBones,true,true);
            }else handGrip=new GripRig67(Characters,toolBody);
            var block=new MaterialPropertyBlock();block.SetFloat("_View",2);
            foreach(var r in toolBody.GetComponentsInChildren<Renderer>())r.SetPropertyBlock(block);
        }
        ShowToolSkin(true);
        if(handGrip!=null){
            handGrip.Pose(-1,glove);handGrip.Pose(1,hold);
            return;
        }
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
