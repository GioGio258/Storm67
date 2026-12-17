Shader "Storm67/Sky"
{
 SubShader {
 Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
 Cull Off ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma multi_compile __ STORM_XR
 #include "UnityCG.cginc"
 #include "Volume67.cginc"
 float3 AM_Sky, AM_Haze, AM_SunDir;
 float AM_Night, AM_Dusk, AM_Rain,AM_Mist,AM_Flash;
 struct Out {float4 pos:SV_POSITION;float3 dir:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
 Out vert(appdata_base v){Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.pos=UnityObjectToClipPos(v.vertex);o.dir=v.vertex.xyz;return o;}
 float rnd(float2 p){
    float3 r=frac(p.xyx*float3(.1031,.103,.0973));
    r+=dot(r,r.yzx+33.33);
    return frac((r.x+r.y)*r.z);
 }
 float noise(float2 p){
    float2 o=floor(p);float2 u=frac(p);u=u*u*(3-2*u);
    return lerp(lerp(rnd(o),rnd(o+float2(1,0)),u.x),lerp(rnd(o+float2(0,1)),rnd(o+1),u.x),u.y);
 }
 float4 frag(Out i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 d=normalize(i.dir);
    float t=saturate(pow(max(.00001,d.y)*1.46,.58));
    float3 c=lerp(AM_Haze,AM_Sky,t);
    c+=AM_Dusk*float3(.088,.001,.038)*sin(t*3.14159);
    float a=saturate(dot(d,normalize(AM_SunDir)));
    float3 sunCol=lerp(float3(1,.75,.49),float3(.4,.69,1),AM_Night);
    c+=sunCol*(.24*pow(a,8)+.39*pow(a,180))*(1-.64*AM_Night);
    float2 st=floor(d.xz/(abs(d.y)+.41)*470.);
    float star=step(.9986,rnd(st))*saturate(d.y*3);
    c+=star*AM_Night*(.55+.45*sin(_Time.y*2+st.x*.154));
    float2 uv=d.xz/max(.015,d.y)*2.21;
    float2 v=floor(uv*16.)/16.+_Time.y*float2(.0097,.007);
    #if defined(STORM_XR)
    float f=noise(v*.49)*.655+noise(v*1.65)*.345;
    #else
    float f=noise(v*.49)*.6+noise(v*1.65)*.32+noise(v*3.7)*.08;
    #endif
    float cloud=(smoothstep(.543,.59,f)*.21+smoothstep(.595,.629,f)*.416+smoothstep(.632,.693,f)*.174)*saturate((d.y-.018)*4.);
    c=lerp(c,lerp(lerp(float3(1,.976,.93),float3(1,.783,.679),AM_Dusk),float3(.16,.211,.366),AM_Night),cloud);
    float disc=smoothstep(.99842,.99865,a);
    c=lerp(c,lerp(float3(1,.999,.838),float3(.81,.928,1),AM_Night),disc*(1-cloud*.51));
    float grey=saturate(AM_Rain+AM_Mist*.81);
    float3 storm=lerp(AM_Haze,AM_Sky,saturate(t*1.183));
    // The projected cloud coordinates approach a pole on the horizon.
    // Fade their contrast into the same mist bank as the water and terrain.
    float bank=smoothstep(.025,.24,d.y);
    storm*=lerp(1.,.825+.263*f+.082*smoothstep(.47,.55,f),bank);
    c=lerp(c,storm,grey*.964);
    return float4(Atmosphere67(c,-d,170.,AM_Haze),1);
 }
 ENDCG
 }
 }
}
