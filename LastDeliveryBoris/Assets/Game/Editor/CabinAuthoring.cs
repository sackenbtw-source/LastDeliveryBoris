using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;

namespace Boris.Editor
{
    public static class CabinAuthoring
    {
        public const string PrefabPath="Assets/Resources/UI/CabinInterface.prefab";
        public const string WorkshopPath="Assets/Scenes/CabinWorkshop.unity";
        static string Work=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../../work"));
        public static void Models()
        {
            Directory.CreateDirectory("Assets/Resources/Art");
            foreach(var name in new[]{"CabinShell","Thermos","CraneFrame","CraneTrolley","MagnetHead","LeverPedestal"})
            {
                var source=AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Art/Models/{name}.fbx");
                if(source==null)throw new Exception("Missing model: "+name);
                var root=new GameObject(name);var model=(GameObject)PrefabUtility.InstantiatePrefab(source,root.transform);
                model.transform.localPosition=Vector3.zero;model.transform.localRotation=Quaternion.identity;model.transform.localScale=Vector3.one;
                PrefabUtility.SaveAsPrefabAsset(root,$"Assets/Resources/Art/{name}.prefab");UnityEngine.Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
        }
        public static void FixRocks()
        {
            var world=UnityEngine.Object.FindFirstObjectByType<SavedWorld>();world.Bind();
            var rocks=world.GetComponentsInChildren<Transform>(true).Where(t=>new[]{"RockA","RockB","RockC"}.Contains(t.name)&&t.GetComponent<MeshFilter>()!=null).ToArray();
            foreach(var old in rocks)
            {
                string path=$"Assets/FirstRouteMeshes/{old.name}_Normalized.asset";
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if(mesh==null)
                {
                    var source=AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Art/Models/{old.name}.fbx");var filter=source.GetComponentInChildren<MeshFilter>();
                    mesh=UnityEngine.Object.Instantiate(filter.sharedMesh);mesh.name=old.name+" in metres";
                    // Single-mesh FBX keeps the 100x unit conversion and axis correction on its root.
                    // Bake both before assigning a gameplay scale, just as multi-object modules do internally.
                    var matrix=filter.transform.localToWorldMatrix;
                    mesh.vertices=mesh.vertices.Select(v=>matrix.MultiplyPoint3x4(v)).ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();
                    AssetDatabase.CreateAsset(mesh,path);
                }
                var rock=new GameObject(old.name+" / visible collision",typeof(MeshFilter),typeof(MeshRenderer));rock.transform.SetParent(old.parent,false);
                rock.transform.position=old.position;rock.transform.localScale=old.localScale;
                rock.GetComponent<MeshFilter>().sharedMesh=mesh;rock.GetComponent<MeshRenderer>().sharedMaterials=old.GetComponent<MeshRenderer>().sharedMaterials;
                foreach(var ob in old.GetComponents<WorldObstacle>())
                {
                    var shape=rock.AddComponent<WorldObstacle>();shape.localCenter=ob.localCenter;shape.localSize=ob.localSize;
                    var c=rock.AddComponent<BoxCollider>();c.center=ob.localCenter;c.size=ob.localSize;rock.layer=9;
                }
                var children=old.Cast<Transform>().ToArray();foreach(var child in children)child.SetParent(rock.transform,true);
                UnityEngine.Object.DestroyImmediate(old.gameObject);
            }
            // The isolated review modules use the same normalized meshes.
            foreach(var name in new[]{"RockA","RockB","RockC"})
            {
                var mesh=AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/FirstRouteMeshes/{name}_Normalized.asset");
                if(mesh==null)continue;
                var source=AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Art/Models/{name}.fbx");
                var root=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));root.GetComponent<MeshFilter>().sharedMesh=mesh;
                root.GetComponent<MeshRenderer>().sharedMaterials=source.GetComponentInChildren<MeshRenderer>().sharedMaterials;
                PrefabUtility.SaveAsPrefabAsset(root,$"Assets/Resources/Art/{name}.prefab");UnityEngine.Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(world.gameObject.scene);EditorSceneManager.SaveOpenScenes();world.Bind();Audit();
        }
        [MenuItem("Boris/Create cabin workshop")]
        public static void Create()
        {
            EditorSceneManager.SaveOpenScenes();
            var world=UnityEngine.Object.FindFirstObjectByType<SavedWorld>();if(world==null)throw new Exception("Open Zapolyarye first");world.Bind();Models();
            Directory.CreateDirectory("Assets/Resources/UI");Directory.CreateDirectory("Assets/CabinMaterials");
            if(!File.Exists(PrefabPath))
            {
                var root=new GameObject("CabinInterface");new CabinHUD(root.transform,true);new CockpitControls(root.transform,null,true);
                var view=root.GetComponent<CabinInterfaceView>();
                view.Board.text="СМЕННОЕ ЗАДАНИЕ\n\nГруз: генератор\nПолучатель: лесной кордон\n\nЗагрузи ящик и закрепи его перед дорогой.";
                view.Hint.text="Груз закреплён. Можно убирать кран и начинать движение.";
                PersistAssets(root);
                PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);UnityEngine.Object.DestroyImmediate(root);
            }
            if(!File.Exists(WorkshopPath))
            {
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var shell=new GameObject("Cabin preview — geometry");AlaskaWorld.Cockpit(shell.transform);PersistAssets(shell);
                var ui=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
                RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.35f,.38f,.40f);
                var light=new GameObject("Workshop daylight").AddComponent<Light>();light.type=LightType.Directional;light.intensity=1.1f;light.transform.rotation=Quaternion.Euler(40,-30,0);
                var camera=new GameObject("Seated preview camera").AddComponent<Camera>();camera.transform.position=SeatedRig.EyeAnchor;camera.transform.rotation=Quaternion.Euler(12,0,0);camera.fieldOfView=90;camera.nearClipPlane=.03f;
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.16f,.20f,.25f);
                EditorSceneManager.SaveScene(scene,WorkshopPath);Selection.activeGameObject=ui;
            }
            AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(SceneWorkflow.ScenePath);Audit();
        }
        static void PersistAssets(GameObject root)
        {
            foreach(var image in root.GetComponentsInChildren<Image>(true))
            {
                if(image.sprite==null||AssetDatabase.Contains(image.sprite))continue;
                var sprite=image.sprite;var texture=sprite.texture;
                if(!File.Exists("Assets/Resources/UI/RoundedPanel.asset"))
                {AssetDatabase.CreateAsset(sprite,"Assets/Resources/UI/RoundedPanel.asset");AssetDatabase.AddObjectToAsset(texture,sprite);}
                image.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Resources/UI/RoundedPanel.asset");
            }
            int i=0;
            foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))foreach(var material in renderer.sharedMaterials)
            {
                if(material==null||AssetDatabase.Contains(material))continue;
                AssetDatabase.CreateAsset(material,AssetDatabase.GenerateUniqueAssetPath($"Assets/CabinMaterials/{root.name}_{i++:000}.mat"));
            }
        }
        [MenuItem("Boris/Edit cabin UI")]
        public static void Open()
        {
            EditorSceneManager.SaveOpenScenes();EditorSceneManager.OpenScene(WorkshopPath);
            var ui=UnityEngine.Object.FindFirstObjectByType<CabinInterfaceView>();Selection.activeGameObject=ui.gameObject;
            PreviewTask();
            var sv=SceneView.lastActiveSceneView??EditorWindow.GetWindow<SceneView>();sv.sceneLighting=true;
            sv.AlignViewToObject(GameObject.Find("Seated preview camera").transform);sv.Repaint();
        }
        [MenuItem("Boris/UI preview/Task card")]
        public static void PreviewTask()=>Preview(true);
        [MenuItem("Boris/UI preview/Operator hint")]
        public static void PreviewHint()=>Preview(false);
        static void Preview(bool task)
        {
            var v=UnityEngine.Object.FindFirstObjectByType<CabinInterfaceView>();if(v==null)return;
            SceneVisibilityManager.instance.Show((task?v.BoardAnchor:v.HintAnchor).gameObject,true);
            SceneVisibilityManager.instance.Hide((task?v.HintAnchor:v.BoardAnchor).gameObject,true);
            foreach(var glyph in v.GetComponentsInChildren<CabinGlyph>(true))glyph.SetAllDirty();
            Canvas.ForceUpdateCanvases();SceneView.RepaintAll();
        }
        [MenuItem("Boris/Save cabin UI to game")]
        public static void ApplyUI()
        {
            if(EditorApplication.isPlaying)throw new Exception("Exit Play mode before saving UI");
            var view=UnityEngine.Object.FindFirstObjectByType<CabinInterfaceView>();if(view==null)throw new Exception("Open CabinWorkshop");
            Undo.RegisterFullObjectHierarchyUndo(view.gameObject,"Save cabin UI to game");
            PrefabUtility.ApplyPrefabInstance(view.gameObject,InteractionMode.AutomatedAction);AssetDatabase.SaveAssets();EditorSceneManager.SaveOpenScenes();
            Debug.Log("Cabin UI saved. Game loads this prefab at startup. Build separately to update the EXE.");
        }
        public static void Audit()
        {
            var sb=new StringBuilder();var world=UnityEngine.Object.FindFirstObjectByType<SavedWorld>();world.Bind();
            foreach(var ob in world.GetComponentsInChildren<WorldObstacle>(true).Where(x=>x.name=="валун у колеи"))
            {
                sb.AppendLine($"OBSTACLE {ob.name} active={ob.isActiveAndEnabled} pos={ob.transform.position} footprint={ob.Footprint} parent={ob.transform.parent?.name}");
                foreach(var mr in ob.transform.parent.GetComponentsInChildren<MeshRenderer>(true))
                    sb.AppendLine($"  mesh={mr.name} active={mr.gameObject.activeInHierarchy} enabled={mr.enabled} bounds={mr.bounds} scale={mr.transform.lossyScale}");
            }
            File.WriteAllText(Path.Combine(Work,"cabin-collision-audit.txt"),sb.ToString());
        }
        public static void SeatLegends()
        {
            var root=PrefabUtility.LoadPrefabContents(PrefabPath);
            foreach(var t in root.GetComponentsInChildren<Transform>(true).Where(t=>t.name=="Lever legend"))
            {t.localPosition=new Vector3(t.localPosition.x,.980f,.025f);t.localRotation=Quaternion.Euler(90,0,0);}
            foreach(var glyph in root.GetComponentsInChildren<CabinGlyph>(true))
            {if(glyph.GetComponent<CanvasRenderer>()==null)glyph.gameObject.AddComponent<CanvasRenderer>();glyph.SetAllDirty();}
            PrefabUtility.SaveAsPrefabAsset(root,PrefabPath);PrefabUtility.UnloadPrefabContents(root);AssetDatabase.SaveAssets();
        }
    }
}
