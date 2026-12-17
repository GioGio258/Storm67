Shader "Storm67/Windborne"
{
    Properties { _Grit ("Grain", 2D) = "gray" {} }
    SubShader {
        Tags { "Queue"="Transparent+12" "RenderType"="Transparent" "DisableBatching"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off Cull Off
        Pass {
        CGPROGRAM
        #pragma vertex vert
        #pragma fragment frag
 #pragma multi_compile_instancing
        #pragma target 3.0
        #include "UnityCG.cginc"
        sampler2D _Grit;
        float3 AM_Ambient,AM_Sun,AM_SunDir,AM_Haze;
        float AM_Far;
        float4 FX_Spots[4],FX_Hues[4];
        struct Draw { float4 clip:SV_POSITION; float4 uv:TEXCOORD0; float4 tint:COLOR; float3 light:TEXCOORD1; float fog:TEXCOORD2;  UNITY_VERTEX_OUTPUT_STEREO };
        Draw vert(appdata_full v){
            Draw o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.clip=UnityObjectToClipPos(v.vertex);
            o.uv=v.texcoord;
            o.tint=v.color;
            float3 pos=mul(unity_ObjectToWorld,v.vertex).xyz;
            float3 light=0;
            [unroll] for (int n=0;n<4;n++){
                float3 d=pos-FX_Spots[n].xyz;
                float f=saturate(1-dot(d,d)/max(.001,FX_Spots[n].w*FX_Spots[n].w*2.6));
                light+=FX_Hues[n].rgb*f*f;
            }
            o.light=light*1.31;
            o.fog=saturate(length(pos-_WorldSpaceCameraPos)/max(1,AM_Far));
            return o;
        }
        fixed4 frag(Draw i):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
            // Snapped density samples keep a fine block edge as the body rolls apart.
            float2 p=(floor(i.uv.xy*19)+.5)/19;
            float2 seed=i.uv.z*float2(.253,.676);
            float t=i.uv.w;
            float4 n=tex2D(_Grit,seed+p*.055+float2(.026*t,-.086*t));
            float4 fine=tex2D(_Grit,seed+p*.159+float2(.07*t,.083*t));
            float2 q=p+.26*(n.rg-.5)+.095*(fine.rg-.5);
            float d=dot(q,q);
            float body=saturate(1.14-d*1.59+.39*(n.b-.5)+.31*(fine.b-.5));
            float alpha=body*i.tint.a*(.73+.35*n.a+.11*fine.a);
            float3 facing=normalize(float3(q,sqrt(saturate(1-d))+.02));
            float3 sun=mul((float3x3)UNITY_MATRIX_V,AM_SunDir);
            float lit=saturate(.51+.42*dot(facing,sun)+.28*(n.a-.5));
            float3 color=i.tint.rgb*(AM_Ambient*.88+AM_Sun*(.23+.75*lit)+i.light);
            color*=.8+.21*n.b+.14*fine.g+.12*lit;
            color=lerp(color,AM_Haze,.91*i.fog*i.fog);
            return float4(color,saturate(alpha));
        }
        ENDCG
        }
    }
}
