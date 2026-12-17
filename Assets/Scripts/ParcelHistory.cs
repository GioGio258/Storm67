using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Keep local strength overrides attached to their original building after a move.
#pragma warning disable 0649
    [System.Serializable] sealed class ParcelMove {
        public float x,z,u,v;
        public int kind;
    }
    [System.Serializable] sealed class ParcelBook {public ParcelMove[] moves;}
#pragma warning restore 0649
    ParcelMove[] streetPlan;
    void ReadStreetPlan(){
        var list=Resources.Load<TextAsset>("Tide/"+SectorKey+"Sites");
        streetPlan=JsonUtility.FromJson<ParcelBook>(list.text).moves;
    }
    Vector3 ParcelHome(Shell h){
        if(!h.span&&!h.rubble&&streetPlan!=null)
            foreach(var p in streetPlan)
                if(p.kind==h.style&&Abs(p.u-h.origin.x)<.015f&&Abs(p.v-h.origin.z)<.015f)
                    return XZ(p.x,p.z);
        return h.origin;
    }
    void RepositionCargo(ref float x,ref float z){
        foreach(var p in streetPlan)if(p.kind==1&&Abs(p.x-x)<.01f&&Abs(p.z-z)<.01f){
            x=p.u;z=p.v;return;
        }
    }
}
