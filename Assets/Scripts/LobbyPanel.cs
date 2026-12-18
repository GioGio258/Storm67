using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    const int blue=0x44D4FF,coral=0xFF704B,white=0xFFFFFF,paper=0xF5F6ED,gold=0xFFD643,ink=0x09161E,
              panel=0x122632,mid=0x23404B,muted=0xABC0C8,teal=0x59F5CC,green=0x9FE960;
    Slate67 ui;
    float W,H,px,py,hoverStart;
    bool pressed,confirm,forceScores;
    int confirmWhat,tempArena;
    int lobbyScale,lobbySide,lobbySkill,lobbyLength,lobbySuit;
    Battle lobbyMode;
    void DiscardSetup(){
        mode=lobbyMode;scale=lobbyScale;side=lobbySide;
        challenge=lobbySkill;length=lobbyLength;selected=lobbySuit;
    }
    Vector2 pointer;
    bool MayPress=>pressed&&Time.unscaledTime-lastChange>.11f;
    string[] presets={"流畅","均衡","精细"},modes={"全域征服","逐区突破"};
    const int DefaultLimit=2;
    static readonly int[] frameLimits={60,90,120,144,165,240,-1};
    static readonly string[] limitLabels={"60","90","120","144","165","240","不限"};
    int limitIndex=DefaultLimit,statsFrames;
    static bool showFrameStats;
    float statsSeconds;
    string statsLabel="";
    void SetFrameLimit(int index){
        limitIndex=index;
        if(!vr&&!exam)Application.targetFrameRate=frameLimits[limitIndex];
    }
    void RetryMap(bool other){
        if(transition||exam)return;
        if(other){
            arena=1-arena;
            nextSurvey=reopenLab=-1;
        }
        Restart(false);
    }
    void InitInterface(){
        ui=new Slate67();lens.overlay=ui;
    }
    void InterfaceKeys(){
        if(exam&&!vr)return;
        if(Key(KeyCode.F12))StartCoroutine(CapturePhoto());
        if(sightBench){SightBenchKeys();return;}
        if(!vr&&Key(KeyCode.K)&&(page==Page.Lobby||page==Page.Setup||page==Page.Deploy||
            page==Page.Pause&&!confirm&&!walking)){OpenSightBench();return;}
        if(page==Page.Studio){StudioKeys();return;}
        if(page==Page.Survey){SurveyKeys();return;}
        if(Key(KeyCode.Escape)){
            switch(page){
                case Page.Orders:PageTo(Page.Play);break;
                case Page.Play:case Page.Down:case Page.Deploy:Pause();break;
                case Page.Pause:if(confirm)confirm=false;else Resume();break;
                case Page.Record:case Page.Guide:case Page.Options:case Page.Setup:PageTo(returnTo);break;
                case Page.Results:Restart(false);break;
                case Page.Lobby:Quit();break;
            }
            return;
        }
        if(page==Page.Orders){
            if(cables.Count>0&&Key(KeyCode.L))cableLayer=!cableLayer;
            if(!vr&&!walking&&!cableLayer&&Key(KeyCode.B)){
                if(MusterLive){ClearSquadOrder(true);PageTo(Page.Play);}
                else if(CallMuster())PageTo(Page.Play);
                return;
            }
            if(Key(KeyCode.M)||Click(1))PageTo(Page.Play);return;
        }
        if(active&&Key(KeyCode.M)){cableLayer=false;PageTo(Page.Orders);return;}
        if(active&&!vr&&!walking&&Key(KeyCode.B))ToggleMuster();
        if(Key(KeyCode.P)&&active)hideHud=!hideHud;
        if(page==Page.Deploy&&Key(KeyCode.Space)&&InputReady)ChooseLift();
        if(page==Page.Lobby&&!vr&&arena==1&&Key(KeyCode.F7)){RequestRotundaWalk();return;}
        if(page==Page.Lobby&&Key(KeyCode.Alpha7)){EnterWalk();return;}
        if(page==Page.Lobby&&Key(KeyCode.T)){BeginSurvey(0);return;}
        if(walking){
            if(active&&cables.Count>0&&Key(KeyCode.L)){cableLayer=true;PageTo(Page.Orders);return;}
            if(active)WalkKeys();
            if(page==Page.Pause&&Key(KeyCode.Backspace)){WalkJump(walkIndex);return;}
            if(page==Page.Pause&&Key(KeyCode.H)){PageTo(Page.Guide);return;}
        }
        if(page==Page.Lobby&&Key(KeyCode.Tab)){TourNext();return;}
        if(page==Page.Lobby&&Key(KeyCode.L))PageTo(Page.Record);
        if(page==Page.Lobby&&Key(KeyCode.H))PageTo(Page.Guide);
        if(page==Page.Play&&Key(KeyCode.H)){pausedPage=Page.Play;PageTo(Page.Guide);}
        if(Key(KeyCode.Return)||Key(KeyCode.KeypadEnter)){
            if(page==Page.Lobby)EnterRound(true);
            else if(page==Page.Setup)ConfirmSetup();
            else if(page==Page.Deploy)Deploy();
            else if(page==Page.Results)Restart(true);
            else if(page==Page.Pause&&!confirm)Resume();
        }
        if(page==Page.Deploy||page==Page.Setup||page==Page.Lobby){
            if(Key(KeyCode.LeftArrow))ChangePrimary(-1);
            if(Key(KeyCode.RightArrow))ChangePrimary(1);
            for(int i=0;i<4;i++)if(Key((KeyCode)((int)KeyCode.Alpha1+i))){selected=i;Sound("mark",.28f);}
        }
    }
    void PrepareInterface(){
        if(ui==null)return;
        float scale=Min(Screen.width/1366f,Screen.height/768f);
        W=Screen.width/Max(.01f,scale);H=Screen.height/Max(.01f,scale);
        if(vr){W=VrW;H=VrH;}
        px=W*.5f;py=H*.5f;
        pointer=vr?vrPointer:exam?hoverPoint:new Vector2(Input.mousePosition.x/scale,(Screen.height-Input.mousePosition.y)/scale);
        pressed=Click(0);
        if(exam&&injectTap){pointer=tapLocation;pressed=true;injectTap=false;}
        ui.Start(W,H);
        if(!ready||transition){
            Box(0,0,W,H,ink);
            Logo(px-192,py-105,.93f);Text(sectorProblem??(Location+"     /     正在生成场地"),px,py+69,18,muted,true,1);
            if(sectorProblem==null)Bar(px-196,py+112,392,4,gold,progress);
            else if(!transition&&!exam){
                if(Button("重新读取","ENTER",px-295,py+110,185,true,46))RetryMap(false);
                if(Button("切换地图","TAB",px-96,py+110,185,false,46))RetryMap(true);
                if(Button("退出游戏","ESC",px+103,py+110,185,false,46))Quit();
            }
        }else if(sightBench)DrawSightBench();
        else if(exam&&routeOverlay)TrailPanel();
        else switch(page){
            case Page.Lobby:Lobby();break;
            case Page.Survey:SurveyMenu();break;
            case Page.Studio:StudioMenu();break;
            case Page.Setup:SetupMenu();break;
            case Page.Record:RecordMenu();break;
            case Page.Guide:GuideMenu();break;
            case Page.Options:OptionsMenu();break;
            case Page.Pause:PauseMenu();break;
            case Page.Deploy:DeployMenu();break;
            case Page.Orders:FullMap();break;
            case Page.Play:case Page.Down:
                if(!walking&&(Held(KeyCode.Tab)||forceScores))Scores(false);
                else if(!hideHud||page==Page.Down)Hud();
                break;
            case Page.Results:if(resultTable)Scores(true);else Debrief();break;
        }
        if(vr)PicoOverlay();
        else if(ready&&!exam&&!transition&&showFrameStats&&statsLabel.Length!=0&&
            !(hideHud&&page==Page.Play)){
            Box(W-183,2,180,21,ink,.82f);
            Text(statsLabel,W-12,12,14,teal,true,2);
        }
        ui.Build();
    }
    void Text(string s,float x,float y,float size,int color=paper,bool bold=false,int align=0,float alpha=1,float italic=0){
        ui.Text(s,x,y,size,C(color,alpha),size>45?2:bold?1:0,align,italic);
    }
    void Bold(string s,float x,float y,float size,int color=paper,int align=0,float a=1)=>Text(s,x,y,size,color,true,align,a);
    void Box(float x,float y,float w,float h,int col,float alpha=1){
        if(w<=0||h<=0||alpha<=0)return;
        ui.Shape(new Vector2(x,y),new Vector2(x+w,y),new Vector2(x+w,y+h),new Vector2(x,y+h),C(col,alpha));
    }
    void Gradient(float x,float y,float w,float h,int color,float a,float b,bool vertical=false){
        var c=C(color,a);var d=C(color,b);
        ui.Four(new Vector2(x,y),new Vector2(x+w,y),new Vector2(x+w,y+h),new Vector2(x,y+h),c,vertical?c:d,d,vertical?d:c);
    }
    void Slash(float x,float y,float w,float h,int col,float shear=.19f,float alpha=1){
        float s=shear*h;
        ui.Shape(new Vector2(x+s,y),new Vector2(x+w+s,y),new Vector2(x+w,y+h),new Vector2(x,y+h),C(col,alpha));
    }
    void Line(float x,float y,float u,float v,float width,int col,float alpha=1){
        Vector2 a=new Vector2(x,y),b=new Vector2(u,v);var p=Vector2.Perpendicular((b-a).normalized)*(.5f*width);
        ui.Shape(a-p,b-p,b+p,a+p,C(col,alpha));
    }
    void Tri(float x,float y,float r,float angle,int color,float alpha=1){
        float k=angle*Deg2Rad;
        Vector2 a=new Vector2(x,y),up=new Vector2(Sin(k),-Cos(k)),rt=new Vector2(Cos(k),Sin(k));
        Vector2 apex=a+up*r;
        ui.Shape(apex,a-up*r*.63f+rt*r*.746f,a-up*r*.403f,a-up*r*.63f-rt*r*.746f,C(color,alpha));
    }
    void Ring(float x,float y,float r,float thick,int color,float part=1,float alpha=1,float first=0){
        int n=Max(1,CeilToInt(part*48));float prev=first;
        for(int i=0;i<n;i++){
            float a=first+(i+1)*2*PI*part/n;
            Vector2 v=new Vector2(Sin(prev),-Cos(prev)),u=new Vector2(Sin(a),-Cos(a)),c=new Vector2(x,y);
            ui.Shape(c+v*r,c+u*r,c+u*(r-thick),c+v*(r-thick),C(color,alpha));
            prev=a;
        }
    }
    void Diamond(float x,float y,float r,int col,float alpha=1){
        ui.Shape(new Vector2(x,y-r),new Vector2(x+r,y),new Vector2(x,y+r),new Vector2(x-r,y),C(col,alpha));
    }
    void Bar(float x,float y,float w,float h,int col,float value){
        Box(x,y,w,h,white,.192f);Box(x,y,w*Clamp01(value),h,col);
    }
    void Cross(float x,float y,float size,int col){Box(x-size,y-.29f*size,2*size,.58f*size,col);Box(x-.29f*size,y-size,.58f*size,2*size,col);}
    void RoleGlyph(int role,float x,float y,float s,int c){
        if(role==0){
            for(int i=-1;i<=1;i++){
                float h=y+i*.607f*s;
                Line(x-s*.87f,h+.222f*s,x,h-.295f*s,s*.27f,c);Line(x,h-.295f*s,x+s*.87f,h+.222f*s,s*.27f,c);
            }
        }else if(role==1)Cross(x,y,s*.872f,c);
        else if(role==2){
            for(int i=-1;i<=1;i++)Box(x+s*(i*.62f-.241f),y-s*(i==0?.97f:.667f),.472f*s,(i==0?1.848f:1.55f)*s,c);
        }else{
            Diamond(x,y,1.121f*s,c);Diamond(x,y,.698f*s,ink);Diamond(x,y,.348f*s,c);
        }
    }
    void Logo(float x,float y,float size){
        void Tile(float u,float v,float w,float h,int color=gold)=>Slash(x+size*(u+(114-v-h)*.157f),y+size*v,size*w,size*h,color,.157f);
        Tile(0,0,81,22);Tile(0,22,25,92);Tile(22,47,59,19);Tile(56,66,25,48);Tile(23,92,42,22);
        Tile(90,0,83,22);
        for(int j=0;j<46;j++)Tile(148-j*.818f,22+2*j,25,2.1f);
        Tile(1,73,91,3,ink);Tile(146,34,32,3,ink);
        Text("风云",x+194*size,y+52*size,112*size,paper,true,0,1,.158f);
    }
    bool Over(float x,float y,float w,float h)=>pointer.x>=x&&pointer.y>=y&&pointer.x<x+w&&pointer.y<y+h;
    bool Clicked(float x,float y,float w,float h){
        if(!MayPress||!Over(x,y,w,h))return false;
        pressed=false;Sound("mark",.318f);return true;
    }
    bool Button(string title,string hint,float x,float y,float w,bool major=false,float h=53){
        bool over=Over(x,y,w,h);
        int color=major||over?ink:paper;
        if(major||over){
            Box(x,y,w-12,h,over?paper:gold);Box(x+w-12,y,12,h-12,over?paper:gold);
            ui.Shape(new Vector2(x+w-12,y+h-12),new Vector2(x+w,y+h-12),new Vector2(x+w-12,y+h),new Vector2(x+w-12,y+h),C(over?paper:gold));
        }else{
            Box(x,y,w,h,panel,.86f);Box(x,y,3,h,muted,.45f);
        }
        Bold(title,x+24,y+h*.482f,major?21:18,color);
        if(vr)hint=hint switch {
            "ESC"=>page==Page.Lobby?"":page==Page.Deploy?"菜单":"B",
            "ENTER" or "ENTER   ›"=>"A", "L"=>"X", "H"=>"Y",_=>""
        };
        if(hint.Length>0)Bold(hint,x+w-25,y+h*.5f,14,major||over?ink:muted,2);
        else Tri(x+w-29,y+h*.5f,8,90,color);
        return Clicked(x,y,w,h);
    }
    void TourNext(){
        if(transition||playing||page!=Page.Lobby)return;
        arena=1-arena;Restart(false);
    }
    void Lobby(){
        float x=82,y=py-281;
        Gradient(0,0,W*.72f,H,0x06121C,.983f,0);
        Gradient(0,0,W*.52f,H,0x07141D,.81f,0);
        Gradient(0,H-183,W,183,0x04121B,0,.91f,true);
        Gradient(0,0,W,94,ink,.68f,0,true);
        for(int i=0;i<3;i++)Slash(x+9*i,43,5,14,i==0?gold:paper,.322f);
        Bold("F E N G Y U N     /     6 7",x+41,49,14,white);
        Diamond(W-271,49,5.6f,teal);Bold("本地对局",W-253,48,15,paper);
        StudioEntry();if(page!=Page.Lobby)return;
        Logo(x+2,y+7,1.143f);
        for(int j=0;j<4;j++)Slash(x+j*7,y+173,4,13,gold,.314f);
        Bold(Location+"     /     "+ModeName+"     /     "+teamSize+"  对  "+teamSize,x+45,y+178,19,paper);
        if(vr){
            Box(px-214,28,428,43,ink,.82f);
            Bold("右手指向  ·  扳机选择       A  确认       Y  操作指南",px,49,17,teal,1);
        }
        float b=y+229;
        if(Button("快速参战","ENTER   ›",x,b,351,true,62))EnterRound(true);
        if(Button("自定义对局","",x,b+72,351,false,49))ShowSetup();
        if(Button("战斗履历     "+RankCount(honors)+" / 8","L",x,b+130,351,false,49))PageTo(Page.Record);
        if(Button("操作指南","H",x,b+188,351,false,49))PageTo(Page.Guide);
        if(Button("游戏设置","",x,b+246,351,false,49))PageTo(Page.Options);
        if(Button("退出游戏","ESC",x,b+304,351,false,49))Quit();
        // The entire alternate sector is one click away, without opening setup.
        float sx=x+382,sy=H-62;
        bool over=Over(sx,sy,302,38);
        Box(sx,sy,302,38,over?paper:ink,over?1:.754f);
        Box(sx,sy,58,38,over?gold:mid);
        Bold(vr?"右握":"TAB",sx+29,sy+19,15,over?ink:gold,1);
        Bold("切换到  "+(arena==0?"拉斯维加斯大道":"威克岛"),sx+74,sy+19,16,over?ink:paper);
        Tri(sx+279,sy+19,6,90,over?ink:gold);
        if(Clicked(sx,sy,302,38))TourNext();
        if(SurveyControl("自由试走","7",sx-149,sy,139,38)){EnterWalk();return;}
        if(SurveyControl("实地预览","T",sx+312,sy,145,38,true))BeginSurvey(0);
        if(!vr&&arena==1&&SurveyControl("试走突破 2B","F7",sx+312,sy-45,187,37,true)){RequestRotundaWalk();return;}
        LoadoutSelector(W-416,H-188,328);
        Bold("出战兵种",W-416,H-123,14,muted);
        RoleGlyph(selected,W-402,H-77,13,gold);
        Bold(roles[selected],W-373,H-77,24,paper);
        for(int j=0;j<4;j++){
            float u=W-286+j*52;
            bool on=j==selected;
            Box(u,H-99,43,43,on?gold:ink,on?1:.74f);
            RoleGlyph(j,u+21.5f,H-77.5f,11.67f,on?ink:paper);
            if(Clicked(u,H-99,43,43))selected=j;
        }
#if STORM_PCVR
        Text(pcSim?"版本   0.11.0     /     电脑模拟":"版本   0.11.0     /     WINDOWS   ×64     /     OPENXR",x,H-43,13,muted,true);
#else
        Text(vr?"版本   0.11.0     /     PICO   4   ULTRA":"版本   0.12.0     /     WINDOWS   ×64",x,H-43,13,muted,true);
#endif
        Text(vr?"指向选择":"1 – 4   切换",W-87,H-123,14,muted,true,2);
    }
    float mx,my;
    void ShellMenu(string title,string type){
        mx=px-539;my=py-320;
        Box(0,0,W,H,0x05131E,.681f);
        Box(mx,my,1078,640,ink,.96f);Box(mx,my,1078,2,muted,.317f);Box(mx,my,133,4,gold);
        Bold(title,mx+41,my+52,31);
        Bold(type,mx+246,my+57,14,muted);
        if(Button("返回","ESC",mx+891,my+27,146,false,45))PageTo(returnTo);
        Box(mx+39,my+94,1000,1,muted,.27f);
    }
    void ShowSetup(){
        lobbyScale=scale;lobbySide=side;lobbySkill=challenge;lobbyLength=length;
        lobbySuit=selected;lobbyMode=mode;
        tempArena=arena;PageTo(Page.Setup);
    }
    void ConfirmSetup(){
        teamSize=new[]{12,20,32}[scale];
        if(tempArena!=arena||Assault!=openedBreach){arena=tempArena;Restart(true);return;}
        if(side!=lobbySide)ChangePerspective();
        EnterRound();
    }
    int Tabs(string label,int selectedTab,string[] choices,float y,float width=720){
        float x=mx+217,w=width/choices.Length;
        Bold(label,mx+44,y+22,18,muted);
        int target=selectedTab;
        for(int i=0;i<choices.Length;i++){
            float u=x+i*w;
            bool on=i==selectedTab,over=Over(u,y,w-6,43);
            Box(u,y,w-6,43,on?gold:over?mid:panel);
            Bold(choices[i],u+w*.5f-3,y+21.5f,17,on?ink:paper,1);
            if(Clicked(u,y,w-6,43))target=i;
        }
        return target;
    }
    static readonly string[] mapChoices={"威克岛   /   潮滩与雷达站","拉斯维加斯大道   /   霓虹街区"};
    static readonly string[] sizeChoices={"12 对 12","20 对 20","32 对 32"};
    static readonly string[] baseChoices={"一号基地","二号基地"},breachChoices={"进攻方","防守方"};
    static readonly string[] skillChoices={"新兵","标准","精锐"},lengthChoices={"短局","常规","长局"};
    void SetupMenu(){
        ShellMenu("自定义对局","MATCH     /     67");
        mode=(Battle)Tabs("对局模式",(int)mode,modes,my+115,828);
        if(vr)Text(Assault?"突破":"征服",mx+217,my+181,16,muted);
        else{
            Bold("出战武器",mx+44,my+182,18,muted);
            Text(roles[selected]+"   /   "+gearType[picks[selected]],mx+232,my+182,16,paper);
            LoadoutSelector(mx+644,my+161,394);
        }
        tempArena=Tabs("作战区域",tempArena,mapChoices,my+209,828);
        scale=Tabs("双方人数",scale,sizeChoices,my+266,828);
        side=Tabs("阵营",side,Assault?breachChoices:baseChoices,my+323,828);
        challenge=Tabs("电脑强度",challenge,skillChoices,my+380,828);
        length=Tabs("对局时长",length,lengthChoices,my+437,828);
        Text("天气采用地图设定；可在开发者模式的「全局规则」中更改。",mx+44,my+513,16,muted);
        for(int i=0;i<4;i++){
            float x=mx+41+i*147,y=my+565;
            Box(x,y,138,48,i==selected?mid:panel);RoleGlyph(i,x+26,y+24,10,i==selected?gold:muted);
            Bold(roles[i],x+53,y+24,17,i==selected?gold:paper);
            if(Clicked(x,y,138,48))selected=i;
        }
        if(Button("进入部署","ENTER",mx+727,my+563,311,true,51))ConfirmSetup();
    }
    float Slider(string title,float y,float value,float lo,float hi,string text){
        float x=mx+229;
        Bold(title,mx+41,y,18);
        Bar(x,y-2,626,5,teal,(value-lo)/(hi-lo));
        Box(x+626*(value-lo)/(hi-lo)-4,y-10,8,21,paper);
        Bold(text,mx+1028,y,19,paper,2);
        if(Over(x-12,y-27,651,54)&&HeldClick(0))value=Lerp(lo,hi,Clamp01((pointer.x-x)/626));
        return value;
    }
    static readonly string[] ridePrivacy={"关闭","开启"};
    void OptionsMenu(){
        ShellMenu("游戏设置","SYSTEM     /     67");
        int setting=Tabs("画质",detail,presets,my+109,817);
        if(setting!=detail){detail=setting;ApplyQuality();}
        lockVehicle=Tabs("锁定载具",lockVehicle?1:0,ridePrivacy,my+170,388)==1;
        Text(lockVehicle?"禁止上车":"允许加入",mx+626,my+192,15,lockVehicle?gold:muted);
        sensitivity=Slider(vr?"载具转向灵敏度":"鼠标灵敏度",my+256,sensitivity,.2f,3.7f,sensitivity.ToString("F2"));
        fieldOfView=Slider(vr?"瞄具视野":"垂直视野",my+318,fieldOfView,55,94,RoundToInt(fieldOfView)+"°");
        shakeScale=Slider(vr?"观战画面震动":"镜头震动",my+380,shakeScale,0,1,RoundToInt(shakeScale*100)+"%");
        volume=Slider("主音量",my+442,volume,0,1,RoundToInt(volume*100)+"%");
        musicLevel=Slider("音乐",my+504,musicLevel,0,1,RoundToInt(musicLevel*100)+"%");
        AudioListener.volume=volume;
        if(vr)Text("同时按住两个摇杆可重新居中",mx+40,my+591,16,muted);
        else{
            Text("F9  帧率显示    /    Alt + Enter  全屏",mx+1028,my+192,14,muted,true,2);
            int index=Tabs("帧率上限",limitIndex,limitLabels,my+567,591);
            if(index!=limitIndex)SetFrameLimit(index);
        }
        if(Button("恢复默认","",mx+824,my+563,209,false,51)){
            if(!vr)SetFrameLimit(DefaultLimit);
            lockVehicle=false;sensitivity=1;detail=vr?0:1;volume=.72f;musicLevel=.55f;fieldOfView=73;shakeScale=.74f;ApplyQuality();
        }
    }
    void GuideMenu(){
        if(vr){PicoGuide();return;}
        ShellMenu("操作指南","FIELD GUIDE     /     67");
        Bold("K   瞄具改装",mx+578,my+462,18,teal);
        Text("在主菜单、对局设置、部署或暂停时打开",mx+578,my+496,16,muted);
        Bold("[    ]   快速切换当前武器的瞄具",mx+578,my+544,17,paper);
        string[] labels={"W A S D","Shift  /  空格","Ctrl  /  C  /  Z","鼠标左  /  右","1  /  2  /  R","3  /  4  /  G","F  /  I","Q  /  M  /  Tab","E  /  F","V  /  P  /  F12","空格  /  Ctrl","X   /   Esc","B"};
        string[] lines={"移动 / 驾驶","冲刺 / 跳跃","蹲伏 / 卧倒","射击 / 瞄准","武器 / 换弹","装备 / 投掷","出刀 / 检视","标记 / 地图 / 战绩","上下车 / 缆绳 / 换座","视角 / 界面 / 截图","制动 / 升降","长按特殊配备 / 暂停","小队集结 / 取消集结"};
        for(int i=0;i<labels.Length;i++){
            float y=my+133+i*40.75f;
            Bold(labels[i],mx+43,y,16,teal);Text(lines[i],mx+210,y,16);
            Box(mx+42,y+21,472,1,muted,.119f);
        }
        for(int i=0;i<4;i++){
            float x=mx+557,y=my+118+i*76;
            Box(x,y,481,66,panel);RoleGlyph(i,x+32,y+33,13,gold);
            Bold(roles[i]+"   3 / 4 / X   "+ClassGear(i),x+61,y+33,15);

        }
                                            }
    void PauseMenu(){
        Gradient(0,0,W,H,ink,.97f,.42f);
        float x=91,y=py-293;
        Bold("暂停",x,y+23,48);
        if(walking){WalkPause(x,y);return;}
        Text(Location+"  /  "+ModeName+"    ·    "+Clock(remaining),x,y+86,18,teal,true);
        if(confirm){
            Bold(confirmWhat==2?"撤回并重新部署？":confirmWhat==0?"返回主界面？":"重新开局？",x,y+172,27);
            Text(confirmWhat==2?"3 秒后部署":"本局结束",x,y+227,18,muted);
            if(Button("继续本局","ESC",x,y+274,350,true))confirm=false;
            if(Button(confirmWhat==2?"确认撤回":"确认离开","",x,y+342,350)){confirm=false;if(confirmWhat==2)Recall();else Restart(confirmWhat!=0);}
            return;
        }
        if(Button("继续","ESC",x,y+143,356,true))Resume();
        if(Button("操作指南","",x,y+208,356))PageTo(Page.Guide);
        if(Button("游戏设置","",x,y+273,356))PageTo(Page.Options);
        if(!vr){
            int gun=BenchWeapon();
            var optic=sightList[installed[gun].index];
            float left=x+380;
            Box(left,y+143,322,119,ink,.84f);
            Box(left,y+143,322,2,teal);
            Bold(marks[gun],left+20,y+181,23,paper);
            Bold(gearType[gun],left+302,y+181,15,muted,2);
            Bold(optic.title,left+20,y+229,17,teal);
            Bold(optic.Label,left+302,y+229,18,teal,2);
            if(Button("瞄具改装","K",left,y+273,322))OpenSightBench();
        }
        if(pausedPage==Page.Play&&player.Live){
            if(Button("重新部署","",x,y+338,356)){confirm=true;confirmWhat=2;}
            y+=65;
        }
        if(Button("重新开局","",x,y+338,356)){confirm=true;confirmWhat=1;}
        if(Button("返回主界面","",x,y+403,356)){confirm=true;confirmWhat=0;}
        if(Button("退出游戏","",x,y+468,356))Quit();
    }
}
