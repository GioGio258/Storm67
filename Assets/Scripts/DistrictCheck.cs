using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    IEnumerator DistrictCheck(){
        QuietTest();
        int tested=0,before=contactUpdates,opened=0;
        Facade revisit=null;int revisitCell=0;
        foreach(var t in field.Values){
            if(t.runs==null||t.runs.Length<60)continue;
            int soft=-1,firm=-1;
            var raw=t.runs;
            for(int i=0;i<raw.Length;i+=6){
                int kind=raw[i+5]>>4;
                int id=(raw[i]<<12)+(raw[i+1]<<6)+raw[i+2];
                Vector3 c=t.origin+CubeCenter(id);
                if(!ProtectedLot(c.x,c.z)||!CanCutCell(kind,c)||NativeRole(c,kind,false)!=BuildingGeometry67.Role.Stock)continue;
                if(kind==2||kind==3||kind==4||kind==12||kind==15)soft=id;
                else if(kind==5||kind==6||kind==7||kind==8)firm=id;
                if(soft>=0&&firm>=0)break;
            }
            if(soft<0||firm<0)continue;
            OpenTile(t);
            ushort original=t.grid[firm];
            var hit=new HitStats();
            var point=t.origin+CubeCenter(soft);
            Scar(point,.12f,2.1f,ref hit);
            CommitSectors(true);
            Physics.SyncTransforms();
            Check(hit.cells>0&&t.edges.TryGetValue(soft,out var cut)&&cut.count>0&&cut.count<125,
                "partial 5 cm cut in imported surface "+tested);
            Check(t.seams&&t.seams.GetComponent<MeshCollider>().sharedMesh.vertexCount>0,
                "5 cm fragments retain contact "+tested);
            Scar(t.origin+CubeCenter(firm),.7f,8,ref hit);
            CommitSectors(true);
            Physics.SyncTransforms();
            Check(original!=0&&hit.cells>0&&t.alive>0&&t.alive>=KeepCells(t)&&t.collider&&t.collider.sharedMesh.vertexCount>0,
                "all-lot structure damaged with core kept "+tested);
            tested++;
            yield return null;
            if(tested==5)break;
        }
        Check(tested==5&&dirtyTiles.Count==0&&contactUpdates>=before+tested,"rebuild queue drained on five different sectors");
        foreach(var t in field.Values){
            if(t.runs.Length<60)continue;
            var raw=t.runs;
            for(int i=0;i<raw.Length;i+=6){
                int kind=raw[i+5]>>4;
                if(kind<5||kind>8)continue;
                int id=(raw[i]<<12)+(raw[i+1]<<6)+raw[i+2];
                var loc=t.origin+CubeCenter(id);
                if(!CanCutCell(kind,loc))continue;
                var hit=new HitStats();
                Scar(loc,.71f,7,ref hit);CommitSectors(true);
                Check(hit.cells>0&&t.grid[id]==0&&t.removed[id],"outer wall can open "+opened);
                if(revisit==null){revisit=t;revisitCell=id;}
                opened++;break;
            }
            if(opened==5)break;
        }
        Check(opened==5,"expanded destructible district");
        foreach(var t in field.Values)if(t.grid==null){OpenTile(t);if(revisit!=null&&revisit.grid==null)break;}
        if(revisit!=null){
            bool cold=revisit.grid==null;
            OpenTile(revisit);
            Check(cold&&revisit.grid[revisitCell]==0&&openGrid.Count<=24,"reopened sector keeps its damage");
        }
        // Isolate an actual imported wall fragment with six cuts, in
        // both kinds of legacy parcel. Explicit Wake frames are not test targets.
        int trials=0;
        foreach(bool guarded in new[]{true,false}){
            bool worked=false;
            foreach(var t in field.Values){
                if(t.runs.Length<120)continue;
                for(int i=0;i<t.runs.Length;i+=6){
                    int kind=t.runs[i+5]>>4;
                    if(kind<5||kind>8)continue;
                    int cell=(t.runs[i]<<12)+(t.runs[i+1]<<6)+t.runs[i+2];
                    var p=t.origin+CubeCenter(cell);
                    int x=cell>>12,y=(cell>>6)&63,z=cell&63;
                    if(x==0||x==63||y==0||y==63||z==0||z==63||!CanCutCell(kind,p)||
                        NativeRole(p,kind,false)!=BuildingGeometry67.Role.Stock||
                        ProtectedLot(p.x,p.z)!=guarded||p.y<Soil(p.x,p.z)+1)continue;
                    OpenTile(t);
                    if(t.grid[cell]==0)continue;
                    var stride6=new[]{-4096,4096,-64,64,-1,1};
                    supportSeeds.Clear();supportSeeds.Add(SupportAddress(t,cell));
                    var backup=new List<ushort>();
                    foreach(int off in stride6){
                        backup.Add(t.grid[cell+off]);t.grid[cell+off]=0;
                    }
                    int loss=DetachUnsupported(p);
                    for(int j=0;j<stride6.Length;j++)t.grid[cell+stride6[j]]=backup[j];
                    if(t.grid[cell]!=0)continue;
                    Check(loss>=125&&t.grid[cell]==0,"detached structure by zone "+guarded);
                    trials++;worked=true;break;
                }
                if(worked)break;
            }
        }
        Check(trials==2,"both classes of structural support checked");
        Debug.Log($"S67_DISTRICT {SectorKey} sectors={tested} updates={contactUpdates-before} cells={lostCells} detached={looseGroups}");
    }
}
