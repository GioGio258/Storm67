using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Plan a landing once per drop. A point seen from above can be inside a hangar or a tunnel.
    // The chosen cell needs open space above it AND a walking route to the objective.
    bool SkyCell(int i,int k){
        if(i<0||i>=Area||footCost[i]==0||footCost[i]>25||feet[k][i]>=INF)return false;
        Vector3 p=spot[i];
        if(!InTheatre(p,false)||Wet(p))return false;
        return !Physics.SphereCast(p+Up(93),.61f,Vector3.down,out _,92.21f,Scenery,QueryTriggerInteraction.Ignore)
            &&!Physics.CheckCapsule(p+Up(.47f),p+Up(1.48f),.39f,Scenery|AllRigs,QueryTriggerInteraction.Ignore);
    }
    bool SkyApproach(Unit u,int k,Vector3 from,out Vector3 chosen){
        var flag=SiteAt(k);
        Vector3 goal=flag;
        if(k==WreckFlag){
            // Leave room between the two arrivals, to either side of the mast on the deck.
            float slotOffset=(slot(u)-9)/6f;
            goal+=XZ((5.1f+2.7f*slotOffset)*Sign(u.team),(-1.7f+slotOffset*1.25f)*Sign(u.team));
        }
        chosen=default;float best=1e6f;
        Vector3 axis=Flat(from-goal).normalized;
        float turn=Heading(axis);
        float startY=Height(from)+DropHeight;
        for(int j=0;j<93;j++){
            float radius=j==0?0:1.75f+(j-1)/8*3.67f;
            var hint=goal+Y(turn+45*(j%8)+13*(j/8))*XZ(0,radius);
            int i=Cell(hint);var q=spot[i];
            float reach=Min(101,(startY-q.y)*2.46f);
            float d=Distance(q,from);
            if(d>reach||d<5||Distance(q,flag)>44)continue;
            float score=Distance(q,goal)+feet[k][i]*.027f+Max(0,d-Distance(goal,from)+3)*.95f;
            if(score>=best||!SkyCell(i,k))continue;
            // Check the glide path as well as the vertical shaft. Leave blocked drops on foot.
            var start=V(from.x,startY+.93f,from.z);
            Vector3 flight=Flat(q-from);
            flight.y=-d*.401f;
            if(Physics.SphereCast(start,.46f,flight.normalized,out _,flight.magnitude,Scenery,QueryTriggerInteraction.Ignore))continue;
            chosen=q;best=score;
            if(best<4.2f)break;
        }
        return best<1e6f;
    }
    bool StepOffRoof(Unit a,int k,ref Vector3 dir,ref float speed,ref bool jump){
        var p=a.Pos;
        if(a.swimming||a.cable!=null||a.glide)return false;
        float height=p.y-Height(p);
        if(height<3.96f||p.y-SiteAt(k).y<3.96f||UpperLane(p)&&Drain(k))return false;
        if(Time.time>=a.exitTime){
            a.exitTime=Time.time+1.81f;
            a.hasExit=false;
            float best=1e5f;
            // The nearest clear column leading to a dry pedestrian cell is a usable roof edge.
            for(int j=0;j<96;j++){
                float r=3+4.12f*(j/12);
                int i=Cell(p+Y(30*(j%12)+17*(j/12)+13*slot(a))*XZ(0,r));
                if(p.y-spot[i].y<3.79f)continue;
                float score=r+Min(31,feet[k][i]*.016f);
                if(score>=best||!SkyCell(i,k))continue;
                var forward=Flat(spot[i]-p);
                if(Physics.SphereCast(p+Up(1.92f),.24f,forward.normalized,out _,forward.magnitude,Scenery))continue;
                best=score;a.touchdown=spot[i];a.hasExit=true;
            }
        }
        if(!a.hasExit)return false;
        dir=Flat(a.touchdown-p).normalized;speed=6.28f;
        if(Physics.Raycast(p+Up(.57f),dir,1.36f,Scenery))jump=true;
        return true;
    }

}
