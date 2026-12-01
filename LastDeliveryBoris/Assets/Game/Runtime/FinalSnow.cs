using UnityEngine;
using UnityEngine.Rendering;

namespace Boris
{
    // Both eyes see the same world-space crystals. The mesh contains distribution seeds,
    // so driving through the shower never requires spawning or sorting individual objects.
    public sealed class FinalSnow
    {
        readonly Transform cab;
        readonly GameObject field;
        readonly Mesh mesh;
        readonly MeshRenderer renderer;
        readonly Color clearColor;
        readonly float clearDensity;
        readonly MaterialPropertyBlock props=new();
        readonly Material clearSky,stormSky;
        readonly AudioSource windAudio;
        float time, travel;
        Transform cups;
        Transform room;
        internal float WeatherTime=>time;
        internal float Intensity {get;private set;}
        public void SetRoom(Transform interior)=>room=interior;
        public FinalSnow(Transform vehicle)
        {
            cab=vehicle;clearColor=RenderSettings.fogColor;clearDensity=RenderSettings.fogDensity;clearSky=RenderSettings.skybox;
            stormSky=new Material(Resources.Load<Material>("Art/PolarSky"));
            if(clearSky && clearSky.HasProperty("_Top") && clearSky.HasProperty("_Horizon")){
                stormSky.SetColor("_Top",clearSky.GetColor("_Top"));stormSky.SetColor("_Horizon",clearSky.GetColor("_Horizon"));
            }
            field=new GameObject("Blowing snow outside capsule");field.transform.SetParent(cab,false);
            mesh=new Mesh{name="Windborne snow and surface spindrift"};
            const int count=8700;
            var vertices=new Vector3[count*4];var uv=new Vector2[count*4];var variation=new Vector2[count*4];
            var triangles=new int[count*6];var rng=new System.Random(4423);
            Vector2[] corners={new(-1,-1),new(-1,1),new(1,1),new(1,-1)};
            for(int i=0;i<count;i++){
                var seed=new Vector3((float)rng.NextDouble(),(float)rng.NextDouble(),(float)rng.NextDouble());
                var kind=new Vector2((float)rng.NextDouble(),i<8200?0:i<8550?1:2);
                for(int j=0;j<4;j++){int k=i*4+j;vertices[k]=seed;uv[k]=corners[j];variation[k]=kind;}
                int n=i*6,v=i*4;triangles[n]=v;triangles[n+1]=v+1;triangles[n+2]=v+2;
                triangles[n+3]=v;triangles[n+4]=v+2;triangles[n+5]=v+3;
            }
            mesh.vertices=vertices;mesh.uv=uv;mesh.uv2=variation;mesh.triangles=triangles;mesh.bounds=new Bounds(Vector3.zero,Vector3.one*180);
            mesh.UploadMeshData(true);field.AddComponent<MeshFilter>().sharedMesh=mesh;
            renderer=field.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=Resources.Load<Material>("Art/WindSnow");
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;renderer.lightProbeUsage=LightProbeUsage.Off;
            windAudio=field.AddComponent<AudioSource>();windAudio.loop=true;windAudio.playOnAwake=false;
            windAudio.clip=Resources.Load<AudioClip>("Audio/Winter/Whiteout");windAudio.volume=0;windAudio.dopplerLevel=0;
            field.SetActive(false);var rotor=GameObject.Find("Anemometer rotor");if(rotor)cups=rotor.transform;
        }
        public void Reset(){time=travel=Intensity=0;if(field)field.SetActive(false);Shader.SetGlobalFloat("_BorisCabOnSnow",0);RenderSettings.skybox=clearSky;RenderSettings.fogColor=clearColor;RenderSettings.fogDensity=clearDensity;}
        public void Dispose(){Reset();Object.Destroy(mesh);Object.Destroy(stormSky);}
        public void Update(bool enabled,Vector2 position,bool headlights,float dt,float effectsGain=1)
        {
            if(!enabled)return;
            if(!field.activeSelf){field.SetActive(true);RenderSettings.skybox=stormSky;windAudio.Play();}
            time+=dt;float onset=Mathf.SmoothStep(0,1,time/26f);
            float wind=FinalRoad.VisibilityLoad(position.y,time)*onset;travel+=dt*(2.1f+6.6f*wind);
            Intensity=wind;
            windAudio.volume=(.06f+.46f*wind*wind)*onset*effectsGain*(room?.38f:1f);windAudio.pitch=.90f+.13f*wind;
            if(cups)cups.localRotation=Quaternion.Euler(0,travel*29,0);
            RenderSettings.fogColor=Color.Lerp(clearColor,new Color(.17f,.22f,.26f),wind*.87f);
            RenderSettings.fogDensity=Mathf.Lerp(clearDensity,.033f,wind);
            stormSky.SetColor("_Air",RenderSettings.fogColor);
            stormSky.SetFloat("_Storm",wind);stormSky.SetFloat("_Travel",travel);
            stormSky.SetFloat("_Onset",onset);props.SetFloat("_Onset",onset);
            props.SetMatrix("_CabInverse",cab.worldToLocalMatrix);
            props.SetFloat("_RoomActive",room?1:0);
            if(room)props.SetMatrix("_RoomInverse",room.worldToLocalMatrix);
            Shader.SetGlobalFloat("_BorisCabOnSnow",1);Shader.SetGlobalMatrix("_BorisCabInverse",cab.worldToLocalMatrix);
            props.SetVector("_Centre",cab.position);
            props.SetVector("_Weather",new Vector4(time,travel,wind,headlights?1:0));
            props.SetVector("_Grade",new Vector4(AlaskaWorld.GroundY(position.x+1,position.y)-AlaskaWorld.GroundY(position.x,position.y),
                AlaskaWorld.GroundY(position.x,position.y+1)-AlaskaWorld.GroundY(position.x,position.y),0,0));
            renderer.SetPropertyBlock(props);
        }
    }
}
