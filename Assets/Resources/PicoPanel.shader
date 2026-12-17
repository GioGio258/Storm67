Shader "Storm67/PicoPanel"{
 Properties { _MainTex ("Video",2D)="black"{} }
 SubShader {
 Tags {"Queue"="Transparent" "DisableBatching"="True"}
 ZTest Always ZWrite Off Cull Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma target 3.5
 #include "UnityCG.cginc"
 sampler2D _MainTex;
 struct Input {float4 vertex:POSITION;float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct Out {float4 pos:SV_POSITION;float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
 Out vert(Input i){
    Out o;UNITY_SETUP_INSTANCE_ID(i);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(i.vertex);o.uv=i.uv;return o;
 }
 fixed4 frag(Out i):SV_Target{return tex2D(_MainTex,i.uv);}
 ENDCG
 }
 }
}
