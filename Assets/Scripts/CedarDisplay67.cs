using System;

internal static class CedarDisplay67
{
    // Measurements in imported model space, only for the artwork.
    internal static bool Tube(float width,float height,float length)=>
        length>.16f&&width<.12f&&height<.17f&&length>2.4f*Math.Max(width,height);
    internal static float Rise(float longerY,float otherY,float axialSeparation,float lateral){
        float delta=otherY-longerY;
        if(delta<.018f||delta>.16f||axialSeparation<.022f||axialSeparation>.30f||lateral>.062f)return 0;
        return delta+Math.Min(.045f,Math.Max(.022f,.47f*delta));
    }
}
