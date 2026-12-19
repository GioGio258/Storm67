using System.Numerics;

static partial class Program
{
    static void LoadPathChecks(){
        // A roof crosses X, Z and both vertical page boundaries, with a
        // separate building touching it only diagonally.
        foreach(int budget in new[]{1,17,320,200000}){
            var pages=new Dictionary<(int,int,int),ulong[]>();
            var released=new HashSet<(int,int,int)>();
            ulong[] Page(int a,int b,int c)=>pages.GetValueOrDefault((a,b,c));
            void Put(int x,int y,int z){
                var key=(x>>6,y>>6,z>>6);
                if(!pages.TryGetValue(key,out var p))pages[key]=p=new ulong[4096];
                p[((x&63)<<6)|(z&63)]|=1UL<<(y&63);
            }
            void Free(List<LoadPath67.Strip> bands){
                foreach(var band in bands){
                    int x=LoadPath67.X(band.key),z=LoadPath67.Z(band.key);
                    for(ulong m=band.mask;m!=0;m&=m-1){
                        int bit=BitOperations.TrailingZeroCount(m);
                        Require(bit==LoadPath67.Low(m),"first bit of a vertical span");
                        Require(released.Add((x,LoadPath67.Y(band.key)+bit,z)),"release once");
                    }
                }
            }
            var solver=new LoadPath67(Page,(x,y,z)=>y==0,Free);
            void Clear(int x,int y,int z) {
                Page(x>>6,y>>6,z>>6)[((x&63)<<6)|(z&63)]&=~(1UL<<(y&63));
                solver.Cut(x,y,z);
            }
            void Resolve(){
                int it=0;
                while(solver.Busy){
                    int used=solver.Step(budget);
                    Require(used<=budget&&used>0&&++it<500000,"bounded solver terminates");
                }
            }
            for(int y=0;y<129;y++){
                Put(41,y,57);Put(182,y,99);Put(191,y,103);
            }
            for(int x=39;x<=190;x++)for(int z=54;z<=102;z++){
                Put(x,129,z);Put(x,130,z);
            }
            Put(191,129,103);
            Clear(41,3,57);Resolve();
            Require(released.Count==0,"second pier carries roof and severed pier");
            Clear(182,2,99);
            solver.Cut(191,1,103,false);
            Resolve();
            int expected=152*49*2+125+126;
            Require(released.Count==expected&&released.Contains((190,130,102))&&!released.Contains((191,129,103)),
                $"complete unsupported storey drops across sector edges {released.Count}/{expected}");
            Clear(191,0,103);Resolve();
            Require(released.Count==expected+129,"neighbour falls only after losing its own support");
        }
        // Excavating the soil below an otherwise intact foundation should
        // trigger the same walk, even when the supporting cell is not cut.
        bool solid=true;int count=0;
        var blocks=new ulong[4096];blocks[0]=0xF00FU;
        var floor=new LoadPath67((x,y,z)=>x==0&&y==0&&z==0?blocks:null,
            (x,y,z)=>solid&&y==0,v=>count+=v.Sum(q=>BitOperations.PopCount(q.mask)));
        floor.Cut(0,0,0,false);floor.Step(500);
        Require(count==0,"intact ground carries lower band");
        solid=false;floor.Cut(0,0,0,false);floor.Step(500);
        Require(count==4&&blocks[0]==0xF000U,"excavation frees only the affected vertical interval");
        Console.WriteLine("PASS native load paths, 15,147-cell cross-sector collapse, remaining support, diagonal gaps and excavation");
    }
}
