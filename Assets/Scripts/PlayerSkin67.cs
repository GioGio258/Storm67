using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline {
    Transform travelBody,toolBody;
    ArmFilm67 travelFilm,toolFilm;
    readonly Dictionary<string,Transform> travelBones=new Dictionary<string,Transform>();
    readonly Dictionary<string,Transform> toolBones=new Dictionary<string,Transform>();
    int heroIndex=-1;
    float travelSettle,travelSlide;
    bool travelCalibrated,travelMoving,travelRunning,travelAir,travelSliding,travelCrouch;
    int travelHeading;
    Vector3 travelCentre;
    Renderer[] stockHands;
    bool usingToolSkin;
    void ChooseLocalPlayer(int index){
        if(armLib==null||heroIndex==index)return;
        HideArmView();HideFirstBody();ShowToolSkin(false);
        foreach(var view in armViews.Values)Destroy(view.root.gameObject);
        armViews.Clear();invalidViews.Clear();
        if(travelBody)Destroy(travelBody.gameObject);
        if(toolBody)Destroy(toolBody.gameObject);
        travelBody=toolBody=null;
        travelCalibrated=travelMoving=travelRunning=travelAir=travelSliding=travelCrouch=false;
        travelHeading=0;travelSettle=travelSlide=0;
        travelBones.Clear();toolBones.Clear();
        heroIndex=index;armLib.actor=armLib.players[index];
        Debug.Log("S67_LOCAL_PLAYER "+index);
    }
    bool TravelView(Unit a,float dt){
        if(armLib==null||heroIndex<0)return false;
        if(!travelBody){
            travelBody=ArmLibrary67.Node("First-person legs",null);
            travelBody.gameObject.layer=PersonalLayer;
            travelFilm=new ArmFilm67(armLib,"Travel",travelBody,travelBones,false);
            armLib.Model("Legs"+armLib.actor,travelBody,travelBones,false);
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
        string clip=travelAir?"原地跳跃":travelSliding||travelCrouch?"蹲跑":!travelMoving?null:travelRunning?"冲刺":
            travelHeading==-2?"向左侧移":travelHeading==2?"向右侧移":travelHeading<0?"后退":"前行";
        bool loop=!travelAir&&!travelSliding&&travelMoving;
        float phase=travelAir?Clamp01(.48f-a.vy*.037f):travelSliding?.27f:loop?a.legCycle:.25f;
        travelFilm.Travel(travelSliding?"slide":clip??"idle",clip,phase,dt,loop);
        float bottom=Min(travelBones["左足首"].localPosition.y,travelBones["右足首"].localPosition.y);
        float restBottom=Min(travelFilm.Anchor("左足首").y,travelFilm.Anchor("右足首").y);
        var centre=travelBones["下半身"].localPosition;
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
        foreach(var joint in travelBones.Values){
            var p=joint.localPosition;
            float along=InverseLerp(bottom,Max(bottom+.34f,centre.y),p.y);
            p.z-=Lerp(.018f,.16f,along*along);
            p.z+=.154f*travelSlide*(1-along);
            p.y-=.052f*travelSlide*along;
            joint.localPosition=p;
        }
        travelBody.localScale=Vector3.one*scale;
        travelBody.SetPositionAndRotation(a.Pos+rotation*V(-travelCentre.x*scale,
            .105f+(travelSettle-restBottom)*scale,.035f-travelCentre.z*scale),rotation);
        return true;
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
