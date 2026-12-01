using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace Boris
{
    public static partial class AlaskaWorld
    {
        public const float Length = 3300;
        public const float RavineStart = 1430, RavineEnd = 1474, BridgeHalfWidth = 3.2f;
        public static readonly Vector2[] Ravines={new(RavineStart,RavineEnd)};
        // (northing, easting). Level straight yards and bridge approaches are deliberate.
        static readonly Vector2[] route = {
            new(-60,0),new(90,0),new(155,24),new(225,-20),new(300,-20),new(375,20),
            new(450,36),new(520,-12),new(595,-12),new(665,23),new(745,-16),new(820,16),new(945,16),
            new(1020,-22),new(1100,36),new(1180,36),new(1260,-24),new(1340,0),
            new(1381,9),new(1424,0),new(1510,0),
            new(1580,40),new(1660,-28),new(1740,-28),new(1810,24),new(1890,-16),new(1970,0),new(2100,0),
            new(2180,36),new(2260,-22),new(2340,-22),new(2420,16),new(2500,16),new(2820,16),
            new(2900,-25),new(2980,30),new(3060,-16),new(3150,24),new(Length+100,24)
        };
        public static readonly float[] StationZ={0,880,2030,3240};
        [System.Serializable] public struct TreeSite { public Vector2 position; public float radius; }
        public static readonly List<TreeSite> Trees = new List<TreeSite>();
        public static readonly List<Rect> Clearings = new List<Rect>();
        public static Material snow, road, pine, wood, metal, orange, glass, ink, lamp;
        static Mesh cone;
        static Material textMaterial;
        static Font worldFont;
        static Transform scenery;
        public struct Solid { public Rect area; public string name; }
        public static readonly List<Solid> Solids = new List<Solid>();
        static readonly Dictionary<int,List<Solid>> collisionRows=new();
        static int indexedCount=-1;
        public static bool Blocked(Vector2 p,float radius,out string obstacle)
        {
            if(p.y < -45 || p.y > Length+65 || Mathf.Abs(p.x-X(p.y))>160) {obstacle="граница маршрута";return true;}
            if(indexedCount==Solids.Count)
            {
                int first=Mathf.FloorToInt((p.y-radius)/32),last=Mathf.FloorToInt((p.y+radius)/32);
                for(int row=first;row<=last;row++)if(collisionRows.TryGetValue(row,out var solids))
                    foreach(var solid in solids)if(OverlapsCircle(solid.area,p,radius)){obstacle=solid.name;return true;}
                obstacle=null;return false;
            }
            foreach(var solid in Solids)
            {
                Vector2 closest=new Vector2(Mathf.Clamp(p.x,solid.area.xMin,solid.area.xMax),Mathf.Clamp(p.y,solid.area.yMin,solid.area.yMax));
                if((p-closest).sqrMagnitude<radius*radius) {obstacle=solid.name;return true;}
            }
            obstacle=null;return false;
        }
        static void Register(string name,Vector3 position,Vector3 size,Transform anchor=null)
        {
            indexedCount=-1;
            if(anchor!=null)
            {
                var marker=anchor.gameObject.AddComponent<WorldObstacle>();marker.localCenter=anchor.InverseTransformPoint(position);
                marker.localSize=new Vector3(size.x/anchor.lossyScale.x,size.y/anchor.lossyScale.y,size.z/anchor.lossyScale.z);
            }
            Solids.Add(new Solid{name=name,area=new Rect(position.x-size.x*.5f,position.z-size.z*.5f,size.x,size.z)});
        }
        public static float X(float z)
        {
            for(int i=1;i<route.Length;i++)
                if(z<=route[i].x)
                {
                    float t=Mathf.InverseLerp(route[i-1].x,route[i].x,z);
                    return Mathf.Lerp(route[i-1].y,route[i].y,t*t*(3-2*t));
                }
            return route[route.Length-1].y;
        }
        static float Hill(float z,float start,float end,float height)=>z<start||z>end?0:Mathf.Pow(Mathf.Sin((z-start)/(end-start)*Mathf.PI),2)*height;
        static float NaturalY(float z) => 1+Mathf.Sin(z*.009f)*2+Mathf.Sin(z*.0035f)*5+Hill(z,990,1320,18)+Hill(z,1510,1880,24)+Hill(z,2220,2470,8);
        public static float Y(float z)
        {
            // A straight graded deck, not a flexible bridge that follows terrain bumps.
            foreach(var gap in Ravines)
                if(z>=gap.x-4 && z<=gap.y+4)return Mathf.Lerp(NaturalY(gap.x-4),NaturalY(gap.y+4),(z-gap.x+4)/(gap.y-gap.x+8));
            foreach(float stop in StationZ)
            {
                float distance=Mathf.Abs(z-stop);
                if(distance<45)
                {
                    float t=Mathf.Clamp01((distance-27)/18);
                    return Mathf.Lerp(NaturalY(stop),NaturalY(z),t*t*(3-2*t));
                }
            }
            return NaturalY(z);
        }
        static float Slope(float z) => (X(z+.25f)-X(z-.25f))/.5f;
        public static float RoadHalfWidth(float z) => 5.8f*Mathf.Sqrt(1+Slope(z)*Slope(z));
        public static float LateralDistance(Vector2 p) => (p.x-X(p.y))/Mathf.Sqrt(1+Slope(p.y)*Slope(p.y));
        public static bool HasGround(Vector2 p,float margin=0)
        {
            foreach(var gap in Ravines)
                if(p.y+margin>gap.x && p.y-margin<gap.y && Mathf.Abs(p.x-X((gap.x+gap.y)*.5f))>BridgeHalfWidth-margin)return false;
            return true;
        }
        public static float Bank(float z)=>Hill(z,1120,1290,4)-Hill(z,2880,3070,4);
        public static float GroundY(float x,float z)=>Y(z)+Mathf.Clamp(x-X(z),-35,35)*Mathf.Tan(Bank(z)*Mathf.Deg2Rad);
        public static float Roughness(float z)=>Roughness(new Vector2(X(z),z));
        public static float Roughness(Vector2 p)
        {
            float z=p.y;
            float rough=Hill(z,550,590,.65f)+Hill(z,1190,1230,.6f);
            if(z>RavineStart && z<RavineEnd && Mathf.Abs(p.x-X(z))<BridgeHalfWidth){
                // The bearing joints lie at divisions 2, 5 and 8 of the nine timber spans.
                float span=(RavineEnd-RavineStart+8)/9f;
                int joint=2+3*Mathf.RoundToInt(((z-RavineStart+4)/span-2)/3);
                float distance=Mathf.Abs(z-(RavineStart-4+joint*span));
                rough+=.28f*(1-Mathf.SmoothStep(0,1,Mathf.Clamp01(distance/.82f)));
            }
            if(z>2520 && z<2780 && Mathf.Abs(p.x-X(z))<5.7f)rough+=FinalRoad.Corduroy(z);
            if(z>2160)rough+=.85f*FinalRoad.SnowDepth(p);
            return rough;
        }
        public static float Detour(float z)=>FinalRoad.Bypass(z);
        public static float RoadDistance(Vector2 p)
        {
            float main=Mathf.Abs(LateralDistance(p));
            if(p.y<2490 || p.y>2820)return main;
            float derivative=(X(p.y+.5f)+Detour(p.y+.5f)-X(p.y-.5f)-Detour(p.y-.5f));
            return Mathf.Min(main,Mathf.Abs(p.x-X(p.y)-Detour(p.y))/Mathf.Sqrt(1+derivative*derivative));
        }
        public static Vector3 Point(float z, float offset = 0) => new Vector3(X(z)+offset,GroundY(X(z)+offset,z),z);
        public static float Heading(float z) => Mathf.Atan2(X(z + .5f) - X(z - .5f), 1) * Mathf.Rad2Deg;
        public static Material Mat(string name, Color color, float shine = 0)
        {
            var m = new Material(Shader.Find("Standard")) { name = name, color = color };
            m.SetFloat("_Glossiness", shine); return m;
        }
        public static GameObject Box(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube); obj.name = name;
            obj.transform.SetParent(parent != null ? parent : scenery, false); obj.transform.localPosition = pos; obj.transform.localScale = size;
            obj.GetComponent<Renderer>().sharedMaterial = mat;
            if(Application.isPlaying)Object.Destroy(obj.GetComponent<Collider>());else Object.DestroyImmediate(obj.GetComponent<Collider>());
            return obj;
        }
        public static TextMesh Text(string name, Transform parent, Vector3 pos, string text, float size, Color color)
        {
            var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos;
            var tm = go.AddComponent<TextMesh>();tm.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BindTextMaterial(tm);tm.text=text;tm.fontSize=64;tm.characterSize=size*.32f;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = color;
            return tm;
        }
        public static void Build()
        {
            Random.InitState(1584);
            Solids.Clear();Trees.Clear();Clearings.Clear();GroundContacts.Clear();buildings.Clear();PoweredSites.Clear();
            scenery=new GameObject("Zapolyarye / winter road").transform;
            snow=Mat("Snow greybox",new Color(.69f,.77f,.8f));
            road=Mat("Compacted winter road",new Color(.43f,.51f,.55f));
            pine=Mat("Northern spruce",new Color(.07f,.16f,.17f));
            wood=Mat("Weathered timber",new Color(.28f,.23f,.18f));
            metal=Mat("Blue work enamel",new Color(.09f,.19f,.22f),.18f);
            orange=Mat("Work orange",new Color(.75f,.28f,.08f),.1f);
            ink=Mat("Rubber",new Color(.025f,.05f,.06f));
            lamp=Mat("Warm lamp",new Color(1,.68f,.3f));lamp.EnableKeyword("_EMISSION");lamp.SetColor("_EmissionColor",new Color(1,.5f,.12f)*2);
            RenderSettings.fog=true;RenderSettings.fogColor=new Color(.49f,.58f,.64f);RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.0043f;
            RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.56f,.63f,.7f);
            var sun=new GameObject("Low winter sun").AddComponent<Light>();sun.type=LightType.Directional;
            sun.color=new Color(1,.84f,.67f);sun.intensity=1;sun.shadows=LightShadows.Soft;sun.transform.rotation=Quaternion.Euler(24,-35,0);
            var sky=new Material(Shader.Find("Skybox/Procedural"));sky.SetColor("_SkyTint",new Color(.44f,.52f,.6f));sky.SetColor("_GroundColor",new Color(.48f,.56f,.6f));sky.SetFloat("_AtmosphereThickness",1);RenderSettings.skybox=sky;
            float start=-60;
            foreach(var gap in Ravines)
            {
                MeshStrip("Snow terrain",180,2,snow,-.06f,start,gap.x);MeshStrip("Winter road",5.8f,1,road,.005f,start,gap.x,true);
                Bridge(gap.x,gap.y);start=gap.y;
            }
            MeshStrip("Snow terrain",180,2,snow,-.06f,start,Length+100);MeshStrip("Winter road",5.8f,1,road,.005f,start,Length+100,true);
            for(int i=0;i<62;i++)
            {
                float z=i*55,side=i%2==0?1:-1;
                var ridge=MeshObject("Distant ridge",Cone(7),snow);
                ridge.transform.position=new Vector3(X(z)+side*Random.Range(185,270),Y(z)-35,z);
                ridge.transform.localScale=new Vector3(Random.Range(100,175),Random.Range(55,100),Random.Range(100,175));
            }
            BuildStation(0,"ДЕПО",0);BuildStation(880,"ЛЕСНОЙ КОРДОН",1);
            BuildStation(2030,"РЕТРАНСЛЯТОР",2);BuildStation(3240,"МЕТЕОСТАНЦИЯ",3);
            BuildRoadEvents();PlantForest();
            Reindex();
            if(Application.isPlaying)StaticBatchingUtility.Combine(scenery.gameObject);
        }
        static void MeshStrip(string name,float halfWidth,float step,Material mat,float raise,float start,float end,bool isRoad=false)
        {
            float[] columns=isRoad?new[]{-1f,-.5f,0,.5f,1}:new[]{-1f,-35f/180,-12f/180,0,12f/180,35f/180,1};
            int n=Mathf.CeilToInt((end-start)/step),w=columns.Length;var v=new Vector3[(n+1)*w];var t=new int[n*(w-1)*6];int index=0;
            for(int i=0;i<=n;i++)
            {
                float z=Mathf.Lerp(start,end,(float)i/n),width=isRoad?RoadHalfWidth(z):halfWidth;
                for(int j=0;j<w;j++)
                {
                    v[i*w+j]=Point(z,columns[j]*width)+Vector3.up*raise;
                    if(i<n && j<w-1){int a=i*w+j;t[index++]=a;t[index++]=a+w;t[index++]=a+1;t[index++]=a+1;t[index++]=a+w;t[index++]=a+w+1;}
                }
            }
            var mesh=new Mesh { name=name };mesh.vertices=v;mesh.triangles=t;mesh.RecalculateNormals(); MeshObject(name,mesh,mat);
        }
        static void Bridge(float start,float end)
        {
            float mid=(start+end)*.5f,center=X(mid),span=end-start+8;
            var rock=Mat("Ravine rock",new Color(.16f,.25f,.28f));
            var ice=Mat("Frozen river",new Color(.19f,.4f,.46f),.35f);
            float bottom=Y(mid)-22;
            Box("Ravine floor",null,new Vector3(center,bottom-1,mid),new Vector3(370,2,end-start),rock);
            Box("River below bridge",null,new Vector3(center,bottom+.05f,mid),new Vector3(370,.1f,19),ice);
            foreach(float edge in new[]{start,end})
            {
                float height=Y(edge)-bottom;
                Box("Exposed cliff face",null,new Vector3(center,bottom+height*.5f,edge+(edge<mid?-.5f:.5f)),new Vector3(360,height,1),rock);
                for(float x=-170;x<=170;x+=13)
                    Box("Cliff ice vein",null,new Vector3(center+x,bottom+height*.48f,edge+(edge<mid?.02f:-.02f)),new Vector3(1.3f,height*.85f,.08f),snow);
            }
            float grade=(Y(end+4)-Y(start-4))/span;
            Quaternion pitch=Quaternion.Euler(-Mathf.Atan(grade)*Mathf.Rad2Deg,0,0);
            for(float z=start-3.5f;z<end+4;z+=1)
                Box("Bridge timber deck",null,Point(z)-Vector3.up*.08f,new Vector3(BridgeHalfWidth*2,.18f,1.02f),wood).transform.rotation=pitch;
            for(int side=-1;side<=1;side+=2)
            {
                Box("Bridge steel girder",null,Point(mid,side*2.75f)-Vector3.up*.6f,new Vector3(.35f,.8f,span*Mathf.Sqrt(1+grade*grade)),metal).transform.rotation=pitch;
                var rail=Box("Bridge handrail",null,Point(mid,side*3.1f)+Vector3.up*1.05f,new Vector3(.18f,.16f,span*Mathf.Sqrt(1+grade*grade)),wood).transform;rail.rotation=pitch;
                Box("Bridge lower rail",null,Point(mid,side*3.1f)+Vector3.up*.46f,new Vector3(.12f,.12f,span*Mathf.Sqrt(1+grade*grade)),metal).transform.rotation=pitch;
                Register("перила моста",Point(mid,side*3.1f),new Vector3(.22f,1.2f,span),rail);
                for(float z=start-4;z<=end+4;z+=4)
                    Box("Bridge rail post",null,Point(z,side*3.1f)+Vector3.up*.55f,new Vector3(.14f,1.15f,.14f),metal);
                foreach(float z in new[]{start+10,end-10})
                {
                    float height=Y(z)-bottom;
                    Box("Bridge pier",null,new Vector3(center+side*2.6f,bottom+height*.5f,z),new Vector3(.7f,height,.7f),metal);
                }
            }
        }
        static bool OverlapsCircle(Rect rect,Vector2 p,float radius)
        {
            Vector2 nearest=new Vector2(Mathf.Clamp(p.x,rect.xMin,rect.xMax),Mathf.Clamp(p.y,rect.yMin,rect.yMax));
            return (p-nearest).sqrMagnitude<radius*radius;
        }
        static void PlantForest()
        {
            // Buildings, yards and authored obstacles already exist when planting begins.
            for(int attempt=0;attempt<7000 && Trees.Count<1450;attempt++)
            {
                float z=Random.Range(-35,Length+90),height=Random.Range(4f,11f),radius=height*.31f;
                if(z>2830 && Random.value<.55f)continue;
                Vector2 p=new Vector2(X(z)+(Random.value>.5f?1:-1)*Random.Range(10,140),z);
                bool nearGap=false;foreach(var gap in Ravines)if(z>gap.x-12-radius && z<gap.y+12+radius)nearGap=true;if(nearGap)continue;
                bool clear=true;
                foreach(var area in Clearings)if(OverlapsCircle(area,p,radius+1)) {clear=false;break;}
                if(!clear)continue;
                foreach(var solid in Solids)if(OverlapsCircle(solid.area,p,radius+1)) {clear=false;break;}
                if(!clear)continue;
                // Nearest centreline samples also protect the inside of tight bends.
                for(float sample=z-24;sample<=z+24;sample+=2)
                    if(Vector2.Distance(p,new Vector2(X(sample),sample))<9+radius) {clear=false;break;}
                if(!clear)continue;
                Trees.Add(new TreeSite{position=p,radius=radius});
                Tree(new Vector3(p.x,GroundY(p.x,z)-.22f,z),height);
            }
        }
        static GameObject MeshObject(string name,Mesh mesh,Material mat)
        {
            var go=new GameObject(name);go.transform.SetParent(scenery,false); go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;return go;
        }
        static Mesh Cone(int sides=8)
        {
            var v=new Vector3[sides*3]; var t=new int[v.Length];
            for(int i=0;i<sides;i++) { float a=i*Mathf.PI*2/sides,b=(i+1)*Mathf.PI*2/sides;
                v[i*3]=new Vector3(Mathf.Cos(a)*.5f,0,Mathf.Sin(a)*.5f);v[i*3+1]=Vector3.up;v[i*3+2]=new Vector3(Mathf.Cos(b)*.5f,0,Mathf.Sin(b)*.5f);
                t[i*3]=i*3;t[i*3+1]=i*3+1;t[i*3+2]=i*3+2; }
            var m=new Mesh();m.vertices=v;m.triangles=t;m.RecalculateNormals();return m;
        }
        static void Tree(Vector3 position,float height)
        {
            cone ??= Cone();
            var trunk=Box("Spruce trunk",null,position+Vector3.up*height*.25f,new Vector3(.3f,height*.5f,.3f),wood);
            Register("дерево",position,new Vector3(.55f,1,.55f),trunk.transform);
            GroundContacts.Add(new GroundContact{name="tree trunk",area=new Rect(position.x-.15f,position.z-.15f,.3f,.3f),bottom=position.y});
            for(int j=0;j<3;j++)
            {
                var branch=MeshObject("Spruce crown",cone,pine);branch.transform.position=position+Vector3.up*(height*(.15f+j*.22f));
                branch.transform.localScale=new Vector3(height*(.62f-j*.12f),height*.55f,height*(.62f-j*.12f));
                var cap=MeshObject("Snow on spruce",cone,snow);cap.transform.position=branch.transform.position+Vector3.up*height*.13f;
                cap.transform.localScale=branch.transform.localScale*.77f;
            }
        }
        public static void Cockpit(Transform root)
        {
            var shell=Resources.Load<GameObject>("Art/CabinShell");
            if(shell!=null){
                var body=Object.Instantiate(shell,root,false);
                var glazing=Resources.Load<Material>("Art/CabGlass");
                foreach(var pane in body.GetComponentsInChildren<MeshRenderer>())if(pane.name.StartsWith("Laminated")){
                    pane.sharedMaterial=glazing;pane.shadowCastingMode=ShadowCastingMode.Off;pane.receiveShadows=false;
                }
            }
            else
            {
            Box("Capsule floor",root,new Vector3(0,.35f,0),new Vector3(2.3f,.25f,3.2f),metal);
            Box("Control desk",root,new Vector3(0,.75f,.8f),new Vector3(1.9f,.3f,.45f),metal);
            Box("Capsule nose",root,new Vector3(0,.62f,1.65f),new Vector3(1.75f,.3f,.8f),orange);
            Box("Capsule roof",root,new Vector3(0,2.65f,-.15f),new Vector3(2.3f,.18f,2.9f),metal);
            Box("Rear shell",root,new Vector3(0,1.45f,-1.7f),new Vector3(2.3f,2.4f,.16f),metal);
            Box("Operator seat",root,new Vector3(0,.8f,-.55f),new Vector3(.6f,.2f,.65f),ink);
            for(int side=-1;side<=1;side+=2)
            {
                Box("Window pillar",root,new Vector3(side*1.08f,1.93f,1.18f),new Vector3(.1f,1.45f,.1f),metal);
                Box("Capsule side",root,new Vector3(side*1.13f,.8f,-.1f),new Vector3(.12f,.9f,2.8f),metal);
                Box("Window frame",root,new Vector3(side*1.13f,1.3f,-.1f),new Vector3(.1f,.08f,2.8f),orange);
                Box("Continuous track",root,new Vector3(side*1.15f,.2f,.1f),new Vector3(.38f,.45f,4.2f),ink);
                for(int i=0;i<8;i++)Box("Track tread",root,new Vector3(side*1.15f,.44f,-1.8f+i*.52f),new Vector3(.4f,.08f,.16f),metal);
            }
            }
            foreach(int side in new[]{-1,1})
            {
                Box("Roof work lamp bracket",root,new Vector3(side*.70f,2.758f,1.265f),new Vector3(.12f,.09f,.16f),metal);
                Box("Roof work lamp housing",root,new Vector3(side*.70f,2.885f,1.36f),new Vector3(.28f,.21f,.22f),ink);
                Box("Roof work lamp lens",root,new Vector3(side*.70f,2.885f,1.474f),new Vector3(.23f,.15f,.025f),lamp);
                var light=new GameObject("Headlight").AddComponent<Light>();light.transform.SetParent(root,false);light.transform.localPosition=new Vector3(side*.70f,2.885f,1.50f);
                light.transform.localRotation=Quaternion.Euler(6,side*4,0);light.type=LightType.Spot;light.spotAngle=60;light.innerSpotAngle=35;light.range=75;light.intensity=2.5f;light.color=new Color(1,.91f,.78f);light.shadows=side<0?LightShadows.Hard:LightShadows.None;light.shadowStrength=.8f;light.shadowResolution=UnityEngine.Rendering.LightShadowResolution.Medium;light.renderMode=LightRenderMode.ForcePixel;
            }
            Box("Radio",root,new Vector3(.87f,1.10f,.1f),new Vector3(.3f,.22f,.3f),ink);
            for(int i=0;i<6;i++)Box("Radio grille",root,new Vector3(.79f+i*.022f,1.14f,-.055f),new Vector3(.009f,.10f,.012f),metal);
            var thermos=Resources.Load<GameObject>("Art/Thermos");if(thermos!=null){var t=Object.Instantiate(thermos,root,false);t.transform.localPosition=new Vector3(-.85f,.99f,.1f);}
            Box("Cabin lamp mount",root,new Vector3(0,2.53f,.1f),new Vector3(.3f,.08f,.16f),metal);
            Box("Cabin lamp lens",root,new Vector3(0,2.48f,.1f),new Vector3(.25f,.03f,.12f),lamp);
            var taskLight=new GameObject("Cabin task light").AddComponent<Light>();taskLight.transform.SetParent(root,false);taskLight.transform.localPosition=new Vector3(0,2.38f,.1f);
            taskLight.type=LightType.Point;taskLight.color=new Color(.65f,.82f,1);taskLight.range=3;taskLight.intensity=1.05f;taskLight.renderMode=LightRenderMode.ForcePixel;

        }
    }
}
