Shader "Storm67/Motes"
{
 SubShader {
  Tags { "Queue"="Geometry+4" "RenderType"="Opaque" }
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
 #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   float3 AM_Ambient;
   struct App {float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Out {float4 pos:SV_POSITION;float4 col:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
   Out vert(App v){
      Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.pos=UnityObjectToClipPos(v.vertex);
      float3 face=UnityObjectToWorldNormal(v.normal);
      o.col=float4(v.color.rgb*(.82+.27*face.y+.118*face.x)*(.38+.74*AM_Ambient),1);
      return o;
   }
   fixed4 frag(Out i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);return i.col;}
   ENDCG
  }
 }
}
