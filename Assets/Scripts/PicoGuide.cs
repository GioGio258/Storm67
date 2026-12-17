using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{

    static readonly string[] picoLeft={
        "左摇杆","方向移动，按下冲刺","右摇杆","左右转身，按下蹲伏",
        "右扳机","射击、使用装备或点选","左扳机","开镜或投掷 C4",
        "A  /  B","跳跃  /  上下车、挂缆绳","X  /  Y","换弹  /  投掷手雷或烟雾",
        "右握把","点按出刀，按住持刀","载具","左杆驾驶，右杆转向或瞄准",
        "A  /  按右杆","制动或上升  /  下降","右握把","切换座位"
    };
    static readonly string[] picoRight={
        "A  /  B","主武器  /  副武器","X  /  Y","装备一  /  装备二",
        "A  /  B  /  X","载具武器一、二、三","右扳机","标记目标或下达指令",
        "左扳机","打开战术地图，B 返回","右握把","第一、第三人称切换",
        "按右摇杆","检视武器","按左摇杆","查看战绩",
        "右杆 ↑  /  ↓","呼叫支援  /  卧倒","右杆 ←","暂停，也可按左手菜单键"
    };
    void PicoGuide(){
        ShellMenu("手柄指南","PICO    /    67");
        for(int column=0;column<2;column++){
            var list=column==0?picoLeft:picoRight;
            float x=mx+40+column*510;
            Box(x,my+112,488,44,mid);
            Bold(column==0?"基础操作":"按住左握把",x+20,my+134,20,column==0?teal:gold);
            for(int i=0;i<list.Length;i+=2){
                float y=my+183+19.8f*i;
                Bold(list[i],x+20,y,17,column==0?teal:gold);
                Text(list[i+1],x+184,y,17);
                Box(x,y+20,488,1,muted,.16f);
            }
        }
        Bold("同时按住两个摇杆约一秒，重新居中。菜单中按 A 确认，按 B 返回。",px,my+594,18,paper,1);
        Bold("战术地图：右扳机点「在此集结」或选择要夺取、固守的据点。",px,my+629,16,teal,1);
    }
}
