// Surface X/Z slopes in RG, value in B and strand, crack or mineral coverage in A.
// Tile frequencies are deliberately different. All texture reads use derivative-filtered mips.
sampler2D _Littoral, _Wild, _Aggregate, _Paving, _Weathering;
float _Island;
float3 LandColour(float3 ground, float height, float2 p, inout float3 normal, float4 map,
                  float amount, float3 view, float range, float shadow, out float3 spec){
    float island=_Island;
    float4 weather=tex2D(_Weathering,p*.00617);
    #if defined(STORM_XR)
    float4 small=weather.barg;
    #else
    float4 small=tex2D(_Weathering,float2(.8*p.x+.6*p.y,.8*p.y-.6*p.x)*.0449);
    #endif
    float mixed=dot(weather-.5,float4(.81,.47,.29,.15));
    float speck=dot(small-.5,float4(.31,.28,.22,.11));
    float2 drift=(weather.ba-.5)*.167+(small.rg-.5)*.075;
    float2 a=p+drift;
    float2 across=float2(a.x*.6-a.y*.8,a.x*.8+a.y*.6);
    float4 sand=tex2D(_Littoral,a/6.81);
    float4 leaf=tex2D(_Wild,across/3.67);
    float4 rock=tex2D(_Aggregate,p/5.83);
    float4 tar=tex2D(_Paving,p/5.46);
    #if defined(STORM_XR)
    float4 flake=tar.grba;
    #else
    float4 flake=tex2D(_Paving,across/1.697);
    #endif
    float coastal=island*(1.-smoothstep(-2.87,-1.03,height+.17*mixed));
    float salt=island*(1.-smoothstep(-3.38,-2.61,height+speck*.22+.037*sin(_Time.y*1.6+p.x*.973+p.y*.46)));
    float smoothness=smoothstep(.57,.98,normal.y);
    float patch=ground.g-ground.r+.11*mixed+.069*speck;
    float grass=smoothstep(-.032,.073,patch)*(1.-coastal)*smoothness;
    grass*=lerp(saturate(1.0+patch*1.43),1.,island);
    float rockiness=saturate(1.-smoothness+.38*smoothstep(.23,.71,mixed+speck)-.18*coastal);
    float roadway=smoothstep(.046,.396,map.r+.112*speck+.066*(rock.b-.5));
    float shoulder=saturate(1.-smoothstep(.415,.66,map.r));
    float ruts=smoothstep(.657,.957,map.r);
    float litter=shoulder*smoothstep(.08,.38,map.r+speck*.112);
    float3 sandLight=lerp(float3(.618,.503,.392),float3(.852,.749,.568),island);
    float3 sandDark=lerp(float3(.436,.338,.259),float3(.649,.524,.353),island);
    float3 stone=lerp(float3(.359,.311,.269),float3(.493,.461,.383),weather.g);
    float3 beach=lerp(sandDark,sandLight,saturate(.55+.55*mixed+.41*speck+.22*coastal));
    beach*=.854+.327*sand.b;
    beach+=float3(.122,.112,.103)*sand.a*(.22+small.g);
    beach=lerp(beach,beach*float3(.611,.664,.674),salt);
    float3 blades=lerp(float3(.227,.305,.149),float3(.463,.541,.276),saturate(.49+.64*mixed+.43*speck));
    blades+=float3(.106,.061,-.032)*(leaf.a-.31);
    blades*=.64+.717*leaf.b;
    float3 exposed=lerp(beach,blades,grass);
    // Keep broad colours inherited from the voxelised scenery, but exclude the old metre-wide road bleed.
    float value=dot(ground,float3(.26,.64,.1));
    float original=smoothstep(.32,.68,value);
    exposed=lerp(exposed,exposed*(.838+.245*original)+.078*ground,.74);
    stone*=.525+.933*rock.b;
    exposed=lerp(exposed,stone,saturate(rockiness+.29*litter+.17*step(.74,small.a)));
    float3 surface=lerp(float3(.227,.231,.254),float3(.296,.289,.264),island);
    float pavement=.89+.115*mixed+.097*speck+.048*weather.b+.06*small.g;
    pavement+=.506*(tar.b-.473)+.334*(flake.b-.479);
    surface*=pavement*(1.-ruts*(.092+.098*weather.g));
    surface+=float3(.146,.119,.079)*litter*(.66+.6*small.g);
    float3 soil=lerp(exposed,surface,roadway);
    float3 paint=lerp(float3(.839,.826,.76),float3(.928,.642,.167),map.b);
    float stripe=saturate(1.46*max(map.b,map.g))*smoothstep(.096,.353,tar.b+speck*.106-.49*tar.a);
    soil=lerp(soil,paint*(.79+.29*flake.b+.18*speck),stripe);
    float3 broken=lerp(float3(.263,.172,.095),float3(.139,.134,.137),roadway);
    soil=lerp(soil,broken*(.66+.69*rock.b),smoothstep(.025,.873,amount));
    soil*=map.a*(1.-.126*rock.a*rockiness-.12*tar.a*roadway);
    float2 wild=leaf.rg-.5;
    float2 bend=lerp((sand.rg-.5)*.89,float2(.6*wild.x+.8*wild.y,.6*wild.y-.8*wild.x)*.89,grass);
    bend=lerp(bend,(rock.rg-.5)*1.31,saturate(rockiness+.43*litter));
    bend=lerp(bend,(tar.rg-.5)*.743+(flake.rg-.5)*.346,roadway);
    bend=lerp(bend,(rock.rg-.5)*1.5,amount);
    float falloff=1.-smoothstep(24.,132.,range);
    normal=normalize(normal+float3(bend.x,0,bend.y)*falloff);
    float gloss=saturate(salt*.87+roadway*(.063+.09*ruts)+AM_Wet*.13);
    float fresnel=pow(1.-saturate(dot(view,normal)),3.);
    float shine=pow(saturate(dot(normal,normalize(view+_WorldSpaceLightPos0.xyz))),lerp(34.,110.,gloss));
    spec=gloss*(AM_Sun*shine*shadow*.305+AM_Haze*fresnel*.217);
    return soil;
}
