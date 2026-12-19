using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    void LandInspector(){
        float x=InspectorX+22;
        LabCaption("笔刷类型",175);
        for(int i=0;i<5;i++){
            float u=x+(i<3?i*96:(i-3)*144);
            if(LabButton(brushNames[i],u,i<3?195:236,i<3?91:139,35,brushType==i))brushType=i;
        }
        brushRadius=LabSlider(1,"半径",brushRadius,2,16,1,307,brushRadius+" m",false);
        brushForce=LabSlider(2,"笔触强度",brushForce,5,100,5,366,brushType==3?brushForce+"%":brushForce+" cm",false);
        LabCaption("地面信息",436);
        var p=showBrush?hoverLand:labCenter;
        int x0=RoundToInt(p.x),z0=RoundToInt(p.z),k=Corner(x0,z0);
        bool fixedPoint=GroundLocked(x0,z0);
        Bold(fixedPoint?"保留区域":"可编辑",x,470,18,fixedPoint?gold:teal);
        Text("海拔   "+(elevations[k]*.01f).ToString("0.00")+" m",x+283,471,15,paper,true,2);
        Text("高度变化",x,506,14,muted);
        Bold(((elevations[k]-baseHeight[k])*.01f).ToString("+0.00;-0.00;0.00")+" m",x+283,506,15,paper,2);
        Text("已修改的网格顶点",x,534,14,muted);
        Bold(painted.Count.ToString(),x+283,534,15,paper,2);
        Box(x,559,283,1,studioLine);
        
        
    }
    int LotStrength(){
        if(LabReadOnly)return 0;
        var rule=LotChange(working,LabLotId);
        return rule==null?100:rule.strength;
    }
    void ChangeLot(int v){
        if(studioSelection.Count==0){ChangeLot(LabLotId,v);return;}
        foreach(int n in studioSelection){
            var h=designBuildings[n];
            if(!h.permanent||h.customLock)ChangeLot(StudioId(h),v);
        }
    }
    void ChangeLot(string id,int v){
        var existing=LotChange(working,id);
        if(v==100){if(existing!=null)working.lots.Remove(existing);return;}
        if(existing!=null){existing.strength=v;return;}
        working.lots.Add(new StudioLot{map=arena,key=id,strength=v});
    }
    void SetLot(int v)=>EditRules("建筑强度",()=>ChangeLot(v));
    void LotInspector(){
        float x=InspectorX+22;
        if(LabShell!=null||sectionKey!=null)LabPicker(LabTitle,169);
        ConstructionTabs(x);
        if(build!=BuildMode.Select){ConstructionInspector(x);return;}
        if(LabShell==null&&sectionKey==null)return;
        bool batch=studioSelection.Count!=0;
        bool locked=batch?!SelectionEditable():LabReadOnly,imported=sectionKey!=null;
        int v=batch?100:LotStrength();
        if(batch)foreach(int n in studioSelection){
            var h=designBuildings[n];
            if(h.permanent&&!h.customLock)continue;
            v=LotChange(working,StudioId(h))?.strength??100;break;
        }
        var b=CurrentBox;
        Box(x,256,283,52,studioCard);
        Bold(batch?"批量选中":locked?"固定保留":imported?"街区地块":LabShell.span?"桥梁分段":LabShell.guarded?"据点建筑":"独立建筑",
            x+13,272,15,locked?gold:teal);
        string number=batch?studioSelection.Count+" 座":imported?"16 × 16 m":(labStructure+1).ToString("00")+"   /   "+designBuildings.Count;
        Bold(number,x+270,272,14,paper,2);
        Text("X  "+b.center.x.ToString("0.0")+"      Z  "+b.center.z.ToString("0.0"),x+13,294,14,muted);
        if(!imported)Text(LabShell.floors+" 层",x+270,294,14,muted,true,2);
        LabCaption("结构响应",325);
        if(locked){
            Bold("对局内固定保留",x,362,19,gold);
            
            
        }else{
            if(LabButton("可破坏",x,341,139,33,v>0)&&(batch||v==0))SetLot(100);
            if(LabButton("不可破坏",x+144,341,139,33,v==0)&&(batch||v>0))SetLot(0);
            if(batch||v>0){
                int n=LabSlider(3,"强度系数",v,25,400,5,407);
                if(n!=v)ChangeLot(n);
                if(LabButton("易碎",x,461,91,32,v==50))SetLot(50);
                if(LabButton("默认",x+96,461,91,32,v==100))SetLot(100);
                if(LabButton("加固",x+192,461,91,32,v==200))SetLot(200);
            }else{
                Bold("已锁定",x,416,19,teal);
                
            }
        }
        if(LabButton("定位    F",x,513,139,33))RestoreLabView();
        if(LabButton(batch?"还原所选":"还原这处",x+144,513,139,33,false,false,
            (batch?SelectionEditable():LotChange(working,LabLotId)!=null)||plan.Exists(PartInSelection)))ResetParts(false);
        
        if(!vr)StudioSelectTools(x);
        else Text("中键聚焦    Q / E 升降    左右键切换",x,605,14,muted);
    }
    // The editing camera, map, physics, navigation and history stay live.
    // Only the site's marker and its outline belong to a game type.
    Battle labGame;
    Site[] otherMarkers;
    readonly int[] recentZone={-1,-1};
    bool EditingLoadedMode=>(labGame==Battle.Breach)==openedBreach;
    Site[] LabSites=>EditingLoadedMode?sites:otherMarkers;
    string LabLetter(int k)=>(EditingLoadedMode?layout:alternateLayout).points[k].id;
    float[] LabBorder(int k)=>EditingLoadedMode?originalLines[k]:alternateLayout.points[k].outline;
    StudioZone LabZoneEdit(int k)=>ZoneChange(working,k,labGame);
    static void ShowMarkerSet(Site[] markers,bool visible,bool live=false){
        if(markers==null)return;
        foreach(var site in markers){
            site.post.SetActive(visible);
            site.glow.SetActive(visible&&(!live||!site.closed));
        }
    }
    void BeginMarkerPreview(){
        labGame=openedBreach?Battle.Breach:Battle.Conquest;
        recentZone[0]=recentZone[1]=-1;
        ShowMarkerSet(sites,true);
        ShowFrontMask();
    }
    void EndMarkerPreview(){
        ShowMarkerSet(otherMarkers,false);
        ShowMarkerSet(sites,true,true);
    }
    void SwitchLabMarkers(){
        CompleteGesture();labOrbit=false;CancelStudioSelection();
        recentZone[(int)labGame]=labZone;
        ShowMarkerSet(LabSites,false);
        labGame=labGame==Battle.Breach?Battle.Conquest:Battle.Breach;
        if(!EditingLoadedMode&&otherMarkers==null){
            otherMarkers=new Site[alternateLayout.points.Length];
            BuildSiteMarkers(alternateLayout,otherMarkers,labGame,true);
        }
        ShowMarkerSet(LabSites,true);
        labZone=recentZone[(int)labGame];
        if(labZone<0){
            float closest=float.PositiveInfinity;
            foreach(var s in LabSites){
                var d=Flat(s.pos-labCenter).sqrMagnitude;
                if(d<closest){closest=d;labZone=s.id;}
            }
        }
        LabInfo((labGame==Battle.Breach?"逐区突破":"全域征服")+"    ·    "+LabSites.Length+" 处据点");
    }
    void NearestLabZone(Vector3 point,bool jump){
        float best=float.MaxValue;int pick=0;
        foreach(var site in LabSites){
            float dist=Flat(site.pos-point).sqrMagnitude;
            if(dist<best){best=dist;pick=site.id;}
        }
        if(!jump&&best>Max(18f,LabSites[pick].walkExtent)*Max(18f,LabSites[pick].walkExtent))return;
        labZone=pick;FrameZone();StudioMotion(0);
    }
    void LabZones(bool scene){
        var site=LabSites[labZone];var edit=LabZoneEdit(labZone);
        float sx=edit==null?1:edit.wide*.01f,sz=edit==null?1:edit.deep*.01f;
        int level=edit==null?0:edit.level;
        bool limited=level==0?site.natural:level>0;
        float tolerance=level>0?level*.1f:FloorTolerance;
        var v=LabBorder(labZone);
        Vector3 Border(int j,float x,float z){
            float u=site.pos.x+(v[j]-site.pos.x)*x,w=site.pos.z+(v[j+1]-site.pos.z)*z;
            float y=limited?site.pos.y:Height(u,w);
            return V(u,y+.28f,w);
        }
        int skip=Max(1,v.Length/16);
        for(int j=0,i=v.Length-2;j<v.Length;i=j,j+=2){
            var a=Border(i,sx,sz);var b=Border(j,sx,sz);
            if(sx!=1||sz!=1)LabLine(Border(i,1,1),Border(j,1,1),2,gold,.72f);
            LabLine(a,b,3.17f,teal);
            if(limited){
                var d=Up(tolerance);
                LabLine(a+d,b+d,1.31f,blue,.95f);LabLine(a-d,b-d,1.31f,blue,.8f);
                if(j/2%skip==0)LabLine(a+d,a-d,1.42f,blue,.87f);
            }
            var t=LabPoint(a);
            if(t.z>.1f)Diamond(t.x,t.y,3.19f,paper);
        }
        foreach(var s in LabSites){
            var p=LabPoint(s.pos+Up(s.id==labZone?4:2));
            if(p.z<=0||p.x<257||p.x>InspectorX-32||p.y<128||p.y>H-145)continue;
            bool current=labZone==s.id;
            bool hot=Over(p.x-21,p.y-21,42,42);
            int col=current?teal:hot?gold:paper;
            Diamond(p.x,p.y,24,ink);Diamond(p.x,p.y,21,col);
            Bold(LabLetter(s.id),p.x,p.y,15,ink,1);
            if(scene&&Clicked(p.x-21,p.y-21,42,42)){labZone=s.id;FrameZone();StudioMotion(0);return;}
        }
        if(scene&&MayPress&&Physics.Raycast(LabRay,out var hit,742,1<<15)){
            pressed=false;NearestLabZone(hit.point,false);
        }
    }
    void SetZone(int wide,int deep,int level){
        var z=LabZoneEdit(labZone);
        if(wide==100&&deep==100&&level==0){
            if(z!=null)working.zones.Remove(z);
            return;
        }
        if(z==null){
            z=new StudioZone{map=arena,game=(int)labGame,point=ZoneSavePoint(labZone,labGame)};working.zones.Add(z);
        }
        z.wide=wide;z.deep=deep;z.level=level;
    }
    void ZoneInspector(){
        float x=InspectorX+22;
        LabPicker(LabLetter(labZone)+"   "+LabSites[labZone].name,165);
        for(int i=0;i<LabSites.Length;i++){
            float u=x+(i%5)*57.6f,y=215+32*(i/5);
            if(LabButton(LabLetter(i),u,y,52,28,labZone==i)){labZone=i;FrameZone();StudioMotion(0);}
        }
        var edit=LabZoneEdit(labZone);
        int w=edit==null?100:edit.wide,d=edit==null?100:edit.deep,v=edit==null?0:edit.level;
        int a=LabSlider(4,"东西宽度",w,40,200,5,303);
        int b=LabSlider(5,"南北深度",d,40,200,5,360);
        if(a!=w||b!=d){
            SetZone(a,b,v);
            if(Distance(labCenter,LabSites[labZone].pos)<1)labRange=Max(labRange,FittedZoneRange());
        }
        LabCaption("占领高度",421);
        if(LabButton("自动",x,441,91,32,v==0))EditRules("高度判定",()=>SetZone(w,d,0));
        if(LabButton("不限",x+96,441,91,32,v== -1))EditRules("高度判定",()=>SetZone(w,d,-1));
        if(LabButton("分层",x+192,441,91,32,v>0))EditRules("高度判定",()=>SetZone(w,d,v>0?v:30));
        if(v>0){
            int h=LabSlider(6,"上下容差",v,10,180,5,500,"± "+(v*.1f).ToString("0.0")+" m");
            if(h!=v)SetZone(w,d,h);
        }else{
            bool layered=v==0&&LabSites[labZone].natural;
            Text(layered?"多层据点    ·    旗点地面上下 3 m":"露天据点    ·    不限制高度",x,508,15,muted);
        }
        if(LabButton("重置当前据点",x,552,283,33,false,false,edit!=null))
            EditRules("重置据点",()=>SetZone(100,100,0));
        Box(x,607,12,3,teal);Text("新范围",x+18,608,13,muted);
        Box(x+97,607,12,3,gold);Text("原范围",x+115,608,13,muted);
        Box(x+196,607,12,3,blue);Text("高度",x+214,608,13,muted);
    }
    static bool StockItem(StudioItem u)=>u.power==100&&u.clip==100&&u.rate==100&&u.reload==100&&u.hip==100&&u.sight==100&&u.rise==100;
    void ItemInspector(){
        float x=InspectorX+22;
        LabPicker(ItemLabel(labItem)+"    /    "+gearType[labItem],163);
        var v=working.items.Find(i=>i.id==labItem);
        bool fresh=v==null;
        if(fresh)v=new StudioItem{id=labItem};
        var s=stockItems[labItem];
        v.power=LabSlider(10,"伤害",v.power,10,300,5,229,(s.power*v.power*.01f).ToString("0.#")+"    /    "+v.power+"%");
        v.rate=LabSlider(11,"射速",v.rate,25,200,5,282,RoundToInt(60/IntervalFor(v,s))+" 发/分    /    "+v.rate+"%");
        v.clip=LabSlider(12,"弹匣容量",v.clip,25,300,5,335,ClipFor(v,s)+" 发    /    "+v.clip+"%");
        v.reload=LabSlider(13,"换弹时间",v.reload,25,250,5,388,(s.refresh*v.reload*.01f).ToString("0.00")+" s    /    "+v.reload+"%");
        v.hip=LabSlider(14,"腰射散布",v.hip,10,250,5,441);
        v.sight=LabSlider(15,"瞄准散布",v.sight,10,250,5,494);
        v.rise=LabSlider(16,"连续开火扩散",v.rise,0,250,5,547);
        if(fresh&&!StockItem(v))working.items.Add(v);
        if(!fresh&&StockItem(v))working.items.Remove(v);
        if(LabButton("重置当前武器",x,594,283,31,false,false,!StockItem(v)))
            EditRules("重置武器",()=>working.items.Remove(v));
    }
    void RulesInspector(){
        float x=InspectorX+22;
        LabCaption("全局规则",178);
        working.tickets=LabSlider(20,"初始兵力",working.tickets,25,300,5,211);
        working.endurance=LabSlider(21,"载具耐久",working.endurance,25,300,5,271);
        working.spacing=LabSlider(22,"人机分路宽度",working.spacing,20,170,5,331);
        working.haze=LabSlider(23,"动态烟尘浓度",working.haze,0,200,5,391);
        LabCaption("本地图天气",459);
        for(int j=0;j<weatherPresets.Length;j++)if(LabButton(weatherPresets[j],x+72*j,480,67,34,StudioWeather(working)==j)){
            int choice=j;
            EditRules("修改地图天气",()=>{if(arena==0)working.wakeWeather=choice;else working.stripWeather=choice;});
            manualWeather=false;LabInfo("保存方案后用于正式对局");
        }
        Text(arena==0?"默认：暴雨强弱交替":"默认：晚霞，间歇降雨",x,542,13,muted);
        
        
        
    }
}
