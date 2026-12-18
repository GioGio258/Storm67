using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Each bit marks a low, isolated 25 cm column in the imported geometry. It is
    // consumed once. Contact with an objective foundation is never a demolition cue.
    byte[] shoulders;
    int crushedCells,crushedProps;
    void CrushSweep(Rig r,Vector3 direction,Vector3 side,float travel,float stop=float.PositiveInfinity){
        if(!r.Land||r.blocked)return;
        float reach=r.length*.44f;
        Vector3 edge=r.pos+direction*(reach+travel);
        if((edge-r.swept).sqrMagnitude<.034f&&Time.time<r.probeAt)return;
        r.swept=edge;r.probeAt=Time.time+.31f;
        Vector3 center=edge-direction*(.18f+.5f*travel);
        float wide=r.width*.54f+.24f,depth=.8f+travel*.62f;
        // Keep the foliage/voxel sweep on this side of a solid obstruction.
        float rear=Vector3.Dot(center-r.pos,direction)-depth;
        float far=Min(Vector3.Dot(center-r.pos,direction)+depth,stop);
        if(far<=rear)return;
        center+=direction*(.5f*(rear+far)-Vector3.Dot(center-r.pos,direction));
        depth=(far-rear)*.5f;
        GardenTravel(center,side,wide,depth);
        if(shoulders==null||BridgeFoot(center.x,center.z)||Abs(center.y-(Remade?RemadeContactGround(center):Soil(center.x,center.z)))>3)return;
        float dx=Abs(side.x)*wide+Abs(direction.x)*depth,dz=Abs(side.z)*wide+Abs(direction.z)*depth;
        int xa=Max(0,FloorToInt((center.x-dx+320)*4)),xb=Min(2559,FloorToInt((center.x+dx+320)*4));
        int za=Max(0,FloorToInt((center.z-dz+256)*4)),zb=Min(2047,FloorToInt((center.z+dz+256)*4));
        int removed=0,sparks=0;
        for(int z=za;z<=zb;z++)for(int x=xa;x<=xb;x++){
            int index=2560*z+x,bit=1<<(index&7);
            if((shoulders[index>>3]&bit)==0)continue;
            var at=XZ(.25f*x-319.875f,.25f*z-255.875f);
            var offset=at-center;
            if(Abs(Vector3.Dot(offset,direction))>depth||Abs(Vector3.Dot(offset,side))>wide)continue;
            float ground=Remade?RemadeContactGround(V(at.x,center.y,at.z)):Soil(at.x,at.z);
            if(Abs(ground-center.y)>2.7f||BridgeFoot(at.x,at.z))continue;
            shoulders[index>>3]&=unchecked((byte)~bit);
            int baseY=Max(0,FloorToInt((ground+8)*4+.41f));
            for(int y=baseY;y<(Remade?baseY+11:Min(128,baseY+11));y++){
                if(!field.TryGetValue(new Vector3Int(x>>6,y>>6,z>>6),out var t))continue;
                OpenTile(t);
                int cell=((x&63)<<12)+((y&63)<<6)+(z&63);
                ushort code=t.grid[cell];
                if(code==0&&!t.colours.TryGetValue(cell,out code))continue;
                int f=code>>12;
                if((f==10||f==11)&&y==baseY||
                    NativeRole(t.origin+CubeCenter(cell),f,t.keepDesign>=0)==BuildingGeometry67.Role.Core)continue;
                int cells=125;
                if(t.edges.TryGetValue(cell,out var chip)){
                    cells=chip.count;t.edges.Remove(cell);t.colours.Remove(cell);
                }
                RemoveCell(t,cell);removed+=cells;crushedCells++;
                if(!t.pending){t.pending=true;dirtyTiles.Enqueue(t);}
                if(sparks++<6&&Distance(center,Focus)<74){
                    var spot=t.origin+CubeCenter(cell);
                    Burst(spot,Swatch(code),4,2.77f,.031f,.092f);
                    Chip(spot,Swatch(code),direction*3.1f+Random.insideUnitSphere*2.7f+Up(1.37f),.117f);
                }
            }
        }
        if(removed==0)return;
        GroundWave(center,.68f,3,2.13f,false);
        drilled+=removed;lostCells+=removed;districtEdits++;
        FlagNavigation(center,wide+1);chartDirty=true;
        if(r==Seat&&Time.time>r.crackle){
            r.crackle=Time.time+.342f;At("snap",center,.263f);
        }
    }

    bool FrontBlocked(Rig r,Collider col,Vector3 direction,float extra){
        Vector3 forward=Flat(direction).normalized,right=XZ(forward.z,-forward.x)*r.width*.42f;
        Vector3 p=r.pos+Up(1.11f);
        float reach=r.length*.44f+extra;
        for(int i=-1;i<=1;i++){
            Vector3 at=p+i*right;
            if(col.Raycast(new Ray(at,forward),out var hit,reach)&&hit.normal.y<.56f)return true;
            if(col.Raycast(new Ray(at+Up(.641f),forward),out hit,reach)&&hit.normal.y<.56f)return true;
        }
        return false;
    }
    bool GradeClear(Rig r,Vector3 direction,float reach){
        // A ground triangle at the nose used to look like a vertical obstruction
        // whenever the body was already touching a ramp. Sample its actual profile.
        float h=Height(r.pos);
        if(Abs(h-r.pos.y)>1.64f)return false;
        int count=Max(2,CeilToInt(reach/.68f));
        Vector3 d=Flat(direction).normalized*(reach/count);
        float step=d.magnitude*(r.Heavy?1.43f:1.26f)+.115f;
        for(int i=1;i<=count;i++){
            float y=Height(r.pos+d*i);
            if(y-h>step)return false;
            h=y;
        }
        return true;
    }
    void LandContact(Rig r,Vector3 old,float dt){
        float climb=r.Heavy?1.09f:.898f;
        float grade=r.Heavy?.556f:.603f;
        float stride=Distance(old,r.pos);
        float rise=Max(climb,Min(1.66f,stride*1.41f+.11f));
        if(TraceGround(r.pos,out var floor,rise+.047f,1.034f)&&floor.normal.y>grade){
            float ground=floor.point.y+.029f;
            if(ground-r.pos.y>rise){r.pos=old;r.speed=0;r.slip=0;return;}
            float speed=ground>r.pos.y?Max(10.5f,Abs(r.speed)*1.47f):11.62f;
            r.pos.y=MoveTowards(r.pos.y,ground,speed*dt);
            r.yVel=ground<r.pos.y-.04f?-.27f:0;
        }else{
            float y=Height(r.pos);
            if(y-r.pos.y>rise&&Height(old)<=old.y+.3f){r.pos=old;r.speed=0;r.slip=0;return;}
            r.yVel-=dt*18;r.pos.y+=r.yVel*dt;
            if(r.pos.y<y-.15f){r.pos.y=y+.035f;r.yVel=0;}
        }
    }
    void PilotTurn(Rig r,float steer,float dt){
        // Either camera controls a single desired course. The airframe catches up
        // at a bounded speed and decelerates at the heading without overshoot.
        if(Click(2))yaw=r.yaw;
        yaw+=steer*94*dt;
        float error=DeltaAngle(r.yaw,yaw);
        float rate=Clamp(error*7.76f,-139,139);
        r.turnSpeed=MoveTowards(r.turnSpeed,rate,dt*476);
        if(r.turnSpeed*error<0)r.turnSpeed=0;
        if(Abs(r.turnSpeed)*dt>=Abs(error)){r.yaw=yaw;r.turnSpeed=0;}
        else r.yaw+=r.turnSpeed*dt;
    }
}
