static partial class Program {
    static void ReferenceRooms(){
            var baseRoom=new BuildingGeometry67.Room("survey fixture",0,0,5.32f,6.15f,9,0x9B7255,2,0,3);
            var original=BuildingGeometry67.RoomLayout(baseRoom);
            var tags=new HashSet<string>();
            foreach(var theme in Enum.GetValues<BuildingGeometry67.ReferenceUse>()){
                if(theme==BuildingGeometry67.ReferenceUse.None)continue;
                var plan=BuildingGeometry67.RoomLayout(baseRoom.Dress(theme));
                var core=plan.Where(b=>b.role==BuildingGeometry67.Role.Core).Select(b=>(b.x,b.y,b.z,b.w,b.h,b.d,b.level));
                Require(core.SequenceEqual(original.Where(b=>b.role==BuildingGeometry67.Role.Core)
                    .Select(b=>(b.x,b.y,b.z,b.w,b.h,b.d,b.level))),"theme must not shift floors, stairs or door jambs: "+theme);
                var stock=original.Where(b=>b.role==BuildingGeometry67.Role.Fixture&&b.solid).Select(Id).ToHashSet();
                var fixtures=plan.Where(b=>b.role==BuildingGeometry67.Role.Fixture&&b.solid&&!stock.Contains(Id(b))).ToArray();
                Require(fixtures.Length>=6&&fixtures.Count(b=>b.x+b.w*.5f>-.53f&&b.y-b.h*.5f<2&&b.y>0)==0,
                    "fixture collision must leave the doorway/central aisle clear: "+theme);
                Require(fixtures.All(b=>b.group>0&&b.y-b.h*.5f>=-.03f&&b.y+b.h*.5f<=2*BuildingGeometry67.Storey),
                    "fixtures must be removable and not float below the floors: "+theme);
                string fingerprint=string.Join(';',fixtures.Select(b=>$"{b.x},{b.z},{b.w},{b.tint}"));
                Require(tags.Add(fingerprint),"copy of another site's furniture: "+theme);
            }
            Console.WriteLine($"PASS {tags.Count} distinct reference fit-outs: structural geometry, walk lane and damage groups");
    }
    static (float,float,float,float,float,float,int) Id(BuildingGeometry67.Box b)=>(b.x,b.y,b.z,b.w,b.h,b.d,b.tint);
}
