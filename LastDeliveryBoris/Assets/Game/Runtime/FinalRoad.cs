using UnityEngine;

namespace Boris
{
    public static class FinalRoad
    {
        public const float DepartureWindow=540;
        // Survey offsets in metres, relative to the main winter road. The bypass doubles back
        // between two gravel islands before rejoining the old timber causeway.
        static readonly Vector2[] bypass={new(2490,0),new(2549,27),new(2570,28),new(2601,16),new(2636,29),
            new(2661,28),new(2696,14),new(2738,26),new(2759,25),new(2820,0)};
        public static float Bypass(float z)
        {
            if(z<=2490 || z>=2820)return 0;
            for(int i=1;i<bypass.Length;i++)if(z<=bypass[i].x)
                return Mathf.SmoothStep(bypass[i-1].y,bypass[i].y,Mathf.InverseLerp(bypass[i-1].x,bypass[i].x,z));
            return 0;
        }
        public struct Drift
        {
            public readonly float z,offset,width,length,height,skew;
            public Drift(float z,float offset,float width,float length,float height,float skew)
            {this.z=z;this.offset=offset;this.width=width;this.length=length;this.height=height;this.skew=skew;}
            public float Depth(float x,float north)
            {
                float dz=(north-z)/length;
                float dx=(x-AlaskaWorld.X(north)-offset-skew*dz)/width;
                float core=Mathf.Max(0,1-dx*dx-dz*dz);
                return height*core*core;
            }
        }
        public static readonly Drift[] Drifts={
            new(2198,4.0f,5.5f,15,.88f,2),new(2228,-4.1f,5.7f,17,.94f,-2),
            new(2410,4.4f,5.3f,18,.72f,2.4f),new(2605,7.6f,6.0f,22,1.05f,-1.7f),
            new(2666,17.4f,6.8f,23,1.30f,2.5f),new(2860,-4,6,17,.96f,-2.2f),
            new(3006,4.4f,6.2f,16,1.12f,2.6f),new(3130,-3.9f,5.3f,16,.91f,1.8f)};
        public static float SnowDepth(Vector2 p)
        {
            if(p.y<2150 || p.y>3160)return 0;
            foreach(var d in Drifts)if(Mathf.Abs(p.y-d.z)<d.length)return d.Depth(p.x,p.y);
            return 0;
        }
        public static float Window(float z,float from,float to,float fade)=>
            Mathf.SmoothStep(0,1,Mathf.InverseLerp(from,from+fade,z))*Mathf.SmoothStep(0,1,Mathf.InverseLerp(to,to-fade,z));
        public static float Corduroy(float z)
        {
            return Window(z,2520,2780,12)*(.035f+.965f*Mathf.Max(Window(z,2541,2571,4),
                Mathf.Max(Window(z,2614,2644,4),Window(z,2714,2752,5))));
        }
        public static float Ice(Vector2 p)
        {
            if(p.y<2876 || p.y>3028)return 0;
            float margin=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(3.4f,5.25f,Mathf.Abs(AlaskaWorld.LateralDistance(p))));
            return Window(p.y,2876,3028,13)*margin;
        }
        public static float VisibilityLoad(float z,float time)
        {
            float baseWind=Mathf.Lerp(.14f,.58f,Mathf.InverseLerp(2090,2460,z))+.29f*Window(z,2795,3165,45);
            return Mathf.Clamp01(baseWind+(.08f*Mathf.Sin(time*.33f)+.055f*Mathf.Sin(time*.71f+1))*
                Mathf.SmoothStep(0,1,Mathf.InverseLerp(2060,2200,z))-.24f*Mathf.InverseLerp(3160,3225,z));
        }
        public static float GlassDamage(Vector2 p,float speed,float dt)=>
            dt*Mathf.Max(0,Mathf.Abs(speed)-2.8f)*AlaskaWorld.Roughness(p)*1.45f;
    }
}
