using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Flag outlines change with the game mode. Cache the protected area and a small
    // perimeter at terrain resolution for both imported cells and built structures.
    readonly byte[] conservation=new byte[TerrainSize*TerrainSize];
    bool ProtectedLot(float x,float z)=>conservation[Corner(RoundToInt(x),RoundToInt(z))]!=0;
    void ProtectDistricts(){
        System.Array.Clear(conservation,0,conservation.Length);
        foreach(var flag in layout.points){
            var v=flag.outline;
            float x0=flag.x,x1=x0,z0=flag.z,z1=z0;
            for(int i=0;i<v.Length;i+=2){
                x0=Min(x0,v[i]);x1=Max(x1,v[i]);z0=Min(z0,v[i+1]);z1=Max(z1,v[i+1]);
            }
            for(int x=FloorToInt(x0)-11;x<=x1+11;x++)for(int z=FloorToInt(z0)-11;z<=z1+11;z++){
                bool inside=false,near=(Sqr(x-flag.x)+Sqr(z-flag.z))<121;
                for(int i=0,j=v.Length-2;!near&&i<v.Length;j=i,i+=2){
                    float dx=v[j]-v[i],dz=v[j+1]-v[i+1],u=x-v[i],w=z-v[i+1];
                    if((v[i+1]>z)!=(v[j+1]>z)&&u<dx*w/dz)inside=!inside;
                    float t=Clamp01((dx*u+dz*w)/Max(.001f,dx*dx+dz*dz));
                    near=Sqr(u-t*dx)+Sqr(w-t*dz)<81;
                }
                if(near||inside)conservation[Corner(x,z)]=1;
            }
        }
        foreach(var f in layout.headquarters)
            for(int i=-21;i<=21;i++)for(int k=-21;k<=21;k++)if(i*i+k*k<=441)
                conservation[Corner(RoundToInt(f.x)+i,RoundToInt(f.z)+k)]=1;
        float Sqr(float x)=>x*x;
    }
    bool BridgeFoot(float x,float z){
        if(arena!=0)return false;
        foreach(var f in crossings)
            if(x>=f[0]-4.75f&&x<=f[1]+4.75f&&Abs(z-f[2])<f[4]*.5f+.95f)return true;
        return false;
    }
    static bool SoftFinish(int f)=>f==1||f==2||f==3||f==4||f==12||f==13||f==15;
    bool CanCutCell(int f,Vector3 c)=>CanCutCell(f,c,NativeRole(c,f,false));
    bool CanCutCell(int f,Vector3 c,BuildingGeometry67.Role role){
        if(f==0||f==10||f==11||BridgeFoot(c.x,c.z)||role==BuildingGeometry67.Role.Core)return false;
        // Other imported districts keep their legacy partial-impact policy.
        if(SoftFinish(f))return true;
        return c.y>Soil(c.x,c.z)+.095f;
    }
}
