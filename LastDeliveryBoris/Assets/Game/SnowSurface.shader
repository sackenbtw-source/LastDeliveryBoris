Shader "Boris/SnowSurface"
{
    Properties {_Color("Snow colour",Color)=(.69,.77,.8,1) _Road("Road tracks",Range(0,1))=0 _MainTex("UV reference",2D)="white" {}}
    SubShader
    {
        Tags {"RenderType"="Opaque"} LOD 200
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        struct Input {float3 worldPos;float2 uv_MainTex;};
        float4 _Color;float _Road;
        float hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
        float noise(float2 p){float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);}
        void surf(Input i,inout SurfaceOutputStandard o)
        {
            float n=noise(i.worldPos.xz*float2(.35,1.3));float track=min(abs(i.uv_MainTex.x-.4),abs(i.uv_MainTex.x-.6));
            float grooves=1-smoothstep(.025,.052,track);float variation=lerp(.90,1.05,n)-grooves*.12*_Road;
            o.Albedo=_Color.rgb*variation;o.Metallic=0;o.Smoothness=lerp(.10,.22,_Road);
        }
        ENDCG
    }
    Fallback "Standard"
}
