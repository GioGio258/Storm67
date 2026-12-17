using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Only pieces immediately adjoining a new cut can start a detachment.
    // Components continuing out of this tile are treated as supported. This also
    // protects distant roofs and neighbouring floors without scanning an entire city.
    static readonly int[] stride6={-4096,4096,-64,64,-1,1};
    readonly int[] floodStamp=new int[64*64*64],detached=new int[512];
    readonly List<int> freed=new List<int>(1024);
    int collapsePass,looseGroups;
    static bool AtEdge(int k){
        int x=k>>12,z=k&63,y=(k>>6)&63;
        return x==0||x==63||y==0||y==63||z==0||z==63;
    }
    int DetachUnsupported(Facade t,Vector3 impactPoint){
        int removed=0,pieces=0,work=0,stamp=++collapsePass;
        if(t.grid==null||freed.Count==0)return 0;
        var grid=t.grid;
        foreach(int loss in freed){
            if(AtEdge(loss))continue;
            foreach(int delta in stride6){
                int first=loss+delta;
                if(grid[first]==0||Abs(floodStamp[first])==stamp)continue;
                int count=1;
                floodStamp[first]=stamp;detached[0]=first;
                bool anchored=false;
                for(int visit=0;visit<count&&!anchored;visit++){
                    int k=detached[visit];
                    if(++work>4608)return removed;
                    int f=grid[k]>>12;
                    var point=t.origin+CubeCenter(k);
                    if(AtEdge(k)||f==10||f==11||point.y<Soil(point.x,point.z)+.49f||
                        BridgeFoot(point.x,point.z)){anchored=true;break;}
                    foreach(int off in stride6){
                        int q=k+off;
                        if(floodStamp[q]==-stamp||t.edges.ContainsKey(q)){anchored=true;break;}
                        if(grid[q]==0||floodStamp[q]==stamp)continue;
                        if(count==detached.Length){anchored=true;break;}
                        floodStamp[q]=stamp;detached[count++]=q;
                    }
                }
                if(anchored||t.alive-count<KeepCells(t)){
                    // Flag the frontier too. A subsequent seed touching this island
                    // must not mistake the edge of our search budget for a new cut.
                    for(int i=0;i<count;i++)floodStamp[detached[i]]=-stamp;
                    continue;
                }
                var bounds=new Bounds(CubeCenter(first),smallCell);
                for(int i=1;i<count;i++)bounds.Encapsulate(new Bounds(CubeCenter(detached[i]),smallCell));
                var center=t.origin+bounds.center;
                Color c=Swatch(grid[first]);
                bool body=count>=5&&falling.Count<MaxFalling-12&&Vector3.Distance(Focus,center)<132&&pieces<5;
                crackMesh.Reset();
                for(int j=0;j<count;j++){
                    int k=detached[j];
                    if(body)crackMesh.Box(CubeCenter(k)-bounds.center,smallCell,Swatch(grid[k]));
                    RemoveCell(t,k);
                }
                if(body){
                    var part=crackMesh.Place("脱落构件",center);part.layer=CollapseLayer;
                    Solid(part,default,Vector3.Min(bounds.size,V(3.21f,3.21f,3.21f))*.79f);
                    var rb=DynamicPiece(part,Clamp(count*.163f,.79f,23));
                    var away=(center-impactPoint).normalized;
                    float energy=Lerp(3.77f,.87f,rb.mass/23);
                    rb.velocity=away*energy-Up(.85f);
                    rb.angularVelocity=Vector3.Cross(Vector3.up,away)*energy*.73f+Random.insideUnitSphere*1.06f;
                    falling.Add(new DebrisBlock{body=rb,mesh=part.GetComponent<MeshFilter>().sharedMesh,
                        c=c,split=Time.time+.45f,expires=Time.time+2.92f});
                    pieces++;
                }else if(pieces<5&&Distance(center,Focus)<76){
                    Burst(center,c,Min(count+2,18),3.7f,.053f,.143f);pieces++;
                }
                removed+=count*125;looseGroups++;
                if(count>8)FlagNavigation(center,.51f*bounds.size.magnitude);
            }
        }
        return removed;
    }
}
