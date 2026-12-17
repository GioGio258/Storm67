using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // The local loadout is persistent for each class. Every live unit has its own inventory.
    const int FirearmCount=12, Lob=12, Stim=13, Rocket=14, Torch=15, Pads=16, Satchel=17,
              Charge=18, Probe=19, Knife=20, Frag=21, Smoke=22;
    // Slot indices are save-game ids. Bind each model and display name together.
    // Art/ReadKits67.py + Art/KitBlocks67.py identify the meshes. A shared sound
    // or a derived preset in Speeds does not imply a shared weapon.
    static readonly (string model,string name,string category)[] armory={
        ("Drift","G36","突击步枪"),
        ("Pulse","M250","轻机枪"),
        ("Delta","M4A1","卡宾枪"),
        ("Vista","MRAD","狙击步枪"),
        ("Dash","Raging Hunter","左轮手枪"),
        ("Mist","P90","冲锋枪"),
        ("Lynx","185KSK","霰弹枪"),
        ("Brook","SVCh","精确射手步枪"),
        ("Kite","PW7A2","冲锋枪"),
        ("Reed","QBZ-192","卡宾枪"),
        ("Flint","AK4D","突击步枪"),
        ("Cedar","M87A1","霰弹枪"),
        ("Crag","榴弹发射器",""), ("Stim","肾上腺素针",""),
        ("Rocket","RPG-7 火箭筒","火箭筒"), ("Welder","焊枪",""),
        ("Reviver","起搏器",""), ("Bag","医疗补给包",""),
        ("Charge","C4 炸弹",""), ("Scan","探测仪",""),
        ("Blade","Karambit 爪刀","爪刀"), ("Gren","破片手雷",""), ("Fog","烟雾弹","")
    };
    static readonly string[] equipment=System.Array.ConvertAll(armory,i=>i.model);
    static readonly string[] marks=System.Array.ConvertAll(armory,i=>i.name);
    static readonly string[] gearType=System.Array.ConvertAll(armory,i=>i.category);
    static readonly int[] choices={0,1,2,3,5,6,7,8,9,10,11};
    static readonly int[] picks={0,1,2,3};
    static readonly int[,] pool={{0,6,9,2},{1,5,8,0},{2,11,8,9},{3,7,10,5}};
    static readonly int[] slot3={Lob,Pads,Rocket,Charge},slot4={Stim,Satchel,Torch,Probe};
    static readonly int[] allocations={3,0,3,4};
    static readonly int[] throws={2,2,1,1};
    static string ItemLabel(int k)=>marks[k];
    static string GearShort(int k)=>k>=FirearmCount&&gearType[k].Length>0?gearType[k]:ItemLabel(k);
    static string ClassGear(int role)=>ItemLabel(slot3[role])+"  /  "+ItemLabel(slot4[role]);
    static readonly string[] talents={"突击支援","战地救护","机械整备","侦察预警"};
    static readonly int[] capacity=new int[equipment.Length];
    static readonly float[] impact=new float[equipment.Length],delay=new float[equipment.Length],cycleTime=new float[equipment.Length];
    static readonly int[] lumen={0xFFF588,0xF5D589,0xFFC668,0xFCD5A6,0xFFEACD,0xFBE08A,0xFFE698,0xFCD581,0xFCC476,0xF5C788,0xF4C887,0xFFE08C};
    static int ItemFor(int role,int primary,int slot)=>slot==0?primary:slot==1?4:slot==2?slot3[role]:slot==3?slot4[role]:Knife;
    static bool Compact(int key)=>key==4||key>=Stim&&key!=Rocket;
    static bool Scope(int key)=>key==3||key==7;
    static bool WaterKit(int slot)=>TraversalRules67.WaterKit(slot);
    static bool FirearmReady(Unit a)=>TraversalRules67.CanUseFirearm(a.kit,a.swimming,a.cable!=null,
        a.cable!=null&&a.cable.line.crossing,a.cable!=null&&a.cable.joining);
    static string PrimaryName(int role)=>marks[picks[role]];
    static int MainChoice(int role,int delta){
        int i=System.Array.IndexOf(choices,picks[role]);
        return choices[(i+choices.Length+delta)%choices.Length];
    }
    void ChangePrimary(int d){
        picks[selected]=MainChoice(selected,d);
        Sound("equip",.389f);PreviewSoldier();
    }
    [System.Serializable] class ItemSpec {
        public int clip,voice;public float delay,power,refresh;public bool variant;
    }
    [System.Serializable] class ItemTable {public ItemSpec[] slots;}
    string[] shotSounds=new string[FirearmCount];
    void InitLoadouts(){
        PrepareHandArt();
        var values=JsonUtility.FromJson<ItemTable>(Resources.Load<TextAsset>("Tide/Speeds").text);
        for(int i=0;i<equipment.Length;i++){
            if(!models.ContainsKey(equipment[i]))throw new System.Exception("Missing 67 model "+equipment[i]);
            capacity[i]=1;cycleTime[i]=1;
            if(i>=FirearmCount)continue;
            var spec=stockItems[i]=values.slots[i];
            capacity[i]=spec.clip;impact[i]=spec.power;delay[i]=spec.delay;cycleTime[i]=spec.refresh;
            shotSounds[i]="shot"+spec.voice;
        }
        cycleTime[Lob]=1.85f;cycleTime[Rocket]=2.41f;
        for(int i=0;i<4;i++){
            var choice=exam?i:PlayerPrefs.GetInt("main67."+i,i);
            picks[i]=System.Array.IndexOf(choices,choice)>=0?choice:i;
        }
    }
    void MixedVoices(){
        using(var reader=new System.IO.BinaryReader(new System.IO.MemoryStream(Resources.Load<TextAsset>("Tide/Voices").bytes))){
            for(int j=0;j<9;j++){
                int length=reader.ReadInt32();
                var mix=new float[length];
                for(int i=0;i<length;i++)mix[i]=reader.ReadInt16()/32768f;
                var key="shot"+j;
                var shot=AudioClip.Create(key,length,1,Rate,false);shot.SetData(mix,0);fx[key]=shot;
            }
        }
        Clip("winch",.195f,t=>.228f*(Sin(t*2840+Sin(t*133)*4.18f)*.38f+Sin(t*847+Sin(t*51)*2))*Sin(PI*Clamp01(t/.195f))+.38f*Exp(-t*55)*Sin(t*7362));
        Clip("edge",.321f,t=>(Sin(1270*t+5923*t*t)+Sin(769*t-332*t*t)*.38f)*.47f*Sin(PI*Clamp01(t*3.1f))*Exp(-t*6f));
        Clip("help",.64f,t=>(Sin(t*4183)+Sin(t*5270)*.62f)*.366f*Exp(-3*t));
    }
    void Issue(Unit a){
        if(a==player)ClearPacks(a,false);
        a.primary=a==player?picks[a.role]:pool[a.role,(a.id/4+a.lives)%4];
        a.kit=0;a.chain=0;a.bloom=a.settleAt=a.nextGear=0;a.chamber=true;
        a.rounds[0]=capacity[a.primary];a.rounds[1]=capacity[4];
        a.reserve[0]=a.rounds[0]*(a.primary==1?2:4);a.reserve[1]=a.rounds[1]*4;
        a.tools=allocations[a.role];a.tosses=throws[a.role];
        a.stimEnd=a.toolAt=0;a.showItem=-1;
        if(a==player){
            examineEnd=throwEnd=knifeEnd=0;knifeSince=-1;quickSlot=-1;
            aiding=null;HelpFraction=0;suppliedUntil=0;
        }
    }
    void FinishCycle(Unit a){
        if(Launcher(a.Spell)&&a.tools>0){a.chamber=true;a.toolAt=0;}
        else if(a.kit<2){
            int add=Min(capacity[a.Spell]-a.Remaining,a.reserve[a.kit]);
            a.Remaining+=add;a.reserve[a.kit]-=add;
        }
        a.recharge=0;
    }
    void SelectKit(Unit a,int target){
        if(a.kit==target||target<0||target>4)return;
        a.kit=target;a.fireAt=Max(a.fireAt,Time.time+.204f);a.recharge=0;a.chain=0;a.bloom=a.settleAt=0;
        if(a==player){
            examineEnd=0;zoom=0;HelpFraction=0;aiding=null;
            SetGloves();Sound("equip",.52f);
            if(Launcher(a.Spell))ReloadTube(a);
        }
    }
    void Recharge(Unit a){
        if(Launcher(a.Spell)){ReloadTube(a);return;}
        if(a.kit>=2||a.Remaining>=capacity[a.Spell]||a.recharge>0)return;
        if(a.reserve[a.kit]<=0){
            if(a!=player&&a.kit==0)SelectKit(a,1);
            else if(a==player&&Time.time>dryNotice){dryNotice=Time.time+2.69f;Notify("弹药耗尽",1.3f);}
            return;
        }
        a.recharge=Time.time+cycleTime[a.Spell];a.chain=0;
        if(a==player){Sound("flux",.43f);examineEnd=0;}
        else if((Focus-a.Pos).sqrMagnitude<15*15)At("flux",a.Pos,.22f);
    }
    float dryNotice;
    string CrowdModel(int key){
        string id=equipment[key];
        return key<FirearmCount||key==Knife||key==Rocket?id+"LOD":id;
    }
    Transform Presented(Unit a){
        int k=a.Spell;
        if(a.showItem==k)return k==4?a.backupGear:a.mainGear;
        a.showItem=k;
        if(k!=4){
            string next=CrowdModel(k);
            if(a.mainGear.name!=next){
                a.mainGear.gameObject.SetActive(false);Destroy(a.mainGear.gameObject);
                a.mainGear=Make(next,default,0,a.rig,Coat(a.team)).transform;
            }
        }
        return k==4?a.backupGear:a.mainGear;
    }

}
