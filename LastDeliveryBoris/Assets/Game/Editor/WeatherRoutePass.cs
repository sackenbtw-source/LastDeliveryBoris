using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Object=UnityEngine.Object;

namespace Boris.Editor
{
    public static class WeatherRoutePass
    {
        const string Folder="Assets/WeatherRoute";
        static SavedWorld world;
        static Transform sector,road,station;
        static Material gravel,timber,iron,oxide,white,ice;
        static Vector3 P(float z,float x=0)=>AlaskaWorld.Point(z,x);
        static Transform Group(string name,Transform parent) {
            var t=new GameObject(name).transform;t.SetParent(parent,false);return t;
        }
        static Material Paint(string name,Color color,string shader="Standard") {
            string path=Folder+"/"+name+".mat";var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(!m){m=new Material(Shader.Find(shader));AssetDatabase.CreateAsset(m,path);}
            m.color=color;EditorUtility.SetDirty(m);return m;
        }
        static Mesh Save(string name,Mesh mesh) {
            string path=Folder+"/"+name+".asset";var found=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(found){EditorUtility.CopySerialized(mesh,found);Object.DestroyImmediate(mesh);return found;}
            mesh.name=name;AssetDatabase.CreateAsset(mesh,path);return mesh;
        }
        static GameObject Shape(string name,Transform parent,Mesh mesh,Material mat) {
            var go=Group(name,parent).gameObject;go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial=mat;return go;
        }
        static GameObject Grid(string name,int rows,int cols,Func<int,int,Vector3> sample,Material mat) {
            var p=new Vector3[rows*cols];var tri=new List<int>();
            for(int i=0;i<rows;i++)for(int j=0;j<cols;j++){
                int k=i*cols+j;p[k]=sample(i,j);
                if(i+1<rows && j+1<cols)tri.AddRange(new[]{k,k+cols,k+1,k+1,k+cols,k+cols+1});
            }
            var mesh=new Mesh();mesh.vertices=p;mesh.SetTriangles(tri,0);mesh.RecalculateNormals();return Shape(name,road,Save(name,mesh),mat);
        }
        static void Beam(string name,Transform parent,Vector3 a,Vector3 b,float w,float h,Material mat) {
            var g=AlaskaWorld.Box(name,parent,(a+b)*.5f,new Vector3(w,h,(b-a).magnitude),mat);
            g.transform.localRotation=Quaternion.FromToRotation(Vector3.forward,(b-a).normalized);
        }
        static GameObject Art(string id,Transform parent,Vector3 pos,bool mirror=false) {
            var go=Group(id,parent);go.position=pos;
            var child=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Game/Art/Models/"+id+".fbx"),go);
            if(mirror)child.transform.localScale=Vector3.Scale(child.transform.localScale,new Vector3(-1,1,1));
            return go.gameObject;
        }
        static void Solid(GameObject obj,Vector3 center,Vector3 size) {
            obj.layer=9;var col=obj.AddComponent<BoxCollider>();col.center=center;col.size=size;
            var ob=obj.AddComponent<WorldObstacle>();ob.localCenter=center;ob.localSize=size;
        }
        static void Boulder(string name,float z,float x,Vector3 size,int variant,float angle) {
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/FirstRouteMeshes/Rock{(char)('A'+variant)}_Normalized.asset");
            var go=Shape(name,road,mesh,AssetDatabase.LoadAssetAtPath<Material>("Assets/FirstRouteMeshes/Granite.mat"));
            go.transform.position=P(z,x)-Vector3.up*(size.y*.14f);
            go.transform.localRotation=Quaternion.Euler(0,angle,0);go.transform.localScale=size;
            Solid(go,new Vector3(0,.39f,0),new Vector3(.73f,.64f,.73f));
        }
        static void FallenSpruce(string name,float z,float startX,float endX,float dz) {
            var a=P(z,startX)+Vector3.up*.39f;var b=P(z+dz,endX)+Vector3.up*.24f;
            var tree=Art("LooseLog",road,(a+b)*.5f-Vector3.up*.28f);
            tree.name=name;tree.transform.rotation=Quaternion.LookRotation(b-a);tree.transform.localScale=new Vector3(1.19f,1.19f,(b-a).magnitude/3.2f);
            // Short sections follow the trunk, including its diagonal approach to the track.
            for(int i=0;i<5;i++){
                var part=Group("ствол на колее",road).gameObject;
                part.transform.position=Vector3.Lerp(a,b,(i+.5f)/5);part.transform.rotation=tree.transform.rotation;
                Solid(part,Vector3.zero,new Vector3(.55f,.52f,(b-a).magnitude/5));
            }
            for(int i=1;i<=5;i++){
                float t=.1f+i*.133f;
                var p=Vector3.Lerp(a,b,t);var q=p+new Vector3(.44f*(endX>startX?1:-1),.26f+.08f*i,(i%2==0?1:-1)*(.87f-.08f*i));
                Beam("Snapped spruce branch",road,p,q,.08f,.095f,world.wood);
            }
            Art("Stump",road,P(z-1.6f,startX)).transform.localScale=Vector3.one*1.16f;
        }
        static void Stake(float z,float offset,float height=1.48f) {
            var p=P(z,offset);AlaskaWorld.Box("Survey wand",road,p+Vector3.up*(height*.5f-.045f),new Vector3(.076f,height+.09f,.076f),timber);
            AlaskaWorld.Box("Painted stake tip",road,p+Vector3.up*(height-.17f),new Vector3(.084f,.35f,.084f),oxide);
            AlaskaWorld.Box("Reflective stake band",road,p+Vector3.up*(height-.27f),new Vector3(.089f,.115f,.089f),white);
        }
        static void TimberRoad() {
            // Short, broken stretches show where a wheel will hit a raised sleeper. Between
            // repairs only the edges of the buried corduroy show through the road surface.
            var verts=new List<Vector3>();var tris=new List<int>();var rng=new System.Random(699);
            for(float z=2522;z<2779;z+=(float)rng.NextDouble()*1.1f+1.6f){
                float rough=FinalRoad.Corduroy(z),side=rng.Next(2)==0?-1:1;
                float from=side<0?-5.25f:Mathf.Lerp(3.66f,-3.3f,rough);
                float to=side>0?5.25f:Mathf.Lerp(-3.66f,3.3f,rough);
                float tilt=((float)rng.NextDouble()-.5f)*1.5f;
                int start=verts.Count;
                for(int s=0;s<8;s++){
                    float t=s/7f,x=Mathf.Lerp(from,to,t),north=z+t*tilt;
                    float h=Mathf.Lerp(.04f,.16f,rough)*(.66f+.34f*Mathf.Sin(t*Mathf.PI));
                    foreach(var offset in new[]{new Vector2(-.18f,-.015f),new Vector2(-.115f,h*.77f),new Vector2(.025f,h),new Vector2(.13f,h*.55f),new Vector2(.18f,-.025f)})
                        verts.Add(P(north+offset.x,x)+Vector3.up*offset.y);
                    if(s==0)continue;
                    for(int j=0;j<4;j++){int k=start+(s-1)*5+j;tris.AddRange(new[]{k,k+1,k+5,k+1,k+6,k+5});}
                }
            }
            var m=new Mesh();m.SetVertices(verts);m.SetTriangles(tris,0);m.RecalculateNormals();Shape("Exposed timber repairs",road,Save("Exposed timber repairs",m),timber);
        }
        static void Surfaces() {
            Grid("Ploughed bypass",221,7,(i,j)=>{
                float z=2490+i*1.5f,offset=FinalRoad.Bypass(z);
                float slope=(FinalRoad.Bypass(z+.5f)-FinalRoad.Bypass(z-.5f));
                return P(z,offset+(j-3)*1.27f*Mathf.Sqrt(1+slope*slope))+Vector3.up*.035f;
            },world.road);
            foreach(int side in new[]{-1,1})
                Grid("Bypass tread "+side,221,3,(i,j)=>{
                    float z=2490+i*1.5f;return P(z,FinalRoad.Bypass(z)+side*.97f+(j-1)*.34f)+Vector3.up*.052f;
                },gravel);
            foreach(var d in FinalRoad.Drifts){
                Grid("Wind slab "+d.z,31,21,(i,j)=>{
                    float t=i/15f-1,z=d.z+t*d.length;
                    float x=AlaskaWorld.X(z)+d.offset+t*d.skew+(j/10f-1)*d.width*Mathf.Sqrt(Mathf.Max(.0001f,1-t*t));
                    return new Vector3(x,AlaskaWorld.GroundY(x,z)+d.Depth(x,z)-.014f,z);
                },world.snow);
            }
            Grid("Black ice on the double bend",153,11,(i,j)=>{
                float z=2876+i,t=FinalRoad.Window(z,2876,3028,13);
                float width=AlaskaWorld.RoadHalfWidth(z)*(.055f+.81f*t)*(.97f+.025f*Mathf.Sin(i*.24f));
                return P(z,(j-5)*.2f*width)+Vector3.up*.036f;
            },ice);
            TimberRoad();
        }
        static void Obstacles() {
            FallenSpruce("Бурелом",2299,-8.4f,.55f,2.4f);
            Boulder("Осыпь у бурелома",2335,2.10f,new Vector3(4.5f,1.74f,4.2f),1,16);
            Boulder("Обломок над осыпью",2339,5.5f,new Vector3(5,2.4f,6.1f),2,-18);
            Boulder("Каменный зуб на объезде",2579,FinalRoad.Bypass(2579)+2.05f,new Vector3(3.22f,1.55f,3.3f),2,-17);
            Boulder("Гравийный остров",2583,FinalRoad.Bypass(2579)+5.2f,new Vector3(5.5f,2.36f,6),0,15);
            FallenSpruce("Залом на объезде",2701,FinalRoad.Bypass(2701)-7.2f,FinalRoad.Bypass(2703)-1.10f,2);
            Boulder("Выход породы у перевала",3053,1.86f,new Vector3(4.4f,2.28f,4.1f),0,13);
            Boulder("Плечо перевала",3055,5.7f,new Vector3(6,3.0f,8.2f),1,-16);
            Boulder("Встречный выход породы",3090,-2.14f,new Vector3(4.55f,1.84f,4.7f),2,-11);
            Boulder("Открытый склон",3093,-6.2f,new Vector3(6.7f,3.2f,9.3f),1,8);
            foreach(float z in new[]{2187f,2218,2289,2325,2488,2542,2572,2630,2692,2752,2805,2868,2892,2918,2944,2970,2995,3020,3042,3079,3120,3172}){
                float side=(z==2289 || z==3079 || z==2218)?1:-1;
                if(z>=2868 && z<=3020)side=z<=2918 || z>=2995?-1:1;
                Stake(z,side*(AlaskaWorld.RoadHalfWidth(z)+.42f));
                if(z>2510 && z<2790)Stake(z,FinalRoad.Bypass(z)+4.25f);
            }
        }
        static void PorchLamp(Vector3 mount,Vector3 aim,float yaw) {
            Art("WallLamp",station,mount).transform.rotation=Quaternion.Euler(0,yaw,0);
            var light=Group("Amber porch light",station).gameObject.AddComponent<Light>();
            light.transform.position=mount+new Vector3(yaw<0?.3f:-.3f,-.09f,0);light.transform.LookAt(aim);
            light.type=LightType.Spot;light.spotAngle=108;light.innerSpotAngle=64;light.range=14;light.intensity=3.6f;
            light.color=new Color(1,.73f,.44f);
        }
        static void WeatherStation() {
            const float z=3240;
            var house=Art("DepotOffice",station,P(z+2.3f,-10),true);
            Solid(house,Vector3.up*1.7f,new Vector3(7,3.4f,9));
            var store=Art("Store",station,P(z+2.3f,8.1f),true);Solid(store,Vector3.up*1.4f,new Vector3(4.2f,2.8f,7));
            PorchLamp(P(z+2.3f,-6.19f)+Vector3.up*2.85f,P(z+1,-4),-90);
            PorchLamp(P(z+2.3f,5.94f)+Vector3.up*2.67f,P(z+1,4),90);
            var sign=P(z-2.29f,-10)+Vector3.up*2.85f;
            AlaskaWorld.Box("Station nameplate",station,sign,new Vector3(3.28f,.47f,.08f),iron);
            AlaskaWorld.Text("Polar weather station",station,sign+Vector3.back*.05f,"МЕТЕОСТАНЦИЯ",.109f,Color.white);
            // On the approach the measuring enclosure is silhouetted against the lit office.
            var screen=P(z-11,-9);var ivory=white;
            foreach(int x in new[]{-1,1})foreach(int n in new[]{-1,1})
                Beam("Screen footing",station,screen+new Vector3(x*.53f,-.13f,n*.42f),screen+new Vector3(x*.43f,1.5f,n*.33f),.095f,.095f,ivory);
            AlaskaWorld.Box("Screen dark inner box",station,screen+Vector3.up*1.76f,new Vector3(.76f,.7f,.59f),iron);
            for(int i=0;i<9;i++){
                float y=1.40f+i*.087f;
                foreach(int side in new[]{-1,1}){
                    AlaskaWorld.Box("Louvred instrument screen",station,screen+new Vector3(0,y,side*.37f),new Vector3(1.03f,.054f,.117f),ivory).transform.rotation=Quaternion.Euler(side*25,0,0);
                    AlaskaWorld.Box("Louvred screen side",station,screen+new Vector3(side*.48f,y,0),new Vector3(.115f,.054f,.71f),ivory).transform.rotation=Quaternion.Euler(0,0,-side*25);
                }
            }
            AlaskaWorld.Box("Double screen roof",station,screen+Vector3.up*2.18f,new Vector3(1.25f,.10f,.98f),ivory);
            var mast=P(z-8,-13.7f);Beam("Galvanized wind mast",station,mast-Vector3.up*.08f,mast+Vector3.up*7.1f,.095f,.095f,iron);
            foreach(var foot in new[]{new Vector3(-2,0,1.5f),new Vector3(2.2f,0,1.3f),new Vector3(0,0,-2.1f)})
                Beam("Mast stay",station,mast+foot,mast+Vector3.up*4.85f,.025f,.025f,iron);
            var rotor=Group("Anemometer rotor",station);rotor.position=mast+Vector3.up*7.1f;
            for(int i=0;i<3;i++){
                var arm=Quaternion.Euler(0,i*120,0);var end=arm*(Vector3.right*.52f);
                Beam("Anemometer arm",rotor,Vector3.zero,end,.046f,.046f,iron);
                // Open hemispheres all face tangentially in the same direction.
                var cup=Shape("Wind cup",rotor,CupMesh(),oxide);cup.transform.localPosition=end;cup.transform.localRotation=arm;
            }
        }
        static Mesh CupMesh() {
            const string name="Anemometer cup";var existing=AssetDatabase.LoadAssetAtPath<Mesh>(Folder+"/"+name+".asset");if(existing)return existing;
            var v=new List<Vector3>();var t=new List<int>();
            for(int face=0;face<2;face++)for(int i=0;i<=7;i++)for(int j=0;j<=16;j++){
                float r=face==0?.17f:.159f,a=i*Mathf.PI/14,b=j*Mathf.PI/8;
                v.Add(new Vector3(r*Mathf.Sin(a)*Mathf.Cos(b),r*Mathf.Sin(a)*Mathf.Sin(b),r*Mathf.Cos(a)));
                if(i>0 && j>0){int k=v.Count-1;if(face==0)t.AddRange(new[]{k-18,k-1,k,k-18,k,k-17});else t.AddRange(new[]{k-18,k,k-1,k-18,k-17,k});}
            }
            var m=new Mesh();m.SetVertices(v);m.SetTriangles(t,0);m.RecalculateNormals();return Save(name,m);
        }
        static void Forest(Transform[] old) {
            var template=old.First(t=>t.name=="Roadside spruce").GetComponent<MeshRenderer>();
            var mesh=template.GetComponent<MeshFilter>().sharedMesh;var mats=template.sharedMaterials;
            foreach(var t in old){
                var p=t.position;if(p.z<=2070)continue;
                if(t.name=="Spruce crown" || t.name=="Snow on spruce"){t.gameObject.SetActive(false);continue;}
                if(t.name!="Spruce trunk" || !t.gameObject.activeInHierarchy)continue;
                t.GetComponent<Renderer>().enabled=false;
                var tree=Shape("Tundra spruce",road,mesh,mats[0]);tree.GetComponent<MeshRenderer>().sharedMaterials=mats;
                tree.transform.position=new Vector3(p.x,AlaskaWorld.GroundY(p.x,p.z)-.10f,p.z);
                tree.transform.rotation=Quaternion.Euler(0,(p.x*17+p.z*13)%360,0);
                tree.transform.localScale=Vector3.one*(t.lossyScale.y*2/mesh.bounds.size.y);
            }
        }
        public static void Apply() {
            var scene=EditorSceneManager.OpenScene(SceneWorkflow.ScenePath);world=Object.FindFirstObjectByType<SavedWorld>();world.Bind();
            if(world.transform.Find("Third route - polar station"))throw new InvalidOperationException("Third sector already exists");
            if(!AssetDatabase.IsValidFolder(Folder))AssetDatabase.CreateFolder("Assets","WeatherRoute");
            var previous=world.GetComponentsInChildren<Transform>(true);
            sector=Group("Third route - polar station",world.transform);road=Group("Exposed winter road",sector);station=Group("Meteorological station",sector);
            gravel=Paint("Blue compacted ruts",world.road.color*.79f);timber=Paint("Frozen spruce bark",new Color(.31f,.24f,.16f));
            iron=Paint("Weathered enamel",new Color(.23f,.31f,.33f));oxide=Paint("Survey red",new Color(.72f,.24f,.12f));white=Paint("Instrument ivory",new Color(.86f,.86f,.78f));
            ice=Paint("Frozen overflow",new Color(.34f,.45f,.50f),"Boris/RoadIce");
            if(!AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Art/WindSnow.mat"))
                AssetDatabase.CreateAsset(new Material(Shader.Find("Boris/WindSnow")),"Assets/Resources/Art/WindSnow.mat");
            string[] hull={"Склад / МЕТЕОСТАНЦИЯ","Building snow roof","Service door","Door step","Service building name","Unlit window",
                "Lit window","Склад выдачи","Store snow roof","Store door","Weather instrument pole","Weather vane","Instrument shelter legs","Weather instrument shelter"};
            foreach(var t in previous){
                if(t.name=="Packed bypass"||t.name=="Rough timber causeway"||t.name=="Frozen washboard"||t.name=="Frozen ruts")t.gameObject.SetActive(false);
                var p=t.position;
                if(p.z>2450 && p.z<2820 && (t.name=="Winter road stake"||t.name=="White stake band"))t.gameObject.SetActive(false);
                if(p.z>2260 && p.z<2340 && t.name.Contains("снежный нанос") || p.z>2620 && p.z<2680 && t.name.Contains("спиленное дерево"))t.gameObject.SetActive(false);
                if(p.z>3210 && p.z<3270 && hull.Contains(t.name))t.gameObject.SetActive(false);
            }
            Forest(previous);Surfaces();Obstacles();WeatherStation();FinishWeather();FinishPassages();
            world.Bind();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new Exception("Could not save final sector");
            Debug.Log("WEATHER ROUTE saved");
        }
        static void SkyMaterials() {
            string path=Folder+"/Cloud density.asset";var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if(!tex){
                const int size=256;tex=new Texture2D(size,size,TextureFormat.RGBA32,true,true){name="Wind-formed cloud density",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
                var pixels=new Color32[size*size];
                for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                    float u=x/(float)size,v=y/(float)size,sum=0;
                    for(int i=0;i<5;i++){
                        float scale=4<<i,ox=7.41f+i*2.7f,oy=21.23f+i*.71f;
                        float a=Mathf.Lerp(Mathf.PerlinNoise(ox+u*scale,oy+v*scale),Mathf.PerlinNoise(ox+(u-1)*scale,oy+v*scale),Mathf.SmoothStep(0,1,u));
                        float b=Mathf.Lerp(Mathf.PerlinNoise(ox+u*scale,oy+(v-1)*scale),Mathf.PerlinNoise(ox+(u-1)*scale,oy+(v-1)*scale),Mathf.SmoothStep(0,1,u));
                        sum+=Mathf.Lerp(a,b,Mathf.SmoothStep(0,1,v))/(1<<i);
                    }
                    byte value=(byte)Mathf.Clamp((sum/1.9375f-.5f)*450+128,0,255);pixels[y*size+x]=new Color32(value,value,value,255);
                }
                tex.SetPixels32(pixels);tex.Apply(true);AssetDatabase.CreateAsset(tex,path);
            }
            const string skyPath="Assets/Resources/Art/PolarSky.mat";
            var sky=AssetDatabase.LoadAssetAtPath<Material>(skyPath);
            if(!sky){sky=new Material(Shader.Find("Boris/StormSky"));AssetDatabase.CreateAsset(sky,skyPath);}
            var snow=AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Art/WindSnow.mat");
            sky.SetTexture("_Noise",tex);snow.SetTexture("_Noise",tex);EditorUtility.SetDirty(sky);EditorUtility.SetDirty(snow);
        }
        static void Boughs(float z,float startX,float endX,float dz) {
            var needles=Paint("Fallen spruce needles",new Color(.12f,.235f,.185f));
            var verts=new List<Vector3>();var indices=new List<int>();var caps=new List<int>();var rng=new System.Random((int)z);
            void Sprig(Vector3 a,Vector3 b,float width){
                Vector3 side=Vector3.Cross(b-a,Vector3.up).normalized;
                int first=verts.Count;
                for(int i=0;i<=7;i++){
                    float t=i/7f,w=width*(1-.89f*t)*(i%2==0?.58f:1);
                    var c=Vector3.Lerp(a,b,t)+Vector3.up*(Mathf.Sin(t*Mathf.PI)*.085f);
                    verts.Add(c-side*w);verts.Add(c+Vector3.up*w*.36f);verts.Add(c+side*w);verts.Add(c-Vector3.up*w*.21f);
                    if(i==0)continue;
                    for(int j=0;j<4;j++){
                        int k=first+(i-1)*4+j,n=first+(i-1)*4+(j+1)%4;
                        var mat=j<2 && i>=2 && i<=5 ?caps:indices;
                        mat.AddRange(new[]{n,k+4,k,n+4,k+4,n});
                    }
                }
            }
            var heel=P(z,startX)+Vector3.up*.39f;var tip=P(z+dz,endX)+Vector3.up*.24f;
            for(int i=0;i<16;i++){
                float t=.19f+.79f*i/15f,side=i%2==0?1:-1;float length=(2.0f-.98f*t)*(.80f+.35f*(float)rng.NextDouble());
                var a=Vector3.Lerp(heel,tip,t);var b=a+new Vector3(.48f, .40f+(i%3)*.29f,side*length);
                Beam("Windfall branch",road,a,b,.065f,.06f,world.wood);
                for(int j=0;j<4;j++){
                    Vector3 joint=Vector3.Lerp(a,b,.30f+j*.175f);
                    Sprig(joint,joint+new Vector3(.32f+.07f*j,.02f+.08f*(j%2),side*(.70f-.07f*j)),.33f-.028f*j);
                    Sprig(joint,joint+new Vector3(-.31f,.09f,side*.47f),.21f);
                }
            }
            var m=new Mesh();m.SetVertices(verts);m.subMeshCount=2;m.SetTriangles(indices,0);m.SetTriangles(caps,1);m.RecalculateNormals();
            var g=Shape("Broken snow-laden crown "+z,road,Save("Fallen boughs "+z,m),needles);
            g.GetComponent<MeshRenderer>().sharedMaterials=new[]{needles,world.snow};
        }
        static void FinishWeather() {
            SkyMaterials();
            if(road.Find("Wind-scoured fell 1"))return;
            foreach(var t in world.GetComponentsInChildren<Transform>().Where(t=>t.name=="Distant ridge" && t.position.z>2185))t.gameObject.SetActive(false);
            foreach(int side in new[]{-1,1}){
                Grid("Wind-scoured fell "+side,163,10,(i,j)=>{
                    float z=2020+i*9,k=(side<0?9-j:j)/9f;
                    float crest=.5f+.5f*Mathf.Sin(z*.015f+side*2);
                    float dist=95+Mathf.PerlinNoise(z*.010f,side+11)*33+k*107;
                    float height=Mathf.Sin(Mathf.PI*k)*(9+crest*13+Mathf.PerlinNoise(z*.025f,k*2+10)*11);
                    return P(z,side*dist)+Vector3.up*(height-1.6f);
                },world.snow);
            }
        }
        static void SnappedStem(float z,float startX,float endX,float dz,string oldName) {
            var old=road.Find(oldName);
            foreach(var r in old.GetComponentsInChildren<Renderer>())r.enabled=false;
            Vector3 a=P(z,startX)+Vector3.up*.39f,b=P(z+dz,endX)+Vector3.up*.17f;
            var axis=(b-a).normalized;var lateral=Vector3.Cross(axis,Vector3.up).normalized;
            var up=Vector3.Cross(lateral,axis);
            var vertices=new List<Vector3>();var bark=new List<int>();var snow=new List<int>();var wood=new List<int>();
            const int rings=17,sides=15;
            for(int i=0;i<rings;i++)for(int j=0;j<sides;j++){
                float t=i/(rings-1f),angle=j*2*Mathf.PI/sides;
                float radius=Mathf.Lerp(.48f,.135f,t)*(.97f+.06f*Mathf.Sin(3.1f*j+i*.57f));
                var rad=up*Mathf.Cos(angle)+lateral*Mathf.Sin(angle);
                var p=Vector3.Lerp(a,b,t)+lateral*.12f*Mathf.Sin(t*5)+rad*radius;
                if(i==0)p-=axis*(j%3==0?.24f:.04f+.05f*Mathf.Sin(j*3));
                if(i==rings-1)p+=axis*(j%2==0?.13f:.015f);
                vertices.Add(p);
                if(i==0)continue;
                int k=(i-1)*sides+j,n=(i-1)*sides+(j+1)%sides;
                var finish=(Mathf.Cos(angle+.15f)>.64f+.12f*Mathf.Sin(i*.87f) && i>0)?snow:bark;
                finish.AddRange(new[]{k,n,k+sides,n,n+sides,k+sides});
            }
            for(int j=1;j<sides-1;j++){
                wood.AddRange(new[]{0,j+1,j});
                int k=(rings-1)*sides;wood.AddRange(new[]{k,k+j,k+j+1});
            }
            var mesh=new Mesh();mesh.SetVertices(vertices);mesh.subMeshCount=3;mesh.SetTriangles(bark,0);mesh.SetTriangles(snow,1);mesh.SetTriangles(wood,2);mesh.RecalculateNormals();
            var fallen=Shape("Snapped spruce stem "+z,road,Save("Snapped stem "+z,mesh),world.wood);
            fallen.GetComponent<MeshRenderer>().sharedMaterials=new[]{world.wood,world.snow,timber};
            Boughs(z,startX,endX,dz);
        }
        static void FinishPassages(){
            if(road.Find("Fork direction post"))return;
            timber=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Frozen spruce bark.mat");
            var windSlab=Paint("Sastrugi",world.snow.color,"Boris/WindSlab");
            foreach(var r in road.GetComponentsInChildren<MeshRenderer>()){
                if(r.name.StartsWith("Wind slab "))r.sharedMaterial=windSlab;
                if(r.name.StartsWith("Broken snow-laden crown "))Object.DestroyImmediate(r.gameObject);
            }
            SnappedStem(2299,-8.4f,.55f,2.4f,"Бурелом");
            SnappedStem(2701,FinalRoad.Bypass(2701)-7.2f,FinalRoad.Bypass(2703)-1.1f,2,"Залом на объезде");
            // A single sign in the actual fork remains in the beams when the cab turns.
            var stand=Group("Fork direction post",road);stand.position=P(2522,7.1f);
            var post=AlaskaWorld.Box("Стойка указателя",stand,new Vector3(0,.84f,.07f),new Vector3(.12f,1.81f,.13f),timber);
            Solid(post,Vector3.zero,Vector3.one);
            var sign=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Weathered enamel.mat");
            for(int i=0;i<2;i++){
                float y=1.69f-i*.40f;
                AlaskaWorld.Box("Enamel direction blade",stand,new Vector3(0,y,-.021f),new Vector3(2.07f,.36f,.084f),sign);
                AlaskaWorld.Text("Winter route direction",stand,new Vector3(0,y,-.067f),i==0?"ГАТЬ   ↑   10":"ОБЪЕЗД   →",.115f,Color.white);
            }
        }
        public static void Refine() {
            var scene=EditorSceneManager.OpenScene(SceneWorkflow.ScenePath);world=Object.FindFirstObjectByType<SavedWorld>();world.Bind();
            sector=world.transform.Find("Third route - polar station");road=sector.Find("Exposed winter road");station=sector.Find("Meteorological station");
            FinishWeather();FinishPassages();AssetDatabase.SaveAssets();EditorSceneManager.MarkSceneDirty(scene);
            if(!EditorSceneManager.SaveScene(scene))throw new Exception("Could not save final weather");
        }
    }
}
