using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Height() remains the lower playable floor. The raised boulevard is an independent solid.
    const float CurbOpening=4.46f;
    static readonly Vector3 arcade=V(33,.073f,66.18f);
    static readonly Quaternion laneHeading=Y(-12);
    static bool Drain(int k)=>arena==1&&region.layout.points[k].alt< -3;
    static bool UpperLane(Vector3 p){
        if(arena!=1||Abs(p.x-33)>34||Abs(p.z-66)>19)return false;
        var local=Quaternion.Inverse(laneHeading)*(p-arcade);
        return Abs(local.x)<30.1f&&Abs(local.z)<9.77f;
    }
    // A solid deck separates the two fire and movement layers.
    static bool AcrossDeck(Vector3 a,Vector3 b){
        const float slab=-.142f;
        if(arena!=1||(a.y<=slab)==(b.y<=slab))return false;
        var local=Quaternion.Inverse(laneHeading)*(Vector3.Lerp(a,b,(slab-a.y)/(b.y-a.y))-arcade);
        return Abs(local.x)<30&&Abs(local.z)<10.8f;
    }
    bool ToDrain(Unit a,int k,ref Vector3 dir,ref bool jump){
        if(arena!=1||a.glide||!Drain(k))return false;
        // The graph uses the lower floor in this strip. After vaulting a parapet
        // finish the descent on the clear grating before sampling the field again.
        if(a.Pos.y<-.31f){
            if(Abs(a.Pos.x-33)>6.1f||Abs(a.Pos.z-60)>25.3f)return false;
            var target=XZ(33,59.42f);
            if(a.Pos.z>70||a.Pos.z<49)target.z=Clamp(a.Pos.z,48,70);
            var toward=Flat(target-a.Pos);
            if(toward.sqrMagnitude<.49f)return false;
            dir=toward.normalized;jump=false;
            return true;
        }
        Vector3 p=Quaternion.Inverse(laneHeading)*(a.Pos-arcade);
        if(Abs(p.x)>30||Abs(p.z)>12.47f)return false;
        // Run along the deck until level with a ramp, then vault the low rail.
        float side=p.z>0?1:-1;
        var step=Abs(p.x)>6.38f?XZ(-p.x,side*3.1f-p.z):XZ(-p.x*.31f,side*17-p.z);
        dir=(laneHeading*step).normalized;
        if(Abs(p.x)<7&&Abs(p.z)>7.55f&&Abs(p.z)<10.47f)jump=true;
        return true;
    }
    void StormDrain(){
        var roof=Node("大道上层",arcade,null,RoadLayer);roof.transform.localRotation=laneHeading;
        var b=new Batch();const int paved=0x424855,stone=0x696F76,concrete=0xA6A39C,shade=0x252A35;
        b.B(0,-.213f,0,60,.426f,21.6f,paved);
        Solid(roof,V(0,-.208f,0),V(60,.416f,21.6f));
        for(int s=-1;s<=1;s+=2){
            b.B(0,.009f,s*.087f,60,.018f,.098f,0xF5C45B);
            b.B(0,.009f,s*9.63f,60,.014f,.113f,ivory);
            b.B(0,-.226f,s*10.67f,60,.76f,.389f,stone);
            b.B(0,-.04f,s*10.26f,60,.226f,.76f,concrete);
            for(int j=-7;j<=7;j++){
                b.B(j*4,.015f,4.91f*s,2.1f,.02f,.123f,0xE0D9BE);
                for(int k=0;k<2;k++){
                    var edge=(j*4+k*2-1);
                    if(Abs(edge-s*CurbOpening)<1.17f)continue;
                    b.B(edge,.483f,s*10.547f,.131f,.925f,.123f,shade);
                    b.B(edge,.809f,s*10.547f,.151f,.081f,.163f,j%2==0?amber:ivory);
                }
                if(j==s)continue;
                b.B(j*4,.57f,s*10.54f,3.994f,.064f,.1f,stone);
                b.B(j*4,1.017f,s*10.54f,3.994f,.086f,.114f,ivory);
            }
            Solid(roof,V(-16+2*s,.42f,s*10.558f),V(27.93f+4*s,.969f,.172f));
            Solid(roof,V(16+2*s,.42f,s*10.558f),V(27.93f-4*s,.969f,.172f));
            b.B(0,-.557f,s*10.846f,60,.142f,.063f,s>0?0xF67D43:0x61EADB,.15f);
            // Directional boards face the two ramp approaches. A double downward
            // chevron and the municipal number are readable at street level.
            for(int j=-1;j<=1;j+=2){
                float x=j*8.371f,outer=s*11.01f;
                b.B(x,.031f,s*10.853f,3.98f,1.56f,.2f,shade);
                b.B(x,.032f,s*10.971f,3.842f,1.425f,.068f,0x19555D);
                b.B(x,.713f,outer,3.746f,.064f,.056f,ivory,.23f);
                b.B(x,-.624f,outer,3.746f,.064f,.056f,amber,.22f);
                for(int n=0;n<2;n++){
                    string f=digits[6+n];
                    for(int row=0;row<5;row++)for(int col=0;col<3;col++)if(((f[row]-'0')&(4>>col))!=0)
                        b.B(x-s*(.438f+(n*4+col-3)*.153f),.044f+(2-row)*.175f,s*11.04f,.152f,.171f,.073f,ivory,.19f);
                    for(int k=-3;k<=3;k++)
                        b.B(x+s*(1.045f+k*.117f),.026f-n*.366f+Abs(k)*.099f,s*11.041f,.12f,.181f,.074f,amber,.161f);
                }
            }
        }
        for(int n=-7;n<=7;n++){
            float x=n*3.84f;
            b.B(x,-.518f,0,.341f,.223f,21.36f,stone);
            b.B(x,-.641f,0,.464f,.046f,21.36f,shade);
        }
        for(int s=-1;s<=1;s+=2){
            b.B(8.27f*s,-.684f,0,.19f,.17f,21.64f,0x955A40);
            for(int j=-2;j<=2;j++){
                b.B(8.27f*s,-.73f,4.6f*j,.233f,.205f,.139f,0xB6A998);
                b.B(3.64f*s,-.536f,4.4f*j,.736f,.172f,1.35f,shade);
                b.B(3.64f*s,-.641f,4.4f*j,.56f,.051f,1.199f,0xD3FAF0,.076f);
            }
            for(int j=-1;j<=1;j++){
                float x=12.72f*s,z=j*7.77f;
                b.B(x,-2.681f,z,.99f,4.52f,1.1f,concrete);
                b.B(x,-.957f,z,1.61f,.75f,1.78f,stone);
                b.B(x,-1.471f,z,1.019f,.712f,1.118f,s>0?0x408E93:0xBB7B38);
                b.B(x,-1.89f,z,1.023f,.097f,1.126f,ivory);
                for(int k=-1;k<=1;k++)b.B(x,-2.76f+k*.373f,z,1.022f,.171f,1.134f,k==0?amber:shade);
                Solid(roof,V(x,-2.681f,z),V(1.02f,4.52f,1.137f));
            }
        }
        b.Place("通风横梁与交通标线",default,true,roof.transform);
        b.Reset();
        var floor=AtGround(33,59.42f);
        for(int i=-5;i<=5;i++){
            float z=i*1.78f;
            b.B(0,.028f,z,1.214f,.043f,1.726f,0x354A4C);
            for(int k=-4;k<=4;k++)b.B(0,.057f,z+k*.181f,1.27f,.043f,.095f,0x647577);
            for(int side=-1;side<=1;side+=2){
                b.B(.67f*side,.044f,z,.085f,.078f,1.764f,0x909A90);
                b.B(1.334f*side,.031f,z,.14f,.029f,1.32f,0xEBBC62);
            }
        }
        for(int s=-1;s<=1;s+=2)for(int j=0;j<2;j++){
            float z=(7.55f+1.037f*j)*s;
            for(int h=-1;h<=1;h+=2)for(int t=-4;t<=4;t++)
                b.B(h*2.38f+t*.128f,.069f,z+Abs(t)*.083f*s,.136f,.031f,.197f,0xF6CE75,.34f);
        }
        b.Place("排水格栅",floor);
        for(int s=-1;s<=1;s+=2){
            var obj=Node("疏散灯带",floor+V(s*3.19f,3.42f,2.44f),null,Effect);
            var glow=obj.AddComponent<Light>();glow.type=LightType.Point;glow.range=10;glow.intensity=2.24f;
            glow.color=C(s==1?0xD5F6F5:0xFFE2AC);glow.shadows=LightShadows.None;
        }
    }
    byte RoadCost(Vector3 p,int old){
        if(!UpperLane(p))return (byte)old;
        var center=Quaternion.Inverse(laneHeading)*(p-arcade);
        if(Abs(center.z)>8.62f)return 0;
        p.y=arcade.y;
        if(Physics.CheckBox(p+Up(1.474f),V(1.67f,.762f,1.68f),laneHeading,Scenery,QueryTriggerInteraction.Ignore))return 0;
        return 8;
    }
    bool LinkedTile(int i,int neighbor,int d,bool car){
        if((passages[i]&(1<<d))!=0)return true;
        if(!car||arena!=1)return false;
        var a=spot[i];var b=spot[neighbor];
        if(Abs(a.x-33)>37||Abs(a.z-66)>21)return false;
        bool upperA=UpperLane(a),upperB=UpperLane(b);
        return upperA&&upperB||upperA&&Abs(b.y-arcade.y)<.56f||upperB&&Abs(a.y-arcade.y)<.56f;
    }

}
