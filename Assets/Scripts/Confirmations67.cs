using System;
using System.Collections.Generic;

internal enum ConfirmedMark67 : byte { None, Infantry, Head, Vehicle }

internal sealed class Confirmations67
{
    readonly Queue<ConfirmedMark67> pending=new Queue<ConfirmedMark67>(64);
    float begins,until;
    internal ConfirmedMark67 Current{get;private set;}
    internal int Pending=>pending.Count;
    internal void Clear(){pending.Clear();begins=until=0;Current=ConfirmedMark67.None;}
    internal float Alpha(float now)=>Current==ConfirmedMark67.None?0:
        Math.Min(1,Math.Max(0,(now-begins+.023f)/.071f))*Math.Min(1,Math.Max(0,(until-now)/.10f));
    internal void Advance(float now){
        if(Current!=ConfirmedMark67.None&&now<until)return;
        Current=pending.Count==0?ConfirmedMark67.None:pending.Dequeue();
        if(Current==ConfirmedMark67.None)return;
        begins=now;
        // Each entry gets at least one presentation tick, even when a frame is late.
        // Shorten a big backlog slightly rather than dropping simultaneous events.
        until=now+(Current==ConfirmedMark67.Vehicle?.42f:pending.Count>8?.22f:.37f);
    }
    internal void Push(ConfirmedMark67 mark){
        if(mark!=ConfirmedMark67.None)pending.Enqueue(mark);
    }
    internal static ConfirmedMark67 Kind(bool local,bool defeated,bool hull,bool passenger,bool head)=>
        !local||!defeated?ConfirmedMark67.None:
        hull?ConfirmedMark67.Vehicle:head&&!passenger?ConfirmedMark67.Head:ConfirmedMark67.Infantry;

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
