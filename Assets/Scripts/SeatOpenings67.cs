using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static Clay;

public partial class Frontline
{
    // The packed sectors already pass a whole-map load check. Switching
    // mode cuts doorways and atriums after unpacking. Revisit only those
    // cuts, terrain seams and neighbours, before navigation is generated.
    readonly List<LoadPath67.Strip> remodelCuts67=new List<LoadPath67.Strip>();
    readonly ulong[] changedColumns67=new ulong[4096];
    void NoteCuts67(Facade t,byte[] before,Vector3Int key){
        bool boundary=key.x==0||key.x==39||key.z==0||key.z==31;
        if(!boundary&&ReferenceEquals(before,t.runs))return;
        void Toggle(byte[] data,bool rimOnly){
            for(int i=0;i<data.Length;i+=6){
                int x=data[i];
                ulong bit=1UL<<data[i+1];
                for(int z=data[i+2],end=z+data[i+3];z<end;z++){
                    if(rimOnly&&x+64*key.x!=0&&x+64*key.x!=2559&&z+64*key.z!=0&&z+64*key.z!=2047)continue;
                    changedColumns67[(x<<6)|z]^=bit;
                }
            }
        }
        if(!ReferenceEquals(before,t.runs)){Toggle(before,false);Toggle(t.runs,false);}
        else Toggle(before,true);
        for(int i=0;i<4096;i++){
            ulong change=changedColumns67[i];
            if(change==0)continue;
            changedColumns67[i]=0;
            int k=LoadPath67.Key(key.x*64+(i>>6),key.y*64,key.z*64+(i&63));
            remodelCuts67.Add(new LoadPath67.Strip(k,change));
        }
    }
    // Edits are reversible while working in the studio. Once play starts,
    // check the resulting occupancy, including replacements that cross a
    // tile boundary. Do not modify the plan, which may be unfinished.
    void CheckPlanSupports67(){
        foreach(var entry in painted)if(entry.Value<0){
            int k=entry.Key;
            FootingChanged67(k%TerrainSize-Center,k/TerrainSize-Center,baseHeight[k]);
        }
        if(plan.Count==0)return;
        foreach(var pair in originalRuns){
            var tile=pair.Key;
            if(tile.keepDesign<0||tile.type!=0)continue;
            NoteCuts67(tile,pair.Value,PlanTile(tile.origin+Vector3.one*.001f));
        }
        if(remodelCuts67.Count==0)return;
        var graph=BearingSolver67();
        foreach(var band in remodelCuts67)graph.Check(band.key,band.mask);
        remodelCuts67.Clear();
    }
    IEnumerator SeatOpenings67(){
        if(remodelCuts67.Count==0)yield break;
        var pruned=new Dictionary<Facade,List<int>>();
        int count=0;
        void Release(List<LoadPath67.Strip> bands){
            foreach(var b in bands){
                int x=LoadPath67.X(b.key),z=LoadPath67.Z(b.key),y0=LoadPath67.Y(b.key);
                var t=BearingTile(x>>6,y0>>6,z>>6);
                if(t==null)continue;
                bool coarse=t.type==1;
                if(coarse&&((x|z)&1)!=0)continue;
                int u=coarse?(x>>1)&63:x&63,w=coarse?(z>>1)&63:z&63;
                for(ulong bits=b.mask;bits!=0;bits&=bits-1){
                    int v=LoadPath67.Low(bits);
                    if(coarse){
                        if((v&1)!=0)continue;
                        v=((y0+v-128)>>1)&63;
                    }
                    if(!pruned.TryGetValue(t,out var cells))pruned.Add(t,cells=new List<int>());
                    cells.Add((u<<12)|(v<<6)|w);
                    count++;
                }
            }
        }
        var solver=new LoadPath67(BearingBits,Footing67,Release,FixedContact67);
        foreach(var band in remodelCuts67)solver.Check(band.key,band.mask);
        remodelCuts67.Clear();remodelCuts67.TrimExcess();
        float end=Time.realtimeSinceStartup+.007f;
        while(solver.Busy){
            solver.Step(3072);
            if(Time.realtimeSinceStartup>=end){yield return null;end=Time.realtimeSinceStartup+.007f;}
        }
        foreach(var e in pruned){
            var tile=e.Key;
            OpenTile(tile);
            foreach(int k in e.Value)tile.grid[k]=0;
            ResetTile(tile,PackCells(tile.grid));
            Refresh(tile);
            if(Time.realtimeSinceStartup>=end){yield return null;end=Time.realtimeSinceStartup+.007f;}
        }
        if(exam)Debug.Log($"S67_REFIT_SUPPORT {SectorKey} pruned={count} sectors={pruned.Count}");
    }
}
