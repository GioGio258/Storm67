using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    GameObject scars;
    Mesh scarMesh;
    int scarCount;
    // Show torn material on both sides of a gap. No collision beyond the sound deck.
    void UpdateTornEdges(){
        var v=new Batch();scarCount=0;
        bool city=arena==1;
        foreach(var h in bridges){
            if(!h.ruin)continue;
            for(int s=-1;s<=1;s+=2){
                int j=h.index+s;
                if(j>=0&&j<bridges.Count&&bridges[j].label==h.label&&bridges[j].ruin)continue;
                scarCount++;
                var rng=new System.Random(h.index*619+77+s);
                float Rand(float lo,float hi)=>Lerp(lo,hi,(float)rng.NextDouble());
                float wide=city?h.width:h.depth,len=city?h.depth:h.width;
                Vector3 dir=city?XZ(0,-s):XZ(-s,0);
                Vector3 start=h.origin-dir*(len*.5f);
                var facing=Y(Heading(dir));
                void piece(float db,float y,float off,float w,float t,float depth,float droop,int color){
                    var center=start+facing*V(db,y,off);
                    v.Box(center,V(w,t,depth),C(color),facing*Quaternion.Euler(droop,Rand(-5,5),0));
                }
                int m=RoundToInt(wide/.227f);
                for(int k=0;k<m;k++){
                    float a=wide*((k+.5f)/m-.5f);
                    float d=Rand(.17f,.859f)+(k%6==0?.58f:0);
                    float tilt=Rand(9,43);
                    float y=-.119f-.45f*d*Sin(tilt*Deg2Rad);
                    int c=city?(k%3==0?0x827871:0x57595D):(k%3==0?0x7B5544:0x4F4038);
                    piece(a,y,(d-.178f)*.38f,.24f,Rand(.18f,.361f),d,tilt,c);
                    if(k%2==0)piece(a,y-.178f,d*.425f,.049f,.052f,d+.423f,tilt+12,0x563C32);
                    if(k%4==0)piece(a,.138f,-.163f,.284f,.101f,Rand(.267f,.55f),0,0x615B56);
                }
                for(int edge=-1;edge<=1;edge+=2){
                    float x=edge*(wide*.5f-.25f);
                    piece(x,.86f,.425f,.138f,.12f,1.3f,36,metal);
                    piece(x,.309f,.416f,.076f,1.17f,.088f,-37,dark);
                    piece(x,.368f,.491f,.15f,.155f,1.417f,43,metal);
                    piece(x,-.388f,.687f,.114f,.126f,1.81f,19,0x4D4A45);
                }
            }
        }
        if(scarCount>0){
            if(!scars){
                scars=Node("桥段断口");
                scarMesh=v.Bake();RenderMesh(scars,scarMesh);
            }else v.Bake(scarMesh);
        }
        if(scars)scars.SetActive(scarCount>0);
    }

}
