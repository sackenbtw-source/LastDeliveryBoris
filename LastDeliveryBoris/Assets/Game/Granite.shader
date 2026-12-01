Shader "Boris/WeatheredGranite"
{
 Properties { _Color("Granite",Color)=(.26,.29,.30,1) _Snow("Snow",Color)=(.66,.73,.76,1) }
 SubShader
 {
  Tags {"RenderType"="Opaque"} LOD 200
  CGPROGRAM
  #pragma surface surf Standard fullforwardshadows vertex:vert
  #pragma target 3.0
  struct Input {float3 worldPos;float3 worldNormal;float height;};
  float4 _Color,_Snow;
  void vert(inout appdata_full v,out Input o){UNITY_INITIALIZE_OUTPUT(Input,o);o.height=v.vertex.y;}
  float hash(float3 p){return frac(sin(dot(p,float3(127.1,311.7,74.7)))*43758.5453);}
  float noise(float3 p){float3 a=floor(p),b=frac(p);b=b*b*(3-2*b);return lerp(lerp(lerp(hash(a),hash(a+float3(1,0,0)),b.x),lerp(hash(a+float3(0,1,0)),hash(a+float3(1,1,0)),b.x),b.y),lerp(lerp(hash(a+float3(0,0,1)),hash(a+float3(1,0,1)),b.x),lerp(hash(a+float3(0,1,1)),hash(a+1),b.x),b.y),b.z);}
  void surf(Input i,inout SurfaceOutputStandard o)
  {
   float3 p=mul(unity_WorldToObject,float4(i.worldPos,1)).xyz;
   float broad=noise(p*5.7),grain=noise(p*180);
   float snow=smoothstep(.50,.80,i.worldNormal.y+(broad-.5)*.24)*smoothstep(.23,.53,i.height);
   float3 stone=_Color.rgb*(.82+broad*.28+grain*.17);
   o.Albedo=lerp(stone,_Snow.rgb*(.94+grain*.08),snow);o.Smoothness=lerp(.16,.08,snow);o.Metallic=0;
  }
  ENDCG
 }
 Fallback "Standard"
}
