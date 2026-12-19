// Hard geometric trimming on the LOCAL lower body only. Retained fragments stay
// opaque and retain normal world depth; do not bring legs in front of scenery.
float _LowerBody67;
float4 _PersonalFloor67;
void LowerBodyContour67(float3 world){
    if(_LowerBody67<.5)return;
    float3 eye=_WorldSpaceCameraPos-world;
    clip(dot(_PersonalFloor67,float4(world,1)));
    clip(min(eye.y-.115,dot(eye,eye)-.165*.165));
}
