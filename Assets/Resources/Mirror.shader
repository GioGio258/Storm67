Shader "Storm67/Mirror"
{
 Properties { _Tint ("Tint",Color)=(1,1,1,1) }
 SubShader {
 Tags { "RenderType"="Opaque" }
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #include "UnityCG.cginc"
 float3 AM_Haze,AM_Ambient,AM_Sun,AM_SunDir,AM_Sky;
 float AM_Night, AM_Far, AM_Surface;
 fixed4 _Tint;
 struct Out {float4 pos:SV_POSITION;float4 col:COLOR;float2 band:TEXCOORD0;};
 Out vert(appdata_full v) {
    Out o;o.pos=UnityObjectToClipPos(v.vertex);
    float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
    float3 n=UnityObjectToWorldNormal(v.normal);
    float4 c=v.color*_Tint;
    float3 color=c.rgb*(AM_Ambient*(.78+.22*n.y-.065*n.x+.054*n.z)+AM_Sun*saturate(dot(n,AM_SunDir)));
    if(c.a<.22)color=c.rgb*1.17;
    else if(c.a<.43)color=lerp(color,float3(1,.74,.34),AM_Night);
    else if(c.a<.8)color=lerp(color,AM_Sky,.28);
    o.col=float4(color,1);
    o.band=float2(w.y-AM_Surface+.012,distance(_WorldSpaceCameraPos,w));return o;
 }
 fixed4 frag(Out i):SV_Target{
    clip(i.band.x);
    return float4(lerp(i.col.rgb,AM_Haze,smoothstep(27,AM_Far*.8,i.band.y)*.9),1);
 }
 ENDCG
 }
 }
}
