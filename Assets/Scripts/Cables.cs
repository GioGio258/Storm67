using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Default Wake carrier routes plus user-authored bidirectional crossings.
    sealed class Cable {
        public int index,slot=-1;
        public string label;
        public Vector3 a,b,look,foot,head;
        public Vector3? dockA,dockB;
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
            if(crossing)return Foot(t)+Up(FrontRecovery67.GripHeight);
            return foot+Up(1.376f+Min(vertical,run*t));
        }
        public Vector3 Landing(bool top)=>top?dockB??b:dockA??a;
        public string Action(bool fromTop)=>crossing?"横渡":fromTop?"下降":"上升";
    }
    readonly List<Cable> cables=new List<Cable>();
    const int hoist=0xFFB32D,winch=0x27333E,splice=0xDBDDCC,cord=0xFF7628;
    const int lineInk=0x202B33,fastener=0x57717C;
    void BuildCables(){
        if(Naval)CarrierRoutes();
        if(Applied)InstallSavedCables(profile.rules);
        if(exam)Debug.Log($"S67_CABLES {Location} lifts={cables.FindAll(c=>!c.crossing).Count} spans={cables.FindAll(c=>c.crossing).Count}");
    }
    void InstallSavedCables(StudioRules rules){
        foreach(var route in rules.cables){
            if(route.map!=arena||route.game!=(int)mode||route.hidden)continue;
            if(TryCustomSpan(route,out var extra))BuildSpan(extra,true);
            else Debug.LogWarning("S67_CABLE_EDIT_REJECT "+route.id);
        }
    }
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
    static Cable NewSpan(string label,int slot,Vector3 a,Vector3 b){
        var c=new Cable{slot=slot,label=label,crossing=true,a=a,b=b,foot=a,head=b,look=Flat(b-a).normalized,run=(b-a).magnitude};
        c.time=.62f+c.run/23.72f;
        return c;
    }
    void BuildSpan(Cable c,bool longSpan){
        c.index=cables.Count;
        DrawSpan(c,longSpan);cables.Add(c);
    }
    void DrawSpan(Cable c,bool longSpan){
        var p=c.Landing(false);var q=c.Landing(true);
        var b=new Batch();int n=c.linear?1:CeilToInt(c.run/(longSpan?2.1f:1));
        for(int i=0;i<n;i++){
            Vector3 a=c.GripAt(i/(float)n),e=c.GripAt((i+1)/(float)n);
            Strand(b,a,e,longSpan?.128f:.082f,i%5==1?splice:cord,.46f);
            Strand(b,a+Up(.143f),e+Up(.143f),.048f,winch);
            if(i%5==1)Strand(b,a,e+Up(.143f),.036f,fastener);
        }
        // Stock naval supports are low and join the grip at the same height.
        float bar=c.linear&&c.slot<0?FrontRecovery67.GripHeight+.143f:2.777f;
        float trim=2.777f-bar;
        foreach(var v in new[]{p,q}){
            float extra=(v==p?c.a.y:c.b.y)-v.y;
            b.B(v.x,v.y-.047f,v.z,1.403f,.031f,1.372f,winch);
            b.B(v.x,v.y-.021f,v.z,1.267f,.021f,1.228f,hoist);
            b.B(v.x,v.y-.006f,v.z,1.117f,.023f,1.073f,fastener);
            for(int s=-1;s<=1;s+=2){
                var post=v+Vector3.Cross(c.look,Vector3.up)*s*.809f;
                b.B(post.x,post.y+1.388f+(extra-trim)*.5f,post.z,.14f,2.973f+extra-trim,.14f,winch);
                b.B(post.x,post.y+1.77f+extra-trim,post.z,.188f,.527f,.184f,hoist);
                b.B(post.x,post.y+2.982f+extra-trim,post.z,.139f,.118f,.139f,0x62DFC8,.13f);
                Strand(b,post+Up(bar+extra),v+Up(bar+extra),.142f,hoist);
                if(s==1&&extra>0)Strand(b,post+Up(.443f),post+Up(extra+bar-.077f),.044f,splice);
            }
            b.B(v.x,v.y+2.632f+extra-trim,v.z,.312f,.363f,.312f,lineInk);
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
