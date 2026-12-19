using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    void OlympusWalks67(System.Action<Vector3,Vector3,string> both){
        int count=0;
        void Walk(Vector3 a,Vector3 b,string name){
            both(a,b,"Olympus "+name);count+=2;
        }
        const float floor=.155f,deck=5.54f;
        Vector3 East(float x,float y,float z)=>V(5+x,y,-57.5f+z);
        Walk(Hotel(-40,floor,-6.75f),Hotel(40,floor,-6.75f),"west arcade");
        Walk(Hotel(-35,deck,-6.75f),Hotel(35,deck,-6.75f),"west gallery");
        Walk(Hotel(1.23f,floor,-33.81f),Hotel(1.23f,floor,2.59f),"front to back");
        Walk(Hotel(0,deck,-30.6f),Hotel(0,deck,-6.75f),"balcony to gallery");
        Walk(Hotel(-9.45f,floor,-22.5f),Hotel(9.45f,floor,-22.5f),"reception");
        for(int s=-1;s<=1;s+=2){
            Walk(Hotel(24*s,floor,-17.4f),Hotel(24*s,floor,3.2f),"cross street "+s);
            Walk(Hotel(10.15f*s,floor,-13.24f),Hotel(23.64f*s,deck,-13.24f),"west flight "+s);
            Walk(Hotel(24*s,deck,-13.24f),Hotel(24*s,deck,-6.75f),"upper landing "+s);
            foreach(float y in new[]{floor,deck}){
                Walk(Hotel(12*s,y,-6.75f),Hotel(12*s,y,-.69f),"inside aisle "+s+" "+y);
                Walk(Hotel(18.65f*s,y,-6.75f),Hotel(18.65f*s,y,-.69f),"outside aisle "+s+" "+y);
                Walk(Hotel(11.87f*s,y,-.643f),Hotel(18.71f*s,y,-.643f),"suite crosslink "+s+" "+y);
            }
        }
        Walk(East(0,floor,-13),East(0,floor,13),"east north south");
        Walk(East(-12,floor,-.5f),East(6,floor,-.5f),"east west door");
        Walk(East(8.75f,floor,-7.62f),East(8.75f,deck,5.5f),"east stair");
        Walk(East(-14.5f,deck,-4.5f),East(0,deck,-4.5f),"east balcony");
        Walk(East(8.75f,deck,8.12f),East(0,deck,8.12f),"east landing");
        Walk(East(-14.5f,deck,3.87f),East(0,deck,3.87f),"east second balcony");
        foreach(float y in new[]{floor,deck}){
            Walk(East(-8.17f,y,-7.3f),East(-8.17f,y,5.17f),"east outer rooms "+y);
            Walk(East(-4.49f,y,-4.35f),East(-4.49f,y,4.36f),"east inner rooms "+y);
        }
        foreach(var lot in boulevard67){
            Walk(lot.World(0,.25f,-5.08f),lot.World(0,.25f,5.02f),lot.label);
        }
        Debug.Log($"S67_HOTEL_WALKS {ModeName} count={count}");
    }

    IEnumerator OlympusTrial67(){
        Check(hotelFixtures67>=80&&hotelPanes67>=70,"shared renovated hotel and street shops");
        Check(layout.points[0].id==(Assault?"1A":"A"),"mode retains its original capture region");
        IEnumerator Photo(string name,Vector3 at,Vector3 end,float angle=72){
            if(Command("-skipshots"))yield break;
            Observe(at,end,angle);yield return Snap("Olympus"+name,false,1600,900);
        }
        foreach(int s in new[]{-1,1}){
            Check(Physics.Raycast(Hotel(s*4.875f,7.82f,-37),Y(-34)*Vector3.forward,out var sight,10f,Scenery,
                  QueryTriggerInteraction.Ignore)&&sight.collider.name=="酒店窗","unobstructed upper frontage "+s);
        }
        yield return Photo("Arrival",Hotel(1.64f,4.36f,-41.34f),Hotel(0,4.86f,-26),83);
        yield return Photo("Gate",Hotel(0,1.95f,-35.36f),Hotel(0,2.54f,-23));
        yield return Photo("Lobby",Hotel(1.14f,1.84f,-29.96f),Hotel(-.64f,2.32f,-11.1f),78);
        yield return Photo("Reception",Hotel(1.14f,1.79f,-22.14f),Hotel(-5.51f,1.86f,-19.53f));
        yield return Photo("Passage",Hotel(-21.95f,1.86f,-6.44f),Hotel(8,2.08f,-7),79);
        yield return Photo("Mezzanine",Hotel(23,7.2f,-13.48f),Hotel(9,3.58f,-12.48f),84);
        yield return Photo("Arcade",Hotel(-3.45f,7.37f,-25.35f),Hotel(1,7.73f,-12.64f));
        yield return Photo("Tower",V(-21.71f,8.58f,-65.5f),V(5,5.41f,-57));
        yield return Photo("Shop",boulevard67[4].World(-1.04f,1.9f,-3.59f),boulevard67[4].World(1.05f,1.69f,1.41f),88);
        yield return Photo("Walk",boulevard67[3].World(-2.3f,2.26f,-12.46f),boulevard67[3].World(-3,2.41f,0),78);
        var furniture=new List<Prop>();var panes=new List<Prop>();
        foreach(var item in scenery.Values){
            if(item.id=="CampWindow"&&item.go.name=="酒店窗")panes.Add(item);
            if(item.go.name.StartsWith("奥林匹斯 · "))furniture.Add(item);
        }
        int opened=0;
        foreach(var item in panes){
            var col=item.box;
            bool narrow=col.size.x<col.size.z;
            var n=col.transform.TransformDirection(narrow?Vector3.right:Vector3.forward);
            var p=col.transform.TransformPoint(col.center);
            TracePulse(player,p+n*.218f,-n,p+n*.218f,.42f,0,14,0xFFF2B8,null,false);
            if(!col.enabled&&!scenery.ContainsKey(col))opened++;
            else Debug.Log("S67_OLYMPUS_BLOCKED "+p+" "+item.go.transform.parent.name);
        }
        Check(panes.Count==hotelPanes67&&opened==panes.Count,"each hotel window breaks on a direct hit "+opened+"/"+panes.Count);
        foreach(var item in furniture)Chop(item,99);
        Check(furniture.Count==hotelFixtures67&&furniture.TrueForAll(p=>!p.box.enabled),"all room and shop fittings are breakable");
        Check(Physics.Raycast(Hotel(7.84f,2,-4.27f),Y(-34)*Vector3.right,1.55f,Scenery,QueryTriggerInteraction.Ignore),
              "fixed internal wall remains");
        Debug.Log($"S67_OLYMPUS_QA panes={opened} furniture={furniture.Count}");
        yield return null;
    }
}
