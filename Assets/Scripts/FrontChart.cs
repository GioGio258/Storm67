using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    Color32[] unshaded;
    bool WideChart=>Seat!=null&&(Seat.Air||Seat.Boat)||page==Page.Deploy&&deployCar>=2;
    void BuildOuterChart(){
        // The lower half keeps the detailed 2 px/m infantry chart. The upper
        // atlas covers the entire sea and both original airfields at 1 px/m.
        var outer=new Color32[CW*CH];
        for(int y=0;y<CH;y++)for(int x=0;x<CW;x++){
            int dx=x-CW/2,dz=y-CH/2;
            int i=CW/2+2*dx,j=CH/2+2*dz;
            if(i>=0&&i<CW&&j>=0&&j<CH)outer[x+y*CW]=chartBase[i+j*CW];
            else{
                bool land=arena==0&&Soil(dx,dz)>WaterY-.27f;
                int c=land?0x344F53:arena==0?0x0B2639:0x1B2B36;
                if(dx%56==0||dz%56==0)c=land?0x3D585B:0x19394B;
                outer[x+y*CW]=C(c);
            }
        }
        ui.map.SetPixels32(0,CH,CW,CH,outer);
    }
    void ShadeFront(){
        if(!Assault||!frontsReady||walking)return;
        if(unshaded==null)unshaded=(Color32[])chartBase.Clone();
        var mutedZone=C(0x06131F);var stripe=C(0x433341);
        int bit=1<<side;
        for(int j=0;j<CH;j++)for(int i=0;i<CW;i++){
            float x=(i-CW/2)*.5f,z=(j-CH/2)*.5f;
            int k=i+j*CW,at=Cell(XZ(x,z));
            bool open=Abs(x)<=limitX&&Abs(z)<=limitZ&&(groundMask[at]&bit)!=0;
            Color c=unshaded[k];
            if(!open)c=Color.Lerp(c,(i+j)%32<4?stripe:mutedZone,.72f);
            else if(((groundMask[at+1]&groundMask[at-1]&groundMask[at+NX]&groundMask[at-NX])&bit)==0)
                c=Color.Lerp(c,C(0x5DDEE1),.86f);
            else if(groundMask[at]!=3)c=Color.Lerp(c,C(0x226CA1),.29f);
            chartBase[k]=c;
        }
    }
    void AirfieldChart(float x,float y,float z,Vector3 center,float width,float height,bool mini){
        var area=ChartPoint(InitialHQ(side),x,y,z,center);
        float dx=area.x-x,dy=area.y-y;
        float s=Min(1,Min((width/2-14)/Max(1,Abs(dx)),(height/2-14)/Max(1,Abs(dy))));
        float radius=z*AirServiceRadius;
        // Draw the visible arcs even when the enlarged circle extends beyond the minimap.
        float wx=width*.5f-2,wy=height*.5f-2;
        if(Abs(dx)<wx+radius&&Abs(dy)<wy+radius){
            float ax=dx+radius,ay=dy;
            for(int j=1;j<=80;j++){
                float a=j*(2*PI/80),bx=dx+radius*Cos(a),by=dy+radius*Sin(a);
                if(Abs(ax)<wx&&Abs(ay)<wy&&Abs(bx)<wx&&Abs(by)<wy){
                    Line(x+ax,y+ay,x+bx,y+by,3,ink,.86f);
                    Line(x+ax,y+ay,x+bx,y+by,1.6f,blue,.95f);
                }
                ax=bx;ay=by;
            }
        }
        if(s>=1){
            if(!mini){
                float label=area.y+(dy>0?-33:33);
                Box(area.x-58,label-10,116,20,ink,.9f);Bold("空勤补给   92 m",area.x,label,13,blue,1);
            }
            if(mini){Diamond(area.x,area.y,9,ink);Cross(area.x,area.y,6,blue);}
        }else if(mini){
            float a=x+dx*s,b=y+dy*s;
            Diamond(a,b,10,ink);Cross(a,b,6,blue);
        }
    }
    void AirfieldHUD(){
        if(Seat==null||!Seat.Air||InLink)return;
        var delta=Flat(InitialHQ(side)-Focus);
        // The return arrow uses the aircraft heading, including when the camera looks down.
        float angle=DeltaAngle(Seat.Wing?Seat.yaw:Heading(cam.transform.forward),Heading(delta));
        int d=RoundToInt(delta.magnitude);
        float x=px+Clamp(angle,-77,77)*2.52f;
        float y=CompassY+42;
        Box(x-58,y-11,116,22,ink,.79f);
        Bold(Seat.serviced?"空勤基地":("补给   "+d+" m"),x,y,13,blue,1);
        Tri(x+(angle>0?66:-66),y,5.4f,angle,blue);
    }
}
