Shader "Storm67/FirstPersonOpaque"
{
 Properties {
    _Tint ("Tint",Color)=(1,1,1,1)
    _Hand ("Sleeve lighting", Float)=1
    _Portrait ("Lobby lighting", Float)=0
    _LowerBody67 ("Local legs only", Float)=0
    _Foreground ("Draw in front of scenery", Float)=1
 }
 SubShader {
 Tags { "Queue"="Geometry+480" "RenderType"="Opaque" }
 Cull Back ZWrite On ZTest LEqual Blend Off
 CGINCLUDE
 #include "UnityCG.cginc"
 float _Foreground;
 float4 ViewDepth67(float4 p) {
    // Keep the correct projection, and reserve the closest depth range for the
    // camera-mounted meshes. The world-space lower body uses unmodified depth.
    if (_Foreground>.5) {
        #if defined(UNITY_REVERSED_Z)
        p.z=lerp(p.w,p.z,.042);
        #else
        p.z=lerp(UNITY_NEAR_CLIP_VALUE*p.w,p.z,.042);
        #endif
    }
    return p;
 }
 ENDCG
 Pass {
 Tags { "LightMode"="ForwardBase" }
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma multi_compile_fwdbase nolightmap nodirlightmap novertexlight
 #define FIRST_PERSON67 1
 #include "Surface67.cginc"
 Out vert(In v) {
    Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=ViewDepth67(UnityObjectToClipPos(v.vertex));
    o.w=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.n=UnityObjectToWorldNormal(v.normal);
    // Vertex alpha is a surface tag (including reflective optics), not opacity.
    o.col=v.color*_Tint;
    o.field=v.uv;
    TRANSFER_SHADOW(o)
    return o;
 }
 ENDCG
 }
 Pass {
 Name "VIEWMODEL_DEPTH"
 Tags { "LightMode"="ShadowCaster" }
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vertDepth
 #pragma fragment fragDepth
 #pragma multi_compile_instancing
 struct DepthIn { float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct DepthOut { float4 pos:SV_POSITION; UNITY_VERTEX_OUTPUT_STEREO };
 DepthOut vertDepth(DepthIn v) {
    DepthOut o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=ViewDepth67(UnityObjectToClipPos(v.vertex));
    return o;
 }
 float4 fragDepth(DepthOut i):SV_Target { return 0; }
 ENDCG
 }
 }
}
