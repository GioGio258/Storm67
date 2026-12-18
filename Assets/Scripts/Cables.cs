using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Fixed city lifts plus user-authored bidirectional crossings.
    sealed class Cable {
        public int index,slot=-1;
        public string label;
        public Vector3 a,b,look,foot,head;
        public float vertical,lip,run,time,clearance=-.88f;
        public bool crossing,drain,authored,linear;
        public readonly List<Unit> riders=new List<Unit>();
        public bool Occupied=>riders.Count>0;
        public Transform trolley;
        public GameObject visual;
        public Vector3 Foot(float t){
            if(crossing)return Vector3.Lerp(a,b,t)+(linear?Vector3.zero:Up(TraversalRules67.LineRise(t,clearance)));
            float d=Clamp01(t)*run;
            if(d<=vertical)return a+Up(d);
            float s=Clamp01((d-vertical)/lip);
            return Vector3.Lerp(a+Up(vertical),b,s)+Up(.157f*Sin(s*PI));
        }
        public Vector3 GripAt(float t){
            if(crossing)return Foot(t)+Up(2.191f);
            return foot+Up(1.376f+Min(vertical,run*t));
        }
        public Vector3 Landing(bool top)=>top?b:a;
        public string Action(bool fromTop)=>crossing?"横渡":fromTop?"下降":"上升";
    }
    readonly List<Cable> cables=new List<Cable>();
    const int hoist=0xFFB32D,winch=0x27333E,splice=0xDBDDCC,cord=0xFF7628;
    const int lineInk=0x202B33,fastener=0x57717C;
    const float curbLift=4.46f;
    static Vector3 Curb(int sign)=>arcade+laneHeading*XZ(sign*curbLift,sign*12.01f);
    void BuildCables(){
        if(arena==1)CityCables();else if(Naval)CarrierRoutes();
        if(Applied)InstallSavedCables(profile.rules);
        if(exam)Debug.Log($"S67_CABLES {Location} lifts={cables.FindAll(c=>!c.crossing).Count} spans={cables.FindAll(c=>c.crossing).Count}");
    }
    int StockCableSlots=>arena==0?0:HotelBreach?1:3;
    void InstallSavedCables(StudioRules rules){
        foreach(var route in rules.cables){
            if(route.map!=arena||route.game!=(int)mode||route.id<StockCableSlots||route.hidden)continue;
            if(TryCustomSpan(route,out var extra))BuildSpan(extra,true);
            else Debug.LogWarning("S67_CABLE_EDIT_REJECT "+route.id);
        }
    }
    void CityCables(){
        foreach(int s in new[]{-1,1}){
            var p=Curb(s);
            Raise(s<0?"排水道南口":"排水道北口",p.x,p.z,laneHeading*XZ(0,-s),arcade.y,true);
        }
        // Calibrated to the converted geometry. The top may be a roof, an awning,
        // a cut-through service well or a balcony tied to the face of a hotel.
        if(HotelBreach){LobbyCables();return;}
        Raise("奥林匹斯穹顶",-56,-85,XZ(0,1),16.33f);
        Raise("东塔露台",-12,-53,XZ(1,0),21.6f);
        Raise("克拉广告塔",-67,84,XZ(0,1),39.16f);
        Raise("广场西廊",-58,61,XZ(-1,0),8.56f);
        Raise("礼堂北台",103,7,XZ(0,-1),19.67f);
        Raise("礼堂东楼",138,13,XZ(0,-1),34.2f);
        Raise("礼堂天井",94,-23,XZ(-1,0),17.22f);
        Raise("艺廊西翼",96,158,XZ(0,1),25.44f);
        Raise("艺廊东翼",134,122,XZ(1,0),20);
        Raise("南街天台",14,27,XZ(1,0),10.18f);
        Physics.SyncTransforms();
        Traverse(0,"奥林匹斯连线",2,3,1,1);
        Traverse(1,"南街至礼堂",11,6,1,1);
        Traverse(2,"礼堂至艺廊",7,10,-1,1);
    }
    readonly Cable[] stockLines=new Cable[3];
    static bool CableFooting(Vector3 p,out Vector3 at){
        at=p;
        if(!InTheatre(p,false)||!TraceGround(p,out var hit,1.24f,2.2f)||hit.normal.y<.64f)return false;
        at=hit.point+Up(.043f);
        if(arena==0&&at.y<=WaterY+.14f)return false;
        return !Physics.CheckCapsule(at+Up(.392f),at+Up(1.51f),.331f,Scenery,QueryTriggerInteraction.Ignore);
    }
    bool PickSpan(string label,int slot,Vector3 start,Vector3 end,out Cable c,float preferred=-1){
        c=null;
        if(!CableFooting(start,out var a)||!CableFooting(end,out var b))return false;
        float gap=Flat(b-a).magnitude;
        if(gap<12||gap>420||Abs(a.y-b.y)>gap*.9f)return false;
        var pick=NewSpan(label,slot,a,b);
        // Shaping the in-game traversal over uneven ground is visual, and
        // gets the same obstruction test as the character capsule.
        if(preferred>=0){
            pick.clearance=preferred;
            if(CableCorridorClear(pick)){c=pick;return true;}
        }
        for(float lift=.45f;lift<=3.51f;lift+=.75f){
            pick.clearance=lift;
            if(CableCorridorClear(pick)){c=pick;return true;}
        }
        // Previously saved long crossings may now have trees under their route.
        if(Naval&&gap>60)for(float lift=4;lift<=19;lift+=1.5f){
            pick.clearance=lift;
            if(CableCorridorClear(pick)){c=pick;return true;}
        }
        return false;
    }
    bool CableCorridorClear(Cable c){
        bool offshore=c.slot<0;
        int count=Max(4,CeilToInt(c.run/(offshore?.88f:3.4f)));
        Vector3 previous=c.Foot(0);
        for(int i=1;i<=count;i++){
            Vector3 next=c.Foot(i/(float)count),d=next-previous;
            if(Physics.CapsuleCast(previous+Up(.397f),previous+Up(1.51f),offshore?.392f:.30f,d.normalized,out _,d.magnitude,Scenery,QueryTriggerInteraction.Ignore))
                return false;
            previous=next;
        }
        return true;
    }
    static void Strand(Batch b,Vector3 start,Vector3 end,float girth,int tint,float lit=1){
        var v=end-start;
        if(v.sqrMagnitude<.000001f)return;
        b.Box((start+end)*.5f,V(girth,v.magnitude+.007f,girth),C(tint,lit),Quaternion.FromToRotation(Vector3.up,v));
    }
    void Raise(string label,float x,float z,Vector3 forward,float end,bool under=false,bool compact=false){
        var ground=AtGround(x,z);
        var q=Quaternion.LookRotation(forward);
        float h=end-ground.y;
        var line=new Cable{index=cables.Count,label=label,look=forward,foot=ground,head=ground+Up(h),drain=under};
        line.a=ground-forward*.431f+Up(.112f);
        line.b=line.head+forward*(under?3.14f:2.08f)+Up(.129f);
        line.vertical=h+.199f;
        line.lip=(line.b-line.a-Up(line.vertical)).magnitude;
        line.run=line.vertical+line.lip;
        line.time=.55f+line.run/(under?7.34f:9.55f);
        var anchor=Node(label,ground,null,RoadLayer);anchor.transform.localRotation=q;
        var b=new Batch();int accent=under?0x4AE1CA:hoist;
        b.B(0,.026f,0,1.63f,.088f,1.684f,winch);
        for(int i=-3;i<=3;i++){
            b.B(i*.212f,.073f,0,.115f,.025f,1.53f,i%2==0?fastener:lineInk);
            b.B(i*.212f,.086f,-.79f,.129f,.028f,.161f,i%2==0?hoist:lineInk);
        }
        // Upright, winch, and two fixed posts either side of the rider.
        for(int s=-1;s<=1;s+=2){
            float j=.665f*s;
            b.B(j,.414f,.41f,.159f,.804f,.18f,fastener);
            b.B(j,.291f,.41f,.193f,.314f,.217f,lineInk);
            b.B(j,.745f,.414f,.208f,.092f,.223f,accent,.172f);
            b.B(j,.815f,.416f,.211f,.054f,.224f,winch);
            b.B(j,.586f,.412f,.173f,.078f,.208f,splice);
        }
        b.B(0,.313f,.177f,.82f,.491f,.558f,winch);
        b.B(0,.525f,.129f,.611f,.263f,.348f,hoist);
        b.B(0,.295f,-.129f,.571f,.215f,.065f,fastener);
        b.B(0,.307f,-.172f,.275f,.101f,.029f,0x55FFD7,.11f);
        b.B(0,h*.5f+1,0,.071f,h+1.23f,.071f,cord,.48f);
        b.B(.027f,h*.5f+1,-.027f,.037f,h+1.23f,.041f,hoist,.32f);
        for(int i=1;i<h+1.58f;i++){
            b.B(0,i,0,.086f,.129f,.086f,winch);
            b.B(0,i+.092f,0,.089f,.057f,.089f,splice);
        }
        float reach=under?2.45f:1.75f;
        for(int s=-1;s<=1;s+=2){
            float j=s*1.126f;
            b.B(j,h+1.329f,reach,.152f,2.77f,.181f,winch);
            b.B(j,h+.121f,reach,.319f,.221f,.412f,fastener);
            b.B(j,h+1.452f,reach,.167f,.589f,.196f,accent);
            b.B(j,h+2.737f,reach*.5f,.171f,.179f,reach+.34f,hoist);
            Strand(b,V(j,h+1.92f,reach+.01f),V(j,h+2.693f,.57f),.087f,fastener);
            b.B(j,h+2.872f,reach,.119f,.111f,.132f,0x76FFDD,.121f);
        }
        b.B(0,h+2.718f,0,2.388f,.216f,.266f,winch);
        b.B(0,h+2.772f,reach,2.411f,.277f,.226f,accent);
        b.B(0,h+2.511f,0,.495f,.275f,.408f,fastener);
        b.B(0,h+2.334f,0,.324f,.119f,.356f,hoist);
        b.B(0,h+2.02f,0,.076f,.715f,.076f,cord);
        b.B(0,h+2.685f,-.167f,1.617f,.094f,.071f,accent,.127f);
        for(int d=-1;d<=1;d++){
            b.B(d*.311f,h+2.751f,reach+.143f,.233f,.066f,.055f,splice,.13f);
        }
        if(compact){
            b.B(0,h-.125f,2,2.7f,.244f,3.18f,winch);
            Solid(anchor,V(0,h-.125f,2),V(2.7f,.244f,3.18f));
            for(int s=-1;s<=1;s+=2)b.B(s*1.23f,h+.023f,2,.15f,.055f,3.16f,accent);
        }else if(!under)LandingDeck(b,anchor,h,line.index);
        else{
            b.B(0,h-.111f,1.13f,2.607f,.221f,1.311f,fastener);
            Solid(anchor,V(0,h-.11f,1.13f),V(2.607f,.22f,1.311f));
            b.B(0,h-.08f,.516f,2.64f,.204f,.136f,accent);
        }
        b.Place("升降缆绳",default,true,anchor.transform);
        line.visual=anchor;AddTrolley(line,anchor.transform);
        cables.Add(line);
    }
    void LandingDeck(Batch b,GameObject anchor,float h,int index){
        const float width=8.24f,depth=4.72f,z=2.868f;
        b.B(0,h-.169f,z,width,.337f,depth,fastener);
        Solid(anchor,V(0,h-.167f,z),V(width,.334f,depth));
        for(int k=-5;k<=5;k++){
            b.B(k*.739f,h+.01f,z,.728f,.022f,depth-.08f,k%2==0?0x737976:0x797D7A);
            b.B(k*.739f,h-.128f,.471f,.723f,.231f,.105f,k%2==0?hoist:winch);
        }
        for(int s=-1;s<=1;s+=2){
            float side=s*3.976f;
            // Keep openings at either end for the optional cross-street line.
            b.B(side,h-.256f,z,.31f,.245f,depth+.07f,winch);
            b.B(side,h+.479f,4.23f,.144f,.952f,.154f,lineInk);
            b.B(side,h+1.022f,4.247f,.118f,.122f,1.968f,hoist);
            b.B(side,h+.432f,5.138f,.146f,.856f,.154f,lineInk);
            Strand(b,V(side,h-.29f,.782f),V(side,h-2.65f,5.256f),.172f,winch);
            b.B(side,h-1.465f,5.18f,.261f,2.623f,.213f,fastener);
            // Lower wall stops at the corner so players can grab the line.
            b.B(s*1.823f,h+.428f,.694f,1.236f,.864f,.186f,winch);
            b.B(s*1.823f,h+.848f,.694f,1.271f,.18f,.229f,hoist);
            b.B(s*1.823f,h+.574f,.578f,.866f,.081f,.073f,0xFCFAE2,.16f);
            Solid(anchor,V(s*1.823f,h+.465f,.694f),V(1.238f,.93f,.196f));
            b.B(s*.789f,h+.037f,1.96f,.136f,.033f,2.791f,hoist);
            if(index==8){
                // The service well has landings and lamp strips on three sides.
                b.B(s*1.661f,h*.5f,-.41f,.221f,h,2.42f,fastener);
                b.B(s*1.537f,h*.5f,-1.265f,.091f,h,.141f,0x62DFC8,.134f);
                Solid(anchor,V(s*1.661f,h*.5f,-.41f),V(.221f,h,2.434f));
            }
        }
        if(index==8){
            b.B(0,h*.56f+1.248f,-1.62f,3.54f,h-.26f,.182f,winch);
            Solid(anchor,V(0,h*.56f+1.248f,-1.621f),V(3.54f,h-.26f,.183f));
            for(int j=4;j<h;j+=3)b.B(0,j,-1.488f,2.944f,.142f,.129f,hoist,.23f);
        }
    }

    static Vector3 LandingEdge(Cable v,int s)=>v.head+v.look*1.75f+Vector3.Cross(Vector3.up,v.look)*(3.02f*s)+Up(.093f);
    static Cable NewSpan(string label,int slot,Vector3 a,Vector3 b){
        var c=new Cable{slot=slot,label=label,crossing=true,a=a,b=b,foot=a,head=b,look=Flat(b-a).normalized,run=(b-a).magnitude};
        c.time=.62f+c.run/23.72f;
        return c;
    }
    void ApplyStockCable(Cable stock,bool longSpan){
        stockLines[stock.slot]=stock;
        var edited=Applied?CableChange(profile.rules,stock.slot):null;
        if(edited!=null){
            if(edited.hidden)return;
            if(TryCustomSpan(edited,out var line)){BuildSpan(line,true);return;}
            Debug.LogWarning("S67_CABLE_EDIT_REJECT "+stock.label);
        }
        BuildSpan(stock,longSpan);
    }
    void Traverse(int slot,string label,int start,int finish,int side1,int side2){
        var a=LandingEdge(cables[start],side1);var b=LandingEdge(cables[finish],side2);
        ApplyStockCable(NewSpan(label,slot,a,b),false);
    }
    void BuildSpan(Cable c,bool longSpan){
        c.index=cables.Count;
        DrawSpan(c,longSpan);cables.Add(c);
    }
    void DrawSpan(Cable c,bool longSpan){
        var p=c.a;var q=c.b;
        var b=new Batch();int n=CeilToInt(c.run/(longSpan?2.1f:1));
        for(int i=0;i<n;i++){
            Vector3 a=c.GripAt(i/(float)n),e=c.GripAt((i+1)/(float)n);
            Strand(b,a,e,longSpan?.128f:.082f,i%5==1?splice:cord,.46f);
            Strand(b,a+Up(.143f),e+Up(.143f),.048f,winch);
            if(i%5==1)Strand(b,a,e+Up(.143f),.036f,fastener);
        }
        foreach(var v in new[]{p,q}){
            b.B(v.x,v.y-.047f,v.z,1.403f,.031f,1.372f,winch);
            b.B(v.x,v.y-.021f,v.z,1.267f,.021f,1.228f,hoist);
            b.B(v.x,v.y-.006f,v.z,1.117f,.023f,1.073f,fastener);
            for(int s=-1;s<=1;s+=2){
                var post=v+Vector3.Cross(c.look,Vector3.up)*s*.809f;
                b.B(post.x,post.y+1.388f,post.z,.14f,2.973f,.14f,winch);
                b.B(post.x,post.y+1.77f,post.z,.188f,.527f,.184f,hoist);
                b.B(post.x,post.y+2.982f,post.z,.139f,.118f,.139f,0x62DFC8,.13f);
                Strand(b,post+Up(2.777f),v+Up(2.777f),.142f,hoist);
            }
            b.B(v.x,v.y+2.632f,v.z,.312f,.363f,.312f,lineInk);
        }
        c.visual=Node(c.label);
        b.Place("缆线与两端",default,true,c.visual.transform);
        AddTrolley(c,c.visual.transform);
    }
    void DisposeSpan(Cable line){
        if(line==null||!line.visual)return;
        while(line.riders.Count>0)DetachCable(line.riders[line.riders.Count-1]);
        line.visual.SetActive(false);
        foreach(var f in line.visual.GetComponentsInChildren<MeshFilter>(true))
            if(f.sharedMesh)Destroy(f.sharedMesh);
        Destroy(line.visual);line.visual=null;
    }
    void AddTrolley(Cable line,Transform parent=null){
        var b=new Batch();
        if(line.crossing){
            b.B(0,0,0,.146f,.192f,.437f,fastener);
            b.B(0,-.186f,0,.112f,.309f,.123f,hoist);
            b.B(0,-.373f,0,.762f,.069f,.074f,winch);
            for(int s=-1;s<=1;s+=2){
                b.B(.256f*s,-.37f,0,.248f,.078f,.081f,hoist);
                b.B(0,-.08f,.167f*s,.165f,.164f,.122f,lineInk);
            }
        }else{
            b.B(0,0,0,.197f,.263f,.226f,winch);
            b.B(0,.122f,0,.174f,.109f,.184f,hoist);
            b.B(0,-.082f,-.12f,.136f,.043f,.063f,0x50FFEB,.14f);
            for(int j=-1;j<=1;j+=2){
                float x=.144f*j;
                b.B(x,-.088f,-.049f,.117f,.057f,.099f,fastener);
                b.B(x*1.18f,.026f,-.049f,.066f,.302f,.078f,hoist);
                b.B(x,.16f,-.049f,.13f,.069f,.092f,fastener);
            }
        }
        line.trolley=b.Place("缆绳滑轮",line.GripAt(0),true,parent).transform;
        line.trolley.rotation=Quaternion.LookRotation(line.look);
        line.trolley.gameObject.SetActive(false);
    }

}
