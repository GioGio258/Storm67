using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Pull the report from the same live objects as the collider and repairs.
    void Infrastructure(float x,float y){
        const float width=169;
        Box(x,y,width,4,gold);
        Bold("桥梁通行",x,y+29,20);
        for(int i=0;i<bridges.Count;i+=4){
            float top=y+54+i*21;
            int missing=0;bool fixing=false;
            Box(x,top,width,74,panel,.86f);
            for(int j=0;j<4;j++){
                var h=bridges[i+j];bool active=mending.Contains(h.index);
                if(h.ruin)missing++;
                fixing|=active;
                int col=active?teal:h.ruin?gold:0x79B7A7;
                float u=x+10+j*38;
                Box(u,top+42,34,19,ink,.96f);
                if(h.ruin){
                    if(active)Cross(u+17,top+51,6,teal);
                    else{
                        Line(u+11,top+46,u+23,top+57,2,gold);
                        Line(u+11,top+57,u+23,top+46,2,gold);
                    }
                }else{
                    Box(u,top+51,34,6,mid);
                    Box(u,top+51,34*h.Health(0),6,col);
                    Box(u+6,top+47,22,1,col);
                }
            }
            Bold(bridges[i].label,x+10,top+21,16,paper);
            Bold(fixing?"重构中":missing>0?"已断":"畅通",x+width-11,top+21,14,fixing?teal:missing>0?gold:muted,2);
        }
        y+=bridges.Count*21+65;
        Bold(arena==0?"永久桥梁":"工程兵  /  4",x+1,y+8,15,teal);
        
        
    }
    void ProtectionPanel(float x,float y){
        const float width=169;
        Box(x,y,width,4,teal);
        Bold("据点掩护",x,y+29,20,paper);
        for(int k=FirstActive;k<FirstActive+VisibleCount;k++){
            var h=watchposts[k];float top=y+54+(k-FirstActive)*58;
            Box(x,top,width,50,panel,.86f);
            int c=h.ruin?gold:h.damaged?0xF5C779:muted;
            Diamond(x+23,top+25,14,TintOf(sites[k].owner));
            Bold(Letter(k),x+23,top+24,14,ink,1);
            Bold(sites[k].name,x+44,top+16,15,paper);
            Text(h.ruin?"无哨站":h.damaged?"门窗受损":"哨站完好",x+44,top+35,13,c);
            for(int j=0;j<3;j++){
                int m=k*3+j;
                Box(x+125+10*j,top+30,7,9,shelters[m].body.enabled?teal:mid);
            }
        }
        y+=71+VisibleCount*58;
        Box(x,y,width,85,mid,.434f);
        Box(x+12,y+15,4,15,paper);Box(x+19,y+15,4,15,paper);
        Bold("可破坏掩体",x+31,y+23,16,teal);
        
        
        Box(x,y+94,width,83,mid,.434f);
        Cross(x+20,y+115,8,teal);
        Bold("载具补给站",x+37,y+115,16,teal);
        
        
    }

}
