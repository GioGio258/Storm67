using System;
using System.Collections.Generic;

// Walk only fragments adjacent to changed voxels. Addresses are global 25 cm
// cell coordinates, so an import-chunk boundary cannot count as a foundation.
internal sealed class VoxelSupport67
{
    internal const ushort NoCell=0, Present=1, Grounded=2;
    const byte Visiting=1, Supported=2, Detached=3, Pending=4;
    readonly Dictionary<long,byte> status=new Dictionary<long,byte>(2048);
    readonly List<long> visit=new List<long>(1024);
    readonly Stack<long> todo=new Stack<long>(1024);
    static readonly int[] descent={0,1,4,5,3,2};
    internal static long Key(int x,int y,int z)=>((long)x<<24)|((long)y<<12)|(uint)z;
    internal static int X(long key)=>(int)(key>>24);
    internal static int Y(long key)=>(int)((key>>12)&4095);
    internal static int Z(long key)=>(int)(key&4095);
    internal static long Beyond(long key,int face){
        int x=X(key),y=Y(key),z=Z(key),d=(face&1)==0?-1:1;
        if(face<2)x+=d;
        else if(face<4)y+=d;
        else z+=d;
        return (uint)x<4096u&&(uint)y<4096u&&(uint)z<4096u?Key(x,y,z):-1;
    }
    internal int Scan(IEnumerable<long> damaged,Func<long,ushort> get,Func<long,int,long,bool> bond,
        Action<IReadOnlyList<long>> detach,int budget=13500,int componentLimit=3500){
        status.Clear();
        int removed=0;
        foreach(long seed in damaged){
            // A partial cut can sever an existing bond without removing the
            // whole source cell. Inspect both the affected cell and its sides.
            for(int face=-1;face<6&&budget>0;face++){
                long first=face<0?seed:Beyond(seed,face);
                if(first<0||status.ContainsKey(first)||get(first)==NoCell)continue;
                status[first]=Visiting;visit.Clear();todo.Clear();visit.Add(first);todo.Push(first);
                bool grounded=false,uncertain=false;
                while(todo.Count>0&&!grounded&&!uncertain){
                    long p=todo.Pop();
                    if(--budget<0){uncertain=true;break;}
                    if(get(p)==Grounded){grounded=true;break;}
                    // Depth first, toward the ground first. Tall intact walls
                    // ordinarily meet a fixed cell before exploring a storey.
                    foreach(int d in descent){
                        long q=Beyond(p,d);
                        if(q<0||get(q)==NoCell||!bond(p,d,q))continue;
                        status.TryGetValue(q,out byte prior);
                        if(prior==Supported||get(q)==Grounded){grounded=true;break;}
                        if(prior==Pending){uncertain=true;break;}
                        if(prior!=0)continue;
                        if(visit.Count>=componentLimit){uncertain=true;break;}
                        status[q]=Visiting;visit.Add(q);todo.Push(q);
                    }
                }
                byte state=grounded?Supported:uncertain?Pending:Detached;
                foreach(long v in visit)status[v]=state;
                if(state==Detached){removed+=visit.Count;detach(visit);}
            }
            if(budget<=0)break;
        }
        return removed;
    }

    internal static int Index(int x,int y,int z)=>(x<<12)+(y<<6)+z;
    // Access immutable cold tiles without expanding every visited volume.
    // Sector run streams and Studio edits both use ascending cell addresses.
    internal static ushort ColdCell(byte[] runs,int cell){
        int low=0,high=runs.Length/6;
        while(low<high){
            int mid=low+((high-low)>>1),i=mid*6;
            int first=Index(runs[i],runs[i+1],runs[i+2]);
            if(cell<first)high=mid;
            else if(cell>=first+runs[i+3])low=mid+1;
            else return (ushort)(runs[i+4]|runs[i+5]<<8);
        }
        return 0;
    }
}
