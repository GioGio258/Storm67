using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Scene-relative data is generated from the supplied flag table, separately for both modes.
#pragma warning disable 0649
    [System.Serializable] sealed class FlagInfo {
        public string name,id;
        public int source;
        public float x,z,alt;
        public float[] outline,entries,spawns;
    }
    [System.Serializable] sealed class LayoutInfo {public FlagInfo[] points,headquarters;}
    [System.Serializable] sealed class AreaInfo {public LayoutInfo conquest,breakthrough;}
    [System.Serializable] sealed class RoutesInfo {public AreaInfo[] regions;}
#pragma warning restore 0649
    LayoutInfo layout,alternateLayout;
    FlagInfo[] buildingSites67;
    FlagInfo[] BuildingSites67=>buildingSites67??layout.points;
    float[][] garages;
    bool openedBreach;
    int SiteCount=>layout.points.Length;
    int SectorTotal=>Assault?SiteCount/2:1;
    int FirstActive=>Assault?Min(SiteCount-2,stage*2):0;
    int VisibleCount=>Assault?2:SiteCount;
    // Preserve the same physical home and rally sectors, now under the reference letters.
    static bool WakeConquest=>arena==0&&!Assault;
    int HomeFlag(int team)=>WakeConquest?(team==0?1:4):team==0?0:arena==0?3:SiteCount-1;
    int Middle(int team)=>WakeConquest?2+team:arena==0?1+team:2;
    int WreckFlag=>WakeConquest?6:-1;
    static Vector3 Entry(int goal,int team){
        var e=region.layout.points[goal].entries;
        return AtGround(e[team*2],e[team*2+1]);
    }
    void ReadPlacements(){
        var area=JsonUtility.FromJson<RoutesInfo>(Resources.Load<TextAsset>("Tide/Routes").text).regions[arena];
        openedBreach=Assault;
        // Retain the other marker table for the editor, with exactly the
        // same corrected geometry as the live round. No terrain is re-read.
        if(arena==0)LocateCay67(area.breakthrough);
        else{
            LocateRotunda(area.breakthrough);
            var all=new List<FlagInfo>(area.conquest.points);
            all.AddRange(area.breakthrough.points);
            buildingSites67=all.ToArray();
        }
        layout=openedBreach?area.breakthrough:area.conquest;
        alternateLayout=openedBreach?area.conquest:area.breakthrough;
        ReadStudioZones();
        if(positions.Length!=(arena==0?WakeLayout67.OriginalConquestCount:area.conquest.points.Length)+2)
            throw new System.IO.InvalidDataException("Map and flag table differ. Run Map67 again.");
        var activeStations=new List<float[]>();
        foreach(var g in garages){
            int id=(int)g[3];
            if(id>=3){
                if((id>=5)!=openedBreach)continue;
                g[3]=(id-3)%2;
            }
            activeStations.Add(g);
        }
        garages=activeStations.ToArray();
        var keep=new List<float[]>();
        foreach(var row in objectives){
            int key=(int)row[3];
            bool breach=key>=32;
            if(breach==openedBreach){
                var o=(float[])row.Clone();
                o[3]=openedBreach?key-32:WakeConquest?WakeLayout67.OldToCanonical(key):key;
                keep.Add(o);
            }else if(WakeConquest&&breach){
                for(int i=0;i<SiteCount;i++)if(WakeLayout67.BreachGroupForNewConquestSite(i)==key-32){
                    var o=(float[])row.Clone();o[3]=i;keep.Add(o);break;
                }
            }
        }
        if(WakeConquest)keep.Sort((a,b)=>a[3]!=b[3]?a[3].CompareTo(b[3]):a[2].CompareTo(b[2]));
        objectives=keep.ToArray();
        if(objectives.Length!=4*SiteCount)throw new System.IO.InvalidDataException("Map and objective layout differ");
        sites=new Site[SiteCount];
        feet=new int[SiteCount][];wheels=new int[SiteCount][];
        int spawnCount=0;string markers="";
        foreach(var r in layout.points){spawnCount+=r.spawns.Length/2;markers+=r.id+" ";}
        Debug.Log($"S67_LAYOUT map={Location} mode={ModeName} flags={SiteCount} sectors={SectorTotal} sides={HQ(0)} {HQ(1)} candidates={spawnCount} labels={markers}");
    }
    // Keep every supply station on a shoulder: its footprint must be clear of road
    // cells while still adjacent to the carriageway, and HQ stations stay in range.
    bool StationFootprintClear(float x,float z,float yaw){
        float a=yaw*Deg2Rad,c=Cos(a),s=Sin(a);
        for(int iu=-4;iu<=4;iu++)for(int iv=-4;iv<=4;iv++){
            float u=iu*.395f,v=iv*.37f;
            float wx=x+u*c+v*s,wz=z-u*s+v*c;
            if(RoadAt(wx,wz))return false;
        }
        return true;
    }
    bool NearRoad(float x,float z,float reach){
        int r=CeilToInt(reach);float sq=reach*reach;
        for(int dx=-r;dx<=r;dx++)for(int dz=-r;dz<=r;dz++)
            if(dx*dx+dz*dz<=sq&&RoadAt(x+dx,z+dz))return true;
        return false;
    }
    void PlaceServicesRoadside(){
        if(garages==null)return;
        var used=new List<Vector3>();
        for(int idx=0;idx<garages.Length;idx++){
            var g=garages[idx];float x=g[0],z=g[1],yaw=g[2];int team=(int)g[3];
            bool home=team<2;Vector3 hq=home?ShoreHQ(team):default;
            float best=1e9f,bx=x,bz=z;bool found=false;
            const int MaxShift=48;
            for(int dx=-MaxShift;dx<=MaxShift;dx++)for(int dz=-MaxShift;dz<=MaxShift;dz++){
                float d2=dx*dx+dz*dz;
                if(d2>=best||d2>MaxShift*MaxShift)continue;
                float nx=x+dx,nz=z+dz;
                // If an entire HQ is now inside a surveyed building, keep the
                // depot on the closest open shoulder instead of in the hall.
                if(home&&Distance(XZ(nx,nz),hq)>ServiceRadius-.2f){
                    d2+=2500+Flat(XZ(nx,nz)-hq).sqrMagnitude;
                    if(d2>=best)continue;
                }
                if(!Land(AtGround(nx,nz))||OnDeck(nx,nz,out _)||InRestoredRoom(nx,nz,2.3f)||
                   SitePalaceAt(nx,nz,4.4f))continue;
                if(!StationFootprintClear(nx,nz,yaw)||!NearRoad(nx,nz,4.3f))continue;
                bool clash=false;foreach(var u in used)if(Distance(XZ(nx,nz),u)<5.2f){clash=true;break;}
                if(clash)continue;
                best=d2;bx=nx;bz=nz;found=true;
            }
            if(found){g[0]=bx;g[1]=bz;}
            if(exam)Debug.Log($"S67_STATION team={team} at={Mark(g)} shift={found} base={(home?Distance(Mark(g),hq):0):F1}");
            used.Add(XZ(g[0],g[1]));
        }
    }
    // Classify the flag's core once, before the pole is added. Small awnings and
    // individual posts should not turn a whole open-air capture area into an interior.
    const float FloorTolerance=3.0f;
    static void ClassifySite(Site a,bool drain){
        int covered=0;
        for(int x=-2;x<=2;x++)for(int z=-2;z<=2;z++){
            var p=a.pos+XZ(x*1.65f,z*1.65f);
            if(Physics.Raycast(p+Up(164),Vector3.down,out var hit,164-FloorTolerance,Scenery,QueryTriggerInteraction.Ignore)
                &&hit.normal.y>.53f&&hit.point.y-Soil(p.x,p.z)>FloorTolerance)covered++;
        }
        a.upperSamples=covered;
        // The dedicated culvert runs beyond the deck through two open ramps.
        a.layered=drain||covered>=13;
    }
    static bool OnCaptureLevel(Site a,Vector3 p)=>!a.layered||Abs(p.y-a.pos.y)<=a.tolerance;
    bool InFlag(Site a,Vector3 p)=>OnCaptureLevel(a,p)&&InFootprint(a,p);
    bool InFootprint(Site a,Vector3 p){
        if(Flat(a.pos-p).sqrMagnitude<2.25f)return true;
        var v=layout.points[a.id].outline;
        bool inside=false;
        for(int i=0,j=v.Length-2;i<v.Length;j=i,i+=2){
            float z=v[i+1],w=v[j+1];
            if((z>p.z)!=(w>p.z)&&p.x<(v[j]-v[i])*(p.z-z)/(w-z)+v[i])inside=!inside;
        }
        return inside;
    }
    void TraceArea(Batch b,Site flag,float[] v){
        for(int i=0,j=v.Length-2;i<v.Length;j=i,i+=2){
            var from=XZ(v[j],v[j+1]);var to=XZ(v[i],v[i+1]);var ray=to-from;
            if(ray.sqrMagnitude<.001f)continue;
            int n=Max(1,CeilToInt(ray.magnitude/1.82f));
            var rotate=Quaternion.LookRotation(ray);
            for(int t=0;t<n;t++){
                var a=from+ray*((t+.5f)/n);
                a.y=Max(arena==0?WaterY+.16f:-20,Height(a)+.149f);
                b.Box(a-flag.pos,V(.11f,.064f,Min(ray.magnitude/n*.74f,1.22f)),C(white,.16f),rotate);
            }
        }
    }
    // Candidates are ranked against real collision, current occupants and travel costs after damage.
    int registeredLandings;
    Vector3 RegisteredLanding(Vector3 center,int team){
        if(Offshore(center))return Landing(center,team,1.1f,5.8f);
        FlagInfo r=null;
        foreach(var a in sites)if(Distance(a.pos,center)<.35f&&a.owner==team){r=layout.points[a.id];break;}
        if(r==null&&Distance(center,InitialHQ(team))<.35f)r=layout.headquarters[team];
        if(r!=null&&r.spawns.Length>0){
            int count=r.spawns.Length/2;
            int start=Random.Range(0,count);
            for(int j=0;j<count;j++){
                int k=((j+start)%count)*2;
                var raw=AtGround(r.spawns[k],r.spawns[k+1]);
                if(!InTheatre(raw,false)||!Land(raw)||!SafeSpot(raw,out var p)||ClosestFoe(p,team,14)!=null)continue;
                int id=Cell(p);
                if(footCost[id]==0||feet[CurrentFocus(team)][id]>=INF)continue;
                registeredLandings++;return p;
            }
        }
        return Landing(center,team);
    }
    static bool InTheatre(Vector3 p,bool air){
        if(!air&&Offshore(p)&&p.y> -47&&p.y<247)return region.SeaCorridor(p);
        float x=air?(arena==0?1040:512):limitX,z=air?(arena==0?982:470):limitZ;
        return Abs(p.x)<=x&&Abs(p.z)<=z&&p.y> -47&&p.y<(air?208:247);
    }
    float away,edgeNotice;
    bool pilotBoundary,evacuationWarning;
    float boundaryLimit=TraversalRules67.NormalBoundary,boundaryLeft;
    void BoundaryStep(float dt){
        if(walking){WalkWorldEdge();return;}
        if(!player.Live){away=0;return;}
        bool air=Seat!=null&&Seat.Air;
        if(InPlay(side,Focus,Seat)){
            if(away>1.3f)edgeNotice=Time.time+1.4f;
            away=player.evacUntil=0;evacuationWarning=false;return;
        }
        pilotBoundary=air;
        bool previously=evacuationWarning;
        evacuationWarning=InEvacuation(player);
        if(!evacuationWarning)player.evacUntil=0;
        boundaryLimit=evacuationWarning?EvacuationSeconds:TraversalRules67.NormalBoundary;
        if(away==0)Sound("alarm",.56f);
        (away,boundaryLeft)=TraversalRules67.BoundaryTime(evacuationWarning,previously,away,player.evacUntil,Time.time,dt);
        if(boundaryLeft>0)return;
        away=edgeNotice=player.evacUntil=0;
        if(Seat!=null)DetachOutside(player);
        Recall();Notify("已离开交战区  /  请重新部署",3.1f);
    }
    void BoundaryHUD(){
        if(walking)return;
        if(away<=0){
            if(Time.time<edgeNotice)Bold("已返回交战区",px,py-141,22,teal,1);
            return;
        }
        const float span=422;
        float y=py-177;
        Box(px-span/2,y,span,99,ink,.945f);
        Box(px-span/2,y,span,4,coral);Box(px-span/2,y+95,span*Clamp01(boundaryLeft/boundaryLimit),4,gold);
        Bold(evacuationWarning?"防线推进 · 撤离黑区":pilotBoundary?"离开飞行区":"离开交战区",px-58,y+29,25,paper,1);
        var back=ReturnDirection();
        Tri(px-177,y+49,14,Heading(back)-yaw,gold);
        Text("返回区域，否则强制重新部署",px-132,y+67,16,muted);
        Bold(CeilToInt(boundaryLeft).ToString("00"),px+147,y+47,42,boundaryLeft<=3?coral:gold,1);
    }

}
