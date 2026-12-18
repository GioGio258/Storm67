using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

public partial class Frontline {
    // Slot 0 is the receiver's original installation. Keep its saved id empty,
    // including older saves which selected the same sight through the cycle key.
    readonly struct SightOption {
        internal readonly string id,title,Label;
        internal readonly float power;
        internal readonly bool iron;
        internal SightOption(string id,string title,float power,bool iron=false){
            this.id=id;this.title=title;this.power=power;this.iron=iron;
            Label=power.ToString("0.##")+"×";
        }
        internal int Band=>power<=2?0:power<=5?1:2;
    }
    struct SightSetup {
        internal int index,scale,mark,tint;
        internal float Size=>sightScale[scale];
        internal bool Same(SightSetup other)=>index==other.index&&scale==other.scale&&mark==other.mark&&tint==other.tint;
        internal static SightSetup Factory=>new SightSetup{scale=1};
    }
    static readonly float[] sightScale={1,1.2f,1.35f,1.5f};
    static readonly int[] markColours={0xFF5037,0x63FF8D,0xFFDA42,0x52EBFF,0xFFFFFF};
    static readonly string[] markLabels={"自动","光点","圈点","十字","尖角"};
    static readonly string[] bandLabels={"低倍","中倍","高倍"};
    readonly SightOption[][] sightList=new SightOption[FirearmCount][];
    readonly SightSetup[] installed=new SightSetup[FirearmCount],draft=new SightSetup[FirearmCount];
    readonly string[] sightKeys=new string[FirearmCount];
    string CurrentSight(int k)=>sightList[k][installed[k].index].id;

    void InitSights(){
        for(int k=0;k<FirearmCount;k++){
            InfantryTuning67.Get(k,out var gun);
            var rail=armLib==null?null:System.Array.Find(armLib.rails,r=>r.key==gun.key);
            string native=rail?.defaultSight;
            if(rail!=null&&string.IsNullOrEmpty(native)){
                if(gun.key=="MRAD")native="nfatacr_base";
                if(gun.key=="M250")native="vortexm157_base";
            }
            bool iron=rail!=null&&rail.ironSights;
            var list=new List<SightOption>();
            string original=iron?"机械瞄具":rail?.title??"标准瞄具";
            list.Add(new SightOption("",original,lenses[k].power,iron));
            if(rail!=null){
                foreach(var sight in armLib.sights){
                    if(sight.id==native||sight.zoom<=0||string.IsNullOrEmpty(sight.id)||!armLib.Has(sight.id+"_1p.mesh"))continue;
                    list.Add(new SightOption(sight.id,sight.title,sight.zoom));
                }
            }else{
                foreach(float mag in new[]{1f,1.25f,1.5f,1.75f,2f,3f,4f,5f,8f,10f}){
                    if(Approximately(mag,lenses[k].power))continue;
                    string type=mag<=2?"反射式瞄具":mag<=5?"战术瞄具":"精密瞄具";
                    list.Add(new SightOption("zoom"+RoundToInt(mag*100),type,mag));
                }
            }
            list.Sort(1,list.Count-1,Comparer<SightOption>.Create((a,b)=>a.power==b.power
                ?string.CompareOrdinal(a.id,b.id):a.power.CompareTo(b.power)));
            sightList[k]=list.ToArray();
            var config=SightSetup.Factory;
            string key=sightKeys[k]=(rail!=null?"sight67.":"stockSight67.")+gun.key;
            if(!exam&&!vr){
                config=RestoreSight(k,PlayerPrefs.GetString(key,""),PlayerPrefs.GetInt(key+".size",1),
                    PlayerPrefs.GetInt(key+".mark",0),PlayerPrefs.GetInt(key+".tint",0));
            }
            installed[k]=config;
            sightPowers[k]=list[config.index].power;
        }
    }
    SightSetup RestoreSight(int k,string id,int size,int mark,int tint)=>new SightSetup{
        index=Max(0,System.Array.FindIndex(sightList[k],s=>s.id==id)),
        scale=Clamp(size,0,sightScale.Length-1),
        mark=Clamp(mark,0,markLabels.Length-1),
        tint=Clamp(tint,0,markColours.Length-1)
    };
    bool ApplySight(int k,SightSetup config){
        var old=installed[k];
        if(config.Same(old))return true;
        var option=sightList[k][config.index];
        if(old.index!=config.index&&armViews.TryGetValue(k,out var view)){
            try{view.Mount(option.id,false);}
            catch(System.Exception e){
                Debug.LogWarning("Sight unavailable: "+e.Message);
                view.Mount(CurrentSight(k),false);
                return false;
            }
        }
        installed[k]=config;
        sightPowers[k]=option.power;
        if(!exam){
            string key=sightKeys[k];
            PlayerPrefs.SetString(key,option.id);
            PlayerPrefs.SetInt(key+".size",config.scale);
            PlayerPrefs.SetInt(key+".mark",config.mark);
            PlayerPrefs.SetInt(key+".tint",config.tint);
        }
        if(old.index!=config.index&&armLib!=null){
            if(k==showPrimary)showPrimary=-1;
            if(player!=null&&player.rig&&(player.primary==k||k==4)){
                var gun=k==4?player.backupGear:player.mainGear;
                if(gun){
                    var replacement=WeaponDisplay(k,player.rig,Coat(player.team),personal:true);
                    replacement.gameObject.SetActive(gun.gameObject.activeSelf);
                    gun.gameObject.SetActive(false);Destroy(gun.gameObject);
                    if(k==4)player.backupGear=replacement;else player.mainGear=replacement;
                }
            }
        }
        return true;
    }
    float showLensUntil;
    void CycleSight(Unit a,int step){
        int k=a.Spell;
        if(k<0||k>=FirearmCount||a.recharge>0||a.kit>1||a.glide||Seat!=null)return;
        var config=installed[k];var list=sightList[k];
        config.index=(config.index+step+list.Length)%list.Length;
        if(!ApplySight(k,config))return;
        showLensUntil=Time.time+2;Sound("equip",.33f);
    }
}
