using System;

internal enum ConfirmedMark67 : byte { None, Infantry, Head, Vehicle }

internal sealed class Confirmations67
{
    const float Life=1.24f;
    readonly (ConfirmedMark67 mark,float until)[] items=new (ConfirmedMark67,float)[5];
    internal int Count{get;private set;}
    internal ConfirmedMark67 At(int i)=>items[i].mark;
    internal float Left(int i,float now)=>items[i].until-now;
    internal void Clear()=>Count=0;
    internal void Prune(float now){
        int keep=0;
        for(int i=0;i<Count;i++)if(items[i].until>now)items[keep++]=items[i];
        Count=keep;
    }
    internal void Push(ConfirmedMark67 mark,float now){
        if(mark==ConfirmedMark67.None)return;
        Prune(now);
        if(Count==items.Length)Array.Copy(items,1,items,0,--Count);
        items[Count++]=(mark,now+Life);
    }
    internal static ConfirmedMark67 Kind(bool local,bool defeated,bool hull,bool passenger,bool head)=>
        !local||!defeated||passenger?ConfirmedMark67.None:
        hull?ConfirmedMark67.Vehicle:head?ConfirmedMark67.Head:ConfirmedMark67.Infantry;

    // Check only the short part of the confirmed game hit within the capsule.
    // The original cast still decides all collisions and damage.
    internal static bool HeadContact(float x,float y,float z,float dx,float dy,float dz,
        float minX,float minY,float minZ,float maxX,float maxY,float maxZ,float padding){
        // Do not label a hit that first entered the torso as a head hit
        // merely because the extended query would cross the head later.
        if(y<minY-padding-.07f||y>maxY+padding+.14f)return false;
        float enter=0,leave=.60f;
        bool Axis(float p,float d,float lo,float hi){
            lo-=padding;hi+=padding;
            if(Math.Abs(d)<.0001f)return p>=lo&&p<=hi;
            float a=(lo-p)/d,b=(hi-p)/d;
            enter=Math.Max(enter,Math.Min(a,b));leave=Math.Min(leave,Math.Max(a,b));
            return enter<=leave;
        }
        return Axis(x,dx,minX,maxX)&&Axis(y,dy,minY,maxY)&&Axis(z,dz,minZ,maxZ);
    }

    // 11 x 11 silhouettes in the existing HUD pixel-art style, no font assets.
    internal static readonly ushort[] Skull={
        0b00011111000,0b00111111100,0b01111111110,0b11111111111,0b11001110011,
        0b11001110011,0b11111011111,0b01111111110,0b00111111100,0b00101010100,0b00101010100
    };
    internal static readonly ushort[] Gear={
        0b00001110000,0b01001110010,0b01111111110,0b00111111100,0b11110001111,
        0b11110001111,0b11110001111,0b00111111100,0b01111111110,0b01001110010,0b00001110000
    };
    internal const int White=0xF7F4E9, Red=0xFF525B, Steel=0xBADEEE;
    internal static int Color(ConfirmedMark67 mark)=>mark==ConfirmedMark67.Head?Red:
        mark==ConfirmedMark67.Vehicle?Steel:White;
}
