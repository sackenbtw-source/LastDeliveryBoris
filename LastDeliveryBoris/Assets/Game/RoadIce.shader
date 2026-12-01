Shader "Boris/RoadIce"
{
 Properties { _Color("Glaze",Color)=(.34,.45,.50,1) }
 SubShader { Tags { "Queue"="Geometry+4" "RenderType"="Opaque" }
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows
  #pragma target 3.0
  fixed4 _Color;
  struct Input { float3 worldPos; };
  float hash(float2 p){return frac(sin(dot(p,float2(41.7,289.1)))*4375.49);}
  float noise(float2 p){
    float2 i=floor(p),u=frac(p);u=u*u*(3-2*u);
    return lerp(lerp(hash(i),hash(i+float2(1,0)),u.x),lerp(hash(i+float2(0,1)),hash(i+1),u.x),u.y);
  }
  void surf(Input IN,inout SurfaceOutputStandard o){
    float2 p=IN.worldPos.xz;
    float frost=noise(p*float2(.75,.16))*.60+noise(p*float2(2.6,.6))*.40;
    float vein=abs(frac(p.x*.42+p.y*.23+noise(p*.67)*.36)-.5);
    float seam=(1-smoothstep(.002,.021,vein))*smoothstep(.42,.70,frost);
    o.Albedo=_Color.rgb*(.58+frost*.41)+seam*.16;
    o.Smoothness=.83-frost*.24;o.Metallic=.16;
  }
  ENDCG
 }
 Fallback "Standard"
}
