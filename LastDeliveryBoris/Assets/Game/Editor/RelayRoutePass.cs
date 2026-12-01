using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace Boris.Editor
{
    // Authors the second leg in the saved scene. All the generated pieces remain editable.
    public static partial class RelayRoutePass
    {
        const string Folder="Assets/RelayRoute";
        static SavedWorld world;
        static Transform sector,road,bridge,station;
        static Material steel,timber,white,red,concrete,packed,snow;
        static readonly string[] relayPlaceholders={
            "Склад / РЕТРАНСЛЯТОР","Building snow roof","Service door","Door step","Service building name",
            "Unlit window","Lit window","Склад выдачи","Store snow roof","Store door","Relay cross member",
            "Relay mast leg","Tower footing","Relay beacon"};
        static Vector3 P(float z,float offset=0)=>AlaskaWorld.Point(z,offset);
        static Transform Group(string name,Transform parent)
        {
            var t=new GameObject(name).transform;t.SetParent(parent,false);return t;
        }
        static Material Paint(string name,Color color,float gloss=.18f)
        {
            var path=$"{Folder}/{name}.mat";
            var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!mat){mat=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(mat,path);}
            mat.color=color;mat.SetFloat("_Glossiness",gloss);EditorUtility.SetDirty(mat);return mat;
        }
        static Mesh SaveMesh(string name,Mesh mesh)
        {
            string path=$"{Folder}/{name}.asset";
            var existing=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(existing){EditorUtility.CopySerialized(mesh,existing);Object.DestroyImmediate(mesh);EditorUtility.SetDirty(existing);return existing;}
            mesh.name=name;AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        static GameObject Shape(string name,Transform parent,Mesh mesh,Material material)
        {
            var t=Group(name,parent);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial=material;
            return t.gameObject;
        }
        static GameObject Box(string name,Transform parent,Vector3 p,Vector3 size,Material mat)
            =>AlaskaWorld.Box(name,parent,p,size,mat);
        static GameObject Model(string name,Transform parent,Vector3 p,float yaw=0)
        {
            var asset=AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Game/Art/Models/{name}.fbx");
            if(!asset)throw new Exception("Missing model "+name);
            var anchor=Group(name,parent);anchor.position=p;anchor.rotation=Quaternion.Euler(0,yaw,0);
            PrefabUtility.InstantiatePrefab(asset,anchor);return anchor.gameObject;
        }
        static void Solid(GameObject go,Vector3 center,Vector3 size)
        {
            go.layer=9;
            var col=go.AddComponent<BoxCollider>();col.center=center;col.size=size;
            var ob=go.AddComponent<WorldObstacle>();ob.localCenter=center;ob.localSize=size;
        }
        static void Beam(string name,Transform parent,Vector3 a,Vector3 b,float w,float h,Material mat)
        {
            var t=Box(name,parent,(a+b)*.5f,new Vector3(w,h,(b-a).magnitude),mat).transform;
            t.rotation=Quaternion.FromToRotation(Vector3.forward,(b-a).normalized);
        }
        static void Spot(string name,Transform parent,Vector3 origin,Vector3 aim,Color color,float range,float intensity,float angle)
        {
            var lamp=Group(name,parent).gameObject.AddComponent<Light>();lamp.transform.position=origin;
            lamp.transform.rotation=Quaternion.LookRotation(aim-origin);lamp.type=LightType.Spot;
            lamp.color=color;lamp.range=range;lamp.intensity=intensity;lamp.spotAngle=angle;lamp.innerSpotAngle=angle*.55f;
            lamp.shadows=LightShadows.None;lamp.renderMode=LightRenderMode.ForcePixel;
        }
        public static void Apply()
        {
            var scene=EditorSceneManager.OpenScene(SceneWorkflow.ScenePath);
            world=Object.FindFirstObjectByType<SavedWorld>();world.Bind();
            if(world.transform.Find("Second route - relay"))throw new Exception("Sector already authored");
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets","RelayRoute");
            var old=world.GetComponentsInChildren<Transform>(true);
            sector=Group("Second route - relay",world.transform);
            road=Group("Winter access road",sector);bridge=Group("Timber crossing",sector);station=Group("Relay station",sector);
            steel=Paint("Dark galvanized steel",new Color(.26f,.32f,.32f),.36f);
            timber=Paint("Treated planks",new Color(.40f,.33f,.23f));
            white=Paint("Reflector porcelain",new Color(.87f,.90f,.83f),.48f);
            red=Paint("Oxide red",new Color(.59f,.13f,.075f),.31f);
            concrete=Paint("Cold concrete",new Color(.38f,.40f,.39f));snow=world.snow;
            packed=Paint("Compacted twin tracks",world.road.color*.84f,.30f);
            ReshapeApproach(old);
            foreach(var t in old)
            {
                float z=t.position.z;
                if(z>2000 && z<2060 && relayPlaceholders.Contains(t.name))t.gameObject.SetActive(false);
                if(z>1110 && z<1810 && (t.name.Contains("скала у подъёма") || t.name.Contains("скальный выступ") || t.name.Contains("обломок скалы")))t.gameObject.SetActive(false);
                if(t.name=="Buried cross timber" || t.name=="Cliff ice vein")t.gameObject.SetActive(false);
            }
            UpgradeForest(old);Cuttings();Crossing(old);RelayStation();FinishTerrain();
            var battery=Model("RelayBattery",null,Vector3.zero);
            PrefabUtility.SaveAsPrefabAsset(battery,"Assets/Resources/Art/RelayBattery.prefab");Object.DestroyImmediate(battery);
            world.Bind();
            AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new Exception("Could not save relay sector");
            Debug.Log("RELAY ROUTE saved");
        }
        static void ReshapeApproach(Transform[] old)
        {
            var filter=old.Where(t=>t.name=="Winter road").Select(t=>t.GetComponent<MeshFilter>())
                .Single(f=>f.sharedMesh.bounds.min.z<1340 && f.sharedMesh.bounds.max.z>=1430);
            var mesh=Object.Instantiate(filter.sharedMesh);var v=mesh.vertices;
            for(int i=0;i<v.Length;i++)
            {
                float z=v[i].z;
                if(z<=1340 || z>=1424)continue;
                v[i]=P(z,((i%5)-2)*.5f*AlaskaWorld.RoadHalfWidth(z))+Vector3.up*.005f;
            }
            mesh.vertices=v;mesh.RecalculateNormals();mesh.RecalculateBounds();filter.sharedMesh=SaveMesh("Relay approach",mesh);
            foreach(var t in old.Where(t=>t.position.z>1340 && t.position.z<1424 && (t.name=="Winter road stake"||t.name=="White stake band"||t.name.StartsWith("Sign /"))))
            {
                var p=t.position;p.x+=AlaskaWorld.X(p.z);t.position=p;
                if(t.name.StartsWith("Sign /"))t.rotation=Quaternion.Euler(0,AlaskaWorld.Heading(p.z),0);
            }
        }
        static void UpgradeForest(Transform[] old)
        {
            // Bake the original multi-part spruce into one shared mesh with a submesh per material.
            var source=Model("Spruce",null,Vector3.zero);var parts=source.GetComponentsInChildren<MeshFilter>();
            var groups=new Dictionary<Material,List<CombineInstance>>();
            foreach(var f in parts)
            {
                var materials=f.GetComponent<MeshRenderer>().sharedMaterials;
                for(int i=0;i<f.sharedMesh.subMeshCount;i++){
                    var mat=materials[i];if(!groups.TryGetValue(mat,out var list))groups[mat]=list=new List<CombineInstance>();
                    list.Add(new CombineInstance{mesh=f.sharedMesh,subMeshIndex=i,transform=f.transform.localToWorldMatrix});
                }
            }
            var sections=new List<Mesh>();
            foreach(var list in groups.Values){var part=new Mesh();part.CombineMeshes(list.ToArray());sections.Add(part);}
            var mesh=new Mesh();mesh.CombineMeshes(sections.Select(m=>new CombineInstance{mesh=m}).ToArray(),false,false);
            mesh=SaveMesh("Forest spruce",mesh);foreach(var part in sections)Object.DestroyImmediate(part);Object.DestroyImmediate(source);
            var mats=groups.Keys.ToArray();
            foreach(var t in old)
            {
                Vector3 p=t.position;
                if(p.z<990 || p.z>2070)continue;
                if(t.name=="Snow on spruce"||t.name=="Spruce crown"){t.gameObject.SetActive(false);continue;}
                if(t.name!="Spruce trunk" || !t.gameObject.activeInHierarchy)continue;
                t.GetComponent<Renderer>().enabled=false;
                if((p.z>1340 && p.z<1424 && AlaskaWorld.RoadDistance(new Vector2(p.x,p.z))<10) ||
                    (p.z>2053 && p.z<2070 && Mathf.Abs(p.x+9)<6))
                {
                    t.gameObject.SetActive(false);
                    world.trees.RemoveAll(tree=>(tree.position-new Vector2(p.x,p.z)).sqrMagnitude<.04f);continue;
                }
                var tree=Shape("Roadside spruce",road,mesh,mats[0]);tree.GetComponent<MeshRenderer>().sharedMaterials=mats;
                tree.transform.position=new Vector3(p.x,AlaskaWorld.GroundY(p.x,p.z)-.10f,p.z);
                tree.transform.rotation=Quaternion.Euler(0,(p.x*17+p.z*13)%360,0);
                tree.transform.localScale=Vector3.one*(t.lossyScale.y*2/mesh.bounds.size.y);
            }
        }
        static void Outcrop(int style,float z,float offset,Vector3 size,float yaw)
        {
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/FirstRouteMeshes/Rock{(char)('A'+style)}_Normalized.asset");
            var mat=AssetDatabase.LoadAssetAtPath<Material>("Assets/FirstRouteMeshes/Granite.mat");
            var go=Shape("Granite outcrop",road,mesh,mat);
            go.transform.position=P(z,offset)-Vector3.up*(size.y*.21f);
            go.transform.rotation=Quaternion.Euler(0,yaw,0);go.transform.localScale=size;
            Solid(go,new Vector3(0,.42f,0),new Vector3(.68f,.68f,.68f));
        }
        static void Tracks(float start,float end,float left,float right)
        {
            foreach(int side in new[]{-1,1})
            {
                int n=Mathf.CeilToInt(end-start);var vertices=new Vector3[(n+1)*3];var indices=new List<int>();
                for(int i=0;i<=n;i++)
                {
                    float u=(float)i/n,z=Mathf.Lerp(start,end,u);
                    float center=side*.88f+.13f*Mathf.Sin(z*.12f)+Mathf.Lerp(left,right,Mathf.SmoothStep(0,1,u));
                    float width=.32f*Mathf.Clamp01(Mathf.Min(i,n-i)/6f)*(.92f+.08f*Mathf.Sin(z*.29f));
                    for(int j=0;j<3;j++)vertices[3*i+j]=P(z,center+(j-1)*width)+Vector3.up*(j==1?.026f:.019f);
                    if(i<n)for(int j=0;j<2;j++){int a=i*3+j;indices.AddRange(new[]{a,a+3,a+1,a+1,a+3,a+4});}
                }
                var mesh=new Mesh();mesh.vertices=vertices;mesh.SetTriangles(indices,0);mesh.RecalculateNormals();
                string name=$"Track {start:0} {side}";Shape(name,road,SaveMesh(name,mesh),packed);
            }
        }
        static void Cuttings()
        {
            Outcrop(1,1150,4.8f,new Vector3(4.5f,2.7f,5.3f),18);
            Outcrop(2,1147,8,new Vector3(5.8f,3.4f,7),-22);
            Outcrop(0,1154,11,new Vector3(8,4.8f,9),32);
            Outcrop(2,1381,-9,new Vector3(10,3.1f,14),-12);
            Outcrop(0,1371,-11,new Vector3(7,2.2f,8),32);
            Outcrop(1,1389,-13,new Vector3(10,2.8f,9),65);
            Outcrop(0,1519,-11,new Vector3(8,3.4f,10),-14);
            Outcrop(2,1528,-12,new Vector3(9,5.6f,13),-32);
            Outcrop(1,1536,-11.6f,new Vector3(10,6.4f,15),-25);
            Outcrop(2,1545,-14,new Vector3(11,4.3f,9),21);
            Outcrop(0,1542,11,new Vector3(6,3.5f,9),-48);
            Outcrop(1,1554,13,new Vector3(10,5.2f,14),31);
            Outcrop(2,1562,15,new Vector3(9,3.2f,10),-22);
            Outcrop(2,1760,-4.8f,new Vector3(4.8f,2.1f,4),-15);
            Outcrop(0,1763,-10,new Vector3(6.1f,3.4f,7),14);
            foreach(var span in new[]{new Vector2(908,1060),new Vector2(1110,1200),new Vector2(1250,1425),new Vector2(1479,1590),new Vector2(1690,1780),new Vector2(1870,2007)})
                Tracks(span.x,span.y,0,0);
            Tracks(1199,1248,-.08f,.05f);
            // The washboard is partly exposed rock, embedded irregularly in the packed snow.
            for(int i=0;i<11;i++)
            {
                float z=1191+i*3.45f;
                var stone=Shape("Flush bedrock",road,AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/FirstRouteMeshes/Rock{(char)('A'+i%3)}_Normalized.asset"),
                    AssetDatabase.LoadAssetAtPath<Material>("Assets/FirstRouteMeshes/Granite.mat"));
                stone.transform.position=P(z,Mathf.Sin(i*2.1f)*2.3f)-Vector3.up*.20f;
                stone.transform.localScale=new Vector3(2.1f+i%3,.31f,1.1f+i%2);stone.transform.rotation=Quaternion.Euler(0,AlaskaWorld.Heading(z)+i*23,AlaskaWorld.Bank(z));
            }
        }
        static void Crossing(Transform[] old)
        {
            var grade=Quaternion.Euler(-Mathf.Atan((AlaskaWorld.Y(1478)-AlaskaWorld.Y(1426))/52)*Mathf.Rad2Deg,0,0);
            foreach(var t in old)
            {
                if(t.name=="Bridge timber deck")t.GetComponent<Renderer>().sharedMaterial=timber;
                if(t.name=="Bridge rail post" || t.name=="Bridge lower rail" || t.name=="Bridge steel girder")t.GetComponent<Renderer>().sharedMaterial=steel;
                if(t.name=="Bridge handrail")t.GetComponent<Renderer>().sharedMaterial=concrete;
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<9;i++)
                {
                    float z=1426+(i+.5f)*52/9;
                    var runner=Box("Wheel wear plank",bridge,P(z,side*.91f)+Vector3.up*.051f,new Vector3(.68f,.075f,52/9f-.035f),timber);
                    runner.transform.rotation=grade;
                    foreach(float dz in new[]{-2.38f,2.38f})Box("Recessed bolt",bridge,P(z+dz,side*1.13f)+Vector3.up*.091f,new Vector3(.056f,.014f,.057f),steel);
                }
                for(int j=0;j<6;j++){
                    float z=1428+j*8;
                    Beam("Underdeck brace",bridge,P(z,side*2.6f)-Vector3.up*1.9f,P(z+7.8f,side*2.6f)-Vector3.up*.48f,.15f,.16f,steel);
                }
                foreach(float z in new[]{1426f,1478f}){
                    Vector3 p=P(z,side*3.1f);
                    Box("End post",bridge,p+Vector3.up*.78f,new Vector3(.26f,1.57f,.28f),timber);
                    Box("Painted marker",bridge,p+Vector3.up*1.35f,new Vector3(.31f,.71f,.31f),white);
                    Box("Oxide band",bridge,p+Vector3.up*1.32f,new Vector3(.318f,.20f,.318f),red);
                    Box("End cap",bridge,p+Vector3.up*1.71f,new Vector3(.35f,.055f,.35f),steel);
                }
                foreach(float z in new[]{1438f,1454f,1470f})
                    Box("Rail reflector",bridge,P(z,side*3.1f)+Vector3.up*1.02f,new Vector3(.22f,.11f,.16f),white);
            }
        }
        static void RelayStation()
        {
            const float z=2030;
            // Place the two service doors opposite the actual unloading and loading pallets.
            var hut=Model("RelayShelter",station,P(z+2.3f,-8.76f),-90);
            Solid(hut,new Vector3(0,1.6f,0),new Vector3(6.4f,3.2f,4.1f));
            var store=Model("Store",station,P(z+2.3f,8.1f));store.transform.localScale=new Vector3(-1,1,1);
            Solid(store,new Vector3(0,1.4f,0),new Vector3(4.2f,2.8f,7));
            Model("WallLamp",station,P(z+2.3f,-6.37f)+Vector3.up*2.83f,-90);
            Spot("Battery backed porch lamp",station,P(z+2.3f,-6.10f)+Vector3.up*2.71f,P(z+1,-4.2f),new Color(1,.74f,.46f),11,3.2f,103);
            Model("WallLamp",station,P(z+2.3f,5.94f)+Vector3.up*2.65f,90);
            Spot("Store porch lamp",station,P(z+2.3f,5.6f)+Vector3.up*2.5f,P(z+1,4),new Color(1,.71f,.42f),10,2.8f,94);
            var fascia=P(z-.99f,-8.76f)+Vector3.up*2.32f;
            Box("Station enamel sign",station,fascia,new Vector3(2.67f,.48f,.07f),steel);
            AlaskaWorld.Text("Station name",station,fascia+Vector3.back*.043f,"РЕТРАНСЛЯТОР",.092f,Color.white);
            Vector3 basePoint=P(z+33,-9);
            var mast=Model("RelayMast",station,basePoint);
            for(int sx=-1;sx<=1;sx+=2)for(int sz=-1;sz<=1;sz+=2){
                var foot=Group("Mast foundation",mast.transform).gameObject;
                foot.transform.localPosition=new Vector3(sx*1.75f,0,sz*1.75f);
                Solid(foot,new Vector3(0,.25f,0),new Vector3(.78f,.58f,.78f));
            }
            Vector3 head=basePoint+new Vector3(0,18.12f,0);
            Box("Beacon housing",station,head,new Vector3(.58f,.16f,.58f),steel);
            Box("Unpowered lens",station,head+Vector3.up*.20f,new Vector3(.35f,.27f,.35f),red);
            var live=world.powered[2].transform;
            var lens=Paint("Beacon energized",new Color(.91f,.06f,.025f));
            lens.EnableKeyword("_EMISSION");lens.SetColor("_EmissionColor",new Color(3.8f,.05f,.015f));EditorUtility.SetDirty(lens);
            Box("Restored red beacon",live,head+Vector3.up*.20f,new Vector3(.365f,.28f,.365f),lens);
            var light=Group("Beacon spill",live).gameObject.AddComponent<Light>();
            light.transform.position=head+Vector3.up*.38f;light.type=LightType.Point;light.range=4;light.color=new Color(1,.04f,.015f);light.intensity=1.8f;
            Box("Cabinet supply lamp",live,P(z+2.3f,-6.60f)+Vector3.up*2.52f,new Vector3(.16f,.14f,.35f),lens);
            // Independent inspection light illuminates the mast before the equipment is powered.
            Vector3 flood=basePoint+new Vector3(.92f,.68f,-2.65f);
            Box("Floodlight plinth",station,flood-Vector3.up*.34f,new Vector3(.40f,.76f,.40f),concrete);
            var aim=basePoint+Vector3.up*10;
            var lamp=Box("Inspection floodlight",station,flood,new Vector3(.46f,.29f,.29f),steel);
            lamp.transform.rotation=Quaternion.LookRotation(aim-flood);
            var glass=Box("Floodlight glass",station,flood+lamp.transform.forward*.15f,new Vector3(.38f,.20f,.025f),world.lamp);
            glass.transform.rotation=lamp.transform.rotation;
            Spot("Mast inspection light",station,flood+lamp.transform.forward*.18f,aim,new Color(.62f,.77f,1),28,4.2f,48);
            world.powered[2].SetActive(false);
        }
    }
}
