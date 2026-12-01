using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace Boris.Editor
{
    public static partial class RelayRoutePass
    {
        // Rows are ordered across a surface, then stitched along the direction of travel.
        static GameObject Surface(string name,Transform parent,List<Vector3> vertices,int columns,Material mat,bool reverse=false)
        {
            var triangles=new List<int>();
            for(int row=0;row<vertices.Count/columns-1;row++)
                for(int col=0;col<columns-1;col++){
                    int a=row*columns+col,b=a+columns;
                    triangles.AddRange(reverse?new[]{a,a+1,b,a+1,b+1,b}:new[]{a,b,a+1,a+1,b,b+1});
                }
            var mesh=new Mesh();mesh.vertices=vertices.ToArray();mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();
            return Shape(name,parent,SaveMesh(name,mesh),mat);
        }
        static void RockBank(string name,int side,float start,float end,float height,float setback)
        {
            var points=new List<Vector3>();var stone=AssetDatabase.LoadAssetAtPath<Material>("Assets/FirstRouteMeshes/Granite.mat");
            float[] widths={-1.2f,.15f,1.3f,2.1f,4.8f,8.2f,13.6f,18f};
            float[] levels={-.2f,.02f,.24f,.66f,.94f,1,.43f,-.2f};
            int steps=Mathf.CeilToInt((end-start)/2);
            for(int i=0;i<=steps;i++){
                float t=(float)i/steps,z=Mathf.Lerp(start,end,t);
                float fade=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*Mathf.PI)),.8f);
                float ridge=height*fade*(.77f+.23f*Mathf.PerlinNoise(z*.063f,side+2));
                float edge=AlaskaWorld.RoadHalfWidth(z)+setback+1.2f*Mathf.Sin(z*.097f);
                for(int j=0;j<widths.Length;j++){
                    float noise=Mathf.PerlinNoise(z*.24f,j*.9f)-.5f;
                    float offset=edge+widths[j]+noise*.95f;
                    points.Add(P(z,side*offset)+Vector3.up*(levels[j]*ridge+noise*.83f*fade-.18f));
                }
                if(i>0 && i<steps && i%3==0 && ridge>1){
                    var core=Group("Rock bank core",road).gameObject;core.transform.position=P(z,side*(edge+6));
                    Solid(core,new Vector3(0,ridge*.40f,0),new Vector3(5,ridge*.7f,6));
                }
            }
            Surface(name,road,points,widths.Length,stone,side<0);
        }
        static void RiverBanks()
        {
            const float start=AlaskaWorld.RavineStart,end=AlaskaWorld.RavineEnd;
            var stone=Paint("Fractured river slate",new Color(.24f,.28f,.295f));
            foreach(int side in new[]{-1,1}){
                float edge=side<0?start:end;
                var faces=new List<Vector3>();var shelf=new List<Vector3>();
                // Irregular rock ledges descend inside the old vertical terrain cut and meet the riverbed.
                for(int i=0;i<=76;i++){
                    float x=-190+i*5;
                    float a=Mathf.PerlinNoise((x+200)*.034f,side+3),b=Mathf.PerlinNoise((x+100)*.11f,side+5);
                    float depth=Mathf.Lerp(3.4f,9.8f,a),top=AlaskaWorld.GroundY(x,edge);
                    float[] run={-.4f,.4f,depth*.29f,depth*.43f,depth*.51f,depth*.84f,depth+2};
                    float[] fall={-.12f,.18f+b*.52f,3.3f+a*2.9f,5.1f+a*2.5f,11+b*1.6f,15+a*2,23.3f};
                    for(int j=0;j<run.Length;j++)faces.Add(new Vector3(x,top-fall[j],edge-side*run[j]));
                    shelf.Add(new Vector3(x,top+.03f,edge+side*.72f));
                    shelf.Add(new Vector3(x,top-.03f,edge-side*.16f));
                    shelf.Add(new Vector3(x,top-fall[1]+.035f,edge-side*.42f));
                }
                // Rows run along X. A north-bank profile points south.
                Surface("River ledges "+side,bridge,faces,7,stone,side<0);
                Surface("Snow lip "+side,bridge,shelf,3,snow,side<0);
            }
            foreach(float z in new[]{1428.5f,1475.5f}){
                var p=P(z);
                Box("Bearing sill",bridge,p-Vector3.up*1.12f,new Vector3(7.3f,.86f,2.4f),concrete);
                foreach(int side in new[]{-1,1})
                    Box("Bridge bearing",bridge,p+new Vector3(side*2.75f,-.67f,0),new Vector3(.68f,.24f,.92f),steel);
            }
            foreach(int side in new[]{-1,1}){
                Beam("Lower truss chord",bridge,P(1427,side*2.6f)-Vector3.up*1.9f,P(1476,side*2.6f)-Vector3.up*1.9f,.22f,.22f,steel);
                for(int i=0;i<=6;i++){
                    var p=P(1428+i*8,side*2.6f);
                    Box("Truss vertical",bridge,p-Vector3.up*1.15f,new Vector3(.16f,1.52f,.16f),steel);
                }
            }
            foreach(int seam in new[]{2,5,8}){
                float z=1426+seam*52/9f;
                Box("Recessed deck joint",bridge,P(z)+Vector3.up*.032f,new Vector3(5.94f,.029f,.12f),steel);
            }
        }
        static void Yard()
        {
            var pad=world.GetComponentsInChildren<MeshFilter>().Single(f=>f.name=="Packed station yard" && Mathf.Abs(f.sharedMesh.bounds.center.z-2030)<2);
            var v=new List<Vector3>();
            for(int i=0;i<=54;i++){
                float z=2003+i,t=i/54f;
                float blend=Mathf.SmoothStep(0,1,Mathf.Min(t,1-t)/.26f);
                float left=-5.75f-blend*(10.2f+1.4f*Mathf.Sin(.24f*i));
                float right=5.75f+blend*(7.9f+1.6f*Mathf.Cos(.19f*i));
                foreach(float x in new[]{left,0f,right})v.Add(P(z,x)+Vector3.up*.021f);
            }
            Surface("Graded relay yard",station,v,3,world.road);pad.gameObject.SetActive(false);
            var gravel=new List<Vector3>();
            for(int i=0;i<=29;i++){
                float z=2038+i;float center=Mathf.Lerp(-6.5f,-9.3f,Mathf.SmoothStep(0,1,i/25f));
                float width=1.35f*(.90f+.10f*Mathf.Sin(i*.4f));
                foreach(int side in new[]{-1,1})gravel.Add(P(z,center+side*width)+Vector3.up*.035f);
            }
            Surface("Mast service path",station,gravel,2,packed);
            // Leads leave the rear wall through two weather heads and enter the ground beside the slab.
            for(int i=0;i<2;i++){
                var basePt=P(2035.68f,-8.3f+i*.34f);
                var high=basePt+Vector3.up*(1.65f-i*.14f);
                Box("Cable entry gland",station,high,new Vector3(.24f,.26f,.20f),steel);
                Beam("Conduit elbow",station,high,high+Vector3.forward*.28f,.13f,.13f,steel);
                Beam("Buried feeder conduit",station,high+Vector3.forward*.28f,basePt+Vector3.forward*.28f-Vector3.up*.06f,.13f,.13f,steel);
            }
            var store=station.Find("Store");
            if(store.localScale.x<0){
                // Mirror the visual child only. The box collider stays in a positive-scale frame.
                store.localScale=Vector3.one;var child=store.GetChild(0);
                var scale=child.localScale;scale.x=-scale.x;child.localScale=scale;
            }
        }
        static void FinishTerrain()
        {
            RockBank("Cutting west face",-1,1507,1564,7,2.1f);
            RockBank("Cutting east face",1,1531,1581,5.5f,2.9f);
            RockBank("Climb shoulder",1,1132,1174,3.7f,2.7f);
            RockBank("Bridge approach shoulder",-1,1358,1405,3.2f,2.4f);
            RiverBanks();Yard();FinishStationAndSkyline();SetFinalSightlines();
        }
        static void SetFinalSightlines()
        {
            var mat=Paint("Frozen cut rock",new Color(.27f,.31f,.33f));mat.shader=Shader.Find("Boris/FrozenCut");
            if(!mat.shader)throw new System.Exception("Missing rock face shader");
            EditorUtility.SetDirty(mat);
            foreach(string name in new[]{"Cutting west face","Cutting east face","Climb shoulder","Bridge approach shoulder","Upland skyline -1","Upland skyline 1"})
                road.Find(name).GetComponent<Renderer>().sharedMaterial=mat;
            foreach(var t in world.GetComponentsInChildren<Transform>())if(t.name=="Exposed cliff face")t.gameObject.SetActive(false);
            foreach(int side in new[]{-1,1}){
                var oldFace=bridge.Find("River ledges "+side);var lip=bridge.Find("Snow lip "+side);
                if(oldFace)oldFace.gameObject.SetActive(false);if(lip)lip.gameObject.SetActive(false);
                string name="Shale and snow shore "+side;
                if(bridge.Find(name))continue;
                float edge=side<0?AlaskaWorld.RavineStart:AlaskaWorld.RavineEnd;
                var points=new List<Vector3>();
                for(int i=0;i<=120;i++){
                    float x=-180+i*3;
                    float a=Mathf.PerlinNoise(3+x*.053f,side+18),b=Mathf.PerlinNoise(8+x*.135f,side+23);
                    float clearDeck=Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.5f,9,Mathf.Abs(x)));
                    float crest=clearDeck*(1+6*a+1.7f*Mathf.Sin(x*.087f));
                    float top=AlaskaWorld.GroundY(x,edge);
                    float[] reach={-3,-.6f,crest,crest+.7f,crest+1.1f+b*2,crest+2.2f+b*2,crest+3.5f,crest+5+2*a,crest+7};
                    float[] drop={.16f,.10f,.25f+b*.25f,1.5f+.9f*b,4.2f+1.4f*a,4.8f+1.3f*a,10+2*a,15+3*b,23.5f};
                    for(int j=0;j<reach.Length;j++)
                        points.Add(new Vector3(x,top-drop[j]-(1-clearDeck)*.26f,edge-side*reach[j]));
                }
                Surface(name,bridge,points,9,mat,side<0);
            }
            Transform mast=station.Find("RelayMast");Vector3 newBase=P(2093,-12.5f);
            Vector3 delta=newBase-mast.position;
            foreach(string name in new[]{"RelayMast","Beacon housing","Unpowered lens","Floodlight plinth","Inspection floodlight","Floodlight glass","Mast inspection light"})
                station.Find(name).position+=delta;
            var power=world.powered[2].transform;power.Find("Restored red beacon").position+=delta;power.Find("Beacon spill").position+=delta;
            foreach(var lens in new[]{station.Find("Unpowered lens"),power.Find("Restored red beacon")}){
                var cylinder=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                lens.GetComponent<MeshFilter>().sharedMesh=cylinder.GetComponent<MeshFilter>().sharedMesh;
                Object.DestroyImmediate(cylinder);
                float radius=lens.parent==power?.60f:.58f;lens.localScale=new Vector3(radius,.19f,radius);
            }
            if(!station.Find("Beacon cowl"))
                Box("Beacon cowl",station,newBase+Vector3.up*18.54f,new Vector3(.64f,.07f,.64f),steel);
            if(!station.Find("Extended service path")){
                var v=new List<Vector3>();
                for(int i=0;i<30;i++){
                    float z=2066+i,center=Mathf.Lerp(-9.3f,-12.5f,Mathf.SmoothStep(0,1,i/26f));
                    v.Add(P(z,center-1.28f)+Vector3.up*.036f);v.Add(P(z,center+1.28f)+Vector3.up*.036f);
                }
                Surface("Extended service path",station,v,2,packed);
            }
            foreach(var t in world.GetComponentsInChildren<Transform>()){
                if(t.name!="Spruce trunk" && t.name!="Spruce crown" && t.name!="Snow on spruce" && t.name!="Roadside spruce")continue;
                Vector3 p=t.position;
                if(p.z<2065 || p.z>2099 || Mathf.Abs(p.x+12)>5.5f)continue;
                t.gameObject.SetActive(false);
                if(t.name=="Spruce trunk")world.trees.RemoveAll(tree=>(tree.position-new Vector2(p.x,p.z)).sqrMagnitude<.04f);
            }
        }
        static void FinishStationAndSkyline()
        {
            var relayPoint=P(2032.3f,-8.76f);
            var fixture=station.GetComponentsInChildren<Transform>().First(t=>t.name=="WallLamp" && t.parent==station && t.position.x<0);
            fixture.position=relayPoint+new Vector3(2.03f,2.80f,1.08f);
            var porch=station.Find("Battery backed porch lamp");
            porch.position=fixture.position+new Vector3(.40f,-.08f,0);
            porch.rotation=Quaternion.LookRotation(P(2031,-4.2f)-porch.position);
            var sign=station.Find("Station enamel sign");sign.position=P(2029.104f,-8.76f)+Vector3.up*2.32f;
            station.Find("Station name").position=sign.position+Vector3.back*.043f;
            if(!station.Find("Electrical room legend")){
                var label=AlaskaWorld.Text("Electrical room legend",station,relayPoint+new Vector3(2.181f,1.73f,0),"АППАРАТНАЯ",.041f,Color.white);
                label.transform.rotation=Quaternion.Euler(0,-90,0);
                Vector3 panel=relayPoint+new Vector3(2.10f,1.5f,1.07f);
                Box("Supply isolator enclosure",station,panel,new Vector3(.18f,.48f,.32f),steel);
                Box("Indicator bezel",station,panel+new Vector3(.095f,.10f,0),new Vector3(.025f,.082f,.115f),world.ink);
                Beam("Isolator feeder",station,panel-Vector3.up*.2f,panel-Vector3.up*1.56f,.074f,.074f,steel);
                var pilot=world.powered[2].transform.Find("Cabinet supply lamp");
                pilot.position=panel+new Vector3(.113f,.10f,0);pilot.localScale=new Vector3(.018f,.059f,.089f);
                var green=Paint("Supply indicator",new Color(.12f,.65f,.25f));green.EnableKeyword("_EMISSION");
                green.SetColor("_EmissionColor",new Color(.10f,1.3f,.21f));EditorUtility.SetDirty(green);
                pilot.GetComponent<Renderer>().sharedMaterial=green;
            }
            if(road.Find("Upland skyline -1"))return;
            foreach(var t in world.GetComponentsInChildren<Transform>())
                if(t.name=="Distant ridge" && t.position.z>940 && t.position.z<2090)t.gameObject.SetActive(false);
            var rock=AssetDatabase.LoadAssetAtPath<Material>("Assets/FirstRouteMeshes/Granite.mat");
            foreach(int side in new[]{-1,1}){
                var v=new List<Vector3>();
                for(int i=0;i<=154;i++){
                    float z=853+i*8;
                    float fade=Mathf.SmoothStep(0,1,Mathf.Min(i,154-i)/16f);
                    float large=Mathf.PerlinNoise(i*.048f,side+6);
                    float fine=Mathf.PerlinNoise(i*.18f,side+9);
                    float height=(29+76*large+12*fine)*fade;
                    float shift=31*large+9*fine;
                    float[] w={142,175,206,245,276,320,365};
                    float[] h={-.13f,.16f,.56f,1,.76f,.25f,-.18f};
                    for(int j=0;j<w.Length;j++)
                        v.Add(P(z,side*(w[j]+shift))+Vector3.up*(height*h[j]+(j==0?-4:0)+Mathf.Sin(.27f*i+j)*2.1f));
                }
                Surface("Upland skyline "+side,road,v,7,rock,side<0);
            }
        }
        public static void Refine()
        {
            var scene=EditorSceneManager.OpenScene(SceneWorkflow.ScenePath);
            world=Object.FindFirstObjectByType<SavedWorld>();world.Bind();
            sector=world.transform.Find("Second route - relay");road=sector.Find("Winter access road");
            station=sector.Find("Relay station");bridge=sector.Find("Timber crossing");
            steel=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Dark galvanized steel.mat");
            concrete=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Cold concrete.mat");
            packed=AssetDatabase.LoadAssetAtPath<Material>(Folder+"/Compacted twin tracks.mat");snow=world.snow;
            if(!road.Find("Cutting west face"))FinishTerrain();else {FinishStationAndSkyline();SetFinalSightlines();}
            world.Bind();AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Save failed");
            Debug.Log("RELAY TERRAIN saved");
        }
    }
}
