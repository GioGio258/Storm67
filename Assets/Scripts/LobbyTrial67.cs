using System.Collections;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // -s67-architecture -lobbies [-strip -breach]
    IEnumerator LobbyTrial(){
        QuietTest();yield return null;
        IEnumerator Photo(string name,Vector3 p,Vector3 target,float fov=66){
            if(Command("-skipshots"))yield break;
            Observe(p,target,fov);yield return Snap(name,false,1366,768);
        }
        if(arena==0){
            foreach(var transfer in transfers){
                Check(CableCorridorClear(transfer),"unobstructed approach "+transfer.label);
                var radar=XZ(-64.75f,203);
                Check(!Corridor(radar,transfer.a,transfer.b,30),"shore line outside radar precinct");
            }
            var flagEdge=sites[0].pos+XZ(1.1f,0);
            var overlap=Physics.OverlapCapsule(flagEdge+Up(1.1f),flagEdge+Up(1.85f),.31f,Scenery);
            Check(overlap.Length==0,"radar flag access "+(overlap.Length>0?overlap[0].name:""));
            yield return Photo("Radar",V(-102,19,230),V(-68,10,199));
            yield return Photo("RadarSouth",V(-48,14,181),V(-68,11,200),81);
            yield return Photo("North",V(-176,34,269),V(-126,1,219));
            yield return Photo("West",V(-340,33,-62),V(-289,1,-18));
            yield break;
        }
        Check(rotundaBuilt,"gold rotunda was built by the production scene loader");
        Check(StripVenues&&sites[3].layered&&InFootprint(sites[3],Palace(0,.15f,0))&&
            (!Assault||!InFootprint(sites[3],XZ(104,4)))&&!RoadAt(108,-20),"indoor "+Letter(3));
        for(int team=0;team<2;team++){
            int goalCell=Nearest(Entry(3,team),false,4);
            Check(feet[3][goalCell]<INF,"AI reaches "+Letter(3)+" from side "+team);
        }
        Check(!InFlag(sites[3],Palace(0,17,0))&&InFlag(sites[3],Palace(0,.15f,0)),"roof excluded from capture");
        Check(!blocks.Exists(h=>h.style==4)&&Distance(FlagBase67(3),Palace(0,.15f,0))<3.9f,"real flag in the hall with no kiosk at renovated objectives");
        void Passage(Vector3 a,Vector3 b,string name){
            int n=Max(1,CeilToInt((b-a).magnitude*4));
            for(int i=0;i<=n;i++){
                var p=Vector3.Lerp(a,b,(float)i/n);
                var col=Physics.OverlapCapsule(p+Up(.47f),p+Up(1.53f),.322f,Scenery);
                if(col.Length>0||!TraceGround(p,out _,.28f,.34f)){
                    Check(false,"passage "+name+" at "+p+" blocked by "+(col.Length>0?col[0].name:"floor gap"));
                    return;
                }
            }
            Check(true,"clear "+name);
        }
        foreach(int s in new[]{-1,1}){
            Passage(Palace(-45,.15f,s*4.4f),Palace(45,.15f,s*4.4f),"hall");
            Passage(Palace(s*18,17.05f,0),Palace(s*36,17.05f,0),"pavilion");
            Passage(Hotel(s*24,.15f,-18),Hotel(s*24,.15f,4),"hotel entry");
            Passage(Hotel(s*11,.15f,-13.24f),Hotel(s*22,5.51f,-13.24f),"hotel stairs");
        }
        Passage(Palace(1.55f,.15f,-33),Palace(1.55f,.15f,22),"front to rear");
        Passage(Hotel(-40,.15f,-6.75f),Hotel(40,.15f,-6.75f),"west lobby");
        Passage(Hotel(0,5.52f,-7),Hotel(0,5.52f,-27),"west balcony");
        Passage(V(5,.15f,-72),V(5,.15f,-43),"east lobby");
        Passage(V(-9,5.52f,-62),V(5,5.52f,-62),"east balcony");
        Passage(V(13.75f,.15f,-64),V(13.75f,5.51f,-53),"east stairs");
        foreach(var line in cables){
            if(line.crossing){
                Check(CableCorridorClear(line),"crossing clearance");
                foreach(int team in new[]{0,1})for(int j=0;j<=10;j++)
                    Check(GroundZone(team,line.Foot(j*.1f)),"crossing in play "+team+" "+j);
            }
            if(!line.crossing&&line.index<2)continue;
            Passage(line.a,line.a,line.label+" base");
            Passage(line.b,line.b,line.label+" top");
        }
        yield return Photo("Roof",Palace(2,22,-17),Palace(0,16,1),92);
        yield return Photo("EastSide",Palace(52,16,-21),Palace(42,9,-2),87);
        yield return Photo("Hall",Palace(1,2.6f,16.8f),Palace(0,5,-3),78);
        yield return Photo("Salon",Palace(-34,2.3f,-5),Palace(7,5,0),79);
        yield return Photo("Cupola",Palace(-12,32,30),Palace(0,15,0),74);
        yield return Photo("Side",Palace(-65,10,-9),Palace(-40,7,1),75);
        yield return Photo("Hotel",Hotel(4,3,-27),Hotel(0,2,-7));
        yield return Photo("Zip",V(-42,17,-98),V(-33,5,-60),83);
        yield return Photo("East",V(8,2,-66),V(-6,3,-56),77);
        yield return Photo("Stairs",Hotel(7,2,-11),Hotel(21,4,-12),76);
        // The trial is already in a live round. Use the same destination
        // as the lobby shortcut without trying to start a second round.
        walking=true;
        WalkJump(cables.Count);
        Check(Distance(Focus,Hotel(1.09f,1.50f,-29.42f))<2.4f,"A and 1A share hotel entrance");
        WalkJump(cables.Count+System.Array.FindIndex(layout.points,p=>p.id==(Assault?"2B":"D")));
        Check(walking&&walkIndex==cables.Count+3&&Corridor(Focus,Palace(0,0,10),Palace(0,0,19),2)&&Focus.y<1.3f,
            "direct "+Letter(3)+" free-walk entrance opens in the actual rotunda");
        yield return OlympusTrial67();
        foreach(string label in new[]{"天鹅绒卡座","礼堂 · 水晶环灯","黄铜镶边吧台","鎏金棕榈盆景"}){
            var item=blocks.Find(h=>h.label==label);
            var hit=new HitStats();item.Damage(this,item.bounds.center,4.9f,500,ref hit);
            Check(item.damaged&&hit.cells>0&&item.ruin,"destructible "+label);
        }
    }
}
