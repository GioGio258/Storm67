using UnityEngine;
using static UnityEngine.Mathf;

public partial class Frontline
{
    readonly Confirmations67 confirmed=new Confirmations67();
    static bool DirectHeadContact(Unit target,Vector3 at,Vector3 direction,float castRadius){
        if(target.head==null||target.ride!=null||target.headSource==null||target.headSource.sharedMesh==null)return false;
        var pos=target.head.InverseTransformPoint(at-direction*.06f);
        var ray=target.head.InverseTransformDirection(direction);
        var b=target.headSource.sharedMesh.bounds;
        Vector3 lo=b.min,hi=b.max;
        return Confirmations67.HeadContact(pos.x,pos.y,pos.z,ray.x,ray.y,ray.z,
            lo.x,lo.y,lo.z,hi.x,hi.y,hi.z,Min(.044f,castRadius*.36f));
    }
    void ConfirmedIcons(){
        if(!active||Reviewing)return;
        float now=Time.time;
        confirmed.Prune(now);
        if(confirmed.Count==0)return;
        const float cell=2.1f,step=33,full=11*cell;
        float at=py+69f;
        for(int i=0;i<confirmed.Count;i++){
            var mark=confirmed.At(i);
            float alpha=Clamp01(confirmed.Left(i,now)/.24f);
            float x=px+(i-(confirmed.Count-1)*.5f)*step;
            Box(x-15,at-15,30,30,ink,.86f*alpha);
            int tint=Confirmations67.Color(mark);
            var glyph=mark==ConfirmedMark67.Vehicle?Confirmations67.Gear:Confirmations67.Skull;
            for(int y=0;y<glyph.Length;y++){
                int row=glyph[y];
                for(int start=0;start<11;){
                    if((row&(1<<(10-start)))==0){start++;continue;}
                    int end=start+1;
                    while(end<11&&(row&(1<<(10-end)))!=0)end++;
                    Box(x-full*.5f+start*cell,at-full*.5f+y*cell,(end-start)*cell,cell,tint,alpha);
                    start=end;
                }
            }
        }
    }
}
