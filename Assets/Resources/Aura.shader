Shader "Storm67/Aura"
{
 Properties { _Tint ("Tint",Color)=(1,1,1,1) }
 SubShader {
  Tags { "Queue"="Transparent+15" "RenderType"="Transparent" }
  Blend SrcAlpha One
  ZWrite Off
  Cull Off
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
 #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   float4 _Tint;
   struct Out {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 col:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
   Out vert(appdata_full v){
     Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.pos=UnityObjectToClipPos(v.vertex);o.uv=v.texcoord.xy/v.texcoord.zw-.5;o.col=v.color*_Tint;return o;
   }
   fixed4 frag(Out i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
     float d=length(i.uv);
     return float4(i.col.rgb,i.col.a*pow(saturate(1.-d*2),3.7));
   }
   ENDCG
  }
 }
}
