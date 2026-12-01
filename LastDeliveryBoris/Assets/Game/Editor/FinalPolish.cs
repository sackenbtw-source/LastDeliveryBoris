using System;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

namespace Boris.Editor
{
    public static class FinalPolish
    {
        public static void Apply()
        {
            var plugin=(PluginImporter)AssetImporter.GetAtPath("Assets/Plugins/Bhaptics/x86_64/bhaptics_library.dll");
            plugin.SetCompatibleWithAnyPlatform(false);plugin.SetCompatibleWithEditor(true);
            plugin.SetEditorData("OS","Windows");plugin.SetEditorData("CPU","x86_64");
            plugin.SetCompatibleWithPlatform(BuildTarget.StandaloneWindows64,true);plugin.SetPlatformData(BuildTarget.StandaloneWindows64,"CPU","x86_64");plugin.SaveAndReimport();
            EditorSceneManager.SaveOpenScenes();EditorSceneManager.OpenScene(SceneWorkflow.ScenePath);
            var shader=Shader.Find("Boris/WeatheredGranite");if(shader==null)throw new Exception("Missing granite shader");
            const string matPath="Assets/FirstRouteMeshes/Granite.mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if(material==null){material=new Material(shader);AssetDatabase.CreateAsset(material,matPath);}else material.shader=shader;
            foreach(var name in new[]{"RockA","RockB","RockC"})
            {
                AssetDatabase.ImportAsset($"Assets/Game/Art/Models/{name}.fbx",ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
                var source=AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Art/Models/{name}.fbx").GetComponentInChildren<MeshFilter>();
                var baked=UnityEngine.Object.Instantiate(source.sharedMesh);var matrix=source.transform.localToWorldMatrix;
                baked.vertices=baked.vertices.Select(v=>matrix.MultiplyPoint3x4(v)).ToArray();
                baked.normals=baked.normals.Select(n=>matrix.inverse.transpose.MultiplyVector(n).normalized).ToArray();baked.RecalculateBounds();
                var target=AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/FirstRouteMeshes/{name}_Normalized.asset");
                EditorUtility.CopySerialized(baked,target);EditorUtility.SetDirty(target);UnityEngine.Object.DestroyImmediate(baked);
                foreach(var f in UnityEngine.Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include,FindObjectsSortMode.None))
                    if(f.sharedMesh==target)f.GetComponent<Renderer>().sharedMaterials=new[]{material};
                var path=$"Assets/Resources/Art/{name}.prefab";var prefab=PrefabUtility.LoadPrefabContents(path);
                prefab.GetComponentInChildren<Renderer>().sharedMaterials=new[]{material};PrefabUtility.SaveAsPrefabAsset(prefab,path);PrefabUtility.UnloadPrefabContents(prefab);
                Debug.Log($"FINAL ROCK {name}: vertices={target.vertexCount}; bounds={target.bounds}");
            }
            var font=Resources.Load<Font>("Fonts/Signage");if(font==null||!font.HasCharacter('Я'))throw new Exception("Missing Cyrillic sign font");
            var world=UnityEngine.Object.FindFirstObjectByType<SavedWorld>();world.Bind();
            foreach(var tm in world.GetComponentsInChildren<TextMesh>(true)){tm.font=font;tm.fontStyle=FontStyle.Normal;EditorUtility.SetDirty(tm);}
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(world.gameObject.scene);EditorSceneManager.SaveOpenScenes();
            CabinAuthoring.Audit();
        }
    }
}
