using System;
using System.Collections.Generic;

// Off-mesh links for the game's infantry only. The regular navigation fields
// remain unchanged, so spawn logic and vehicles never try to board a cable.
internal sealed class CableFlow67
{
    internal const int Infinity=1<<27;
    internal const byte Here=9;
    internal readonly struct Link
    {
        internal readonly int from,to,price;
        internal readonly byte token;
        internal Link(int from,int to,int price,byte token)
        {
            this.from=from;this.to=to;this.price=price;this.token=token;
        }
    }
    readonly byte[] terrain,passages;
    readonly int[] cost,stride;
    readonly CostBuckets67 work;
    byte[] allowed,entry,step;
    int teamBit;
    IReadOnlyDictionary<int,List<Link>> arrivals;
    internal CableFlow67(int width,byte[] terrain,byte[] passages)
    {
        this.terrain=terrain;this.passages=passages;
        stride=new[]{1,-1,width,-width,width+1,width-1,1-width,-1-width};
        cost=new int[terrain.Length];
        work=new CostBuckets67(new int[cost.Length],new int[cost.Length],Infinity);
    }
    internal void Begin(byte[] allowed,int teamBit,IReadOnlyDictionary<int,List<Link>> arrivals,byte[] entry,byte[] step)
    {
        this.allowed=allowed;this.teamBit=teamBit;this.arrivals=arrivals;this.entry=entry;this.step=step;
        Array.Fill(cost,Infinity);Array.Clear(entry,0,entry.Length);Array.Clear(step,0,step.Length);
    }
    bool Allowed(int i)=>terrain[i]!=0&&(allowed[i]&teamBit)!=0;
    internal void Goal(int i,int price)
    {
        if(Allowed(i))work.Lower(i,price,cost);
    }
    internal bool Advance(int budget)
    {
        while(budget-->0){
            if(!work.TryTake(out int p))return true;
            for(int d=0;d<stride.Length;d++){
                if((passages[p]&(1<<d))==0)continue;
                int i=p+stride[d];
                if(!Allowed(i))continue;
                if(d>=4&&(!Allowed(p+(d%2==0?1:-1))||!Allowed(p+(d<6?stride[2]:stride[3]))))continue;
                int next=cost[p]+terrain[i]*(d<4?10:14)/10;
                if(next>cost[i]||next==cost[i]&&(entry[i]==0||entry[p]!=0))continue;
                if(next<cost[i])work.Lower(i,next,cost);
                entry[i]=entry[p];step[i]=(byte)(1+(d<4?(d^1):11-d));
            }
            if(arrivals.TryGetValue(p,out var links))
            foreach(var link in links){
                if(!Allowed(link.from)||!Allowed(link.to))continue;
                // Prefer ordinary walking on ties. Real use must save enough
                // journey time to cover the pause for attaching/dismounting.
                int next=cost[p]+link.price;
                if(next>=cost[link.from])continue;
                work.Lower(link.from,next,cost);
                entry[link.from]=link.token;step[link.from]=Here;
            }
        }
        return false;
    }
    // Approximate the time of an infantry leg on the same scale as the
    // existing land/water cell weights, including a short boarding pause.
    internal static int RidePrice(float seconds)=>(int)(seconds*34+.5f)+32;
    internal int CostAt(int i)=>cost[i];
}
