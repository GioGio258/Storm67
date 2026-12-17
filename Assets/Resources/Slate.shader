Shader "Storm67/Slate"
{
 Properties { _A("Regular",2D)="white"{} _B("Bold",2D)="white"{} _C("Head",2D)="white"{} _Chart("Chart",2D)="white"{} }
 SubShader {
 Tags { "Queue"="Overlay" }
 ZTest Always ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {
 CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma target 3.0
 #include "UnityCG.cginc"
 sampler2D _A,_B,_C,_Chart;
 float4 _Extent;
 struct Input { float4 vertex:POSITION; float3 uv:TEXCOORD0; float4 c:COLOR; };
 struct Out {float4 pos:SV_POSITION;float3 uv:TEXCOORD0;float4 c:COLOR;};
 Out vert(Input i){ Out o; o.pos=float4(i.vertex.x*_Extent.x-1,i.vertex.y*_Extent.y-1,.5,1);o.uv=i.uv;o.c=i.c;return o; }
 fixed4 frag(Out i):SV_Target{
    float4 c=i.c;
    if(i.uv.z>3.5)c*=tex2D(_Chart,i.uv.xy);
    else if(i.uv.z>2.5)c.a*=tex2D(_C,i.uv.xy).a;
    else if(i.uv.z>1.5)c.a*=tex2D(_B,i.uv.xy).a;
    else if(i.uv.z>.5)c.a*=tex2D(_A,i.uv.xy).a;
    return c;
 }
 ENDCG
 }
 }
}
