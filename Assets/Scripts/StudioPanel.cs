using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    static readonly string[] labNames={"地形笔刷","建筑编辑","据点范围","武器参数","对局规则","滑索路线"};
    static readonly string[] labHelp={"左键拖动绘制","点选场景中的建筑","点选旗标切换据点","可单独预览模型","可切换不同天气","点击放置两端"};
    int dragField;
    const int studioInk=0x091820,studioCard=0x102630,studioLine=0x2A414B;
    bool LabButton(string text,float x,float y,float w,float h=34,bool on=false,bool main=false,bool available=true,float font=0){
        bool hot=available&&Over(x,y,w,h);
        int back=main?gold:on?teal:hot?paper:studioLine;
        int front=!available?muted:on||main||hot?ink:paper;
        Box(x,y,w,h,back,available?1:.47f);
        if(hot&&main)Box(x+2,y+h-4,w-4,2,ink,.7f);
        Bold(text,x+w*.5f,y+h*.5f,font>0?font:w<36?18:h<31?13:15,front,1,available?1:.48f);
        return available&&Clicked(x,y,w,h);
    }
    // A continuous drag is one history entry, irrespective of frame rate.
    int LabSlider(int id,string label,int value,int low,int high,int tick,float y,string readout=null,bool track=true){
        float x=InspectorX+22,left=x+37,right=x+246;
        bool leftDown=LabButton("−",x,y+11,26,25,false,false,value>low);
        bool rightDown=LabButton("+",x+257,y+11,26,25,false,false,value<high);
        int pick=value;
        if(leftDown||rightDown)pick=Clamp(value+(rightDown?tick:-tick),low,high);
        if(Over(left-8,y+11,right-left+16,26)&&MayPress){
            pressed=false;dragField=id;
        }
        if(dragField==id){
            float raw=Lerp(low,high,InverseLerp(left,right,pointer.x));
            pick=Clamp(RoundToInt(raw/tick)*tick,low,high);
        }
        if(track&&pick!=value)RecordSetting(label);
        float f=InverseLerp(low,high,pick);
        int accent=dragField==id?gold:teal;
        Bold(label,x,y-2,15,paper);
        Text(readout??(value+"%"),x+282,y-2,15,accent,true,2);
        Box(left,y+22,right-left,3,0x3B525B);
        Box(left,y+22,(right-left)*f,3,accent);
        if(low<100&&high>100)Box(Lerp(left,right,InverseLerp(low,high,100))-.5f,y+19,1.4f,9,paper,.69f);
        float knob=Lerp(left,right,f);
        Box(knob-4,y+16,8,15,studioInk);Box(knob-3,y+17,6,13,accent);
        return pick;
    }
    void LabCaption(string title,float y){
        float x=InspectorX+22;
        Text(title,x,y,13,muted,true);
        Box(x+115,y-1,168,1,studioLine);
    }
    void LabPicker(string name,float y){
        float x=InspectorX+22;
        bool prev=LabButton("‹",x,y,32,36);
        bool next=LabButton("›",x+251,y,32,36);
        Bold(name,x+141.5f,y+18,17,paper,1);
        if(prev||next)CycleLab(prev?-1:1);
    }
    void LabEmblem(float x,float y,int tab,int c){
        if(tab==0){
            for(int j=0;j<3;j++){
                float v=y+j*6-3;
                Line(x-12,v,x-4,v-5,2,c);Line(x-4,v-5,x+5,v-.4f,2,c);Line(x+5,v,x+12,v-3,2,c);
            }
        }else if(tab==1){
            for(int j=0;j<3;j++)for(int i=0;i<2;i++)Box(x-11+i*12+(j==1?3:0),y-10+j*7,10,5,c);
        }else if(tab==2){
            Ring(x,y,10,2,c);Diamond(x,y,4,c);
            for(int j=-1;j<=1;j+=2){Box(x-1,y+j*11-3,2,6,c);Box(x+j*11-3,y-1,6,2,c);}
        }else if(tab==3){
            Line(x-12,y+1,x+11,y-7,4,c);Line(x-4,y-3,x-3,y+5,4,c);
            Line(x-7,y+2,x-9,y+8,3,c);Line(x-2,y-6,x+4,y-8,2,c);
        }else{
            for(int j=-1;j<=1;j++){
                Box(x-11,y+j*8-1,22,2,c);
                Box(x+(j==0?4:-6)-2,y+j*8-4,4,8,c);
            }
        }
    }
    void LabHeader(){
        Box(0,0,W,76,studioInk,.977f);
        Box(0,75,W,1,teal,.42f);
        for(int j=0;j<3;j++)Slash(29+j*8,27,5,21,j==0?gold:paper,.27f);
        Bold("开发者模式",73,37,23,paper);
        Box(215,21,1,34,studioLine);
        if(LabButton(Location+"   ›",240,19,197,38))RequestDesign(LabAction.ChangeMap);
        if(LabButton((labGame==Battle.Breach?"逐区突破":"全域征服")+"   ›",445,19,124,38))SwitchLabMarkers();
        int accent=working.enabled?teal:muted;
        bool hot=Over(592,19,130,38);
        Box(592,19,130,38,hot?mid:studioLine,hot?.97f:.51f);
        Box(604,32,24,12,accent,.4f);Box(working.enabled?617:604,32,11,12,accent);
        Bold(working.enabled?"方案已开":"方案已关",640,38,15,accent);
        if(Clicked(592,19,130,38))EditRules("方案开关",()=>working.enabled=!working.enabled);
        float a=W-579;
        bool dirty=ChangesPending;
        Diamond(a,38,4,dirty?gold:muted);
        Bold(dirty?"有未保存修改":profileUnreadable?"使用默认值":"已同步",a+13,38,14,dirty?gold:muted);
        if(LabButton("撤销",W-455,19,70,38,false,false,past.Count>0))ChangeHistory(false);
        if(LabButton("重做",W-379,19,70,38,false,false,future.Count>0))ChangeHistory(true);
        Box(W-292,23,1,29,studioLine);
        if(LabButton("保存方案",W-274,19,109,38))SaveDesign();
        if(LabButton("保存并试玩",W-157,19,133,38,false,true))RequestDesign(LabAction.Play);
    }
    void LabNavigator(){
        const float x=22;
        Box(x,96,202,380,studioInk,.95f);
        Text("编 辑 工 具",x+19,121,14,muted,true);
        Bold("01 — 06",x+183,121,12,muted,2);
        Box(x+13,143,176,1,studioLine);
        for(int i=0;i<labNames.Length;i++){
            float y=153+53*i;
            bool active=(int)lab==i;
            bool hot=Over(x+10,y,182,50);
            int c=active?ink:hot?teal:paper;
            if(active||hot)Box(x+10,y,182,50,active?teal:mid);
            LabEmblem(x+35,y+25,i,c);
            Bold(labNames[i],x+61,y+25,17,c);
            Bold((i+1).ToString(),x+177,y+25,12,active?ink:muted,2,.84f);
            if(Clicked(x+10,y,182,50))SelectLab((LabTab)i);
        }
        float sy=H-284;
        if(lab==LabTab.Item){
            Box(x,sy,202,203,studioInk,.95f);
            EquipmentTabs(x,sy);
            return;
        }
        Box(x,sy,202,203,studioInk,.95f);
        Bold("场地定位",x+15,sy+22,14,muted);
        Text("点击移动",x+187,sy+22,12,teal,true,2);
        float left=x+10,top=sy+43,span=182,depth=145.6f,z=span/640;
        ui.Chart(left,top,span,depth,0,1,0,.5f,C(white));
        foreach(var f in LabSites){
            var s=ChartPoint(f.pos,left+91,top+72.8f,z,default);
            bool chosen=lab==LabTab.Zone&&f.id==labZone;
            Diamond(s.x,s.y,chosen?6:3.7f,chosen?gold:paper);
        }
        var cursor=ChartPoint(labCenter,left+91,top+72.8f,z,default);
        Ring(cursor.x,cursor.y,7,2,teal);
        Tri(cursor.x,cursor.y,4,labYaw,teal);
        if(Clicked(left,top,span,depth)){
            float u=Clamp((pointer.x-left-91)/z,-302,302);
            float v=Clamp((top+72.8f-pointer.y)/z,-234,234);
            labCenter=AtGround(u,v);
            if(lab==LabTab.Zone)NearestLabZone(labCenter,true);
            StudioMotion(0);
        }
    }
    void LabFooter(){
        Box(0,H-58,W,58,studioInk,.98f);
        float y=H-29;
        if(LabButton(vr?"B    返回主界面":"ESC    返回主界面",22,H-46,170))RequestDesign(LabAction.Lobby);
        Text(vr?"左杆 平移    右杆 缩放    左扳机 + 右杆 旋转    A 复位    X 旋转零件":focusedBody?"中键旋转    /    滚轮缩放    /    ←  →   切换装备    /    F   复位":
            "WASD 平移    空格 / Ctrl 升降    中键绕点    滚轮缩放    F 复位",220,y,14,paper,true);
        Text(vr?"右扳机 选择或编辑":"Ctrl + Z  撤销      Ctrl + Y  重做      Ctrl + S  保存",W-26,y,14,muted,true,2);
        if(Time.unscaledTime<studioTipUntil){
            Box(SceneX-200,H-116,400,37,ink,.97f);Box(SceneX-200,H-116,3,37,teal);
            Bold(studioTip,SceneX,H-98,15,paper,1);
        }else{
            var m=showBrush?hoverLand:labCenter;
            string line=focusedBody?LabModelTitle+"    /    "+tourParts+"  个积木组件":
                "X  "+m.x.ToString("0.0")+"      Z  "+m.z.ToString("0.0")+"      ·      视距  "+RoundToInt(labRange)+" m";
            Box(SceneX-151,H-112,302,31,ink,.84f);
            Text(line,SceneX,H-96,14,paper,true,1);
        }
    }
    void LabDialog(){
        float x=px-247,y=py-116;
        bool reset=pendingLab==LabAction.Reset;
        bool activate=pendingLab==LabAction.Play;
        bool damaged=pendingLab==LabAction.Replace;
        string title=reset?"恢复本页默认值":activate?"启用当前方案并试玩":damaged?"覆盖无法读取的方案":"先保存这次修改吗？";
        string[] pages={"这张地图的地形","这张地图的建筑和强度","当前模式的所有据点范围",labVehicle?"全部载具参数":"全部单兵武器参数","全局对局参数","当前地图两种玩法的滑索"};
        string detail=reset?"将还原"+pages[(int)lab]+"，可在编辑器内撤销。":activate?"当前方案已关闭。试玩时将启用并保存所有修改。":
            damaged?"原文件格式异常。覆盖会用当前方案替换原文件。":"切换场景或离开后，未保存的修改会丢失。";
        Box(0,0,W,H,ink,.72f);Box(x,y,494,231,studioInk);Box(x,y,494,3,gold);
        Bold(title,x+32,y+49,24,paper);
        Text(detail,x+32,y+103,15,muted);
        if(LabButton("取消",x+32,y+156,118,43))pendingLab=LabAction.None;
        if(!reset&&!activate&&!damaged&&LabButton("放弃修改",x+160,y+156,129,43))ConfirmDesign(false);
        if(LabButton(reset?"恢复默认":activate?"启用并试玩":damaged?"确认覆盖":"保存并继续",x+305,y+156,156,43,false,true))ConfirmDesign(true);
    }
    void StudioMenu(){
        bool modal=pendingLab!=LabAction.None;
        bool hadPress=pressed;
        if(modal)pressed=false;
        if(!HeldClick(0)&&dragField!=0)CompleteGesture();
        bool scene=OverScene&&dragField==0&&!labOrbit;
        if(lab==LabTab.Terrain){
            StudioTerrainInput(scene);BrushOverlay();
        }else if(lab==LabTab.Structure){
            if(!StudioSelectInput(scene&&!labOrbit))ConstructionInput(scene&&!labOrbit);
            if(build==BuildMode.Select)BatchOutlines();
        }else if(lab==LabTab.Zone)LabZones(scene);
        else if(lab==LabTab.Cable)CableStudioInput(scene);
        if(focusedBody&&labPreviewTexture){
            ui.sightPreview=labPreviewTexture;
            ui.SightPreview(0,0,W,H);
        }
        if(!focusedBody)Gradient(0,76,W,108,ink,.37f,0,true);
        LabHeader();if(transition)return;
        LabNavigator();
        Box(InspectorX,96,326,H-177,studioInk,.968f);
        Box(InspectorX,96,3,45,teal);
        Bold(labNames[(int)lab],InspectorX+22,122,20,paper);
        Text(lab==LabTab.Structure&&build!=BuildMode.Select?"左键编辑 · 中键绕点":labHelp[(int)lab],W-43,123,13,muted,true,2);
        Box(InspectorX+22,148,283,1,studioLine);
        if(lab==LabTab.Terrain)LandInspector();
        if(lab==LabTab.Structure)LotInspector();
        if(lab==LabTab.Zone)ZoneInspector();
        if(lab==LabTab.Item){
            if(LabButton(focusedBody?"关闭模型预览":"预览装备模型",SceneX-75,99,150,37,focusedBody)){
                if(focusedBody)CloseLabModel();else ModelInLab();
                StudioMotion(0);
            }
            if(labVehicle)VehicleInspector();else ItemInspector();
        }
        if(lab==LabTab.Rules)RulesInspector();
        if(lab==LabTab.Cable)CableInspector();
        if(LabButton("恢复本页默认值",InspectorX+22,H-132,283,34))RequestDesign(LabAction.Reset);
        LabFooter();
        if(!HeldClick(0))CompleteGesture();
        if(pendingLab!=LabAction.None){
            pressed=modal&&hadPress;
            LabDialog();
        }
    }
}
