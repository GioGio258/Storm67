using UnityEngine;
using static Clay;

public partial class Frontline
{
    // A render-only lower-body proxy, never a second character/hitbox.
    internal const int PersonalLayer=30;
    GameObject firstBody;
    Transform bodySource;
    readonly Transform[] lowerParts=new Transform[7], lowerSource=new Transform[7];
    Material firstBodyMaterial;
    void HideFirstBody(){if(travelBody&&travelBody.gameObject.activeSelf)travelBody.gameObject.SetActive(false);if(firstBody&&firstBody.activeSelf)firstBody.SetActive(false);}
    void UpdateFirstBody(Unit a,float dt){
        if(vr||!active||a==null||!a.Live||third||Seat!=null||GlassView||a.cable!=null||
            a.swimming||a.glide||a.prone||pitch<13||autoView){
            HideFirstBody();return;
        }
        // Separate first-person skin from the floor and the eye using actual world
        // coordinates; do not lower the camera or change collision to hide clipping.
        var normal=a.legNormal.sqrMagnitude>.01f?a.legNormal.normalized:Vector3.up;
        var floor=a.Pos+Up(a.legFloor-.018f);
        Shader.SetGlobalVector("_PersonalFloor67", new Vector4(normal.x,normal.y,normal.z,-Vector3.Dot(normal,floor)));
        if(TravelView(a,dt)){
            if(firstBody&&firstBody.activeSelf)firstBody.SetActive(false);
            return;
        }
        if(!firstBody||bodySource!=a.rig){
            if(firstBody)Destroy(firstBody);
            if(!firstBodyMaterial){
                firstBodyMaterial=new Material(Mat("Foreground67"));
                firstBodyMaterial.SetFloat("_Foreground",0);
                firstBodyMaterial.SetFloat("_Hand",0);
                firstBodyMaterial.SetFloat("_LowerBody67",1);
            }
            bodySource=a.rig;
            firstBody=Node("第一人称身体",default,a.go.transform,PersonalLayer);
            lowerSource[0]=a.rig;lowerSource[1]=a.thighL;lowerSource[2]=a.thighR;
            lowerSource[3]=a.shinL;lowerSource[4]=a.shinR;lowerSource[5]=a.footL;lowerSource[6]=a.footR;
            for(int i=0;i<lowerParts.Length;i++){
                var g=i==0?firstBody:Node(lowerSource[i].name,default,lowerParts[i>=3?i-2:0],PersonalLayer);
                lowerParts[i]=g.transform;
                // The rig root contains the complete chest/head, not a pelvis mesh.
                if(i!=0)RenderMesh(g,lowerSource[i].GetComponent<MeshFilter>().sharedMesh,false,firstBodyMaterial);
            }
        }
        Pose(a,dt,true);
        for(int i=0;i<lowerParts.Length;i++){
            lowerParts[i].localPosition=lowerSource[i].localPosition;
            lowerParts[i].localRotation=lowerSource[i].localRotation;
        }
        // Move the proxy as one rig so the hip, knee and boot stay connected.
        lowerParts[0].localPosition+=V(0,0,-LegMotion67.LocalCrouchBack(pitch,a.legBlend.Crouch));
        if(!firstBody.activeSelf)firstBody.SetActive(true);
    }
}
