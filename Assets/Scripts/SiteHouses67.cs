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
        internal bool closing;
    }
    readonly List<SiteDoor67> siteDoors=new List<SiteDoor67>();
    static bool SiteDoorOccupied(SiteDoor67 d,Vector3 next)=>
        Physics.CheckBox(next+d.panel.rotation*d.solid.center,d.solid.size*.51f+Vector3.one*.06f,
            d.panel.rotation,AllMen|AllRigs,QueryTriggerInteraction.Ignore);
    void SiteRoomDoors(Room room,Vector3 at,Shell shell){
        foreach(int s in new[]{-1,1})if(room.Opens(s))
            AddSiteDoor(at+XZ(0,s*(room.depth*.5f-.115f)),0,1.61f,2.16f,s,room.trim,shell);
    }
    void AddSiteDoor(Vector3 at,float yaw,float w,float h,int side,int tint,Shell owner=null){
        var d=new SiteDoor67{shut=at,open=at+Y(yaw)*XZ(side*(w+.225f),0),house=owner};
        var b=new Batch();
        b.B(0,h*.5f,0,w,h,.105f,tint);
        b.B(0,h*.78f,.073f,w-.135f,.47f,.083f,0x594D41);
        b.B(0,h*.78f,.131f,w-.238f,.36f,.026f,0x77A0A7,.52f);
        for(int s=-1;s<=1;s+=2)for(int edge=-1;edge<=1;edge+=2)
            b.B(edge*(w*.5f-.19f),h*.497f,.091f*s,.124f,.237f,.089f,0xC28D51);
        var go=b.Place("可开关滑门",d.open);go.layer=Detail;
        d.panel=go.transform;d.panel.rotation=Y(yaw);
        d.solid=Solid(go,Up(h*.5f),V(w,h,.095f));
        scenery[d.solid]=new Prop{go=go,box=d.solid,pos=at,hp=18,id="ObjectiveDoor67"};
        siteDoors.Add(d);
    }
    SiteDoor67 NearbySiteDoor(Unit a){
        SiteDoor67 best=null;float range=2.6f*2.6f;
        if(!KitUser(a))return null;
        foreach(var d in siteDoors){
            if(!d.panel||!d.solid.enabled)continue;
            var at=Vector3.Lerp(d.shut,d.panel.position,.45f)+Up(1.1f);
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
            d.panel.position=next;
            if(scenery.TryGetValue(d.solid,out var prop))prop.pos=next;
            if(next==target){FlagNavigation(d.shut,3);Physics.SyncTransforms();}
        }
    }
}
