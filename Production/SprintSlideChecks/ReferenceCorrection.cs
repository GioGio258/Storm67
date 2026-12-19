static partial class Program {
    static void ReferenceCorrections(string[] args){
        var keys=new HashSet<(float,float,float)>();
        foreach(var kind in Enum.GetValues<CabinRules67.Kind>())
        for(int seat=0;seat<(kind==CabinRules67.Kind.Plane?1:kind==CabinRules67.Kind.Bike?2:3);seat++){
            var s=CabinRules67.Mount(kind,seat);
            Require(s.fov>=64&&s.fov<=85&&keys.Add((s.x,s.y,s.z)),"distinct controlled seat and readable field");
        }
        Require(CabinRules67.BikeImpact(0,1,true)==0&&CabinRules67.BikeImpact(12,.2f,true)==0&&
            CabinRules67.BikeImpact(18,1,false)==0&&CabinRules67.BikeImpact(14,.9f,true)>2&&
            CabinRules67.BikeImpact(99,1,true)<=6.5f,"only head-on structural obstacles cause minor bike wear");
        void Knee(float up,float low){
            float length=up+low-.013f,rest=LegMotion67.LocalCrouchDrop(1);
            LegMotion67.Joint(up,low,length-rest,out _,out _,out var bend);
            Require(bend>.18f&&bend<.39f,"proportional thigh and shin bend, not lowered camera only");
        }
        Knee(.395f,.413f);Knee(.332f,.353f);
        Require(LegMotion67.LocalCrouchBack(88,1)>LegMotion67.LocalCrouchBack(35,1)+.10f,
            "downward eye view preserves a near-plane body setback");
        Console.WriteLine($"PASS {keys.Count} distinct vehicle seats, low damage motorcycle impact, and proportional modeled knee bend");

        var source=args.Length==0?"Assets/StreamingAssets/Strip.v67":
            Path.Combine(Path.GetDirectoryName(args[0])??"", "Strip.v67");
        if(!File.Exists(source)||new FileInfo(source).Length<10_000_000)return;
        const int side=1089;
        static short[] ReadHeights(string path){
            using var input=new BinaryReader(File.OpenRead(path));
            input.BaseStream.Position=12;
            var values=new short[side*side];
            for(int k=0;k<values.Length;k++)values[k]=input.ReadInt16();
            return values;
        }
        static float Seam(short[] data){
            short At(int x,int z)=>data[(z+544)*side+x+544];
            float prior=0;int checkedEdges=0;
            void Edge(int x,int z,int dx,int dz){
                short a=At(x,z),b=At(x+4*dx,z+4*dz);
                float first=a*.01f,last=b*.01f;
                for(int k=1;k<4;k++){
                    float stored=At(x+dx*k,z+dz*k)*.01f,coarse=first+(last-first)*k/4f;
                    prior=Math.Max(prior,Math.Abs(stored-coarse));
                    Require(Math.Abs(GroundSpikeFix67.RimHeight(a,b,k)-coarse)<.00001f,
                        "rendered mesh and original coarse collider edge share the exact interpolation");
                    checkedEdges++;
                }
            }
            for(int x=-320;x<320;x+=4){Edge(x,-256,1,0);Edge(x,256,1,0);}
            for(int z=-256;z<256;z+=4){Edge(-320,z,0,1);Edge(320,z,0,1);}
            Require(checkedEdges==1728,"every detailed/coarse seam sample tested");
            return prior;
        }
        var original=ReadHeights(source);
        string wake=Path.Combine(Path.GetDirectoryName(source)??"","Wake.v67");
        float vegasGap=Seam(original);
        if(File.Exists(wake)&&new FileInfo(wake).Length>10_000_000){
            float wakeGap=Seam(ReadHeights(wake));
            Console.WriteLine($"PASS all fine/coarse seams on both maps; maximum original difference {wakeGap:F2}/{vegasGap:F2} game units");
        }
        // The published Strip now bakes the measured spikes before fitting
        // the interior sills. Exercise the compatibility reader on the exact
        // recorded legacy centimetres and the already repaired terrain.
        var stock=(short[])original.Clone();
        foreach(var rise in GroundSpikeFix67.Rises)for(int i=0;i<rise.Length;i+=4)
            stock[(rise[i+1]+544)*side+rise[i]+544]=rise[i+2];
        var actual=(short[])stock.Clone();
        var stats=GroundSpikeFix67.Apply(1,actual,side);
        Require(stats.patches==37&&stats.vertices==385,"legacy rises match their recorded heights");
        Require(actual.Where((x,k)=>x!=stock[k]).Count()==385&&
            actual.Where((x,k)=>x>stock[k]).Count()==0,"only remove the targeted rises");
        Require(GroundSpikeFix67.Apply(1,actual,side)==(0,0)&&GroundSpikeFix67.Apply(0,stock,side)==(0,0),
            "no duplicate changes or changes to the other map");
        int protectedCell=(GroundSpikeFix67.Rises[0][1]+544)*side+GroundSpikeFix67.Rises[0][0]+544;
        var personalized=(short[])stock.Clone();
        var withSave=GroundSpikeFix67.Apply(1,personalized,side,i=>i==protectedCell);
        Require(withSave.patches==36&&personalized[protectedCell]==stock[protectedCell],
            "a saved edit preserves its entire terrain patch");
        var current=(short[])original.Clone();
        Require(GroundSpikeFix67.Apply(1,current,side)==(0,0)&&current.SequenceEqual(original),
            "current heights include all matching legacy corrections");
        Console.WriteLine($"PASS Vegas native ground pre-baked, {stats.vertices} legacy vertices covered by compatibility checks");
    }
}
