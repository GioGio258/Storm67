Shader "Storm67/RoundRibbon"
{
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
 ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct Input { float4 vertex:POSITION; fixed4 tone:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct Output { float4 pos:SV_POSITION; fixed4 tone:COLOR; float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
 Output vert(Input i) {
    Output o; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(i.vertex);o.tone=i.tone;o.uv=i.uv;return o;
 }
 fixed4 frag(Output i):SV_Target {
    // Softer edges, warm coloured core, no additive bloom or illuminated scenery.
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    fixed center=1-abs(i.uv.y*2-1);
    return fixed4(lerp(i.tone.rgb*.66,i.tone.rgb,center),i.tone.a*smoothstep(.025,.82,center));
 }
 ENDCG
 }
 }
}
