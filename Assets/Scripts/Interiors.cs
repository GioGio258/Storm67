using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Both modes use the exact axes that the map baker used for the interior.
    // They reserve doorways, rather than erasing whole plots at load time.
#pragma warning disable 0649
    [Serializable] sealed class Passage67 {
        public string title;
        public float x,z,angle,run,width,y;
        public Vector3 Along=>Y(-angle)*Vector3.right;
        public Vector3 Start=>V(x,y,z)-Along*run;
        public Vector3 End=>V(x,y,z)+Along*run;
        public bool CrossDoors=>width>=9.2f;
        public Vector3 Side=>Vector3.Cross(Along,Vector3.up);
        public Vector3 SideStart=>V(x,y,z)-Side*(width*.5f+.74f);
        public Vector3 SideEnd=>V(x,y,z)+Side*(width*.5f+.74f);
        public bool Overlaps(float px,float pz,float margin){
            float dx=px-x,dz=pz-z;
            if(dx*dx+dz*dz>Sqr(run+width*.5f+2+margin))return false;
            var axis=Along;
            float u=Abs(dx*axis.x+dz*axis.z),v=Abs(dx*axis.z-dz*axis.x);
            return u<run+margin+.8f&&v<width*.5f+margin||
                CrossDoors&&u<1.13f+margin&&v<width*.5f+margin+1.9f;
        }
        static float Sqr(float f)=>f*f;
    }
    [Serializable] sealed class InteriorPlan67 { public Passage67[] bays; }
#pragma warning restore 0649
    Passage67[] roomRoutes=Array.Empty<Passage67>();
    void ReadPassages67(){
        var data=Resources.Load<TextAsset>("Tide/"+SectorKey+"Passages");
        if(!data)throw new System.IO.InvalidDataException("Missing interior plan for "+SectorKey);
        roomRoutes=JsonUtility.FromJson<InteriorPlan67>(data.text).bays;
        Resources.UnloadAsset(data);
    }
    bool InRestoredRoom(float x,float z,float margin){
        if(arena==0&&x> -86-margin&&x< -49+margin&&z>184-margin&&z<218+margin)return true;
        if(StripVenues&&(RotundaReserve(x,z)||LobbyCut(x,1,z)))return true;
        foreach(var r in roomRoutes)if(r.Overlaps(x,z,margin))return true;
        return false;
    }
    // Stock data predates the inlet. Keep every fallback point on the
    // cay, then let the normal safe spawn and enemy proximity tests decide.
    static void LocateCay67(LayoutInfo plan){
        var f=plan.points[1];
        f.name="北湾小岛";
        f.outline=new float[]{-104,119,-99,126,-96,131,-91,133,-80,132,-74,130,-72,124,
            -76,118,-83,117,-95,120,-99,118};
        f.entries=new float[]{-93.75f,129,-77,129};
        f.spawns=new float[]{-93,128.8f,-90,126.4f,-88,129.4f,-79,127.1f,-78.1f,123,
            -90.6f,121.8f,-83.2f,125.7f,-94,129.6f,-74.9f,127.3f,-92.3f,130.7f};
    }
    static bool RoadFree(Vector3 at,float w,float d){
        for(int u=RoundToInt(at.x-w);u<=RoundToInt(at.x+w);u++)
            for(int v=RoundToInt(at.z-d);v<=RoundToInt(at.z+d);v++)
                if(RoadAt(u,v))return false;
        return true;
    }
    // Screens must stand beside a route. Never float a barricade across a
    // restored entrance, a stairway, a vehicle pad or the channel.
    Vector3? ScreenLocation67(Vector3 seed,int zone,int shape){
        bool along=shape<3;
        var flag=SiteAt(zone);
        if(StripVenues&&zone==3){
            // Screen alcoves off both cross aisles, shared by D and 2B.
            // Respect walls placed in the editor before falling back outside.
            foreach(int side in new[]{1,-1}){
                var p=shape==3?Palace(6.5f*side,.12f,0):Palace((shape==1?-1:1)*side*5.7f,.12f,shape==1?8.25f:-8.25f);
                if(!Physics.CheckBox(p+Up(1.23f),V(2.05f,1.054f,.6f),Y(along?-10:80),Scenery,QueryTriggerInteraction.Ignore))return p;
            }
        }
        for(int i=0;i<560;i++){
            var p=seed+Y(i*137.5078f)*XZ(Sqrt(i)*1.28f,0);
            p.y=Soil(p.x,p.z);
            bool beach=arena==0&&Assault&&zone==1;
            if(Wet(p)||BridgeFoot(p.x,p.z)||Distance(p,flag)<3.8f||InRestoredRoom(p.x,p.z,beach?.84f:2.1f))continue;
            if(SitePalaceAt(p.x,p.z,2.3f))continue;
            if(arena==0&&Assault&&zone==1&&(p.z>132.2f||p.z<118||p.y< -2.7f))continue;
            if(!RoadFree(p,along?2.01f:.57f,along?.57f:2.01f))continue;
            bool fits=true;
            for(int j=-2;j<=2;j++){
                var e=p+(along?XZ(j,0):XZ(0,j));
                if(Wet(e)||Abs(Soil(e.x,e.z)-p.y)>.32f){fits=false;break;}
            }
            if(!fits||shelters.Exists(other=>Distance(other.point,p)<4.1f))continue;
            if(StripVenues){
                // The middle of the barricade may fit, yet its ends can
                // protrude into the hotel around a diagonal wall. Check
                // both ends, then reserve room for a player behind it.
                Vector3 end=along?XZ(1.94f,0):XZ(0,1.94f);
                if(LobbyCut(p.x+end.x,1,p.z+end.z)||LobbyCut(p.x-end.x,1,p.z-end.z))continue;
                Vector3 space=along?XZ(0,1.28f):XZ(1.28f,0);
                if(!SafeSpot(p+space,out _,.36f,false)&&!SafeSpot(p-space,out _,.36f,false))continue;
            }
            foreach(var pad in garages)if(Distance(p,XZ(pad[0],pad[1]))<4.2f){fits=false;break;}
            var spec=layout.points[zone];
            foreach(var list in new[]{spec.spawns,spec.entries})
                for(int n=0;n<list.Length;n+=2)if(Distance(p,XZ(list[n],list[n+1]))<(beach?2.24f:2.52f))fits=false;
            if(!fits||Physics.CheckBox(p+Up(1.28f),along?V(2.08f,1.03f,.65f):V(.65f,1.03f,2.08f),
                    Quaternion.identity,Scenery,QueryTriggerInteraction.Ignore))continue;
            return p;
        }
        if(exam)Debug.Log($"S67_NO_SCREEN zone={zone} shape={shape} seed={seed} ");
        return null; // An entrance takes precedence over an extra screen.
    }
}
