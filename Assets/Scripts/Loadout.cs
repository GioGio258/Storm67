using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // The local loadout is persistent for each class. Every live unit has its own inventory.
    const int FirearmCount=12, Lob=12, Stim=13, Rocket=14, Torch=15, Pads=16, Satchel=17,
              Charge=18, Probe=19, Knife=20, Frag=21, Smoke=22,
              Relay=23, SmokeRound=24, Rover=25, ScoutToy=26, KitMine=27;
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
        ("Blade","Karambit 爪子刀","爪子刀"), ("Gren","破片手雷",""), ("Fog","烟雾弹",""),
        ("Scan","复活信标","信标"), ("Crag","烟雾榴弹炮","烟雾炮"),
        ("Case","工程无人车","无人车"), ("Scan","侦察无人机","无人机"), ("Charge","地雷","")
    };
    static readonly string[] equipment=System.Array.ConvertAll(armory,i=>i.model);
    static readonly string[] marks=System.Array.ConvertAll(armory,i=>i.name);
    static readonly string[] gearType=System.Array.ConvertAll(armory,i=>i.category);
    static readonly int[] choices={0,1,2,3,5,6,7,8,9,10,11};
    static readonly int[] picks={0,1,2,3};
    static readonly int[,] pool={{0,6,9,2},{1,5,8,0},{2,11,8,9},{3,7,10,5}};
    static readonly int[] slot3={Lob,Pads,Rocket,Charge},slot4={Relay,SmokeRound,Rover,ScoutToy},slotX={Stim,Satchel,Torch,Probe};
    static readonly int[] allocations={3,0,3,4};
    static readonly int[] throws={2,2,1,1};
    static string ItemLabel(int k)=>marks[k];
    static string GearShort(int k)=>k>=FirearmCount&&gearType[k].Length>0?gearType[k]:ItemLabel(k);
    static string ClassGear(int role)=>GearShort(slot3[role])+" / "+GearShort(slot4[role])+" / "+GearShort(slotX[role]);
    static readonly string[] talents={"突击支援","战地救护","机械整备","侦察预警"};
    static readonly int[] capacity=new int[equipment.Length];
    static readonly float[] impact=new float[equipment.Length],delay=new float[equipment.Length],cycleTime=new float[equipment.Length];
    static readonly int[] lumen={0xFFF588,0xF5D589,0xFFC668,0xFCD5A6,0xFFEACD,0xFBE08A,0xFFE698,0xFCD581,0xFCC476,0xF5C788,0xF4C887,0xFFE08C};
    static int ItemFor(int role,int primary,int slot)=>slot==0?primary:slot==1?4:slot==2?slot3[role]:slot==3?slot4[role]:slot==5&&role==2?Torch:Knife;
    static bool Compact(int key)=>key==4||key>=Stim&&key!=Rocket&&key!=SmokeRound;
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
        InfantryTuning67.Load();
        PrepareHandArt();
        var values=JsonUtility.FromJson<ItemTable>(Resources.Load<TextAsset>("Tide/Speeds").text);
        for(int i=0;i<equipment.Length;i++){
            if(!models.ContainsKey(equipment[i]))throw new System.Exception("Missing 67 model "+equipment[i]);
            capacity[i]=1;cycleTime[i]=1;
            if(i>=FirearmCount)continue;
            var spec=stockItems[i]=values.slots[i];
            if(InfantryTuning67.Get(i,out var tune)){
                spec.clip=tune.clip;spec.power=tune.near;spec.delay=tune.interval;spec.refresh=tune.tactical;
                var old=lenses[i];
                lenses[i]=new LensSpec(tune.optic,1000*InfantryTuning67.Cone(tune.hip),1000*InfantryTuning67.Cone(tune.sight),
                    1000*InfantryTuning67.Cone(tune.hipBloom),1000*InfantryTuning67.Cone(tune.cap),1000*InfantryTuning67.Cone(tune.decay),
                    1000*(InfantryTuning67.Cone(tune.walk)-InfantryTuning67.Cone(tune.hip)),old.tone);
            }
            capacity[i]=spec.clip;impact[i]=spec.power;delay[i]=spec.delay;cycleTime[i]=spec.refresh;
            shotSounds[i]="shot"+spec.voice;
        }
        OpenArmPack();InitSights();
        cycleTime[Lob]=1.85f;cycleTime[Rocket]=2.41f;
        for(int i=0;i<4;i++){
            var choice=exam?i:PlayerPrefs.GetInt("main67."+i,i);
            picks[i]=System.Array.IndexOf(choices,choice)>=0?choice:i;
        }
    }
    void Issue(Unit a){
        if(a==player)ClearPacks(a,false);
        a.primary=a==player?picks[a.role]:pool[a.role,(a.id/4+a.lives)%4];
        a.kit=0;a.chain=0;a.bloom=a.settleAt=a.nextGear=0;a.chamber=true;
        a.rounds[0]=capacity[a.primary];a.rounds[1]=capacity[4];
        a.reserve[0]=a.rounds[0]*5;a.reserve[1]=a.rounds[1]*5;
        a.lastShot=-100;a.shotKey=-1;a.shellCount=a.shellSeated=0;
        a.aimBloom=a.runReady=a.bufferUntil=0;
        if(a==player)ResetRecoil();
        a.tools=allocations[a.role];a.tosses=throws[a.role];
        a.fourStock=KitRules67.FourthBudget(a.role);a.fourAt=0;
        a.stimEnd=a.toolAt=0;a.showItem=-1;
        if(a==player){
            examineEnd=throwEnd=knifeEnd=0;knifeSince=-1;quickSlot=-1;
            ResetPads();suppliedUntil=0;
            LeaveKitView();kitHold.Cancel();
        }
    }
    void FinishCycle(Unit a){
        if(Launcher(a.Spell)&&(PracticeSupply(a)||a.tools>0)){a.chamber=true;a.toolAt=0;}
        else if(a.kit<2){
            InfantryTuning67.Get(a.Spell,out var t);
            int chamber=a.reloadWasEmpty&&!t.pump?t.chamber:0;
            int add=t.pump?0:Max(0,Min(capacity[a.Spell]-chamber-a.Remaining,ReserveFor(a,a.kit)));
            a.Remaining+=add;ConsumeReserve(a,a.kit,add);
        }
        a.recharge=0;a.shellCount=0;a.reloadWasEmpty=false;
    }
    void SelectKit(Unit a,int target){
        if(a.kit==target||target<0||target>5||target==5&&a.role!=2)return;
        bool sheathe=a.Spell==Knife;
        a.reloadWasEmpty=a.queuedBoltReload=false;
        a.bufferUntil=a.aimBloom=0;a.shellCount=0;
        a.kit=target;a.fireAt=Max(a.fireAt,Time.time+.204f);a.recharge=0;a.chain=0;a.bloom=a.settleAt=0;
        if(a==player){
            strikeAt67=0;examineEnd=0;zoom=0;ResetPads();
            SetGloves();
            if(a.Spell==Knife&&blade67?.Local==true)Sound("bladeDraw",.6f);
            else if(sheathe&&blade67?.Local==true)Sound("bladeAway",.56f);
            else Sound("equip",.52f);
            if(Launcher(a.Spell))ReloadTube(a);
        }
    }
    static float ReloadPeriod(Unit a,int k){
        float span=cycleTime[k];
        if(!InfantryTuning67.Get(k,out var tune))return span;
        if(a.reloadWasEmpty)span*=tune.empty/tune.tactical;
        return tune.pump&&a.shellCount>0?span*ShellScale(a):span;
    }
    void Recharge(Unit a){
        if(Launcher(a.Spell)){ReloadTube(a);return;}
        if(a.kit>=2||a.Remaining>=capacity[a.Spell]||a.recharge>0)return;
        if(ReserveFor(a,a.kit)<=0){
            if(a!=player&&a.kit==0)SelectKit(a,1);
            else if(a==player&&Time.time>dryNotice){dryNotice=Time.time+2.69f;Notify("弹药耗尽",1.3f);}
            return;
        }
        if((a.Spell==VisualBolt||a.Spell==11)&&ReloadMotion67.BoltWaiting(Time.time,a.boltReadyAt)){
            a.queuedBoltReload=true;return;
        }
        a.queuedBoltReload=false;
        a.reloadWasEmpty=a.Remaining==0;
        a.shellCount=a.Spell==11?Min(capacity[11]-a.Remaining,ReserveFor(a,a.kit)):0;
        a.shellSeated=0;
        a.recharge=Time.time+ReloadPeriod(a,a.Spell);a.chain=0;
        string cue=reloadClips[a.Spell]??"flux";
        if(a==player){Sound(cue,.43f);examineEnd=0;}
        else if((Focus-a.Pos).sqrMagnitude<15*15)At(cue,a.Pos,.22f);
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
                a.mainGear=WeaponDisplay(k,a.rig,Coat(a.team),personal:a==player);
            }
        }
        return k==4?a.backupGear:a.mainGear;
    }

}
