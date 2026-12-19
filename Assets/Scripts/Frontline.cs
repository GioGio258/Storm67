using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using static UnityEngine.Mathf;
using static Clay;

// One persistent piece of state between rounds: the setup chosen by the local player.
public partial class Frontline : MonoBehaviour
{
    enum Battle { Conquest, Breach }
    static Battle mode;
#if (UNITY_ANDROID && !UNITY_EDITOR) || STORM_PCVR
    const int DefaultScale=0;
#else
    const int DefaultScale=1;
#endif
    static int arena,side,scale=DefaultScale,challenge=1,climate,selected,teamSize=20,length=1;
    static bool quickRestart;
    const float WaterY=-3.54f;
    const int EastHuman=16,EastVehicle=17,Scenery=Walls|Terrain,
              AllRigs=(1<<Vehicle)|(1<<EastVehicle), AllMen=(1<<Human)|(1<<EastHuman);
    static int Versus(int team)=>team==0?(1<<EastHuman)|(1<<EastVehicle):(1<<Human)|(1<<Vehicle);
    static int Foe(int t)=>1-t;
    static int TintOf(int team)=>team<0||team>1?paper:team==side?blue:foeRed;
    static int Sign(int team)=>1-2*team;
    static string Team(int t)=>t==side?"蓝方":"红方";
    static string Letter(int n)=>region.layout.points[n].id;
    static string Clock(float seconds)=>Max(0,FloorToInt(seconds/60)).ToString("00")+":"+Max(0,FloorToInt(seconds%60)).ToString("00");
    static bool Assault=>mode==Battle.Breach;
    static string ModeName=>Assault?"逐区突破":"全域征服";
    static string Location=>arena==0?"威克岛":"拉斯维加斯大道";
    static float Distance(Vector3 a,Vector3 b)=>Flat(a-b).magnitude;
    string notice="",cutLabel="";
    float noticeEnd,cutExpires,cutStrength;
    long personalCells;
    void Notify(string msg,float life=2.7f){notice=msg;noticeEnd=Time.time+life;}
    Page page=Page.Boot,returnTo;
    bool ready,exam,autoView,playing,inside,hideHud,transition;
    bool simulating=>playing&&(page==Page.Play||page==Page.Down||page==Page.Deploy&&player.lives>0);
    bool active=>page==Page.Play&&player!=null&&player.Live;
    Vector3 Focus=>player==null||!playing?cam.transform.position:player.Pos;
    Rig Seat=>player?.ride;
    float progress,menuAge,lastChange,yaw,pitch,fieldOfView=73,volume=.72f,sensitivity=1,viewRange=382,musicLevel=.55f,shakeScale=.74f;
    bool lockVehicle;
    int detail=1;
    Camera cam;
    StormLens lens;
    bool Key(KeyCode k)=>vr?VrKey(k,true):!exam&&Input.GetKeyDown(k);
    bool Held(KeyCode k)=>vr?VrKey(k,false):!exam&&Input.GetKey(k);
    bool Click(int key)=>vr?VrClick(key,true):!exam&&Input.GetMouseButtonDown(key);
    bool HeldClick(int key)=>vr?VrClick(key,false):!exam&&Input.GetMouseButton(key);
    static readonly string[] launchArguments=System.Environment.GetCommandLineArgs();
    bool Command(string s)=>System.Array.IndexOf(launchArguments,s)>=0;
    void Start(){
        Time.captureDeltaTime=0;Time.timeScale=1;AudioListener.pause=false;
#if (UNITY_ANDROID && !UNITY_EDITOR) || STORM_PCVR
        vr=true;
#else
        vr=Command("-s67-pico");
#endif
        exam=TestRequested();
#if STORM_PCVR
        exam|=PcAutomated;
#endif
        if(exam)TestSetup();
        else{
            lockVehicle=PlayerPrefs.GetInt("lockVehicle67",0)==1;
            if(!vr){
                limitIndex=System.Array.IndexOf(frameLimits,PlayerPrefs.GetInt("fpsLimit67",120));
                if(limitIndex<0)limitIndex=DefaultLimit;
            }
            detail=Clamp(PlayerPrefs.GetInt("graphics",vr?0:1),0,2);
            sensitivity=Clamp(PlayerPrefs.GetFloat("sensitivity",1),.2f,3.7f);
            fieldOfView=Clamp(PlayerPrefs.GetFloat("fov",73),55,94);
            volume=Clamp01(PlayerPrefs.GetFloat("master",.72f));
            musicLevel=Clamp01(PlayerPrefs.GetFloat("music",.55f));
            shakeScale=Clamp01(PlayerPrefs.GetFloat("shake",.74f));
        }
        LoadStudio();LoadRecord();teamSize=new[]{12,20,32}[scale];
        Application.runInBackground=exam;QualitySettings.vSyncCount=0;Application.targetFrameRate=vr?72:frameLimits[limitIndex];
        ApplyQuality();Init();InitLoadouts();ItemOverrides();Physics.gravity=Vector3.down*16;
        int[] extras={ChipLayer,Human,EastHuman,Vehicle,EastVehicle,CollapseLayer};
        foreach(int a in extras)foreach(int b in extras){
            bool feetOnHull=((AllMen&(1<<a))!=0&&(AllRigs&(1<<b))!=0)||((AllMen&(1<<b))!=0&&(AllRigs&(1<<a))!=0);
            Physics.IgnoreLayerCollision(a,b,!feetOnHull&&!(a==CollapseLayer&&b==CollapseLayer));
        }
        for(int t=0;t<2;t++)for(int layer=0;layer<32;layer++)Physics.IgnoreLayerCollision(KitPropLayer+t,layer,true);
        cam=Node("风云 67   /   Camera").AddComponent<Camera>();cam.tag="MainCamera";
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=C(0x0B1920);
        cam.allowHDR=false;cam.nearClipPlane=.042f;cam.farClipPlane=930;cam.cullingMask&=~(1<<13);
        cam.gameObject.AddComponent<AudioListener>();
        lens=cam.gameObject.AddComponent<StormLens>();lens.level=WaterY;lens.nearBay=arena==0;lens.SetLevel(detail);
        InitInterface();
#if STORM_PCVR
        SetupPcSession();
#else
        if(vr)BeginPico();
        StartCoroutine(LoadScene());
#endif
    }
    void ApplyQuality(){
        QualitySettings.antiAliasing=detail==0?0:detail==1?2:4;
        QualitySettings.shadows=detail==0?ShadowQuality.HardOnly:ShadowQuality.All;
        QualitySettings.shadowResolution=detail==0?ShadowResolution.Medium:ShadowResolution.VeryHigh;
        QualitySettings.shadowDistance=detail==0?57:detail==1?104:157;
        QualitySettings.shadowCascades=detail==0?2:4;QualitySettings.shadowProjection=ShadowProjection.StableFit;
        if(lens)lens.SetLevel(detail);
        viewRange=detail==0?237:detail==1?344:430;
        if(vr){
            QualitySettings.antiAliasing=2;
            QualitySettings.shadows=detail==0?ShadowQuality.Disable:ShadowQuality.HardOnly;
            QualitySettings.shadowResolution=ShadowResolution.Low;
            QualitySettings.shadowDistance=detail==1?28:45;QualitySettings.shadowCascades=0;
            viewRange=detail==0?166:detail==1?217:265;
            PicoScale();
        }
        AudioListener.volume=volume;
    }
    void SaveSettings(){
        if(exam)return;
        if(!vr)PlayerPrefs.SetInt("fpsLimit67",frameLimits[limitIndex]);
        PlayerPrefs.SetInt("lockVehicle67",lockVehicle?1:0);
        PlayerPrefs.SetFloat("sensitivity",sensitivity);PlayerPrefs.SetFloat("master",volume);
        PlayerPrefs.SetFloat("fov",fieldOfView);PlayerPrefs.SetFloat("music",musicLevel);
        PlayerPrefs.SetFloat("shake",shakeScale);PlayerPrefs.SetInt("graphics",detail);
        for(int i=0;i<4;i++)PlayerPrefs.SetInt("main67."+i,picks[i]);
        PlayerPrefs.Save();
    }
    IEnumerator LoadScene(){
        float t=Time.realtimeSinceStartup;
        StartLocalScore();
        progress=.028f;yield return null;
        UnityEngine.Random.InitState(67063+arena);
        Daylight();EffectsSetup();SetupFx();progress=.094f;yield return null;
        yield return LoadSector();
        if(sectorProblem!=null)yield break;
        yield return BuildCarriers();
        BuildOutposts();BuildWakeRooms();
        if(StripVenues)BuildLobbies();
        BuildSitePalaces();
        IndexCores67();yield return SeatOpenings67();
        LoadParts();ReadStudioLots();
        if(plan.Count!=0)IndexCores67();
        BuildServices();Physics.SyncTransforms();if(arena==1)BuildCables();Physics.SyncTransforms();TerrainDecor();
        progress=.45f;yield return null;
        SetupSites();SeaSetup();Physics.SyncTransforms();DetailReferenceDistricts();if(Naval){BuildCables();Physics.SyncTransforms();}progress=.55f;yield return null;
        yield return BakeNavigation();
        SeatCampLandings67();
        yield return PrepareShorePaths67();
        yield return PrepareFronts();
        yield return PrepareCableNavigation();
        AssembleFleet();yield return PrepareMotorPools();
        SetupGloves();Showcase();progress=.901f;yield return null;
        yield return AudioSetup();blade67?.Install(fx);
        WeatherSetup();SetupCharts();ApplyClimate();
        Physics.SyncTransforms();progress=1;yield return null;
        cam.clearFlags=CameraClearFlags.Skybox;ready=true;PageTo(Page.Lobby);
        MenuCamera();Visibility();
        Debug.Log($"S67_READY {Location} structures={blocks.Count} cover={barriers.Count} spans={bridges.Count} props={scenery.Count} vehicles={fleet.Count} models={models.Count} in {Time.realtimeSinceStartup-t:F2}s");
        if(deferredRotundaWalk){
            deferredRotundaWalk=false;
            if(rotundaBuilt&&openedBreach)EnterWalk(true);
        }else if(reopenLab>=0)EnterLab(reopenLab);
        else if(nextSurvey>=0)BeginSurvey(nextSurvey);
        if(exam){
            if(quickRestart&&(vr||StudioQA&&(Command("-switchlab")||Command("-parts")||Command("-cityparts")))){quickRestart=false;EnterRound();}
            StartCoroutine(TestSession());
        }
        else if(quickRestart){quickRestart=false;EnterRound();}
        else if(Command("-s67-preview"))StartCoroutine(PreviewFrame());
    }
    void PageTo(Page target){
        if(page==Page.Play&&target!=Page.Play){ClearFootSprint();ResetPads();}
        if(sightBench)CloseSightBench(false);
        if(page==Page.Options)SaveSettings();
        if(page==Page.Setup&&target==Page.Lobby)DiscardSetup();
        if(target==Page.Guide||target==Page.Options||target==Page.Setup||target==Page.Record)returnTo=page;
        if(target!=Page.Play&&ready){HideGloves();ClearCabin();}
        if(target!=Page.Down)ClearFocusPass();
        if(target==Page.Deploy||target==Page.Results)ResetReport();
        if(target==Page.Deploy||target==Page.Down||target==Page.Results||target==Page.Lobby)confirmed.Clear();
        page=target;lastChange=Time.unscaledTime;
        if(page==Page.Lobby)ShowFrontMask();
        Time.timeScale=(playing&&!simulating)?0:1;
        AudioListener.pause=playing&&!simulating&&page!=Page.Results;
        if(vr){
            vrConsumed|=vrButtons&(FireKey|SightKey|GripKey|AKey|BKey|XKey|YKey);
            if(target==Page.Play)vrOffset=yaw-LevelAngle(tracking.gaze);
        }
        bool locked=!vr&&(page==Page.Play||page==Page.Down)&&!exam;
#if STORM_PCVR
        if(pcSim)locked=page==Page.Play||page==Page.Down;
#endif
        Cursor.lockState=locked?CursorLockMode.Locked:CursorLockMode.None;
#if STORM_PCVR
        Cursor.visible=!locked&&!pcLinked;
#else
        Cursor.visible=!locked;
#endif
        if(page!=Page.Play)aiming=false;
    }
    void Restart(bool deploy){
        if(transition)return;
        quickRestart=deploy;transition=true;
        Time.timeScale=1;AudioListener.pause=false;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        SceneManager.LoadScene(0);
    }
    void Quit(){
        Time.timeScale=1;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        #if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
        #else
        Application.Quit();
        #endif
    }
    void OnApplicationFocus(bool focus){
        if(!focus){ClearFootSprint();ResetPads();}
#if STORM_PCVR
        if(pcGate||pcLinked)return;
#endif
        if(vr){
            if(!exam){picoWindow=focus;PicoFocusChange();}
            return;
        }
        if(!focus&&!exam&&ready&&(page==Page.Play||page==Page.Down||page==Page.Deploy))Pause();
    }
    void OnDestroy(){
        ReleaseLabPreview();CloseArmPack();
        ClearFocusPass();if(vr)EndPico();
        if(lens)lens.overlay=null;
        ui?.Release();ui=null;
        if(ashMesh)Destroy(ashMesh);
        if(ashTexture)Destroy(ashTexture);
        if(wrist)Destroy(wrist);if(tubeRoundMesh)Destroy(tubeRoundMesh);if(revolverRoundsMesh)Destroy(revolverRoundsMesh);
        if(pulseMesh)Destroy(pulseMesh);
        CloseCableStudio();
        foreach(var line in cables)DisposeSpan(line);
        FreeKits();FreeBridgeRails();ReleaseAudio();ReleaseRoundArt();ClearFronts();ReleaseAtmosphere();FreeSector();
        Time.timeScale=1;AudioListener.pause=false;
        if(transition)Resources.UnloadUnusedAssets();
    }
    void Update(){
#if STORM_PCVR
        if(PcFrame())return;
#endif
        if(vr&&!transition)ReadPico();
        if(transition)return;
        if(scoreVoices!=null)ScoreFrame(Time.unscaledDeltaTime);
        if(!ready){
            if(sectorProblem!=null&&!exam){
                if(Key(KeyCode.Return)||Key(KeyCode.KeypadEnter))RetryMap(false);
                else if(Key(KeyCode.Tab))RetryMap(true);
                else if(Key(KeyCode.Escape))Quit();
            }
            return;
        }
        if(!vr&&!exam&&Key(KeyCode.F9)){
            showFrameStats=!showFrameStats;
            statsFrames=0;statsSeconds=0;statsLabel="";
        }
        if(showFrameStats){
            statsFrames++;statsSeconds+=Time.unscaledDeltaTime;
            if(statsSeconds>=.5f){
                statsLabel=$"{RoundToInt(statsFrames/statsSeconds)} FPS   /   {1000*statsSeconds/statsFrames:F1} ms";
                statsFrames=0;statsSeconds=0;
            }
        }
        CommitSectors();CommitGardens();
        InterfaceKeys();
        if(transition)return;
        var dt=Time.deltaTime;
        if(!playing){
            menuAge+=dt;
            if(page==Page.Studio)StudioMotion(dt);
            else if(page==Page.Survey){SurveyMotion(dt);StepFragments();}
            else if(!autoView)MenuCamera(dt<=0);
        }
        else if(simulating&&dt>0){
            BladeContact67(player);
            if(active)HumanControl(dt);
            else if(page==Page.Down)DownControl();
            if(!walking)BrainFrame(dt);
            SiteDoorFrame(dt);
            DriveFrame(dt);
            AbilityFrame(dt);
            ProjectileFrame(dt);
            BoundaryStep(dt);
            RoundFrame(dt);
            StepFragments();
            NavigationUpdate();
            if(!autoView)ViewFrame(dt);
        }
        if(dt>0){
            Atmosphere();WeatherFrame();WaterStep();
            EnvironmentMotion(dt);EffectFrame(dt);AudioFrame();
            Visibility();
        }
    }
    void LateUpdate(){
        if(transition)return;
#if STORM_PCVR
        if(pcGate){DrawPcGate();return;}
#endif
        if(ready){ShowWorld(cam.transform.position);DrawFocus();}
        PrepareInterface();
        if(vr&&!transition)PicoPresent();
    }
    void Visibility(){
        Vector3 p=cam.transform.position;
        foreach(var h in blocks)h.Cull(p,viewRange);
        foreach(var h in barriers)h.Cull(p,viewRange);
    }
    void Pause(){
        pausedPage=page;PageTo(Page.Pause);
    }
    Page pausedPage;
    void Resume(){
        PageTo(pausedPage);
        if(page==Page.Down)DrawFocus(); // The continue button runs after the usual LateUpdate pass.
    }
}
