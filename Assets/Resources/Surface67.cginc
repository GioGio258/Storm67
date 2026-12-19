 #include "UnityCG.cginc"
 #include "Lighting.cginc"
 #include "AutoLight.cginc"
 #include "Volume67.cginc"
 #if defined(FIRST_PERSON67)
 #include "BodyContour67.cginc"
 #endif
 struct In {float4 vertex:POSITION; float3 normal:NORMAL; float4 color:COLOR; float4 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct Out {float4 pos:SV_POSITION; float4 field:TEXCOORD0; float3 n:TEXCOORD1; float4 col:COLOR; float3 w:TEXCOORD2; SHADOW_COORDS(3) UNITY_VERTEX_OUTPUT_STEREO };
 fixed4 _Tint;
 float _Hand, _Portrait;
 float4 FX_Spots[4],FX_Hues[4];
 float3 AM_Sky, AM_Haze, AM_Ambient, AM_Sun;
 float AM_Night, AM_Far, AM_Local, AM_Wet, AM_Rain,AM_Mist;
 sampler2D AM_Pavement;
 float AM_RoadMirror;
 float4x4 AM_RoadVP;
 float4 AM_Head,AM_Forward,AM_Pools[8],AM_Room;
 float AM_Ceiling;
 float4 _CampDeck67; // foundation, storey, half width, half length
 float _Ground;
 sampler2D _Sectors;
 float hash(float2 p){
    float3 t=frac(p.xyx*float3(.1031,.1030,.0973));
    t+=dot(t,t.yzx+33.33);
    return frac((t.x+t.y)*t.z);
 }
 // World-aligned wet patches. The old second sine vanished at distance
 // leaving a single high contrast, repeating diagonal across whole blocks.
 float WetPatch67(float2 p){
    float2 tile=floor(p), t=frac(p);
    t=t*t*(3.-2.*t);
    return lerp(lerp(hash(tile),hash(tile+float2(1,0)),t.x),
                lerp(hash(tile+float2(0,1)),hash(tile+1.),t.x),t.y);
 }
 #if defined(S67_TERRAIN)
 #include "Shore67.cginc"
 #endif
 float4 frag(Out i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    #if defined(FIRST_PERSON67)
    LowerBodyContour67(i.w);
    #endif
    float3 n=normalize(i.n);
    float shadow=SHADOW_ATTENUATION(i);
    float sun=saturate(dot(n,_WorldSpaceLightPos0.xyz));
    float3 light=AM_Ambient*(.78+.22*n.y-.065*n.x+.054*n.z)+AM_Sun*sun*shadow;
    if(_Portrait>.5){
        float3 eye=normalize(_WorldSpaceCameraPos-i.w);
        float sideKey=saturate(dot(n,normalize(eye+float3(-.84,.48,-.17))));
        float rim=pow(1-saturate(dot(eye,n)),2.8);
        light=max(light,float3(.53,.57,.62)+float3(.42,.38,.29)*sideKey);
        light+=rim*float3(.28,.47,.59);
        if(_Portrait>1.5){
            float3 soft=normalize(float3(-.69,.61,-.37));
            float key=saturate(dot(n,soft));
            float edgeLight=pow(saturate(dot(reflect(-eye,n),soft)),9.);
            light=float3(.53,.61,.72)+float3(.91,.83,.73)*key+float3(.43,.58,.67)*rim;
            light+=.17*saturate(n.y)+.41*edgeLight;
        }
    }
    float3 delta=_WorldSpaceCameraPos-i.w;
    float dist=length(delta);
    float3 view=delta/max(.001,dist);
    float3 spec=0;
    #if defined(S67_TERRAIN)
        float2 uv=i.w.xz/float2(640.,512.)+.5;
        float4 atlas=tex2D(_Sectors,uv);
        float valid=step(max(abs(uv.x-.5),abs(uv.y-.5)),.4999);
        atlas=lerp(float4(0,0,0,1),atlas,valid);
        i.col.rgb=LandColour(i.col.rgb,i.w.y,i.w.xz,n,atlas,1.-i.col.a,view,dist,shadow,spec);
        sun=saturate(dot(n,_WorldSpaceLightPos0.xyz));
        light=AM_Ambient*(.78+.22*n.y-.065*n.x+.054*n.z)+AM_Sun*sun*shadow;
        i.field=float4(i.w.xz+544,1088,1088);
        i.col.a=1.;
    #endif
    float3 c=i.col.rgb*light+spec;
    // Window light also uses this value in the XR path.
    float coarse=hash(floor(i.field.xy*3.999));
    #if defined(STORM_XR)
    // Keep filtered block seams near the viewer; avoid procedural sub-pixel
    // noise, bevels and tiny specular highlights at long range.
    #if !defined(S67_TERRAIN)
    float2 tile=i.field.xy*20.;
    half2 border=abs(frac(tile+.5)-.5);
    half2 footprint=max(.001,fwidth(tile));
    half2 grid=(1-smoothstep(.002,.047+footprint*.42,border))*saturate(.14/footprint);
    c*=1.-.134*max(grid.x,grid.y)+(.08*hash(floor(tile))-.04)*saturate(.4/max(footprint.x,footprint.y));
    #endif
    #else
    float2 dim=max(i.field.zw,.0005);
    float2 cnt=max(1.,round(dim*20.));
    float2 xy=i.field.xy*cnt/dim;
    float2 grad=max(fwidth(xy),.0001);
    float2 f=frac(xy);
    float2 border=min(f,1.-f);
    float2 seam=(1-smoothstep(.002,.039+grad*.5,border))*saturate(.131/grad);
    float2 bevel=(1-smoothstep(.01,.097+grad*.5,1-f))*saturate(.11/grad);
    float2 edge=min(i.field.xy,dim-i.field.xy);
    float2 e=(1-smoothstep(.0005,.007+.48*fwidth(i.field.xy),edge))*saturate(.027/max(.0001,fwidth(i.field.xy)));
    float grid=max(seam.x,seam.y);
    float tone=hash(floor(xy));
    #if defined(VOXEL_TILE)
    float macro=hash(floor(float2(i.w.x+i.w.z*.612,i.w.y*1.72+i.w.z*.513)*1.7));
    c*=.955+.087*macro;
    #endif
    float contrast=(tone-.5)*.11*saturate(.32/max(grad.x,grad.y))+(coarse-.5)*.044*saturate(.78/max(grad.x,grad.y));
    #if defined(S67_TERRAIN)
    c*=1+contrast*.29-.038*grid;
    #else
    c*=1+contrast-.158*grid-.128*max(e.x,e.y);
    c+=.072*max(bevel.x,bevel.y)*(1-grid)*light;
    #endif
    #endif
    if(i.col.a>.832&&i.col.a<.93){
        float tag=round(i.col.a*255.)-213.;
        float stage=floor(tag/6.);
        float axis=floor((tag-stage*6.)/3.);
        float time=fmod(_Time.y+stage*3.25+axis*8.,16.);
        float active=time<=6.936?0:time<=7.74?1:2;
        c=abs(active-fmod(tag,3.))<.45?i.col.rgb*1.21:i.col.rgb*.145;
    }
    else if(i.col.a<.81){
        float3 r=reflect(-view,n);
        float glimmer=pow(saturate(dot(r,_WorldSpaceLightPos0.xyz)),68)*shadow;
        if(i.col.a<.22){
            c=i.col.rgb*(.96+.12*sun+.1*AM_Night);
            #if defined(VOXEL_TILE)
            // Facade LED tapes: scrolling diamond motifs, warm highlights and a dark surround.
            if(i.w.y>3.2){
                float axis=abs(n.x)>.5?i.w.z:i.w.x;
                float2 uv=floor(float2(axis,i.w.y)*14.)/14.;
                float key=floor(i.col.g*12.);
                float2 panel=frac(float2(uv.x/6.54+key*.372,uv.y/8.32+key*.71))-.5;
                float rim=min(.5-abs(panel.x),.5-abs(panel.y));
                float a=abs(panel.x)+abs(panel.y*.85);
                float chevrons=step(.73,frac(a*9.-floor(_Time.y*4.)*.041));
                float core=1.-smoothstep(.048,.106,a);
                float stripe=step(.79,frac((panel.y+panel.x*.36)*32.));
                float3 base=c;
                c=lerp(float3(.061,.049,.097)+.109*c,c,.15+.29*stripe+.51*chevrons);
                c+=float3(.88,.65,.42)*(.39*core+.28*(1-smoothstep(.011,.026,abs(a-.354))));
                c=lerp(c,base,1.-smoothstep(.009,.051,rim));
                c*=1.14+.26*AM_Night;
            }
            #endif
        }else if(i.col.a<.435){
            c=lerp(c+.036*AM_Sky,float3(1,.79,.43)*(.74+.22*coarse),AM_Night);
        }else{
            float3 sky=lerp(AM_Haze,AM_Sky,saturate(.24+r.y));
            float3 reflection=sky*(.18+.36*saturate(r.y*1.52+.22));
            float band=step(.24,frac(floor(r.x*40)*.173))*step(.4,frac(floor(r.z*39)*.373));
            c=lerp(c,reflection,.42+.23*band*saturate(.4-r.y))+.45*glimmer*AM_Sun;
            c+=sky*(.05+.096*pow(1.-saturate(dot(n,view)),2.));
        }
    }
    if(i.col.a>.981&&i.col.a<.994){
        float pebble=hash(floor(i.w.xz*15.0));
        float patch=hash(floor(i.w.xz*3.43));
        float look=saturate(1.-dist*.038);
        float2 at=floor(i.w.xz*4.)*.25;
        float age=.5+.24*sin(at.x*.684+at.y*.346)+.21*sin(at.x*.345-at.y*1.52);
        c*=.906+.14*age+((pebble-.5)*.291+(patch-.5)*.143)*(.27+.73*look);
        c+=step(.951,pebble)*step(.714,patch)*float3(.139,.107,.079)*look;
    }
    float ao=.74+.26*smoothstep(-.07,.63,i.w.y);
    c*=lerp(ao,1,saturate(n.y+smoothstep(.85,1.9,-i.w.y)));
    bool insideRoom=AM_Room.z>0&&all(abs(i.w.xz-AM_Room.xy)<AM_Room.zw)&&abs(i.w.y-AM_Ceiling+2)<2.06;
    if(insideRoom){
        float2 offset=abs(i.w.xz-AM_Room.xy);
        float3 lamp=float3(AM_Room.z*.52-offset.x,AM_Ceiling-.24-i.w.y,-max(offset.y-2,0));
        float energy=.27+(.48+.13*AM_Night)/(1.+dot(lamp,lamp)*.134);
        c+=i.col.rgb*float3(1.,.844,.679)*energy*(.68+.21*n.y+.136*AM_Night);
    }
    #if !defined(FIRST_PERSON67)
    #if !defined(S67_TERRAIN)
    // Only the permanent barracks frame and its fittings carry this property.
    // Local coordinates keep the dry boundary on the rotated masonry.
    if(_CampDeck67.y>0.){
        float2 offset=abs(mul(unity_WorldToObject,float4(i.w,1.)).xz);
        float h=i.w.y-_CampDeck67.x;
        if(all(offset<_CampDeck67.zw)&&h>-.027&&h<2.*_CampDeck67.y+.016){
            insideRoom=true;
            float up=1.-frac(max(h,0.)/_CampDeck67.y);
            float falloff=1./(1.+up*up*1.5);
            c+=i.col.rgb*float3(1.,.799,.56)*(.13+.168*AM_Night)*falloff*(.81+.16*n.y);
        }
    }
    #endif
    if(!insideRoom&&n.y>.48&&AM_Wet>.001&&i.col.a>.9){
        float2 water=floor(i.w.xz*4)*.25;
        float thread=hash(floor(i.w.xz*17));
        float units=saturate(1-dist*.017);
        float pools=WetPatch67(water*.32+float2(61.4,83.7));
        float grit=hash(floor(water*1.51));
        float mask=.5+(pools-.5)*(.35+.32*units)+(.21*(grit-.5)+.09*(thread-.5))*units;
        float fresnel=pow(1-saturate(dot(n,view)),2.);
        float film=(.142+.41*smoothstep(.52,.74,mask))*AM_Wet;
        float3 mirror=lerp(AM_Haze,AM_Sky,saturate(view.y*1.66));
        #if !defined(STORM_XR)
        if(AM_RoadMirror>.5&&abs(i.w.y-.047)<.085&&dist<86){
            float4 worldClip=mul(AM_RoadVP,float4(i.w.x,.04,i.w.z,1));
            float2 uv=worldClip.xy/max(.0001,worldClip.w)*.5+.5;
            float2 border=min(uv,1-uv);
            float2 wave=(float2(thread,frac(thread*5.144))-.5)*float2(.004,.012)*(.43+.57*units);
            float3 reflected=tex2D(AM_Pavement,uv+wave).rgb;
            float valid=saturate(min(border.x,border.y)*21)*step(.0,worldClip.w)*saturate((86-dist)/26);
            mirror=lerp(mirror,reflected*(.86+.372*AM_Night),valid);
        }
        #endif
        c=lerp(c*(1-.26*AM_Wet),mirror,film*(.33+.67*fresnel));
        float glint=pow(saturate(dot(reflect(-view,n),_WorldSpaceLightPos0.xyz)),48);
        c+=AM_Sun*film*glint*.863;
        c+=AM_Rain*step(.986,frac(thread+floor(_Time.y*11)*.237))*units*.083;
    }
    #endif
    if(dist<66&&AM_Local>.145){
        float illumination=0,wetGlow=0;
        #if defined(STORM_XR)
        const int localCount=3;
        #else
        const int localCount=8;
        #endif
        [unroll]for(int k=0;k<localCount;k++){
            float3 d=AM_Pools[k].xyz-i.w;
            float sq=dot(d,d);
            float pool=saturate(1-sq*.0068)*step(sq,148.)*step(0,d.y)*step(AM_Pools[k].w,3400.);
            float3 l=d*rsqrt(max(sq,.0001));
            illumination+=max(0,dot(n,l))*pool*pool;
            wetGlow+=pool*pow(saturate(dot(reflect(-l,n),view)),13.)*AM_Wet;
        }
        float fade=AM_Local*saturate((66-dist)*.067);
        c+=float3(1,.69,.36)*fade*(illumination*(.202+i.col.rgb*.372)+.52*wetGlow);
        if(AM_Head.w>.5){
            float3 d=i.w-AM_Head.xyz;
            float depth=dot(d,AM_Forward.xyz);
            float span=abs(dot(d,float3(AM_Forward.z,0,-AM_Forward.x)));
            float fall=saturate(1.-abs(span-.68)/max(.016,.09+depth*.305));
            float ray=saturate(1.-abs(d.y+depth*.069)/max(.015,.117+depth*.186));
            float beam=fall*ray*saturate((24-depth)*.083)*saturate(depth*1.75);
            c+=beam*float3(.967,.921,.802)*fade*(.46+.33*AM_Wet)*(.441+1.092*i.col.rgb);
        }
    }
    if(dist<53){
        #if defined(STORM_XR)
        const int spotCount=2;
        #else
        const int spotCount=4;
        #endif
        [unroll]for(int k=0;k<spotCount;k++){
            float3 diff=FX_Spots[k].xyz-i.w;
            float sq=dot(diff,diff);
            float influence=saturate(1-sq/max(.0001,FX_Spots[k].w*FX_Spots[k].w));
            c+=FX_Hues[k].rgb*influence*influence*(.23+.72*saturate(dot(n,diff)*rsqrt(.001+sq)))*(.4+i.col.rgb);
        }
    }
    if(_Hand>.5)c=c*1.07+i.col.rgb*.09;
    #if !defined(FIRST_PERSON67)
    float fog=smoothstep(18,AM_Far,dist);
    float aerialView=smoothstep(18,107,_WorldSpaceCameraPos.y);
    float mist=saturate(lerp(fog*.91+dist*.00027,smoothstep(42,610,dist)*.811+dist*.00031+AM_Mist*.63,aerialView));
    #if defined(VOXEL_TILE)
    float skyline=smoothstep(7.,58.,i.w.y);
    float aerial=lerp(.20,.93,smoothstep(125.,670.,dist))+AM_Mist;
    mist=lerp(mist,min(mist,aerial),skyline*.84);
    #endif
    if(i.col.a>.946&&i.col.a<.975){
        float falloff=smoothstep(104,790,dist);
        mist=lerp(.313+.621*falloff,1,saturate(AM_Mist*1.03+smoothstep(786,896,dist)));
    }
    c=lerp(c,AM_Haze,mist);
    if(_Portrait<.5)c=Atmosphere67(c,view,dist,AM_Haze);
    #endif
    return float4(c,1);
 }
