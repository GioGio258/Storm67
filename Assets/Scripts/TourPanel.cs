using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    bool SurveyControl(string label,string key,float x,float y,float width,float height,bool major=false){
        bool over=Over(x,y,width,height);
        int color=over||major?ink:paper;
        Box(x,y,width,height,over?paper:major?gold:ink,over||major?1:.82f);
        if(major)Slash(x+width-10,y+height-10,6,10,ink,.5f,.5f);
        if(vr)key=key switch {"ESC"=>"B","空格"=>"A","R"=>"X","E"=>"→","Q"=>"←",_=>""};
        if(key.Length>0){
            float cap=key.Length==1?29:key.Length<=3?46:65;
            Box(x+8,y+7,cap,height-14,color,.135f);
            Bold(key,x+8+cap*.5f,y+height*.494f,14,color,1);
            Bold(label,x+cap*.5f+width*.5f+5,y+height*.49f,16,color,1);
        }else Bold(label,x+width*.5f,y+height*.49f,17,color,1);
        return Clicked(x,y,width,height);
    }
    void SurveyMenu(){
        if(cleanView)return;
        float x=47;
        Gradient(0,0,W,157,ink,.91f,0,true);
        Gradient(0,H-264,W,264,ink,0,.958f,true);
        Gradient(0,H-116,W,116,ink,.013f,.74f,true);
        for(int i=0;i<3;i++)Slash(x+9*i,46,5,14,i==0?gold:paper,.322f);
        Bold("实地预览",x+40,53,22);
        Bold(" /    "+Location,x+143,53,17,teal);
        for(int i=0;i<tourTabs.Length;i++){
            float u=px-322+i*93;
            bool available=i==6||TourTabAvailable(i);
            bool on=tourTab==i,over=available&&Over(u,31,86,44);
            Box(u,31,86,44,on?gold:over?mid:ink,on?1:available?.72f:.4f);
            Bold((i+1).ToString(),u+17,53,13,on?ink:muted,1);
            Bold(tourTabs[i],u+52,52,17,on?ink:available?paper:muted,1);
            if(available&&Clicked(u,31,86,44)){
                if(i==6){EnterWalk();return;}
                SelectExhibit(i);
            }
        }
        if(SurveyControl("切换地图","TAB",W-335,32,144,42)){RefreshSurvey(true);return;}
        if(SurveyControl("返回","ESC",W-182,32,135,42)){ExitSurvey(false);return;}

        int k=ExhibitIndex;
        string heading,status,action;
        int accent=teal;
        bool busy=TourBusy;
        if(tourTab==0){
            heading=Location;
            status=k==0?(arena==0?"海岛   /   潮滩与雷达站":"城区   /   霓虹街区"):
                k==1?"鸟瞰   /   主战区":arena==0?"街景   /   西桥头":"街景   /   星光大道";
            action=TourTabAvailable(1)?"查看桥梁":"查看据点";
        }else if(tourTab==1&&Remade){
            heading=SurveyRemadeBridge.name;
            status="桥面预览    /    仅观察";
            action="下一座桥";
        }else if(tourTab==1){
            var bridge=SurveyBridge;
            bool lost=bridge.ruin,fix=mending.Count>0;
            heading=bridge.label;int n=0;
            for(int j=k*4;j<k*4+4;j++)if(!bridges[j].ruin)n++;
            status=(fix?"重构中":lost?"通行中断":"畅通")+"    /    "+n+" / 4 段连接";
            accent=lost&&!fix?gold:teal;
            action=arena==0?(busy?"桥面完好":"测试冲击"):busy?(fix?"重构中…":lost?"桥面断开":"已恢复"):lost?"重构桥面":"模拟断桥";
        }else if(tourTab==2){
            heading=Letter(k)+"    "+sites[k].name;
            int n=0;
            foreach(var wall in shelters)if(wall.site==k&&wall.body.enabled){n++;CoverMarker(wall);}
            status=(RemoveWakePost(k)?"开阔据点":SurveyPost.damaged?"受损":"完好")+"    /    "+n;
            action=busy?"冲击中…":SurveyPost.damaged||RemoveWakePost(k)&&n==0?"复原场地":RemoveWakePost(k)?"摧毁掩体":"破坏场景";
        }else if(tourTab==3){
            heading=SurveyLandmark;
            status="天气预览    /    "+weatherNames[weather];
            action=busy?"切换中…":"切换天气";
        }else{
            bool car=tourTab==4;
            bool depot=k==equipment.Length;
            heading=car?vehicles[k]:depot?"载具补给站":ItemLabel(k);
            string kind=car?(k==2||IsWing(k)?"空中":k==3&&arena==0?"水面":"地面"):depot?"场地设施":k<FirearmCount?gearType[k]+"   "+LensLabel(k):
                k==Knife?"通用近战":k>=Relay?"第四槽与现场装备":k>=Frag?"投掷物":roles[k<=Stim?0:k<=Torch?2:k<=Satchel?1:3]+"兵装备";
            status=kind+"    /    "+tourParts+" 个积木部件";
            action=car?"下个载具":"下一件";
        }
        Bold(status,x+2,H-167,17,accent);
        Text(heading,x,H-124,41,paper,true);
        Text("右键 旋转   滚轮 缩放   P 隐藏   F12 截图",x+1,H-37,14,muted,true);
        float right=W-47;
        if(ExhibitCount>1){
            float baseX=right-380;
            if(SurveyControl("上一个","Q",baseX,H-170,125,38))CycleExhibit(-1);
            Bold((k+1).ToString("00")+"    /    "+ExhibitCount.ToString("00"),right-190,H-151,18,paper,1);
            if(SurveyControl("下一个","E",right-125,H-170,125,38))CycleExhibit(1);
        }
        if(SurveyControl(action,"空格",right-380,H-118,188,51,!busy)&&!busy){TriggerExhibit();return;}
        if(SurveyControl("进入部署","ENTER",right-183,H-118,183,51)){ExitSurvey(true);return;}
        if(SurveyControl(tourDirty?"重置场地":"重置镜头","R",right-143,H-55,143,36)){
            if(tourDirty)RefreshSurvey(false);else SelectExhibit(tourTab);
        }
        Bold(vr?"指向选择":"7  试走",right-161,H-37,14,muted,2);
    }
    void CoverMarker(Shelter s){
        var v=cam.WorldToViewportPoint(s.point+Up(s.height+.091f));
        float x=v.x*W,y=(1-v.y)*H;
        if(v.z<.1f||x<52||x>W-52||y<115||y>H-18)return;
        float endpoint=Min(H-165,y);
        if(endpoint<y)Line(x,y,x,endpoint,1.3f,teal,.74f);
        Diamond(x,y,5,teal);y=endpoint;
        Line(x,y-5,x,y-22,1.4f,teal);
        Box(x-31,y-48,62,27,ink,.9f);
        Box(x-31,y-48,3,27,teal);
        Bold(s.tall?"高墙":"矮墙",x+1,y-35,15,teal,1);
    }
}
