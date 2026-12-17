using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    void MusterIcon(float x,float y,float radius){
        Ring(x,y,radius+3,2.5f,ink,.85f);
        Ring(x,y,radius,1.85f,teal,.92f);
        Diamond(x,y,radius*.434f,ink);
        Diamond(x,y,radius*.30f,teal);
    }
    void MusterWorld(){
        if(!MusterLive||!active||InLink)return;
        Vector3 mark=MusterPoint;
        float range=Distance(Focus,mark);
        if(range<4.2f)return;
        if(ScreenOf(mark+Up(2.35f),out var p)&&p.y>130&&!CoversVehicleSight(p,21,25)&&
            (Abs(p.x-px)>45||Abs(p.y-py)>43)){
            MusterIcon(p.x,p.y,12);
            Box(p.x-47,p.y+15,94,19,ink,.79f);
            Bold("集结 "+RoundToInt(range)+"m",p.x,p.y+24,13,teal,1);
            return;
        }
        if(range<18&&Abs(DeltaAngle(yaw,Heading(mark-Focus)))<18)return;
        float angle=DeltaAngle(yaw,Heading(mark-Focus));
        if(Abs(angle)<cam.fieldOfView*cam.aspect*.40f)return;
        float side=angle>=0?1:-1;
        float x=side>0?W-73:73,y=H*.538f;
        Box(x-36,y-19,72,50,ink,.72f);
        Tri(x+side*26,y,6,side*90,teal);
        MusterIcon(x,y,9);
        Bold(RoundToInt(range)+" m",x,y+19,12,teal,1);
    }
    void SquadStatusHUD(float x,float bottom){
        if(walking||vr&&VrShift)return;
        int row=0,live=0;
        foreach(var u in actors)if(SquadMate(u)){
            float y=bottom-17-row*27;row++;
            if(u.Live)live++;
            Box(x,y-12,143,25,0x142433,.92f);
            string state=SquadStatus(u);
            int tone=u.down?coral:u.Live?(state=="到位"?teal:paper):muted;
            RoleGlyph(u.role,x+12,y-1,6.35f,tone);
            Bold(u.call,x+25,y-1,13,tone);
            Bold(state,x+136,y-1,12,tone,2);
            if(u.Live)Box(x+24,y+8,35*Clamp01(u.hp/100),2,tone,.87f);
        }
        if(row==0)return;
        float top=bottom-17-row*27;
        Box(x,top-11,143,22,0x213442,.94f);
        Bold(directive.Active?OrderName():"小队",x+7,top,13,directive.Active?teal:paper);
        Bold(directive.Active?CeilToInt(Max(0,orderTime-Time.time))+"s":live+"/"+row,x+136,top,13,muted,2);
    }
}
