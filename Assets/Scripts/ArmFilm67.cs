using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static ArmLibrary67;

// Tracks are in absolute rig space. Rigid meshes are authored at bind; skin joints use absolute frames.
internal sealed class ArmFilm67 {
    struct Key {
        public Vector3 p,scale;
        public Quaternion q;
        public bool visible;
    }
    readonly Dictionary<string,Key[]> films=new Dictionary<string,Key[]>();
    readonly Dictionary<string,Vector3> anchors=new Dictionary<string,Vector3>();
    readonly Dictionary<string,Quaternion> anchorRot=new Dictionary<string,Quaternion>();
    readonly Transform[] nodes;
    readonly Key[] bind;
    readonly bool[] rigid;
    readonly bool parts;
    internal Vector3 Anchor(string name)=>anchors.TryGetValue(name,out var p)?p:default;
    internal bool AnchorPose(string name,out Vector3 p,out Quaternion q){
        q=Quaternion.identity;
        return anchors.TryGetValue(name,out p)&&anchorRot.TryGetValue(name,out q);
    }
    internal ArmFilm67(ArmLibrary67 lib,string model,Transform root,Dictionary<string,Transform> joints,bool extras){
        parts=extras;
        using(var r=lib.Reader(model+".anim")){
            int n=Count(r,512),c=Count(r,96);
            nodes=new Transform[n];bind=new Key[n];rigid=new bool[n];
            for(int i=0;i<n;i++){
                string name=Name(r);
                nodes[i]=Joint(joints,name,root);
                if(extras)continue;
                rigid[i]=name.StartsWith("Wep_")&&name!="Wep_Muzzle_FX";
                bind[i]=new Key{p=Vec(r),q=Quaternion.Inverse(Rot(r))};
                anchors[name]=bind[i].p;anchorRot[name]=Quaternion.Inverse(bind[i].q);
            }
            for(int k=0;k<c;k++){
                string name=Name(r);int frames=Count(r,4096);
                if(!extras)r.ReadSingle();
                if(frames==0||n*frames>500000)throw new System.IO.InvalidDataException(name);
                var film=films[name]=new Key[n*frames];
                for(int i=0;i<film.Length;i++){
                    film[i].p=Vec(r);film[i].q=Rot(r);
                    if(extras){film[i].scale=Vec(r);film[i].visible=r.ReadBoolean();}
                }
            }
        }
    }
    // Optional blend used only by the imported locomotion rig. Store raw film data,
    // not the offsets its caller applies afterwards to fit the first-person view.
    Key[] travelLast,travelFrom;
    string travelState;
    float travelBlend;
    internal void Travel(string state,string clip,float phase,float dt,bool loop){
        if(travelLast==null){travelLast=new Key[nodes.Length];travelFrom=new Key[nodes.Length];travelBlend=1;}
        else if(travelState!=state){
            System.Array.Copy(travelLast,travelFrom,nodes.Length);
            travelBlend=0;
        }
        travelState=state;
        travelBlend=Min(1,travelBlend+dt/.185f);
        if(clip==null||!films.ContainsKey(clip))Rest();
        else Play(clip,phase,loop:loop);
        float t=SmoothStep(0,1,travelBlend);
        for(int i=0;i<nodes.Length;i++){
            var node=nodes[i];
            var p=node.localPosition;var q=node.localRotation;
            if(t<1){p=Vector3.Lerp(travelFrom[i].p,p,t);q=Quaternion.Slerp(travelFrom[i].q,q,t);}
            travelLast[i]=new Key{p=p,q=q};
            node.SetLocalPositionAndRotation(p,q);
        }
    }
    internal void Rest(){
        for(int i=0;i<nodes.Length;i++)nodes[i].SetLocalPositionAndRotation(bind[i].p,Quaternion.Inverse(bind[i].q));
    }
    internal void Play(string clip,float phase,bool hide=false,bool loop=false){
        if(!films.TryGetValue(clip,out var film))return;
        int n=nodes.Length,last=film.Length/n-1;
        float seam=loop?LegMotion67.LoopTail(phase):0;
        float pos=(loop?Clamp(phase,0,LegMotion67.LoopSeam):Clamp01(phase))*last;
        int first=(int)pos,next=Min(last,first+1);
        float t=pos-first;
        for(int i=0;i<n;i++){
            var node=nodes[i];
            var a=film[first*n+i];var b=film[next*n+i];
            if(parts){
                bool enabled=!hide&&(t<.5f?a.visible:b.visible);
                if(node.gameObject.activeSelf!=enabled)node.gameObject.SetActive(enabled);
                if(!enabled)continue;
                if(!a.visible)a=b;else if(!b.visible)b=a;
                node.localScale=Vector3.Lerp(a.scale,b.scale,t);
            }
            var p=Vector3.Lerp(a.p,b.p,t);
            var q=Quaternion.Slerp(a.q,b.q,t);
            if(seam>0){p=Vector3.Lerp(p,film[i].p,seam);q=Quaternion.Slerp(q,film[i].q,seam);}
            if(rigid[i]){q*=bind[i].q;p-=q*bind[i].p;}
            node.SetLocalPositionAndRotation(p,q);
        }
    }
}

internal sealed class ArmView67 {
    internal readonly Transform root;
    internal readonly string key;
    internal readonly Dictionary<string,Transform> joints=new Dictionary<string,Transform>();
    readonly ArmLibrary67 lib;
    readonly ArmFilm67 body,parts;
    readonly Transform align,magazine,muzzle;
    Transform cedarTube;
    Vector3 cedarHome,cedarLift,cedarTip;
    List<(Transform node,Vector3 home)> cedarTrim;
    readonly Rail rail;
    float aperture;
    internal float Opening{get;private set;}
    static readonly int holeID=Shader.PropertyToID("_ScopeRadius67");
    static readonly int sizeID=Shader.PropertyToID("_AimScale67");
    internal static void ResetLens(){Shader.SetGlobalFloat(holeID,0);Shader.SetGlobalFloat(sizeID,0);}

    // Seat new receivers using the rail under the mounting shoe, not the highest point of the barrel.
    float RailTop(Vector3 at){
        float top=float.NegativeInfinity;
        foreach(var piece in align.GetComponentsInChildren<MeshFilter>(true)){
            if(!piece.transform.parent.gameObject.activeSelf||piece.transform.parent!=align)continue;
            var matrix=Matrix4x4.TRS(piece.transform.localPosition,piece.transform.localRotation,piece.transform.localScale);
            foreach(var vertex in piece.sharedMesh.vertices){
                var v=matrix.MultiplyPoint3x4(vertex);
                if(Abs(v.x-at.x)<.018f&&Abs(v.z-at.z)<.043f)top=Max(top,v.y);
            }
        }
        return top;
    }
    Transform sight;
    Vector3 centre,hip;
    Quaternion axis;
    float relief;
    static readonly Quaternion Hold=Quaternion.Euler(1,-3,0);
    internal Vector3 Muzzle(Vector3 alt)=>cedarTube?cedarTube.TransformPoint(cedarTip):muzzle?muzzle.position:alt;
    internal ArmView67(ArmLibrary67 lib,string key,Transform root,bool world,string scope,ArmLibrary67 characters=null){
        this.root=root;this.lib=lib;this.key=key;
        bool lod=world&&lib.Has(key+"LOD.mesh");
        lib.Model(lod?key+"LOD":key,root,joints,!world);
        body=new ArmFilm67(lib,key,root,joints,false);
        align=joints["Wep_Align"];
        if(key=="M87A1"){
            body.Play("射击",0);
            CorrectCedarDisplay();
        }
        joints.TryGetValue("Wep_Muzzle_FX",out muzzle);
        if(joints.TryGetValue("Wep_Align_body",out var housing))housing.SetParent(align,false);
        if(!world){
            var person=characters??lib;
            person.Model("Arms"+person.actor,root,joints,true);
        }
        if(!lod&&lib.Has(key+"Parts.anim")){
            lib.Model(key+"Parts",root,joints,!world);
            parts=new ArmFilm67(lib,key+"Parts",root,joints,true);
            if(joints.TryGetValue("M250_FeedCover",out var cover))cover.SetParent(align,false);
        }
        if(joints.TryGetValue("StaticParts",out var stationary)){
            stationary.SetParent(align,false);
            if(key=="M250"&&!lod)stationary.gameObject.SetActive(false);
            else if(parts!=null)magazine=stationary;
        }
        rail=System.Array.Find(lib.rails,r=>r.key==key);
        Mount(scope,world);
        if(world)root.localPosition=-body.Anchor("Wep_Align")+new Vector3(0,-.05f,-.06f);
    }
    void CorrectCedarDisplay(){
        // Some packs expose the long, bead-bearing surface below the short tube.
        // Compare only these separate forward parts; don't shift the receiver or optics.
        var surfaces=new List<(MeshFilter mesh,Bounds bounds)>();
        var trim=new List<(MeshFilter mesh,Bounds bounds)>();
        foreach(var m in root.GetComponentsInChildren<MeshFilter>(true)){
            if(!m.sharedMesh)continue;
            var b=m.sharedMesh.bounds;
            var pose=align.worldToLocalMatrix*m.transform.localToWorldMatrix;
            var box=new Bounds(pose.MultiplyPoint3x4(b.center),Vector3.zero);
            for(int i=0;i<8;i++)box.Encapsulate(pose.MultiplyPoint3x4(b.center+new Vector3(
                (i&1)==0?-b.extents.x:b.extents.x,(i&2)==0?-b.extents.y:b.extents.y,(i&4)==0?-b.extents.z:b.extents.z)));
            if(CedarDisplay67.Tube(box.size.x,box.size.y,box.size.z))surfaces.Add((m,box));
            else if(box.size.z<.11f&&box.size.x<.10f)trim.Add((m,box));
        }
        float tip=float.NegativeInfinity;
        foreach(var s in surfaces)tip=Max(tip,s.bounds.max.z);
        float closest=float.PositiveInfinity;
        Bounds original=default;
        foreach(var a in surfaces){
            if(tip-a.bounds.max.z>.015f)continue;
            foreach(var b in surfaces){
                if(a.mesh==b.mesh||a.bounds.min.z>b.bounds.max.z-.09f)continue;
                float lateral=Abs(a.bounds.center.x-b.bounds.center.x);
                float raise=CedarDisplay67.Rise(a.bounds.center.y,b.bounds.center.y,a.bounds.max.z-b.bounds.max.z,lateral);
                float score=lateral+.25f*Abs(a.bounds.min.z-b.bounds.min.z);
                if(raise<=0||score>=closest)continue;
                closest=score;original=a.bounds;cedarTube=a.mesh.transform;cedarHome=cedarTube.localPosition;
                cedarLift=Vector3.up*raise;
                // Keep the flash on the tip of the same piece during reload or recoil.
                var plane=new Vector3(a.bounds.center.x,a.bounds.center.y,a.bounds.max.z);
                cedarTip=cedarTube.InverseTransformPoint(align.TransformPoint(plane));
            }
        }
        if(cedarTube){
            cedarTrim=new List<(Transform node,Vector3 home)>();
            foreach(var t in trim){
                var b=t.bounds;var node=t.mesh.transform;
                if(node.IsChildOf(cedarTube)||Abs(b.center.x-original.center.x)>.034f||
                    b.min.z<original.max.z-.13f||b.max.z>original.max.z+.028f||
                    b.min.y<original.min.y-.014f||b.min.y>original.max.y+.025f)continue;
                cedarTrim.Add((node,node.localPosition));
            }
        }
        PlaceCedarDisplay();
    }
    void PlaceCedarDisplay(){
        if(!cedarTube)return;
        var shift=align.TransformVector(cedarLift);
        cedarTube.localPosition=cedarHome+cedarTube.parent.InverseTransformVector(shift);
        foreach(var (node,home) in cedarTrim)node.localPosition=home+node.parent.InverseTransformVector(shift);
    }
    internal bool CedarCorrected=>cedarTube!=null;
    internal bool PlaceMuzzleMarker(){
        if(!cedarTube)return false;
        var node=Node("DisplayMuzzle67",root);
        node.position=Muzzle(node.position);
        return true;
    }
    internal void Mount(string id,bool world){
        if(sight){sight.gameObject.SetActive(false);Object.Destroy(sight.gameObject);}
        Pose("射击",0);
        if(rail==null)throw new System.IO.InvalidDataException("Missing sight rail "+key);
        bool iron=string.IsNullOrEmpty(id)||id=="iron";
        var option=iron?null:System.Array.Find(lib.sights,s=>s.id==id);
        if(!iron&&option==null)throw new System.IO.InvalidDataException("Unknown optic "+id);
        bool addIrons=iron&&!rail.ironSights;
        sight=Node("Sight",joints[rail.mount]);
        if(addIrons)lib.IronMount(sight,!world);
        else{
            string mesh=iron?"Optic"+key:id+(world&&lib.Has(id+"_3p.mesh")?"_3p":"_1p");
            lib.Model(mesh,sight,new Dictionary<string,Transform>(),!world);
        }
        if(id=="eotechg45_base")SightFinish(new Color(.31f,.34f,.36f,1));
        var pos=rail.position;
        float size=rail.scale,rise=option?.riserHeight??0;
        bool hasAxis=rail.railForward.sqrMagnitude>.25f;
        var q=hasAxis?Quaternion.LookRotation(rail.railForward,rail.railUp):Quaternion.identity;
        // The 590 receiver is canted in bind space. Use the measured top rail
        // normal and the barrel direction for both the ring and aftermarket feet.
        if(key=="M87A1"&&!hasAxis){
            q=Quaternion.LookRotation(new Vector3(.0522f,.01345f,.9985f),new Vector3(-.109f,.994f,-.0077f));
            if(option==null)pos.x=.03644f;
        }
        centre=addIrons?new Vector3(0,.038f,-.044f):option?.aim??rail.aim;
        if(option!=null&&option.eyeRelief>0&&rail.lowSightRail!=Vector3.zero){
            var tilt=Quaternion.Euler(rail.lowSightPitch,0,0);
            pos=rail.lowSightRail+tilt*(hasAxis?rail.railForward.normalized:Vector3.forward)*.014f;
            q*=tilt;size*=.91f;rise=(rise+centre.y)/.91f-centre.y;
        }
        if(rail.autoSeat&&!(option!=null&&option.eyeRelief>0)){
            float top=RailTop(pos);
            if(!float.IsInfinity(top))pos.y=top+(key=="M87A1"&&option==null?.0049f:-.0015f);
        }
        aperture=0;
        sight.SetLocalPositionAndRotation(pos+q*Vector3.up*(rise*size),q);
        sight.localScale=Vector3.one*size;
        axis=Quaternion.identity;
        relief=.102f*size;
        if(iron&&rail.ironSights)AlignIrons();
        if(option!=null){
            // The housing has its own projection. Match eye relief to the measured
            // eyepiece, so receiver scale cannot shrink the usable opening.
            if(option.tube){
                aperture=option.zoom>=10?.216f:option.zoom>=8?.202f:option.zoom>=5?.177f:option.zoom>=4?.168f:.156f;
                relief=option.diameter*size*.334f/aperture;
            }else{
                float move=id=="mepro22_base"?.72f:id=="eotechxps3_base"?.79f:id=="trijiconmro_tall"?.74f:.68f;
                relief=(option.eyeRelief+.018f)*move*size/.91f;
            }
        }
        var target=key=="P90"?new Vector3(.13f,-.075f,.54f):new Vector3(.132f,-.104f,.355f);
        hip=target-Hold*root.InverseTransformPoint(sight.TransformPoint(centre));
    }
    // Aim through the actual rear aperture to the front blade, in the sight's
    // own coordinates. The shotgun's blade is part of the angled barrel.
    void AlignIrons(){
        if(key=="SVCh"){
            centre=new Vector3(.000079f,.05216f,-.263248f);
            axis=Quaternion.LookRotation(new Vector3(.000079f,.052097f,.2767f)-centre);
            relief=.048f;
        }else if(key=="M87A1"){
            centre=new Vector3(-.00018f,.00166f,-.00006f);
            var blade=new Vector3(.06874f,1.32568f,.801f);
            axis=Quaternion.LookRotation(sight.InverseTransformPoint(align.TransformPoint(blade))-centre);
            relief=.054f;
        }else if(key=="RagingHunter"){
            centre=new Vector3(.00046f,.01161f,-.07845f);
            axis=Quaternion.LookRotation(rail.front-centre);
            relief=.068f;
            SightFinish(new Color(.35f,.38f,.41f,1));
        }
    }
    void SightFinish(Color colour){
        var tint=new MaterialPropertyBlock();
        tint.SetColor("_Color",colour);
        foreach(var r in sight.GetComponentsInChildren<Renderer>(true))r.SetPropertyBlock(tint);
    }
    void Pose(string clip,float phase){
        body.Play(clip,phase);
        PlaceCedarDisplay();
        bool stationary=magazine&&(clip=="射击"||clip=="开镜");
        if(magazine&&magazine.gameObject.activeSelf!=stationary)magazine.gameObject.SetActive(stationary);
        parts?.Play(clip,phase,stationary);
    }
    internal void Frame(string clip,float phase,float ads,Vector3 bob,Quaternion sway,float size){
        Pose(clip,phase);
        float scale=Lerp(1,size,ads);
        Opening=aperture*scale;
        Shader.SetGlobalFloat(sizeID,scale-1);
        Shader.SetGlobalFloat(holeID,Opening*SmoothStep(0,1,InverseLerp(.92f,1,ads)));
        sway=Quaternion.Slerp(sway,Quaternion.identity,ads);
        var basePos=hip+bob;var baseRot=Hold;
        if(ads>.001f&&sight){
            Vector3 at=root.InverseTransformPoint(sight.TransformPoint(centre));
            Quaternion q=Quaternion.Inverse(Quaternion.Inverse(root.rotation)*sight.rotation*axis);
            basePos=Vector3.Lerp(basePos,Vector3.forward*relief-q*at,ads);
            baseRot=Quaternion.Slerp(Hold,q,ads);
        }
        var pivot=basePos+baseRot*body.Anchor("Wep_Align");
        root.SetLocalPositionAndRotation(pivot+sway*(basePos-pivot),sway*baseRot);
    }
}
