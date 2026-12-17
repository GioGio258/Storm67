using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Mark the two graded decks at the wreck. The continuous terrain is the walking surface.
    // The thin timber treads and paint follow the sampled heights and have no extra collision.
    void WreckRamp(float x,float z,int outward){
        var b=new Batch();
        for(int i=0;i<30;i++){
            float v=z+outward*(i*.333333f+.16666f);
            for(int j=-4;j<=4;j++){
                float u=x+j*.467f;
                float sx=Height(u+.228f,v)-Height(u-.228f,v);
                float sz=Height(u,v+.166f)-Height(u,v-.166f);
                var along=V(0,sz,.332f);
                var cross=V(.456f,sx,0);
                var q=Quaternion.LookRotation(along,Vector3.Cross(along,cross));
                int c=Abs(j)==4?(i%6<3?amber:dark):i%4==0?0x795E46:i%3==0?0x917456:0xA58964;
                b.Box(AtGround(u,v,.013f),V(cross.magnitude+.016f,.105f,along.magnitude-.006f),C(c),q);
                if(Abs(j)==3&&i%3==0)b.B(u,Height(u,v)+.082f,v,.072f,.025f,.061f,metal);
            }
        }
        // Low rubber fenders and paired lights are visible just above the waterline.
        for(int j=-1;j<=1;j+=2){
            for(int i=0;i<2;i++){
                float a=x+j*2.236f,d=z+outward*(i==0?.28f:7.97f);
                float h=Height(a,d);
                b.B(a,h+.34f,d,.228f,.95f,.237f,dark);
                b.B(a,h+.631f,d,.271f,.162f,.283f,ivory);
                b.B(a,h+.797f,d,.285f,.143f,.291f,0x52EADC);
                b.B(a,h+.901f,d,.292f,.073f,.297f,metal);
                b.B(a,h+.25f,d,.347f,.44f,.314f,0x292F32);
            }
        }
        b.Place("沉船  /  "+(outward>0?"北侧":"南侧")+"坡道",default,true);
    }
    int SwimCell(Vector3 p,int origin,int[] dist){
        float best=1e6f;int result=-1;
        var start=V(p.x,WaterY+.124f,p.z);
        for(int r=1;r<=5;r++){
            for(int ax=-r;ax<=r;ax++)for(int az=-r;az<=r;az++){
                if(Abs(ax)!=r&&Abs(az)!=r)continue;
                int id=origin+az*NX+ax;
                if(id<0||id>=Area||footCost[id]==0||dist[id]>=INF)continue;
                var ray=spot[id]-start;
                if(footCost[id]==56)ray.y=0;
                float cost=ray.sqrMagnitude+Min(31,dist[id]*.019f);
                if(cost>=best||Physics.SphereCast(start,.29f,ray.normalized,out _,ray.magnitude,Scenery,QueryTriggerInteraction.Ignore))continue;
                best=cost;result=id;
            }
            if(result>=0)break;
        }
        return result;
    }
    bool ClimbOut(Unit u,Vector3 p,Vector3 forward){
        // A shallow ramp can be lower than a normal vault. Check the near lip first,
        // then the top of a higher ledge. Never take the climber through a wall or a deck.
        for(int step=0;step<3;step++){
            Vector3 edge=p+forward*(.94f+.572f*step);
            edge.y=Height(edge);
            if(edge.y<WaterY-.25f||edge.y>p.y+3.86f)continue;
            if(!TraceGround(edge,out var bank,.636f,.87f)||bank.normal.y<.664f)continue;
            float lift=bank.point.y-p.y;
            if(lift<.108f||lift>3.86f||bank.point.y<WaterY-.23f)continue;
            var target=bank.point+Up(.112f);
            if(Physics.CheckCapsule(target+Up(.387f),target+Up(1.51f),.343f,Scenery|AllRigs,QueryTriggerInteraction.Ignore))continue;
            var line=Flat(target-p);
            if(Physics.SphereCast(p+Up(1.37f),.317f,Vector3.up,out _,lift+.26f,Scenery,QueryTriggerInteraction.Ignore)||
               Physics.SphereCast(target+Up(.69f)-line,.335f,line.normalized,out _,line.magnitude,Scenery,QueryTriggerInteraction.Ignore))continue;
            Teleport(u,target);u.swimming=false;u.boost=Time.time+.45f;u.vy=0;
            if(u==player){landTime=Time.time+.24f;Sound("hop",.438f);}
            return true;
        }
        return false;
    }

}
