using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace Boris.Editor
{
    public static class FirstRoutePass
    {
        static SavedWorld world;static Transform root;
        static GameObject Model(string name,Transform parent,Vector3 pos,Vector3 scale,float yaw=0)
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Art/Models/{name}.fbx");if(asset==null)throw new Exception("Missing model: "+name);
            var go=(GameObject)PrefabUtility.InstantiatePrefab(asset,parent);go.name=name;go.transform.position=pos;go.transform.localScale=scale;go.transform.rotation=Quaternion.Euler(0,yaw,0);return go;
        }
        static void Solid(GameObject go,Vector3 center,Vector3 size)
        {go.layer=9;var c=go.AddComponent<BoxCollider>();c.center=center;c.size=size;var w=go.AddComponent<WorldObstacle>();w.localCenter=center;w.localSize=size;}
        static void Remove(GameObject go){if(go!=null)UnityEngine.Object.DestroyImmediate(go);}
        static void Unpack(GameObject go){if(PrefabUtility.IsAnyPrefabInstanceRoot(go))PrefabUtility.UnpackPrefabInstance(go,PrefabUnpackMode.OutermostRoot,InteractionMode.AutomatedAction);}
        static Vector3 Point(float z,float offset=0)=>AlaskaWorld.Point(z,offset);
        static void Fixture(Transform parent,Vector3 wall,float yaw,float power=2.3f)
        {
            var fixture=Model("WallLamp",parent,wall,Vector3.one,yaw);
            var light=new GameObject("Warm exterior light").AddComponent<Light>();light.transform.SetParent(fixture.transform,false);light.transform.localPosition=new Vector3(0,-.045f,-.48f);
            light.type=LightType.Point;light.color=new Color(1,.64f,.32f);light.range=13;light.intensity=power;light.renderMode=LightRenderMode.ForcePixel;light.shadows=LightShadows.None;
        }
        static void RoadLog(float z,float offset,float yaw,float length=1)
        {
            var log=Model("LooseLog",root,Point(z,offset)-Vector3.up*.055f,new Vector3(1,1,length),yaw);
            Solid(log,new Vector3(0,.28f,0),new Vector3(.56f,.56f,3.2f));
        }
        static void SnowMound(float z,float offset,float width,float length,float height)
        {
            int rings=8,sides=16;var vertices=new Vector3[(rings+1)*(sides+1)];var triangles=new System.Collections.Generic.List<int>();
            var p=Point(z,offset);
            for(int j=0;j<=rings;j++)for(int i=0;i<=sides;i++)
            {
                float r=j/(float)rings,a=i/(float)sides*Mathf.PI*2;float x=p.x+Mathf.Cos(a)*r*width*.5f,zz=z+Mathf.Sin(a)*r*length*.5f;
                vertices[j*(sides+1)+i]=new Vector3(x,AlaskaWorld.GroundY(x,zz)-.08f+height*(1-r*r)*(1+.08f*r*Mathf.Sin(a*3)),zz);
                if(j<rings && i<sides){int k=j*(sides+1)+i;triangles.AddRange(new[]{k,k+1,k+sides+1,k+1,k+sides+2,k+sides+1});}
            }
            var mesh=new Mesh{name="Wind-shaped snow"};mesh.vertices=vertices;mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
            string path=$"Assets/FirstRouteMeshes/Snow_{z:0000}_{offset:0}.asset";mesh=SaveMesh(mesh,path);
            var go=new GameObject("Wind shaped snowbank",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(root,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=world.snow;
            // The outer compacted core blocks a vehicle; the feathered verge remains soft visually.
            var core=new GameObject("Compacted snow core");core.transform.SetParent(root,false);core.transform.position=p;
            Solid(core,new Vector3(0,height*.35f,0),new Vector3(width*.66f,height*.7f,length*.75f));
        }
        static Mesh SaveMesh(Mesh mesh,string path)
        {
            if(mesh.vertices.Any(v=>!float.IsFinite(v.x)||!float.IsFinite(v.y)||!float.IsFinite(v.z)))throw new Exception("Invalid mesh coordinate: "+path);
            var old=AssetDatabase.LoadAssetAtPath<Mesh>(path);if(old==null){AssetDatabase.CreateAsset(mesh,path);return mesh;}
            EditorUtility.CopySerialized(mesh,old);UnityEngine.Object.DestroyImmediate(mesh);EditorUtility.SetDirty(old);return old;
        }
        static void SnowBerm(int side)
        {
            const int rows=64,cols=12;var vertices=new Vector3[(rows+1)*(cols+1)];var triangles=new System.Collections.Generic.List<int>();
            for(int row=0;row<=rows;row++)for(int col=0;col<=cols;col++)
            {
                float u=row/(float)rows,z=Mathf.Lerp(601,653,u),v=col/(float)cols*2-1;
                float center=AlaskaWorld.X(z)+side*(AlaskaWorld.RoadHalfWidth(z)+1.25f);
                float x=center+v*(1.85f+.18f*Mathf.Sin(z*.21f+side));
                float height=(.90f+.16f*Mathf.Sin(z*.28f+side))*Mathf.Pow(Mathf.Clamp01(Mathf.Sin(Mathf.PI*u)),.55f)*Mathf.Pow(Mathf.Max(0,1-v*v),1.25f);
                vertices[row*(cols+1)+col]=new Vector3(x,AlaskaWorld.GroundY(x,z)+height-.06f,z);
                if(row<rows && col<cols){int k=row*(cols+1)+col;triangles.AddRange(new[]{k,k+cols+1,k+1,k+1,k+cols+1,k+cols+2});}
            }
            var mesh=new Mesh{name="Ploughed snow verge"};mesh.vertices=vertices;mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh=SaveMesh(mesh,$"Assets/FirstRouteMeshes/Berm_{side}.asset");
            var go=new GameObject("Continuous snow verge",typeof(MeshFilter),typeof(MeshRenderer));go.transform.SetParent(root,false);go.GetComponent<MeshFilter>().sharedMesh=mesh;go.GetComponent<MeshRenderer>().sharedMaterial=world.snow;
            for(float z=608;z<650;z+=8)
            {
                var core=new GameObject("Snow verge core");core.transform.SetParent(root,false);core.transform.position=Point(z,side*(AlaskaWorld.RoadHalfWidth(z)+1.35f));Solid(core,new Vector3(0,.28f,0),new Vector3(1.9f,.56f,8));
            }
        }
        public static void RefineRoad()
        {
            world=UnityEngine.Object.FindFirstObjectByType<SavedWorld>();world.Bind();root=GameObject.Find("First route / finished sector").transform;
            foreach(var t in root.GetComponentsInChildren<Transform>(true).Where(t=>new[]{"Buried timber crossing","Wind shaped snowbank","Compacted snow core","Continuous snow verge","Snow verge core"}.Contains(t.name)).ToArray())Remove(t.gameObject);
            int index=0;
            for(float z=550;z<590;z+=.245f)
            {
                float r=.40f+.025f*Mathf.Sin(index*1.3f);var log=Model("LooseLog",root,Point(z)-Vector3.up*.15f,new Vector3(r,r,(AlaskaWorld.RoadHalfWidth(z)*2+.3f)/3.2f),90);
                log.name="Buried timber crossing";
                foreach(var renderer in log.GetComponentsInChildren<Renderer>())if(renderer.name.StartsWith("Uneven snow"))renderer.enabled=index%9==0;
                index++;
            }
            SnowMound(694,-5.6f,5.6f,9,.9f);SnowBerm(-1);SnowBerm(1);
            foreach(var renderer in root.GetComponentsInChildren<MeshRenderer>(true))if(renderer.GetComponent<TextMesh>()==null)GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,StaticEditorFlags.BatchingStatic);
            world.Bind();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();SceneWorkflow.Inspect(565);
        }
        public static void Apply()
        {
            world=UnityEngine.Object.FindFirstObjectByType<SavedWorld>();if(world==null)throw new Exception("Open Zapolyarye first");world.Bind();
            if(GameObject.Find("First route / finished sector")!=null)throw new Exception("First route already exists; edit the saved scene instead of re-running this destructive migration.");
            root=new GameObject("First route / finished sector").transform;root.SetParent(world.transform,false);
            Directory.CreateDirectory("Assets/FirstRouteMeshes");Directory.CreateDirectory("Assets/Resources/Art");
            foreach(string name in new[]{"CabinShell","Cargo","Pallet","CraneFrame","Thermos","DepotOffice","Store","Spruce","FuelDrum","LogStack","LooseLog","Stump","WallLamp","Trailer","RockA","RockB","RockC"})
            {
                var module=new GameObject(name);Model(name,module.transform,Vector3.zero,Vector3.one);
                PrefabUtility.SaveAsPrefabAsset(module,$"Assets/Resources/Art/{name}.prefab");Remove(module);
            }
            var depot=GameObject.Find("Depot hub");Unpack(depot);
            foreach(var child in depot.GetComponentsInChildren<Transform>(true).ToArray())
                if(child!=null && new[]{"Warm work light","Lamp shade","Lamp diffuser","Depot lamp bracket left","Depot lamp bracket right"}.Contains(child.name))Remove(child.gameObject);
            Fixture(depot.transform,Point(2.3f,-6.40f)+Vector3.up*2.8f,-90);
            Fixture(depot.transform,Point(2.3f,5.94f)+Vector3.up*2.65f,90);
            int barrel=0;foreach(var drum in depot.GetComponentsInChildren<Transform>().Where(t=>t.name=="FuelDrum"))
            {drum.position=Point(8.8f+barrel*.78f,5.7f);barrel++;}
            // All pallet signs attach to their posts. The old 11 cm gap was visible from the side.
            var all=world.GetComponentsInChildren<Transform>(true).ToArray();
            foreach(var board in all.Where(t=>t!=null && t.name=="Dock instruction board"))
            {
                var post=all.Where(t=>t!=null && t.name=="Dock sign post").OrderBy(t=>(new Vector2(t.position.x,t.position.z)-new Vector2(board.position.x,board.position.z)).sqrMagnitude).First();
                var p=post.position;p.z=board.position.z+.075f;post.position=p;
            }
            foreach(var sign in all.Where(t=>t!=null && t.name.StartsWith("Sign /")))
            {
                var post=sign.Find("Sign support");if(post!=null){var p=post.localPosition;p.z=.098f;post.localPosition=p;}
            }
            // Extend the established spruce model through the complete first mission and its far backdrop.
            foreach(var t in all.Where(t=>t!=null && t.position.z>=330 && t.position.z<990 && (t.name=="Spruce crown"||t.name=="Snow on spruce")))Remove(t.gameObject);
            foreach(var trunk in all.Where(t=>t!=null && t.position.z>=330 && t.position.z<990 && t.name=="Spruce trunk"))
            {
                trunk.GetComponent<Renderer>().enabled=false;var p=trunk.position;p.y=AlaskaWorld.GroundY(p.x,p.z)-.16f;float scale=trunk.lossyScale.y*2/8;
                var tree=Model("Spruce",root,p,Vector3.one*scale,(p.x*17+p.z*13)%360);trunk.SetParent(tree.transform,true);
            }
            // Remove the stretched timber copies and their old artificial footprints.
            foreach(var t in all.Where(t=>t!=null && t.name=="LogStack" && t.position.z>70 && t.position.z<150).ToArray())Remove(t.gameObject);
            foreach(var t in all.Where(t=>t!=null && new[]{"край вырубки","Snow on край вырубки","снежный нанос","Snow on снежный нанос"}.Contains(t.name) && t.position.z<900).ToArray())Remove(t.gameObject);
            RoadLog(110,-3.3f,65,1.10f);RoadLog(117,-4.6f,-24,.94f);RoadLog(123,-5.1f,18,1.05f);
            var stump=Model("Stump",root,Point(465,-5.7f)-Vector3.up*.04f,Vector3.one);Solid(stump,new Vector3(0,.3f,0),new Vector3(.9f,.6f,.9f));
            RoadLog(468,-4.2f,78,1.35f);
            for(int i=0;i<5;i++)
            {
                float z=107+i*7,offset=-9-(i%2)*3;var cut=Model("Stump",root,Point(z,offset)-Vector3.up*.05f,Vector3.one*(.7f+i*.08f));Solid(cut,new Vector3(0,.3f,0),new Vector3(.9f,.6f,.9f));
            }
            // The visual timber crossing now has real round cross-members sunk into the roadbed.
            foreach(var t in all.Where(t=>t!=null && t.name=="Embedded corduroy timber"))Remove(t.gameObject);
            for(float z=550;z<590;z+=2.5f)
            {
                var log=Model("LooseLog",root,Point(z)-Vector3.up*.11f,new Vector3(.32f,.32f,3.4f),90);
                log.name="Buried timber crossing";log.transform.rotation=Quaternion.Euler(0,90,-AlaskaWorld.Bank(z));
                // Embedded timber remains traversable; surface response comes from Roughness, as in the greybox.
            }
            SnowMound(694,-5.6f,5.6f,9,.9f);
            foreach(float z in new[]{609f,621f,633f,645f})foreach(int side in new[]{-1,1})SnowMound(z,side*(AlaskaWorld.RoadHalfWidth(z)+1.5f),3.7f,13,1.05f);
            foreach(float z in new[]{340f,455f,584f,715f,803f})
            {
                var rock=Model(z%2<1?"RockB":"RockC",root,Point(z,-14)-Vector3.up*.25f,new Vector3(2.4f,1.6f,2));Solid(rock,new Vector3(0,.4f,0),new Vector3(.85f,.8f,.85f));
            }
            BuildCordon(all);
            SetNight();
            foreach(var renderer in world.GetComponentsInChildren<MeshRenderer>(true))
                if(renderer.GetComponent<TextMesh>()==null)GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,StaticEditorFlags.BatchingStatic);
            world.Bind();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());EditorSceneManager.SaveOpenScenes();
            SceneWorkflow.Inspect(0);Debug.Log("FIRST ROUTE: depot, full 880 m road and forest station saved");
        }
        static void BuildCordon(Transform[] old)
        {
            const float z=880;float x=AlaskaWorld.X(z),y=AlaskaWorld.Y(z);
            string[] names={"Склад / ЛЕСНОЙ КОРДОН","Building snow roof","Service door","Door step","Service building name","Unlit window","Lit window","Склад выдачи","Store snow roof","Store door","прицеп Петровича","Snow on прицеп Петровича","Trailer wheel"};
            foreach(var t in old.Where(t=>t!=null && Mathf.Abs(t.position.z-z)<25 && names.Contains(t.name)).ToArray())Remove(t.gameObject);
            var hub=new GameObject("Forest station hub");hub.transform.SetParent(root,false);
            var house=Model("DepotOffice",hub.transform,new Vector3(x-10,y,z+2.3f),new Vector3(-1,1,1));Solid(house,new Vector3(0,1.75f,0),new Vector3(7,3.5f,9));
            var store=Model("Store",hub.transform,new Vector3(x+8.1f,y,z+2.3f),new Vector3(-1,1,1));Solid(store,new Vector3(0,1.4f,0),new Vector3(4.2f,2.8f,7));
            Fixture(hub.transform,new Vector3(x-6.4f,y+2.8f,z+2.3f),-90,1.6f);Fixture(hub.transform,new Vector3(x+5.94f,y+2.65f,z+2.3f),90,1.2f);
            var trailer=Model("Trailer",hub.transform,Point(z-10,-8),Vector3.one,13);Solid(trailer,new Vector3(0,.7f,0),new Vector3(3.7f,1.4f,2.15f));
            var logs=Model("LogStack",hub.transform,Point(z+10,-5.4f),Vector3.one);Solid(logs,new Vector3(0,.9f,0),new Vector3(2.6f,1.8f,2.15f));
            for(int i=0;i<2;i++){var drum=Model("FuelDrum",hub.transform,Point(z+8.5f,5.4f+i*.76f),Vector3.one);Solid(drum,new Vector3(0,.45f,0),new Vector3(.62f,.9f,.62f));}
            AlaskaWorld.Box("Cordon name board",hub.transform,new Vector3(x-10,y+3.05f,z-2.48f),new Vector3(3.8f,.48f,.10f),world.metal);
            AlaskaWorld.Text("Cordon name",hub.transform,new Vector3(x-10,y+3.05f,z-2.54f),"ЛЕСНОЙ КОРДОН",.10f,Color.white);
            var power=world.powered[1];
            var dark=AlaskaWorld.Mat("Unpowered glass",new Color(.015f,.028f,.03f));AssetDatabase.CreateAsset(dark,"Assets/FirstRouteMeshes/UnpoweredGlass.mat");
            foreach(var pane in house.GetComponentsInChildren<MeshRenderer>().Where(r=>r.name.StartsWith("Window light")))
            {
                var lit=new GameObject("Window after generator",typeof(MeshFilter),typeof(MeshRenderer));lit.transform.SetParent(power.transform,false);lit.transform.position=pane.transform.position+Vector3.back*.006f;lit.transform.rotation=pane.transform.rotation;lit.transform.localScale=pane.transform.lossyScale;
                lit.GetComponent<MeshFilter>().sharedMesh=pane.GetComponent<MeshFilter>().sharedMesh;lit.GetComponent<MeshRenderer>().sharedMaterial=world.lamp;pane.sharedMaterial=dark;
                var glow=new GameObject("Window glow").AddComponent<Light>();glow.transform.SetParent(power.transform,false);glow.transform.position=pane.transform.position+Vector3.back*.3f;glow.color=new Color(1,.59f,.25f);glow.intensity=1.2f;glow.range=7;
            }
            power.SetActive(false);
            PrefabUtility.SaveAsPrefabAssetAndConnect(hub,"Assets/Prefabs/ForestStation.prefab",InteractionMode.AutomatedAction);
        }
        public static void SetNight()
        {
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.012f,.019f,.032f);RenderSettings.reflectionIntensity=.07f;
            RenderSettings.fog=true;RenderSettings.fogColor=new Color(.009f,.016f,.027f);RenderSettings.fogDensity=.008f;
            foreach(var light in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None))if(light.type==LightType.Directional)light.intensity=0;
            RenderSettings.skybox.SetColor("_Top",new Color(.002f,.005f,.012f));RenderSettings.skybox.SetColor("_Horizon",new Color(.012f,.019f,.031f));EditorUtility.SetDirty(RenderSettings.skybox);
            QualitySettings.pixelLightCount=8;
        }
    }
}
