using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    sealed class Shelter {
        public int site;
        public float height,width;
        public Vector3 point,axis,along;
        public BoxCollider body;
        public bool tall;
        public float integrity=1;
        public bool Standing=>body&&body.enabled;
    }
    readonly List<Shelter> shelters=new List<Shelter>();
    Shell[] watchposts;
    float[][] objectives;
    void Fortify(){
        foreach(var f in objectives){
            int kind=(int)f[2],zone=(int)f[3];
            if(kind==0){
                if(RemoveWakePost(zone)){
                    // Preserve the map-tour subject position but spawn neither mesh nor collider.
                    var where=HotelBreach?SiteAt(zone):Mark(f);
                    watchposts[zone]=new Shell(where,0,0,0,4,0,Letter(zone)+" 开阔据点",blocks.Count);
                    watchposts[zone].Bake();
                }else watchposts[zone]=Post(Mark(f),zone);
            }
            else Sanctuary(Mark(f),zone,kind);
        }
    }
    bool RemoveWakePost(int zone)=>WakeConquest&&layout.points[zone].source==4||
        HotelBreach&&(layout.points[zone].id=="1A"||layout.points[zone].id=="2B");
    void BreakShelters(Vector3 point,float radius,float force,ref HitStats hit){
        foreach(var s in shelters){
            if(!s.Standing||radius<1.12f)continue;
            float d=Distance(s.body.ClosestPoint(point),point);
            if(d>=radius)continue;
            s.integrity-=force*.21f*(1-d/radius);
            if(s.integrity>0)continue;
            // One ownership unit for render, collider, shielding, navigation and map symbol.
            s.body.enabled=false;s.body.gameObject.SetActive(false);
            FlagNavigation(s.point,s.width);chartDirty=true;hit.props++;
            Burst(s.point+Up(s.height*.52f),C(0x9FA99F),22,4.3f,.035f,.16f);
        }
    }
    float Shielding(Vector3 epicenter,Vector3 target){
        var delta=target-epicenter;float length=delta.magnitude;
        if(length<.01f)return 1;
        if(AcrossDeck(epicenter,target))return 0;
        var ray=new Ray(epicenter,delta/length);
        foreach(var s in shelters){
            if(!s.Standing||(s.point-target).sqrMagnitude>(length+3)*(length+3))continue;
            if(s.body.Raycast(ray,out _,length)||s.body.bounds.Contains(epicenter)&&
               Vector3.Dot(s.axis,epicenter-s.point)*Vector3.Dot(s.axis,target-s.point)<=0)return .071f;
        }
        return 1;
    }
    bool Foundation(Vector3 point,float margin){
        if(WakeRoomFoundation(point,margin))return true;
        foreach(var g in garages)if(Abs(point.x-g[0])<2.8f+margin&&Abs(point.z-g[1])<2.8f+margin)return true;
        foreach(var f in objectives){
            if(Abs(point.x-f[0])<f[4]+margin&&Abs(point.z-f[1])<f[5]+margin)return true;
        }
        foreach(var house in houses)if(Abs(point.x-house[0])<7+margin&&Abs(point.z-house[1])<7+margin)return true;
        return false;
    }
    void Sanctuary(Vector3 at,int zone,int shape){
        // One continuous collider. The cover and its collider break together.
        bool tall=shape%2==1;
        float h=tall?2.117f:1.291f,w=tall?3.64f:3.88f,thick=.918f;
        int pale=arena==0?0xBFB9A0:0xBEAEA2;
        int baseCol=arena==0?0x878675:0x837C75;
        int accent=arena==0?0x305C5D:0x514961;
        var q=Y(shape<3?0:90);
        var b=new Batch();
        b.B(0,-.021f,0,w+.089f,.47f,thick+.11f,0x4F5554);
        b.B(0,h*.48f,0,w,h*.97f,thick,baseCol);
        for(int j=0;j<3;j++){
            float x=w*(j-1)/3;
            b.B(x,h*.495f,0,w/3-.027f,h-.085f,thick+.059f,j==1?pale:arena==0?0xA6A389:0xB2A094);
            b.B(x,h-.046f,0,w/3-.029f,.113f,thick+.142f,0x676E6F);
            for(int s=-1;s<=1;s+=2){
                float z=s*(thick*.5f+.04f);
                b.B(x,h*.692f,z,w/3-.037f,.367f,.048f,accent);
                for(int n=-1;n<=1;n+=2){
                    b.B(x+n*.103f,h*.692f,z+s*.038f,.098f,.293f,.056f,0xE2E9D1);
                    b.B(x+n*.482f,h*.337f,z,.081f,.087f,.04f,metal);
                    b.B(x+n*.464f,h*.69f,z+s*.034f,.046f,.06f,.04f,0xCF993F);
                }
                b.B(x,.282f,z,w/3-.035f,.09f,.056f,0x666961);
            }
        }
        for(int s=-1;s<=1;s+=2){
            b.B(s*(w*.5f-.092f),h*.52f,0,.142f,h,.996f,metal);
            b.B(s*(w*.5f-.095f),h*.756f,0,.177f,.212f,1.012f,0xD3A148);
        }
        var go=b.Place( "可破坏掩体 · "+Letter(zone),at);go.transform.rotation=q;
        var col=Solid(go,Up((h-.213f)*.5f),V(w,h+.213f,thick+.064f));
        shelters.Add(new Shelter{site=zone,point=at,axis=q*Vector3.forward,along=q*Vector3.right,
            height=h,width=w,tall=tall,body=col});
    }
    Shell Post(Vector3 at,int zone){
        bool upper=zone!=2&&(zone%2==0||arena==0&&zone==1);
        bool city=arena==1;
        var h=new Shell(at,5.32f,4.59f,upper?2:1,4,0,Letter(zone)+(city?"  街角驿站":"  观察哨"),blocks.Count){
            guarded=true,gameFrame=true,resistance=.46f};
        int trim=city?new[]{0x994B4C,0x3D7481,0xA16A37,0x713C5C,0x388283}[zone%5]:
            new[]{0x52726C,0x7E7357,0x587C88,0x916048,0x5C6756}[zone%5];
        int wall=city?0xD7C8B2:0xB0AE97;
        int accent=city?(zone%2==0?0xFFAB53:0x72E5D2):0xE5A33F;
        h.B(0,-.12f,0,5.33f,.442f,4.622f,0x707373,Matter.Masonry,true);
        for(int storey=0;storey<h.floors;storey++){
            h.Floor(storey);
            float y=storey*3.376f;
            for(int s=-1;s<=1;s+=2){
                for(int t=-1;t<=1;t+=2){
                    h.B(2.42f*s,y+1.609f,2.073f*t,.303f,3.225f,.316f,metal,Matter.Frame,true);
                    h.B(2.42f*s,y+.598f,2.073f*t,.323f,1.187f,.338f,trim,Matter.Timber);
                    h.B(1.748f*s,y+1.521f,t*2.091f,1.377f,3.052f,.192f,wall,Matter.Masonry,true);
                    h.B(1.724f*s,y+.48f,t*2.204f,1.367f,.866f,.065f,trim,Matter.Tile);
                    for(int j=0;j<3;j++)h.B(s*(1.236f+j*.421f),y+1.839f,t*2.214f,.037f,1.761f,.053f,0x998F7E,Matter.Timber);
                }
                h.B(0,y+2.821f,s*2.08f,5.128f,.479f,.318f,trim,Matter.Timber,true);
                h.B(0,y+2.618f,s*2.232f,2.102f,.079f,.157f,accent,Matter.Glass,false,city?.152f:1);
                h.B(s*2.414f,y+.525f,0,.261f,1.036f,4.099f,wall,Matter.Masonry,true);
                h.B(s*2.411f,y+2.821f,0,.259f,.484f,4.109f,trim,Matter.Timber,true);
                h.B(s*2.417f,y+1.057f,0,.344f,.193f,4.162f,trim,Matter.Frame,true);
                for(int j=-1;j<=1;j++){
                    h.B(s*2.419f,y+1.846f,j*1.287f,.154f,1.514f,.087f,metal,Matter.Frame,true);
                }
                for(int j=0;j<4;j++)h.B(s*2.416f,y+1.847f,(j-1.5f)*.959f,.052f,1.41f,.916f,0x44717E,Matter.Glass,true,.484f);
                if(storey==0&&s==-1){
                    // Half-open sliding leaf. The centre of the passage stays clear.
                    for(int slat=0;slat<6;slat++)
                        h.B(.484f+slat*.103f,1.323f,-2.116f,.102f,2.447f,.128f,
                            slat%2==0?0x94684C:0x80543E,Matter.Timber,true);
                    for(int q=-1;q<=1;q+=2){
                        h.B(.742f,1.312f+q*.872f,-2.193f,.6f,.115f,.047f,trim,Matter.Timber);
                        h.B(.523f,1.088f,-2.116f+q*.09f,.074f,.24f,.069f,metal,Matter.Timber);
                    }
                }
                if(storey>0){
                    h.B(0,y+.567f,s*2.074f,2.197f,1.087f,.213f,wall,Matter.Masonry,true);
                    h.B(0,y+1.83f,s*2.074f,2.168f,1.48f,.059f,0x346378,Matter.Glass,true,.494f);
                    h.B(0,y+1.827f,s*2.113f,.152f,1.457f,.176f,metal,Matter.Frame,true);
                }
            }
            if(upper&&storey==0){
                // Straight flight along the right wall. The top landing wraps
                // left so movement does not have to jump into the next room.
                h.B(-.676f,y+3.238f,0,4.06f,.276f,4.783f,metal,Matter.Frame,true);
                h.B(2.565f,y+3.238f,0,.506f,.276f,4.783f,metal,Matter.Frame,true);
                h.B(1.833f,y+3.238f,-2.025f,.99f,.276f,.73f,metal,Matter.Frame,true);
                h.B(1.833f,y+3.238f,1.916f,.99f,.276f,.952f,metal,Matter.Frame,true);
                for(int j=0;j<17;j++){
                    float riser=(j+1)*3.376f/17,z=-1.69f+(j+.5f)*3.22f/17;
                    h.B(1.789f,riser*.5f,z,1.066f,riser,3.22f/17+.008f,
                        j%2==0?0x838B81:0x76817C,Matter.Frame,true);
                    h.B(1.29f,riser+.012f,z,.068f,.028f,3.22f/17,trim,Matter.Frame);
                }
            }else{
                h.B(0,y+3.173f,0,5.49f,.284f,4.694f,metal,Matter.Frame,true);
                h.B(0,y+3.334f,0,5.591f,.125f,4.783f,city?0xAFA8A1:0x767669,Matter.Tile,true);
            }
            for(int s=-1;s<=1;s+=2){
                h.B(0,y+3.083f,s*2.379f,5.615f,.366f,.158f,trim,Matter.Plaster);
                h.B(0,y+3.093f,s*2.473f,5.336f,.056f,.044f,accent,Matter.Glass,false,city?.142f:1);
                h.B(s*2.754f,y+3.017f,0,.105f,.125f,4.752f,accent,Matter.Plaster);
                if(storey==0){
                    h.B(-1.733f*s,2.136f,s*2.249f,1.218f,.865f,.104f,dark,Matter.Timber);
                    Number(h,zone+1,-1.733f*s,2.126f,s*2.313f,.139f,ivory,s);
                }
            }
        }
        float top=h.floors*3.376f;
        if(Drain(zone)){
            h.B(0,top+.036f,0,1.28f,.06f,1.08f,metal,Matter.Steel);
        }else if(city){
            h.B(.051f,top+.386f,0,2.251f,.767f,1.172f,0x938B7E,Matter.Steel,true);
            for(int j=0;j<6;j++)h.B(-.899f+.352f*j,top+.396f,-.607f,.196f,.529f,.081f,metal);
            h.B(0,top+.834f,0,2.421f,.156f,1.38f,trim,Matter.Timber);
        }else{
            h.B(1.736f,top+1.471f,.78f,.091f,2.964f,.087f,metal,Matter.Steel);
            h.B(1.736f,top+3,.78f,.122f,.164f,.137f,0xFF4934,Matter.Glass,false,.13f);
            for(int j=0;j<4;j++)h.B(1.736f,top+1.786f+.241f*j,.78f,1.446f-j*.207f,.07f,.083f,ivory,Matter.Timber);
        }
        h.Floor(0);
        h.B(-1.641f,.529f,.122f,.779f,.889f,1.692f,trim,Matter.Timber,true);
        h.B(-1.641f,1.016f,.122f,.842f,.089f,1.826f,ivory,Matter.Timber,true);
        h.B(-1.688f,1.332f,-.11f,.436f,.593f,.851f,dark,Matter.Plaster);
        h.B(-1.463f,1.349f,-.113f,.038f,.388f,.714f,0x5EBDAC,Matter.Glass,false,.153f);
        // The post's original side masonry and frame remain capture cover.
        // Named assemblies disappear together, so a light is never stranded
        // beside a broken pane, door or removed desktop.
        int number=0;
        foreach(var b in h.pieces){
            if(b.matter==Matter.Glass||b.matter==Matter.Timber||b.matter==Matter.Plaster||
                b.matter==Matter.Steel&&!b.solid){
                b.role=BuildingGeometry67.Role.Fixture;
                bool table=b.band==0&&b.p.x< -1.1f&&Abs(b.p.z)<1.2f&&b.p.y<1.55f;
                b.assembly=table?1:2+number++;
            }else b.role=BuildingGeometry67.Role.Core;
        }
        h.Bake();blocks.Add(h);return h;
    }
}
