// Windows player build only. The player opens OpenXR after the user selects PC VR.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.ConformanceAutomation;

public static class StormDesktopBuild {
    const BuildTargetGroup Group=BuildTargetGroup.Standalone;
    const string Entry="Assets/Scenes/67风云.unity";
    public static void Configure()=>Prepare(false);
    public static void Build()=>Ship(false);
    public static void TestRuntime()=>Ship(true);

    static void Prepare(bool testing){
        if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.StandaloneWindows64||!File.Exists(Entry))
            throw new BuildFailedException("Windows x64 and the game scene are required");
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Entry,true)};
        PlayerSettings.companyName="Block World";
        PlayerSettings.productName="67风云 PCVR";
        PlayerSettings.bundleVersion="0.11.0";
        PlayerSettings.SetApplicationIdentifier(Group,"com.blockworld.storm67.pcvr");
        PlayerSettings.usePlayerLog=true;
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1440;PlayerSettings.defaultScreenHeight=810;
        PlayerSettings.resizableWindow=true;PlayerSettings.runInBackground=true;
        PlayerSettings.SetScriptingBackend(Group,ScriptingImplementation.Mono2x);
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{GraphicsDeviceType.Direct3D11});
        PlayerSettings.graphicsJobs=false;PlayerSettings.MTRendering=true;
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown,new[]{AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/StormIcon.png")});
        if(!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey,out XRGeneralSettingsPerBuildTarget root)){
            root=ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(root,"Assets/StormXR.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey,root,true);
        }
        if(!root.HasManagerSettingsForBuildTarget(Group))root.CreateDefaultManagerSettingsForBuildTarget(Group);
        var general=root.SettingsForBuildTarget(Group);
        general.InitManagerOnStart=false;
        var manager=root.ManagerSettingsForBuildTarget(Group);
        if(!manager.activeLoaders.Any(l=>l is OpenXRLoader)&&
            !XRPackageMetadataStore.AssignLoader(manager,typeof(OpenXRLoader).FullName,Group))
            throw new BuildFailedException("OpenXR loader was not registered");
        EditorUtility.SetDirty(manager);EditorUtility.SetDirty(general);EditorUtility.SetDirty(root);
        AssetDatabase.SaveAssets();
        // When Unity has never shown XR settings, create the exact same
        // settings asset the package's settings provider creates on first use.
        if(OpenXRSettings.GetSettingsForBuildTargetGroup(Group)==null){
            var t=typeof(FeatureHelpers).Assembly.GetType("UnityEditor.XR.OpenXR.OpenXRPackageSettings",true);
            t.GetMethod("GetOrCreateInstance",BindingFlags.Public|BindingFlags.Static).Invoke(null,null);
        }
        FeatureHelpers.RefreshFeatures(Group);
        var xr=OpenXRSettings.GetSettingsForBuildTargetGroup(Group);
        xr.renderMode=OpenXRSettings.RenderMode.SinglePassInstanced;
        var enabled=new System.Collections.Generic.HashSet<string>{
            nameof(OculusTouchControllerProfile),nameof(ValveIndexControllerProfile),
            "PicoDesktopProfile","SteamFocus67"
        };
        if(testing){enabled.Add("MockRuntime");enabled.Add(nameof(ConformanceAutomationFeature));}
        foreach(var feature in xr.GetFeatures()){
            if(feature==null)continue;
            feature.enabled=enabled.Remove(feature.GetType().Name);
            if(testing&&feature.GetType().Name=="MockRuntime"){
                // Unity's default automated test runtime requests null graphics.
                // Use its D3D11 swapchain for eye image regression checks.
                var config=new SerializedObject(feature);
                config.FindProperty("openxrExtensionStrings").stringValue="XR_KHR_D3D11_enable";
                config.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(feature);
            if(feature.enabled)Debug.Log("S67_PC_FEATURE "+feature.GetType().Name);
        }
        if(enabled.Count!=0)throw new BuildFailedException("Missing OpenXR features "+string.Join(",",enabled));
        EditorUtility.SetDirty(xr);
        AssetDatabase.SaveAssets();
        Debug.Log("S67_PC_READY D3D11 Windows x64 OpenXR manual "+xr.renderMode+" mock="+testing);
    }

    static void Ship(bool testing){
        Prepare(testing);
        var output=Environment.GetEnvironmentVariable("STORM_PC_EXE");
        if(string.IsNullOrWhiteSpace(output))throw new BuildFailedException("Missing player location");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            locationPathName=output,scenes=new[]{Entry},target=BuildTarget.StandaloneWindows64,options=BuildOptions.None,
            extraScriptingDefines=testing?new[]{"STORM_PCVR","STORM_XR_CHECK"}:new[]{"STORM_PCVR"}
        });
        if(result.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("PC VR "+result.summary.result);
        Debug.Log("S67_PC_OK bytes="+result.summary.totalSize+" mock="+testing);
    }
}
