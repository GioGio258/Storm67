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
    float walkPhase;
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
        Vector3 dir=Quaternion.Inverse(Y(yaw))*a.v;
        bool air=Time.time-a.grounded>.14f;
        bool moving=a.speed>.35f;
        string clip=air?"原地跳跃":a.duck?"蹲跑":a.sprinting?"冲刺":
            Abs(dir.x)>Abs(dir.z)?(dir.x<0?"向左侧移":"向右侧移"):dir.z<0?"后退":"前行";
        if(moving&&!air)walkPhase=Repeat(walkPhase+dt*a.speed/(a.sprinting?6.35f:4.7f),1);
        if(moving||air||a.duck)travelFilm.Play(clip,air?Clamp01(.48f-a.vy*.045f):moving?walkPhase:.25f);
        else travelFilm.Rest();
        float bottom=Min(travelBones["左足首"].localPosition.y,travelBones["右足首"].localPosition.y);
        var centre=travelBones["下半身"].localPosition;
        var rotation=Y(yaw);
        float height=Clamp(armLib.Height(armLib.actor),1.36f,1.72f);
        float scale=1.65f/height;
        // Keep the waist behind the eye, with the feet planted below the player.
        foreach(var joint in travelBones.Values){
            var p=joint.localPosition;
            float along=InverseLerp(bottom,Max(bottom+.34f,centre.y),p.y);
            p.z-=Lerp(.055f,.49f,along*along);
            joint.localPosition=p;
        }
        travelBody.localScale=Vector3.one*scale;
        travelBody.SetPositionAndRotation(a.Pos+rotation*V(-centre.x*scale,.105f-bottom*scale,.11f-centre.z*scale),rotation);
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
