using System.IO;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // Shipped data is always immutable. A profile stores only explicit changes.
    [System.Serializable] sealed class StudioFile {
        public int version;
        public StudioRules rules;
        public List<PartEdit> parts=new List<PartEdit>();
        public int[] wake,strip; // pairs of vertex index and signed height difference, in cm
    }
    [System.Serializable] sealed class StudioRules {
        public bool enabled=true;
        public int tickets=100,endurance=100,spacing=100,haze=100;
        public int wakeWeather,stripWeather;
        public List<StudioLot> lots=new List<StudioLot>();
        public List<StudioZone> zones=new List<StudioZone>();
        public List<StudioItem> items=new List<StudioItem>();
        public List<StudioRide> rides=new List<StudioRide>();
        public List<StudioCable> cables=new List<StudioCable>();
    }
    [System.Serializable] sealed class StudioLot {
        public int map;
        public string key;
        public int strength=100;
    }
    [System.Serializable] sealed class StudioZone {
        public int map,game,point;
        public int wide=100,deep=100,level; // 0 auto, -1 open, otherwise decimetres
    }
    [System.Serializable] sealed class StudioItem {
        public int id;
        public int power=100,rate=100,clip=100,reload=100,hip=100,sight=100,rise=100;
    }
    StudioFile profile;
    StudioRules working;
    bool profileUnreadable;
    string fileProblem;
    bool Applied=>profile!=null&&profile.rules.enabled;
    bool HasOverrides(StudioRules s)=>s.tickets!=100||s.endurance!=100||s.spacing!=100||s.haze!=100||s.wakeWeather!=0||s.stripWeather!=0||
        s.lots.Count!=0||s.items.Count!=0||s.zones.Count!=0||s.rides.Count!=0||s.cables.Count!=0;
    bool ModifiedGame=>Applied&&(HasOverrides(profile.rules)||profile.parts.Count>0||profile.wake.Length>0||profile.strip.Length>0);
    float pathSpan=1,rigFactor=1,ticketFactor=1;
    short[] baseHeight;
    float[][] originalLines;
    readonly ItemSpec[] stockItems=new ItemSpec[FirearmCount];
    static LensSpec[] stockLenses;
    string StudioPath=>exam?Path.Combine(CapturePath,Command("-switchlab")?"LabSwitchTest.json":(Command("-parts")?"BuildTrial":Command("-cityparts")?"CityTrial":"Lab")+arena+"_"+(int)mode+(Command("-amber")?"R":"B")+".json"):
        Path.Combine(Application.persistentDataPath,"67Studio.json");
    bool StudioQA=>exam&&Command("-s67-studio");
    static StudioFile BlankStudio()=>new StudioFile{version=1,rules=new StudioRules(),wake=new int[0],strip=new int[0]};
    static T CopyStudio<T>(T obj)=>JsonUtility.FromJson<T>(JsonUtility.ToJson(obj));
    static bool ValidHeightData(int[] values){
        if(values==null||values.Length%2!=0||values.Length>660000)return false;
        for(int i=0;i<values.Length;i+=2){
            int k=values[i];
            if(k<0||k>=TerrainSize*TerrainSize||Abs(k%TerrainSize-Center)>302||Abs(k/TerrainSize-Center)>234||
               values[i+1]<-800||values[i+1]>800||i>0&&k<=values[i-2])return false;
        }
        return true;
    }
    static bool ValidStudio(StudioFile doc){
        if(doc==null||doc.version!=1||doc.rules==null||!ValidHeightData(doc.wake)||!ValidHeightData(doc.strip))return false;
        // Version 1 profiles from 0.9 predate construction. Keep their other settings intact.
        if(doc.parts==null)doc.parts=new List<PartEdit>();
        if(!ValidParts(doc.parts))return false;
        var s=doc.rules;
        if(s.lots==null||s.lots.Count>4000||s.zones==null||s.zones.Count>128||s.items==null||s.items.Count>FirearmCount)return false;
        if(s.haze<0||s.haze>200||s.tickets<25||s.tickets>300||s.endurance<25||s.endurance>300||
           s.spacing<20||s.spacing>170||(uint)s.wakeWeather>3||(uint)s.stripWeather>3)return false;
        var keys=new HashSet<string>();
        foreach(var b in s.lots)if(b==null||b.map<0||b.map>1||string.IsNullOrEmpty(b.key)||b.key.Length>80||
            !keys.Add(b.map+"_"+b.key)||b.strength!=0&&(b.strength<25||b.strength>400))return false;
        keys.Clear();
        foreach(var z in s.zones)if(z==null||z.map<0||z.map>1||z.game<0||z.game>1||z.point<0||z.point>63||
            !keys.Add(z.map+"_"+z.game+"_"+z.point)||z.wide<40||z.wide>200||z.deep<40||z.deep>200||
            z.level< -1||z.level>180||z.level>0&&z.level<10)return false;
        keys.Clear();
        s.cables??=new List<StudioCable>();
        if(!CableProfileValid(s.cables))return false;
        if(s.rides==null)s.rides=new List<StudioRide>();
        foreach(var r in s.rides)if(r==null||!r.Valid||!keys.Add(r.key.ToString()))return false;
        keys.Clear();
        foreach(var i in s.items){
            if(i==null||i.id<0||i.id>=FirearmCount||!keys.Add(i.id.ToString()))return false;
            if(i.power<10||i.power>300||i.rate<25||i.rate>200||i.clip<25||i.clip>300||
               i.reload<25||i.reload>250||i.hip<10||i.hip>250||i.sight<10||i.sight>250||i.rise<0||i.rise>250)return false;
        }
        return true;
    }
    static StudioFile ReadStudio(string path){
        if(!File.Exists(path))return BlankStudio();
        if(new FileInfo(path).Length>12000000)throw new InvalidDataException("Size");
        var file=JsonUtility.FromJson<StudioFile>(File.ReadAllText(path));
        if(!ValidStudio(file))throw new InvalidDataException("Format");
        ShareCableSlots67(file.rules);
        return file;
    }
    void LoadStudio(){
        profile=BlankStudio();
        if(!exam||StudioQA)try{
            if(!Command("-s67-studio")||!exam||loadStep!=0)profile=ReadStudio(StudioPath);
        }catch(System.Exception e){
            profileUnreadable=true;fileProblem="本地方案无法读取，已使用默认值";
            Debug.LogWarning("S67 STUDIO read "+e.GetType().Name);
        }
        if(Applied){
            dustGain=profile.rules.haze*.01f;
            rigFactor=profile.rules.endurance*.01f;
            ticketFactor=profile.rules.tickets*.01f;
            pathSpan=profile.rules.spacing*.01f;
        }
    }
    bool WriteStudio(StudioFile next){
        if(exam&&!StudioQA)return false;
        string file=StudioPath,temp=file+".tmp";
        try{
            if(!ValidStudio(next))throw new InvalidDataException("Invalid local draft");
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            byte[] bytes=new System.Text.UTF8Encoding(false).GetBytes(JsonUtility.ToJson(next));
            using(var writer=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)){
                writer.Write(bytes,0,bytes.Length);writer.Flush(true);
            }
            var readback=ReadStudio(temp);
            if(File.Exists(file))File.Replace(temp,file,null);else File.Move(temp,file);
            profile=readback;profileUnreadable=false;fileProblem=null;
            return true;
        }catch(System.Exception e){
            try{if(File.Exists(temp))File.Delete(temp);}catch(System.Exception){}
            fileProblem="保存失败，请检查本地目录与剩余空间";
            Debug.LogWarning("S67 STUDIO save "+e.GetType().Name);
            return false;
        }
    }
    static int ClipFor(StudioItem item,ItemSpec spec)=>Max(1,RoundToInt(spec.clip*(item.clip*.01f)));
    static float IntervalFor(StudioItem item,ItemSpec spec)=>Max(.023f,spec.delay*100f/item.rate);
    void ItemOverrides(){
        if(stockLenses==null)stockLenses=(LensSpec[])lenses.Clone();
        System.Array.Copy(stockLenses,lenses,lenses.Length);
        if(!Applied)return;
        foreach(var item in profile.rules.items){
            int k=item.id;var initial=stockItems[k];var baseGlass=stockLenses[k];
            capacity[k]=ClipFor(item,initial);
            impact[k]=initial.power*(item.power*.01f);
            delay[k]=IntervalFor(item,initial);
            cycleTime[k]=initial.refresh*(item.reload*.01f);
            lenses[k]=new LensSpec(baseGlass.power,baseGlass.hip*10*item.hip,baseGlass.ads*10*item.sight,
                baseGlass.rise*10*item.rise,baseGlass.cap*10*item.rise,baseGlass.settle*1000,baseGlass.walk*1000,baseGlass.tone);
        }
    }
    void ReadStudioGround(){
        if(!Applied)return;
        var edit=arena==0?profile.wake:profile.strip;
        if(edit.Length==0)return;
        baseHeight=(short[])elevations.Clone();
        for(int i=0;i<edit.Length;i+=2){
            int k=edit[i];
            undisturbed[k]=elevations[k]=(short)Clamp(baseHeight[k]+edit[i+1],-32767,32767);
        }
    }
    static int ZoneSavePoint(int k,Battle game)=>arena==0&&game==Battle.Conquest?WakeLayout67.SavePoint(k):k;
    static StudioZone ZoneChange(StudioRules s,int k)=>ZoneChange(s,k,mode);
    static StudioZone ZoneChange(StudioRules s,int k,Battle game){
        int saved=ZoneSavePoint(k,game);
        for(int i=0;i<s.zones.Count;i++){
            var z=s.zones[i];if(z.map==arena&&z.game==(int)game&&z.point==saved)return z;
        }
        return null;
    }
    void SetOutline(int k,StudioZone edit){
        var f=layout.points[k];var v=originalLines[k];
        for(int n=0;n<v.Length;n+=2){
            f.outline[n]=edit==null||edit.wide==100?v[n]:f.x+(v[n]-f.x)*(edit.wide*.01f);
            f.outline[n+1]=edit==null||edit.deep==100?v[n+1]:f.z+(v[n+1]-f.z)*(edit.deep*.01f);
        }
    }
    void ReadStudioZones(){
        originalLines=new float[SiteCount][];
        for(int k=0;k<SiteCount;k++){
            originalLines[k]=(float[])layout.points[k].outline.Clone();
            if(Applied)SetOutline(k,ZoneChange(profile.rules,k));
        }
    }
    static void SetLevelRule(Site s,StudioZone edit){
        int v=edit==null?0:edit.level;
        s.layered=v==0?s.natural:v>0;
        s.tolerance=v>0?v*.1f:FloorTolerance;
        s.radius=edit==null?14.75f:14.75f*(edit.wide+edit.deep)*.005f;
    }
    static string StudioId(Shell h){
        var loc=region.ParcelHome(h);
        return (h.span?"span":h.style==4?"post":"lot")+"."+RoundToInt(10*loc.x)+"."+RoundToInt(10*loc.z)+
            "."+RoundToInt(h.width*10)+"."+RoundToInt(h.depth*10);
    }
    static string DistrictId(int x,int z)=>"section."+x+"."+z;
    static StudioLot LotChange(StudioRules s,string id){
        for(int i=0;i<s.lots.Count;i++){
            var h=s.lots[i];if(h.map==arena&&h.key==id)return h;
        }
        return null;
    }
    void ModShell(Shell h){
        if(h.permanent||h.pavement||h.rubble||!Applied)return;
        var spec=LotChange(profile.rules,StudioId(h));
        if(spec==null)return;
        if(spec.strength==0){h.customLock=h.permanent=true;return;}
        h.hardnessScale=spec.strength*.01f;
        h.resistance=Min(.96f,h.resistance*Sqrt(h.hardnessScale));
    }
    void ReadStudioLots(){
        if(!Applied||profile.rules.lots.Count==0)return;
        foreach(var h in blocks)ModShell(h);
        foreach(var h in barriers)ModShell(h);
        foreach(var pair in field){
            var lot=LotChange(profile.rules,DistrictId(pair.Key.x,pair.Key.z));
            if(lot!=null)pair.Value.hardnessScale=lot.strength*.01f;
        }
    }
}
