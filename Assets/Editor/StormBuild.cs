using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using System.IO;

public static class StormBuild
{
    const string ScenePath="Assets/Scenes/67风云.unity";
    [MenuItem("67风云/构建 Windows x64")]
    public static void Build()=>BuildPlayer("Windows/67风云.exe");
    // Isolate trial builds from the playable copy while a match or QA suite is running.
    public static void Candidate()=>BuildPlayer("Logs/Candidate67/Windows/67风云.exe");
    public static void Workshop()=>BuildPlayer("Logs/Workshop67/Windows/67风云.exe");
    static void BuildPlayer(string path){
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        if(!File.Exists(ScenePath)){
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            new GameObject("67风云  |  Storm Director").AddComponent<Frontline>();
            EditorSceneManager.SaveScene(scene,ScenePath);
        }
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
        PlayerSettings.companyName="Block World";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone,"com.blockworld.storm67");
        PlayerSettings.productName="67风云";
        PlayerSettings.bundleVersion="0.11.0";
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1440;
        PlayerSettings.defaultScreenHeight=810;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.usePlayerLog=true;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone,ScriptingImplementation.Mono2x);
        var icon=new Texture2D(128,128,TextureFormat.RGBA32,false);
        for(int x=0;x<128;x++)for(int y=0;y<128;y++){
            float v=106-y,u=x-6-(84-v)*.177f;
            bool stripe=v>=5&&v<81;
            bool six=u>=0&&u<44&&(u<15||v<=18||v>=65||v>=35&&v<49||v>=40&&u>=30);
            bool seven=u>=48&&u<=93&&(v<19||u>=77-(v-18)*.4f&&u<93-(v-18)*.4f);
            int color=stripe&&six?0xF1F4EA:stripe&&seven?0xFFD43F:0x101D23;
            if(v>=87&&v<93&&u>=0&&u<87)color=u<49?0x23E6FA:0xF29C42;
            icon.SetPixel(x,y,Clay.C(color));
        }
        icon.Apply();File.WriteAllBytes("Assets/StormIcon.png",icon.EncodeToPNG());
        AssetDatabase.ImportAsset("Assets/StormIcon.png");
        PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown,new[]{AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/StormIcon.png")});
        AssetDatabase.SaveAssets();
        var report=BuildPipeline.BuildPlayer(new[]{ScenePath},path,BuildTarget.StandaloneWindows64,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed: "+report.summary.result);
        Debug.Log("S67_BUILD_OK "+report.summary.totalSize);
    }
}
