using UnityEngine;
using static UnityEngine.Mathf;

public partial class Frontline {
    readonly struct SightOption {
        internal readonly string id,title,Label,pattern;
        internal readonly float power;
        internal bool iron=>id=="iron";
        internal SightOption(string id,string title,float power,string pattern){
            this.id=id;this.title=title;this.power=power;this.pattern=pattern;
            Label=power.ToString("0.##",System.Globalization.CultureInfo.InvariantCulture)+"×";
        }
    }
    // One ascending list drives both the bench and the quick switch on every weapon.
    static readonly SightOption[] sightList={
        new SightOption("iron","机械瞄具",1,"准星"),
        new SightOption("mepro22_base","Mepro 22",1.25f,"弧点"),
        new SightOption("eotechxps3_base","EOTech XPS3",1.5f,"全息环"),
        new SightOption("trijiconmro_tall","Trijicon MRO",1.75f,"尖角"),
        new SightOption("compm5b_nocaps","CompM5b",2,"三线点"),
        new SightOption("bravo3x_base","BRAVO3X",3,"马蹄环"),
        new SightOption("elcan4x_base","ELCAN",4,"粗细十字"),
        new SightOption("eotechg45_base","EOTech G45",5,"阶梯"),
        new SightOption("nx84_base","NX8",8,"密位十字"),
        new SightOption("nfatacr_base","Nightforce ATACR",10,"网格")
    };
    struct SightSetup {
        internal int index,scale,mark,tint;
        internal float Size=>sightScale[scale];
        internal bool Same(SightSetup other)=>index==other.index&&scale==other.scale&&mark==other.mark&&tint==other.tint;
        internal static SightSetup Iron=>new SightSetup{scale=1};
    }
    static readonly float[] sightScale={1,1.2f,1.35f,1.5f};
    static readonly int[] markColours={0xFF5037,0x63FF8D,0xFFDA42,0x52EBFF,0xFFFFFF};
    static readonly string[] markLabels={"自动","光点","圈点","十字","尖角"};

    readonly SightSetup[] installed=new SightSetup[FirearmCount],draft=new SightSetup[FirearmCount];
    readonly string[] sightKeys=new string[FirearmCount];
    string CurrentSight(int k)=>sightList[installed[k].index].id;

    void InitSights(){
        for(int k=0;k<FirearmCount;k++){
            InfantryTuning67.Get(k,out var gun);
            string key=sightKeys[k]=(armLib!=null?"sight67.":"stockSight67.")+gun.key;
            var config=SightSetup.Iron;
            if(!exam&&!vr&&PlayerPrefs.HasKey(key)){
                var saved=PlayerPrefs.GetString(key);
                config=RestoreSight(k,saved,PlayerPrefs.GetInt(key+".size",1),
                    PlayerPrefs.GetInt(key+".mark",0),PlayerPrefs.GetInt(key+".tint",0));
                if(saved!=sightList[config.index].id)PlayerPrefs.SetString(key,sightList[config.index].id);
            }
            installed[k]=config;
            if(!vr)sightPowers[k]=sightList[config.index].power;
        }
    }
    // The old empty ID represented the weapon's tuned magnification. Mesh IDs and
    // stock zoom IDs must migrate even after the original mesh pack is replaced.
    static int SavedOptic(int k,string id){
        int exact=System.Array.FindIndex(sightList,s=>s.id==id);
        if(exact>=0)return exact;
        int zoom;
        switch(id){
            case "": zoom=RoundToInt(lenses[k].power*100);break;
            case "vortexm157_base": return 0;
            case "eotechg43_base": zoom=300;break;
            case "m145mgo_base": case "steinert536_base":
            case "trijiconsdo_base": case "trijiconvcog_nocap": zoom=400;break;
            case "mark4m2_base": case "sbpmii_base": zoom=800;break;
            default:
                if(id==null||!id.StartsWith("zoom",System.StringComparison.Ordinal)||!int.TryParse(id.Substring(4),out zoom))return 0;
                break;
        }
        return Max(0,System.Array.FindIndex(sightList,s=>RoundToInt(s.power*100)==zoom));
    }
    SightSetup RestoreSight(int k,string id,int size,int mark,int tint)=>new SightSetup{
        index=SavedOptic(k,id),
        scale=Clamp(size,0,sightScale.Length-1),
        mark=Clamp(mark,0,markLabels.Length-1),
        tint=Clamp(tint,0,markColours.Length-1)
    };
    bool ApplySight(int k,SightSetup config){
        var old=installed[k];
        if(config.Same(old))return true;
        var option=sightList[config.index];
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
        var config=installed[k];var list=sightList;
        config.index=(config.index+step+list.Length)%list.Length;
        if(!ApplySight(k,config))return;
        showLensUntil=Time.time+2;Sound("equip",.33f);
    }
}
