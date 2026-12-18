using UnityEngine;
using static UnityEngine.Mathf;

public partial class Frontline {
    bool sightBench,benchHip,fullSight;
    int benchSlot;
    float benchX=>px-624;
    float benchY=>py-352;
    int BenchWeapon(){
        int k=page==Page.Pause&&player!=null&&player.Live?player.Spell:picks[selected];
        return k>=0&&k<FirearmCount?k:picks[selected];
    }
    void OpenSightBench(){
        if(vr||sightBench||!ready||transition)return;
        installed.CopyTo(draft,0);sightBench=true;benchHip=fullSight=false;
        SelectBenchGun(BenchWeapon());
        lastChange=Time.unscaledTime;
    }
    void SelectBenchGun(int k){
        benchSlot=k;
    }
    void CloseSightBench(bool apply){
        if(apply){
            for(int k=0;k<FirearmCount;k++)
                if(!ApplySight(k,draft[k])){
                    SelectBenchGun(k);return;
                }
            if(!exam)PlayerPrefs.Save();
            if(!playing&&exhibition)PreviewSoldier();
            Sound("equip",.38f);
        }
        ReleaseSightPreview();sightBench=false;lastChange=Time.unscaledTime;
    }
    void SightBenchKeys(){
        if(fullSight&&Key(KeyCode.Escape)){fullSight=false;return;}
        if(Key(KeyCode.Space)){fullSight=!fullSight;return;}
        if(Key(KeyCode.Escape)||Key(KeyCode.K)){CloseSightBench(false);return;}
        if(Key(KeyCode.Return)||Key(KeyCode.KeypadEnter)){CloseSightBench(true);return;}
        if(Key(KeyCode.UpArrow))SelectBenchGun((benchSlot+FirearmCount-1)%FirearmCount);
        if(Key(KeyCode.DownArrow))SelectBenchGun((benchSlot+1)%FirearmCount);
        if(Key(KeyCode.LeftBracket)||Key(KeyCode.RightBracket)||Key(KeyCode.LeftArrow)||Key(KeyCode.RightArrow)){
            int step=Key(KeyCode.RightBracket)||Key(KeyCode.RightArrow)?1:-1;
            int count=sightList.Length;
            draft[benchSlot].index=(draft[benchSlot].index+step+count)%count;
        }
    }
    bool BenchTab(string label,float x,float y,float w,float h,bool on){
        bool hot=Over(x,y,w,h);
        Box(x,y,w,h,on?gold:hot?0x35596A:mid);
        Bold(label,x+w*.5f,y+h*.5f,16,on?ink:hot?white:paper,1);
        return Clicked(x,y,w,h);
    }
    void BenchGuns(float x,float y){
        Bold("武器",x,y+15,18,paper);
        Text("12",x+207,y+15,16,muted,true,2);
        for(int k=0;k<FirearmCount;k++){
            float top=y+40+k*41;
            bool on=benchSlot==k,hot=Over(x,top,210,38);
            Box(x,top,210,38,on?0x274B54:hot?mid:panel);
            if(on)Box(x,top,4,38,gold);
            Bold(marks[k],x+14,top+19,16,on?gold:paper);
            if(k==4||k==picks[selected])Bold(k==4?"副":"主",x+181,top+19,14,on?paper:muted,2);
            if(!installed[k].Same(draft[k]))Diamond(x+194,top+19,4,teal);
            if(Clicked(x,top,210,38))SelectBenchGun(k);
        }
    }
    void BenchModels(float x,float y){
        Bold("瞄具型号",x,y+15,18,paper);
        Text("倍率",x+306,y+15,15,muted,true,2);
        for(int i=0;i<sightList.Length;i++){
            var opt=sightList[i];
            float top=y+40+i*49.2f;
            bool on=draft[benchSlot].index==i,hot=Over(x,top,320,45);
            Box(x,top,320,45,on?0x254D54:hot?mid:panel);
            if(on)Box(x,top,4,45,teal);
            float cy=top+22.5f;
            SightGlyph(i,x+27,cy,on?teal:muted);
            Bold(opt.title,x+52,cy,16,on?teal:paper);
            Bold(opt.Label,x+305,cy,17,on?teal:muted,2);
            if(Clicked(x,top,320,45))draft[benchSlot].index=i;
        }
    }
    void BenchAdjust(float x,float y){
        ref var config=ref draft[benchSlot];
        Bold("镜框大小",x,y+18,17,paper);
        Bold("分划样式",x,y+70,17,paper);
        Bold("分划颜色",x,y+122,17,paper);
        float start=x+112;
        for(int i=0;i<sightScale.Length;i++){
            string label=RoundToInt(sightScale[i]*100)+"%";
            if(BenchTab(label,start+i*131,y,126,36,i==config.scale))config.scale=i;
        }
        for(int i=0;i<markLabels.Length;i++){
            float left=start+i*105;
            if(BenchTab(markLabels[i],left,y+52,100,36,i==config.mark))config.mark=i;
            float top=y+104;
            bool hot=Over(left,top,100,36),on=i==config.tint;
            Box(left,top,100,36,on?paper:hot?muted:mid);
            Box(left+2,top+2,96,32,panel);
            Box(left+12,top+14,76,8,markColours[i]);
            if(Clicked(left,top,100,36))config.tint=i;
        }
    }
    void DrawSightBench(){
        float x=benchX,y=benchY;
        Box(0,0,W,H,0x030A0F,.81f);
        if(fullSight){
            Box(x,y,1248,704,ink);
            DrawBenchPreview(x+16,y+10,1216);
            return;
        }
        Box(x,y,1248,704,ink,.985f);
        Box(x,y,1248,2,mid);
        Box(x,y,216,3,gold);
        Box(x+24,y+24,5,30,gold);
        Bold("瞄具改装",x+43,y+39,27,paper);
        Bold(marks[benchSlot],x+254,y+38,24,gold);
        Text(gearType[benchSlot],x+447,y+40,16,muted);
        Bold("每把武器单独保存",x+1220,y+39,16,muted,2);
        Box(x+24,y+71,1200,1,mid);
        BenchGuns(x+24,y+84);
        BenchModels(x+904,y+84);
        BenchAdjust(x+252,y+467);
        DrawBenchPreview(x+252,y+86,632);
        Box(x+24,y+626,1200,1,mid);
        if(Button("重置为机瞄","",x+24,y+641,210,false,45)){
            draft[benchSlot]=SightSetup.Iron;
        }
        int dirty=0;
        for(int k=0;k<FirearmCount;k++)if(!installed[k].Same(draft[k]))dirty++;
        Diamond(x+260,y+664,5,dirty>0?teal:muted);
        Text(dirty==0?"对局中按 [ 或 ] 快速切镜":dirty+" 把武器有未保存的改动",x+275,y+664,16,dirty>0?teal:muted);
        if(Button("取消","ESC",x+804,y+641,178,false,45))CloseSightBench(false);
        if(Button("保存改装","ENTER",x+994,y+641,230,true,45))CloseSightBench(true);
    }
}
