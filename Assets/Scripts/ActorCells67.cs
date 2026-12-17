using System;
using System.Collections.Generic;

// Small, ordered 2-D queries for short-range avoidance, not a gameplay
// proximity approximation. The caller still applies the exact 3-D tests.
internal sealed class ActorCells67
{
    internal const int Limit=64;
    const float CellWidth=5f;
    readonly struct Cell : IEquatable<Cell> {
        readonly int x,z;
        internal Cell(int x,int z){this.x=x;this.z=z;}
        public bool Equals(Cell value)=>x==value.x&&z==value.z;
        public override bool Equals(object value)=>value is Cell cell&&Equals(cell);
        public override int GetHashCode()=>unchecked(x*73856093^z*19349663);
    }
    readonly Dictionary<Cell,ulong> cells=new Dictionary<Cell,ulong>(Limit);
    readonly Cell[] last=new Cell[Limit];
    ulong alive;
    static int Bucket(float p)=>(int)MathF.Floor(p/CellWidth);
    internal void Clear(){cells.Clear();alive=0;}
    internal void Put(int index,float x,float z,bool active){
        ulong flag=1UL<<index;
        var cell=new Cell(Bucket(x),Bucket(z));
        if((alive&flag)!=0){
            var prior=last[index];
            if(active&&prior.Equals(cell))return;
            ulong rest=cells[prior]&~flag;
            if(rest==0)cells.Remove(prior);
            else cells[prior]=rest;
            alive&=~flag;
        }
        if(!active)return;
        cells.TryGetValue(cell,out var mask);
        cells[cell]=mask|flag;last[index]=cell;alive|=flag;
    }
    internal ulong Nearby(float x,float z,float radius){
        int x0=Bucket(x-radius),x1=Bucket(x+radius),z0=Bucket(z-radius),z1=Bucket(z+radius);
        ulong mask=0;
        for(int j=z0;j<=z1;j++)for(int i=x0;i<=x1;i++)
            if(cells.TryGetValue(new Cell(i,j),out ulong found))mask|=found;
        return mask;
    }
    // Portable bit-scan for Unity's desktop, Mono and IL2CPP targets.
    // Ascending IDs retain the old floating-point addition order.
    internal static int Pop(ref ulong mask){
        ulong lower=mask&(0UL-mask);
        int i=0;
        if((lower&0xffffffffUL)==0){lower>>=32;i+=32;}
        if((lower&0xffffUL)==0){lower>>=16;i+=16;}
        if((lower&0xffUL)==0){lower>>=8;i+=8;}
        if((lower&0xfUL)==0){lower>>=4;i+=4;}
        if((lower&0x3UL)==0){lower>>=2;i+=2;}
        if((lower&1UL)==0)i++;
        mask&=mask-1;
        return i;
    }
}
