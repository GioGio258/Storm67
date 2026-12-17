static partial class Program
{
    static void CablePaths()
    {
        const int width=37, height=15, area=width*height;
        int[] delta={1,-1,width,-width,width+1,width-1,1-width,-1-width};
        int At(int x,int y)=>x+width*y;
        var terrain=new byte[area];var edges=new byte[area];var zones=new byte[area];
        var entry=new byte[area];var steer=new byte[area];
        var solver=new CableFlow67(width,terrain,edges);
        int left=At(3,7),middle=At(18,7),right=At(33,7);
        int goal=At(18,8);
        var spans=new []{
            new CableFlow67.Link(left,middle,CableFlow67.RidePrice(3.0f),1),
            new CableFlow67.Link(middle,left,CableFlow67.RidePrice(3.0f),2),
            new CableFlow67.Link(middle,right,CableFlow67.RidePrice(3.4f),3),
            new CableFlow67.Link(right,middle,CableFlow67.RidePrice(3.4f),4)
        };
        void Edges(Random rng=null)
        {
            Array.Clear(edges);
            for(int i=1;i<area;i++){
                if(terrain[i]==0)continue;
                for(int d=0;d<8;d++){
                    int k=i+delta[d],reverse=d<4?d^1:11-d;
                    if(k<=i||terrain[k]==0||rng?.Next(13)==0)continue;
                    edges[i]|=(byte)(1<<d);edges[k]|=(byte)(1<<reverse);
                }
            }
        }
        Dictionary<int,List<CableFlow67.Link>> Arrivals(IEnumerable<CableFlow67.Link> links)=>
            links.GroupBy(x=>x.to).ToDictionary(g=>g.Key,g=>g.ToList());
        void Solve(int team,int destination,IEnumerable<CableFlow67.Link> links,int budget=5)
        {
            solver.Begin(zones,team,Arrivals(links),entry,steer);solver.Goal(destination,0);
            while(!solver.Advance(budget)){}
        }
        bool Can(int i,int team)=>terrain[i]!=0&&(zones[i]&team)!=0;
        // Independent reference: enumerate *forward* edges at every node, and
        // find each sampled origin's minimum with the standard binary heap.
        int Reference(int origin,int destination,int team,CableFlow67.Link[] links)
        {
            if(!Can(origin,team)||!Can(destination,team))return Infinity;
            var best=Enumerable.Repeat(Infinity,area).ToArray();
            var todo=new PriorityQueue<int,int>();
            void Offer(int p,int n)
            {
                if(n>=best[p])return;
                best[p]=n;todo.Enqueue(p,n);
            }
            Offer(origin,0);
            while(todo.TryDequeue(out int i,out int price)){
                if(price!=best[i])continue;
                if(i==destination)return price;
                for(int d=0;d<8;d++){
                    if((edges[i]&(1<<d))==0)continue;
                    int k=i+delta[d];
                    if(!Can(k,team))continue;
                    // The two orthogonal neighbors must not be forbidden to this team.
                    if(d>=4&&(!Can(At(k%width,i/width),team)||!Can(At(i%width,k/width),team)))continue;
                    Offer(k,price+terrain[i]*(d>=4?14:10)/10);
                }
                foreach(var link in links)
                    if(link.from==i&&Can(link.to,team))Offer(link.to,price+link.price);
            }
            return Infinity;
        }
        int Journey(int origin,int expected,int boardingExpected)
        {
            int sailed=0;
            for(int i=0;i<180;i++){
                if(origin==expected)return sailed;
                byte direction=steer[origin];
                Require(direction!=0,"bot route stops short of its goal");
                int after;
                if(direction!=CableFlow67.Here)after=origin+delta[direction-1];
                else{
                    var link=spans.Single(x=>x.token==entry[origin]);
                    Require(link.from==origin,"bot attempts to board from the wrong landing");
                    after=link.to;sailed++;
                }
                Require(solver.CostAt(after)<solver.CostAt(origin),"route has a loop or a nondecreasing step");
                if(boardingExpected>0)Require(terrain[after]<56,"valuable custom line routed bot through water");
                origin=after;
            }
            throw new InvalidOperationException("bot route did not terminate");
        }
        for(int y=1;y<height-1;y++)for(int x=1;x<width-1;x++){
            terrain[At(x,y)]=(byte)(x<6||x>30||x>=17&&x<=19?10:56);
            zones[At(x,y)]=3;
        }
        Edges();
        foreach(int shore in new[]{left,right}){
            Solve(1,goal,Array.Empty<CableFlow67.Link>());
            int swimming=solver.CostAt(shore);
            Require(entry[shore]==0&&swimming<Infinity,"no custom links: swim is available");
            Solve(1,goal,spans);
            Require(entry[shore]==(shore==left?1:4)&&solver.CostAt(shore)<swimming/2,"bot should prefer the custom crossing");
            Require(Journey(shore,goal,1)==1,"shore bot takes exactly one crossing");
            Require(entry[At(18,9)]==0,"already on island: bot stays on its dry path");
        }
        Solve(1,right,spans);
        Require(Journey(left,right,2)==2,"two custom crossings chain through the island");
        Solve(1,left,spans);
        Require(Journey(right,left,2)==2,"both custom crossings support return trips");
        Solve(1,goal,spans.Where(x=>x.token>2));
        Require(entry[left]==0&&entry[right]==4,"deleting one line preserves the other route");
        zones[middle]=2;
        Solve(1,goal,spans);
        Require(entry[left]==0&&entry[right]==0,"forbidden boarding/exit is not used");
        Solve(2,goal,spans);
        Require(Journey(left,goal,1)==1,"other team can use its allowed portal");
        zones[middle]=3;
        var tie=new[]{new CableFlow67.Link(goal,middle,10,9)};
        Solve(1,middle,tie);
        Require(solver.CostAt(goal)==10&&entry[goal]==0,"tie chooses ordinary footpath");
        int comparisons=0;
        for(int seed=0;seed<40;seed++){
            var rng=new Random(seed+1901);
            for(int y=1;y<height-1;y++)for(int x=1;x<width-1;x++){
                terrain[At(x,y)]=new byte[]{0,10,9,56}[rng.Next(4)];
                zones[At(x,y)]=(byte)(rng.Next(7)==0?rng.Next(1,3):3);
            }
            Edges(rng);
            for(int side=1;side<=2;side++){
                int target=At(rng.Next(1,width-1),rng.Next(1,height-1));
                terrain[target]=10;zones[target]=3;Edges(rng);
                Solve(side,target,spans,1+seed%17);
                for(int i=0;i<72;i++){
                    int cell=At(rng.Next(1,width-1),rng.Next(1,height-1));
                    Require(solver.CostAt(cell)==Reference(cell,target,side,spans),
                        $"mixed traversal cost mismatch seed={seed} side={side} from={cell} to={target}");
                    comparisons++;
                }
            }
        }
        Console.WriteLine($"PASS custom cable routing: both shores, both directions, chaining, deletion, allowed zones, no forced detour; {comparisons} independent costs");
    }
}
