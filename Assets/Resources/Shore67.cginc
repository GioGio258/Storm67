// Original Storm67 terrain styling. World-units give the same brick size at
// any tile/LOD boundary. V67 contributes layout and paint masks, not texture art.
float _Island;

float SoilHash67(float2 id){
    float3 v=frac(float3(id.x,id.y,id.x)*float3(.1031,.11369,.13787));
    v+=dot(v,v.yzx+23.17);
    return frac((v.x+v.y)*v.z);
}
float SoilPatch67(float2 p){
    float2 b=floor(p),q=frac(p);q=q*q*(3.-2.*q);
    return lerp(lerp(SoilHash67(b),SoilHash67(b+float2(1,0)),q.x),
                lerp(SoilHash67(b+float2(0,1)),SoilHash67(b+1.),q.x),q.y);
}
float SoilDetail67(float2 q){
    float footprint=max(max(length(ddx(q)),length(ddy(q))),.0005);
    return 1.-smoothstep(.19,.81,footprint);
}
// Brick joints and bevels soften smoothly with the pixel footprint, so crisp
// near-field joints do not become moving noise from a vehicle or aircraft.
float SoilJoints67(float2 q,float gap,out float ridge,out float2 face,out float unit){
    float lod=SoilDetail67(q);
    q.x+=.5*fmod(abs(floor(q.y)),2.);
    float2 f=frac(q),axis=min(f,1.-f);
    float edge=min(axis.x,axis.y),aa=max(.0017,fwidth(edge)*.45);
    float seam=(1.-smoothstep(gap-aa,gap+aa,edge))*lod;
    ridge=(smoothstep(gap,gap+.05,edge)-smoothstep(gap+.05,gap+.112,edge))*lod;
    float2 side=f<.5?float2(-1,-1):float2(1,1);
    face=(axis.x<axis.y?float2(side.x,0):float2(0,side.y))*ridge;
    unit=(SoilHash67(floor(q))-.5)*lod;
    return seam;
}
float SoilChip67(float2 q,float salt,float cut,out float centre){
    float2 k=floor(q),f=frac(q);
    float a=SoilHash67(k+salt);
    float2 midpoint=.25+float2(SoilHash67(k+13.7),SoilHash67(k+31.2))*.5;
    float2 delta=abs(f-midpoint);
    float edge=max(delta.x,delta.y);
    float aa=max(.006,fwidth(edge)*.45);
    centre=a;
    return (1.-smoothstep(.13-aa,.22+aa,edge))*step(cut,a)*SoilDetail67(q);
}
float3 LandColour(float3 ground,float height,float2 p,inout float3 normal,float4 map,
                  float damage,float3 view,float range,float shadow,out float3 spec){
    float island=_Island;
    float dryPattern=SoilPatch67(p*.047+4.7);
    float broad=SoilPatch67(p*.119+13.6);
    float tide=island*(1.-smoothstep(-3.24,-1.03,height+.46*(dryPattern-.5)));
    float tideWet=island*(1.-smoothstep(-3.53,-2.44,height+.29*(broad-.5)));
    float rock=saturate((1-normal.y)*1.77+smoothstep(.61,.85,broad)*.46-.14*tide);
    float green=smoothstep(-.038,.13,ground.g-ground.r+.17*(dryPattern-.5))*(1.-tide)*(1.-rock*.78);
    float tarmac=smoothstep(.055,.42,map.r+.075*(broad-.5));
    float shoulders=4.*tarmac*(1.-tarmac);
    float cityPlaza=(1-island)*(1-tarmac)*smoothstep(.347,.65,dot(ground,float3(.25,.66,.09)))*
        smoothstep(.75,.96,normal.y)*(1.-smoothstep(.28,.64,green));
    float grainTone,pitTone;
    float shell=SoilChip67(p*6.5,17.2,.665,grainTone);
    float loose=SoilChip67(p*3.8,48.3,.57,pitTone);
    float fine=SoilDetail67(p*13.)*(SoilHash67(floor(p*13.))-.5);
    float2 block=SoilDetail67(p*4.)*float2(SoilHash67(floor(p*4.))-.5,SoilHash67(floor(p*4.)+17.1)-.5);
    float3 sand=lerp(float3(.49,.372,.248),float3(.78,.667,.465),.25+.71*tide+.16*(dryPattern-.5));
    sand*=1.+.23*block.x+.15*fine;
    sand+=shell*float3(.17,.166,.136);
    sand=lerp(sand,sand*float3(.65,.73,.77),tideWet*.8);
    float3 lawn=lerp(float3(.205,.293,.132),float3(.365,.463,.206),broad);
    lawn*=1.+.30*block.y+.14*fine;
    lawn+=.070*loose*float3(.72,.48,.18);
    float3 stone=lerp(float3(.345,.321,.288),float3(.55,.506,.429),dryPattern);
    stone*=1.+.28*block.x+.22*loose*(pitTone-.25);
    float3 dirt=lerp(lerp(sand,lawn,green),stone,saturate(rock+shoulders*.22));
    float bevel,chip;float2 direction;
    float2 q=float2(.7071*(p.x-p.y),.7071*(p.x+p.y))*float2(1.53,2.18);
    float seam=SoilJoints67(q,.038,bevel,direction,chip);
    float3 blocks=lerp(float3(.51,.463,.406),float3(.766,.696,.601),dryPattern);
    blocks*=1.+chip*.18+fine*.09+bevel*.15-seam*.31;
    float3 road=lerp(float3(.247,.262,.278),float3(.347,.333,.294),island);
    road*=.91+.16*broad+.20*block.x+.15*fine+.23*shell*(grainTone-.22);
    float rut=smoothstep(.69,.96,map.r);
    road*=1-rut*(.064+.035*dryPattern);
    float paint=saturate(1.40*max(map.b,map.g));
    float3 stripe=lerp(float3(.861,.855,.781),float3(.961,.661,.232),saturate(map.b*1.45));
    road=lerp(road,stripe*(1+.066*block.x+.118*fine),paint*(1-.22*loose));
    float3 material=lerp(lerp(dirt,blocks,cityPlaza),road,tarmac);
    float3 disturbed=lerp(float3(.288,.211,.145),float3(.18,.172,.168),tarmac)*(1.+.34*block.y+.22*loose);
    material=lerp(material,disturbed,smoothstep(.015,.82,damage));
    material*=.75+.25*map.a;
    float near=1.-smoothstep(22.,86.,range);
    float2 textureSlope=lerp(float2(block.x,block.y)*.105,direction*.18,cityPlaza)*(1.-tarmac)+
        float2(fine*1.81,chip*.54)*tarmac*.036;
    normal=normalize(normal+float3(textureSlope.x,0,textureSlope.y)*near);
    float wet=saturate(.58*tideWet+.10*tarmac+AM_Wet*(.12+.21*tarmac));
    float3 halfLight=normalize(view+_WorldSpaceLightPos0.xyz);
    float glint=pow(saturate(dot(normal,halfLight)),lerp(32.,88.,wet));
    float angle=pow(1.-saturate(dot(view,normal)),3.8);
    spec=wet*(AM_Sun*glint*shadow*.32+AM_Haze*angle*.182);
    return material;
}
