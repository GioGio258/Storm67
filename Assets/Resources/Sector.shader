Shader "Storm67/Sector"
{
  Properties { _Tint ("Tint",Color)=(1,1,1,1) }
  SubShader {
    Tags { "RenderType"="Opaque" "DisableBatching"="True" }
    CGINCLUDE
    #include "UnityCG.cginc"
    StructuredBuffer<uint> _Faces;
    uint _First, _Count;
    float _CellSize, _Scenic;
    // The same analytic quad expansion drives the visible and shadow passes.
    void expand67(uint id,out float4 pos,out float3 normal,out float4 paint,out float4 coord){
        uint face=id >> 2;
        uint offset=_First + (face<<1);
        uint a=_Faces[offset], b=_Faces[offset+1];
        uint dir=(a>>24)&7;
        float3 base=float3(a&255,(a>>8)&255,(a>>16)&255);
        float3 axis=dir<2 ? float3(1,0,0) : (dir<4 ? float3(0,1,0) : float3(0,0,1));
        float2 dim=float2(b&255,(b>>8)&255)*_CellSize;
        uint k=id&3;
        if((dir&1)==0)k=(4-k)&3;
        float2 at=dim*float2(k==1||k==2?1:0,k>=2?1:0);
        pos=float4(base*_CellSize+axis.zxy*at.x+axis.yzx*at.y,1);
        normal=axis*((dir&1)==1?1.:-1.);
        coord=float4(at,dim);
        uint matter=b>>28;
        float3 rgb=float3((b>>24)&15,(b>>20)&15,(b>>16)&15)/15.;
        float tint=matter==2?.55:matter==12?.12:matter==15?.286:matter==10?.988:1;
        float ao=1.-min(.415,(a>>27)*.026);
        paint=float4(rgb*ao,tint);
    }
    ENDCG
    Pass {
      Tags { "LightMode"="ForwardBase" }
      CGPROGRAM
      #pragma target 4.5
      #pragma vertex vsMain
      #pragma fragment SectorFrag67
 #pragma multi_compile_instancing
 #pragma multi_compile __ STORM_XR
      #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
      #define VOXEL_TILE 1
      #include "Surface67.cginc"
      struct SectorVertex {uint id:SV_VertexID; UNITY_VERTEX_INPUT_INSTANCE_ID };
      float4 SectorFrag67(Out i):SV_Target {
          UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
          if(_Scenic>.5){
              // The outer 1m decoration tiles overlap the 25cm physical.
              // Never show decoration on top of the collision-backed detail;
              // away from that border it remains background rather than a
              // solid object the trial camera can walk through.
              float2 xy=abs(i.w.xz);
              if(xy.x<320.0001 && xy.y<256.0001)clip(-1);
              float d=distance(i.w,_WorldSpaceCameraPos);
              clip(saturate((d-12)/10)-hash(i.w.xz+17.3*i.w.y));
          }
          return frag(i);
      }
      Out vsMain(SectorVertex input){
          UNITY_SETUP_INSTANCE_ID(input);
          uint id=input.id;
          Out o=(Out)0;
          UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
          if((id>>2)>=_Count){o.pos=float4(0,0,0,0);return o;}
          In v;
          expand67(id,v.vertex,v.normal,v.color,v.uv);
          o.pos=UnityObjectToClipPos(v.vertex);
          o.w=mul(unity_ObjectToWorld,v.vertex).xyz;
          o.n=v.normal;
          o.col=v.color;
          o.field=v.uv;
          TRANSFER_SHADOW(o)
          return o;
      }
      ENDCG
    }
    Pass {
      Tags { "LightMode"="ShadowCaster" }
      ZWrite On
      CGPROGRAM
      #pragma target 4.5
      #pragma vertex vsShadow
      #pragma fragment shadow
      #pragma multi_compile_shadowcaster
      struct caster { V2F_SHADOW_CASTER; };
      struct source67 { float4 vertex; float3 normal; };
      caster vsShadow(uint id:SV_VertexID){
          caster o=(caster)0;
          if((id>>2)>=_Count){o.pos=float4(0,0,0,0);return o;}
          source67 v;
          float4 colour,uv;
          expand67(id,v.vertex,v.normal,colour,uv);
          TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
          return o;
      }
      float4 shadow(caster a):SV_Target {SHADOW_CASTER_FRAGMENT(a)}
      ENDCG
    }
  }
}
