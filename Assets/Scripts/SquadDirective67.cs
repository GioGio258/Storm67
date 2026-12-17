using System;

internal enum SquadAction67 : byte { None, Capture, Defend, Rally }

internal struct SquadDirective67
{
    internal SquadAction67 Action { get; private set; }
    internal int Site { get; private set; }
    internal float EndsAt { get; private set; }
    internal bool Active => Action!=SquadAction67.None;
    internal int Objective => Action==SquadAction67.Capture||Action==SquadAction67.Defend?Site:-1;
    internal void SetSite(int site,bool friendly,float now){
        Site=site;Action=friendly?SquadAction67.Defend:SquadAction67.Capture;
        EndsAt=now+(friendly?45:62);
    }
    internal void SetRally(float now){
        Site=-1;Action=SquadAction67.Rally;EndsAt=now+36;
    }
    internal void Clear(){this=default;}
    internal bool Expired(float now)=>Active&&now>=EndsAt;
    internal void Secured(float now,bool closed){
        if(closed)Clear();
        else {Action=SquadAction67.Defend;EndsAt=now+29;}
    }
    internal void Lost(float now){
        if(Action==SquadAction67.Defend){Action=SquadAction67.Capture;EndsAt=Math.Min(EndsAt,now+36);}
    }
    // dot is from the *visible* point of view, not an unconstrained nearest
    // objective. A flag off screen or behind the player is never selected.
    internal static float AimRank(float dot,float distance){
        if(dot<.901f||distance<.02f||distance>430)return float.PositiveInfinity;
        return (1-dot)*96+distance*.014f;
    }
}

internal sealed class RallyField67
{
    const int Infinity=1<<27,MaxTravel=500;
    readonly int[] delta,cost;
    readonly byte[] terrain,edges,step;
    readonly int width;
    readonly CostBuckets67 queue;
    byte[] open;
    int bit;
    internal bool Ready { get; private set; }
    internal RallyField67(int width,byte[] terrain,byte[] edges){
        this.width=width;this.terrain=terrain;this.edges=edges;
        delta=new[]{1,-1,width,-width,width+1,width-1,1-width,-1-width};
        cost=new int[terrain.Length];step=new byte[cost.Length];
        queue=new CostBuckets67(new int[cost.Length],new int[cost.Length],Infinity);
    }
    internal void Begin(int root,byte[] mask,int team){
        open=mask;bit=1<<team;Ready=false;queue.Reset();
        Array.Fill(cost,Infinity);Array.Clear(step,0,step.Length);
        if(Allowed(root))queue.Lower(root,0,cost);
    }
    bool Allowed(int i)=>terrain[i]!=0&&terrain[i]<=25&&(open==null||(open[i]&bit)!=0);
    internal bool Advance(int nodes){
        if(Ready)return true;
        while(nodes-->0){
            if(!queue.TryTake(out int current)){Ready=true;return true;}
            for(int j=0;j<delta.Length;j++){
                if((edges[current]&(1<<j))==0)continue;
                int i=current+delta[j];
                if(!Allowed(i)||j>=4&&(!Allowed(current+(j%2==0?1:-1))||!Allowed(current+(j<6?width:-width))))continue;
                int next=cost[current]+terrain[i]*(j<4?10:14)/10;
                if(next>MaxTravel||next>=cost[i])continue;
                queue.Lower(i,next,cost);
                step[i]=(byte)(1+(j<4?j^1:11-j));
            }
        }
        return false;
    }
    internal bool Reached(int i)=>Ready&&cost[i]<Infinity;
    internal int Direction(int i)=>step[i]-1;
    internal int Step(int i)=>step[i]==0?i:i+delta[step[i]-1];
}
