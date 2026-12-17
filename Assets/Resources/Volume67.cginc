#ifndef STORM67_VOLUME_INCLUDED
#define STORM67_VOLUME_INCLUDED

// Light-weight height volume. Integrate density along the rendered ray, not
// as a uniform veil; opaque geometry naturally ends the integration. The
// same world space function works in both eyes without a depth prepass.
float4 AM_Volume67; // air density, layer height, detail, Wake ocean enabled
float AM_SeaLine67;
float3 AM_Scatter67;
float Layer67(float y) {
    return exp2(-max(0,y-AM_Volume67.y)*.196);
}
float3 Atmosphere67(float3 scene,float3 view,float lengthToSurface,float3 haze){
    float3 eye=_WorldSpaceCameraPos;
    if(AM_Volume67.w>.5 && eye.y<AM_SeaLine67-.025){
        float rise=-view.y;
        float waterDepth=AM_SeaLine67-eye.y;
        float metres=min(lengthToSurface,rise>.001?waterDepth/rise:lengthToSurface);
        float t=1-exp2(-metres*.126);
        float3 water=lerp(float3(.085,.327,.36),float3(.027,.152,.23),saturate(waterDepth*.13));
        return lerp(scene*lerp(float3(.66,.88,.91),float3(.49,.75,.83),t),water,t);
    }
    if(AM_Volume67.x<=0 || lengthToSurface<1)return scene;
    float distance=min(lengthToSurface,186.);
    float3 span=-view*distance;
    float3 mid=eye+span*.5;
    float density=(Layer67(eye.y)+4*Layer67(mid.y)+Layer67(eye.y+span.y))*(1./6.);
    // Broad advecting banks; the desktop fine preset adds a second band.
    density*=.84+.24*sin(dot(mid.xz,float2(.037,.022))-_Time.y*.12);
    #if !defined(STORM_XR)
    if(AM_Volume67.z>1.5)
        density*=.87+.23*sin(dot(mid.xz,float2(-.048,.031))+mid.y*.096+_Time.y*.086);
    #endif
    float transmittance=exp2(-AM_Volume67.x*density*max(0,distance-1.8)*1.442695);
    float directional=saturate(dot(-view,AM_Scatter67));
    float3 tint=haze*(.93+.21*directional*directional);
    return lerp(tint,scene,transmittance);
}
#endif
