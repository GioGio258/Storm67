Shader "Storm67/Display"
{
    SubShader {
        Tags { "Queue"="Geometry-10" "RenderType"="Opaque" }
        Pass {
            ZWrite On Cull Back
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
 #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct View {float4 pos:SV_POSITION;float4 screen:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };
            View vert(appdata_base input){
                View o; UNITY_SETUP_INSTANCE_ID(input); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(input.vertex);
                o.screen=ComputeScreenPos(o.pos);
                return o;
            }
            float4 frag(View i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv=i.screen.xy/i.screen.w-.5;
                uv.x*=_ScreenParams.x/_ScreenParams.y;
                float px=1/_ScreenParams.y;
                float2 p=uv+float2(-.015,-.012);
                float lamp=exp2(-dot(p*float2(2.24,2.88),p*float2(2.24,2.88)));
                float2 key=(p-float2(-.31,.27))*float2(2.1,4.52);
                float2 warm=(p-float2(.56,-.11))*float2(3.43,2.41);
                float3 c=float3(.027,.074,.112)+float3(.144,.222,.251)*lamp;
                c+=float3(.042,.073,.064)*exp2(-dot(key,key));
                c+=float3(.082,.043,.012)*exp2(-dot(warm,warm));
                float2 g=abs(frac(uv*16+.5)-.5)/16;
                float grid=1-smoothstep(.05*px,1.15*px,min(g.x,g.y));
                float2 h=abs(frac(uv*4+.5)-.5)*.25;
                float ticks=(1-smoothstep(.25*px,1.1*px,min(h.x,h.y)))*(1-smoothstep(.004,.006,max(h.x,h.y)));
                c+=float3(.49,.81,.94)*(grid*.037+ticks*.132);
                float2 shadow=(uv-float2(.016,-.242))*float2(3.64,38.2);
                c*=1-.49*exp2(-dot(shadow,shadow));
                float grain=frac(52.982*frac(dot(floor(i.pos.xy),float2(.06711056,.00583715))));
                c+=(grain-.5)/133.;
                return float4(c,1);
            }
            ENDCG
        }
    }
}
