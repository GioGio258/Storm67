using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline {
    // Character and weapon libraries have independent lifetimes. A freshly
    // exported avatar is usable even on a machine without custom weapons.
    ArmLibrary67 armLib,wardrobe;
    ArmLibrary67 Characters=>wardrobe??armLib;
    bool SourceActors67=>wardrobe!=null&&wardrobe.players.Length==5;
    static ArmLibrary67 OpenLibrary67(string name,bool actors){
        string path=System.IO.Path.Combine(Application.streamingAssetsPath,name);
        if(!System.IO.File.Exists(path))return null;
        try{return new ArmLibrary67(path,actors);}
        catch(System.Exception e){Debug.LogWarning(name+" disabled: "+e.Message);return null;}
    }
    readonly Dictionary<int,ArmView67> armViews=new Dictionary<int,ArmView67>();
    readonly Dictionary<int,GameObject> displayGuns=new Dictionary<int,GameObject>();
    readonly HashSet<int> invalidViews=new HashSet<int>();
    static readonly float[] sightPowers=new float[FirearmCount];
    ArmView67 shownArm;
    bool ActiveArmView=>shownArm!=null&&shownArm.root&&shownArm.root.gameObject.activeSelf;
    Vector3 ArmMuzzle(Vector3 alt)=>shownArm.Muzzle(alt);
    void OpenArmPack(){
        System.Array.Clear(sightPowers,0,sightPowers.Length);
        if(vr)return;
        blade67=BladeLibrary67.Open(Command("-stockarms"));
        if(!Command("-stockarms")){
            wardrobe=OpenLibrary67("LocalBody67.pack",true);
            armLib=OpenLibrary67("LocalArms67.pack",false);
        }
        if(Characters==null)wardrobe=OpenLibrary67("Patrol67.pack",true);
        if(armLib!=null)Debug.Log("S67_LOCAL_ARMS ready");
        Debug.Log("S67_RIG "+(SourceActors67?"Blender":armLib!=null?"Legacy":wardrobe!=null?"Patrol":"Equipment only"));
    }
    void CloseArmPack(){
        ReleaseSightPreview();
        ResetLocalActor();blade67?.Dispose();blade67=null;wardrobe?.Dispose();wardrobe=null;
        foreach(var t in displayGuns.Values)if(t)Destroy(t);
        ArmView67.ResetLens();displayGuns.Clear();armLib?.Dispose();armLib=null;
    }
    void InstallArmAudio(){
        if(armLib==null)return;
        for(int k=0;k<FirearmCount;k++){
            if(!InfantryTuning67.Get(k,out var p))continue;
            try{
                string fire="localFire"+k,mag="localMag"+k;
                fx[fire]=armLib.Clip(p.key+"Fire");
                fx[mag]=armLib.Clip(p.key+"Reload");
                shotSounds[k]=fire;reloadClips[k]=mag;
            }catch(System.Exception e){Debug.LogWarning("Stock audio "+p.key+": "+e.Message);}
        }
    }
    void HideArmView(){
        if(shownArm!=null&&shownArm.root){shownArm.root.gameObject.SetActive(false);ArmView67.ResetLens();}
        shownArm=null;
    }
    ArmView67 ObtainArm(int k){
        if(armViews.TryGetValue(k,out var result))return result;
        if(invalidViews.Contains(k)||!InfantryTuning67.Get(k,out var t))return null;
        var root=ArmLibrary67.Node("Local "+t.key,cam.transform);
        root.gameObject.layer=PersonalLayer;root.gameObject.SetActive(false);
        try{
            result=new ArmView67(armLib,t.key,root,false,CurrentSight(k),Characters);
            armViews.Add(k,result);return result;
        }catch(System.Exception error){
            invalidViews.Add(k);Destroy(root.gameObject);Debug.LogWarning("Stock view "+t.key+": "+error);return null;
        }
    }
    bool ArmFrame(float dt,float amount){
        if(armLib==null||!active||Seat!=null||third&&!GlassView||player.glide||player.swimming&&!WaterKit(player.kit)||
           cuff!=player.Spell||player.kit>1||!FirearmReady(player)){HideArmView();return false;}
        var view=ObtainArm(cuff);
        if(view==null){HideArmView();return false;}
        if(view!=shownArm){
            HideArmView();ShowToolSkin(false);shownArm=view;
            view.root.gameObject.SetActive(true);
            hand.gameObject.SetActive(false);glove.SetActive(false);hold.SetActive(false);
        }
        int k=cuff;
        float age=k==player.shotKey?Time.time-player.lastShot:100;
        bool loading=player.recharge>Time.time;
        float ads=loading?0:SmoothStep(0,1,zoom);
        float raise=Clamp01(1-(Time.time-equipTime)*4.57f);
        string clip="射击";float phase=0,lift=0;
        if(loading){
            clip=player.reloadWasEmpty?"空仓换弹":"战术换弹";
            phase=ReloadFraction(player,k);
            if(k==11)phase=ShellFilm(player,phase);
            lift=.055f*SmoothStep(0,1,Min(phase,1-phase)/.16f);
        }
        else if((k==3||k==11)&&age<delay[k])phase=age/delay[k];
        else if(age<.16f)phase=.27f*age/.16f;
        else if(ads>.001f){clip="开镜";phase=ads*.45f;}
        sprintBlend=MoveTowards(sprintBlend,player.sprinting&&!aiming&&!loading?1:0,dt*6.8f);
        float run=sprintBlend*(1-ads),check=Reviewing?InspectPulse():0;
        float stride=amount*(1-ads);
        var bob=V(.009f*Sin(moveBob*.5f)*stride-.045f*check,
            .007f*Cos(moveBob)*stride+lift-.073f*run-.14f*raise+.052f*check,-.025f*blow*(1-ads)+.045f*check);
        view.Frame(clip,phase,ads,bob,Quaternion.Euler(18*raise+11*run-8*check,-32*run-51*check,
            -12*run+16*check*Sin((examineEnd-Time.time)*3)),installed[k].Size);
        return true;
    }
    // Bake rigid low-detail pieces once per slot. Crowd instances share all meshes and materials.
    Transform WeaponDisplay(int k,Transform parent,int coat,bool lobby=false,bool personal=false){
        string name=lobby?equipment[k]:CrowdModel(k);
        if(k==Knife&&blade67!=null)return blade67.Instance(name,parent).transform;
        if(armLib!=null&&InfantryTuning67.Get(k,out var t)){
            if((lobby||personal)&&installed[k].index!=0){
                // Only the owner gets the personalised mount. Crowd meshes stay shared.
                var gun=ArmLibrary67.Node(name,parent);
                try{
                    var view=new ArmView67(armLib,t.key,ArmLibrary67.Node(t.key,gun),true,CurrentSight(k));
                    if(k==11&&view.PlaceMuzzleMarker())view.root.Find("DisplayMuzzle67").SetParent(gun,true);
                    return gun;
                }catch(System.Exception e){
                    Destroy(gun.gameObject);Debug.LogWarning("Sight display "+t.key+": "+e.Message);
                }
            }
            if(!displayGuns.TryGetValue(k,out var template)){
                var source=ArmLibrary67.Node(t.key,null);
                source.gameObject.SetActive(false);
                try{
                    var view=new ArmView67(armLib,t.key,source,true,null);
                    bool trackedTip=k==11&&view.PlaceMuzzleMarker();
                    var surfaces=new Dictionary<Material,List<CombineInstance>>();
                    source.gameObject.SetActive(true);
                    foreach(var m in source.GetComponentsInChildren<MeshFilter>()){
                        var material=m.GetComponent<Renderer>().sharedMaterial;
                        if(!surfaces.TryGetValue(material,out var list))surfaces[material]=list=new List<CombineInstance>();
                        list.Add(new CombineInstance{mesh=m.sharedMesh,transform=m.transform.localToWorldMatrix});
                    }
                    template=new GameObject("Display "+t.key);template.SetActive(false);
                    if(trackedTip){
                        var tip=ArmLibrary67.Node("DisplayMuzzle67",template.transform);
                        tip.localPosition=source.transform.Find("DisplayMuzzle67").position;
                    }
                    foreach(var pair in surfaces){
                        var merged=armLib.Own(new Mesh{indexFormat=UnityEngine.Rendering.IndexFormat.UInt32});
                        merged.CombineMeshes(pair.Value.ToArray(),true,true);
                        var node=ArmLibrary67.Node("Piece",template.transform).gameObject;
                        node.AddComponent<MeshFilter>().sharedMesh=merged;
                        var r=node.AddComponent<MeshRenderer>();r.sharedMaterial=pair.Key;
                        r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                }catch(System.Exception e){Debug.LogWarning("Stock display "+t.key+": "+e.Message);if(template)Destroy(template);template=null;}
                source.gameObject.SetActive(false);Destroy(source.gameObject);displayGuns[k]=template;
            }
            if(template){
                var o=Instantiate(template,parent,false);o.name=name;o.SetActive(true);return o.transform;
            }
        }
        var stock=Make(!vr&&(k==Rover||k==ScoutToy)?HandKitModel(k):name,default,0,parent,coat).transform;
        stock.name=name;return stock;
    }
}
