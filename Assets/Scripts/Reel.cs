using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // A fixed-step in-engine reel. Export only when the developer passes -s67-film.
    const int frameRate=30,takeSize=30*frameRate,perFrame=Rate/frameRate;
    int filmCursor=-1;
    float[] editTrack;
    readonly Dictionary<string,float[]> pcm=new Dictionary<string,float[]>();
    float[] SamplesFor(string key){
        if(pcm.TryGetValue(key,out var f))return f;
        var source=fx[key];var c=new float[source.samples*source.channels];source.GetData(c,0);
        if(source.frequency!=Rate||source.channels!=1){
            // Imported knife cues are 48 kHz. The offline stereo reel runs
            // at 24 kHz; keep cue timing and pitch when mixing these.
            var mono=new float[RoundToInt(source.samples*((float)Rate/source.frequency))];
            for(int j=0;j<mono.Length;j++){
                int first=(int)((long)j*source.samples/mono.Length);
                int limit=Max(first+1,(int)((long)(j+1)*source.samples/mono.Length));
                float sum=0;
                for(int n=first*source.channels;n<limit*source.channels;n++)sum+=c[n];
                mono[j]=sum/((limit-first)*source.channels);
            }
            c=mono;
        }
        pcm.Add(key,c);return c;
    }
    void RecordSound(string key,float amplitude,float pan=0){
        if(filmCursor<0||editTrack==null)return;
        float[] sample=SamplesFor(key);
        int start=filmCursor*perFrame,count=Min(sample.Length,editTrack.Length/2-start);
        float left=amplitude*Clamp01(1-.68f*pan),right=amplitude*Clamp01(1+.68f*pan);
        for(int i=0;i<count;i++){
            int t=(i+start)*2;
            editTrack[t]+=left*sample[i];editTrack[t+1]+=right*sample[i];
        }
    }
    void SaveTakeAudio(string path,bool musicBed=true){
        var score=musicBed&&fx.ContainsKey("风眼")?SamplesFor("风眼"):null;
        var breeze=SamplesFor("wind");
        float max=0;double sum=0;
        using(var file=new System.IO.BinaryWriter(System.IO.File.Create(path))){
            file.Write(0x46464952);file.Write(editTrack.Length*2+36);file.Write(0x45564157);
            file.Write(0x20746d66);file.Write(16);file.Write((short)1);file.Write((short)2);
            file.Write(Rate);file.Write(Rate*4);file.Write((short)4);file.Write((short)16);
            file.Write(0x61746164);file.Write(editTrack.Length*2);
            for(int t=0;t<editTrack.Length;t++){
                int k=t/2,offset=k+arena*takeSize*perFrame;
                float musicFade=Min(1,Min(offset*.00045f,(takeSize*perFrame*2-offset)*.000052f));
                float amount=Clamp01(Min(k*.001f,(editTrack.Length/2-k)*.00028f));
                float val=(score!=null?musicFade*score[offset%score.Length]*.712f:0)+amount*(editTrack[t]*.664f+.127f*breeze[offset%breeze.Length]);
                val=(float)System.Math.Tanh(val*1.173f)*.924f;
                file.Write((short)RoundToInt(32766*val));
                max=Max(max,Abs(val));sum+=val*val;
            }
        }
        Debug.Log($"S67_TRACK stereo rate={Rate} frames={editTrack.Length/(2*perFrame)} peak={max:F3} rms={System.Math.Sqrt(sum/editTrack.Length):F4}");
        Check(sum>editTrack.Length*.00002f&&max<1,"non-silent stereo mix");
        editTrack=null;pcm.Clear();
    }
    void TrailerBanner(string line,string cap,float t){
        float u=SmoothStep(0,1,Clamp01(t*6f));
        float a=-532+u*591;
        Gradient(a-25,H-145,533,102,ink,.88f,0);
        for(int j=0;j<3;j++)Slash(a+10*j,H-129,5.928f,15.62f,j==0?gold:paper,.337f);
        Bold(line,a+47,H-121,15,teal);
        Text(cap,a,H-80,29,paper,true,0,1,.084f);
    }
    float mixPhase;
    string runningSound;
    void MotorFrame(int frame){
        var r=Seat;
        if(r==null||r.blocked){runningSound=null;return;}
        string key=EngineID(r);
        var loop=SamplesFor(key);
        if(runningSound!=key){runningSound=key;mixPhase=0;}
        float gain=cockpit?.247f:.373f;
        for(int i=0;i<perFrame;i++){
            int u=(frame*perFrame+i)*2;
            int k=(int)mixPhase;
            float sample=Lerp(loop[k],loop[(k+1)%loop.Length],mixPhase-k);
            editTrack[u]+=sample*gain;editTrack[u+1]+=sample*gain;
            mixPhase=Repeat(mixPhase+Max(.59f,r.motor),loop.Length);
        }
    }
    // Shot list for the in-engine recording. All pictures and sounds come
    // from this match. Cutaways use an external camera; action views use the HUD.
    static bool ActionCamera(int f)=>arena==0?f>=346&&f<444:f>=234&&f<338;
    void FilmText(int f){
        if(ActionCamera(f)&&player.Live){PrepareInterface();return;}
        ui.Start(W,H);
        if(arena==0){
            if(ActionCamera(f))TrailerBanner("雷达栈桥    /    双方步兵接触","争夺桥面",1);
            else if(f<123)TrailerBanner("01    /    威克岛      ·      北太平洋环礁","越过北湾",(f+2)/123f);
            else if(f<261)TrailerBanner("外海航线    /    Mark VI","桥下通行",(f-123)/138f);
            else if(f<346)TrailerBanner("雷达栈桥    /    双方步兵接触","争夺桥面",(f-261)/85f);
            else if(f<594)TrailerBanner("地面载具    /    装甲对抗","双向交火",(f-444)/150f);
            else if(f<766)TrailerBanner("西港仓库    /    局部破坏","上层失去支撑",(f-594)/172f);
            else TrailerBanner("天气变化    /    能见度下降","雷雨越过海湾",(f-766)/134f);
        }else if(ActionCamera(f))TrailerBanner("主干道    /    32 对 32 人机对战","交叉火力",1);
        else if(f<126)TrailerBanner("02    /    拉斯维加斯大道","飞越霓虹街区",f/126f);
        else if(f<234)TrailerBanner("主干道    /    32 对 32 人机对战","交叉火力",(f-126)/108f);
        else if(f<489)TrailerBanner("装甲推进    /    载具交战","大道遭遇战",(f-338)/151f);
        else if(f<640)TrailerBanner("街区    /    结构破坏","楼板逐层坠落",(f-489)/151f);
        else if(f<759)TrailerBanner("城区天桥    /    桥段断裂","地面车道保留",(f-640)/119f);
        else if(f<838)TrailerBanner("入夜    /    雨后街景","霓虹亮起",(f-759)/79f);
        else{
            Gradient(0,0,W,H,ink,.26f,.90f,true);
            float a=SmoothStep(0,1,(f-838)/13f);
            Logo(px-230,py-100+(1-a)*36,1.147f);
            Bold("威  克  岛      /      拉  斯  维  加  斯  大  道",px,py+83,18,teal,1);
            Bold("本地单机    ·    最多 32 对 32    ·    实机编排录制",px,py+128,17,paper,1);
            if(f>885)Box(0,0,W,H,ink,(f-885)/14f);
        }
        if(f<9)Box(0,0,W,H,ink,1-f/9f);
        if(arena==0&&f>=891)Box(0,0,W,H,ink,(f-891)/8f);
        ui.Build();
    }
    void PlaceFilmVehicle(int kind,Vector3 position,float direction){
        var r=Available(kind,side);
        if(r==null)return;
        r.pos=position;r.yaw=direction;r.aim=direction;r.speed=0;r.v=default;r.yVel=0;
        r.go.transform.SetPositionAndRotation(position,Y(direction));
        if(page!=Page.Play||!player.Live)PutPlayer(position,position+Y(direction)*Vector3.forward);
        if(Seat!=null)Leave(player,true);
        Board(player,r);autoView=false;Physics.SyncTransforms();
    }
    // Film the same runtime systems as the normal game. The staged close-ups
    // isolate the relevant actors so unrelated events do not obscure the shot.
    void ClearSet(){
        freezeAI=true;
        if(Seat!=null)Leave(player,true);
        ClearCabin();cockpit=false;
        testGas=testTurn=0;testRun=testJump=testFire=testAim=false;testMove=default;
        foreach(var a in actors)if(a!=player){
            if(a.ride!=null)Leave(a,true);
            a.hp=0;a.down=false;a.respawnAt=1e6f;a.go.SetActive(false);
        }
        foreach(var car in fleet)if(!car.reserved){
            car.blocked=true;car.go.SetActive(false);car.respawn=1e6f;
        }
        foreach(var o in bolts)if(o.orb)Destroy(o.orb.gameObject);
        foreach(var g in devices)RemoveFieldItem(g);
        devices.Clear();
        foreach(var q in rings)q.Show(false);
        remote=null;bolts.Clear();feed.Clear();Physics.SyncTransforms();
        noticeEnd=meritEnd=0;
    }
    void ReleaseOnSet(){
        var v=Seat;
        if(v==null)return;
        Leave(player,true);v.blocked=true;v.go.SetActive(false);v.respawn=1e6f;
        testGas=testTurn=0;testRun=testJump=testFire=testAim=cockpit=false;
        ClearCabin();
    }
    Rig reelRival;
    int reelFirstShots,reelFirstBreak,reelHits,reelUnits;
    void NewSet(){
        ReleaseOnSet();ClearSet();
        foreach(var v in fleet){
            v.blocked=true;v.respawn=1e6f;
            v.go.SetActive(false);
        }
        third=false;testAim=testFire=false;
        player.invulnerable=Time.time+12;
        player.hp=100;noticeEnd=meritEnd=0;
        Physics.SyncTransforms();
    }
    Rig PictureDriver(int type,Unit pilot,Vector3 pad,float azimuth,float speed=0){
        var r=fleet.Find(v=>v.reserved&&v.type==type&&v.team==pilot.team);
        r.blocked=false;r.unmanned=0;r.shotAt=r.cooldown=r.load=0;
        ResetBays(r);RestorePanels(r);
        LocateTestRig(r,pad,azimuth,speed);
        if(pilot==player)PutPlayer(pad+Up(1.4f),pad+Y(azimuth)*Vector3.forward);
        else Spawn(pilot,pad+Up(1.3f));
        pilot.invulnerable=0;
        Check(Board(pilot,r),"board for shot "+type+" t="+pilot.team);
        pilot.goal=-1;r.speed=speed>0?speed:r.speed;
        if(pilot==player){pitch=4;noticeEnd=meritEnd=0;}
        return r;
    }
    void FullPlatoons(){
        NewSet();
        selected=0;
        var observer=TestRoad(-24,.13f);
        PutPlayer(observer,TestRoad(11)+Up(1.6f));player.invulnerable=Time.time+8;
        int[] count={0,0};
        foreach(var u in actors){
            if(u==player)continue;
            int t=u.team,n=count[t]++;
            int row=n/5;
            float offset=arena==0?(n%5-2)*1.23f:(n%5-2)*2.06f;
            var p=TestRoad((t*2-1)*(10+row*2.88f+(n%5)*.462f))+XZ(0,offset);
            p.y=Height(p)+.093f;
            if(!SafeSpot(p,out var pos,.33f,false))pos=Landing(p,u.team,.62f,4.59f,false);
            Spawn(u,pos);
            u.goal=arena==0?(t==0?0:3):(t==0?4:1);u.invulnerable=0;
            u.planAt=Time.time+9;u.orbAt=Time.time+Random.Range(2.68f,7.5f);
            u.yaw=90*Sign(t);u.go.transform.rotation=Y(u.yaw);
        }
        Physics.SyncTransforms();
        freezeAI=false;reelFirstShots=botShots;
        reelUnits=actors.FindAll(a=>a.Live).Count;
        Check(reelUnits==2*teamSize,"both full teams present on camera "+reelUnits);
        noticeEnd=meritEnd=0;
    }
    void InfantryTake(int f,int pivot,int duration){
        if(f==0)FullPlatoons();
        Vector3 center=TestRoad();
        if(f<pivot||!player.Live){
            float t=Clamp01(f/(float)pivot);
            var from=center+V(-24.6f+11.4f*t,7.16f-3.48f*t,(arena==0?-9.1f:-11.8f)-2.71f*t);
            if(f>=pivot){testFire=testAim=false;testMove=default;Observe(center+V(18.5f-(f-pivot)*.061f,3.3f,arena==0?6.9f:8.15f),center+V(1.6f,.9f,0),58);}
            else Observe(from,center+V(-4.6f+5.23f*t,.86f,0),62);
        }else{
            int k=f-pivot;
            if(k==0){
                autoView=false;Teleport(player,TestRoad(-16)+XZ(0,arena==0?2.48f:6.03f));
                yaw=90;pitch=1.5f;SetGloves();noticeEnd=meritEnd=0;
            }
            var target=actors.Find(u=>u.team!=side&&u.Live&&u.ride==null&&Distance(u.Pos,Focus)<37&&ClearSight(player.Eye,u.Aim));
            if(target!=null){
                var dir=(target.Aim-player.Eye).normalized;
                yaw=MoveTowardsAngle(yaw,Heading(dir),Time.deltaTime*54);
                pitch=MoveTowards(pitch,-Asin(dir.y)*Rad2Deg,Time.deltaTime*27);
            }
            testMove=k<39?XZ(.742f,-.026f):default;
            testFire=k>14&&k<86&&k%23<13;testAim=k>=45&&k<77;
            if(k==22||k==68)MarkContact();
        }
        if(f==duration-1){
            Check(botShots-reelFirstShots>=45,"infantry crossfire "+(botShots-reelFirstShots));
            Debug.Log($"S67_CROWD {Location} units={reelUnits} volleys={botShots-reelFirstShots} losses={losses}");
        }
    }
    void ArmouredTake(int f,int duration){
        if(f==0){
            NewSet();
            var hostile=actors.Find(a=>a.team!=side);
            var car=PictureDriver(1,player,TestRoad(-17),90,3.1f);
            reelRival=PictureDriver(0,hostile,TestRoad(19),-90);
            hostile.target=player;hostile.aimAt=Time.time+.41f;hostile.thinkAt=Time.time+6;
            reelFirstShots=botShots;reelHits=panelChanges;
            car.shotAt=Time.time+1.59f;
            // A third car in the convoy appears in the tracking shot.
            var ally=actors.Find(a=>a.team==side&&a!=player);
            var escort=PictureDriver(0,ally,TestRoad(-29),90,2.1f);
            escort.shotAt=Time.time+3.7f;ally.target=hostile;ally.aimAt=Time.time+3.52f;
        }
        float t=f/(float)duration;
        var target=reelRival;var main=Seat;
        var look=target.pos+Up(1.43f);
        if(main!=null){
            var direction=(look-DriverPoint(main)).normalized;
            yaw=Heading(direction);pitch=-Asin(direction.y)*Rad2Deg;
            testFire=!target.blocked;testGas=f<81?.35f:0;
        }
        var at=TestRoad();
        if(t<.394f){
            var pos=main!=null?main.pos:TestRoad(-11);
            Observe(pos+V(-8.71f+4.5f*t,4.61f-1.7f*t,-4.48f),Vector3.Lerp(pos,look,.175f)+Up(.98f),59);
        }else{
            float k=(t-.394f)/.606f;
            Observe(look+V(-6.37f+6.76f*k,2.44f+1.3f*k,8.14f+.83f*k),Vector3.Lerp(look,at,.07f)-Up(.31f),47);
        }
        if(f==duration-1){
            Check(botShots>reelFirstShots&&(reelRival.hp<reelRival.max||reelRival.blocked)&&panelChanges>reelHits,
                "armour exchanged fire and panels detached "+(botShots-reelFirstShots)+" / "+(panelChanges-reelHits));
            Debug.Log($"S67_CONVOY {Location} bots={botShots-reelFirstShots} detached={panelChanges-reelHits} disabled={reelRival.blocked}");
        }
    }
    void DemolitionTake(int f,int duration){
        if(f==0){
            NewSet();
            PutPlayer(Landing(BreakTarget67+XZ(19,15),side,1,4,false),BreakLook67);
            player.invulnerable=Time.time+8;
            reelFirstBreak=failedSpans;
        }
        float t=f/(float)duration;
        Observe(BreakView67+V(-6*t,-1.65f*t,2*t),BreakLook67-Up(SmoothStep(0,arena==0?1.2f:9f,(t-.43f)*2.2f)),arena==0?54:58);
        for(int i=0;i<BreakSteps67;i++)
            if(f==22+RoundToInt(i*53f/(BreakSteps67-1)))StrikeFoundation67(i,true);
        if(f==duration-1){
            Check(failedSpans>reelFirstBreak,"observed gravity collapse of an original map structure");
            Debug.Log($"S67_MASONRY {Location} spans={failedSpans-reelFirstBreak} delayed={staggeredDrops} impacts={debrisLandings} cracks={secondCracks}");
        }
    }
    void WakeCut(int f){
        if(f==0){
            EnterRound(true);NewSet();
            PictureDriver(WingIndex,player,V(-128,71,69),83,45);
            pitch=6;testGas=.084f;testTurn=-.181f;
        }
        if(f<123){
            float t=f/123f;
            var jet=Seat;var axis=Y(jet.yaw);
            Observe(jet.pos+axis*V(-12.2f+9.4f*t,9.71f+5.67f*t,-12.21f-3.1f*t),jet.pos+axis*V(0,.12f,2.42f),57);
            if(f==122)Check(jet.Wing&&jet.Speed>37&&Abs(jet.roll)>3,"banked flyover");
        }else if(f<261){
            if(f==123){
                NewSet();
                PictureDriver(3,player,V(19,WaterY,96),0,16);
                testGas=.758f;pitch=5;
            }
            float t=(f-123)/138f;var boat=Seat.pos;
            var offset=V(7.3f-9*t,3.37f-.71f*t,-10.44f);
            Observe(boat+offset,boat+V(0,1.46f,2.64f),56);
            if(f==260)Check(boat.z>167,"patrol launch crossed under deck "+boat);
        }else if(f<444)InfantryTake(f-261,85,183);
        else if(f<594)ArmouredTake(f-444,150);
        else if(f<766)DemolitionTake(f-594,172);
        else{
            float t=(f-766)/134f;
            if(f==766){WeatherChange(3);Sound("storm",.66f);}
            if(f==837)flash=.93f;
            Observe(V(-24-13*t,37+3*t,104+12*t),V(-71,9,168),54);
            if(f==899)Check(!mast.ruin&&rain>.92f&&wetness>.88f,"thunderfront passes the intact island radar");
        }
    }
    void StripCut(int f){
        if(f==0){
            selected=2;EnterRound(true);NewSet();
            PictureDriver(2,player,V(-54,35,44),77,19.2f);
            testGas=.71f;pitch=12;
        }
        if(f<126){
            float t=f/126f;
            yaw=64+18*t;
            var center=Seat.pos;
            Observe(center+Y(yaw)*V(12.7f-10*t,7.39f+3.85f*t,-16.79f),center+Y(yaw)*V(0,.55f,6.31f),56);
            if(f==125)Check(Seat.Rotor&&Seat.Speed>11,"downtown flight");
        }else if(f<338)InfantryTake(f-126,108,212);
        else if(f<489)ArmouredTake(f-338,151);
        else if(f<640)DemolitionTake(f-489,151);
        else if(f<759){
            var deck=bridges[1];var aim=deck.origin+Up(.12f);float t=(f-640)/119f;
            if(f==640)WeatherChange(1);
            Observe(aim+V(-22+5*t,13-4*t,7.4f-2*t),aim,54);
            if(f==675){Displace(aim,7.2f*.842f,7.6f,false);ImpactFx(aim,7.2f,skyLite,true);}
            if(f==758)Check(deck.ruin&&scarCount>0,"street bridge drops a physical section");
        }else{
            float t=(f-759)/141f;
            if(f==759){clockHour=20.65f;SetTime();WeatherChange(0);}
            Observe(V(66+28*t,20+6*t,89-7*t),V(132,14,48),61);
        }
    }
    IEnumerator FilmTake(){
        System.IO.Directory.CreateDirectory(CapturePath);
        var dir=System.IO.Path.GetFullPath(System.IO.Path.Combine(CapturePath,"../Production/Take67"));
        System.IO.Directory.CreateDirectory(dir);
        Time.captureDeltaTime=1f/frameRate;
        int w=Screen.width,h=Screen.height;
        var rt=new RenderTexture(w,h,24,RenderTextureFormat.ARGB32){antiAliasing=2};rt.Create();
        var pixels=new Texture2D(w,h,TextureFormat.RGB24,false);
        var endFrame=new WaitForEndOfFrame();
        editTrack=new float[2*takeSize*perFrame];
        yield return null;
        yield return endFrame;
        float start=Time.realtimeSinceStartup;
        for(int f=0;f<takeSize;f++){
            filmCursor=f;
            if(arena==0)WakeCut(f);else StripCut(f);
            yield return null;
            yield return endFrame;
            MotorFrame(f);
            if(Command("-proof")&&f%12!=6&&f%30!=0&&f%30!=15)continue;
            FilmText(f);Visibility();ShowWorld(cam.transform.position);
            var old=RenderTexture.active;
            cam.targetTexture=rt;cam.Render();
            RenderTexture.active=rt;
            pixels.ReadPixels(new Rect(0,0,w,h),0,0,false);pixels.Apply(false);
            RenderTexture.active=old;cam.targetTexture=null;
            int id=arena*takeSize+f;
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir,id.ToString("0000")+".jpg"),pixels.EncodeToJPG(96));
            if(f%30==15){
                string role=Seat==null?"foot":vehicles[Seat.type];
                Debug.Log($"S67_MOVIE {id} cam={cam.transform.position:F1} page={page} class={role} cells={drilled} time={Time.realtimeSinceStartup-start:F2}");
            }
            if(f%30==0)Check(pixels.GetPixel(w/2,h/2).maxColorComponent>.012f,"visible frame "+id);
        }
        filmCursor=-1;Destroy(pixels);rt.Release();Destroy(rt);
        SaveTakeAudio(System.IO.Path.Combine(dir,SectorKey+".wav"));
        Debug.Log($"S67_TAKE {arena} {w}x{h} frames={takeSize} seconds=30 elapsed={Time.realtimeSinceStartup-start:F1}");
        Check(collapseCount>0,"physical collapse on tape");
    }
}
