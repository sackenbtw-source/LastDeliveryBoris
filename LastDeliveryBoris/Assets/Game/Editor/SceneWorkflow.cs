using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Boris.Editor
{
    [InitializeOnLoad]
    public static class SceneWorkflow
    {
        public const string ScenePath="Assets/Scenes/Zapolyarye.unity";
        static readonly string Work=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../work"));
        [Serializable] sealed class Request {public string id,action,target;public float z,yaw=-20,pitch=15,size=4;}
        [Serializable] sealed class Result {public string id,status,detail;}
        static double nextCheck;
        static SceneWorkflow(){EditorApplication.update+=Poll;}
        static void Poll()
        {
            if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.timeSinceStartup<nextCheck)return;
            nextCheck=EditorApplication.timeSinceStartup+1;string file=Path.Combine(Work,"editor-command.json");if(!File.Exists(file))return;
            Request request;
            try{request=JsonUtility.FromJson<Request>(File.ReadAllText(file));}catch{return;}
            if(request==null||string.IsNullOrEmpty(request.id)||SessionState.GetString("BorisRequest","")==request.id)return;
            SessionState.SetString("BorisRequest",request.id);
            try
            {
                switch(request.action)
                {
                    case "create":CreateEditable();break;
                    case "art":ArtPass.Apply();break;
                    case "polish":ArtPass.Polish();break;
                    case "route1":FirstRoutePass.Apply();break;
                    case "road-refine":FirstRoutePass.RefineRoad();break;
                    case "final-polish":FinalPolish.Apply();break;
                    case "cabin-author":CabinAuthoring.Create();break;
                    case "cabin-audit":CabinAuthoring.Audit();break;
                    case "cabin-open":CabinAuthoring.Open();break;
                    case "cabin-models":CabinAuthoring.Models();break;
                    case "cabin-rocks":CabinAuthoring.FixRocks();break;
                    case "cabin-labels":CabinAuthoring.SeatLegends();break;
                    case "prefabs":
                        PrefabUtility.ApplyPrefabInstance(GameObject.Find("Depot hub"),InteractionMode.AutomatedAction);
                        foreach(var t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
                            if(PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject) && PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(t.gameObject)=="Assets/Prefabs/WinterRoadSign.prefab")
                            {PrefabUtility.ApplyPrefabInstance(t.gameObject,InteractionMode.AutomatedAction);break;}
                        AssetDatabase.SaveAssets();EditorSceneManager.SaveOpenScenes();break;
                    case "build":EditorSceneManager.SaveOpenScenes();BuildProject.OutputOverride=Path.Combine(Work,"final-candidate/LastDeliveryBoris.exe");BuildProject.Build();break;
                    case "inspect":Inspect(request.z);break;
                    case "detail":
                        var subject=GameObject.Find(request.target);if(subject==null)throw new Exception("Missing subject: "+request.target);
                        Selection.activeGameObject=subject;
                        var sceneView=SceneView.lastActiveSceneView;
                        sceneView.LookAt(subject.transform.position,Quaternion.Euler(request.pitch,request.yaw,0),request.size,false);sceneView.Repaint();break;
                    case "reopen":EditorSceneManager.SaveOpenScenes();EditorSceneManager.OpenScene(ScenePath);Inspect(request.z);break;
                    default:throw new Exception("Unknown local editor action: "+request.action);
                }
                File.WriteAllText(Path.Combine(Work,"editor-result.json"),JsonUtility.ToJson(new Result{id=request.id,status="OK",detail=request.action},true));
            }
            catch(Exception e){Debug.LogException(e);File.WriteAllText(Path.Combine(Work,"editor-result.json"),JsonUtility.ToJson(new Result{id=request.id,status="ERROR",detail=e.ToString()},true));}
        }
        [MenuItem("Boris/Create editable world")]
        public static void CreateEditable()
        {
            if(File.Exists(ScenePath)){EditorSceneManager.OpenScene(ScenePath);Inspect(0);return;}
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            AlaskaWorld.Build();var saved=AlaskaWorld.Scenery.gameObject.AddComponent<SavedWorld>();AlaskaWorld.Capture(saved);
            new GameObject("Game systems").AddComponent<DeliveryGame>();
            Directory.CreateDirectory("Assets/WorldGenerated");
            var objects=new HashSet<UnityEngine.Object>();int meshNumber=0,materialNumber=0;
            foreach(var filter in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None))
            {
                var mesh=filter.sharedMesh;if(mesh==null||!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(mesh))||!objects.Add(mesh))continue;
                AssetDatabase.CreateAsset(mesh,$"Assets/WorldGenerated/Mesh_{meshNumber++:000}.asset");
            }
            foreach(var renderer in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                foreach(var material in renderer.sharedMaterials)
                {
                    if(material==null||!string.IsNullOrEmpty(AssetDatabase.GetAssetPath(material))||!objects.Add(material))continue;
                    if(material.shader.name=="Boris/WorldText")material.mainTexture=null;
                    AssetDatabase.CreateAsset(material,$"Assets/WorldGenerated/Material_{materialNumber++:000}.mat");
                }
            if(RenderSettings.skybox!=null && !AssetDatabase.Contains(RenderSettings.skybox))AssetDatabase.CreateAsset(RenderSettings.skybox,"Assets/WorldGenerated/Sky.mat");
            AssetDatabase.SaveAssets();EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(),ScenePath);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            saved.Bind();Inspect(0);
            Debug.Log($"EDITABLE WORLD saved: {saved.GetComponentsInChildren<Transform>(true).Length} scene objects, {meshNumber} meshes, {materialNumber} materials.");
        }
        [MenuItem("Boris/Inspect depot")]
        public static void InspectDepot()=>Inspect(0);
        public static void Inspect(float z)
        {
            var scene=SceneView.lastActiveSceneView??EditorWindow.GetWindow<SceneView>();
            scene.sceneLighting=true;scene.LookAt(AlaskaWorld.Point(z)+new Vector3(0,1,0),Quaternion.Euler(23,-32,0),24,false);scene.Repaint();
        }
    }
}
