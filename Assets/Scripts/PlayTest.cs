using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    string CapturePath=>System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,"../../Captures"));
    bool testKitExit;
    bool TestRequested()=>Command("-s67-sprint")||Command("-s67-sights")||Command("-s67-arms")||Command("-s67-polish")||Command("-s67-kill-icons")||Command("-s67-architecture")||Command("-s67-kits")||Command("-s67-weather-editor")||Command("-s67-squad")||Command("-s67-pico")||Command("-s67-last")||Command("-s67-radar")||Command("-s67-garden")||Command("-s67-street")||Command("-s67-studio")||Command("-s67-haze")||Command("-s67-lanes")||Command("-s67-pool")||Command("-s67-report")||Command("-s67-wing")||Command("-s67-contact")||Command("-s67-lock")||Command("-s67-glass")||Command("-s67-tools")||Command("-s67-seats")||Command("-s67-drive")||Command("-s67-ground")||Command("-s67-wreck")||Command("-s67-walk")||Command("-s67-cables")||Command("-s67-drain")||Command("-s67-routes")||Command("-s67-motor")||Command("-s67-rally")||Command("-s67-surge")||Command("-s67-tour")||Command("-s67-district")||Command("-s67-sea")||Command("-s67-reloads")||Command("-s67-cover")||Command("-s67-yard")||Command("-s67-scout")||Command("-s67-front")||Command("-s67-menu")||Command("-s67-film")||Command("-s67-sky")||Command("-s67-crew")||Command("-s67-bench")||Command("-s67-reset")||Command("-s67-check")||Command("-s67-sim")||Command("-s67-gallery")||Command("-s67-arena")||Command("-s67-roster")||Command("-s67-soak");
    int checks,errors;
    // Rendering checks still run for every view. Only gallery frames need a file.
    HashSet<string> photoSet;
    bool SaveTestPhoto(string name){
        if(Command("-skipshots"))return false;
        if(!Command("-photo-set"))return true;
        if(photoSet==null){
            var args=System.Environment.GetCommandLineArgs();
            int i=System.Array.IndexOf(args,"-photo-set");
            photoSet=new HashSet<string>(i>=0&&i+1<args.Length?args[i+1].Split(','):System.Array.Empty<string>());
        }
        return photoSet.Contains(name);
    }
    void TestSetup(){
        if(loadStep!=0){volume=musicLevel=0;return;}
        side=Command("-amber")?1:0;arena=Command("-strip")?1:0;mode=Command("-breach")||Command("-s67-sky")||Command("-s67-front")?Battle.Breach:Battle.Conquest;
        scale=Command("-full")?2:Command("-small")?0:1;challenge=1;length=Command("-short")?0:1;
        selected=0;climate=0;detail=Command("-low")?0:Command("-fine")?2:1;
        volume=0;musicLevel=0;
    }
    void Check(bool ok,string s){
        checks++;
        if(ok)Debug.Log("PASS "+s);
        else{errors++;Debug.LogError("FAIL "+s);}
    }
    IEnumerator PreviewFrame(){
        yield return new WaitForSeconds(.828f);yield return new WaitForEndOfFrame();
        if(page!=Page.Lobby)yield break;
        var p=ScreenCapture.CaptureScreenshotAsTexture();
        try{
            System.IO.Directory.CreateDirectory(CapturePath);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(CapturePath,"启动窗口.png"),p.EncodeToPNG());
        }catch(System.Exception){Debug.Log("Preview file unavailable");}
        Destroy(p);
    }
    IEnumerator CapturePhoto(){
        if(exam)yield break;
        yield return new WaitForEndOfFrame();
        var p=ScreenCapture.CaptureScreenshotAsTexture();
        var name="67风云_"+System.DateTime.Now.ToString("yyyyMMdd_HHmmss_fff")+".png";
        string[] paths={System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath,"../截图")),System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyPictures),"67风云")};
        bool copied=false;
        foreach(var folder in paths)try{
            System.IO.Directory.CreateDirectory(folder);
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,name),p.EncodeToPNG());
            Notify("截图已保存    /    "+name);copied=true;break;
        }catch(System.Exception){continue;}
        if(!copied)Notify("截图未保存，请检查目录写入权限");
        Destroy(p);
    }
    IEnumerator Snap(string name,bool interfaceOn=true,int w=0,int h=0){
        yield return null;
        yield return new WaitForEndOfFrame();
        if(w==0||h==0){w=Screen.width;h=Screen.height;}
        var old=RenderTexture.active;
        var rt=RenderTexture.GetTemporary(w,h,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,detail==0?1:2);
        Visibility();ShowWorld(cam.transform.position);PrepareInterface();
        lens.visible=interfaceOn;
        cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
        var p=new Texture2D(w,h,TextureFormat.RGB24,false);
        p.ReadPixels(new Rect(0,0,w,h),0,0);p.Apply();
        Check(p.GetPixel(w/2,h/2).maxColorComponent>.017f,"frame "+name);
        if(SaveTestPhoto(name)){
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(CapturePath,name+".png"),p.EncodeToPNG());
            Debug.Log("S67_PHOTO "+name);
        }
        RenderTexture.active=old;cam.targetTexture=null;RenderTexture.ReleaseTemporary(rt);lens.visible=true;
        Destroy(p);
    }
    void Observe(Vector3 from,Vector3 to,float fov=58){
        HideGloves();autoView=true;cam.transform.position=from;cam.transform.LookAt(to);cam.fieldOfView=fov;
    }
    void ProgressLog(){
        string heldBy="";
        foreach(var s in sites)heldBy+=Letter(s.id)+":"+(s.owner==0?"B":s.owner==1?"O":"-")+(s.closed?"*":"")+s.bodies[0]+"/"+s.bodies[1]+" ";
        int alive=0,ride=0;float low=100,high=0;
        foreach(var a in actors)if(a.Live){alive++;if(a.Driver)ride++;if(a.team!=side)low=Min(low,a.Pos.x);else high=Max(high,a.Pos.x);}
        Debug.Log($"S67_SIM {elapsed:F1}s stage={stage} {heldBy} tickets={tickets[0]:F1} {tickets[1]:F1} ships={ride} alive={alive} score={player.score} hp={player.hp} edge={low:F0}..{high:F0} kills={losses} saved={revivalCount} shifts={botShifts} stuck={stuckCount} shots={shots} orb={orbHits} fleets={vehicleLosses} cells={drilled}");
    }
    IEnumerator Baseline(){
        yield return Snap("Home");
        PageTo(Page.Record);yield return Snap("Record");PageTo(Page.Lobby);
        ShowSetup();yield return Snap("Setup");
        int original=scale;scale=(scale+1)%3;side=1-side;
        PageTo(Page.Lobby);Check(original==scale&&side==lobbySide,"cancel setup restores lobby");
        PageTo(Page.Guide);yield return Snap("Guide");PageTo(Page.Lobby);
        PageTo(Page.Options);yield return Snap("Settings");PageTo(Page.Lobby);
        Check(models.Count==66&&blocks.Count>=SiteCount&&fleet.Count==24&&shelters.Count==SiteCount*3,"map and Blender kit");
        for(int i=0;i<SiteCount;i++){
            int left=feet[i][Cell(ShoreHQ(0))],right=feet[i][Cell(ShoreHQ(1))];
            int a=wheels[i][Cell(ShoreHQ(0))],b=wheels[i][Cell(ShoreHQ(1))];
            Check(left<INF&&right<INF,"both teams reach "+Letter(i)+"  foot="+left+"/"+right+" vehicle="+a+"/"+b);
        }
        EnterRound();yield return Snap("Deploy");
        Check(actors.Count==teamSize*2,"roster "+actors.Count);
        Deploy();yield return new WaitForSeconds(.55f);yield return Snap("First");
        Check(active&&player.role==0,"deploy in selected suit");
        var launch=arena==0?AtGround(6,156.15f,.14f):AtGround(79,86,.18f);
        Teleport(player,launch);yaw=90;pitch=2;testRun=true;testMove=XZ(1,0);
        yield return new WaitForSeconds(1.76f);testRun=false;testMove=default;
        Check(Focus.x>launch.x+8,"on foot "+Focus);
        yield return Snap("Bridge");
        testFire=true;yield return new WaitForSeconds(.91f);testFire=false;
        yield return Snap("Battle");
        ProgressLog();autoView=true;
        Observe(arena==0?V(-13,26,118):V(57,27,118),arena==0?V(18,5,157):V(126,7,48));yield return Snap("Hub",false);
        Observe(arena==0?V(-57,239,-249):V(-149,169,-199),V(3,3,2),67);yield return Snap("Sector",false);
        Observe(mast.origin+V(-27,19,-34),mast.origin+Up(12));yield return Snap("Tower",false);
        Observe(arena==0?V(20,4.3f,96):V(41,9,24),arena==0?V(26,2,155):V(71,12,60),64);yield return Snap("Dock",false);
        Observe(Focus+V(7,3,-7),Focus+Up(1),48);yield return Snap("Line",false);
        forceScores=true;yield return Snap("Scoreboard");forceScores=false;
        PageTo(Page.Orders);var saved=elapsed;
        yield return Snap("Chart");Check(elapsed==saved,"command map suspends action");OrderFromMap(1);
        Check(page==Page.Play&&order==1&&Time.timeScale>0,"command map issues order and closes");
        autoView=false;
        while(elapsed<35){
            if(page==Page.Down)player.downUntil=Time.time;
            if(page==Page.Deploy)Deploy();
            yield return null;
        }
        ProgressLog();
        Check(botShots>0&&shots>40&&connections>=0,"bot engagement "+shots);
        Check(losses+revivalCount>0,"casualties and/or recovery");
        Check(totalCaptures>0,"captures "+totalCaptures);
        Pause();yield return Snap("Pause");Resume();
        Finish(side,"界面回归检查");yield return Snap("Results");
    }
    IEnumerator TestSession(){
        // Fail unattended tests on exceptions instead of leaving a hidden window waiting forever.
        var stack=new Stack<IEnumerator>();stack.Push(RunChecks());
        while(stack.Count>0){
            var action=stack.Peek();object value=null;bool failed=false,more=false;
            try{more=action.MoveNext();if(more)value=action.Current;}
            catch(System.Exception error){Debug.LogException(error);failed=true;}
            if(failed){Check(false,"test exception");Application.Quit(2);yield break;}
            if(!more){stack.Pop();continue;}
            if(value is IEnumerator child)stack.Push(child);
            else yield return value;
        }
    }
    IEnumerator RunChecks(){
        Application.targetFrameRate=-1;
        Time.captureDeltaTime=1f/32;
        System.IO.Directory.CreateDirectory(CapturePath);
        if(Time.timeScale>0)yield return new WaitForSeconds(.45f);else yield return null;
#if STORM_PCVR
        if(PcAutomated)yield return DesktopTrial();
        else
#endif
        if(Command("-s67-arms")&&Command("-blade"))yield return BladeTrial67();
        else if(Command("-s67-sights"))yield return SightTrial();
        else if(Command("-s67-arms")||Command("-s67-reloads")&&armLib!=null)yield return CheckArmLibrary();
        else if(vr)yield return PicoTrial();
        else if(StudioQA&&Command("-cityparts"))yield return CityTrial();
        else if(StudioQA&&Command("-parts"))yield return MasonryTrial();
        else if(StudioQA&&Command("-switchlab"))yield return StudioSwitch();
        else if(StudioQA)yield return StudioCheck();
        else if(Command("-s67-garden"))yield return GardenTrial();
        else if(Command("-s67-last"))yield return AftermathTrial();
        else if(Command("-s67-radar"))yield return RadarTrial();
        else if(Command("-s67-street"))yield return StreetCheck();
        else if(Command("-s67-haze"))yield return HazeCheck();
        else if(Command("-s67-sprint")&&Command("-fieldview"))yield return FieldViews67();
        else if(Command("-s67-sprint")&&Command("-legviews"))yield return PersonalViews67();
        else if(Command("-s67-sprint"))yield return SprintTrial();
        else if(Command("-s67-polish"))yield return PresentationTrial();
        else if(Command("-s67-lanes"))yield return LaneTest();
        else if(Command("-s67-pool"))yield return PoolTrial();
        else if(Command("-s67-report"))yield return CheckReports();
        else if(Command("-s67-wing"))yield return WingCheck();
        else if(Command("-s67-contact"))yield return ContactCheck();
        else if(Command("-s67-lock"))yield return CrewLockCheck();
        else if(Command("-s67-glass"))yield return LensTrial();
        else if(Command("-s67-tools"))yield return ToolTrial();
        else if(Command("-s67-kill-icons"))yield return ConfirmationsTrial();
        else if(Command("-s67-kits"))yield return FieldKitsTrial();
        else if(Command("-s67-weather-editor"))yield return StudioWeatherTrial();
        else if(Command("-s67-seats"))yield return SeatTrial();
        else if(Command("-s67-drive"))yield return DriveTrial();
        else if(Command("-s67-ground"))yield return GroundTour();
        else if(Command("-s67-wreck"))yield return WreckCheck();
        else if(Command("-s67-walk"))yield return WalkCheck();
        else if(Command("-s67-cables"))yield return CableTrial();
        else if(Command("-s67-squad"))yield return SquadControlTrial();
        else if(Command("-s67-reloads"))yield return ReloadFilmCheck();
        else if(Command("-s67-drain"))yield return DrainTrial();
        else if(Command("-s67-routes"))yield return LayoutTrial();
        else if(Command("-s67-motor"))yield return VehicleRules();
        else if(Command("-s67-rally"))yield return RallyCheck();
        else if(Command("-s67-surge"))yield return StormCheck();
        else if(Command("-s67-tour"))yield return SurveyCheck();
        else if(Command("-s67-district"))yield return DistrictCheck();
        else if(Command("-s67-architecture")&&Command("-paneactions"))yield return PaneTrial67();
        else if(Command("-s67-architecture")&&Command("-bearingscan"))yield return SurveyTopology67();
        else if(Command("-s67-architecture")&&Command("-supports"))yield return StructuralTrial67(true);
        else if(Command("-s67-architecture")&&Command("-passages"))yield return SurveyPassages67();
        else if(Command("-s67-architecture")&&Command("-lobbies"))yield return LobbyTrial();
        else if(Command("-s67-architecture"))yield return PlayArchitecture();
        else if(Command("-s67-sea"))yield return SeaCheck();
        else if(Command("-s67-cover"))yield return CoverCheck();
        else if(Command("-s67-yard"))yield return MotorPool();
        else if(Command("-s67-scout"))yield return ScoutCheck();
        else if(Command("-s67-front"))yield return FrontCheck();
        else if(Command("-s67-menu"))yield return MenuCheck();
        else if(Command("-s67-film"))yield return FilmTake();
        else if(Command("-s67-sky"))yield return WeatherCheck();
        else if(Command("-s67-crew"))yield return AirCrewCheck();
        else if(Command("-s67-bench"))yield return Benchmark();
        else if(Command("-s67-reset"))yield return ResetCheck();
        else if(Command("-s67-gallery"))yield return WalkThrough();
        else if(Command("-s67-sim"))yield return Simulation();
        else if(Command("-s67-arena"))yield return Practice();
        else if(Command("-s67-roster"))yield return VehiclesCheck();
        else if(Command("-s67-soak"))yield return DestructionCheck();
        else yield return Baseline();
        if(transition)yield break;
        Debug.Log($"S67_DONE checks={checks} failures={errors} loss={losses} shots={shots} cells={drilled} collapsed={collapseCount} water={splashed} changes={changes} panels={panelChanges}");
        Application.Quit(errors==0?0:1);
    }
}
