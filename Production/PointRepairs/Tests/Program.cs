static class Check {
    static void Need(bool ok,string s){if(!ok)throw new InvalidOperationException(s);}
    record Site(int mode,int kind,float x,float z,float y,float w,float h,float yaw,List<(int ix,int iy,int iz,ushort old,ushort after)> edits);
    static List<Site> Oracle(string name){
        using var r=new BinaryReader(File.OpenRead("Production/PointRepairs/Survey/"+name+"Openings67.bytes"));
        Need(r.ReadUInt32()==0x3736504f,"survey format");int n=r.ReadUInt16();var sites=new List<Site>();
        for(int i=0;i<n;i++){
            int kind=r.ReadByte(),mask=r.ReadByte();var s=new Site(mask,kind,r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),r.ReadSingle(),new());
            for(int j=r.ReadUInt16();j>0;j--)s.edits.Add((r.ReadInt16(),r.ReadInt16(),r.ReadInt16(),r.ReadUInt16(),r.ReadUInt16()));
            Need(kind!=2||s.edits.Any(e=>e.old==0&&e.after!=0),"real column repair");
            Need(kind==2||s.edits.Any(e=>e.old!=0&&e.after==0),"actual opening");
            sites.Add(s);
        }return sites;
    }
    static void Header(SectorReader67 r,int arena){
        int n=1089*1089;r.Header(arena,1089);r.Heights(new short[n]);r.Block(n*3);r.Block(n);r.Block(1280*1024);
        foreach(int c in new[]{2,2,3,6,6,6,4})r.Group(c);r.Atlas();
    }
    static ushort[] Grid(byte[] b){var g=new ushort[64*64*64];for(int i=0;i<b.Length;i+=6)
        Array.Fill(g,(ushort)(b[i+4]+256*b[i+5]),b[i]*4096+b[i+1]*64+b[i+2],b[i+3]);return g;}
    static void Test(string file,int arena,int mode,byte[] pack,List<Site> sites,bool deny){
        using var stock=File.OpenRead(file);
        var active=new List<PointRepairStream67.Feature>();
        using var mapped=new PointRepairStream67(File.OpenRead(file),pack,_=>!deny,active);
        var allowed=deny?new List<Site>():sites.Where(s=>arena==1||(s.mode&(1<<mode))!=0).ToList();
        Need(allowed.Count==active.Count&&allowed.All(a=>active.Any(f=>a.x==f.x&&a.z==f.z&&a.kind==f.kind)),"exact per-mode active set");
        var edits=allowed.SelectMany(s=>s.edits).ToLookup(e=>(e.ix>>6,(e.iy+32)>>6,e.iz>>6));
        using var a=new SectorReader67(stock,false,(_,_)=>{});using var b=new SectorReader67(mapped,false,(_,_)=>{});
        Header(a,arena);Header(b,arena);int changed=0,count=0;
        while(a.ReadTile(out var before)){
            Need(b.ReadTile(out var after)&&before.x==after.x&&before.y==after.y&&before.z==after.z&&before.scale==after.scale,"stock tile topology");
            var key=((int)before.x/16,((int)before.y+8)/16,(int)before.z/16);
            byte[] ca=a.Contacts(before.solid),cb=b.Contacts(after.solid);
            var sa=a.Runs(before.runs);var sb=b.Runs(after.runs);
            var original=mapped.TakeOriginalRuns();
            Need(mapped.TakeOriginalRuns()==null,"each base record is returned once");
            if(before.type!=0||!edits.Contains(key)){
                Need(original==null,"unmodified tile has no support delta");
                Need(sa.SequenceEqual(sb)&&before.full==after.full&&before.mid==after.mid&&before.far==after.far&&
                    before.solid==after.solid&&ca.AsSpan(0,before.solid*8).SequenceEqual(cb.AsSpan(0,after.solid*8)),"untouched native tile");
                continue;
            }
            Need(original!=null&&sa.SequenceEqual(original),"support graph compares against untouched base runs");
            changed++;Need(after.full>0&&after.mid>0&&after.far>0&&after.solid>0,"all native LOD and collision layers");
            var ga=Grid(sa);var gb=Grid(sb);
            foreach(var e in edits[key]){
                int idx=(e.ix&63)*4096+((e.iy+32)&63)*64+(e.iz&63);
                Need(ga[idx]==e.old&&gb[idx]==e.after,"old and new reference cells");ga[idx]=e.after;count++;
            }
            Need(ga.SequenceEqual(gb),"no collateral cells in touched tile");
            // Rasterise the cooked collision faces adjacent to each repaired voxel and
            // compare to the actual volume; face positions use the game's axis order.
            var faces=new HashSet<int>();for(int i=0;i<after.solid*8;i+=8){
                int face=cb[i+3]&7,d=face/2,u=(d+1)%3,v=(d+2)%3;
                var p=new[]{(int)cb[i],(int)cb[i+1],(int)cb[i+2]};
                p[d]-=face%2;
                for(int j=0;j<cb[i+4];j++)for(int k=0;k<cb[i+5];k++){
                    p[u]+=j;p[v]+=k;faces.Add((p[0]*4096+p[1]*64+p[2])*6+face);p[u]-=j;p[v]-=k;
                }
            }
            foreach(var e in edits[key]){
                var p=new[]{e.ix&63,(e.iy+32)&63,e.iz&63};int id=p[0]*4096+p[1]*64+p[2];
                foreach(var (d,delta) in new[]{(0,4096),(1,64),(2,1)})for(int s=0;s<2;s++){
                    bool empty=s==0?p[d]==0||gb[id-delta]==0:p[d]==63||gb[id+delta]==0;
                    Need(faces.Contains(id*6+2*d+s)==(gb[id]!=0&&empty),"cooked contact follows actual aperture/column geometry");
                }
            }
        }
        Need(!b.ReadTile(out _)&&(a.Finish()??Array.Empty<byte>()).SequenceEqual(b.Finish()??Array.Empty<byte>()),"same shoulder bytes");
        Need(mapped.Position==mapped.Length&&stock.Position==stock.Length,"complete stream");
        Console.WriteLine($"{Path.GetFileName(file)} {(mode==0?"conquest":"breakthrough")} deny={deny}: {active.Count} features, {changed} tiles, {count} checked cell edits");
    }
    static void Main(string[] args){
        for(int i=0;i<2;i++)foreach(int m in new[]{0,1}){
            string name=i==0?"Wake":"Strip";var pack=File.ReadAllBytes("Assets/Resources/Tide/"+name+(i==1?"":m==0?"Conquest":"Breach")+"Repair67.bytes");
            // A single saved-object conflict excludes the entire connected tile group but not other sites.
            using(var f=File.OpenRead(Path.Combine(args[0],name+".v67"))){
                var all=Oracle(name).Where(s=>i==1||(s.mode&(1<<m))!=0).ToArray();var blocked=all[0];var rest=new List<PointRepairStream67.Feature>();
                using var partial=new PointRepairStream67(f,pack,v=>v.x!=blocked.x||v.z!=blocked.z,rest);
                Need(rest.Count>0&&rest.Count<all.Length&&rest.All(a=>a.x!=blocked.x||a.z!=blocked.z),"regional custom opt-out");
            }
            foreach(bool deny in new[]{true,false})Test(Path.Combine(args[0],name+".v67"),i,m,pack,Oracle(name),deny);
        }
    }
}
