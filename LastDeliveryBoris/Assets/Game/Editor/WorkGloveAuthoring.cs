using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Boris.Editor
{
    public static class WorkGloveAuthoring
    {
        const string Folder = "Assets/Resources/Art/Gloves";
        const int Weave = 0, Leather = 1, Cuff = 2, Welt = 3, Suede = 4;

        [MenuItem("Boris/Art/Rebuild work gloves")]
        public static void Generate()
        {
            Directory.CreateDirectory(Folder);
            AssetDatabase.Refresh();
            var materials = new[] {
                Fabric("Ochre canvas", new Color(.54f,.51f,.35f), .13f,0),
                Fabric("Oiled leather", new Color(.30f,.205f,.14f), .35f,1),
                Fabric("Cuff knit", new Color(.24f,.26f,.23f), .08f,2),
                Fabric("Bound seam", new Color(.49f,.41f,.29f), .16f,1),
                Fabric("Split suede", new Color(.37f,.275f,.195f), .17f,1)
            };
            foreach (bool left in new[] { true, false })
            {
                string name = left ? "Left" : "Right";
                Mesh mesh = new Form(left, 0, 0).Create(name);
                var neutral = mesh.vertices;
                var normals = mesh.normals;
                foreach (string gesture in new[] { "Grip", "Trigger" })
                foreach (float weight in new[] { .5f, 1f })
                {
                    var pose = new Form(left, gesture=="Grip" ? weight : 0, gesture=="Trigger" ? weight : 0).Create(name);
                    var delta = pose.vertices;
                    var normalDelta = pose.normals;
                    for (int i=0; i<delta.Length; i++) { delta[i]-=neutral[i]; normalDelta[i]-=normals[i]; }
                    mesh.AddBlendShapeFrame(gesture, weight*100, delta, normalDelta, null);
                    UnityEngine.Object.DestroyImmediate(pose);
                }
                string path = Folder + "/" + name + ".asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (existing == null) AssetDatabase.CreateAsset(mesh,path);
                else { EditorUtility.CopySerialized(mesh,existing); UnityEngine.Object.DestroyImmediate(mesh); mesh=existing; }
                var go = new GameObject(name+" work glove");
                var skin = go.AddComponent<SkinnedMeshRenderer>();
                skin.sharedMesh=mesh; skin.sharedMaterials=materials;
                skin.localBounds=new Bounds(new Vector3(0,-.015f,0),new Vector3(.23f,.21f,.30f));
                PrefabUtility.SaveAsPrefabAsset(go,Folder+"/"+name+".prefab");
                UnityEngine.Object.DestroyImmediate(go);
            }
            AssetDatabase.SaveAssets();
        }

        static Material Fabric(string name, Color color, float gloss,int surface)
        {
            string path=Folder+"/"+name+".mat";
            var material=AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material==null) { material=new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(material,path); }
            material.color=color; material.SetFloat("_Glossiness",gloss);
            string samplePath=Folder+"/Swatch "+surface+".asset";
            var sample=AssetDatabase.LoadAssetAtPath<Texture2D>(samplePath);
            if(!sample){
                const int size=128;sample=new Texture2D(size,size,TextureFormat.RGBA32,true){name="Glove material sample",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Trilinear};
                var pixels=new Color32[size*size];var rng=new System.Random(481+surface);
                for(int y=0;y<size;y++)for(int x=0;x<size;x++){
                    float u=x*Mathf.PI/8,v=y*Mathf.PI/8;
                    float warp=Mathf.Cos(u+.36f*Mathf.Sin(v)),weft=Mathf.Cos(v+.36f*Mathf.Sin(u));
                    float thread=(warp+weft+(warp-weft)*Mathf.Sin((u+v)*.5f))*.22f;
                    float grain=surface==2?.55f*Mathf.Cos(u+.8f*Mathf.Sin(v))+.2f*Mathf.Cos(v):surface==0?thread:.24f*Mathf.Sin(u+Mathf.Sin(v)+weft*2);
                    byte tone=(byte)Mathf.Clamp(225+27*grain+((float)rng.NextDouble()-.5f)*(surface==1?21:10),0,255);
                    pixels[y*size+x]=new Color32(tone,tone,tone,255);
                }
                sample.SetPixels32(pixels);sample.Apply(true);AssetDatabase.CreateAsset(sample,samplePath);
            }
            material.mainTexture=sample;
            material.mainTextureScale=surface==2?Vector2.one*1.15f:Vector2.one*1.85f;
            EditorUtility.SetDirty(material); return material;
        }

        // Authored in centimetres. +Z points toward the controls, +Y is the back of the hand.
        sealed class Form
        {
            const int Sides=20;
            readonly float side, grip, trigger;
            readonly List<Vector3> vertices=new();
            readonly List<int>[] triangles={new(),new(),new(),new(),new()};
            public Form(bool left,float grip,float trigger) { side=left?1:-1; this.grip=grip; this.trigger=trigger; }
            int Vertex(Vector3 p) { vertices.Add(new Vector3(side*p.x,p.y,p.z)*.01f); return vertices.Count-1; }
            void Tri(int mat,int a,int b,int c)
            {
                triangles[mat].Add(a); triangles[mat].Add(side>0?b:c); triangles[mat].Add(side>0?c:b);
            }
            int Ring(Vector3 center,Vector3 lateral,Vector3 dorsal,float width,float depth,float round=1)
            {
                int first=vertices.Count;
                for (int k=0;k<Sides;k++)
                {
                    float angle=k*2*Mathf.PI/Sides;
                    float x=Mathf.Cos(angle),y=Mathf.Sin(angle);
                    Vertex(center + lateral*(width*Mathf.Sign(x)*Mathf.Pow(Mathf.Abs(x),round))
                                  + dorsal*(depth*Mathf.Sign(y)*Mathf.Pow(Mathf.Abs(y),round)));
                }
                return first;
            }
            void Band(int a,int b,int top,int bottom)
            {
                for(int k=0;k<Sides;k++)
                {
                    int n=(k+1)%Sides, mat=k<Sides/2?top:bottom;
                    Tri(mat,a+k,a+n,b+n);Tri(mat,a+k,b+n,b+k);
                }
            }
            void Cap(int ring, Vector3 center, int mat,bool rear)
            {
                int end=Vertex(center);
                for(int i=0;i<Sides;i++) { int j=(i+1)%Sides;Tri(mat,end,ring+(rear?j:i),ring+(rear?i:j)); }
            }
            void PalmSection(Vector4[] rings,int top,int bottom)
            {
                int previous=-1;
                for(int i=0;i<rings.Length;i++)
                {
                    var s=rings[i];var p=new Vector3(0,s.w,s.x);
                    int ring=Ring(p,Vector3.right,Vector3.up,s.y,s.z,.77f);
                    if(previous<0)Cap(ring,p,bottom,true); else Band(previous,ring,top,bottom);
                    if(i==rings.Length-1)Cap(ring,p,bottom,false);
                    previous=ring;
                }
            }
            void Finger(float x,float z,float width,float length,float spread,float rest,float curl)
            {
                Vector3 forward=Quaternion.Euler(0,spread,0)*Vector3.forward;
                Vector3 lateral=Quaternion.Euler(0,spread,0)*Vector3.right;
                Vector3 p=new Vector3(x,.46f,z);
                float[] stations={0,.14f,.37f,.45f,.58f,.70f,.79f,.89f,.957f,.989f};
                float[] radius={.88f,1,.93f,.99f,.86f,.87f,.80f,.78f,.63f,.31f};
                Vector3 previousDir=forward;
                int previous=-1;
                for(int i=0;i<stations.Length;i++)
                {
                    float t=stations[i];
                    float knuckle=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.32f,.52f,t));
                    float last=Mathf.SmoothStep(0,1,Mathf.InverseLerp(.65f,.84f,t));
                    float a=(rest*(.55f+.40f*knuckle+.32f*last)+curl*(46+57*knuckle+40*last))*Mathf.Deg2Rad;
                    var dir=forward*Mathf.Cos(a)-Vector3.up*Mathf.Sin(a);
                    if(i>0)p+=(previousDir+dir).normalized*(length*(t-stations[i-1]));
                    var dorsal=Vector3.Cross(dir,lateral).normalized;
                    float knuckleBulk=1+.09f*Mathf.Cos(t*Mathf.PI*4);
                    int ring=Ring(p,lateral,dorsal,width*radius[i]*knuckleBulk,width*.79f*radius[i],.82f);
                    if(i==0)Cap(ring,p,Leather,true);
                    else
                    {
                        for(int k=0;k<Sides;k++){
                            int next=(k+1)%Sides;
                            int finish=k>=Sides/2 || i>=8?Leather:(k==0 || k==Sides/2-1)?Welt:Weave;
                            if(i==4 && k>=3 && k<=6)finish=Suede;
                            Tri(finish,previous+k,previous+next,ring+next);Tri(finish,previous+k,ring+next,ring+k);
                        }
                    }
                    if(i==stations.Length-1)Cap(ring,p+dir*.08f,Leather,false);
                    previous=ring;previousDir=dir;
                }
            }
            void Thumb()
            {
                Vector3[] open={new(2.1f,-.35f,-2.65f),new(3.35f,-.56f,-1.65f),new(4.34f,-.63f,-.6f),
                                new(5.14f,-.68f,.70f),new(5.59f,-.78f,1.93f),new(5.76f,-.91f,2.83f),new(5.78f,-1,3.22f)};
                Vector3[] closed={open[0],new(3.13f,-1.03f,-1.65f),new(3.77f,-1.93f,-.65f),
                                  new(3.86f,-2.68f,.76f),new(3.30f,-3.32f,1.93f),new(2.61f,-3.44f,2.62f),new(2.27f,-3.43f,2.86f)};
                float[] widths={1.24f,1.38f,1.21f,1.04f,.95f,.75f,.36f};
                for(int i=0;i<open.Length;i++)open[i]=Vector3.Lerp(open[i],closed[i],grip);
                int previous=-1;
                for(int i=0;i<open.Length;i++)
                {
                    var dir=(open[Math.Min(i+1,open.Length-1)]-open[Math.Max(0,i-1)]).normalized;
                    var across=Vector3.Cross(Vector3.up,dir).normalized;
                    int ring=Ring(open[i],across,Vector3.Cross(dir,across),widths[i],widths[i]*.92f);
                    if(i==0)Cap(ring,open[i],Leather,true);else Band(previous,ring,i<5?Weave:Leather,Leather);
                    if(i==open.Length-1)Cap(ring,open[i]+dir*.16f,Leather,false);
                    previous=ring;
                }
            }
            static readonly Vector4[] Palm={new(-6.55f,2.66f,1.83f,.02f),new(-5.55f,2.85f,1.89f,.06f),new(-3.4f,3.60f,1.94f,.15f),
                new(-1.6f,4.04f,1.91f,.22f),new(.45f,4.12f,1.7f,.31f),new(1.75f,3.92f,1.45f,.40f),
                new(2.4f,3.5f,1.17f,.43f),new(2.94f,1.98f,.90f,.44f)};

            Vector3 OnBack(float x,float z,float raise)
            {
                int i=1;
                while(i<Palm.Length-1 && z>Palm[i].x)i++;
                var s=Vector4.Lerp(Palm[i-1],Palm[i],Mathf.InverseLerp(Palm[i-1].x,Palm[i].x,z));
                float profile=Mathf.Pow(1-Mathf.Pow(Mathf.Abs(x)/s.y,2/.77f),.77f*.5f);
                return new Vector3(x,s.w+s.z*profile+raise,z);
            }
            void Reinforcement()
            {
                // A curved suede yoke follows the actual dorsal surface, tapering before the finger joints.
                const int spans=24;
                for(int i=0;i<=spans;i++)
                {
                    float u=2f*i/spans-1;
                    float x=u*3.53f;
                    float centre=.36f-.73f*u*u+.16f*u;
                    float width=(.75f+.13f*Mathf.Cos(u*8))*Mathf.Sqrt(Mathf.Max(0,1-u*u))+.06f;
                    float[] cross={-1,-.88f,0,.88f,1};
                    for(int j=0;j<cross.Length;j++)
                    {
                        int here=Vertex(OnBack(x,centre+width*cross[j],.035f+.072f*(1-Mathf.Abs(cross[j]))));
                        if(i==0 || j==0)continue;
                        int mat=j==1 || j==4?Welt:Suede;
                        Tri(mat,here-6,here-5,here);Tri(mat,here-6,here,here-1);
                    }
                }
                for(int line=-1;line<=1;line++)
                for(int i=0;i<=13;i++)
                {
                    float t=i/13f,x=line*(.71f+.50f*t),z=-4.86f+3.75f*t;
                    float w=.012f+.051f*Mathf.Sin(Mathf.PI*t);
                    int a=Vertex(OnBack(x-w,z,.036f)), b=Vertex(OnBack(x+w,z,.036f));
                    if(i>0){Tri(Welt,a-2,a,b);Tri(Welt,a-2,b,b-2);}
                }
            }
            public Mesh Create(string name)
            {
                PalmSection(new Vector4[]{new(-11.8f,3.54f,2.52f,-.15f),new(-11.6f,3.73f,2.61f,-.14f),
                    new(-10.8f,3.63f,2.49f,-.12f),new(-10.3f,3.43f,2.34f,-.08f),new(-9.65f,3.52f,2.39f,-.04f),
                    new(-9.1f,3.29f,2.18f,0),new(-8.96f,3.08f,2.02f,0)},Cuff,Cuff);
                PalmSection(new Vector4[]{new(-9.1f,2.84f,1.85f,0),new(-8.85f,3.21f,2.15f,0),new(-8.5f,3.23f,2.17f,0),
                    new(-6.7f,2.86f,1.99f,0),new(-5.9f,2.80f,1.93f,0)},Cuff,Cuff);
                PalmSection(new Vector4[]{new(-6.9f,2.83f,1.99f,0),new(-6.7f,3.04f,2.16f,0),new(-6.35f,3.02f,2.15f,0),
                    new(-6.18f,2.87f,2.0f,0)},Welt,Leather);
                PalmSection(Palm,Weave,Leather);
                Reinforcement();
                Finger(2.84f,1.60f,.96f,7.05f,5,9,trigger);
                Finger(.87f,2.00f,1.0f,7.68f,1.3f,15,grip);
                Finger(-1.10f,1.70f,.94f,7.1f,-3.7f,21,grip);
                Finger(-2.92f,.93f,.80f,5.78f,-10,28,grip);
                Thumb();
                var mesh=new Mesh { name=name+" fitted work glove" };
                mesh.SetVertices(vertices);mesh.subMeshCount=triangles.Length;
                mesh.SetUVs(0,vertices.ConvertAll(p=>new Vector2((p.x+p.y*.63f)*32,(p.z+p.y*.21f)*32)));
                for(int i=0;i<triangles.Length;i++)mesh.SetTriangles(triangles[i],i);
                mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
            }
        }
    }
}
