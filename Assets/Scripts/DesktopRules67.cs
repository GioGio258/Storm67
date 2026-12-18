using System;
using System.Collections.Generic;
using System.Numerics;

internal static class DesktopRules67
{
    internal static bool PracticeSupply(bool walking,bool playing,bool local)=>walking&&playing&&local;
    internal static bool AttackerDeployment(bool occupied,float control,int defenders,bool closed,int flag,int first,int last)=>
        occupied&&control>=1&&defenders==0&&(closed?flag<first:flag>=first&&flag<last);
    internal static bool AttackerSecured(bool closed,int owner,float balance,int defenders)=>
        !closed&&owner==0&&balance>=1&&defenders==0;
    internal static float Lift(float y,int direction,float dt,float range)=>y+direction*dt*Math.Max(3,range*.47f);
    internal static float CameraHeight(float requested,float floor)=>Math.Max(floor,Math.Min(375,requested));
    internal static bool InSelection(bool circle,Vector2 origin,Vector2 end,IReadOnlyList<Vector2> path,Vector2 point){
        if(circle)return (point-origin).LengthSquared()<=(end-origin).LengthSquared();
        if(path.Count<3)return false;
        bool inside=false;
        for(int i=0,j=path.Count-1;i<path.Count;j=i++){
            var a=path[j];var b=path[i];
            var d=b-a;var r=point-a;
            if(d.LengthSquared()>.001f&&Math.Abs(d.X*r.Y-d.Y*r.X)<=.01f&&
                Vector2.Dot(d,r)>=0&&Vector2.Dot(d,r)<=d.LengthSquared())return true;
            if((a.Y>point.Y)!=(b.Y>point.Y)&&point.X<a.X+(point.Y-a.Y)*(b.X-a.X)/(b.Y-a.Y))inside=!inside;
        }
        return inside;
    }
}
