using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;

namespace Boris.Editor
{
    public static class ArtPass
    {
        static SavedWorld world;
        static Transform art;
        static GameObject Model(string name,Transform parent,Vector3 position,Vector3 scale)
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Art/Models/{name}.fbx");if(asset==null)throw new Exception("Missing Blender export: "+name);
            var go=(GameObject)PrefabUtility.InstantiatePrefab(asset,parent);go.name=name;go.transform.position=position;go.transform.localScale=scale;return go;
        }
        static void Collider(GameObject go,Vector3 center,Vector3 size,bool vehicle=true)
        {
            go.layer=9;var collider=go.AddComponent<BoxCollider>();collider.center=center;collider.size=size;
            if(vehicle){var shape=go.AddComponent<WorldObstacle>();shape.localCenter=center;shape.localSize=size;}
        }
        static void Prefab(GameObject root,string name)
        {
            Directory.CreateDirectory("Assets/Prefabs");PrefabUtility.SaveAsPrefabAssetAndConnect(root,$"Assets/Prefabs/{name}.prefab",InteractionMode.AutomatedAction);
        }
        static void Lamp(Transform parent,Vector3 position,float range,float intensity)
        {
            var go=new GameObject("Warm work light");go.transform.SetParent(parent,false);go.transform.position=position;
            var light=go.AddComponent<Light>();light.type=LightType.Point;light.color=new Color(1,.65f,.32f);light.intensity=intensity;light.range=range;light.shadows=LightShadows.None;
            AlaskaWorld.Box("Lamp shade",parent,position+Vector3.up*.12f,new Vector3(.4f,.12f,.35f),world.ink);
            AlaskaWorld.Box("Lamp diffuser",parent,position,new Vector3(.23f,.12f,.18f),world.lamp);
        }
        public static void Apply()
        {
            AssetDatabase.Refresh();world=UnityEngine.Object.FindFirstObjectByType<SavedWorld>();if(world==null)throw new Exception("Open the editable world first");
            world.Bind();if(GameObject.Find("Art slice / depot and winter road")!=null)throw new Exception("Art slice exists. Edit it in the scene; automatic replacement is disabled.");
            art=new GameObject("Art slice / depot and winter road").transform;art.SetParent(world.transform,false);
            // Runtime visual modules use prefab assets; all .blend originals are outside the Unity import folder.
            Directory.CreateDirectory("Assets/Resources/Art");
            foreach(string name in new[]{"CabinShell","Cargo","Pallet"})
            {
                var module=new GameObject(name);Model(name,module.transform,Vector3.zero,Vector3.one);
                PrefabUtility.SaveAsPrefabAsset(module,$"Assets/Resources/Art/{name}.prefab");UnityEngine.Object.DestroyImmediate(module);
            }
            var parts=world.GetComponentsInChildren<Transform>(true).ToArray();
            string[] depotOld={"Склад / ДЕПО","Building snow roof","Service door","Door step","Service building name","Unlit window","Lit window","Склад выдачи","Store snow roof","Store door"};
            foreach(var t in parts)
                if(t!=null && Mathf.Abs(t.position.z)<25 && depotOld.Contains(t.name))UnityEngine.Object.DestroyImmediate(t.gameObject);
            var depot=new GameObject("Depot hub");depot.transform.SetParent(art,false);
            var office=Model("DepotOffice",depot.transform,AlaskaWorld.Point(0,-10),Vector3.one);Collider(office,new Vector3(0,1.75f,0),new Vector3(7,3.5f,9));
            var store=Model("Store",depot.transform,AlaskaWorld.Point(0,8.1f)+Vector3.forward*2.3f,Vector3.one);Collider(store,new Vector3(0,1.4f,0),new Vector3(4.2f,2.8f,7));
            office.transform.position+=Vector3.forward*2.3f;
            AlaskaWorld.Box("Depot name board",depot.transform,new Vector3(-10,AlaskaWorld.Y(0)+3.05f,-2.48f),new Vector3(3.8f,.48f,.12f),world.blueOrMetal());
            AlaskaWorld.Text("Depot lettering",depot.transform,new Vector3(-10,AlaskaWorld.Y(0)+3.05f,-2.55f),"СЕВЕРНЫЙ УЧАСТОК",.10f,Color.white);
            Lamp(depot.transform,new Vector3(-6.2f,AlaskaWorld.Y(0)+2.8f,2.3f),11,2.3f);
            Lamp(depot.transform,new Vector3(5.65f,AlaskaWorld.Y(0)+2.6f,2.3f),10,2);
            for(int i=0;i<3;i++)
            {
                var drum=Model("FuelDrum",depot.transform,AlaskaWorld.Point(-11,-13+i*.75f),Vector3.one);Collider(drum,new Vector3(0,.45f,0),new Vector3(.62f,.9f,.62f));
            }
            var pile=Model("LogStack",depot.transform,AlaskaWorld.Point(13,-10),Vector3.one);Collider(pile,new Vector3(0,.85f,0),new Vector3(3.5f,1.7f,2.2f));
            Prefab(depot,"DepotHub");
            // Replace every pallet, so support height and the visible timber agree at all deliveries.
            foreach(var t in parts.Where(t=>t!=null && t.name=="Cargo pallet"))
            {
                var position=t.position;position.y=AlaskaWorld.GroundY(position.x,position.z);
                var pallet=Model("Pallet",world.transform,position,Vector3.one);Collider(pallet,new Vector3(0,.1425f,0),new Vector3(1.55f,.285f,1.45f));
                UnityEngine.Object.DestroyImmediate(t.gameObject);
            }
            // Expose a reusable physical road-sign prefab with the support behind the face.
            var sign=world.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name.StartsWith("Sign /"));if(sign!=null)Prefab(sign.gameObject,"WinterRoadSign");
            // First road section uses irregular boughs instead of stacked cone placeholders.
            foreach(var t in parts.Where(t=>t!=null && t.position.z<330 && (t.name=="Spruce crown"||t.name=="Snow on spruce")))UnityEngine.Object.DestroyImmediate(t.gameObject);
            foreach(var trunk in parts.Where(t=>t!=null && t.position.z<330 && t.name=="Spruce trunk"))
            {
                trunk.GetComponent<Renderer>().enabled=false;
                var pos=trunk.position;pos.y=AlaskaWorld.GroundY(pos.x,pos.z)-.16f;
                float scale=trunk.localScale.y*2/8f;
                var tree=Model("Spruce",art,pos,Vector3.one*scale);tree.transform.rotation=Quaternion.Euler(0,(pos.x*17+pos.z*13)%360,0);
                trunk.SetParent(tree.transform,true);
            }
            // Rocks form outcrops away from the road too; their placement has a landscape context.
            foreach(var t in parts.Where(t=>t!=null && t.name=="валун у колеи"))
            {
                var p=t.position;var dimensions=t.localScale;p.y=AlaskaWorld.GroundY(p.x,p.z)-.1f;
                t.GetComponent<Renderer>().enabled=false;var rock=Model("RockA",art,p,new Vector3(dimensions.x,dimensions.y,dimensions.z));t.SetParent(rock.transform,true);
            }
            var random=new System.Random(41);
            for(int i=0;i<24;i++)
            {
                float z=80+i*10,side=i%2==0?-1:1,x=AlaskaWorld.X(z)+side*(12+(float)random.NextDouble()*17);
                var size=new Vector3(1.4f+(float)random.NextDouble()*2.5f,.8f+(float)random.NextDouble()*1.8f,1.3f+(float)random.NextDouble()*2);
                var rock=Model("Rock"+(char)('A'+i%3),art,new Vector3(x,AlaskaWorld.GroundY(x,z)-.25f,z),size);Collider(rock,new Vector3(0,.40f,0),new Vector3(.8f,.8f,.8f));
            }
            // Detailed log stacks match the existing road obstacle footprint.
            foreach(var t in parts.Where(t=>t!=null && t.name=="штабель брёвен"))
            {
                var p=t.position;p.y=AlaskaWorld.GroundY(p.x,p.z)-.03f;var scale=new Vector3(t.localScale.x/3.5f,t.localScale.y/1.8f,t.localScale.z/2.2f);
                t.GetComponent<Renderer>().enabled=false;var stack=Model("LogStack",art,p,scale);t.SetParent(stack.transform,true);
            }
            // Remove former snow lids over the newly modelled timber / rock silhouettes.
            foreach(var t in parts.Where(t=>t!=null && (t.name=="Snow on штабель брёвен"||t.name=="Snow on валун у колеи")))UnityEngine.Object.DestroyImmediate(t.gameObject);
            SetDusk();
            foreach(var renderer in world.GetComponentsInChildren<MeshRenderer>(true))
                if(renderer.GetComponent<TextMesh>()==null)GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,StaticEditorFlags.BatchingStatic);
            // Materials and colliders follow their scene objects after manual edits.
            world.Bind();EditorUtility.SetDirty(world);AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();
            SceneWorkflow.Inspect(0);Debug.Log("ART SLICE SAVED / Blender models, editable prefabs, dusk lights");
        }
        static Material blueOrMetal(this SavedWorld saved)=>saved.metal;
        public static void Polish()
        {
            world=UnityEngine.Object.FindFirstObjectByType<SavedWorld>();world.Bind();
            // FBX axis conversion mirrors X relative to our Unity-space construction coordinates.
            // These two asymmetric modules must face their doors toward the central loading bay.
            foreach(string building in new[]{"DepotOffice","Store"})
            {
                var module=GameObject.Find("Depot hub/"+building);if(module!=null)module.transform.localScale=new Vector3(-1,1,1);
            }
            var firstSign=GameObject.Find("Sign / КОРДОН →");if(firstSign!=null)firstSign.GetComponentInChildren<TextMesh>().text="КОРДОН\n0,8 КМ";
            if(GameObject.Find("Depot lamp bracket left")==null)
            {
                var hub=GameObject.Find("Depot hub").transform;float y=AlaskaWorld.Y(0);
                AlaskaWorld.Box("Depot lamp bracket left",hub,new Vector3(-6.45f,y+2.88f,2.3f),new Vector3(.55f,.07f,.07f),world.ink);
                AlaskaWorld.Box("Depot lamp bracket right",hub,new Vector3(5.88f,y+2.68f,2.3f),new Vector3(.55f,.07f,.07f),world.ink);
            }
            foreach(string name in new[]{"CabinShell","Cargo","Pallet","CraneFrame"})
            {
                var module=new GameObject(name);Model(name,module.transform,Vector3.zero,Vector3.one);
                PrefabUtility.SaveAsPrefabAsset(module,$"Assets/Resources/Art/{name}.prefab");UnityEngine.Object.DestroyImmediate(module);
            }
            var sky=RenderSettings.skybox;sky.shader=Shader.Find("Boris/DuskSky");sky.SetColor("_Top",new Color(.075f,.12f,.24f));sky.SetColor("_Horizon",new Color(.30f,.36f,.46f));EditorUtility.SetDirty(sky);
            world.snow.shader=Shader.Find("Boris/SnowSurface");world.snow.SetFloat("_Road",0);EditorUtility.SetDirty(world.snow);
            world.road.shader=Shader.Find("Boris/SnowSurface");world.road.SetFloat("_Road",1);EditorUtility.SetDirty(world.road);
            world.road.color=new Color(.48f,.55f,.59f);
            foreach(var f in world.GetComponentsInChildren<MeshFilter>())
            {
                if(f.name!="Winter road")continue;
                var mesh=f.sharedMesh;var vertices=mesh.vertices;var uv=new Vector2[vertices.Length];
                for(int i=0;i<uv.Length;i++)uv[i]=new Vector2((vertices[i].x-AlaskaWorld.X(vertices[i].z))/(AlaskaWorld.RoadHalfWidth(vertices[i].z)*2)+.5f,vertices[i].z);
                mesh.uv=uv;EditorUtility.SetDirty(mesh);
            }
            var posts=world.GetComponentsInChildren<Transform>().Where(t=>t.name=="Sign support").ToArray();
            foreach(var sign in world.GetComponentsInChildren<Transform>().Where(t=>t.name.StartsWith("Sign /")))
            {
                var post=posts.OrderBy(t=>(new Vector2(t.position.x,t.position.z)-new Vector2(sign.position.x,sign.position.z)).sqrMagnitude).FirstOrDefault();
                if(post==null)continue;
                post.SetParent(sign,false);post.localPosition=new Vector3(0,-.95f,.16f);post.localRotation=Quaternion.identity;post.localScale=new Vector3(.13f,2.55f,.13f);
            }
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();SceneWorkflow.Inspect(0);
        }
        static void SetDusk()
        {
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.25f,.32f,.45f);RenderSettings.ambientEquatorColor=new Color(.22f,.27f,.34f);RenderSettings.ambientGroundColor=new Color(.13f,.17f,.22f);
            RenderSettings.fogColor=new Color(.25f,.33f,.43f);RenderSettings.fogDensity=.005f;
            foreach(var sun in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))if(sun.type==LightType.Directional)
            {sun.color=new Color(.62f,.73f,1);sun.intensity=.65f;sun.transform.rotation=Quaternion.Euler(12,-30,0);}
            var sky=RenderSettings.skybox;if(sky!=null){sky.SetFloat("_Exposure",.5f);sky.SetColor("_SkyTint",new Color(.28f,.36f,.55f));sky.SetFloat("_AtmosphereThickness",1.4f);EditorUtility.SetDirty(sky);}
        }
    }
}
