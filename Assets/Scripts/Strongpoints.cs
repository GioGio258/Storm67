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
    float[][] objectives;
    void Fortify(){
        foreach(var f in objectives){
            int kind=(int)f[2],zone=(int)f[3];
            if(kind!=0&&ScreenLocation67(Mark(f),zone,kind) is Vector3 at)Sanctuary(at,zone,kind);
        }
    }
    Vector3 FlagBase67(int id)=>sites[id].post.transform.position;
    int LiveCover67(int id){
        int count=0;
        foreach(var s in shelters)if(s.site==id&&s.Standing)count++;
        return count;
    }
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
        if(SitePalaceAt(point.x,point.z,margin))return true;
        if(WakeRoomFoundation(point,margin))return true;
        if(groundedRuins>0)foreach(var b in barriers)if(b.rubble&&!b.ruin&&
            Abs(point.x-b.origin.x)<=b.width*.5f+margin&&Abs(point.z-b.origin.z)<=b.depth*.5f+margin)return true;
        foreach(var g in garages)if(Abs(point.x-g[0])<2.8f+margin&&Abs(point.z-g[1])<2.8f+margin)return true;
        foreach(var f in objectives){
            if(Abs(point.x-f[0])<f[4]+margin&&Abs(point.z-f[1])<f[5]+margin)return true;
        }
        if(InRestoredRoom(point.x,point.z,margin))return true;
        return false;
    }
    void Sanctuary(Vector3 at,int zone,int shape){
        // One continuous collider. The cover and its collider break together.
        bool tall=shape%2==1;
        float h=tall?2.117f:1.291f,w=tall?3.64f:3.88f,thick=.918f;
        int pale=arena==0?0xBFB9A0:0xBEAEA2;
        int baseCol=arena==0?0x878675:0x837C75;
        int accent=arena==0?0x305C5D:0x514961;
        bool palace=StripVenues&&zone==3;
        var q=Y((shape<3?0:90)-(palace?10:0));
        if(palace){pale=Travertine;baseCol=Basalt;accent=Brass;}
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
        if(palace){
            b.B(0,h+.042f,0,w+.14f,.095f,1.04f,Brass);
            for(int j=-1;j<=1;j++)for(int s=-1;s<=1;s+=2){
                b.B(j*w/3,h*.435f,s*.49f,w/3-.093f,.27f*h,.056f,0x165054);
                for(int n=-2;n<=2;n++)b.B(j*w/3+n*.178f,h*.435f,s*.525f,.069f,(.21f-.05f*Abs(n))*h,.04f,Brass);
            }
        }
        var go=b.Place( "可破坏掩体 · "+Letter(zone),at);go.transform.rotation=q;
        var col=Solid(go,Up((h-.213f)*.5f),V(w,h+.213f,thick+.064f));
        shelters.Add(new Shelter{site=zone,point=at,axis=q*Vector3.forward,along=q*Vector3.right,
            height=h,width=w,tall=tall,body=col});
    }
}
