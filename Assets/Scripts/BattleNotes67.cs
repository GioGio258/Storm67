internal enum BattleEvent67 : byte { Captured, Lost, Sector, SquadCapture, Assembled, Rescue }

internal sealed class BattleNotes67
{
    internal readonly struct Entry {
        internal readonly BattleEvent67 type;
        internal readonly int value;
        internal readonly float time;
        internal Entry(BattleEvent67 type,int value,float time){this.type=type;this.value=value;this.time=time;}
    }
    const int Capacity=18;
    readonly Entry[] log=new Entry[Capacity];
    int write;
    internal int Count { get; private set; }
    internal void Add(BattleEvent67 type,int value,float time){
        log[write]=new Entry(type,value,time);
        write=(write+1)%Capacity;
        if(Count<Capacity)Count++;
    }
    internal Entry Recent(int offset)=>log[(write+Capacity-1-offset)%Capacity];
}
