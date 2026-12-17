Shader "Storm67/Sea"
{
 Properties { _Close ("Close",Float)=0 _Coast ("Foam",2D)="black"{} _Cull ("Cull",Float)=2 }
 SubShader {
 Tags { "Queue"="Geometry" "RenderType"="Opaque" }
 Pass {
 Tags { "LightMode"="ForwardBase" }
 Cull [_Cull]
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma multi_compile __ STORM_XR
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #include "UnityCG.cginc"
 #include "AutoLight.cginc"
 #include "Volume67.cginc"
 float3 AM_Sky, AM_Haze, AM_SunDir,AM_Ambient;
 float AM_Night, AM_Far,_Close;
 sampler2D _Coast,AM_Bay;
 float AM_Mirror,AM_WaterY,AM_Rain,AM_Mist;
 float4x4 AM_MirrorVP;
 float4 AM_Waves[8];
 struct App {float4 vertex:POSITION;float2 anchor:TEXCOORD1;float3 normal:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct Out {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float height:TEXCOORD2;SHADOW_COORDS(3) UNITY_VERTEX_OUTPUT_STEREO };
 Out vert(App v){
    Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float2 p=v.anchor+float2(unity_ObjectToWorld._m03,unity_ObjectToWorld._m23);
    float t=_Time.y;
    float h=0;
    if(_Close>0.5){
        h=.036*sin(dot(p,float2(.8,2.4))+t*1.63)+.019*sin(dot(p,float2(4.4,-1.7))+t*2.7);
        [unroll]for(int k=0;k<8;k++){
            float r=distance(p,AM_Waves[k].xy);
            float age=t-AM_Waves[k].z;
            float b=r-age*4.8;
            h+=AM_Waves[k].w*sin(b*5)*saturate(1-abs(b)*.6)*saturate(1-age*.74);
        }
        h+=AM_Rain*.047*sin(dot(p,float2(.95,.412))+t*1.84);
        v.vertex.y+=h;
    }
    o.height=h;
    o.pos=UnityObjectToClipPos(v.vertex);
    o.w=mul(unity_ObjectToWorld,v.vertex).xyz;o.n=v.normal;
    TRANSFER_SHADOW(o)
    return o;
 }
 float hash(float2 p){float3 s=frac(p.xyx*float3(.1031,.103,.097));s+=dot(s,s.yzx+33.33);return frac((s.x+s.y)*s.z);}
 float4 frag(Out i,fixed face:VFACE):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    bool submerged=AM_Volume67.w>.5 && _WorldSpaceCameraPos.y<AM_SeaLine67-.025;
    if(face<0 && !submerged)discard;
    float3 delta=_WorldSpaceCameraPos-i.w;
    float dist=length(delta);
    float3 eye=delta/max(.0001,dist);
    float t=_Time.y;
    if(submerged){
        float dapples=.5+.5*sin(dot(i.w.xz,float2(.71,.95))+t*.8)*cos(dot(i.w.xz,float2(-.53,.46))-t*.6);
        float3 underside=lerp(float3(.094,.39,.45),float3(.245,.56,.58),step(.67,dapples));
        return float4(Atmosphere67(underside,eye,dist,AM_Haze),1);
    }
    float2 u=(floor(i.w.xz*16)+.5)/16;
    float pixels=length(fwidth(i.w.xz));
    float micro=1-smoothstep(.047,.23,pixels);
    float close=1-smoothstep(.27,1.56,pixels);
    float2 g=(floor(i.w.xz*2)+.5)/2;
    float f=lerp(.5,hash(u),micro)+.45*lerp(.5,hash(g),close);
    float coast=tex2D(_Coast,i.w.xz/1024+.5).r;
    float a=sin(g.y*4.12+g.x*2.147+t*1.854)+sin(g.x*2.129-g.y*3.07-t*2);
    a=a*close+sin(i.w.x*.71+i.w.z*.59+t*.73)*.21;
    float3 c=lerp(float3(.018,.301,.516),float3(.066,.82,.724),saturate(.41+coast*.63+f*.107+a*.069));
    float foam=smoothstep(.72,1.,coast+sin(t*3+g.x+g.y)*.038);
    c+=float3(.43,.64,.59)*foam*step(.542,f);
    float shade=SHADOW_ATTENUATION(i);
    c*=AM_Ambient*(.78+.22*shade)*(.784+.216*i.n.y);
    c+=micro*AM_Rain*step(.961,frac(f+floor(t*8)*.299))*.218;
    c=lerp(c,AM_Haze*.48,AM_Rain*.34);
    float3 r=reflect(-eye,normalize(float3(.079*a,1,(f-.72)*.249)));
    float3 reflection=lerp(AM_Haze,AM_Sky,saturate(r.y*2));
    float fresnel=pow(1-saturate(eye.y),3);
    #if !defined(STORM_XR)
    if(AM_Mirror>.5){
        float4 clipSpace=mul(AM_MirrorVP,float4(i.w.x,AM_WaterY,i.w.z,1));
        float2 uv=(clipSpace.xy/max(.0001,clipSpace.w))*.5+.5;
        float2 ripple=float2(f-.718,a*.75+f-.73)*(.0092+.012*saturate(eye.y*2));
        ripple.y+=i.height*.027;
        float2 border=min(uv,1-uv);
        float mask=saturate(min(border.x,border.y)*27)*step(.0,clipSpace.w);
        float3 rgb=tex2D(AM_Bay,uv+ripple).rgb;
        reflection=lerp(reflection,rgb*float3(.89,.966,1),mask);
    }
    #endif
    c=lerp(c,reflection,.17+.51*fresnel+.088*AM_Night);
    float sheen=pow(saturate(dot(r,AM_SunDir)),64.);
    c+=float3(.94,.77,.53)*sheen*shade*(.24+f*.42)*(1.-AM_Night*.79)*(1-.93*AM_Rain);
    c+=(step(1.66,a)*step(.89,f)*.32*shade*close+max(i.height-.045,0)*2.34)*AM_Ambient;
    c=lerp(c,AM_Haze,smoothstep(46,AM_Far*1.12,dist)*.91);
    c=Atmosphere67(c,eye,dist,AM_Haze);
    return float4(c,1);
 }
 ENDCG
 }
 }
}
