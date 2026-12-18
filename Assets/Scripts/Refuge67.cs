using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    int restTrips,restVisits;
    class Refuge {
        public Shelter destination;
        public float next,until;
        public Vector3 point;
        public bool arrived;
    }
    // A recovering actor can briefly step behind a fixed wall. Resolve on each
    // side so collapse rubble, another occupant or a parked car can rule it out.
    void RestAtWall(Unit u,int zone,float range,ref Vector3 dir,ref float speed){
        var r=u.rest;
        if(u.swimming||u.glide||range>sites[zone].radius+4||u.detour>Time.time){
            r.destination=null;return;
        }
        if(r.destination!=null&&(!r.destination.Standing||r.destination.site!=zone||Time.time>r.until))r.destination=null;
        if(r.destination==null&&Time.time>=r.next&&(u.recharge>0||u.hp<46)&&Time.time<u.lastHurt+3.6f){
            r.next=Time.time+.72f;
            float best=67;
            foreach(var wall in shelters){
                if(!wall.Standing||wall.site!=zone)continue;
                for(int s=-1;s<=1;s+=2){
                    Vector3 p=wall.point+wall.axis*s*1.26f+wall.along*((u.id%3-1)*.612f);
                    float cost=(u.Pos-p).sqrMagnitude;
                    if(cost>best||!Land(p)||Abs(u.Pos.y-p.y)>1.35f)continue;
                    if(!FreeLine(u.Pos+Up(.68f),p+Up(.68f))||!SafeSpot(p,out var standing,.343f,false))continue;
                    foreach(var ally in actors){
                        if(ally==u||!ally.Live)continue;
                        if((standing-ally.Pos).sqrMagnitude<1.38f||
                            ally.rest.destination==wall&&ally.rest.until>Time.time&&(standing-ally.rest.point).sqrMagnitude<1.38f){cost+=71;break;}
                    }
                    if(cost>=best)continue;
                    r.destination=wall;r.point=standing;best=cost;
                }
            }
            if(r.destination!=null){
                r.arrived=false;r.until=Time.time+2.47f;r.next=Time.time+5.23f;
                restTrips++;
            }
        }
        if(r.destination==null)return;
        var delta=Flat(r.point-u.Pos);
        if(delta.sqrMagnitude<.357f){
            dir=default;speed=0;
            if(!r.arrived){r.arrived=true;restVisits++;}
            u.duck=true;
        }else{
            dir=delta.normalized;speed=4.8f;
        }
    }
    void CoverPrompt(){
        if(Seat!=null||player.glide||player.swimming||!active)return;
        foreach(var wall in shelters){
            if(!wall.Standing)continue;
            var v=Focus-wall.point;
            if(Abs(v.y)>1.75f||Abs(Vector3.Dot(wall.along,v))>wall.width*.53f||Abs(Vector3.Dot(wall.axis,v))>2.161f)continue;
            float x=35,y=H-264;
            Box(x,y,198,28,ink,.762f);
            Box(x+11,y+7,4,14,teal);Box(x+19,y+7,4,14,teal);
            Bold("可破坏掩体   /   "+(wall.tall?"高墙":player.duck||player.prone?"低墙":"低墙   Ctrl 蹲伏"),x+34,y+13,14,paper);
            return;
        }
    }

}
