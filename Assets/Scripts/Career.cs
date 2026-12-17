using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Only earned ribbons and completed-round records survive a return to the lobby.
    readonly string[] ribbons={"旗开得胜","同舟共济","架桥先锋","破壁行者","并肩疾驰","风暴之眼","先声夺人","双境荣光"};
    readonly string[] deeds={"一局中亲自夺取两个据点","一局中救起三名队员","以工程兵身份修复一次城区天桥","一局中亲手拆解二十万格","在载具中完成两次压制","一局中使用三次兵种特殊配备","夺取自己标记的据点","在两张地图上各获胜一次"};
    int honors,medalStart,winsAt,personalRepairs,orderCaps,awardId=-1;
    float awardEnd,awardTick;
    readonly Queue<int> announcements=new Queue<int>();
    int RankCount(int mask){
        int count=0;for(int j=0;j<8;j++)if((mask&(1<<j))!=0)count++;return count;
    }
    void LoadRecord(){
        if(!exam){
            victories=PlayerPrefs.GetInt("wins");battles=PlayerPrefs.GetInt("rounds");
            record=PlayerPrefs.GetInt("record");winsAt=PlayerPrefs.GetInt("regions");
            honors=PlayerPrefs.GetInt("honors")&255;
        }
        medalStart=honors;
    }
    void Award(int id){
        if((honors&(1<<id))!=0)return;
        honors|=1<<id;announcements.Enqueue(id);
        if(!exam){PlayerPrefs.SetInt("honors",honors);PlayerPrefs.Save();}
    }
    void ReviewService(bool final=false){
        if(!final&&Time.time<awardTick)return;
        awardTick=Time.time+.277f;
        if(player.caps>=2)Award(0);
        if(player.revives>=3)Award(1);
        if(personalRepairs>0)Award(2);
        if(personalCells>=200000)Award(3);
        if(player.rideKills>=2)Award(4);
        if(specialUses>=3)Award(5);
        if(orderCaps>0)Award(6);
        if((winsAt&3)==3)Award(7);
        if(!final&&Time.time>=awardEnd&&announcements.Count>0&&active){
            awardId=announcements.Dequeue();awardEnd=Time.time+3.377f;Sound("claim",.34f);
        }
    }
    void AwardIcon(int k,float x,float y,float s,bool lit){
        int c=lit?gold:0x5E7884;
        int thread=lit?(k<4?teal:blue):mid;
        for(int i=-1;i<=1;i++)Slash(x+s*(i*.43f-.41f),y-s*.86f,s*.374f,s*1.35f,i==0?c:thread,.307f);
        Diamond(x,y+s*.326f,s*.841f,c);Diamond(x,y+s*.326f,s*.693f,ink);
        if(k<4)RoleGlyph(k,x,y+s*.326f,s*.413f,c);
        else if(k==4){
            for(int j=0;j<3;j++)Tri(x+s*(j-1)*.243f,y+s*(j==1?.209f:.448f),s*.189f,0,c);
        }else if(k==5){
            Ring(x,y+s*.326f,s*.397f,s*.101f,c,.802f,1,.62f);
            Ring(x,y+s*.326f,s*.207f,s*.1f,c,.784f,1,3.8f);
        }else if(k==6){
            Box(x-s*.191f,y-s*.05f,s*.093f,s*.713f,c);
            Box(x-s*.148f,y,s*.453f,s*.314f,c);
        }else{
            for(int i=-1;i<=1;i+=2)Diamond(x+i*s*.191f,y+s*.313f,s*.232f,c);
        }
    }
    void BadgeToast(){
        if(awardId<0||Time.time>awardEnd||page!=Page.Play)return;
        float slide=SmoothStep(0,1,Clamp01(Min(awardEnd-Time.time,Time.time-awardEnd+3.377f)*5));
        float x=32-292*(1-slide),y=135;
        Gradient(x,y-37,248,77,ink,.941f,.55f);
        Box(x,y-37,3,77,gold);AwardIcon(awardId,x+42,y-4,26,true);
        Bold("获得勋章",x+82,y-14,13,teal);
        Bold(ribbons[awardId],x+82,y+12,21,gold);
    }
    void RecordMenu(){
        ShellMenu("战斗履历","SERVICE RECORD     /     67");
        Bold("获得勋章     "+RankCount(honors)+"  /  8",mx+42,my+138,20,gold);
        Text("完成 "+battles+" 局     ·     胜利 "+victories+" 局     ·     最高 "+record+" 分",mx+1036,my+138,16,teal,true,2);
        for(int k=0;k<8;k++){
            float x=mx+41+(k%2)*506,y=my+174+(k/2)*94;
            bool lit=(honors&(1<<k))!=0;
            Box(x,y,490,82,lit?mid:panel);
            if(lit)Box(x,y,3,82,gold);
            AwardIcon(k,x+52,y+36,29,lit);
            Bold(ribbons[k],x+103,y+25,20,lit?gold:paper);
            Text(deeds[k],x+103,y+55,15,lit?paper:muted);
            if(lit)Bold("已获得",x+463,y+26,15,teal,2);
        }
        
        for(int j=0;j<2;j++){
            float a=mx+761+j*145;bool won=(winsAt&(1<<j))!=0;
            Diamond(a,my+592,7.5f,won?gold:mid);
            Bold(j==0?"威克岛":"拉斯维加斯大道",a+19,my+591,16,won?paper:muted);
        }
    }
}
