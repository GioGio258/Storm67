using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    const int CW=1280,CH=1024;
    Color32[] chartBase,chartPixels;
    static float MX(float x)=>.5f+x/640f;
    static float MY(float z)=>.5f+z/512;
    void SetupCharts(){
        ui.map=new Texture2D(CW,2*CH,TextureFormat.RGBA32,false){wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
        chartBase=new Color32[CW*CH];chartPixels=new Color32[CW*CH];
        for(int j=0;j<CH;j++)for(int i=0;i<CW;i++){
            int t=i+j*CW;
            float x=(i-CW/2)*.5f,z=(j-CH/2)*.5f;
            // Base stores what is actually underneath the spans. Their current state is overlaid below.
            bool surface=arena==1||Soil(x,z)>WaterY-.27f;
            int c=!surface?0x0B2639:RoadAt(x,z)?0x687986:arena==0?0x354D50:0x5D514B;
            Color baseCol=C(c);
            if(!surface){
                if(Soil(x+2,z)>WaterY-.27f||Soil(x-2,z)>WaterY-.27f||Soil(x,z+2)>WaterY-.27f||Soil(x,z-2)>WaterY-.27f)baseCol=C(0x14435B);
            }else{
                float factor=.92f+.22f*PerlinNoise(x*.123f,z*.121f)+Height(x,z)*.013f;
                int roof=onChart[t]&127;
                if((onChart[t]&128)!=0)baseCol=Color.Lerp(C(0x69757B),C(0xBAD1D9),Clamp01(roof*.016f));
                else if(roof>14)baseCol=Color.Lerp(baseCol,C(0xABBAC3),.207f);
                baseCol=Shade(baseCol,factor);
            }
            if(i%56==0||j%56==0)baseCol=Color.Lerp(baseCol,C(0x95BECE),.117f);
            chartBase[t]=baseCol;
        }
        BuildOuterChart();ShowFrontMask();RefreshCharts();
    }
    void ChartShell(Shell a,int col){
        if(a.ruin)return;
        int i0=Clamp(FloorToInt(CW/2+2*a.origin.x-a.width),0,CW-1),i1=Clamp(CeilToInt(CW/2+2*a.origin.x+a.width),0,CW-1);
        int j0=Clamp(FloorToInt(CH/2+2*a.origin.z-a.depth),0,CH-1),j1=Clamp(CeilToInt(CH/2+2*a.origin.z+a.depth),0,CH-1);
        Color32 c=C(col),d=C(a.span?col:0x283941);
        for(int j=j0;j<=j1;j++)for(int i=i0;i<=i1;i++){
            bool rim=i==i0||j==j0||i==i1||j==j1;
            chartPixels[i+j*CW]=rim?d:c;
        }
    }
    void RefreshCharts(){
        if(!ui.map)return;
        System.Array.Copy(chartBase,chartPixels,chartBase.Length);
        foreach(var s in shelters){
            if(!s.Standing)continue;
            int x0=RoundToInt(CW/2+2*s.point.x),z0=RoundToInt(CH/2+2*s.point.z);
            int dx=Abs(s.along.x)>.5f?4:1,dz=dx==4?1:4;
            for(int j=z0-dz;j<=z0+dz;j++)for(int x=x0-dx;x<=x0+dx;x++)chartPixels[x+j*CW]=C(0xD9DFBD);
        }
        foreach(var a in blocks)ChartShell(a,0x899899);
        foreach(var a in barriers)ChartShell(a,a.span?0x96A6AF:a.rubble?0x414849:0x657879);
        ui.map.SetPixels32(0,0,CW,CH,chartPixels);ui.map.Apply();
    }
    Vector2 ChartPoint(Vector3 p,float x,float y,float zoom,Vector3 center)=>new Vector2(x+(p.x-center.x)*zoom,y+(center.z-p.z)*zoom);
    void FlagIcon(Site a,float x,float y,float radius,bool pick=false){
        int col=a.closed?0x758993:TintOf(a.owner);
        if(pick)Ring(x,y,radius+8,2,gold);
        if(a.Contested||a.Hot)Ring(x,y,radius+3,2,coral,1,.57f+.38f*Sin(Time.time*11));
        Diamond(x,y,radius+2,ink);Diamond(x,y,radius,col);
        if(a.owner<0||a.closed)Diamond(x,y,radius-3,ink);
        Bold(Letter(a.id),x,y-.5f,radius*.949f,a.owner<0||a.closed?paper:ink,1);
        if(!a.closed&&Abs(a.balance)<.99f&&Abs(a.balance)>.02f){
            Box(x-radius,y+radius+2,2*radius,3,ink);
            Box(x-radius,y+radius+2,2*radius*Abs(a.balance),3,TintOf(a.balance>0?0:1));
        }
    }
    bool Mappable(Unit u){
        if(!u.Live||u==player||u.ride!=null)return false;
        return u.team==side||Time.time<u.spotted;
    }
    Site mapHint;
    void CaptureHint(Site a,float x,float y){
        int c=a.layered?gold:teal;
        Box(x-178,y-18,356,36,ink,.96f);
        Box(x-178,y-18,4,36,c);
        if(a.layered){
            for(int i=0;i<3;i++)Box(x-162,y+5-i*6,16,2.6f,i==0?c:muted);
        }else{
            Box(x-162,y+6,16,2.6f,c);
            Box(x-155,y-4,2,10,c);Tri(x-154,y-6,4,0,c);
        }
        Bold(Letter(a.id)+"  "+a.name,x-134,y,15,paper);
        string range=!a.layered?"露天    高度不限":Drain(a.id)&&a.tolerance==3?"多层    隧道内占领":"多层    旗点地面 ±"+a.tolerance.ToString("0.#")+" m";
        Bold(range,x+161,y,15,c,2);
    }
    Vector3 ChartCenter=>Naval?(WideChart?XZ(-144,208):XZ(-200,210)):default;
    float ChartWidth=>Naval?(WideChart?1640:1380):WideChart?1180:640;
    float ChartHeight=>Naval?ChartWidth*.8f:WideChart?944:512;
    float OverviewZoom(float w,float h)=>Min(w/ChartWidth,h/ChartHeight);
    void DrawMap(float x,float y,float w,float h,bool mini=false,bool interactive=false){
        if(!mini)mapHint=null;
        bool dropMap=mini&&ShowDropCue;
        bool mortarMap=mini&&mortarArc&&active&&Seat!=null&&player.seat==1&&Seat.passenger==player&&Mounted(Seat,1)==MountMode.Mortar;
        var center=mini?(mortarMap?arcEnd:Focus):ChartCenter;
        bool wide=WideChart||Naval&&(!mini||Offshore(center));
        float z=mini?(wide?(Seat!=null&&Seat.Air?.54f:.831f):1.375f):OverviewZoom(w,h);
        if(dropMap){
            // Keep both icons visible without moving the player's minimap origin.
            var delta=dropPreviewPoint-center;
            z=Min(z,Min((w*.5f-14)/Max(1,Abs(delta.x)),(h*.5f-14)/Max(1,Abs(delta.z))));
        }
        if(!mini){w=z*ChartWidth;h=z*ChartHeight;}
        float U(float u)=>wide?.5f+u/(Naval?CW*2:CW):MX(u);
        float VMap(float v)=>wide?.75f+v/(Naval?CH*4:CH*2):MY(v)*.5f;
        ui.Chart(x-w/2,y-h/2,w,h,U(center.x-w/(2*z)),U(center.x+w/(2*z)),VMap(center.z-h/(2*z)),VMap(center.z+h/(2*z)),C(white,mini?.925f:1));
        // Keep the island's high-resolution front mask on the offshore atlas.
        if(Naval&&wide&&!mini&&!WideChart)
            ui.Chart(x-(320+center.x)*z,y-(256-center.z)*z,640*z,512*z,0,1,0,.5f,C(white));
        Box(x-w/2,y-h/2,w,1,muted,.462f);Box(x-w/2,y+h/2,w,1,muted,.462f);
        if(!mini&&cables.Count>0&&page==Page.Orders&&cableLayer){CableOverlay(x,y,z,w,h);return;}
        bool show(Vector2 q)=>Abs(q.x-x)<w/2-5&&Abs(q.y-y)<h/2-5;
        Vector2 At(Vector3 p)=>ChartPoint(p,x,y,z,center);
        if(Seat!=null&&Seat.Air||page==Page.Deploy&&(deployCar==2||deployCar==WingIndex))AirfieldChart(x,y,z,center,w,h,mini);
        else DepotChart(x,y,z,center,w,h,mini);
        if(cables.Count>0&&(mini||page==Page.Orders||Naval&&page==Page.Deploy))CableChart(x,y,z,center,w,h,mini);
        foreach(var span in bridges){
            if(!span.ruin)continue;
            var mark=At(span.origin);if(!show(mark))continue;
            bool pending=mending.Contains(span.index);
            int c=pending?teal:gold;
            float size=mini?5.8f:8;
            Diamond(mark.x,mark.y,size+2,ink);
            if(pending)Cross(mark.x,mark.y,size*.67f,c);
            else for(int j=-1;j<=1;j+=2){
                float half=size*.5f;
                Line(mark.x-half,mark.y-j*half,mark.x+half,mark.y+j*half,mini?1.87f:2.56f,c);
            }
        }
        if((order>=0||MusterLive)&&player.Live){
            var v=At(MusterLive?MusterPoint:sites[order].pos);var p=At(Focus);
            bool inView=show(v);
            if(mini){
                float f=Min((w*.49f)/Max(.001f,Abs(v.x-x)),(h*.49f)/Max(.001f,Abs(v.y-y)));
                if(f<1)v=Vector2.Lerp(p,v,f);
            }
            if(mini||inView&&show(p))Line(p.x,p.y,v.x,v.y,2,MusterLive?teal:gold,.75f);
            if(MusterLive&&(mini||inView)){
                MusterIcon(v.x,v.y,mini?8:12);
                if(!mini)Bold("小队集结",v.x,v.y-22,15,teal,1);
            }
        }
        foreach(var a in actors){
            Vector2 v=At(a.Pos);if(!show(v))continue;
            if(a.Rescue&&a.team==side)Cross(v.x,v.y,4.6f,teal);
            if(!Mappable(a))continue;
            bool buddy=a.team==side&&a.squad==player.squad;
            int c=TintOf(a.team);
            if(buddy)Ring(v.x,v.y,6.6f,1,blue);
            if(a.team==side)Tri(v.x,v.y,mini?4.83f:5.537f,a.yaw,c);
            else{Diamond(v.x,v.y,6,ink);Diamond(v.x,v.y,4.6f,c);}
        }
        foreach(var r in fleet){
            if(!HullOnMap(r))continue;
            var v=At(r.pos);if(!show(v))continue;
            int col=TintOf(r.team);
            Box(v.x-4,v.y-4,9,9,ink);
            Box(v.x-2.7f,v.y-2.7f,6,6,col);
            if(r.Wing){
                var tip=Y(r.yaw)*Vector3.forward;float ax=tip.x,ay=-tip.z;
                for(int s=-1;s<=1;s+=2)Line(v.x+ax*9,v.y+ay*9,v.x-ax*4+ay*s*10,v.y-ay*4-ax*s*10,2.1f,white);
            }else if(r.Rotor)Box(v.x-9,v.y-1,18,2,white);
        }
        if(!mini){
            LabelSheet(x,y,z,w,h);RenderHQ(x,y,z,interactive);
            if(!walking&&!AttackFootDeploy&&(Assault||RallyNeeded(side)))DrawFronts(x,y,z,interactive);
        }
        foreach(var a in sites){
            var v=At(a.pos);if(!show(v))continue;
            if(!mini&&!a.closed){
                var poly=layout.points[a.id].outline;
                for(int u=0,b=poly.Length-2;u<poly.Length;b=u,u+=2){
                    var q=At(XZ(poly[b],poly[b+1]));var end=At(XZ(poly[u],poly[u+1]));
                    Line(q.x,q.y,end.x,end.y,1.35f,TintOf(a.owner),.73f);
                }
            }
            if(!walking&&Assault&&a.closed&&!(interactive&&OwnAttackFlag(a)&&AttackFootDeploy)){
                if(!mini)Diamond(v.x,v.y,5,muted,.48f);continue;
            }
            FlagIcon(a,v.x,v.y,mini?11:18,interactive?deployId==a.id&&deployCar<0:a.id==order);
            if(!mini){
                var tag=FindLabel(v,84,24,true);
                if((v-tag).sqrMagnitude>41*41){
                    var dir=(tag-v).normalized;
                    Line(v.x+dir.x*20,v.y+dir.y*20,tag.x,tag.y,1.36f,paper,.64f);
                }
                Box(tag.x-42,tag.y-12,84,24,ink,.892f);
                Bold(a.name,tag.x,tag.y,14,paper,1);
                bool hovered=!a.closed&&(Over(v.x-22,v.y-20,44,40)||Over(tag.x-42,tag.y-12,84,24));
                if(hovered)mapHint=a;
                if(page==Page.Orders&&hovered){
                    Ring(v.x,v.y,25,2.4f,gold);
                    if(MayPress)OrderFromMap(a.id);
                }
                if(interactive&&(Clicked(v.x-22,v.y-19,44,41)||Clicked(tag.x-42,tag.y-12,84,24))){
                    if(CanDeploy(a.id)){deployCar=-1;deployId=a.id;flightDrop=false;}
                    else Notify(a.closed?"该区已锁定":"此处暂时无法部署");
                }
            }
        }
        var relay=SquadRelay(player,false);
        if(relay!=null){
            var p=At(KitPoint(relay));
            if(show(p)){
                Ring(p.x,p.y,8,2,green);Cross(p.x,p.y,4,green);
                if(interactive&&Clicked(p.x-16,p.y-16,32,32)&&CanDeploy(-3)){deployId=-3;deployCar=-1;flightDrop=false;}
            }
        }
        if(mortarMap||dropMap){
            var m=At(mortarMap?arcEnd:dropPreviewPoint);var from=At(Focus);
            if(show(m)){
                if(show(from)&&(from-m).sqrMagnitude>36)Line(from.x,from.y,m.x,m.y,1.6f,gold,.48f);
                Ring(m.x,m.y,10,2.6f,ink,.72f);
                Ring(m.x,m.y,9,2.2f,gold,.97f);
                Diamond(m.x,m.y,4.2f,ink);
                Diamond(m.x,m.y,3.1f,gold);
            }
        }
        if(player.Live){
            var v=At(Focus);
            if(show(v)){Tri(v.x,v.y,13,yaw,ink);Tri(v.x,v.y,10,yaw,gold);}
        }
        if(!mini&&Assault&&!walking&&!WideChart){
            Box(x-w*.5f+8,y+h*.5f-30,207,23,ink,.92f);
            Bold("可通行 / 脱战",x-w*.5f+112,y+h*.5f-19,14,teal,1);
        }
        Bold("N",x+w*.5f-15,y-h*.5f+17,14,white,1);
    }
    void OrderFromMap(int k){
        if(page!=Page.Orders||k<0||k>=SiteCount||sites[k].closed)return;
        if(walking){WalkJump(cables.Count+k);return;}
        MarkSite(k);PageTo(Page.Play);
    }
    void FullMap(){
        Box(0,0,W,H,ink,.846f);float w=Min(W-384,(H-124)*1.25f);
        DrawMap(px,py,w,w/1.25f);
        Infrastructure(px+w*.5f+19,py-w*.4f);
        if(cables.Count>0)CableLegend(px+w*.5f+19,py-w*.4f+247);
        ProtectionPanel(px-w*.5f-188,py-w*.4f);
        if(mapHint!=null)CaptureHint(mapHint,px-w*.5f+178,33);
        else Bold(Location+"  /  "+(walking?"自由试走":ModeName),px-w*.5f,33,24);
        if(Button(walking?"返回试走":"返回战斗","M",px+w*.5f-153,11,153,false,42))PageTo(Page.Play);
        string footer=cables.Count==0?(vr?"右扳机选择据点 · B 返回":"点击据点 · M 返回"):
            cableLayer?(vr?"选择缆绳 · X 返回据点":"点击缆绳 · L 返回据点"):
            (vr?"选择据点 · X 缆绳 · B 返回":"点击据点 · L 缆绳 · M 返回");
        if(!walking&&!cableLayer){
            float x=Max(20,px-w*.5f-174),r=Min(W-170,px+w*.5f+20);
            if(CanCallMuster||MusterLive){
                if(Button(MusterLive?"取消集结":"在此集结",vr?"":"B",x,H-54,153,true,39)){
                    if(MusterLive){ClearSquadOrder(true);PageTo(Page.Play);}
                    else if(CallMuster())PageTo(Page.Play);
                }
            }else{
                Box(x,H-54,153,39,panel,.73f);
                Bold("需站在干地上",x+12,H-35,15,muted);
            }
            if(order>=0&&Button("取消据点指令","",r,H-54,154,false,39))ClearSquadOrder(true);
        }
        Bold(footer,px,H-31,17,teal,1);
    }
    void DeployMenu(){
        Box(0,0,W,H,ink,.976f);
        float x=px-626,y=py-354;
        Bold("战场部署",x,y+27,35);
        Bold(Location+"    /    "+ModeName+"    /    "+Team(side),x+179,y+32,17,TintOf(side));
        string rallyHint="选择部署点";
        if(Assault)rallyHint="选择目标";
        else if(RallyNeeded(side))rallyHint=!CrossingAvailable(side)?"不可用":
            ForwardPoint(Middle(side),side,out _)?"选择箭头":"不可用";
        Cross(x+939,y+32,7,teal);Bold("载具补给站",x+953,y+32,15,muted);
        Text(vr?"菜单键  暂停":"ESC 暂停",x+1252,y+32,16,paper,true,2);
        if(deployCar>=0&&!DeploymentRigAllowed(deployCar))deployCar=-1;
        if(deployCar<0&&!CanDeploy(deployId)){deployId=-1;SelectFront();}
        DrawMap(x+411,y+343,822,548,false,true);
        if(mapHint!=null)CaptureHint(mapHint,x+716,y+32);
        else Bold(rallyHint,x+838,y+32,15,muted,2);
        string[] labels={"基地","小队","信标"};
        for(int j=0;j<3;j++){
            float u=x+129*j,v=y+636;bool available=CanDeploy(-1-j);
            bool on=deployId==-1-j&&deployCar<0;
            Box(u,v,118,46,on?gold:panel);
            Bold(labels[j],u+59,v+23,17,on?ink:available?paper:0x5C727C,1);
            if(available&&Clicked(u,v,118,46)){deployCar=-1;deployId=-1-j;}
        }
        bool airborne=flightDrop&&deployCar<0;
        bool readyLift=!OpeningAttack&&Time.time>=nextAirlift;
        Box(x+387,y+636,149,46,airborne?gold:panel);
        Bold(readyLift?(vr?"X   空降":"空格   空降"):OpeningAttack?"占点后开放":"空降   "+CeilToInt(nextAirlift-Time.time)+" 秒",x+461,y+659,16,airborne?ink:readyLift?teal:muted,1);
        if(readyLift&&Clicked(x+387,y+636,149,46))ChooseLift();
        if(Time.time<noticeEnd&&notice.Length<=16)Text(notice,x+818,y+661,14,gold,true,2);
        else if(overtime)Bold("决胜加时    "+CeilToInt(lastStand)+" 秒",x+818,y+661,15,gold,2);
        else Text(player.lives==0?"待部署":"进行中",x+818,y+661,15,teal,true,2);
        float l=x+859;
        Bold("01    选择兵种",l,y+80,18);Bold("← → 武器",l+394,y+81,14,muted,2);
        for(int i=0;i<4;i++){
            float v=y+102+i*63;bool sel=i==selected;
            Box(l,v,394,59,sel?mid:panel);if(sel)Box(l,v,4,59,gold);
            RoleGlyph(i,l+33,v+31,13,sel?gold:muted);
            Bold((i+1)+"   "+roles[i]+"   /   "+PrimaryName(i),l+64,v+17,17,sel?gold:paper);
            if(Clicked(l,v,394,59))selected=i;
        }
        LoadoutSelector(l,y+360,394);
        Bold("02    可用载具",l,y+426,18);
        Bold(lockVehicle?"已锁定载具":"允许乘员加入",l+394,y+426,14,lockVehicle?gold:muted,2);
        for(int i=0;i<vehicles.Length;i++){
            bool ride=DeploymentRigAllowed(i);
            bool solo=IsWing(i),wide=false,on=i==deployCar;
            float a=l+(i%2)*202,b=y+447+(i/2)*45,w=wide?394:192;
            Box(a,b,w,39,on?gold:ride&&Over(a,b,w,39)?mid:panel);
            int tint=on?ink:ride?paper:0x56717F;
            Bold(vehicles[i]+(solo?"   ·   单座":""),a+w*.5f,b+19,16,tint,1);
            if(ride&&Clicked(a,b,w,39)){deployCar=on?-1:i;flightDrop=false;}
        }
        string place=deployCar>=0?vehicles[deployCar]:deployId>=0?Letter(deployId)+"  "+sites[deployId].name:deployId<=-4?Letter(RallyIndex(deployId))+" 区  ·  前线集结":labels[-deployId-1];
        // Both maps have three vehicle rows. Keep the selected HQ or
        // objective below the last button, including the two-line kit view.
        bool kit=arena==1&&deployCar>=0;
        Bold((flightDrop&&deployCar<0?"滑翔部署    /    ":"部署位置    /    ")+place,l,y+(kit?587:597),17,teal);
        if(kit)Text(KitSummary(deployCar),l,y+606,14,muted);
        if(Time.time<recallReady){
            Box(l,y+619,394,64,panel);
            Bar(l,y+678,394,5,teal,1-(recallReady-Time.time)/3);
            Bold("整备中    "+CeilToInt(recallReady-Time.time)+" 秒",l+197,y+651,20,paper,1);
        }else if(Button("确认部署","ENTER",l,y+619,394,true,64))Deploy();
    }
}
