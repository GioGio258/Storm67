using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    void PropAt(string id,float x,float z,float yaw=0,float scale=1,float baseLift=0){
        bool tree=id=="Coconut"||id=="FanPalm"||id=="Cypress"||id=="LiveOak";
        var pos=AtGround(x,z,baseLift);
        var go=Make(id,pos,yaw);go.layer=Detail;
        go.transform.localScale=Vector3.one*scale;
        
        Vector3 size=tree?V(.46f,id=="FanPalm"?10:id=="Coconut"?7.3f:4.7f,.44f):id=="Marker"?V(.29f,4.86f,.29f):id=="Reel"?V(1.121f,1.172f,1.119f):id=="Case"?V(1.34f,1.086f,1.322f):id=="Barrel"?V(.659f,1.063f,.659f):V(1.83f,.947f,1.129f);
        var a=new Prop{id=id,pos=pos,go=go,canopy=tree,hp=tree?5.8f:id=="Case"?2.7f:id=="Barrel"?1.5f:4.2f};
        a.box=Solid(go,Up(size.y*.5f)+Vector3.right*(id=="Coconut"?.47f:0),size);
        scenery.Add(a.box,a);
        if(id=="Marker")lanterns.Add(go.transform.TransformPoint(0,4.57f,1.11f));
    }
    void Buoy(Vector3 p,int col){
        var b=new Batch();
        b.B(0,0,0,.61f,.41f,.68f,dark);
        b.B(0,.224f,0,.493f,.173f,.513f,ivory);
        b.B(0,.426f,0,.296f,.487f,.298f,col);
        b.B(0,.756f,0,.18f,.412f,.186f,ivory);
        b.B(0,.947f,0,.293f,.196f,.297f,col);
        b.B(0,1.13f,0,.124f,.184f,.138f,0xFDF8C3,.136f);
        buoys.Add(b.Place("航标",p).transform);
    }

    sealed class GardenPatch {
        public int x,z;
        public List<Plant> plants=new List<Plant>();
        public bool pending;
        public Mesh mesh;
    }
    readonly Dictionary<Vector2Int,GardenPatch> gardens=new Dictionary<Vector2Int,GardenPatch>();
    readonly Batch greenBatch=new Batch();
    static readonly string[] plantKinds={"Coconut","FanPalm","Cypress","LiveOak","Banana","BoxHedge","BeachShrub","Petal"};
    void PaintGarden(GardenPatch g){
        greenBatch.Reset();
        foreach(var p in g.plants)DrawPlant(p);
        if(!g.mesh){
            g.mesh=greenBatch.Bake();
            RenderMesh(Node("植被",default),g.mesh);
        }else greenBatch.Bake(g.mesh);
    }
    void TerrainDecor(){
        foreach(var f in foliage){
            int k=(int)f[0];
            float x=f[1],z=f[2];
            if(k<4)PropAt(plantKinds[k],x,z,f[3],f[4],f[5]-.092f);
            else{
                var id=new Vector2Int(FloorToInt(x/17),FloorToInt(z/17));
                if(!gardens.TryGetValue(id,out var g))gardens[id]=g=new GardenPatch{x=id.x*17,z=id.y*17};
                g.plants.Add(SeedPlant(f));
            }
        }
        foreach(var g in gardens.Values)PaintGarden(g);
        if(arena==0){
            WreckRamp(36,16,1);WreckRamp(18,-4,-1);
            for(int j=0;j<9;j++){
                float x=-156+39*j,z=-126+Sin(j*.491f)*6;
                if(Soil(x,z)<WaterY-.67f)Buoy(V(x,WaterY,z),j%2==0?oxide:0x33807E);
            }
            for(int j=0;j<7;j++){
                float x=-125+46*j,z=101+Sin(j*.612f)*13;
                if(Soil(x,z)<WaterY-.51f)Buoy(V(x,WaterY,z),0xCF5730);
            }
        }
        // Lamps and staging props are placed in accessible shoulders, outside the travel lanes.
        for(int x=-210;x<=210;x+=arena==0?29:19){
            int start=arena==0?-72:-100;
            for(int z=start;z<76;z++){
                if(!RoadAt(x,z))continue;
                int a=z;while(z<80&&RoadAt(x,z))z++;
                foreach(int u in new[]{a-1,z+1}){
                    var p=AtGround(x,u);
                    if(!Land(p)||OnDeck(x,u,out _)||!FreeForProp(p,.644f))continue;
                    PropAt("Marker",x,u,u<z?0:180,arena==0?.87f:1.26f);
                }
            }
        }
        for(int k=0;k<SiteCount;k++){
            var mid=SiteAt(k);
            for(int j=0;j<12;j++){
                var a=Y(j*30+13)*Vector3.forward;
                var p=mid+a*(j%3==0?7.4f:10.2f);p.y=Height(p);
                if(Land(p)&&!RoadAt(p.x,p.z)&&FreeForProp(p,.89f))
                    PropAt(j%4==0?"Reel":j%3==0?"Barrel":"Case",p.x,p.z,j*47+11);
            }
        }
    }
    bool FreeForProp(Vector3 p,float w){
        if(Foundation(p,w)||UpperLane(p))return false;
        // Don't put lamp posts or scenery in the grid cells connecting registered spawn markers.
        foreach(var rec in layout.points){
            if(Abs(rec.x-p.x)>65||Abs(rec.z-p.z)>65)continue;
            for(int j=0;j<rec.spawns.Length;j+=2){
                if(Abs(p.x-rec.spawns[j])<w+1.52f&&Abs(p.z-rec.spawns[j+1])<w+1.52f)return false;
            }
        }
        if(Physics.CheckBox(p+Up(.99f),V(w,.859f,w),Quaternion.identity,Walls))return false;
        foreach(var slot in berths)if(Abs(slot[0]-p.x)<4&&Abs(slot[1]-p.z)<3)return false;
        return true;
    }
    void EnvironmentMotion(float dt){
        foreach(var f in sweeps)if(f)f.Rotate(Vector3.up,23*dt,Space.World);
        for(int i=0;i<buoys.Count;i++){var b=buoys[i];var p=b.position;p.y=WaterY+.088f*Sin(Time.time*1.94f+i*.939f);b.position=p;b.rotation=Quaternion.Euler(5*Sin(Time.time*1.51f+i),0,3*Cos(Time.time*2.15f+i));}
        AnimateSites(dt);
        if(!playing&&page!=Page.Survey)PoseDisplay(dt);
        if(playing&&!walking)Forecast();
    }
    void ApplyClimate(){
        clockHour=climate==0?(arena==0?14.24f:17.65f):climate==1?17.39f:climate==2?13.5f:20.8f;
        WeatherChange(climate==2?3:0,true);SetTime();
    }


}
