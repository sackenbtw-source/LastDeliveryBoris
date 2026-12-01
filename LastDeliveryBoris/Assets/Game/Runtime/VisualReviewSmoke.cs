using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Boris
{
    public sealed partial class DeliveryGame
    {
        IEnumerator DaylightRouteShots(Camera camera,string root)
        {
            RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.38f,.4f,.43f);
            var sunlight=new GameObject("Temporary route inspection light").AddComponent<Light>();sunlight.type=LightType.Directional;sunlight.intensity=1;sunlight.transform.rotation=Quaternion.Euler(40,-35,0);sunlight.shadows=LightShadows.Hard;
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.25f,.31f,.38f);
            foreach(float z in new[]{0f,110,330,468,565,620,694,803,880})
            {
                yield return ArtShot(camera,root,$"daylight-{z:0000}",AlaskaWorld.Point(z-19,z==330?-10:18)+Vector3.up*9,AlaskaWorld.Point(z)+Vector3.up*.8f,65);
            }
            yield return ArtShot(camera,root,"daylight-door",new Vector3(-2.8f,2.4f,.2f),new Vector3(-6.4f,1.8f,2.3f),50);
            yield return ArtShot(camera,root,"daylight-sign-side",new Vector3(-1.4f,1.1f,.9f),new Vector3(-4.6f,1.05f,2.3f),55);
            Destroy(sunlight.gameObject);
        }
        IEnumerator CabinDetailShots(Camera camera,string root)
        {
            Warp(0);ResetLeg();power=true;UpdatePresentation(0);hud.HideAll();
            RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.5f,.5f,.5f);
            var fill=new GameObject("Cabin inspection daylight").AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=.8f;fill.transform.rotation=Quaternion.Euler(35,-20,0);
            yield return ArtShot(camera,root,"cabin-left-floor",vehicle.TransformPoint(new Vector3(.3f,1.40f,-.48f)),vehicle.TransformPoint(new Vector3(-.55f,.65f,.05f)),76);
            yield return ArtShot(camera,root,"cabin-right-floor",vehicle.TransformPoint(new Vector3(-.3f,1.40f,-.48f)),vehicle.TransformPoint(new Vector3(.55f,.65f,.05f)),76);
            yield return ArtShot(camera,root,"cabin-console-low",vehicle.TransformPoint(new Vector3(0,.62f,-.15f)),vehicle.TransformPoint(new Vector3(0,.80f,.6f)),90);
            yield return ArtShot(camera,root,"cabin-thermos",vehicle.TransformPoint(new Vector3(-.55f,1.35f,-.34f)),vehicle.TransformPoint(new Vector3(-.85f,1.14f,.1f)),45);
            yield return ArtShot(camera,root,"cabin-radio",vehicle.TransformPoint(new Vector3(.42f,1.35f,-.40f)),vehicle.TransformPoint(new Vector3(.87f,1.10f,.1f)),50);
            freight.Toggle(true,true);phase=Phase.Active;CraneTo(4,.66f+FreightRig.AttachOffset);
            yield return ArtShot(camera,root,"crane-contact",vehicle.TransformPoint(new Vector3(5.3f,1.8f,1)),vehicle.TransformPoint(new Vector3(4,1.1f,2.3f)),50);
            CraneTo(FreightRig.TravelLimit,2.5f);
            yield return ArtShot(camera,root,"crane-right-limit",vehicle.TransformPoint(new Vector3(4.95f,3.8f,1.3f)),vehicle.TransformPoint(new Vector3(4.15f,3.35f,2.3f)),55);
            CraneTo(-FreightRig.TravelLimit,2.5f);
            yield return ArtShot(camera,root,"crane-left-limit",vehicle.TransformPoint(new Vector3(-4.95f,3.8f,1.3f)),vehicle.TransformPoint(new Vector3(-4.15f,3.35f,2.3f)),55);
            phase=Phase.Paused;
            Destroy(fill.gameObject);
        }
        IEnumerator ModelReviewShots(string root)
        {
            reviewCapture=true;view.enabled=false;vehicle.gameObject.SetActive(false);AlaskaWorld.Scenery.gameObject.SetActive(false);
            RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.5f,.5f,.5f);
            var camera=new GameObject("Model inspection camera").AddComponent<Camera>();camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.19f,.22f,.26f);camera.orthographic=true;camera.nearClipPlane=.01f;camera.farClipPlane=100;
            var key=new GameObject("Inspection key").AddComponent<Light>();key.type=LightType.Directional;key.intensity=1.2f;
            var fill=new GameObject("Inspection fill").AddComponent<Light>();fill.type=LightType.Directional;fill.intensity=.3f;fill.transform.rotation=Quaternion.Euler(-32,135,0);
            var rt=new RenderTexture(640,640,24);camera.targetTexture=rt;
            string folder=Path.Combine(root,"model-review");Directory.CreateDirectory(folder);
            Vector3[] directions={Vector3.back,Vector3.right,Vector3.forward,Vector3.left,Vector3.up,Vector3.down,new Vector3(1,.55f,-1),new Vector3(-1,-.4f,1)};
            string[] angles={"front","right","back","left","top","bottom","upper","lower"};
            foreach(string name in new[]{"CabinShell","Cargo","Pallet","CraneFrame","Thermos","DepotOffice","Store","Spruce","FuelDrum","LogStack","LooseLog","Stump","WallLamp","Trailer","RockA","RockB","RockC","LeverPedestal","CraneTrolley","MagnetHead"})
            {
                var prefab=Resources.Load<GameObject>("Art/"+name);Check(prefab!=null,"inspection model exists: "+name);if(prefab==null)continue;
                var model=Instantiate(prefab,new Vector3(0,-1000,0),Quaternion.identity);
                var renderers=model.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var renderer in renderers)bounds.Encapsulate(renderer.bounds);
                for(int i=0;i<directions.Length;i++)
                {
                    var d=directions[i].normalized;camera.transform.position=bounds.center+d*bounds.size.magnitude*2;
                    camera.transform.rotation=Quaternion.LookRotation(-d,Mathf.Abs(d.y)>.99f?Vector3.forward:Vector3.up);
                    float ext=0;for(int c=0;c<8;c++){var p=bounds.center+Vector3.Scale(bounds.extents,new Vector3((c&1)==0?-1:1,(c&2)==0?-1:1,(c&4)==0?-1:1));var q=camera.transform.InverseTransformPoint(p);ext=Mathf.Max(ext,Mathf.Abs(q.x),Mathf.Abs(q.y));}
                    camera.orthographicSize=ext*1.15f;key.transform.rotation=camera.transform.rotation*Quaternion.Euler(18,-25,0);
                    yield return null;camera.Render();RenderTexture.active=rt;var image=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);image.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);image.Apply();File.WriteAllBytes(Path.Combine(folder,name+"-"+angles[i]+".png"),image.EncodeToPNG());Destroy(image);RenderTexture.active=null;
                }
                Destroy(model);yield return null;
            }
            camera.targetTexture=null;rt.Release();Destroy(rt);Destroy(camera.gameObject);Destroy(key.gameObject);Destroy(fill.gameObject);
        }
    }
}
