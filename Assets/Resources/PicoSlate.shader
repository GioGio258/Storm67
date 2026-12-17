Shader "Storm67/PicoSlate"
{
 Properties { _A("Regular",2D)="white"{} _B("Bold",2D)="white"{} _C("Head",2D)="white"{} _Chart("Chart",2D)="white"{} _FrontMask("Front mask",2D)="white"{} }
 SubShader {
 Tags { "Queue"="Overlay" "DisableBatching"="True" }
 ZTest Always ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #pragma target 3.5
 #include "UnityCG.cginc"
 sampler2D _A,_B,_C,_Chart,_FrontMask;
 float4 _Front,_FrontScale;
 float4 _Extent;
 struct Input { float4 vertex:POSITION; float3 uv:TEXCOORD0; float4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
 struct Out {float4 pos:SV_POSITION;float3 uv:TEXCOORD0;float4 c:COLOR; UNITY_VERTEX_OUTPUT_STEREO };
 Out vert(Input i){ Out o;
   UNITY_SETUP_INSTANCE_ID(i);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
   float3 p=float3(i.vertex.x*_Extent.x-.5,.5-i.vertex.y*_Extent.y,0);
   o.pos=UnityObjectToClipPos(p);o.uv=i.uv;o.c=i.c;return o; }
 fixed4 frag(Out i):SV_Target{
    float4 c=i.c;
    if(i.uv.z>3.5){
        c*=tex2D(_Chart,i.uv.xy);
        if(_Front.w>.5 && i.uv.y<=.5){
            float2 land=(i.uv.xy*float2(1,2)-.5)*(_FrontScale.zw*.5);
            float2 cell=floor(land*.5+.5)+floor(_Front.yz*.5);
            float2 st=(clamp(cell,1,_Front.yz-2)+.5)/_Front.yz;
            float2 masks=tex2D(_FrontMask,st).rg;
            float zone=_Front.x<.5?masks.r:masks.g;
            bool outside=any(abs(land)>_FrontScale.xy);
            if(outside || zone<.1){
                float ridge=step(fmod(floor(land.x*2)+floor(land.y*2)+_FrontScale.z+_FrontScale.w,32),3);
                c.rgb=lerp(c.rgb,lerp(float3(.024,.075,.122),float3(.263,.200,.255),ridge),.72);
            }else if(zone<.5)c.rgb=lerp(c.rgb,float3(.365,.871,.882),.86);
            else if(zone<.9)c.rgb=lerp(c.rgb,float3(.133,.424,.631),.29);
        }
    }
    else if(i.uv.z>2.5)c.a*=tex2D(_C,i.uv.xy).a;
    else if(i.uv.z>1.5)c.a*=tex2D(_B,i.uv.xy).a;
    else if(i.uv.z>.5)c.a*=tex2D(_A,i.uv.xy).a;
    return c;
 }
 ENDCG
 }
 }
}
