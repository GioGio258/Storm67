Shader "Storm67/LocalArms" {
 Properties {
    _MainTex ("Surface",2D)="white" {}
    _NormalTex ("Detail",2D)="bump" {}
    _Cut ("Alpha",Float)=0
    _Detail ("Normal map",Float)=0
    _LowerBody67 ("Local legs only",Float)=0
    _View ("View model",Float)=0
    _Color ("Tint",Color)=(1,1,1,1)
 }
 SubShader {
    Tags { "Queue"="Geometry+475" "RenderType"="Opaque" }
    Cull Off ZWrite On
    Pass {
        Tags { "LightMode"="ForwardBase" }
        CGPROGRAM
        #include "UnityCG.cginc"
        #include "Lighting.cginc"
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile_instancing
        sampler2D _MainTex,_NormalTex;
        #include "BodyContour67.cginc"
        float _Cut,_Detail,_View,_ScopeRadius67,_AimScale67;
        fixed4 _Color;
        struct Input67 {float4 p:POSITION; float3 n:NORMAL; float4 t:TANGENT; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
        struct Vary67 {float4 p:SV_POSITION; float2 uv:TEXCOORD0; float3 n:TEXCOORD1; float4 t:TEXCOORD2; float3 eye:TEXCOORD3; float3 world:TEXCOORD4;};
        Vary67 vert(Input67 v) {
            UNITY_SETUP_INSTANCE_ID(v);
            Vary67 o;
            o.p=UnityObjectToClipPos(v.p);
            if(_View>.5){
                // Fixed vertical projection for hands. Magnify the world, not the optic housing.
                if(_View<1.5)o.p.xy*=(1.46*(1+_AimScale67))/abs(UNITY_MATRIX_P._m11);
                #if defined(UNITY_REVERSED_Z)
                o.p.z=lerp(o.p.w,o.p.z,.042);
                #else
                o.p.z=lerp(UNITY_NEAR_CLIP_VALUE*o.p.w,o.p.z,.042);
                #endif
            }
            o.uv=v.uv;o.n=UnityObjectToWorldNormal(v.n);
            o.t=float4(mul((float3x3)unity_ObjectToWorld,v.t.xyz),v.t.w*unity_WorldTransformParams.w);
            o.world=mul(unity_ObjectToWorld,v.p).xyz;o.eye=_WorldSpaceCameraPos-o.world;return o;
        }
        fixed4 frag(Vary67 i):SV_Target {
            LowerBodyContour67(i.world);
            if(_View>1.5)clip(dot(i.eye,UNITY_MATRIX_V[2].xyz)-.105);
            // Simulate the clear exit pupil of a magnified sight instead of looking down a hollow tube.
            if(_View>.5 && _ScopeRadius67>.0001){
                float2 offset=(i.p.xy-.5*_ScreenParams.xy)/_ScreenParams.y;
                clip(dot(offset,offset)-_ScopeRadius67*_ScopeRadius67);
            }
            float4 base=tex2D(_MainTex,i.uv)*_Color;
            clip(base.a-_Cut);
            float3 n=normalize(i.n);
            if(_Detail>.5 && dot(i.t.xyz,i.t.xyz)>.0001){
                float2 xy=tex2D(_NormalTex,i.uv).rg*2-1;
                float3 t=normalize(i.t.xyz);
                n=normalize(n+.58*(xy.x*t+xy.y*cross(n,t)*i.t.w));
            }
            float3 v=normalize(i.eye);
            float3 light=normalize(_WorldSpaceLightPos0.xyz+float3(.08,.42,-.12));
            float diff=saturate(dot(light,n));
            float rim=pow(1-saturate(abs(dot(v,n))),3);
            float spec=pow(saturate(dot(n,normalize(light+v))),24);
            float3 shade=float3(.56,.6,.66)+diff*min(_LightColor0.rgb,1.2)*.73;
            return float4(base.rgb*shade+(.038*rim+.088*spec),1);
        }
        ENDCG
    }
 }
}
