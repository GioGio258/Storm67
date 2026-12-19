using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // The actor meshes use independent skin joints, rather than a hierarchy.
    // Solve in the actor's own bind pose so cuffs, long nails and bare hands
    // share the same contact with the ring without relying on a glove sprite.
    sealed class BladeGrip67 {
        readonly struct Joint {
            internal readonly Transform node;
            internal readonly Vector3 bind;
            readonly Quaternion rotation;
            internal Joint(Transform node,(Vector3 p,Quaternion q) rest){
                this.node=node;bind=rest.p;rotation=rest.q;
            }
            internal void Put(Vector3 point,Quaternion turn)=>node.SetLocalPositionAndRotation(point,turn*rotation);
        }
        readonly Joint wrist,elbow,twist;
        readonly Joint[,] digit=new Joint[5,3];
        readonly List<Joint> sleeve=new List<Joint>();
        readonly Quaternion palmInverse;
        readonly int at;
        readonly float handScale;
        internal Transform Wrist=>wrist.node;
        internal Transform Index=>digit[0,1].node;
        internal BladeGrip67(int start,Dictionary<string,Transform> bones,Dictionary<string,(Vector3 p,Quaternion q)> bind){
            at=start;
            string side=start==0?"左":"右";
            Joint Get(string part)=>new Joint(bones[side+part],bind[side+part]);
            wrist=Get("手首");elbow=Get("ひじ");twist=Get("手捩");
            foreach(var name in new[]{"腕","腕捩","肩"})if(bind.ContainsKey(side+name))sleeve.Add(Get(name));
            for(int i=0;i<5;i++)for(int j=0;j<3;j++)
                digit[i,j]=Get("人中薬小親"[i]+"指"+"０１２３"[j+(i==4?0:1)]);
            var forward=digit[1,0].bind-wrist.bind;
            palmInverse=Quaternion.Inverse(Quaternion.LookRotation(forward,digit[0,0].bind-digit[3,0].bind));
            handScale=sleeve.Count==0?1.025f:Clamp(.087f/forward.magnitude,.92f,1.36f);
            void Scale(Joint joint)=>joint.node.localScale=Vector3.one*handScale;
            Scale(wrist);Scale(elbow);Scale(twist);
            foreach(var joint in sleeve)Scale(joint);
            foreach(var joint in digit)Scale(joint);
        }
        void Arm(Vector3 hand,Quaternion palm,Vector3 towardElbow){
            wrist.Put(hand,palm);
            var arm=Quaternion.FromToRotation(palm*(elbow.bind-wrist.bind),towardElbow)*palm;
            Vector3 Fore(Joint joint)=>hand+arm*(joint.bind-wrist.bind)*handScale;
            elbow.Put(Fore(elbow),arm);
            twist.Put(Fore(twist),Quaternion.Slerp(arm,palm,.53f));
            foreach(var joint in sleeve)joint.Put(Fore(joint),arm);
        }

        // G launches the physical projectile immediately. Only the releasing
        // fingers and follow-through remain in front of the camera.
        internal void FollowThrough(float t){
            float snap=SmoothStep(0,1,Clamp01(t/.21f));
            float drop=SmoothStep(0,1,Clamp01((t-.19f)/.57f));
            float recover=SmoothStep(0,1,Clamp01((t-.41f)/.59f));
            var hand=at==0?V(-.35f,-.69f,.18f):
                V(.192f-.103f*snap-.066f*drop+.176f*recover,
                  -.108f+.034f*snap-.194f*drop-.173f*recover,
                  .265f+.093f*snap-.041f*drop-.137f*recover);
            var forward=V(-.48f-.23f*drop,.92f-.29f*snap-.68f*drop,.34f+.33f*snap).normalized;
            var side=Vector3.ProjectOnPlane(V(-.97f,-.36f+.18f*snap,.08f),forward).normalized;
            var fold=Vector3.Cross(forward,side);
            var palm=Quaternion.LookRotation(forward,side)*palmInverse;
            Arm(hand,palm,V(.325f,-.53f,-.081f)-hand);
            for(int i=0;i<5;i++){
                var point=hand+palm*(digit[i,0].bind-wrist.bind)*handScale;
                Quaternion q=palm;
                for(int j=0;j<3;j++){
                    var link=digit[i,j];
                    var bone=j<2?digit[i,j+1].bind-link.bind:link.bind-digit[i,j-1].bind;
                    float curl=(1-snap)*.44f+.024f*i+.32f*drop+.42f*recover;
                    var reach=i==4?side*.71f+forward*(.44f+.22f*j)+fold*(.34f+.36f*curl):
                        forward+side*((1.37f-i)*(.106f+.085f*snap))+fold*((j+1)*curl);
                    q=Quaternion.FromToRotation(q*bone,reach)*q;
                    link.Put(point,q);point+=q*bone*handScale;
                }
            }
        }
        internal void Pose(Vector3[] data,GameObject socket,Vector3 ring,Quaternion blade){
            int k=at+2;
            var captured=data[at];
            var middle=data[k+4];
            var palm=Quaternion.LookRotation(middle-captured,data[k]-data[k+12])*palmInverse;
            var hand=Vector3.Lerp(captured,middle+palm*(wrist.bind-digit[1,0].bind)*handScale,.64f);
            socket.transform.SetLocalPositionAndRotation(middle,palm);
            Arm(hand,palm,data[at+1]-captured);
            for(int i=0;i<5;i++,k+=4){
                Vector3 point=hand+palm*(digit[i,0].bind-wrist.bind)*handScale;
                point=Vector3.Lerp(point,data[k],i==4?.36f:.50f);
                bool hook=i==0&&at==22;
                // Constrain the proximal index segment to the ring even
                // when the source opens the rest of the hand for a spin.
                if(hook)point=Vector3.Lerp(point,ring+blade*V(.027f,.012f,-.009f),.65f);
                var q=palm;
                for(int j=0;j<3;j++){
                    var link=digit[i,j];
                    var segment=j<2?digit[i,j+1].bind-link.bind:link.bind-digit[i,j-1].bind;
                    var aim=data[k+j+1]-data[k+j];
                    Vector3 target=default;
                    if(hook){
                        target=ring+blade*(j==0?V(-.004f,0,.001f):j==1?V(-.022f,.014f,-.005f):V(-.016f,.031f,-.014f));
                        aim=target-point;
                    }
                    q=Quaternion.FromToRotation(q*segment,aim)*q;
                    link.Put(point,q);
                    point+=q*segment*handScale;
                    if(j<2)point=hook?Vector3.Lerp(point,target,j==0?.92f:.5f):Vector3.Lerp(point,data[k+j+1],.27f);
                }
            }
        }
    }
}
