Shader "Storm67/Shore"
{
 Properties {
    _Ground ("Terrain", Float) = 1
    _Tint ("Tint",Color)=(1,1,1,1)
    _Sectors ("Sector detail",2D)="white"{}
    _Littoral ("Coral beach",2D)="gray"{}
    _Wild ("Meadow",2D)="gray"{}
    _Aggregate ("Rock",2D)="gray"{}
    _Paving ("Road",2D)="gray"{}
    _Weathering ("Wear",2D)="gray"{}
    _Island ("Atoll", Float)=0
 }
 SubShader {
 Tags { "RenderType"="Opaque" }
 Pass {
 Tags { "LightMode"="ForwardBase" }
 CGPROGRAM
 #pragma target 4.5
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma multi_compile __ STORM_XR
 #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
 #define S67_TERRAIN 1
 #include "Surface67.cginc"
 Out vert(In v){
     Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
     o.pos=UnityObjectToClipPos(v.vertex);
     o.w=mul(unity_ObjectToWorld,v.vertex).xyz;
     o.n=UnityObjectToWorldNormal(v.normal);
     o.col=v.color;
     o.field=float4(0,0,1,1);
     TRANSFER_SHADOW(o)
     return o;
 }
 ENDCG
 }
 UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
 }
}
