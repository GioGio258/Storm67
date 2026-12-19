// Execute the same scalar clip expressions as both first-person shader paths.
#include <algorithm>
#include <cassert>
#include <cmath>
#include <cstdio>
using std::min;
struct float3 {float x,y,z;};
float3 operator-(float3 a,float3 b){return {a.x-b.x,a.y-b.y,a.z-b.z};}
struct float4 {float x,y,z,w;float4()=default;float4(float3 a,float h):x(a.x),y(a.y),z(a.z),w(h){}};
float dot(float3 a,float3 b){return a.x*b.x+a.y*b.y+a.z*b.z;}
float dot(float4 a,float4 b){return a.x*b.x+a.y*b.y+a.z*b.z+a.w*b.w;}
float3 _WorldSpaceCameraPos;void clip(float x){if(x<0)throw 1;}
#include "../../Assets/Resources/BodyContour67.cginc"
bool visible(float3 p){try{LowerBodyContour67(p);return true;}catch(int){return false;}}
int main(){
 int tests=0;
 for(float eye:{1.10f,1.40f,1.65f})for(float slope:{-.26f,0.f,.26f})for(float offset:{0.f,3.f,14.f}){
    _WorldSpaceCameraPos={0,eye+offset,.03f};_PersonalFloor67=float4({0,1,-slope},-offset+.018f);
    _LowerBody67=1;
    for(float z:{-.34f,.17f,.39f}){
        assert(!visible({.15f,offset+slope*z-.08f,z})); // shoe below sloped floor
        assert(visible({.15f,offset+slope*z+.08f,z})); // shoe above floor
        assert(visible({-.15f,offset+.58f,z})); // visible knee, even crouched
        assert(!visible({0,offset+eye-.07f,z})); // geometry crossing the eye
        tests+=4;
    }
    _LowerBody67=0;assert(visible(_WorldSpaceCameraPos));tests++;
 }
 std::printf("PASS %d floor, near-eye, knee, boot and non-body cases\n",tests);
}
