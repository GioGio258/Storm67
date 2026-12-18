using static PresentationTuning67;

static partial class Program
{
    static void PresentationTuning(){
        foreach(float zoom in new[]{1f,1.5f,2f,3.6f,7.5f,10f}){
            Require(AimTurn(false,zoom)==1&&AimTurn(true,zoom)>0&&AimTurn(true,zoom)<=.58f&&
                AimTurn(true,zoom)<=AimTurn(true,zoom-.1f),"mouse factor resets, scoped turn monotone");
        }
        foreach(bool inside in new[]{true,false}){
            float normal=RainVolume(.9f,inside,true,false);
            Require(Math.Abs(RainVolume(.9f,inside,true,true)-normal*.42f)<.0001f&&
                RainVolume(.9f,inside,false,true)==normal&&RainVolume(.9f,inside,false,false)==normal,
                "Wake menu only, indoors/outdoors");
        }
        foreach(float hp in new[]{100f,417f,735f}){
            Require(!DamageSmoke(0,hp,true)&&!DamageSmoke(hp*.34f,hp,false)&&
                DamageSmoke(hp*.34f,hp,true)&&!DamageSmoke(hp*.35f,hp,true)&&!DamageSmoke(hp,hp,true),
                "low health only, repairs/wreck/disabled gates");
        }
        Require(SmokeInterval(.1f)<SmokeInterval(.34f)&&SmokeInterval(0)>=.19f,"bounded emission increases with damage");
        Console.WriteLine("PASS presentation: single ADS multiplier, per-menu rain mix, bounded low-health smoke");
    }
}
