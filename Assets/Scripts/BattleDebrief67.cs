using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    readonly BattleNotes67 battleNotes=new BattleNotes67();
    bool resultTable;
    int NoteColor(BattleEvent67 code)=>code==BattleEvent67.Lost?coral:
        code==BattleEvent67.Sector||code==BattleEvent67.SquadCapture?gold:teal;
    string NoteTitle(BattleEvent67 code)=>code switch {
        BattleEvent67.Lost=>"失去目标",BattleEvent67.Captured=>"占领目标",BattleEvent67.Sector=>"防区推进",
        BattleEvent67.SquadCapture=>"小队达成",BattleEvent67.Assembled=>"小队集结",_=>"救援队友"
    };
    string NoteDetail(BattleNotes67.Entry row){
        if(row.type==BattleEvent67.Sector)return "第 "+row.value+" 防区已突破";
        if(row.type==BattleEvent67.Assembled)return row.value+" 名队员就位";
        if(row.type==BattleEvent67.Rescue)return (uint)row.value<(uint)actors.Count?actors[row.value].call:"友军";
        return (uint)row.value<(uint)SiteCount?Letter(row.value)+"    "+sites[row.value].name:"目标";
    }
    void ReportStat(float x,float y,float w,string label,int n,int tone){
        Box(x,y,w,83,0x162333,.94f);
        Box(x,y,3,83,tone);
        Bold(label,x+15,y+17,14,muted);
        Bold(n.ToString("N0"),x+14,y+53,31,tone);
    }
    void Debrief(){
        Box(0,0,W,H,ink,.971f);
        float x=px-587,y=py-348,t=x+1174;
        int signal=winner==side?gold:winner==2?paper:coral;
        // Use the same ink-and-gold language as the in-match HUD.
        Gradient(x,y+3,1174,134,0x243747,.89f,.33f);
        Box(x,y+3,1174,2,signal);
        Slash(x+23,y+29,42,64,signal);
        Slash(x+48,y+48,28,41,signal,.44f);
        Text(winner==side?"胜利":winner==2?"平局":"失利",x+103,y+63,53,signal,true);
        Bold("战 后 简 报",x+110,y+105,16,muted);
        Bold(Location+"   /   "+ModeName+"   /   "+Clock(elapsed),t-24,y+44,17,paper,2);
        Bold(endReason,t-24,y+78,20,signal,2);
        Bold(Team(side)+(Assault?side==0?"  ·  进攻":"  ·  防守":"  ·  我方"),t-24,y+107,15,muted,2);
        float stat=y+156;
        ReportStat(x,stat,221,"个人得分",player.score,gold);
        ReportStat(x+237,stat,221,"有效压制",player.kills,paper);
        ReportStat(x+474,stat,221,"占点",player.caps,teal);
        ReportStat(x+711,stat,221,"救援",player.revives,0x8EDCBA);
        ReportStat(x+948,stat,226,"协助",player.assists,0x85B8F6);

        float yy=y+261,right=x+442;
        Box(x,yy,422,350,0x14202D,.96f);
        Box(right,yy,732,350,0x14202D,.96f);
        Bold("小队表现",x+22,yy+31,23,paper);
        Bold("本局最后动态",right+23,yy+31,23,paper);
        Bold("最近 "+Min(battleNotes.Count,6)+" 条",t-23,yy+32,14,muted,2);
        Box(x+21,yy+54,380,1,muted,.28f);
        Box(right+22,yy+54,690,1,muted,.28f);
        float sum=yy+80;
        foreach(var u in actors)if(u==player||SquadMate(u)){
            bool mine=u==player;
            Box(x+21,sum-1,380,36,mine?0x344357:0x20303F,mine?.87f:.66f);
            RoleGlyph(u.role,x+40,sum+17,9,mine?gold:teal);
            Bold(u.call,x+59,sum+17,16,mine?gold:paper);
            Bold("占点 "+u.caps+"    救援 "+u.revives,x+248,sum+17,14,muted,2);
            Bold(u.score.ToString(),x+383,sum+17,16,mine?gold:paper,2);
            sum+=43;
        }
        Box(x+21,yy+271,380,1,muted,.32f);
        Bold("达成据点指令  "+squadCaps+" 次",x+21,yy+299,16,teal);
        Bold("完成集结  "+musters+" 次",x+399,yy+299,16,teal,2);
        Bold("拆解积木 "+personalCells.ToString("N0")+"  格",x+21,yy+326,14,muted);
        if(battleNotes.Count==0)Text("本局尚无值得记录的据点或小队事件。",right+24,yy+95,17,muted,true);
        else{
            float row=yy+80;int count=Min(battleNotes.Count,6);
            Line(right+116,row+17,right+116,row+(count-1)*40+17,2,muted,.38f);
            for(int i=0;i<count;i++,row+=40){
                var item=battleNotes.Recent(i);int tone=NoteColor(item.type);
                Box(right+21,row,690,35,i%2==0?0x1B2B39:0x192735,.79f);
                Bold(Clock(item.time),right+37,row+17,15,muted);
                Diamond(right+116,row+17,6,tone);
                Bold(NoteTitle(item.type),right+134,row+17,16,tone);
                Bold(NoteDetail(item),right+306,row+17,16,paper);
            }
        }
        int medals=RankCount(honors&~medalStart);
        Bold(medals>0?"新勋章  +"+medals:"累计胜场 "+victories+"   /   最高 "+record+" 分",x,y+649,17,medals>0?gold:muted);
        if(Button("完整战绩","",x+481,y+633,199,false,43))resultTable=true;
        if(Button("返回主界面","ESC",x+699,y+633,205,false,43))Restart(false);
        if(Button("再来一局","ENTER",x+923,y+633,251,true,43))Restart(true);
    }
}
