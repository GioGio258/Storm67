#if STORM_PCVR
using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline {
    enum ComputerView { Select, Simulate, OpenXR, Scripted }
    static ComputerView computerView;
    bool pcGate,pcConnecting,pcLinked,pcSim,pcAbort;
    float pcBeginTime;
    string pcMessage;
    bool PcAutomated=>Command("-s67-xrcheck")||Command("-s67-previewcheck");
    static XRManagerSettings DesktopManager=>XRGeneralSettings.Instance?.Manager;

    void SetupPcSession(){
        Application.runInBackground=true;
        cam.stereoTargetEye=StereoTargetEyeMask.None;
        if(Command("-s67-pico"))computerView=ComputerView.Scripted;
        else if(Command("-s67-simulate")||Command("-s67-previewcheck"))computerView=ComputerView.Simulate;
        if(computerView==ComputerView.OpenXR && DesktopManager?.activeLoader is OpenXRLoader){
            StartComputerView(ComputerView.OpenXR);
            return;
        }
        if(computerView==ComputerView.Scripted||computerView==ComputerView.Simulate){
            StartComputerView(computerView);return;
        }
        vr=false;pcGate=true;pcBeginTime=Time.unscaledTime;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        lens.SetLevel(0);
        Application.targetFrameRate=60;
        Debug.Log("S67_PC_GATE Windows D3D11 / OpenXR");
        if(Command("-s67-pcvr")||Command("-s67-xrcheck"))StartCoroutine(ConnectPc());
        else if(Command("-s67-gatecheck"))StartCoroutine(CheckPcGate());
    }

    void StartComputerView(ComputerView selectedView){
        computerView=selectedView;
        pcGate=pcConnecting=false;
        pcSim=selectedView==ComputerView.Simulate;
        pcLinked=selectedView==ComputerView.OpenXR;
        vr=true;pcMessage=null;
        Application.runInBackground=pcLinked||exam;
        Application.targetFrameRate=pcLinked?-1:120;
        ApplyQuality();
        BeginPico();
        if(pcLinked){
            // The mirror window does not own the VR session. Keep tracking if
            // another desktop window is active while the headset has focus.
            InputSystem.settings.backgroundBehavior=InputSettings.BackgroundBehavior.IgnoreFocus;
            tracking.head=tracking.left=tracking.right=false;
            picoWindow=SteamFocus67.Focused;
            picoPaused=false;
            Cursor.visible=false;
        }
        if(pcSim)StartDesktopControls();
        Debug.Log("S67_PC_GAME "+selectedView+" map="+SectorKey+" backend="+SystemInfo.graphicsDeviceType);
        StartCoroutine(LoadScene());
    }

    static void StopDesktopXR(){
        var manager=DesktopManager;
        if(manager!=null&&manager.isInitializationComplete)manager.DeinitializeLoader();
    }
    void OnApplicationQuit(){
        if(pcLinked||pcConnecting)StopDesktopXR();
    }
    bool StartDesktopXR(){
        var manager=DesktopManager;
        if(!manager)return false;
        manager.automaticLoading=manager.automaticRunning=false;
        if(manager.activeLoader==null)manager.InitializeLoaderSync();
        if(!(manager.activeLoader is OpenXRLoader))return false;
        manager.StartSubsystems();
        return true;
    }
    IEnumerator ConnectPc(){
        pcConnecting=true;pcAbort=false;
        pcMessage="正在连接电脑上的 OpenXR 运行时…";
        yield return null;yield return null;
        bool started=false;
        try{started=StartDesktopXR();}
        catch(Exception e){Debug.LogWarning("S67_PC_START_ERROR "+e.Message);}
        if(started){
            pcMessage="等待头显就绪，请在 PICO 互联内进入 VR 游戏模式…";
            float deadline=Time.realtimeSinceStartup+18;
            while(!pcAbort&&Time.realtimeSinceStartup<deadline){
                var display=DesktopManager.activeLoader?.GetLoadedSubsystem<XRDisplaySubsystem>();
                if(display!=null&&display.running&&XRSettings.eyeTextureWidth>0&&XRSettings.eyeTextureHeight>0){
                    Debug.Log($"S67_PC_OPENXR name={OpenXRRuntime.name} active={XRSettings.isDeviceActive} eyes={XRSettings.eyeTextureWidth}x{XRSettings.eyeTextureHeight} render={XRSettings.stereoRenderingMode}");
                    StartComputerView(ComputerView.OpenXR);
                    yield break;
                }
                yield return null;
            }
        }
        StopDesktopXR();
        pcConnecting=false;
        pcMessage=pcAbort?null:"尚未连接到头显。请检查 PICO 互联和 SteamVR，或选择电脑模拟。";
        Debug.Log("S67_PC_UNAVAILABLE waiting at menu");
        if(Command("-s67-xrcheck")){Debug.LogError("FAIL OpenXR session did not start");Application.Quit(2);}
    }

    bool PcFrame(){
        if(transition)return true;
        if(pcGate){
            if(pcConnecting){if(Input.GetKeyDown(KeyCode.Escape))pcAbort=true;return true;}
            if(Time.unscaledTime-pcBeginTime<.2f)return true;
            if(Input.GetKeyDown(KeyCode.Escape)){Quit();return true;}
            if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter))StartCoroutine(ConnectPc());
            else if(Input.GetKeyDown(KeyCode.F6))StartComputerView(ComputerView.Simulate);
            return true;
        }
        if(!exam&&Input.GetKeyDown(KeyCode.F10)&&
           (page==Page.Lobby||page==Page.Pause||page==Page.Results||pcLinked&&SteamFocus67.Lost)){
            if(pcLinked)StopDesktopXR();
            computerView=ComputerView.Select;
            Restart(false);return true;
        }
        if(pcLinked&&picoWindow!=SteamFocus67.Focused){
            picoWindow=SteamFocus67.Focused;PicoFocusChange();
        }
        return false;
    }

    IEnumerator CheckPcGate(){
        yield return new WaitForSecondsRealtime(.38f);
        yield return new WaitForEndOfFrame();
        Directory.CreateDirectory(CapturePath);
        void Save(string name){
            var tex=PcReadCameras();
            if(tex.GetPixel(tex.width/2,tex.height/2).maxColorComponent<.02f)
                throw new InvalidDataException("No rendered window");
            File.WriteAllBytes(Path.Combine(CapturePath,name+".png"),tex.EncodeToPNG());
            Destroy(tex);
        }
        Save("PcGate");
        Debug.Log("S67_PC_GATE_OK "+Screen.width+"x"+Screen.height);
        if(Command("-s67-nohead")){
            yield return StartCoroutine(ConnectPc());
            yield return new WaitForEndOfFrame();
            if(!pcGate||pcLinked||pcMessage==null){Debug.LogError("FAIL expected offline gate");Application.Quit(2);yield break;}
            Save("PcUnavailable");Debug.Log("S67_PC_OFFLINE_OK");
        }
        Application.Quit();
    }
}
#endif
