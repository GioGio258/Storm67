using static Clay;

public partial class Frontline
{
    string Landmark=>arena==0?"雷达穹顶":"星环灯塔";
    // The surveyed voxels own the complete silhouette, supports and damage.
    // The tour camera and aircraft still need a stable point of reference.
    void Radome(){
        mast=new Shell(V(-64.52f,5.6f,203.2f),14.4f,14.4f,1,3,0,Landmark,blocks.Count){
            landmark=true,permanent=true};
    }
    void NeonTower(){
        mast=new Shell(V(124.36f,10.05f,46.28f),16,10,7,3,0,Landmark,blocks.Count){
            landmark=true,permanent=true};
    }
}
