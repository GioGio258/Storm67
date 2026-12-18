using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    IEnumerator GroundTour(){
        QuietTest();
        Check(groundPaint.shader.isSupported&&groundPaint.shader.name=="Storm67/Shore"&&groundPaint.GetFloat("_Island")==1-arena,
            "original world-scale terrain materials active for each map");
        Check(groundPaint.GetTexture("_Sectors")==wearAtlas&&!wearAtlas.isReadable,"terrain uses only the original non-colour lane mask");
        IEnumerator Spot(string label,Vector3 start,Vector3 end,float fov=63){
            Observe(start,end,fov);
            yield return new WaitForSeconds(.23f);
            yield return Snap(SectorKey+"Earth"+label,false);
            Debug.Log($"S67_GROUND {label} {start} -> {end}");
        }
        if(arena==0){
            yield return Spot("Reef",AtGround(-78,116,1.56f),V(-58,-3.3f,101));
            yield return Spot("Sand",AtGround(53,104,1.44f),V(49,-3.65f,98));
            yield return Spot("Palm",AtGround(162,167,1.41f),AtGround(157,157,1.45f));
            yield return Spot("Lush",AtGround(-47,180,1.49f),AtGround(-31,177,.29f));
            yield return Spot("Runway",AtGround(66,145,.88f),AtGround(69,135,.33f));
            yield return Spot("Coral",AtGround(53,104,.82f),V(58,-3.82f,96));
            yield return Spot("Wild",AtGround(60,125,.78f),AtGround(54,118,.05f),63);
            yield return Spot("Green",AtGround(-72,121,.96f),V(-89,-4.84f,116),62);
            yield return Spot("Shoal",AtGround(52,104,.588f),V(46,-3.39f,98),62);
            yield return Spot("Marsh",AtGround(-70,122,1.61f),V(-88,-4,120));
            yield return Spot("Moss",AtGround(60,125,1.13f),AtGround(56,116,.171f));
            yield return Spot("Tide",AtGround(-71,122,1.52f),V(-86,-4.45f,115));
            yield return Spot("Blade",AtGround(81,168,1.06f),AtGround(77,184,-.93f));
            yield return Spot("Wheel",AtGround(-27,156,1.4f),AtGround(-15,156,.85f));
            yield return Spot("Lagoon",V(-14,28,107),V(-48,3,155),57);
            yield return Spot("Cove",AtGround(56,112,1.17f),V(48,-3.17f,98));
            yield return Spot("Road",AtGround(146,157,1.72f),AtGround(169,152,.68f));
            climate=1;ApplyClimate();
            yield return Spot("Amber",AtGround(-78,116,1.56f),V(-58,-3.3f,101));
        }else{
            yield return Spot("Plaza",AtGround(86,77,1.61f),AtGround(123,86,1.24f));
            yield return Spot("Road",AtGround(82,77,1.66f),AtGround(60,73,.43f));
        }
        climate=2;ApplyClimate();
        yield return new WaitForSeconds(.53f);
        if(arena==0)yield return Spot("Rain",AtGround(146,157,1.72f),AtGround(169,152,.68f));
        else yield return Spot("Rain",AtGround(82,77,1.66f),AtGround(60,73,.43f));
    }
}
