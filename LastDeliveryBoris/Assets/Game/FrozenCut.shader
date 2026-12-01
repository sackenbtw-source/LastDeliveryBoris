Shader "Boris/FrozenCut"
{
    Properties { _Color ("Shale", Color) = (.27,.31,.33,1) _Snow ("Drift", Color) = (.70,.77,.80,1) }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        struct Input { float3 worldPos; float3 worldNormal; };
        fixed4 _Color,_Snow;
        float hash(float2 p) { p=frac(p*float2(.1031,.11369)); p+=dot(p,p.yx+19.19); return frac((p.x+p.y)*p.x); }
        float field(float2 p) {
            float2 a=floor(p),b=frac(p); b=b*b*(3-2*b);
            return lerp(lerp(hash(a),hash(a+float2(1,0)),b.x),lerp(hash(a+float2(0,1)),hash(a+1),b.x),b.y);
        }
        void surf(Input i,inout SurfaceOutputStandard o) {
            float3 p=i.worldPos, n=normalize(i.worldNormal);
            float broad=field(p.xz*.074+p.y*.037), facets=field(float2(p.x*.51+p.z*.27,p.y*.8));
            float layer=.5+.5*sin(p.y*3.1+p.x*.081+p.z*.045+2.8*broad);
            float cover=smoothstep(.48,.84,n.y+(broad-.5)*.29);
            o.Albedo=lerp(_Color.rgb*(.72+.3*broad+.15*facets+.16*layer),_Snow.rgb*(.9+.12*broad),cover);
            o.Metallic=0;o.Smoothness=lerp(.16,.09,cover);
        }
        ENDCG
    }
    Fallback "Standard"
}
