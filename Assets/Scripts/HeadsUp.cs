using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    bool ScreenOf(Vector3 p,out Vector2 v){
        var s=cam.WorldToViewportPoint(p);v=new Vector2(s.x*W,(1-s.y)*H);
        return s.z>.01f&&s.x>.016f&&s.y>.056f&&s.x<.984f&&s.y<.92f;
    }
    void Header(){
        if(!VrNative)Gradient(0,0,W,152,ink,.593f,0,true);
        Box(px-279,19,558,47,ink,.678f);
        Slash(px-276,24,52,36,blue);Slash(px+218,24,52,36,foeRed);
        Bold(Team(side),px-246,42,16,ink,1);Bold(Team(1-side),px+246,42,16,ink,1);
        string Tickets(int t)=>Assault&&t==1?"守":CeilToInt(tickets[t]).ToString();
        Bold(Tickets(side),px-177,41,26,blue,1);
        Bold(Tickets(1-side),px+177,41,26,foeRed,1);
        Box(px-276,67,130,3,blue,.33f);Box(px+146,67,130,3,foeRed,.33f);
        Box(px-146-130*tickets[side]/initialTickets,67,130*tickets[side]/initialTickets,3,blue);
        Box(px+146,67,130*tickets[1-side]/initialTickets,3,foeRed);
        for(int i=0;i<VisibleCount;i++)FlagIcon(sites[FirstActive+i],px+(i-(VisibleCount-1)*.5f)*51,42,18,order==FirstActive+i);
        BoundaryHUD();AirfieldHUD();
        Box(px-41,68,82,24,ink,.684f);
        Bold(Clock(remaining),px,80,16,remaining<=40?gold:paper,1);
        if(overtime)OvertimeBanner();
        else if(Assault){
#if STORM_PCVR
            if(VrNative)Box(px-89,96,178,26,ink,.74f);
#endif
            Bold("防区 "+(Min(stage+1,SectorTotal))+" / "+SectorTotal+"   ·   "+(side==0?"突破":"坚守"),px,109,16,gold,1);
        }
        int sector=CurrentFocus(side);
#if STORM_PCVR
        if(VrNative){
            Box(20,19,272,sites[sector].closed?36:70,ink,.71f);
            Box(20,19,3,sites[sector].closed?36:70,blue);
        }
#endif
        Text(ModeName+"    /    "+Location,33,38,16,paper,true);
        if(!sites[sector].closed){
            string q=order>=0?"指令  "+OrderName()+" "+Letter(sector)+"  "+sites[sector].name:
                "目标  "+(sites[sector].owner==side?"守 ":"攻 ")+Letter(sector)+"  "+sites[sector].name;
            Bold(q,33,69,20,order>=0?gold:paper);
        }
        int row=0;
        for(int i=feed.Count-1;i>=0;i--){
            var item=feed[i];if(item.until<=Time.time)continue;
            float v=41+row*27;
            Gradient(W-303,v-13,275,25,ink,0,.736f);
            Bold(item.lhs,W-155,v,14,item.color,2);
            Tri(W-133,v,5,90,paper);
            Text(item.rhs,W-114,v,14,paper,true);row++;
        }
    }
    void DirectionCue(Site goal,float meters){
        if(page!=Page.Play||goal.closed||meters<=goal.radius)return;
        Vector3 flat=Flat(goal.pos-Focus);
        float angle=DeltaAngle(yaw,Heading(flat));
        if(Abs(angle)<cam.fieldOfView*cam.aspect*.421f)return;
        float dir=angle>=0?1:-1;
        float x=dir>0?W-71:71;
        float y=H*.444f;
        int c=order==goal.id?gold:paper;
        Box(x-33,y-25,66,61,ink,.537f);
        FlagIcon(goal,x,y-6,14,order==goal.id);
        Tri(x+dir*25,y-6,7,dir*90,c);
        Bold(RoundToInt(meters)+" m",x,y+22,13,paper,1);
    }
    void FieldMarks(){
        Site here=null;
        foreach(var a in sites){
            if(a.closed)continue;
            float d=Distance(Focus,a.pos);
            if(CountsAt(a,player))here=a;
            else if(Drain(a.id)&&d<29&&Focus.y>=-1.05f&&Focus.y<5&&away==0){
                bool above=UpperLane(Focus);
                string cue=above?"下层据点   E":"下层入口";
                Box(27,88,264,31,ink,.827f);
                Tri(43,103,6,180,gold);
                Bold(Letter(a.id)+"  "+cue,59,103,14,teal);
            }
            else if(a.layered&&!OnCaptureLevel(a,Focus)&&d<33&&away==0&&player.cable==null&&InFootprint(a,Focus)){
                bool above=Focus.y>a.pos.y;
                Box(27,88,215,31,ink,.827f);
                Tri(43,103,6,above?180:0,gold);
                Bold(Letter(a.id)+(above?"  下层":"  上层"),59,103,14,teal);
            }
            bool next=a.id==order||order<0&&a.id==CurrentFocus(side);
            if(!next&&d>108)continue;
            if(!ScreenOf(a.pos+Up(Drain(a.id)&&Focus.y< -1.05f?2.54f:8.264f),out var v)||v.y<100){if(next)DirectionCue(a,d);continue;}
            float clear=SightClearance;
            if(d<9||Abs(v.x-px)<Max(49,clear+24)&&Abs(v.y-py)<Max(48,clear+37)||CoversVehicleSight(v,28,35))continue;
            if(Drain(a.id)&&Focus.y> -1.05f&&d<118&&Focus.y<12){
                Tri(v.x,v.y+44,6,180,teal);
            }
            FlagIcon(a,v.x,v.y,next?17.35f:13,a.id==order);
            Box(v.x-27,v.y+19,54,18,ink,.754f);
            Bold(RoundToInt(d)+" m",v.x,v.y+28,12,paper,1);
        }
        if(here!=null){
            float y=H*(Seat!=null&&(Seat.Air||cockpit)?.297f:.221f);Box(px-149,y-22,298,54,ink,.781f);
            string state=here.Contested?"争夺中":here.owner==side?"已控制":here.owner<0?"正在占领":"正在中和";
            int col=here.Contested?gold:TintOf(side);
            Bold(Letter(here.id)+"   "+here.name+"   ·   "+state,px,y,17,paper,1);
            Bold(here.bodies[side].ToString(),px-129,y,16,blue,1);Bold(here.bodies[1-side].ToString(),px+130,y,16,foeRed,1);
            Bar(px-145,y+21,290,5,TintOf(here.balance>=0?0:1),Abs(here.balance));
        }
    }
    void Reticle(){
        float x=px,y=py;
        int c=white;
        bool sight=GlassView;
        if(VrWalk&&ScreenOf(vrImpact,out var aim)){x=aim.x;y=aim.y;}
        if(Seat!=null){
            MountedSight(Seat);
            if(Time.time<hitMarker||Time.time<killMarker){
                const int hc=paper;const float reach=19;
                for(int i=0;i<4;i++){
                    float a=PI*.25f+PI*.5f*i,ux=Cos(a),uy=Sin(a);
                    Line(x+ux*10,y+uy*10,x+ux*reach,y+uy*reach,4f,ink,.8f);
                    Line(x+ux*10,y+uy*10,x+ux*reach,y+uy*reach,2.2f,hc,.95f);
                }
            }
        }else{
            if(sight&&player.Spell<FirearmCount&&!vr){
                int k=player.Spell;
                var setup=installed[k];
                float opening=ActiveArmView?shownArm.Opening:StockAperture(LensPower(k),setup.Size);
                SightMark(k,setup,x,y,H,opening,InverseLerp(.43f,.91f,zoom));
            }else if(sight)OpticReticle(player.Spell,x,y);
            float extent=player.kit<2?
                Clamp(4+SpreadOf(player,zoom)*H/(2*Tan(cam.fieldOfView*Deg2Rad*.5f)),5,51):15;
            bool ring=!sight&&!VrWalk&&(player.Spell==6||player.Spell==11);
            if(ring)for(int j=0;j<32;j++){
                float u=PI*j/16,v=PI*(j+1)/16;
                Line(x+Cos(u)*extent,y+Sin(u)*extent,x+Cos(v)*extent,y+Sin(v)*extent,1.8f,c,.9f);
            }
            for(int i=0;i<4;i++){
                float a=PI*.5f*i;
                float ux=Cos(a),uy=Sin(a);float len=7;
                if(!ring&&!sight&&!VrWalk)Line(x+ux*extent,y+uy*extent,x+ux*(extent+len),y+uy*(extent+len),3.316f,ink,.74f);
                if(!ring&&!sight&&!VrWalk)Line(x+ux*extent,y+uy*extent,x+ux*(extent+len),y+uy*(extent+len),1.879f,c);
                if(Time.time<hitMarker||Time.time<killMarker){
                    ux=Cos(a+PI*.25f);uy=Sin(a+PI*.25f);
                    Line(x+ux*10,y+uy*10,x+ux*19,y+uy*19,3,paper);
                }
            }
            if(!sight&&!VrWalk){Box(x-2.133f,y-2.133f,4.266f,4.266f,ink);Box(x-1.42f,y-1.42f,2.84f,2.84f,gold);}
        }
        if(Time.time<contactUntil){
            float cx=x+(Seat==null?29:91);
            Box(cx,y+26,139,22,ink,.721f);Bold(contact,cx+7,y+36,14,gold);
        }
        if(Time.time<cutExpires&&Time.time>=contactUntil){
            float xx=px+(Seat==null?41:99);
            Box(xx,py-59,168,34,ink,.728f);
            Text(cutLabel,xx+9,py-45,13,paper,true);
            Bar(xx+7,py-32,153,3,amber,cutStrength);
        }
        if(hurt>.014f){
            Gradient(0,0,151,H,0xF74221,hurt*.518f,0);
            Gradient(W-151,0,151,H,0xF74221,0,hurt*.518f);
            Gradient(0,0,W,113,0xFF4821,hurt*.37f,0,true);
            Gradient(0,H-119,W,119,0xFF4821,0,hurt*.52f,true);
            float angle=(Heading(impactOrigin-Focus)-yaw)*Deg2Rad;
            Ring(px,py,146,7,coral,.104f,Min(1,hurt*3),angle-.33f);
        }
    }
    void ToolCard(float x,float y,float w,string key,string text,float next,int col=paper){
        bool on=Time.time>=next;
        Box(x,y,w,33,ink,.854f);Box(x+5,y+5,23,23,on?col:mid);
        Bold(key,x+16.5f,y+16,13,on?ink:muted,1);
        Bold(on?text:CeilToInt(next-Time.time)+" 秒",x+36,y+16,14,on?col:muted);
    }
    void Vital(){
        float x=W-322,y=H-157;
        if(!VrNative)Gradient(W-480,H-247,480,247,ink,0,.862f,true);
        else Box(x-8,y-8,301,143,ink,.72f);
        if(Seat==null){
            PersonalHUD(x,y);
        }else{
            var r=Seat;
            SquadPanel(r);
            CrewHUD(r,x,y);
        }
        if(walking||vr||Seat!=null||player.cable!=null||player.swimming||player.glide)return;
        float meterX=px-94,meterY=H-71;
        float next=player.role==2?0:player.gadgetAt;
        ToolCard(meterX,meterY,188,"X","长按 · "+GearShort(slotX[player.role]),next,teal);
        Box(meterX,meterY+32,188,3,mid);
        Box(meterX,meterY+32,188*kitHold.Fraction,3,teal);
    }
    void Hud(){
        if(page==Page.Down){Header();KillViewHUD();return;}
        if(InKitView){RemoteKitHUD();ConfirmedIcons();return;}
        if(active&&GlassView){
            int k=player.Spell;
            if(!vr&&k<FirearmCount){
                var config=installed[k];
                float opening=ActiveArmView?shownArm.Opening:StockAperture(LensPower(k),config.Size);
                float fade=ActiveArmView?InverseLerp(.87f,.985f,zoom):InverseLerp(.405f,.93f,zoom);
                SightHousing(config,px,py,W,H,opening,ActiveArmView,fade);
            }else if(!ActiveArmView)DrawGlass(k);
            if(!ActiveArmView)ScopedBolt();
        }
        Instruments();
        if(walking)WalkHeader();
        else{
            if(!Reviewing){
                ReadSight();
                if(!InLink){FieldMarks();MusterWorld();}
                IffMarks();
            }
            Header();
        }
        if(!Reviewing){
            CablePrompts();
            if(player.cable==null){if(!InLink){DepotSigns();SupplyMarkers();PreviewArc(player);}Reticle();CoverPrompt();BadgeToast();}
            else if(FirearmReady(player))Reticle();
            ConfirmedIcons();
        }Vital();
        if(player.Submerged){
            float y=H-184;
            Box(px-137,y-18,274,34,ink,.89f);
            Bold(player.surfaceGasp?"换气    /    自动上浮":"屏息    "+CeilToInt(player.breath*TraversalRules67.HoldingBreath)+" 秒",px,y-2,15,player.breath<.21f?coral:teal,1);
            Box(px-137,y+16,274*player.breath,3,player.breath<.21f?coral:teal);
        }
        float left=33,bottom=H-35;
        Box(left-3,bottom-192,226,194,ink,.73f);
        DrawMap(left+110,bottom-104,220,170,true);
        Bold(vr?"左握把 + 扳机   地图 / 标记":walking?(cables.Count>0?"M 地图  L 缆绳":"M 地图"):"M 地图   Q 标记   B 集结",left+8,bottom-6,13,paper);
        SquadStatusHUD(left+227,bottom);
        if(!Reviewing&&Time.time<meritEnd){
            Gradient(px-154,py+105,154,38,ink,0,.719f);Gradient(px,py+105,154,38,ink,.719f,0);
            Bold(earned,px-14,py+123,17,paper,2);Bold("+"+meritStreak,px+12,py+123,23,gold);
        }
        string msg=Seat==null&&!(vr&&VrShift)?GearHint():"";
        if(!string.IsNullOrEmpty(msg)){
            float y=H-128;Box(px-211,y-19,422,39,ink,.79f);
            Bold(msg,px,y,15,paper,1);
            if(HelpFraction>0)Bar(px-164,y+17,328,4,teal,HelpFraction);
        }
        if(!Reviewing&&Time.time<noticeEnd&&!(vr&&VrShift)){
            float y=H-(Seat!=null&&Seat.Air?115:188);
            Gradient(px-256,y-23,256,47,ink,0,.89f);
            Gradient(px,y-23,256,47,ink,.89f,0);Bold(notice,px,y,18,gold,1);
        }
        if(!walking&&!Reviewing)FocusFriend();
    }
    readonly List<Unit> lineup=new List<Unit>(32);
    void Scores(bool end){
        Box(0,0,W,H,ink,.929f);
        float y=py-351;
        int result=winner==side?gold:winner==2?paper:coral;
        Text(end?winner==side?"胜利":winner==2?"平局":"失利":"对局战绩",px-584,y+28,44,end?result:paper,true,0,1,.129f);
        Bold(Location+"   /   "+ModeName+"   /   "+Clock(elapsed),px+586,y+20,17,muted,2);
        if(end)Bold(endReason,px-437,y+32,20,muted);
        else Bold(vr?"左握把 + 按左杆":"按住 Tab 查看",px-357,y+33,17,gold);
        for(int t=0;t<2;t++){
            float l=px-587+606*(t==side?0:1);
            int color=TintOf(t);Box(l,y+69,565,3,color);
            Bold(Team(t)+(t==side?"   /   我方":""),l+8,y+96,21,color);
            Bold(Assault&&t==1?"守方":CeilToInt(tickets[t])+"  增援",l+555,y+96,17,color,2);
            string[] headings={"队员","压制","倒地","救援","占点","分数"};
            for(int j=0;j<6;j++)Bold(headings[j],j==0?l+52:l+149+j*73,y+133,14,muted,j==0?0:1);
            lineup.Clear();foreach(var u in actors)if(u.team==t)lineup.Add(u);
            lineup.Sort((a,b)=>b.score.CompareTo(a.score));
            float step=Min(30,446f/teamSize),fs=Min(15.967f,step*.857f);
            int i=0;
            foreach(var u in lineup){
                float v=y+151+(i+.5f)*step;
                if(u==player||i%2==0)Box(l,v-step*.5f,565,step-.34f,u==player?color:mid,u==player?.264f:.28f);
                RoleGlyph(u.role,l+24,v,fs*.403f,u.Live?color:muted);Bold(u.call,l+52,v,fs,u==player?gold:paper);
                Bold(u.kills.ToString(),l+222,v,fs,paper,1);Bold(u.deaths.ToString(),l+295,v,fs,paper,1);
                Bold(u.revives.ToString(),l+368,v,fs,paper,1);Bold(u.caps.ToString(),l+441,v,fs,paper,1);
                Bold(u.score.ToString(),l+514,v,fs,color,1);i++;
            }
        }
        Bold("个人拆解  "+personalCells.ToString("N0")+" 格     /     全场坍塌  "+collapseCount+" 层",px-584,y+641,17,teal);
        if(end){
            if(Button("战后简报","",px-75,y+636,145))resultTable=false;
            if(Button("返回主界面","ESC",px+91,y+636,225))Restart(false);
            if(Button("再来一局","ENTER",px+340,y+636,232,true))Restart(true);
            int earnedCount=RankCount(honors&~medalStart);
            if(earnedCount>0)Bold("新勋章   + "+earnedCount,px-4,y+677,16,gold,2);
            Bold("累计 "+battles+" 局     获胜 "+victories+" 局     最高 "+record+" 分",px-584,y+679,16,muted);
        }
    }
}
