using System;

internal static class TourSelection67
{
    static readonly (string name,float x,float z)[] wake={
        ("北湾栈桥",19.5f,156),("西港木桥",-149.5f,-50),
        ("西港船坞",-229.75f,-4.75f),("营区码头",127.5f,136.5f)
    };
    static readonly (string name,float x,float z)[] vegas={
        ("艺廊天桥",179,91),("中心街人行桥",0,57),("西南步桥",-224,-222)
    };
    internal static (string name,float x,float z)[] BridgeStops(int map)=>map==0?wake:vegas;
    internal static bool AtStop(float x,float z,float targetX,float targetZ)=>
        Math.Abs(x-targetX)<.15f&&Math.Abs(z-targetZ)<.15f;
    internal static int Wrap(int index,int count){
        if(count<=0)return 0;
        int k=index%count;return k<0?k+count:k;
    }
    internal static int Adjacent(int tab,int step,int count,Predicate<int> available){
        int direction=step<0?-1:1;
        for(int i=1;i<=count;i++){
            int candidate=Wrap(tab+i*direction,count);
            if(available(candidate))return candidate;
        }
        return 0;
    }
}
