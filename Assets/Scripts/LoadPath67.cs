using System;
using System.Collections.Generic;

// World columns in 25 cm units. Each page covers 16 m vertically. A bit
// represents an actual occupied cell, never the bounding box of a building.
// Torn components are walked to completion over multiple frames if necessary.
internal sealed class LoadPath67
{
    // [x:12][z:12][y-page:4]. Page addresses tolerate out-of-bounds
    // neighbours, which the loader rejects instead of wrapping a map edge.
    internal static int Key(int x,int y,int z)=>(x<<16)|(z<<4)|(y>>6);
    internal static int X(int k)=>k>>16;
    internal static int Z(int k)=>(k>>4)&4095;
    internal static int Y(int k)=>(k&15)*64;
    static int Row(int k)=>((k>>10)&4032)|((k>>4)&63);
    const int Local=(63<<16)|(63<<4);
    internal static int Low(ulong m){
        int k=0;
        if((m&0xffffffffUL)==0){m>>=32;k+=32;}
        if((m&65535UL)==0){m>>=16;k+=16;}
        if((m&255UL)==0){m>>=8;k+=8;}
        if((m&15UL)==0){m>>=4;k+=4;}
        if((m&3UL)==0){m>>=2;k+=2;}
        return k+((m&1UL)==0?1:0);
    }
    internal readonly struct Strip {
        internal readonly int key;
        internal readonly ulong mask;
        internal Strip(int key,ulong mask){this.key=key;this.mask=mask;}
    }
    sealed class Page {
        internal ulong[] cells;
        internal readonly ulong[] seen=new ulong[4096],stable=new ulong[4096];
        internal int pass;
    }
    readonly Func<int,int,int,ulong[]> read;
    readonly Func<int,int,int,bool> footing;
    readonly Action<List<Strip>> release;
    readonly Func<int,ulong,bool> coreContact;
    readonly Dictionary<int,Page> pages=new Dictionary<int,Page>();
    readonly Dictionary<int,ulong> damage=new Dictionary<int,ulong>();
    readonly List<Strip> starts=new List<Strip>(500);
    readonly List<Strip> island=new List<Strip>(1024);
    readonly Stack<Strip> frontier=new Stack<Strip>(1024);
    int epoch;
    internal bool Busy=>damage.Count!=0||starts.Count!=0||frontier.Count!=0;
    internal LoadPath67(Func<int,int,int,ulong[]> read,Func<int,int,int,bool> footing,Action<List<Strip>> release,Func<int,ulong,bool> coreContact=null){
        this.coreContact=coreContact;
        this.read=read;this.footing=footing;this.release=release;
    }
    static ulong First(ulong m)=>m&(~m+1);
    // Scan one page when first needed, including the exact vertical runs
    // on either side of the boundary. Reuse occupancy across later impacts.
    Page Read(int key){
        int id=key&~Local;
        if(pages.TryGetValue(id,out var page))return page;
        var bits=read(X(id)>>6,Y(id)>>6,Z(id)>>6);
        if(bits!=null)page=new Page{cells=bits};
        pages[id]=page;
        return page;
    }
    internal void Cut(int x,int y,int z,bool gone=true){
        int k=Key(x,y,z);
        ulong bit=1UL<<(y&63);
        if(gone&&pages.TryGetValue(k&~Local,out var p)&&p!=null)p.cells[Row(k)]&=~bit;
        Check(k,bit);
    }
    internal void Check(int k,ulong bits){
        damage.TryGetValue(k,out ulong old);
        damage[k]=old|bits;
    }
    void Seed(int key,ulong mask){
        if(mask!=0)starts.Add(new Strip(key,mask));
    }
    void Begin(){
        epoch++;
        foreach(var entry in damage){
            int key=entry.Key;
            ulong m=entry.Value;
            Seed(key,m|(m<<1)|(m>>1));
            Seed(key-16,m);Seed(key+16,m);
            Seed(key-65536,m);Seed(key+65536,m);
            if((key&15)>0)Seed(key-1,m<<63);
            if((key&15)<15)Seed(key+1,m>>63);
        }
        damage.Clear();
    }
    static ulong Spread(ulong bits,ulong mask){
        // Grow only connected intervals. Multiple candidate floors in the
        // *same* column are separate unless there is a physical path.
        ulong before;
        do{before=bits;bits|=((bits<<1)|(bits>>1))&mask;}while(bits!=before);
        return bits;
    }
    bool Visit(int key,ulong touch,bool initial=false){
        var p=Read(key);
        if(p==null)return false;
        int r=Row(key);
        ulong cells=p.cells[r];
        touch&=cells;
        if(touch==0)return false;
        if(p.pass!=epoch){p.pass=epoch;Array.Clear(p.seen,0,p.seen.Length);Array.Clear(p.stable,0,p.stable.Length);}
        // Previously proven supports may be revisited as paths. A cell
        // already in this component cannot count as an anchor for itself.
        ulong known=p.seen[r];
        if(!initial&&(p.stable[r]&touch)!=0)return true;
        ulong fresh=touch&~known;
        if(fresh==0)return false;
        if(initial)fresh=First(fresh);
        ulong full=Spread(fresh,cells);
        var band=new Strip(key,full);
        p.seen[r]|=full;island.Add(band);
        if(initial&&(touch&~(known|full))!=0)Seed(key,touch&~(known|full));
        if(footing(X(key),Y(key)+Low(full),Z(key))||coreContact!=null&&coreContact(key,full))return true;
        frontier.Push(band);
        return false;
    }
    void Finish(bool anchored){
        frontier.Clear();
        if(island.Count==0)return;
        foreach(var band in island){
            var p=pages[band.key&~Local];
            int r=Row(band.key);
            if(anchored)p.stable[r]|=band.mask;
            else p.cells[r]&=~band.mask;
        }
        if(!anchored)release(island);
        island.Clear();
    }
    internal int Step(int budget){
        int used=0;
        while(used<budget){
            if(frontier.Count==0){
                if(starts.Count==0){
                    if(damage.Count==0)break;
                    Begin();
                }
                int last=starts.Count-1;
                var seed=starts[last];starts.RemoveAt(last);
                if(Visit(seed.key,seed.mask,true))Finish(true);
            }else{
                var edge=frontier.Pop();
                int k=edge.key;
                ulong m=edge.mask;
                // Depth first, descending before moving farther along a beam.
                bool fixedBelow=((k&15)<15&&(m>>63)!=0&&Visit(k+1,1))||
                    Visit(k-16,m)||Visit(k+16,m)||Visit(k-65536,m)||Visit(k+65536,m)||
                    ((k&15)>0&&(m&1)!=0&&Visit(k-1,1UL<<63));
                if(fixedBelow||frontier.Count==0)Finish(fixedBelow);
            }
            used++;
        }
        return used;
    }
}
