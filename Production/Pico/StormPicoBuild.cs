// Editor code used only in the independent Android staging project.
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Android;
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
using Unity.XR.OpenXR.Features.PICOSupport;
using Debug=UnityEngine.Debug;

// Unity's dependency scan can request INTERNET for an unused networking module.
// This game reads local data only, so keep the Android manifest offline as well.
public sealed class StormOfflineManifest : IPostGenerateGradleAndroidProject
{
    public int callbackOrder=>int.MaxValue;
    public void OnPostGenerateGradleAndroidProject(string path){
        var file=Path.Combine(path,"src/main/AndroidManifest.xml");
        if(!File.Exists(file))throw new BuildFailedException("Missing Android manifest");
        var doc=new System.Xml.XmlDocument();
        doc.Load(file);
        var manifest=doc.DocumentElement;
        var entries=manifest.SelectNodes("uses-permission").OfType<System.Xml.XmlElement>().ToArray();
        foreach(var node in entries)
            if(node.GetAttribute("name","http://schemas.android.com/apk/res/android")=="android.permission.INTERNET")
                manifest.RemoveChild(node);
        const string ns="http://schemas.android.com/apk/res/android";
        const string tracking="android.hardware.vr.headtracking";
        var pose=manifest.SelectNodes("uses-feature").OfType<System.Xml.XmlElement>()
            .FirstOrDefault(e=>e.GetAttribute("name",ns)==tracking);
        if(pose==null){
            pose=doc.CreateElement("uses-feature");
            manifest.InsertBefore(pose,manifest.SelectSingleNode("application"));
        }
        pose.SetAttribute("name",ns,tracking);
        pose.SetAttribute("version",ns,"1");
        pose.SetAttribute("required",ns,"true");
        doc.Save(file);
        Debug.Log("S67_PICO_OFFLINE");
    }
}

public static class StormPicoBuild
{
    const string Entry="Assets/Scenes/67风云.unity";
    const BuildTargetGroup Group=BuildTargetGroup.Android;
    static string Setting(string key){
        string value=Environment.GetEnvironmentVariable(key);
        if(string.IsNullOrWhiteSpace(value))throw new BuildFailedException("Missing "+key);
        return value;
    }
    static void OpenXR(){
        if(!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey,out XRGeneralSettingsPerBuildTarget root)){
            root=ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
            AssetDatabase.CreateAsset(root,"Assets/StormXR.asset");
            EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey,root,true);
        }
        if(!root.HasManagerSettingsForBuildTarget(Group))root.CreateDefaultManagerSettingsForBuildTarget(Group);
        var general=root.SettingsForBuildTarget(Group);
        general.InitManagerOnStart=true;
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
        foreach(var feature in xr.GetFeatures()){
            if(feature==null)continue;
            feature.enabled=feature is PICOFeature||feature is OpenXRExtensions||
                feature is PICO4UltraControllerProfile||feature is PICO4ControllerProfile||
                feature is DisplayRefreshRateFeature||feature is FoveationFeature;
            EditorUtility.SetDirty(feature);
            if(feature.enabled)Debug.Log("S67_XR_FEATURE "+feature.GetType().FullName);
        }
        foreach(var cls in new[]{typeof(PICOFeature),typeof(OpenXRExtensions),typeof(PICO4UltraControllerProfile),typeof(PICO4ControllerProfile),typeof(DisplayRefreshRateFeature),typeof(FoveationFeature)})
            if(xr.GetFeature(cls)==null||!xr.GetFeature(cls).enabled)throw new BuildFailedException("Missing "+cls);
        var config=PICOProjectSetting.GetProjectConfig();
        config.displayFrequency=SystemDisplayFrequency.RefreshRate72;
        config.foveationEnable=true;
        config.foveatedRenderingMode=FoveationFeature.FoveatedRenderingMode.FixedFoveatedRendering;
        config.foveatedRenderingLevel=FoveationFeature.FoveatedRenderingLevel.Medium;
        EditorUtility.SetDirty(config);EditorUtility.SetDirty(xr);
        AssetDatabase.SaveAssets();
        Debug.Log("S67_XR_SETUP "+manager.activeLoaders.First().GetType()+" "+xr.renderMode+" PICO="+PICOFeature.SDKVersion);
    }
    public static void Configure(){
        if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)throw new BuildFailedException("Android required");
        if(!File.Exists(Entry))throw new BuildFailedException(Entry);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(Entry,true)};
        PlayerSettings.productName="67风云";
        PlayerSettings.companyName="Block World";
        PlayerSettings.SetApplicationIdentifier(Group,"com.blockworld.storm67.pico");
        PlayerSettings.bundleVersion="0.11.0";
        PlayerSettings.Android.bundleVersionCode=110;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel29;
        PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)35;
        PlayerSettings.SetScriptingBackend(Group,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        PlayerSettings.Android.useCustomKeystore=false;
        PlayerSettings.Android.buildApkPerCpuArchitecture=false;
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.Vulkan});
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android,ManagedStrippingLevel.Low);
        PlayerSettings.SetIl2CppCompilerConfiguration(NamedBuildTarget.Android,Il2CppCompilerConfiguration.Release);
        PlayerSettings.SetIl2CppCodeGeneration(NamedBuildTarget.Android,Il2CppCodeGeneration.OptimizeSpeed);
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.LandscapeLeft;
        PlayerSettings.Android.minifyRelease=false;
        PlayerSettings.runInBackground=false;
        PlayerSettings.Android.forceSDCardPermission=false;
        PlayerSettings.Android.forceInternetPermission=false;
        PlayerSettings.MTRendering=true;
        PlayerSettings.graphicsJobs=false;
        EditorUserBuildSettings.buildAppBundle=false;
        EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
        EditorUserBuildSettings.androidBuildSystem=AndroidBuildSystem.Gradle;
        AssetDatabase.SaveAssets();
        OpenXR();
        Debug.Log("S67_ANDROID_READY scene="+Entry);
    }
    public static void Build(){
        Configure();
        // This machine can contain stale Unity paths from another project. Setting an
        // invalid path via AndroidExternalToolsSettings would throw during restoration.
        var roots=new[]{"AndroidSdkRoot","AndroidNdkRootR23B","Jdk11Path"};
        var switches=new[]{"SdkUseEmbedded","NdkUseEmbedded","JdkUseEmbedded"};
        var original=roots.Select(k=>EditorPrefs.HasKey(k)?EditorPrefs.GetString(k):null).ToArray();
        var embedded=switches.Select(k=>EditorPrefs.HasKey(k)?(bool?)EditorPrefs.GetBool(k):null).ToArray();
        try{
            var paths=new[]{Setting("STORM_SDK"),Setting("STORM_NDK"),Setting("STORM_JDK")};
            for(int i=0;i<roots.Length;i++){
                EditorPrefs.SetBool(switches[i],false);
                EditorPrefs.SetString(roots[i],paths[i]);
            }
            AndroidExternalToolsSettings.jdkRootPath=paths[2];
            AndroidExternalToolsSettings.sdkRootPath=paths[0];
            AndroidExternalToolsSettings.ndkRootPath=paths[1];
            Debug.Log("S67_ANDROID_TOOLS "+AndroidExternalToolsSettings.sdkRootPath+" | "+AndroidExternalToolsSettings.ndkRootPath+" | "+AndroidExternalToolsSettings.jdkRootPath);
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
                scenes=new[]{Entry},locationPathName=Setting("STORM_APK"),
                target=BuildTarget.Android,options=BuildOptions.None
            });
            if(result.summary.result!=BuildResult.Succeeded)throw new BuildFailedException("Android "+result.summary.result);
            Debug.Log("S67_APK_OK bytes="+result.summary.totalSize);
        }finally{
            for(int i=0;i<roots.Length;i++){
                if(original[i]==null)EditorPrefs.DeleteKey(roots[i]);else EditorPrefs.SetString(roots[i],original[i]);
                if(embedded[i].HasValue)EditorPrefs.SetBool(switches[i],embedded[i].Value);else EditorPrefs.DeleteKey(switches[i]);
            }
        }
    }
}
