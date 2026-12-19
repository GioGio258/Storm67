using System.Collections.Generic;
using UnityEngine;
using static Clay;
using static UnityEngine.Mathf;
using static BuildingGeometry67;

public partial class Frontline
{
    static bool InPlan(float[] polygon,float x,float z){
        bool inside=false;
        for(int i=0,j=polygon.Length-2;i<polygon.Length;j=i,i+=2){
            float a=polygon[j+1],b=polygon[i+1];
            if((a>z)!=(b>z)&&x<(polygon[i]-polygon[j])*(z-a)/(b-a)+polygon[j])inside=!inside;
        }
        return inside;
    }
    bool NumberedStationInsideFlag(float x,float z){
        foreach(var site in layout.points){
            var poly=site.outline;
            for(int dx=-1;dx<=1;dx++)for(int dz=-1;dz<=1;dz++)
                if(InPlan(poly,x+dx*6.8f,z+dz*6.8f))return true;
            for(int i=0,j=poly.Length-2;i<poly.Length;j=i,i+=2){
                float lo=0,hi=1;
                bool Clip(float a,float b,float center){
                    float d=b-a;
                    if(Abs(d)<.0001f)return Abs(a-center)<6.85f;
                    float low=(center-6.85f-a)/d,high=(center+6.85f-a)/d;
                    lo=Max(lo,Min(low,high));hi=Min(hi,Max(low,high));
                    return lo<=hi;
                }
                if(Clip(poly[j],poly[i],x)&&Clip(poly[j+1],poly[i+1],z))return true;
            }
        }
        return false;
    }

    bool ProtectedOpenSite(int zone)=>WakeConquest&&layout.points[zone].source==4||
        HotelBreach&&(layout.points[zone].id=="1A"||layout.points[zone].id=="2B");
    // The inventory in the private sources establishes the area use, not the
    // exact art: Wake signal consoles, lockers, stores and dock workstations;
    // Strip hotel counters, seating, display plinths and a utility passage.
    static ReferenceUse ReferenceFor(string label)=>label switch {
        "雷达阵地"=>ReferenceUse.Signal,"北岸营区"=>ReferenceUse.Locker,
        "一号机库" or "南岸库区" or "西侧仓区"=>ReferenceUse.Cargo,
        "储油区"=>ReferenceUse.Pump,
        "北湾滩头" or "营区码头" or "西港船坞" or "沉船平台"=>ReferenceUse.Dock,
        "奥林匹斯" or "酒店大堂" or "礼堂花园"=>ReferenceUse.Reception,
        "克拉广场" or "艺廊酒店" or "西侧艺廊" or "东侧艺廊" or "空中庭院"=>ReferenceUse.Gallery,
        "排水隧道"=>ReferenceUse.Utility,_=>ReferenceUse.None
    };
    bool RotundaReserve(float x,float z){
        if(!HotelBreach)return false;
        var local=Y(10)*(XZ(x,z)-Palace(0,0,0));
        return Abs(local.x)<48&&local.z> -35.9f&&local.z<25.9f;
    }
    ReferenceUse NearbyReferenceUse(float x,float z){
        float shortest=54*54;ReferenceUse use=ReferenceUse.None;
        foreach(var site in layout.points){
            float dist=(site.x-x)*(site.x-x)+(site.z-z)*(site.z-z);
            var candidate=ReferenceFor(site.name);
            if(dist<shortest&&candidate!=ReferenceUse.None){shortest=dist;use=candidate;}
        }
        return use;
    }
    Shell FitSiteHouse(Vector3 seed,int zone){
        if(ProtectedOpenSite(zone))return null;
        var flag=layout.points[zone];var outline=flag.outline;
        for(int n=0;n<110;n++){
            bool small=n>=38;
            var p=seed+Y(n*137.5f)*XZ(Sqrt(n)*1.48f,0);
            p.y=Soil(p.x,p.z);
            var size=small?V(5.32f,3.38f,6.15f):V(6.62f,6.35f,7.85f);
            if((!InPlan(outline,p.x,p.z)&&Flat(p-seed).sqrMagnitude>17*17)||Wet(p)||UpperLane(p)||!InTheatre(p,false)||
                Flat(p-XZ(flag.x,flag.z)).sqrMagnitude<5.2f*5.2f)continue;
            float w=size.x*.5f,d=size.z*.5f,min=p.y,max=p.y;
            bool stable=true;
            for(int x=-2;x<=2&&stable;x++)for(int z=-2;z<=2;z++){
                var q=p+XZ(x*(w+.4f)*.5f,z*(d+.6f)*.5f);
                float y=Soil(q.x,q.z);min=Min(min,y);max=Max(max,y);
                if(RoadAt(q.x,q.z)||Wet(q)||BridgeFoot(q.x,q.z)||HotelBreach&&(LobbyCut(q.x,q.y+1,q.z)||RotundaReserve(q.x,q.z))){stable=false;break;}
            }
            if(!stable||max-min>.64f)continue;
            p.y=max+.063f;
            int exits=0;
            foreach(int sign in new[]{-1,1}){
                var entry=p+XZ(0,sign*(d+.78f));float ground=Soil(entry.x,entry.z);
                if(Abs(ground-p.y)<.29f&&!Physics.CheckBox(entry+Up(1.15f),V(.57f,.89f,.52f),Quaternion.identity,Scenery))
                    exits|=sign<0?1:2;
            }
            if(exits==0)continue;
            bool Protected(float x,float z,float margin)=>Abs(x-p.x)<w+margin&&Abs(z-p.z)<d+margin;
            bool overlaps=false;
            foreach(var f in layout.points){
                if(Protected(f.x,f.z,1.72f))overlaps=true;
                foreach(var cluster in new[]{f.spawns,f.entries})
                    for(int j=0;j<cluster.Length;j+=2)if(Protected(cluster[j],cluster[j+1],1.05f))overlaps=true;
            }
            foreach(var bay in garages)if(Protected(bay[0],bay[1],3.65f))overlaps=true;
            foreach(var q in objectives)if(q[2]!=0&&Protected(q[0],q[1],Max(q[4],q[5])+.54f))overlaps=true;
            if(overlaps||Physics.CheckBox(p+Up(size.y*.5f+.28f),V(w+.24f,size.y*.5f,d+.24f),Quaternion.identity,Scenery))continue;
            if(buildingSurvey!=null)foreach(var existing in buildingSurvey.Rooms)
                if(existing.Overlaps(p.x-w,p.y-.5f,p.z-d,p.x+w,p.y+size.y,p.z+d)){overlaps=true;break;}
            if(Applied)foreach(var edit in profile.parts){
                if(edit.map!=arena)continue;
                if(new Bounds(p+Up(size.y*.5f),size+Vector3.one*.6f).Intersects(edit.Box)){overlaps=true;break;}
            }
            if(overlaps)continue;
            var colors=arena==0?new[]{0x386C72,0x967652,0x6B7E53,0x426F85}:new[]{0xA48156,0x80585B,0x518687,0xA28458};
            string[] names=arena==0?new[]{"值班楼","岸勤办公室","维修站","料库"}:new[]{"礼宾室","街角值班室","艺廊后场","街区办公室"};
            var theme=ReferenceFor(flag.name);
            string themed=theme switch{
                ReferenceUse.Signal=>"雷达值班室", ReferenceUse.Locker=>"营区储物间", ReferenceUse.Cargo=>"物资库",
                ReferenceUse.Pump=>"泵务控制间",ReferenceUse.Dock=>"码头勤务间",ReferenceUse.Reception=>"接待室",
                ReferenceUse.Gallery=>"展厅休息室",ReferenceUse.Utility=>"管线值班室",_=>names[zone%4]};
            var room=new Room(themed,p.x,p.z,size.x,size.z,5+zone%4,colors[zone%4],small?1:2,p.y,exits,theme);
            return BuildSiteHouse(room,p,min);
        }
        return null;
    }
    Shell BuildSiteHouse(Room room,Vector3 at,float ground){
        var h=new Shell(at,room.width,room.depth,room.levels,5,0,room.name,blocks.Count){
            gameFrame=true,guarded=true,resistance=.46f};
        foreach(var b in RoomLayout(room)){
            h.Floor(b.level);
            h.Block(V(b.x,b.y,b.z),V(b.w,b.h,b.d),C(b.tint,b.alpha),roomMatter[(int)b.finish],b.solid);
            h.pieces[h.pieces.Count-1].role=b.role;h.pieces[h.pieces.Count-1].assembly=b.group;
        }
        h.Floor(0);
        float baseDepth=at.y-ground+.17f;
        h.B(0,-baseDepth*.5f,0,room.width-.07f,baseDepth,room.depth-.07f,arena==0?0x65716F:0x75685B,Matter.Masonry,true);
        h.pieces[h.pieces.Count-1].role=Role.Core;
        // A low narrow contrasting border picks up the palette of the 2B lobby.
        foreach(int s in new[]{-1,1})h.B(s*(room.width*.5f-.92f),.047f,0,.09f,.022f,room.depth-1.4f,room.trim,Matter.Tile);
        h.Bake();blocks.Add(h);SiteRoomDoors(room,at,h);
        ReferenceCourtyard(room,at);
        Physics.SyncTransforms();
        return h;
    }

    void ReferenceCourtyard(Room room,Vector3 house){
        if(room.theme==ReferenceUse.None||room.theme==ReferenceUse.Utility)return;
        for(int side=-1;side<=1;side+=2){
            var at=house+XZ(side*(room.width*.5f+1.87f),.6f);
            float ground=Soil(at.x,at.z);
            at.y=ground;
            if(GroundBlocked(at))continue;
            var q=new Shell(at,1.65f,2.16f,1,3,0,"院侧 · "+room.name,blocks.Count){
                gameFrame=true,resistance=.43f,guarded=true};
            void Prop(float x,float y,float z,float w,float h,float d,int color,Matter matter){
                q.B(x,y,z,w,h,d,color,matter,true);
                var piece=q.pieces[q.pieces.Count-1];piece.role=Role.Fixture;piece.assembly=1;
            }
            if(room.theme==ReferenceUse.Reception||room.theme==ReferenceUse.Gallery){
                Prop(0,.18f,0,1.26f,.36f,1.89f,0x68655E,Matter.Masonry);
                Prop(0,.403f,0,1.34f,.12f,1.96f,0xA6967C,Matter.Tile);
                for(int i=-1;i<=1;i++)Prop(0,.71f,i*.53f,.76f,.53f,.68f,0x626E54,Matter.Timber);
            }else{
                Prop(0,.065f,0,1.29f,.13f,1.88f,0x6F5F4A,Matter.Timber);
                for(int i=-1;i<=1;i+=2){
                    Prop(0,.459f,i*.462f,1.12f,.66f,.802f,room.trim,Matter.Timber);
                    Prop(0,.811f,i*.462f,1.19f,.095f,.847f,0x928570,Matter.Timber);
                }
            }
            q.Bake();blocks.Add(q);Physics.SyncTransforms();return;
        }
        bool GroundBlocked(Vector3 p){
            if(!InTheatre(p,false)||Wet(p)||UpperLane(p)||RotundaReserve(p.x,p.z))return true;
            for(int x=-1;x<=1;x++)for(int z=-1;z<=1;z++){
                var v=p+XZ(x*.84f,z*1.14f);
                if(RoadAt(v.x,v.z)||BridgeFoot(v.x,v.z)||Wet(v)||Abs(Soil(v.x,v.z)-p.y)>.16f)return true;
            }
            foreach(var site in layout.points){
                if(Flat(XZ(site.x,site.z)-p).sqrMagnitude<5.9f*5.9f)return true;
                foreach(var set in new[]{site.spawns,site.entries})
                    for(int j=0;j<set.Length;j+=2)if(Flat(XZ(set[j],set[j+1])-p).sqrMagnitude<2.8f*2.8f)return true;
            }
            foreach(var bay in garages)if(Flat(XZ(bay[0],bay[1])-p).sqrMagnitude<5.4f*5.4f)return true;
            var bounds=new Bounds(p+Up(.69f),V(2.05f,1.38f,2.4f));
            if(Applied)foreach(var edit in profile.parts)if(edit.map==arena&&bounds.Intersects(edit.Box))return true;
            return Physics.CheckBox(bounds.center,bounds.extents,Quaternion.identity,Scenery,QueryTriggerInteraction.Ignore);
        }
    }
    sealed class SiteDoor67{
        internal Transform panel;
        internal BoxCollider solid;
        internal Shell house;
        internal Vector3 shut,open;
        internal bool closing,overhead;
        internal float height;
    }
    readonly List<SiteDoor67> siteDoors=new List<SiteDoor67>();
    static Vector3 SiteDoorScale(SiteDoor67 d,Vector3 next)=>d.overhead?
        V(1,Max(.04f,1-(next.y-d.shut.y)/d.height),1):Vector3.one;
    static bool SiteDoorOccupied(SiteDoor67 d,Vector3 next){
        var scale=SiteDoorScale(d,next);
        return Physics.CheckBox(next+d.panel.rotation*Vector3.Scale(scale,d.solid.center),
            Vector3.Scale(scale,d.solid.size)*.51f+Vector3.one*.06f,d.panel.rotation,AllMen|AllRigs,QueryTriggerInteraction.Ignore);
    }
    void SiteRoomDoors(Room room,Vector3 at,Shell shell){
        foreach(int s in new[]{-1,1})if(room.Opens(s))
            AddSiteDoor(at+XZ(0,s*(room.depth*.5f-.115f)),0,1.61f,2.16f,s,room.trim,shell);
    }
    void AddSiteDoor(Vector3 at,float yaw,float w,float h,int side,int tint,Shell owner=null,bool overhead=false){
        var d=new SiteDoor67{overhead=overhead,height=h,shut=at,open=at+(overhead?Up(.96f*h):Y(yaw)*XZ(side*(w+.225f),0)),house=owner};
        var b=new Batch();
        b.B(0,h*.5f,0,w,h,.105f,tint);
        b.B(0,h*.78f,.073f,w-.135f,.47f,.083f,0x594D41);
        b.B(0,h*.78f,.131f,w-.238f,.36f,.026f,0x77A0A7,.52f);
        for(int s=-1;s<=1;s+=2)for(int edge=-1;edge<=1;edge+=2)
            b.B(edge*(w*.5f-.19f),h*.497f,.091f*s,.124f,.237f,.089f,0xC28D51);
        var go=b.Place("可开关滑门",d.open);go.layer=Detail;
        d.panel=go.transform;d.panel.rotation=Y(yaw);d.panel.localScale=SiteDoorScale(d,d.open);
        d.solid=Solid(go,Up(h*.5f),V(w,h,.095f));
        scenery[d.solid]=new Prop{go=go,box=d.solid,pos=at,hp=18,id="ObjectiveDoor67"};
        siteDoors.Add(d);
    }
    SiteDoor67 NearbySiteDoor(Unit a){
        SiteDoor67 best=null;float range=2.6f*2.6f;
        if(!KitUser(a))return null;
        foreach(var d in siteDoors){
            if(!d.panel||!d.solid.enabled)continue;
            var at=(d.overhead?d.shut:Vector3.Lerp(d.shut,d.panel.position,.45f))+Up(1.1f);
            var delta=at-a.Eye;float distance=delta.sqrMagnitude;
            if(distance>=range||Vector3.Dot(delta.normalized,LookDirection)<.61f)continue;
            if(Physics.Raycast(a.Eye,delta.normalized, out var hit,delta.magnitude,Scenery,QueryTriggerInteraction.Ignore)&&hit.collider!=d.solid)continue;
            best=d;range=distance;
        }
        return best;
    }
    bool TouchSiteDoor(Unit a){
        var d=NearbySiteDoor(a);
        if(d==null)return false;
        if(!d.closing&&SiteDoorOccupied(d,d.shut)){Notify("门口有人或载具");return true;}
        d.closing=!d.closing;At("equip",d.shut,.38f);return true;
    }
    void SiteDoorFrame(float dt){
        foreach(var d in siteDoors){
            if(!d.panel)continue;
            if(d.house!=null&&d.house.ruin){
                scenery.Remove(d.solid);d.solid.enabled=false;d.panel.gameObject.SetActive(false);continue;
            }
            var target=d.closing?d.shut:d.open;
            var next=Vector3.MoveTowards(d.panel.position,target,dt*4.2f);
            if(next==d.panel.position)continue;
            if(d.closing&&SiteDoorOccupied(d,next)){d.closing=false;continue;}
            d.panel.position=next;d.panel.localScale=SiteDoorScale(d,next);
            if(scenery.TryGetValue(d.solid,out var prop))prop.pos=next;
            if(next==target){FlagNavigation(d.shut,3);Physics.SyncTransforms();}
        }
    }

    // Whole-map district themes surveyed from the original two scenes. These
    // anchors are new game placement hints, not exported scene objects.
    enum StreetUse67 { Beacon, Airfield, Bunks, Freight, Pump, Jetty, Court, Hotel, Plaza, Utility }
    readonly struct StreetDistrict67 {
        internal readonly string name;
        internal readonly float x,z,yaw;
        internal readonly StreetUse67 use;
        internal StreetDistrict67(string name,float x,float z,float yaw,StreetUse67 use){
            this.name=name;this.x=x;this.z=z;this.yaw=yaw;this.use=use;
        }
    }
    static readonly StreetDistrict67[] wakeStreet67={
        new StreetDistrict67("西北雷达外街",-73,225,4,StreetUse67.Beacon),
        new StreetDistrict67("北湾滩后",-72,142,-30,StreetUse67.Jetty),
        new StreetDistrict67("北侧跑道维护区",76,182,0,StreetUse67.Airfield),
        new StreetDistrict67("营区西边",115,188,0,StreetUse67.Bunks),
        new StreetDistrict67("营区外码头",143,139,18,StreetUse67.Jetty),
        new StreetDistrict67("机库维修外场",212,-81,0,StreetUse67.Airfield),
        new StreetDistrict67("东侧联络路",180,-105,8,StreetUse67.Beacon),
        new StreetDistrict67("南库区外院",157,-178,0,StreetUse67.Freight),
        new StreetDistrict67("南侧油区外沿",25,-208,0,StreetUse67.Pump),
        new StreetDistrict67("南岸输油路",-53,-167,18,StreetUse67.Pump),
        new StreetDistrict67("西侧仓区外街",-158,-77,-10,StreetUse67.Freight),
        new StreetDistrict67("西港作业区",-235,-19,18,StreetUse67.Jetty),
        new StreetDistrict67("沉船工料场",22,18,0,StreetUse67.Freight),
        new StreetDistrict67("内湾中央通道",8,-2,-19,StreetUse67.Jetty)
    };
    static readonly StreetDistrict67[] stripStreet67={
        new StreetDistrict67("西酒店外街",-93,-86,45,StreetUse67.Hotel),
        new StreetDistrict67("奥林匹斯南侧",-71,-113,-34,StreetUse67.Court),
        new StreetDistrict67("空中庭院南街",49,-189,45,StreetUse67.Hotel),
        new StreetDistrict67("南段市政服务街",32,-111,45,StreetUse67.Utility),
        new StreetDistrict67("南段广场外沿",80,-76,45,StreetUse67.Plaza),
        new StreetDistrict67("大道西侧街角",-69,8,45,StreetUse67.Hotel),
        new StreetDistrict67("克拉广场入口",-70,81,45,StreetUse67.Plaza),
        new StreetDistrict67("大道下层外口",18,76,-12,StreetUse67.Utility),
        new StreetDistrict67("大道中央街面",62,64,-12,StreetUse67.Court),
        new StreetDistrict67("礼堂外的东街",166,2,45,StreetUse67.Plaza),
        new StreetDistrict67("艺廊西街",89,136,45,StreetUse67.Plaza),
        new StreetDistrict67("艺廊东街",150,128,45,StreetUse67.Hotel),
        new StreetDistrict67("北酒店庭院",136,202,45,StreetUse67.Court),
        new StreetDistrict67("东侧装卸后街",186,147,45,StreetUse67.Freight)
    };
    void DetailReferenceDistricts(){
        var districts=arena==0?wakeStreet67:stripStreet67;
        var used=new List<Vector3>(districts.Length*2);
        int total=0,covered=0;
        foreach(var d in districts){
            int placed=0;
            // Read candidate floors after the native terrain, bridges, foliage,
            // objectives and any user's construction have been installed.
            for(int i=0;i<110&&placed<2;i++){
                var at=XZ(d.x,d.z)+Y(i*137.50776f)*XZ(Sqrt(i)*2.24f,0);
                at.y=Soil(at.x,at.z);
                if(!DistrictStreetPad(at,used))continue;
                BuildStreetKit(d,at,placed);used.Add(at);total++;placed++;
            }
            if(placed!=0)covered++;
            if(exam)Debug.Log($"S67_STREET_DISTRICT {d.name} placements={placed}");
        }
        Debug.Log($"S67_REFERENCE_WORLD {Location} covered={covered}/{districts.Length} grounded kits={total}");
    }
    bool DistrictStreetPad(Vector3 p,List<Vector3> used){
        if(!InTheatre(p,false)||Wet(p)||UpperLane(p)||RotundaReserve(p.x,p.z)||
            arena==0&&(p.z>214&&p.x< -90||p.x< -277&&Abs(p.z)<36))return false;
        foreach(var other in used)if(Flat(other-p).sqrMagnitude<10.8f*10.8f)return false;
        for(int i=-1;i<=1;i++)for(int j=-1;j<=1;j++){
            var at=p+XZ(i*2.51f,j*2.51f);
            if(RoadAt(at.x,at.z)||BridgeFoot(at.x,at.z)||Wet(at)||Abs(Soil(at.x,at.z)-p.y)>.17f||
                Foundation(at,.51f)||RotundaReserve(at.x,at.z))return false;
        }
        foreach(var s in layout.points){
            if(Flat(XZ(s.x,s.z)-p).sqrMagnitude<8.65f*8.65f)return false;
            foreach(var coords in new[]{s.spawns,s.entries})
                for(int k=0;k<coords.Length;k+=2)if(Flat(XZ(coords[k],coords[k+1])-p).sqrMagnitude<5.4f*5.4f)return false;
        }
        for(int t=0;t<2;t++)if(Flat(ShoreHQ(t)-p).sqrMagnitude<12.5f*12.5f)return false;
        var bounds=new Bounds(p+Up(1.051f),V(5.15f,2.10f,5.15f));
        if(Applied)foreach(var edit in profile.parts)if(edit.map==arena&&bounds.Intersects(edit.Box))return false;
        return !Physics.CheckBox(bounds.center,bounds.extents,Quaternion.identity,Scenery|AllRigs,QueryTriggerInteraction.Ignore);
    }
    void BuildStreetKit(StreetDistrict67 d,Vector3 at,int variant){
        int paint=arena==0?0x677B72:0x967D64,metal=arena==0?0x535F57:0x555F66;
        const int warm=0xFFCB72;
        var h=new Shell(at,4.7f,4.7f,1,3,0,d.name,blocks.Count){gameFrame=true,guarded=true,resistance=.40f};
        h.Floor(0);
        var rotation=Y(d.yaw+(variant==0?0:180));
        int group=1;
        void Box(float x,float y,float z,float w,float ht,float dp,int color,Matter material= Matter.Timber,bool solid=true){
            var p=rotation*V(x,y,z);
            bool swap=Abs((rotation*Vector3.right).z)>Abs((rotation*Vector3.right).x);
            // Runtime shells are axis-aligned, so shuffle widths by the
            // dominant heading rather than rotate the collider differently.
            // Exact rotated skins are not needed for these block props.
            h.B(p.x,p.y,p.z,swap?dp:w,ht,swap?w:dp,color,material,solid);
            var part=h.pieces[h.pieces.Count-1];part.role=Role.Fixture;part.assembly=group;
        }
        void Base(float x,float z,float w,float dep)=>Box(x,.035f,z,w,.41f,dep,0x786F63,Matter.Masonry);
        void Planter(float x,float z){
            Base(x,z,1.01f,.87f);
            Box(x,.334f,z,.97f,.211f,.84f,0x71705C,Matter.Masonry);
            Box(x,.605f,z,.82f,.421f,.72f,0x587650,Matter.Timber);
            Box(x,.856f,z,.67f,.189f,.69f,0x738754,Matter.Timber,false);
            group++;
        }
        void Cargo(float x,float z,bool low){
            Base(x,z,1.31f,.85f);
            Box(x,.522f,z,1.20f,.579f,.79f,paint);
            Box(x,.831f,z,1.31f,.103f,.83f,0x9C8D69);
            if(!low)Box(x-.14f,1.055f,z,.97f,.39f,.67f,0x85775F);
            for(int s=-1;s<=1;s+=2)Box(x+s*.444f,.553f,z+.405f,.132f,.57f,.044f,0xC6A66B,Matter.Steel,false);
            group++;
        }
        void Lamp(float x,float z,int tint){
            Base(x,z,.51f,.49f);
            Box(x,.955f,z,.143f,1.70f,.153f,metal,Matter.Steel);
            Box(x,1.795f,z,.34f,.21f,.36f,tint,Matter.Glass,false);
            group++;
        }
        switch(d.use){
            case StreetUse67.Beacon:
                Lamp(-.82f,.56f,warm); Base(.62f,0,1.42f,1.28f);
                Box(.62f,.724f,0,1.35f,1.003f,1.18f,0x3E5557,Matter.Steel);
                Box(.62f,.907f,.608f,1.03f,.306f,.081f,0xC9AD6E,Matter.Steel,false);
                break;
            case StreetUse67.Airfield:
                Cargo(-1.14f,.56f,true);Lamp(.78f,.66f,0x89DCE1);
                Box(.67f,.14f,-.82f,1.22f,.418f,.64f,0x868072,Matter.Steel);
                break;
            case StreetUse67.Bunks:
                Base(0,.51f,3.4f,1.43f);
                for(int k=-1;k<=1;k+=2)Box(k*1.48f,.975f,.63f,.163f,1.91f,.21f,metal,Matter.Steel);
                Box(0,1.898f,.52f,3.35f,.152f,1.41f,0x8E8665,Matter.Steel);
                group++;Box(0,.522f,.52f,2.71f,.24f,.72f,0x766D50);break;
            case StreetUse67.Freight:
                Cargo(-1.03f,0,false);Cargo(.65f,-.53f,true);break;
            case StreetUse67.Pump:
                Base(0,0,2.86f,1.68f);
                for(int i=-1;i<=1;i+=2){
                    Box(i*.79f,.673f,0,.95f,.886f,1.224f,0x77766E,Matter.Steel);
                    Box(i*.79f,1.087f,0,.74f,.072f,.464f,0xA99C83,Matter.Steel);
                    Box(i*.79f,.731f,.64f,.478f,.307f,.112f,0x4F6455,Matter.Steel);
                    group++;
                }
                Box(0,.635f,.62f,1.89f,.119f,.119f,0xAF8452,Matter.Steel);
                break;
            case StreetUse67.Jetty:
                Cargo(-.94f,.35f,true);
                Base(.86f,.56f,.69f,1.28f);
                Box(.86f,.551f,.56f,.67f,.695f,.69f,metal,Matter.Steel);
                Box(.86f,.91f,.56f,.89f,.142f,.79f,warm,Matter.Steel,false);
                break;
            case StreetUse67.Court:
                Planter(-1.27f,.55f);Planter(1.27f,.55f);Base(0,-1.3f,1.77f,.51f);
                Box(0,.481f,-1.3f,1.8f,.137f,.62f,0x857258);break;
            case StreetUse67.Hotel:
                Planter(-1.32f,.5f);Lamp(.88f,.57f,0xFBE7C7);
                Base(0,-.49f,1.49f,.89f);
                Box(0,.492f,-.49f,1.45f,.14f,.73f,0x935052);break;
            case StreetUse67.Plaza:
                Planter(-1.34f,-.4f);Base(.35f,.48f,1.44f,1.36f);
                Box(.35f,.71f,.48f,1.11f,.96f,.76f,0xA59279,Matter.Tile);
                Box(.35f,1.251f,.48f,.81f,.116f,.62f,warm,Matter.Steel,false);break;
            default:
                Base(0,.22f,2.21f,1.59f);
                Box(-.42f,.729f,.22f,1.02f,1.02f,1.26f,metal,Matter.Steel);
                Box(.62f,.638f,.22f,.65f,.84f,.86f,0x71877C,Matter.Steel);
                Box(-.42f,.803f,-.439f,.71f,.313f,.05f,0xC7AB67,Matter.Steel,false);
                break;
        }
        h.Bake();blocks.Add(h);Physics.SyncTransforms();
    }
}
