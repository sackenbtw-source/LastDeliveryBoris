using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.Interactions;

namespace Boris.Editor
{
    public static class BuildProject
    {
        public static string OutputOverride;
        [UnityEditor.Callbacks.PostProcessBuild]
        static void CopyCabRadio(BuildTarget target,string playerPath)
        {
            if(target!=BuildTarget.StandaloneWindows64)return;
            string source=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Радио");
            if(!Directory.Exists(source))return;
            string destination=Path.Combine(Path.GetDirectoryName(Path.GetFullPath(playerPath)),"Радио");
            if(string.Equals(source,destination,System.StringComparison.OrdinalIgnoreCase))return;
            foreach(string track in Directory.EnumerateFiles(source))
            {
                string extension=Path.GetExtension(track).ToLowerInvariant();
                if(extension!=".mp3" && extension!=".wav" && extension!=".ogg")continue;
                Directory.CreateDirectory(destination);
                File.Copy(track,Path.Combine(destination,Path.GetFileName(track)),true);
            }
        }
        public static void Configure()
        {
            ProtocolCheck.Run();
            VehicleCheck.Run();
            Directory.CreateDirectory("Assets/Resources");
            if(!File.Exists("Assets/Resources/WorldText.mat"))AssetDatabase.CreateAsset(new Material(Shader.Find("Boris/WorldText")),"Assets/Resources/WorldText.mat");
            if(!File.Exists("Assets/Resources/StandardShader.mat"))
            {
                AssetDatabase.CreateAsset(new Material(Shader.Find("Standard")),"Assets/Resources/StandardShader.mat");
                var emission=new Material(Shader.Find("Standard"));emission.EnableKeyword("_EMISSION");emission.SetColor("_EmissionColor",Color.white);
                AssetDatabase.CreateAsset(emission,"Assets/Resources/EmissionShader.mat");
                AssetDatabase.CreateAsset(new Material(Shader.Find("Skybox/Procedural")),"Assets/Resources/SkyShader.mat");
            }
            PlayerSettings.companyName="Boris Delivery";PlayerSettings.productName="Last Delivery Boris";
            PlayerSettings.defaultScreenWidth=1440;PlayerSettings.defaultScreenHeight=900;
            PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.runInBackground=false;
            PlayerSettings.colorSpace=ColorSpace.Linear;
            PlayerSettings.graphicsJobs=false;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64,false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64,new[]{UnityEngine.Rendering.GraphicsDeviceType.Direct3D11});
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
            var settings=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            settings.FindProperty("activeInputHandler").intValue=1;settings.ApplyModifiedPropertiesWithoutUndo();
            QualitySettings.antiAliasing=4;QualitySettings.shadowDistance=65;QualitySettings.vSyncCount=0;
            var graphics=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]);
            graphics.FindProperty("m_FogStripping").intValue=1; // Custom: runtime-generated world.
            graphics.FindProperty("m_FogKeepLinear").boolValue=true;
            graphics.FindProperty("m_FogKeepExp").boolValue=true;
            graphics.FindProperty("m_FogKeepExp2").boolValue=true;
            graphics.ApplyModifiedPropertiesWithoutUndo();
            Directory.CreateDirectory("Assets/Scenes");
            if(!File.Exists("Assets/Scenes/Zapolyarye.unity"))throw new System.Exception("Create the authored scene using Boris > Create editable world first.");
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Zapolyarye.unity",true)};
            var general=XRGeneralSettingsPerBuildTarget.XRGeneralSettingsForBuildTarget(BuildTargetGroup.Standalone);
            if(general==null)
            {
                var per=ScriptableObject.CreateInstance<XRGeneralSettingsPerBuildTarget>();
                Directory.CreateDirectory("Assets/XR");AssetDatabase.CreateAsset(per,"Assets/XR/General.asset");
                EditorBuildSettings.AddConfigObject(XRGeneralSettings.k_SettingsKey,per,true);
                general=ScriptableObject.CreateInstance<XRGeneralSettings>();AssetDatabase.AddObjectToAsset(general,per);
                per.SetSettingsForBuildTarget(BuildTargetGroup.Standalone,general);
            }
            if(general.Manager==null) {general.Manager=ScriptableObject.CreateInstance<XRManagerSettings>();AssetDatabase.AddObjectToAsset(general.Manager,AssetDatabase.GetAssetPath(general));}
            general.InitManagerOnStart=false;
            general.Manager.automaticLoading=false;general.Manager.automaticRunning=false;
            XRPackageMetadataStore.AssignLoader(general.Manager,"UnityEngine.XR.OpenXR.OpenXRLoader",BuildTargetGroup.Standalone);
            var xr=OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Standalone);
            if(xr!=null) {var touch=xr.GetFeature<OculusTouchControllerProfile>();if(touch!=null)touch.enabled=true;EditorUtility.SetDirty(xr);}
            EditorUtility.SetDirty(general);EditorUtility.SetDirty(general.Manager);
            AssetDatabase.SaveAssets();
            Debug.Log("BORIS PROJECT CONFIGURED");
        }
        public static void Build()
        {
            Configure();
            var args=System.Environment.GetCommandLineArgs();int outputFlag=System.Array.IndexOf(args,"-boris-output");
            string output=OutputOverride ?? (outputFlag>=0 && outputFlag+1<args.Length?args[outputFlag+1]:"../Build/LastDeliveryBoris.exe");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Zapolyarye.unity"},locationPathName=output,target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
            Debug.Log("BORIS BUILD: "+report.summary.result);
            if(report.summary.result!=BuildResult.Succeeded)throw new System.Exception("Build failed");
        }
    }
}
