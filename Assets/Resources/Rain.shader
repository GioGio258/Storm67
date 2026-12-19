Shader "Storm67/Rain" {
 SubShader {
 Tags { "Queue"="Transparent" "RenderType"="Transparent" }
 Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct Out {float4 pos:SV_POSITION; fixed4 tint:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
 float3 AM_Ambient;
 float AM_WaterY, _CampRain67;
 float4 _CampRoof67[6];
 Out vert(appdata_full v) {
    Out o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.pos=UnityObjectToClipPos(v.vertex);
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    float d=distance(p,_WorldSpaceCameraPos);
    float visible=saturate(d-.64)*saturate((23-d)*.12)*saturate((p.y-AM_WaterY)*4);
    if(_CampRain67>.5){
        [unroll] for(int j=0;j<3;j++){
            float4 a=_CampRoof67[2*j], b=_CampRoof67[2*j+1];
            float2 delta=p.xz-a.xy;
            float2 local=float2(dot(delta,float2(a.z,-a.w)),dot(delta,a.wz));
            if(all(abs(local)<b.xy)&&p.y>b.z&&p.y<b.w)visible=0;
        }
    }
    o.tint=float4(.27+.796*AM_Ambient,.37*visible);return o;
 }
 fixed4 frag(Out i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);return i.tint;}
 ENDCG
 }
 }
}
