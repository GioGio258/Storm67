using System.Collections.Generic;
using UnityEngine;
using static Clay;

public partial class Frontline
{
    static string HandKitModel(int key){
        if(key!=Rover&&key!=ScoutToy)return equipment[key];
        bool rover=key==Rover;
        string id=rover?"GroundHandset67":"ScoutHandset67";
        if(models.ContainsKey(id))return id;
        var parts=new List<Part>();
        void B(float x,float y,float z,float w,float h,float d,string c)=>
            parts.Add(new Part{p=new[]{x,y,z},s=new[]{w,h,d},c=c});
        string accent=rover?"ECAE6C":"62D3D2",caseColor=rover?"52554A":"344B62";
        B(0,0,0,.156f,.027f,.083f,caseColor);
        B(0,.016f,-.006f,.069f,.008f,.036f,"263138");
        B(0,.021f,-.007f,.061f,.002f,.027f,rover?"435852":"36666E");
        B(0,.023f,.015f,.043f,.003f,.004f,accent);
        for(int i=-1;i<=1;i+=2){
            B(i*.073f,-.007f,-.022f,.03f,.035f,.078f,"252B34");
            B(i*.055f,.019f,.009f,.025f,.014f,.023f,"171E27");
            B(i*.054f,.031f,.01f,.017f,.012f,.018f,rover?"A48B62":"6EA5B5");
            B(i*.061f,.022f,-.026f,.014f,.007f,.012f,accent);
            B(i*.078f,.014f,.038f,.014f,.013f,.022f,caseColor);
        }
        if(!rover){
            B(.063f,.017f,.061f,.011f,.013f,.031f,"41576C");
            B(-.062f,.022f,.027f,.014f,.006f,.009f,"DAFEF2");
        }else{
            B(0,-.008f,.036f,.144f,.019f,.012f,"594D3B");
            B(0,.016f,.037f,.027f,.006f,.009f,accent);
        }
        models.Add(id,new Model{name=id,joints=new[]{new Clay.Joint{key="body",pivot=new float[3],blocks=parts.ToArray()}}});
        return id;
    }
}
