using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

namespace Boris
{
    public sealed partial class DeliveryGame
    {
        IEnumerator PhotographCabin(string root)
        {
            var camera=new GameObject("Cabin inspection camera").AddComponent<Camera>();
            camera.CopyFrom(view);camera.enabled=false;
            camera.stereoTargetEye=StereoTargetEyeMask.None;
            void Shot(string name,Vector3 from,Vector3 to,float fov)
            {
                camera.transform.position=vehicle.TransformPoint(from);
                camera.transform.LookAt(vehicle.TransformPoint(to),vehicle.up);
                camera.fieldOfView=fov;CaptureCamera(camera,root,name,"cabin-review");
            }
            var left=seat.LeftHand;var right=seat.RightHand;
            var leftSkin=left.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var rightSkin=right.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var ambient=RenderSettings.ambientLight;var mode=RenderSettings.ambientMode;
            var fill=new GameObject("Inspection fill").AddComponent<Light>();
            fill.enabled=false;
            var eye=SeatedRig.EyeAnchor;
            seat.enabled=false;
            void Hands(Transform hand,SkinnedMeshRenderer skin,Vector3 p,Vector3 rotation,float grip,float trigger)
            {
                hand.gameObject.SetActive(true);hand.position=vehicle.TransformPoint(p);
                hand.rotation=vehicle.rotation*Quaternion.Euler(rotation);SeatedRig.PoseGlove(skin,grip,trigger);
            }
            try
            {
                Shot("driver-night",eye,new Vector3(0,1.53f,2.8f),77);
                fill.enabled=true;fill.type=LightType.Directional;fill.intensity=.85f;
                fill.transform.rotation=Quaternion.Euler(43,-35,0);
                RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.49f,.52f,.55f);
                Shot("front-frame",eye,new Vector3(.66f,1.85f,1.34f),78);
                Shot("rear-corner",new Vector3(-.15f,1.68f,-.39f),new Vector3(.94f,1.59f,-1.67f),85);
                Shot("lower-corner",new Vector3(.15f,1.44f,-.28f),new Vector3(1.01f,.76f,1.36f),71);
                Shot("floor-seam",new Vector3(.43f,1.12f,-.43f),new Vector3(1.08f,.455f,-.23f),75);
                var panels=vehicle.GetComponentsInChildren<MeshRenderer>();
                Check(System.Array.FindAll(panels,r=>r.name.StartsWith("Laminated") && r.sharedMaterial.shader.name=="Boris/CabGlass").Length==3,"three clear panes fitted to windshield and side reveals");
                Shot("outside",new Vector3(3.95f,3.15f,4.46f),new Vector3(0,1.41f,.02f),49);
                Shot("roof-joint",new Vector3(-.25f,1.72f,-.35f),new Vector3(-1.09f,2.48f,1.19f),65);
                var knob=vehicle.InverseTransformPoint(hud.View.Left.knob.position);
                var rightKnob=vehicle.InverseTransformPoint(hud.View.Right.knob.position);
                Hands(left,leftSkin,knob+new Vector3(0,.034f,-.035f),new Vector3(2,9,-12),1,1);
                Hands(right,rightSkin,rightKnob+new Vector3(0,.12f,-.035f),new Vector3(-15,-10,12),0,0);
                yield return null;
                Shot("hands-controls",new Vector3(-.01f,1.75f,-.62f),new Vector3(0,1.23f,-.02f),82);
                Shot("grip-detail",knob+new Vector3(.16f,.19f,-.175f),knob+Vector3.up*.035f,38);
                var palmPosition=new Vector3(.16f,1.41f,-.14f);
                Hands(right,rightSkin,palmPosition,new Vector3(-16,-9,-18),0,0);
                yield return null;
                Shot("open-glove",palmPosition+new Vector3(-.16f,.23f,-.11f),palmPosition,45);
                Shot("open-palm",palmPosition+new Vector3(-.10f,-.15f,.18f),palmPosition,48);
                Hands(right,rightSkin,new Vector3(.18f,1.27f,-.06f),new Vector3(-14,4,16),.85f,0);
                yield return null;
                var finger=vehicle.InverseTransformPoint(right.position);
                Shot("index-extended",finger+new Vector3(-.13f,.16f,-.15f),finger,44);
                SeatedRig.PoseGlove(rightSkin,.85f,1);yield return null;
                Shot("index-curled",finger+new Vector3(-.13f,.16f,-.15f),finger,44);
                foreach(var skin in new[]{leftSkin,rightSkin})
                {
                    var mesh=skin.sharedMesh;
                    Check(mesh.blendShapeCount==2 && mesh.GetBlendShapeName(0)=="Grip" && mesh.GetBlendShapeName(1)=="Trigger",
                        skin.name+" has independent grip and trigger poses");
                    var baked=new Mesh();
                    SeatedRig.PoseGlove(skin,0,0);skin.BakeMesh(baked);var open=baked.vertices;
                    SeatedRig.PoseGlove(skin,1,0);skin.BakeMesh(baked);var grip=baked.vertices;
                    SeatedRig.PoseGlove(skin,0,1);skin.BakeMesh(baked);var trigger=baked.vertices;
                    int gripOnly=0,indexOnly=0,overlap=0;
                    for(int i=0;i<open.Length;i++){
                        bool g=Vector3.Distance(open[i],grip[i])>.01f,t=Vector3.Distance(open[i],trigger[i])>.01f;
                        if(g&&t)overlap++;else if(g)gripOnly++;else if(t)indexOnly++;
                    }
                    Check(gripOnly>100 && indexOnly>60 && overlap==0,skin.name+" visibly curls separate fingers by over one centimetre");
                    Destroy(baked);
                }
            }
            finally
            {
                left.gameObject.SetActive(false);right.gameObject.SetActive(false);seat.enabled=true;
                RenderSettings.ambientMode=mode;RenderSettings.ambientLight=ambient;
                fill.enabled=false;Destroy(fill.gameObject);Destroy(camera.gameObject);
            }
        }
    }
}
