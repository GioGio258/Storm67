using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static Clay;
using static UnityEngine.Mathf;

public partial class Frontline {
    readonly List<PointRepairStream67.Feature> restoredOpenings67=new List<PointRepairStream67.Feature>();
    Stream RestoreObjectiveTiles67(Stream input){
        restoredOpenings67.Clear();
        if(vr||!input.CanSeek)return input;
        string key=arena==1?"StripRepair67":Assault?"WakeBreachRepair67":"WakeConquestRepair67";
        var asset=Resources.Load<TextAsset>("Tide/"+key);
        if(!asset)return input;
        try{return new PointRepairStream67(input,asset.bytes,Allow,restoredOpenings67);}
        finally{Resources.UnloadAsset(asset);}
        bool Allow(PointRepairStream67.Feature f){
            if(!Applied)return true;
            float margin=f.w+1.6f;
            var bounds=new Bounds(V(f.x,f.y+.5f*f.h,f.z),V(2*margin,f.h+.8f,2*margin));
            foreach(var e in profile.parts)if(e.map==arena&&e.Box.Intersects(bounds))return false;
            var sculpt=arena==0?profile.wake:profile.strip;
            for(int i=0;i<sculpt.Length;i+=2){
                int id=sculpt[i];if(Abs(id%TerrainSize-Center-f.x)<=margin&&Abs(id/TerrainSize-Center-f.z)<=margin)return false;
            }
            for(int x=FloorToInt((f.x-margin+320)/16);x<=FloorToInt((f.x+margin+320)/16);x++)
            for(int z=FloorToInt((f.z-margin+256)/16);z<=FloorToInt((f.z+margin+256)/16);z++){
                var lot=LotChange(profile.rules,DistrictId(x,z));
                if(lot!=null&&lot.strength!=100)return false;
            }
            return true;
        }
    }
    void FitRestoredDoors67(){
        foreach(var f in restoredOpenings67)if(f.kind==1)
            AddSiteDoor(V(f.x,f.y+.045f,f.z),f.yaw,f.w-.31f,f.h-.25f,1,arena==0?0x6D7864:0x9D8061,overhead:true);
        if(exam)Debug.Log($"S67_POINT_REPAIRS {arena}/{(Assault?1:0)} features={restoredOpenings67.Count}");
    }
}
