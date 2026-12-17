Shader "67/Reveal"
{
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" }
        Pass
        {
            Cull Back ZTest Always ZWrite Off Blend Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct Vertex { float4 vertex:POSITION; float3 normal:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Pixel { float4 pos:SV_POSITION; half3 rgb:COLOR0; UNITY_VERTEX_OUTPUT_STEREO };
            Pixel vert(Vertex v){
                Pixel o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex);
                float3 n=UnityObjectToWorldNormal(v.normal);
                float3 eye=normalize(WorldSpaceViewDir(v.vertex));
                float rim=pow(1-saturate(abs(dot(n,eye))),3);
                float lit=saturate(.48+.36*n.y+.15*n.z);
                o.rgb=lerp(half3(.83,.019,.061),half3(1,.149,.16),lit)+rim*half3(.1,.24,.15);
                return o;
            }
            fixed4 frag(Pixel i):SV_Target { return fixed4(i.rgb,1); }
            ENDCG
        }
    }
}
