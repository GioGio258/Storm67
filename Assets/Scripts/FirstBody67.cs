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
        if(TravelView(a,dt))return;
        if(!firstBody||bodySource!=a.rig){
            if(firstBody)Destroy(firstBody);
            if(!firstBodyMaterial){
                firstBodyMaterial=new Material(Mat("Foreground67"));
                firstBodyMaterial.SetFloat("_Foreground",0);
                firstBodyMaterial.SetFloat("_Hand",0);
            }
            bodySource=a.rig;
            firstBody=Node("第一人称身体",default,a.go.transform,PersonalLayer);
            lowerSource[0]=a.rig;lowerSource[1]=a.thighL;lowerSource[2]=a.thighR;
            lowerSource[3]=a.shinL;lowerSource[4]=a.shinR;lowerSource[5]=a.footL;lowerSource[6]=a.footR;
            for(int i=0;i<lowerParts.Length;i++){
                var g=i==0?firstBody:Node(lowerSource[i].name,default,lowerParts[i>=3?i-2:0],PersonalLayer);
                lowerParts[i]=g.transform;
                RenderMesh(g,lowerSource[i].GetComponent<MeshFilter>().sharedMesh,false,firstBodyMaterial);
            }
        }
        Pose(a,dt,true);
        for(int i=0;i<lowerParts.Length;i++){
            lowerParts[i].localPosition=lowerSource[i].localPosition;
            lowerParts[i].localRotation=lowerSource[i].localRotation;
        }
        // Chest rim stays behind the near plane; knees and feet are free to occlude the world.
        lowerParts[0].localPosition+=V(0,0,-.045f);
        if(!firstBody.activeSelf)firstBody.SetActive(true);
    }
}
