using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    readonly string[] buildPresets={"方块","墙面","楼板","立柱"};
    readonly int[,] presetSize={{100,100,100},{200,300,50},{250,25,250},{50,300,50}};
    void ConstructionTabs(float x){
        for(int k=0;k<4;k++){
            float left=x+k*72;
            if(LabButton(buildLabels[k],left,214,67,34,(int)build==k)){
                CompleteGesture();ClearStudioSelection();build=(BuildMode)k;studioTipUntil=0;
            }
            if((int)build==k&&k>1)Box(left,245,67,3,k==2?coral:gold);
        }
    }
    void MaterialGrid(float x){
        int index=paintKind;
        var medium=panelKinds[index];
        Text("建筑材料",x,272,14,muted,true);
        Bold("硬度   "+Solids.Hardness[(int)medium].ToString("0.00"),x+282,272,14,teal,2);
        for(int i=0;i<6;i++){
            float u=x+(i%3)*96,y=289+36*(i/3);
            bool active=i==paintKind,hot=Over(u,y,91,32);
            Box(u,y,91,32,active?teal:hot?paper:studioLine);
            int c=panelColors[i];
            ui.Shape(new Vector2(u+10,y+11),new Vector2(u+19,y+7),new Vector2(u+28,y+11),new Vector2(u+19,y+15),Shade(C(c),1.23f));
            ui.Shape(new Vector2(u+10,y+11),new Vector2(u+19,y+15),new Vector2(u+19,y+25),new Vector2(u+10,y+21),C(c));
            ui.Shape(new Vector2(u+19,y+15),new Vector2(u+28,y+11),new Vector2(u+28,y+21),new Vector2(u+19,y+25),Shade(C(c),.73f));
            Bold(Solids.Names[(int)panelKinds[i]],u+57,y+16,14,active||hot?ink:paper,1);
            if(Clicked(u,y,91,32))paintKind=i;
        }
    }
    int PartMeasure(float x,float y,string name,int value){
        int tick=fineParts?5:25;
        int result=Clamp(RoundToInt((float)value/tick)*tick,tick,600);
        Text(name,x,y+14,14,muted,true);
        if(LabButton("−",x+69,y,29,28,false,false,result>tick))result-=tick;
        if(LabButton("+",x+254,y,29,28,false,false,result<600))result+=tick;
        Bold((result*.01f).ToString("0.00")+" m",x+176,y+14,15,paper,1);
        return result;
    }
    void ConstructionInspector(float x){
        bool removing=build==BuildMode.Remove;
        if(!removing)MaterialGrid(x);
        else{
            Text("拆除范围",x,274,14,muted,true);
            Bold("红框内移除",x+283,274,14,coral,2);
            
            
        }
        if(build!=BuildMode.Add){
            if(LabButton("按尺寸",x,372,139,31,!singlePiece))singlePiece=false;
            if(LabButton("整件",x+144,372,139,31,singlePiece))singlePiece=true;
        }else{
            for(int i=0;i<4;i++){
                bool current=partWidth==presetSize[i,0]&&partHeight==presetSize[i,1]&&partDepth==presetSize[i,2];
                if(LabButton(buildPresets[i],x+72*i,372,67,31,current)){
                    partWidth=presetSize[i,0];partHeight=presetSize[i,1];partDepth=presetSize[i,2];
                }
            }
        }
        partWidth=PartMeasure(x,415,"宽度",partWidth);
        partHeight=PartMeasure(x,451,"高度",partHeight);
        partDepth=PartMeasure(x,487,"厚度",partDepth);
        if(LabButton("旋转  R",x,526,91,32))RotatePart();
        if(LabButton("25 cm",x+96,526,91,32,!fineParts))fineParts=false;
        if(LabButton("5 cm",x+192,526,91,32,fineParts))fineParts=true;
        
        int n=0;
        foreach(var e in plan)if(e.map==arena)n++;
        Text(vr?"中键聚焦    Q / E 升降":"中键绕点    空格 / Ctrl 升降",x,607,13,muted);
        Bold(n+" 处改动",x+283,607,13,teal,2);
    }
}
