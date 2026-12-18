using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // The imported street grid, palace and hotel all have different norths.
    static bool HotelBreach=>arena==1&&Assault;
    static Vector3 Palace(float x,float y,float z)=>XZ(108,-20)+Y(-10)*V(x,y,z);
    static Vector3 Hotel(float x,float y,float z)=>XZ(-68,-52)+Y(-34)*V(x,y,z);
    const float GalleryLevel=5.5f, RoofLevel=17, Oculus=8.5f;
    static float[] HallPlan(params float[] coords){
        for(int i=0;i<coords.Length;i+=2){
            var p=Palace(coords[i],0,coords[i+1]);
            coords[i]=p.x;coords[i+1]=p.z;
        }
        return coords;
    }
    void LocateRotunda(){
        // Establish the new defaults before applying any saved capture-zone scaling.
        var f=System.Array.Find(layout.points,p=>p.id=="2B");
        f.name="穹顶礼堂";f.x=108;f.z=-20;f.alt=.12f;
        f.outline=HallPlan(-14,-7,-8,-12,8,-12,14,-7,14,7,8,12,-8,12,-14,7);
        f.entries=HallPlan(-44,-5,44,5);
        f.spawns=HallPlan(-37,-5,37,5,-24,5,24,-5,0,19,0,-24);
    }

    // Replace the roadbed too. Otherwise the width test, AI and cover placement
    // would continue to treat the polished floor as a lane.
    void SetLobbyGround(){
        for(int x=-115;x<=161;x++)for(int z=-99;z<=16;z++){
            // Level the entire threshold, including the strip beneath the old wall.
            float u=.98480775f*(x-108)+.17364818f*(z+20);
            float v=-.17364818f*(x-108)+.98480775f*(z+20);
            if(!(Abs(u)<46&&v> -16.1f&&v<20.6f)&&!LobbyCut(x,1,z))continue;
            int k=Corner(x,z);
            elevations[k]=undisturbed[k]=10;
            routes[k]=0;albedo[3*k]=205;albedo[3*k+1]=189;albedo[3*k+2]=162;
        }
    }
    static byte[] CarveLobbies(Facade tile,byte[] runs){
        var p=tile.center;
        if(tile.scale!=.25f||p.z< -108||p.z>25||p.x< -125||p.x>170||
           (p.x>32&&p.x<48)||p.x<40&&p.z> -8)return runs;
        return BuildingGeometry67.FilterRuns(System.Array.Empty<BuildingGeometry67.Room>(),
            runs,tile.origin.x,tile.origin.y,tile.origin.z,0,LobbyCut);
    }
    static bool LobbyCut(float x,float y,float z,int finish=0){
        if(y<-.5f)return false;
        if(x>45){
            float u=.98480775f*(x-108)+.17364818f*(z+20),v=-.17364818f*(x-108)+.98480775f*(z+20);
            float a=Abs(u);
            // The domed lantern begins above the rim. Keep its perimeter columns.
            if(y>=16.75f){
                if(y<17&&a<41&&v>=-16&&v<20)return true;
                if(y<17.75f&&u*u+v*v<9.1f*9.1f)return true;
                // Old sandbags straddle the west landing. Leave stone drum piers intact.
                if(finish==(int)Matter.Stone&&y<18&&a<16&&Abs(v)<13)return true;
                if(a>=39&&a<46&&Abs(v)<12&&Abs(v-Round(v/10)*10)<1.86f)return y<21;
                // Hollow both rooftop pavilions, including the two end thresholds.
                float center=u<0?-26:27;
                return y>=17&&y<21.3f&&((Abs(u-center)<5.35f&&Abs(v)<6.25f)||
                       (Abs(u-center)<8.6f&&Abs(v)<1.92f&&y<20.42f));
            }
            if(a<42.12f&&v> -16&&v<20.6f)return true;
            if(y<6&&a<10.5f&&v> -35&&v<25)return true;
            if(y<5.1f&&a<46&&Abs(Abs(v)-5)<2.55f)return true;
            return a>=41&&a<46&&Abs(v)<13&&
                (y<4||Abs(v-Round(v/10)*10)<1.86f);
        }
        if(y>=10.75f||x>26||z> -14)return false;
        float s=.82903757f*(x+68)+.5591929f*(z+52),t=-.5591929f*(x+68)+.82903757f*(z+52);
        if(Abs(s)<38&&t> -15.5f&&t<2)return true;
        if(Abs(s)<8.8f&&t> -32&&t<=-15.5f)return true;
        if(Abs(s)<1.85f&&t> -35&&t<=-32&&y<9)return true;
        if(y<4.5f&&Abs(s)<41&&t> -19&&t<5&&
           (Abs(t+6.7f)<2.3f||Abs(Abs(s)-24)<2.6f))return true;
        if(x> -6&&x<16&&z> -69&&z< -46)return true;
        if(x> -13&&x< -5&&z> -65&&z< -52&&y<9.9f)return true;
        if(y<4.5f&&x> -10&&x<20&&z> -73&&z< -42&&
           (Abs(z+58)<2.1f||Abs(x-5)<2.15f))return true;
        return x> -52&&x< -5&&Abs(z+70-(x+48)*.2f)<2.25f&&y>=5.25f&&y<9.75f;
    }

    void LobbyCables(){
        var west=Hotel(0,0,-33.25f);
        Raise("酒店门廊",west.x,west.z,Y(-34)*Vector3.forward,GalleryLevel,compact:true);
        Raise("东塔门廊",-11,-55,Vector3.right,GalleryLevel,compact:true);
        Raise("克拉广告塔",-67,84,XZ(0,1),39.16f);
        Raise("广场西廊",-58,61,XZ(-1,0),8.56f);
        // Keep service decks outside the doorways at ±5 m. Each rim exit
        // sits between the existing pillars under the cupola.
        foreach(int s in new[]{-1,1}){
            string sideName=s<0?"西":"东";
            for(int k=-1;k<=1;k++){
                var basePoint=Palace(s*42.65f,0,k*10);
                Raise("礼堂"+sideName+"翼 "+(k+2),basePoint.x,basePoint.z,Y(-10)*XZ(-s,0),RoofLevel,compact:true);
            }
            for(int k=-1;k<=1;k+=2){
                var basePoint=Palace(5.55f*s,0,k*5.55f);
                Raise("穹顶"+sideName+(k<0?"南":"北"),basePoint.x,basePoint.z,Y(-10)*XZ(s,k).normalized,RoofLevel,compact:true);
            }
        }
        Raise("艺廊西翼",96,158,XZ(0,1),25.44f);
        Raise("艺廊东翼",134,122,XZ(1,0),20);
        Raise("南街天台",14,27,XZ(1,0),10.18f);
        Physics.SyncTransforms();
        var line=NewSpan("酒店二层 · 东西连廊",0,Hotel(6,GalleryLevel+.05f,-26),V(-9,GalleryLevel+.05f,-62));
        line.clearance=.45f;
        ApplyStockCable(line,false);
    }
}
