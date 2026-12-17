using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    static readonly string[] brushNames={"抬高","降低","整平","平滑","还原"};
    int brushType,brushRadius=7,brushForce=35;
    int changedLoX=1000,changedHiX=-1000,changedLoZ=1000,changedHiZ=-1000;
    readonly short[] stampBuffer=new short[35*35];
    byte[] holdGround;
    float[][] protectedPads;
    bool painting,showBrush;
    Vector3 hoverLand,lastBrush;
    float nextStamp;
    short targetElevation;
    void PutHeight(int k,short value){
        if(elevations[k]==value)return;
        int diff=value-baseHeight[k];
        if(diff==0)painted.Remove(k);else painted[k]=(short)diff;
        elevations[k]=undisturbed[k]=value;
        int x=k%TerrainSize-Center,z=k/TerrainSize-Center;
        changedLoX=Min(changedLoX,x);changedHiX=Max(changedHiX,x);
        changedLoZ=Min(changedLoZ,z);changedHiZ=Max(changedHiZ,z);
    }
    void RefreshLand(){
        if(changedHiX<changedLoX)return;
        foreach(var s in groundTiles){
            if(s.x>changedHiX||s.x+32<changedLoX||s.z>changedHiZ||s.z+32<changedLoZ)continue;
            Surface(s,false);
        }
        foreach(var g in gardens.Values)if(g.x<=changedHiX+1&&g.x+18>=changedLoX&&g.z<=changedHiZ+1&&g.z+18>=changedLoZ)PaintGarden(g);
        changedLoX=changedLoZ=1000;changedHiX=changedHiZ=-1000;
        labReload=true;
    }
    bool GroundLocked(int x,int z){
        if(Abs(x)>302||Abs(z)>234)return true;
        int k=Corner(x,z);
        if(holdGround==null)holdGround=new byte[elevations.Length];
        if(holdGround[k]==0)holdGround[k]=(byte)(FixedFloor(x,z,k)?2:1);
        return holdGround[k]==2;
    }
    bool FixedFloor(int x,int z,int k){
        if(RoadAt(x,z)||BridgeFoot(x,z)||Foundation(XZ(x,z),1))return true;
        foreach(var f in protectedPads)if(Abs(x-f[0])<=f[4]+1&&Abs(z-f[1])<=f[5]+1)return true;
        foreach(var pad in berths)if(Abs(x-pad[0])<4&&Abs(z-pad[1])<4)return true;
        for(int i=0;i<2;i++)if(Flat(InitialHQ(i)-XZ(x,z)).sqrMagnitude<81)return true;
        var p=V(x,baseHeight[k]*.01f,z);
        if(arena==1&&UpperLane(p))return true;
        // Mesh contact in the main scene protects walls, ramps and all fixed decor,
        // including the foundations inside both versions of each map.
        return Physics.CheckBox(p+Up(.61f),V(.69f,.93f,.69f),Quaternion.identity,
            Scenery&~(1<<15),QueryTriggerInteraction.Ignore);
    }
    static float Falloff(float sq){
        float f=Clamp01(1-sq);return f*f*(3-2*f);
    }
    bool BrushAt(Vector3 p,bool begin){
        int x0=RoundToInt(p.x),z0=RoundToInt(p.z),r=brushRadius,side=2*r+1;
        if(begin){
            CompleteGesture();
            if(GroundLocked(x0,z0)){LabInfo("此处为道路、建筑基础或保留区域",1.8f);return false;}
            painting=true;targetElevation=elevations[Corner(x0,z0)];
        }
        if(!painting)return false;
        float weight=1f/(r*r);int at=0;
        for(int dz=-r;dz<=r;dz++)for(int dx=-r;dx<=r;dx++){
            int x=x0+dx,z=z0+dz,k=Corner(x,z);
            int h=elevations[k],raw=baseHeight[k];
            float gain=Falloff((dx*dx+dz*dz)*weight);
            stampBuffer[at++]=(short)h;
            if(gain<.001f||GroundLocked(x,z))continue;
            float next=h,step=brushForce*gain;
            if(brushType<2)next=h+(brushType==0?step:-step);
            if(brushType==2)next=MoveTowards((float)h,targetElevation,step);
            if(brushType==3){
                int sum=0;
                for(int vz=-2;vz<=2;vz++)for(int vx=-2;vx<=2;vx++)sum+=elevations[k+vz*TerrainSize+vx];
                next=Lerp(h,sum*.04f,gain*Min(1,brushForce*.0125f));
            }
            if(brushType==4)next=MoveTowards((float)h,raw,step*2);
            // Limit only the added slope. A single stroke cannot turn the edge
            // of a protected road into a vertical wall or cut a seam across tiles.
            int lo=-800,hi=800;
            for(int j=0;j<4;j++){
                int i=k+(j==0?1:j==1?-1:j==2?TerrainSize:-TerrainSize);
                int delta=elevations[i]-baseHeight[i];
                lo=Max(lo,delta-73);hi=Min(hi,delta+73);
            }
            stampBuffer[at-1]=(short)(raw+Clamp(RoundToInt(next)-raw,Min(lo,h-raw),Max(hi,h-raw)));
        }
        bool changed=false;
        for(int n=0;n<at;n++){
            int k=Corner(x0+n%side-r,z0+n/side-r);
            if(elevations[k]==stampBuffer[n])continue;
            if(!stroke.ContainsKey(k))stroke.Add(k,elevations[k]);
            PutHeight(k,stampBuffer[n]);changed=true;
        }
        lastBrush=p;nextStamp=Time.unscaledTime+.11f;
        return changed;
    }
    void StudioTerrainInput(bool scene){
        showBrush=false;
        if(!scene||!Physics.Raycast(LabRay,out var hit,740,1<<15,QueryTriggerInteraction.Ignore)){
            EndStroke();return;
        }
        hoverLand=hit.point;showBrush=true;
        if(MayPress){
            pressed=false;BrushAt(hoverLand,true);
        }else if(painting&&HeldClick(0)){
            float d=Distance(lastBrush,hoverLand),step=Max(.78f,brushRadius*.26f);
            if(d>step){
                var start=lastBrush;
                int n=Clamp(CeilToInt(d/step),1,6);
                if(d>brushRadius*3)n=1;
                for(int j=1;j<=n;j++)BrushAt(Vector3.Lerp(start,hoverLand,j/(float)n),false);
            }else if(Time.unscaledTime>=nextStamp)BrushAt(hoverLand,false);
        }else if(!HeldClick(0))EndStroke();
        RefreshLand();
    }
    void BrushOverlay(){
        if(!showBrush)return;
        int x=RoundToInt(hoverLand.x),z=RoundToInt(hoverLand.z);
        bool held=GroundLocked(x,z);
        int col=held?coral:painting?gold:teal;
        float lift=.095f;
        int step=brushRadius>9?2:1;
        for(int j=-brushRadius;j<=brushRadius;j+=step)for(int i=-brushRadius;i<=brushRadius;i+=step){
            if(j*j+i*i>=brushRadius*brushRadius)continue;
            int u=x+i,v=z+j;
            int k=Corner(u,v);
            bool fixedLand=GroundLocked(u,v);
            int shade=fixedLand?coral:painted.TryGetValue(k,out var delta)?(delta>0?teal:gold):paper;
            float alpha=fixedLand?.38f:shade==paper?.23f:.82f;
            var node=AtGround(u,v,lift);
            if((i+step)*(i+step)+j*j<=brushRadius*brushRadius)LabLine(node,AtGround(u+step,v,lift),1.1f,shade,alpha);
            if((j+step)*(j+step)+i*i<=brushRadius*brushRadius)LabLine(node,AtGround(u,v+step,lift),1.1f,shade,alpha);
        }
        for(int ring=0;ring<2;ring++){
            float r=brushRadius*(ring==0?1:.58f);
            var was=AtGround(x,z+r,.074f);
            for(int j=1;j<=60;j++){
                float angle=j*.104719755f;
                var p=AtGround(x+r*Sin(angle),z+r*Cos(angle),.074f);
                if(ring==0||j%2==1)LabLine(was,p,ring==0?2.55f:1.3f,col,ring==0?.98f:.77f);
                was=p;
            }
        }
        var m=LabPoint(AtGround(x,z,.1f));
        if(m.z<=0)return;
        Ring(m.x,m.y,6,2,col);Diamond(m.x,m.y,2,ink);
        float tx=Clamp(m.x+17,242,InspectorX-174),ty=Clamp(m.y-38,117,H-140);
        Box(tx,ty,154,30,ink,.94f);
        Bold(held?"保留区域":brushNames[brushType]+"   "+Soil(x,z).ToString("0.00")+" m",tx+11,ty+15,14,col);
    }
}
