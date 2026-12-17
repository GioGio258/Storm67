using UnityEngine;
using UnityEngine.XR.OpenXR.Features;

// A desktop window can lose focus while the headset is still playing.
// The runtime owns focus, including the SteamVR dashboard and sleep.
#if UNITY_EDITOR
[UnityEditor.XR.OpenXR.Features.OpenXRFeature(
    UiName="67  /  Headset session",Company="Block World",
    BuildTargetGroups=new[]{UnityEditor.BuildTargetGroup.Standalone},
    Version="1.0.0",FeatureId="com.blockworld.storm67.session")]
#endif
public class SteamFocus67 : OpenXRFeature {
#if STORM_XR_CHECK
    // Embedded OpenXR does not define UNITY_INCLUDE_TESTS in a player.
    // Install the same instance hook used by Unity's MockRuntime test feature.
    [System.Runtime.InteropServices.DllImport("mock_api",EntryPoint="MockRuntime_HookCreateInstance")]
    static extern System.IntPtr HookTestRuntime(System.IntPtr func);
    protected override System.IntPtr HookGetInstanceProcAddr(System.IntPtr func)=>HookTestRuntime(func);
#endif
    public static int State {get;private set;}
    public static bool Lost {get;private set;}
    public static bool Focused=>State==5&&!Lost;
    protected override void OnSessionCreate(ulong session){Lost=false;State=1;}
    protected override void OnSessionStateChange(int oldState,int newState){
        State=newState;
        if(newState==7||newState==8)Lost=true;
        Debug.Log("S67_PC_SESSION "+oldState+" -> "+newState);
    }
    protected override void OnSessionLossPending(ulong session){Lost=true;}
    protected override void OnInstanceLossPending(ulong instance){Lost=true;}
    protected override void OnSessionDestroy(ulong session){State=0;}
}
