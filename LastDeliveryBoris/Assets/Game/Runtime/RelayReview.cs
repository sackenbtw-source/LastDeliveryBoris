using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

namespace Boris
{
    public sealed partial class DeliveryGame
    {
        static readonly float[] RelayViews={920,1127,1208,1352,1386,1408,1448,1499,1533,1744,1946,1994,2024};
        static void CaptureCamera(Camera camera,string root,string name,string folder="relay-review")
        {
            // Read the rendered camera, including when Windows has hidden the player window.
            string dir=Path.Combine(root,folder);Directory.CreateDirectory(dir);
            var target=RenderTexture.GetTemporary(1280,720,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,2);
            var active=RenderTexture.active;var previous=camera.targetTexture;float aspect=camera.aspect;
            var pixels=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try{
                camera.targetTexture=target;camera.aspect=16f/9;camera.Render();RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,1280,720),0,0);pixels.Apply();
                File.WriteAllBytes(Path.Combine(dir,name+".png"),pixels.EncodeToPNG());
            }
            finally{camera.targetTexture=previous;camera.aspect=aspect;RenderTexture.active=active;RenderTexture.ReleaseTemporary(target);Destroy(pixels);}
        }
        void PhotographRelay(string root,bool powered)
        {
            float z=2030;Vector3 origin=AlaskaWorld.Point(z);
            var camera=new GameObject("Relay inspection camera").AddComponent<Camera>();camera.CopyFrom(view);camera.enabled=false;
            void Shot(string name,Vector3 pos,Vector3 target,float fov=65)
            {
                camera.transform.position=pos;camera.transform.LookAt(target);camera.fieldOfView=fov;CaptureCamera(camera,root,name);
            }
            Vector3 foot=GameObject.Find("Beacon housing").transform.position-Vector3.up*18.12f;
            Shot(powered?"mast-live":"mast-off",view.transform.position,foot+Vector3.up*15,42);
            Shot(powered?"beacon-live":"beacon-off",foot+new Vector3(3,13,-15),foot+Vector3.up*16.7f,34);
            if(powered){
                var oldAmbient=RenderSettings.ambientMode;var oldLight=RenderSettings.ambientLight;bool oldFog=RenderSettings.fog;
                var sun=new GameObject("Temporary relay inspection daylight").AddComponent<Light>();sun.type=LightType.Directional;
                sun.transform.rotation=Quaternion.Euler(46,-33,0);sun.intensity=.95f;
                RenderSettings.fog=false;RenderSettings.ambientMode=AmbientMode.Flat;RenderSettings.ambientLight=new Color(.46f,.48f,.51f);
                camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.26f,.32f,.39f);
                Shot("station-front",origin+new Vector3(12,7,-20),origin+new Vector3(-5,4,8));
                Shot("station-rear",origin+new Vector3(-28,8,27),origin+new Vector3(-5,3,11));
                Shot("shelter-door",origin+new Vector3(-2,2.2f,-1),origin+new Vector3(-7.2f,1.65f,2.3f));
                Shot("mast-foundations",foot+new Vector3(-5,1.6f,-6),foot+Vector3.up*1.5f);
                Shot("mast-dish",foot+new Vector3(5,12,-9),foot+Vector3.up*11.7f);
                Shot("crossing-above",AlaskaWorld.Point(1416,18)+Vector3.up*10,AlaskaWorld.Point(1445),64);
                Shot("crossing-below",AlaskaWorld.Point(1444,-14)-Vector3.up*7,AlaskaWorld.Point(1452)-Vector3.up*1.8f);
                Shot("rock-cut",AlaskaWorld.Point(1514,6)+Vector3.up*7,AlaskaWorld.Point(1540)+Vector3.up*2);
                var box=freight.Cargo.position;
                Shot("battery-front",box+new Vector3(1.2f,.65f,-1.55f),box,48);
                Shot("battery-back",box+new Vector3(-1.25f,.38f,1.5f),box,48);
                sun.enabled=false;Destroy(sun.gameObject);RenderSettings.ambientMode=oldAmbient;RenderSettings.ambientLight=oldLight;RenderSettings.fog=oldFog;
            }
            Destroy(camera.gameObject);
        }
    }
}
