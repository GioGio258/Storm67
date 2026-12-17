Shader "Storm67/Cell"
{
 Properties { _Tint ("Tint",Color)=(1,1,1,1) _Ground ("Terrain",Float)=0 _Sectors ("Sector detail",2D)="white"{} _Hand ("Sleeve", Float)=0 _Portrait ("Lobby lights", Float)=0 }
 SubShader {
 Tags { "RenderType"="Opaque" }
 Pass {
 Tags { "LightMode"="ForwardBase" }
 CGPROGRAM
 #pragma target 3.0
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma multi_compile __ STORM_XR
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #include "Surface67.cginc"
 Out vert(In v) {
    Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.vertex);
    if(_Hand>.5){
        #if defined(UNITY_REVERSED_Z)
        o.pos.z=lerp(o.pos.w,o.pos.z,.016);
        #else
        o.pos.z=lerp(UNITY_NEAR_CLIP_VALUE*o.pos.w,o.pos.z,.016);
        #endif
    }
    o.w=mul(unity_ObjectToWorld,v.vertex).xyz;
    o.n=UnityObjectToWorldNormal(v.normal);
    o.col=v.color*_Tint;
    // Stylised reflective exterior panes become clear from the room side. Retain frames and physics.
    if(AM_Room.z>0 && (abs(v.color.a-.286)<.004||abs(v.color.a-.484)<.004)){
        if(all(abs(o.w.xz-AM_Room.xy)<AM_Room.zw))o.pos=float4(0,0,-1,1);
    }
    o.field=v.uv;
    TRANSFER_SHADOW(o)
    return o;
 }
 ENDCG
 }
 UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
