#if STORM_PCVR
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline {
    void DrawPcGate(){
        float s=Max(.01f,Min(Screen.width/1366f,Screen.height/768f));
        W=Screen.width/s;H=Screen.height/s;px=W*.5f;py=H*.5f;
        float x=px-683,y=py-384;
        pointer=new Vector2(Input.mousePosition.x/s,(Screen.height-Input.mousePosition.y)/s);
        pressed=!pcConnecting&&Time.unscaledTime-pcBeginTime>.2f&&Input.GetMouseButtonDown(0);
        ui.Start(W,H);
        Box(0,0,W,H,0x07151C);
        PcHorizon(x,y);
        float left=px+54;
        Box(left-36,0,W-left+36,H,0x07151C);
        Box(left-36,0,1,H,0x274451);
        Bold("P I C O    4    U L T R A",left+16,y+60,15,teal);
        Bold("启 动 方 式",left+16,y+119,40);
        Text("同一场战斗，选择你现在使用的设备。",left+17,y+174,18,muted);
        float a=left+16;
        bool stream=false,simulate=false;
        for(int i=0;i<2;i++){
            bool headset=i==0;
            float v=y+(headset?220:391);
            bool hover=!pcConnecting&&Over(a,v,536,151);
            int c=headset?gold:teal;
            Box(a,v,536,151,hover?0x1A3A46:0x102630);
            Box(a,v,4,151,c);
            PcIcon(a+60,v+73,headset,c);
            Bold(headset?"连接头显":"电脑模拟",a+115,v+42,26,c);
            Text(headset?"在电脑渲染，用 PICO 互联串流":"用键鼠模拟头部和手柄，F8 切换双眼",a+115,v+82,17,paper);
            Text(headset?"先在头显内连接电脑并进入 SteamVR":"无需连接设备，可进入正式对局",a+115,v+112,16,muted);
            Box(a+436,v+25,73,30,c,hover?1:.12f);
            Bold(headset?"ENTER":"F6",a+472,v+40,14,hover?ink:c,1);
            if(pressed&&hover){if(headset)stream=true;else simulate=true;}
        }
        if(!string.IsNullOrEmpty(pcMessage)){
            Box(a,y+569,536,68,0x152A32);Box(a,y+569,3,68,pcConnecting?teal:gold);
            Bold(pcMessage,a+18,y+603,15,pcConnecting?teal:gold);
        }else{
            Text("模拟操作",a,y+586,16,muted,true);
            Text("左键  点选 / 射击      右键  瞄准      Alt  独立转头",a+97,y+586,16,paper);
            Text("主菜单或暂停时按 F10 可返回这里。",a,y+618,16,muted);
        }
        Box(a,y+662,536,1,0x2F454D);
        bool quit=Over(a,y+679,150,46);
        Bold(pcConnecting?"ESC    取消连接":"ESC    退出",a,y+702,16,quit?gold:paper);
        Text("WINDOWS   ×64      /      OPENXR",a+536,y+702,13,muted,true,2);
        ui.Build();
        if(!pcConnecting&&Time.unscaledTime-pcBeginTime>.2f&&Input.GetMouseButtonDown(0)&&quit)Quit();
        else if(simulate)StartComputerView(ComputerView.Simulate);
        else if(stream)StartCoroutine(ConnectPc());
    }
    void PcIcon(float x,float y,bool headset,int c){
        if(!headset){
            Box(x-29,y-20,58,37,c);Box(x-25,y-16,50,29,0x102630);
            Box(x-2,y+17,4,7,c);Box(x-14,y+22,28,4,c);
            Box(x-18,y-8,18,3,c);Box(x-18,y-1,28,3,c);return;
        }
        Line(x-25,y-12,x-17,y-23,3,c);Line(x+25,y-12,x+17,y-23,3,c);
        Line(x-17,y-23,x+17,y-23,3,c);
        Line(x-31,y-11,x+31,y-11,4,c);Box(x-32,y-12,4,30,c);Box(x+28,y-12,4,30,c);
        Line(x-30,y+17,x-8,y+17,4,c);Line(x-8,y+17,x,y+11,4,c);Line(x,y+11,x+8,y+17,4,c);Line(x+8,y+17,x+30,y+17,4,c);
        Ring(x-14,y+2,4,2,c);Ring(x+14,y+2,4,2,c);
    }
    // Layered island skyline drawn by the same mesh UI as the game.
    void PcHorizon(float x,float y){
        float w=px+18;
        Gradient(0,0,w,H,0x0A2231,1,0,false);
        Box(x,y,701,768,0x133444);
        Gradient(x,y,701,469,0x06212E,1,0,true);
        Gradient(x,y+112,701,378,0xEF9D59,0,.89f,true);
        for(int j=-29;j<=29;j++){
            float d=4*Floor(Sqrt(885-j*j));
            Box(x+497-d,y+366+4*j,2*d,4,j<0?0xFFDF79:0xFFC362);
        }
        int Seed(int n)=>Abs((n+11)*781%137-63);
        for(int k=0;k<9;k++)for(int i=0;i<4;i++)
            Box(x+Seed(k)*8+i*12-32,y+288+Seed(k+6)*1.44f+i*4,22+Seed(i+k)*1.27f,4,0xFFE4B2,.41f);
        for(int i=0;i<71;i++){
            float h=8+Floor((.5f+.5f*Sin(i*.17f))*16+Seed(i+4)*.57f);
            Box(x+i*10,y+497-h,10,h,0x44535A);
        }
        // Low airfield buildings, control tower, dishes and signal mast.
        void Piece(float u,float v,float width,float height,int colour=0x102D36)=>Box(x+u,y+v,width,height,colour);
        Piece(323,447,216,52);Piece(391,357,34,96);
        Piece(380,335,56,27);Piece(375,330,66,7);
        Piece(390,322,35,9);Piece(408,297,3,30);
        Piece(388,343,42,9,0xE4B171);
        for(int i=0;i<5;i++)Piece(390+i*10,342,3,13);
        Piece(406,294,7,5,coral);
        Piece(479,390,3,63);Piece(462,404,36,3);
        for(int i=0;i<5;i++)Piece(466+5*i,408+i*5,5,5);
        for(int i=0;i<7;i++)Piece(335+i*28,461,18,10,0x997859);
        for(int i=0;i<47;i++)Piece(i*16,453+Seed(i+9)*.4f,16,48,0x123643);
        Piece(0,498,701,270,0x114050);
        for(int i=0;i<60;i++){
            float u=Seed(i+3)*9,t=Seed(i+14)*2;
            Box(x+u,y+503+t,22+Seed(i+1),3,i%2==0?0x296069:0x6F948A,.44f);
            Box(x+430+Seed(i+8)*1.8f+Sin(Time.unscaledTime*.7f+i)*6,y+503+i*2.6f,12+Seed(i+6),3,0xFFBB63,.8f-i*.012f);
        }
        for(int i=0;i<13;i++){
            int f=Seed(i+3);
            Piece(i*59,564+f,68,205,0x081D27);
            Piece(i*59+16,556+f,28,12,0x081D27);
        }
        void Frond(float u,float v,float size){
            const int leaf=0x09222B;
            for(int i=0;i<28;i++)Piece(u+Floor(i*i*.038f)*size,v+i*9*size,14*size,11*size,leaf);
            for(int b=0;b<9;b++){
                float dir=(b%2==0?-1:1),reach=9-b*.61f;
                for(int j=0;j<14;j++){
                    float a=Round((j+.1f)*reach*dir);
                    float q=Round(j*(j*.52f-2.6f-b*1.19f));
                    Piece(u+a*size,v+q*size,14*size,Max(3,22-j)*size,leaf);
                    if(j>4)Piece(u+a*size,v+(q+7)*size,5*size,(23-j*.83f)*size,leaf);
                }
            }
        }
        Frond(74,350,1.26f);Frond(196,429,.73f);Frond(669,425,.76f);
        Gradient(x,y+551,701,217,0x06161E,0,.91f,true);
        for(int i=0;i<3;i++)Slash(x+72+i*11,y+61,7,23,i==0?gold:paper);
        Bold("PC    /    VR",x+122,y+73,16,paper);
        Logo(x+66,y+121,1.11f);
        Bold("威克岛     /     拉斯维加斯大道",x+68,y+673,24,paper);
        Text("全域征服       ·       逐区突破            0.11.0",x+69,y+715,16,muted,true);
    }
}
#endif
