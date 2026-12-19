using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    bool WideChart=>Seat!=null&&(Seat.Air||Seat.Boat)||page==Page.Deploy&&deployCar>=2&&!IsBike(deployCar);
    void BuildOuterChart(){
        // The lower half keeps the detailed 2 px/m infantry chart. The upper
        // atlas uses 2 m per pixel offshore at Wake, 1 m per pixel in Vegas.
        var outer=new Color32[CW*CH];
        for(int y=0;y<CH;y++)for(int x=0;x<CW;x++){
            int scale=arena==0?2:1;
            int dx=(x-CW/2)*scale,dz=(y-CH/2)*scale;
            int i=CW/2+2*dx,j=CH/2+2*dz;
            if(i>=0&&i<CW&&j>=0&&j<CH)outer[x+y*CW]=chartBase[i+j*CW];
            else{
                bool land=arena==0&&Soil(dx,dz)>WaterY-.27f;
                int c=land?0x344F53:arena==0?0x0B2639:0x1B2B36;
                if(dx%56==0||dz%56==0)c=land?0x3D585B:0x19394B;
                outer[x+y*CW]=C(c);
            }
        }
        if(Naval)foreach(var deck in fleetDecks){
            int x0=RoundToInt(deck.origin.x*.5f)+CW/2,z0=RoundToInt(deck.origin.z*.5f)+CH/2;
            int r=CeilToInt(deck.radius*.5f);
            for(int z=z0-r;z<=z0+r;z++)for(int x=x0-r;x<=x0+r;x++)
                if(deck.Contains((x-CW/2)*2,(z-CH/2)*2))outer[x+z*CW]=C(0x9BAFBA);
        }
        ui.map.SetPixels32(0,CH,CW,CH,outer);
    }
    void ShowFrontMask(){
        if(ui==null)return;
        ui.front=Assault&&frontsReady&&!walking&&page!=Page.Studio?liveFront.chart:null;
        ui.frontParams=new Vector4(side,NX,NZ,ui.front?1:0);
        ui.frontScale=new Vector4(limitX,limitZ,CW,CH);
    }
    void AirfieldChart(float x,float y,float z,Vector3 center,float width,float height,bool mini){
        var area=ChartPoint(AirCenter(side),x,y,z,center);
        float dx=area.x-x,dy=area.y-y;
        float s=Min(1,Min((width/2-14)/Max(1,Abs(dx)),(height/2-14)/Max(1,Abs(dy))));
        float radius=z*AirRange(side);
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
                Box(area.x-58,label-10,116,20,ink,.9f);Bold("空勤补给   "+RoundToInt(AirRange(side))+" m",area.x,label,13,blue,1);
            }
            if(mini){Diamond(area.x,area.y,9,ink);Cross(area.x,area.y,6,blue);}
        }else if(mini){
            float a=x+dx*s,b=y+dy*s;
            Diamond(a,b,10,ink);Cross(a,b,6,blue);
        }
    }
    void AirfieldHUD(){
        if(Seat==null||!Seat.Air||InLink)return;
        var delta=Flat(AirCenter(side)-Focus);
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
