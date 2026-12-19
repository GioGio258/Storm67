Shader "Storm67/CampGlass" {
 SubShader {
  Tags { "Queue"="Transparent-10" "RenderType"="Transparent" }
  Blend SrcAlpha OneMinusSrcAlpha
  Cull Off ZWrite Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   struct Out {
      float4 position:SV_POSITION;
      float3 world:TEXCOORD0;
      float3 normal:TEXCOORD1;
      float2 uv:TEXCOORD2;
      UNITY_VERTEX_OUTPUT_STEREO
   };
   float3 AM_Sky, AM_Sun, AM_Haze;
   float AM_Night;
   Out vert(appdata_full v) {
      Out o;
      UNITY_SETUP_INSTANCE_ID(v);
      UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
      o.position=UnityObjectToClipPos(v.vertex);
      o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
      o.normal=UnityObjectToWorldNormal(v.normal);
      o.uv=v.texcoord.xy;
      return o;
   }
   fixed4 frag(Out i):SV_Target {
      UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
      float3 eye=normalize(_WorldSpaceCameraPos-i.world);
      float3 n=normalize(i.normal);
      float3 r=reflect(-eye,n);
      float side=dot(n,eye);
      float edge=pow(saturate(1.-abs(side)),3.);
      float sun=pow(saturate(dot(r,_WorldSpaceLightPos0.xyz)),48.);
      float3 tint=lerp(AM_Haze,AM_Sky,saturate(.33+1.7*r.y));
      float2 tile=floor(i.uv*20.);
      float band=step(.884,frac((tile.x+.5*tile.y)*.037));
      float outside=step(0.,side);
      float3 colour=tint*float3(.51,.79,.95)+float3(.056,.117,.14)+AM_Sun*sun*.57;
      colour=lerp(colour,float3(.98,.705,.398),.54*AM_Night*outside);
      return float4(colour,saturate(.18+.22*outside+.43*edge+.074*band+.21*sun));
   }
   ENDCG
  }
 }
}
