using System.Collections.Generic;
using UnityEngine;
using static Clay;

public partial class Frontline
{
    // A grip in local space for steering controls and for installations with
    // no gun-specific animation library. Use each hand's own wrist and knuckles.
    sealed class GripRig67 {
        readonly struct Joint {
            internal readonly Transform node;
            internal readonly Vector3 bind;
            internal Joint(Transform node,Vector3 bind){this.node=node;this.bind=bind;}
            internal void Place(Vector3 point,Quaternion rotation)=>node.SetLocalPositionAndRotation(point,rotation);
        }
        sealed class Side {
            readonly int sign;
            readonly Joint wrist,elbow,twist;
            readonly Joint[,] digits=new Joint[5,3];
            readonly Quaternion inversePalm;
            internal Side(int s,Dictionary<string,Transform> nodes,Dictionary<string,(Vector3 p,Quaternion q)> pose){
                sign=s;
                Joint Find(string name){
                    string key=(sign<0?"左":"右")+name;
                    return new Joint(nodes[key],pose[key].p);
                }
                wrist=Find("手首");elbow=Find("ひじ");twist=Find("手捩");
                for(int f=0;f<5;f++)for(int j=0;j<3;j++){
                    string name="人中薬小親"[f]+"指"+"０１２３"[j+(f==4?0:1)];
                    digits[f,j]=Find(name);
                }
                var axis=digits[1,0].bind-wrist.bind;
                var top=digits[0,0].bind-digits[3,0].bind;
                inversePalm=Quaternion.Inverse(Quaternion.LookRotation(axis,top));
            }
            internal void Apply(Vector3 center,Quaternion grip,Vector3 bendTo){
                var q=grip*inversePalm;
                var anchor=digits[1,0].bind;
                var knuckle=center+grip*V(sign*.024f,0,.006f);
                var hand=knuckle+q*(wrist.bind-anchor);
                wrist.Place(hand,q);
                var axis=elbow.bind-wrist.bind;
                var forearm=Quaternion.FromToRotation(q*axis,bendTo-hand)*q;
                elbow.Place(hand+forearm*axis,forearm);
                twist.Place(hand+forearm*(twist.bind-wrist.bind),Quaternion.Slerp(forearm,q,.55f));
                for(int f=0;f<5;f++){
                    var finger=digits[f,0];
                    var point=knuckle+q*(finger.bind-anchor);
                    var turn=q;
                    for(int j=0;j<3;j++){
                        var joint=digits[f,j];
                        if(j>0)point+=turn*(joint.bind-digits[f,j-1].bind);
                        if(f==4){
                            var thumbAxis=j<2?digits[f,j+1].bind-joint.bind:joint.bind-digits[f,j-1].bind;
                            var aim=j==0?V(-sign*.76f,.25f,.59f):j==1?V(-sign*.68f,.14f,.71f):V(-sign*.21f,-.17f,.96f);
                            turn=Quaternion.FromToRotation(turn*thumbAxis,grip*aim)*turn;
                        }else{
                            float angle=j==0?37:j==1?69:45;
                            turn=Quaternion.AngleAxis(-sign*angle,grip*Vector3.up)*turn;
                        }
                        joint.Place(point,turn);
                    }
                }
            }
        }
        readonly Side left,right;
        internal GripRig67(ArmLibrary67 actors,Transform parent){
            var names=new Dictionary<string,Transform>();
            var bind=new Dictionary<string,(Vector3,Quaternion)>();
            actors.Model("Arms"+actors.actor,parent,names,true,true,bind);
            left=new Side(-1,names,bind);right=new Side(1,names,bind);
        }
        internal void Place(int s,Vector3 at,Quaternion grip,Vector3 elbow)=>(s<0?left:right).Apply(at,grip,elbow);
        internal void Pose(int s,GameObject socket){
            var pos=socket.activeSelf?socket.transform.localPosition:V(s*.65f,-.76f,.41f);
            var rot=socket.transform.localRotation;
            if(s<0)rot*=Quaternion.Euler(0,0,-52);
            Place(s,pos,rot,V(s*.32f,-.44f,.053f));
        }
    }

    void DriverHands67(float radius,bool bike,bool rim=false){
        if(vr||Characters==null||heroIndex<0)return;
        var root=ArmLibrary67.Node("Driver hands",cabin.stick);
        root.gameObject.layer=PersonalLayer;
        const float size=2.25f;
        root.localScale=Vector3.one*size;
        var rig=new GripRig67(Characters,root);
        var prop=new MaterialPropertyBlock();
        prop.SetFloat("_View",2);
        foreach(var surface in root.GetComponentsInChildren<SkinnedMeshRenderer>())surface.SetPropertyBlock(prop);
        for(int s=-1;s<=1;s+=2){
            var angle=Quaternion.Euler(bike?4:-9,0,s*(bike?90:rim?33:8));
            var point=rim?Quaternion.Euler(0,0,s*33)*V(s*radius,0,0):V(s*radius,bike?0:.112f,0);
            rig.Place(s,point/size,angle,V(s*.243f,-.138f,-.206f));
        }
    }
}
