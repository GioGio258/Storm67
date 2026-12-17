static partial class Program
{
    static void SquadControl()
    {
        var mark=new SquadDirective67();
        Require(!mark.Active&&mark.Objective==-1,"free squad by default");
        Require(float.IsInfinity(SquadDirective67.AimRank(-1,5)),"behind-player selection");
        Require(float.IsInfinity(SquadDirective67.AimRank(.8f,14)),"outside view selected");
        Require(float.IsInfinity(SquadDirective67.AimRank(.99f,431)),"far off-map selected");
        Require(SquadDirective67.AimRank(.995f,95)<SquadDirective67.AimRank(.908f,67),"centre flag should win");
        mark.SetSite(4,false,22);Require(mark.Objective==4&&mark.Action==SquadAction67.Capture&&!mark.Expired(83.9f),"capture intent");
        mark.Secured(51,false);Require(mark.Objective==4&&mark.Action==SquadAction67.Defend,"capture becomes hold");
        mark.Lost(59);Require(mark.Action==SquadAction67.Capture&&mark.EndsAt==80,"recapture keeps bounded expiration");
        mark.Secured(72,true);Require(!mark.Active,"closed sectors release old command");
        mark.SetRally(12);Require(mark.Active&&mark.Objective==-1&&mark.Expired(48),"local rally never becomes a site command and has a time budget");
        mark.Clear();Require(!mark.Active,"cancel restores autonomous squad");
        var notes=new BattleNotes67();
        Require(notes.Count==0,"clean battle report");
        for(int i=0;i<46;i++)notes.Add((BattleEvent67)(i%6),i,i*.96f);
        Require(notes.Count==18,"bounded match timeline");
        for(int i=0;i<18;i++){
            var a=notes.Recent(i);
            Require(a.value==45-i&&a.time==(45-i)*.96f&&a.type==(BattleEvent67)((45-i)%6),"newest first after wrap");
        }

        const int n=43,l=n*n;
        int[] off={1,-1,n,-n,n+1,n-1,1-n,-1-n};
        var ground=new byte[l];var links=new byte[l];var area=new byte[l];
        int I(int x,int y)=>y*n+x;
        int root=I(9,21),target=I(30,21);
        byte terrainAt(int x,int y)=>x>=17&&x<=23&&y!=21?(byte)56:(byte)10;
        for(int y=1;y<n-1;y++)for(int x=1;x<n-1;x++){
            ground[I(x,y)]=terrainAt(x,y);
            area[I(x,y)]=(byte)(x==19&&y==21?2:3);
        }
        void Edges()
        {
            Array.Clear(links);
            for(int i=1;i<l;i++){
                if(ground[i]==0)continue;
                for(int j=0;j<8;j++)if(ground[i+off[j]]!=0)links[i]|=(byte)(1<<j);
            }
        }
        Edges();
        var field=new RallyField67(n,ground,links);
        void Bake(int team,int origin,int budget)
        {
            field.Begin(origin,area,team);
            Require(!field.Reached(origin),"unfinished wave published");
            while(!field.Advance(budget)){}
        }
        Bake(0,root,7);
        Require(field.Reached(root)&&!field.Reached(target),"closed gate blocks blue without trying to swim");
        Bake(1,root,9);
        Require(field.Reached(target)&&!field.Reached(I(21,19)),"legal bridge only; do not route through water");
        int at=target,moves=0;
        while(at!=root){
            int next=field.Step(at);
            Require(next!=at&&ground[next] is >0 and <=25&&(area[next]&2)!=0,"rally path steps on unsafe cell");
            at=next;Require(++moves<80,"rally path loops");
        }
        Require(moves==21,"dry forward route reaches the actual anchor");
        Bake(1,target,31);
        Require(field.Reached(root),"new command works in both directions");
        // Change the underlying map while a search is pending. The new epoch
        // cannot use queued cells from the interrupted one.
        field.Begin(root,area,1);
        Require(!field.Advance(31),"test did not leave work in flight");
        ground[I(20,21)]=0;Edges();
        Bake(1,target,1);
        Require(!field.Reached(root),"destroyed gate did not invalidate rally");
        int compared=0;
        for(int seed=0;seed<32;seed++){
            var rng=new Random(197+seed);
            for(int y=1;y<n-1;y++)for(int x=1;x<n-1;x++){
                int p=I(x,y);
                ground[p]=(byte)(rng.Next(13) switch {0=>0,1=>56,2=>9,_=>10});
                area[p]=(byte)(rng.Next(8) switch {0=>1,1=>2,_=>3});
            }
            ground[root]=10;area[root]=3;Edges();
            for(int team=0;team<2;team++){
                Bake(team,root,seed%11+1);
                bool Allowed(int p)=>ground[p] is >0 and <=25&&(area[p]&(1<<team))!=0;
                var reference=new int[l];Array.Fill(reference,int.MaxValue);
                var q=new PriorityQueue<int,int>();
                q.Enqueue(root,0);reference[root]=0;
                while(q.TryDequeue(out int from,out int cost)){
                    if(reference[from]!=cost)continue;
                    for(int d=0;d<8;d++){
                        if((links[from]&(1<<d))==0)continue;
                        int to=from+off[d];
                        if(!Allowed(to)||d>=4&&(!Allowed(I(from%n,to/n))||!Allowed(I(to%n,from/n))))continue;
                        int price=cost+ground[to]*(d<4?10:14)/10;
                        // The reverse field charges its origin tile. This
                        // reference walks outward and charges its destination.
                        if(price>500||price>=reference[to])continue;
                        reference[to]=price;q.Enqueue(to,price);
                    }
                }
                for(int i=0;i<l;i++){
                    Require(field.Reached(i)==(reference[i]!=int.MaxValue),"mask/topology distance parity");
                    if(field.Reached(i)&&i!=root)
                        Require(reference[field.Step(i)]<reference[i],"non-descending relay path");
                    compared++;
                }
            }
        }
        Console.WriteLine($"PASS command intent / bounded battle report / safe dry rally through 2 team masks and {compared} independent reachability checks");
    }

    static void CrowdNeighbors()
    {
        const int total=ActorCells67.Limit;
        const float r=4.243f;
        var crowd=new ActorCells67();
        var x=new float[total];var y=new float[total];var z=new float[total];var live=new bool[total];
        var rng=new Random(67);
        int oldScans=0,newScans=0,denseScans=0,checks=0;
        var actual=new List<int>(total);var wanted=new List<int>(total);
        for(int frame=0;frame<360;frame++){
            crowd.Clear();
            bool dense=frame%9==0;
            float range=dense?11:420;
            float Get()=>range*((float)rng.NextDouble()-.5f);
            for(int i=0;i<total;i++){
                x[i]=Get();y[i]=Get()*.27f;z[i]=Get();
                live[i]=rng.Next(13)!=0;
                crowd.Put(i,x[i],z[i],live[i]);
            }
            // Match the real frame: some units already moved before others
            // request avoidance; others were revived or removed mid-frame.
            for(int i=0;i<total;i++){
                if(frame%5==0)live[i]=!live[i];
                x[i]+=i%2==0?3.3f:-.21f;
                crowd.Put(i,x[i],z[i],live[i]);
                actual.Clear();wanted.Clear();
                bool exact(int j)=>live[j]&&j!=i&&MathF.Abs(y[i]-y[j])<=2.05f&&
                    MathF.Pow(x[i]-x[j],2)+MathF.Pow(z[i]-z[j],2)<=18;
                for(int j=0;j<total;j++)if(exact(j))wanted.Add(j);
                ulong mask=crowd.Nearby(x[i],z[i],r);
                int used=0;
                while(mask!=0){
                    int index=ActorCells67.Pop(ref mask);
                    Require(live[index],"stale cell member");
                    used++;
                    if(exact(index))actual.Add(index);
                }
                Require(actual.SequenceEqual(wanted),"moving near candidates or stable order mismatch");
                if(dense)denseScans+=used;
                else {oldScans+=total;newScans+=used;}
                checks++;
            }
        }
        crowd.Clear();crowd.Put(63,-5,-.00001f,true);crowd.Put(0,.25f,0,true);
        var corner=crowd.Nearby(-2.6f,0,r);
        Require(ActorCells67.Pop(ref corner)==0&&ActorCells67.Pop(ref corner)==63&&corner==0,"bit 63, negative cell and stable tie order");
        Require(newScans*8<oldScans,"fixture is not exercising spatial rejection");
        Console.WriteLine($"PASS short-range avoidance: {checks} ordered scan comparisons, sparse fixture candidates {oldScans}->{newScans}, dense candidates {denseScans}");
    }
}
