Shader "Storm67/Energy"
{
 Properties { _Tint ("Tint",Color)=(1,1,1,1) }
 SubShader {
 Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
 Blend SrcAlpha OneMinusSrcAlpha
 ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 float4 _Tint;
 struct Out {float4 pos:SV_POSITION; float4 c:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
 Out vert(appdata_full v){
    Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.pos=UnityObjectToClipPos(v.vertex);
    float3 n=UnityObjectToWorldNormal(v.normal);
    o.c=v.color*_Tint;
    o.c.rgb*=.965+.062*n.y+.038*n.x;
    return o;
 }
 fixed4 frag(Out i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);return i.c;}
 ENDCG
 }
 }
}
