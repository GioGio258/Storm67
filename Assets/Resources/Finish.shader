Shader "Storm67/Finish"
{
 Properties{ _MainTex("Scene",2D)="white"{} }
 SubShader {
 Cull Off ZWrite Off ZTest Always
 CGINCLUDE
 #include "UnityCG.cginc"
 sampler2D _MainTex,_Light;
 UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
 float4 _MainTex_TexelSize,_Step,_Frustum;
 float AM_Night,AM_Dusk,AM_Look;
 float3 glow(float2 uv){
    float3 rgb=tex2D(_MainTex,uv).rgb;
    float value=max(rgb.r,max(rgb.g,rgb.b));
    return rgb*smoothstep(lerp(.83,.58,AM_Night),.986,value);
 }
 float4 prefilter(v2f_img i):SV_Target{
    float2 d=_MainTex_TexelSize.xy*.76;
    float3 c=glow(i.uv+d)+glow(i.uv-d)+glow(i.uv+float2(d.x,-d.y))+glow(i.uv+float2(-d.x,d.y));
    return float4(.25*c,1);
 }
 float4 blur(v2f_img i):SV_Target{
    float2 d=_Step.xy*1.483;
    float3 c=tex2D(_MainTex,i.uv).rgb*.206;
    c+=.249*(tex2D(_MainTex,i.uv+1.409*d).rgb+tex2D(_MainTex,i.uv-1.409*d).rgb);
    c+=.117*(tex2D(_MainTex,i.uv+3.281*d).rgb+tex2D(_MainTex,i.uv-3.281*d).rgb);
    c+=.031*(tex2D(_MainTex,i.uv+5.137*d).rgb+tex2D(_MainTex,i.uv-5.137*d).rgb);
    return float4(c,1);
 }
 float3 pointAt(float2 uv){
    float z=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv));
    return float3((2*uv-1)*_Frustum.xy,1)*z;
 }
 float obscurance(float2 uv){
    float3 p=pointAt(uv);
    if(p.z>107)return 0;
    float2 px=1/_Frustum.zw;
    float3 l=p-pointAt(uv-float2(px.x,0));
    float3 r=pointAt(uv+float2(px.x,0))-p;
    float3 b=p-pointAt(uv-float2(0,px.y));
    float3 t=pointAt(uv+float2(0,px.y))-p;
    float3 norm=cross(abs(t.z)<abs(b.z)?t:b,abs(l.z)<abs(r.z)?l:r);
    norm*=rsqrt(max(1.e-19,dot(norm,norm)));
    float radius=clamp(p.z*.052,.38,1.63);
    float2 spread=min(.084,radius/(2*p.z*_Frustum.xy));
    float occ=0;
    float j=frac(52.982*.01*frac(dot(floor(uv*_Frustum.zw),float2(.454, .75488))));
    float2 dir=float2(sin(j*6.28),cos(j*6.28));
    [unroll]for(int k=0;k<12;k++){
        float f=(k+.5)/12;
        float3 v=pointAt(uv+dir*(spread*f+px*1.55))-p;
        float sq=dot(v,v)+.000001;
        float bias=.0028+p.z*.0005;
        occ+=max(0.,(dot(norm,v)-bias)*rsqrt(sq)-.058)*saturate(1.-sq/(radius*radius));
        dir=mul(float2x2(-.73737,-.67549,.67549,-.73737),dir);
    }
    return min(.379,occ*.101)*(1-smoothstep(56,107,p.z));
 }
 float luma(float3 c){return dot(c,float3(.299,.587,.114));}
 float3 lineAA(float2 uv){
    float2 d=abs(_MainTex_TexelSize.xy)*.67;
    float3 col=tex2D(_MainTex,uv).rgb;
    float m=luma(col);
    float nw=luma(tex2D(_MainTex,uv-d).rgb);
    float se=luma(tex2D(_MainTex,uv+d).rgb);
    float sw=luma(tex2D(_MainTex,uv+float2(-d.x,d.y)).rgb);
    float ne=luma(tex2D(_MainTex,uv+float2(d.x,-d.y)).rgb);
    float lo=min(m,min(min(nw,ne),min(sw,se))),hi=max(m,max(max(nw,ne),max(sw,se)));
    float2 along=float2(sw+se-nw-ne,nw+sw-ne-se);
    float f=1./(min(abs(along.x),abs(along.y))+max((nw+ne+sw+se)*.027,.0078));
    along=clamp(along*f,-4,4)*d;
    float3 narrow=.5*(tex2D(_MainTex,uv+along*.234).rgb+tex2D(_MainTex,uv-along*.234).rgb);
    float3 wide=.5*narrow+.25*(tex2D(_MainTex,uv+along*.55).rgb+tex2D(_MainTex,uv-along*.55).rgb);
    return lerp(col,(luma(wide)>hi||luma(wide)<lo)?narrow:wide,.755*smoothstep(.04,.186,hi-lo));
 }
 float4 finish(v2f_img i):SV_Target{
    float2 zUV=i.uv;
    #if UNITY_UV_STARTS_AT_TOP
    if(_MainTex_TexelSize.y<0)zUV.y=1-zUV.y;
    #endif
    float3 c=lineAA(i.uv);
    float occlusion=obscurance(zUV);
    c*=1-float3(.95,.97,.94)*occlusion;
    float3 bloom=tex2D(_Light,i.uv).rgb;
    c+=bloom*(.156+.397*AM_Night+.087*AM_Dusk)*(1.-.77*c);
    c=lerp(luma(c).xxx,c,1.085);
    c=(c-.41)*1.038+.412;
    float2 edge=2*i.uv-1;
    float corner=smoothstep(.21,1.97,dot(edge,edge));
    c*=1-.121*corner;
    c+=float3(.014,.019,.042)*saturate(1-c.r*1.8);
    if(AM_Look>.5){
        float brightness=luma(c);
        if(AM_Look<1.5)c=lerp(c,float3(1.09,1,.82)*c+float3(.029,.006,.056),.79);
        else if(AM_Look<2.5)c=lerp(c,float3(.82,1.,1.074)*c+float3(.018,.051,.035),saturate(1.21-brightness));
        else c=lerp(float3(.018,.028,.06),float3(1.09,1.045,.957),saturate(1.218*brightness-.107));
        c*=1-.146*corner;
    }
    return float4(saturate(c),1);
 }
 ENDCG
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment prefilter
 ENDCG
 }
 Pass {
 CGPROGRAM
 #pragma vertex vert_img
 #pragma fragment blur
 ENDCG
 }
 Pass {
 CGPROGRAM
 #pragma target 3.5
 #pragma vertex vert_img
 #pragma fragment finish
 ENDCG
 }
 }
}
