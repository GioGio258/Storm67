using System;
#if STORM67_DATA_CHECKS
using System.Text.Json;
#pragma warning disable CS0649 // Populated by the offline JSON reader.
#else
using UnityEngine;
#endif

internal static class InfantryTuning67 {
    [Serializable] internal sealed class Band { public float start,near,far; }
    [Serializable] internal sealed class ConeSpec {
        public float adsStillMin,adsStillMax,adsMoveMin,adsMoveMax,hipStillMin,hipStillMax,hipMoveMin,hipMoveMax;
        public float crouchStillMin,crouchStillMax,crouchMoveMin,crouchMoveMax,proneStillMin,proneStillMax,proneMoveMin,proneMoveMax;
        public float jumpAdsMin,jumpAdsMax,jumpHipMin,jumpHipMax,incAds,incHip,pelletCone;
        public float recoverCoefAds,recoverPowAds,recoverConstAds,stopAds,recoverCoefHip,recoverPowHip,recoverConstHip,stopHip;
    }
    [Serializable] internal sealed class Profile {
        public string key;
        public int clip,chamber,pellets;
        public float interval,tactical,empty,optic,adsTime,sprintDelay,adsMove,speed,gravity;
        public float kick,hipKick,angle,variation,recovery,head,limb,near,collateral;
        public bool tap,pump;
        public ConeSpec spread;
        public Band[] bands;
        internal float hip=>spread.hipStillMin;
        internal float walk=>spread.hipMoveMin;
        internal float sight=>spread.adsStillMin;
        internal float bloom=>spread.incAds;
        internal float hipBloom=>spread.incHip;
        internal float cap=>spread.hipStillMax;
        internal float decay=>spread.stopHip;
    }
    [Serializable] sealed class Table { public Profile[] profiles; }
    static Profile[] slots;
    internal static void Load(){
#if STORM67_DATA_CHECKS
        var data=JsonSerializer.Deserialize<Table>(System.IO.File.ReadAllText("Assets/Resources/Tide/Firearms67.json"),
            new JsonSerializerOptions{IncludeFields=true});
#else
        var data=JsonUtility.FromJson<Table>(Resources.Load<TextAsset>("Tide/Firearms67").text);
#endif
        if(data.profiles.Length!=12)throw new InvalidOperationException("Firearm table mismatch");
        slots=data.profiles;
    }
    internal static bool Get(int slot,out Profile p){
        p=(uint)slot<(uint)slots.Length?slots[slot]:null;
        return p!=null;
    }
    internal static float Damage(int slot,float distance){
        if(!Get(slot,out var p))return 0;
        for(int i=p.bands.Length-1;i>=0;i--){
            var band=p.bands[i];
            if(distance<band.start)continue;
            if(i+1==p.bands.Length)return band.near;
            float t=(distance-band.start)/(p.bands[i+1].start-band.start);
#if STORM67_DATA_CHECKS
            return band.near+(band.far-band.near)*Math.Clamp(t,0f,1f);
#else
            return Mathf.Lerp(band.near,band.far,t);
#endif
        }
        return p.near;
    }
#if STORM67_DATA_CHECKS
    internal static float Cone(float degrees)=>MathF.Tan(degrees*(MathF.PI/180));
#else
    internal static float Cone(float degrees)=>Mathf.Tan(degrees*Mathf.Deg2Rad);
#endif
}
