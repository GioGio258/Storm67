using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    const string BikeModel="Pocket67";
    static void RegisterMotorbike(){
        if(models.ContainsKey(BikeModel))return;
        var parts=new List<Part>();
        void B(float x,float y,float z,float w,float h,float d,string color)=>
            parts.Add(new Part{p=new[]{x,y,z},s=new[]{w,h,d},c=color});
        const string trim="D8304B",frame="47515C",rubber="282F37",mat="515862",bright="BEC6C6";
        B(0,.55f,-.09f,.59f,.27f,1.3f,frame);
        B(0,.695f,.33f,.63f,.40f,.64f,trim);
        B(0,.915f,-.44f,.56f,.115f,.91f,rubber);
        B(0,.82f,-.86f,.64f,.13f,.54f,trim);
        B(0,.54f,-1.08f,.39f,.31f,.19f,frame);
        B(0,.66f,-1.183f,.29f,.086f,.064f,"F16A55");
        B(0,.85f,.80f,.31f,.24f,.22f,mat);
        B(0,.858f,.93f,.26f,.168f,.088f,"FFE9AC");
        B(0,1.071f,.65f,.95f,.071f,.107f,frame);
        for(int q=-1;q<=1;q+=2){
            B(q*.425f,1.073f,.654f,.16f,.113f,.11f,rubber);
            B(q*.24f,.57f,.65f,.08f,.69f,.19f,bright);
            B(q*.379f,.392f,-.05f,.239f,.081f,.132f,mat);
            B(q*.256f,.66f,-.63f,.11f,.27f,.54f,bright);
        }
        var list=new List<Clay.Joint>{new Clay.Joint{key="body",pivot=new float[3],blocks=parts.ToArray()}};
        for(int wheel=0;wheel<2;wheel++){
            float center=wheel==0?.84f:-.89f;parts.Clear();
            B(0,.35f,center,.287f,.535f,.535f,rubber);
            B(0,.35f,center,.24f,.66f,.326f,rubber);
            B(0,.35f,center,.24f,.32f,.661f,rubber);
            B(0,.35f,center,.315f,.263f,.262f,mat);
            B(0,.35f,center,.349f,.097f,.098f,bright);
            list.Add(new Clay.Joint{key=wheel==0?"wFront":"wRear",pivot=new[]{0f,.35f,center},blocks=parts.ToArray()});
        }
        models.Add(BikeModel,new Model{name=BikeModel,joints=list.ToArray()});
    }
    sealed class BikeVisual67{
        internal Unit owner;
        internal GameObject go;
        internal int role,team;
    }
    void UpdateBikeRiders(Rig r){
        if(!r.Bike)return;
        if(r.bikeRiders==null)r.bikeRiders=new BikeVisual67[2];
        for(int seat=0;seat<2;seat++){
            var u=r.crew[seat];var draw=r.bikeRiders[seat];
            if(u==null){
                if(draw!=null){if(draw.go)Destroy(draw.go);r.bikeRiders[seat]=null;}
                continue;
            }
            if(draw==null||draw.owner!=u||draw.role!=u.role||draw.team!=u.team){
                if(draw?.go)Destroy(draw.go);
                var actor=Make(bodies[u.role],V(0,.11f,seat==0?.03f:-.62f),0,r.go.transform,Coat(u.team));
                r.bikeRiders[seat]=draw=new BikeVisual67{owner=u,go=actor,role=u.role,team=u.team};
                var t=actor.transform;var a=t.Find("armL");var b=t.Find("armR");
                var fa=t.Find("foreL");var fb=t.Find("foreR");
                fa.SetParent(a,true);fb.SetParent(b,true);
                FindGrip(a,fa,V(-.37f,seat==0?1.06f:1.13f,seat==0?.57f:.34f),-1);
                FindGrip(b,fb,V(.37f,seat==0?1.06f:1.13f,seat==0?.57f:.34f),1);
                foreach(var side in new[]{"L","R"}){
                    var hip=t.Find("leg"+side);var knee=t.Find("shin"+side);
                    knee.SetParent(hip,true);
                    hip.localRotation=Quaternion.Euler(-46,0,side=="L"?-16:16);
                    knee.localRotation=Quaternion.Euler(82,0,0);
                }
            }
            draw.go.SetActive(u!=player||!cockpit);
        }
    }
    bool DeploymentRigAllowed(int type)=>type>=0&&type<vehicles.Length;
    Rig DeploymentRide(int type,int t){
        if(!DeploymentRigAllowed(type))return null;
        var old=Available(type,t);
        if(old!=null&&StageReserve(old)&&(!old.Parked||ClearDeploymentHull(old.pad,old.homeYaw,old.width,old.length)))return old;
        if(type>1&&!IsBike(type))return null; // Sea and flight still use their authored berths.
        filledPads.Clear();
        foreach(var r in fleet)if(r.Land&&!r.blocked&&!r.Parked)filledPads.Add(r.pos);
        var plan=Assault&&frontsReady?liveFront:null;
        var land=RearPad(t,3+fleet.Count%9,false,out float yaw,plan,IsBike(type));
        if(float.IsNaN(land.x)||!GroundZone(t,land)||
            !ClearDeploymentHull(land,yaw,IsBike(type)?.95f:3.95f,IsBike(type)?2.43f:6.4f))return null;
        return NewRig(type,t,land,yaw,reserve:true,deploymentOnly:true);
    }
    bool ClearDeploymentHull(Vector3 p,float yaw,float width,float length)=>
        !Physics.CheckBox(p+Up(.8f),V(width*.48f,.68f,length*.48f),Y(yaw),Scenery|AllRigs|AllMen,QueryTriggerInteraction.Ignore);
}
