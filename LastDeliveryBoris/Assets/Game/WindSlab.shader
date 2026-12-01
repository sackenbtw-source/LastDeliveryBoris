Shader "Boris/WindSlab"
{
 Properties { _Color("Wind packed snow",Color)=(.68,.74,.78,1) }
 SubShader { Tags { "RenderType"="Opaque" }
  CGPROGRAM
  #pragma target 3.0
  #pragma surface surf Standard fullforwardshadows
  fixed4 _Color;float4x4 _BorisCabInverse;float _BorisCabOnSnow;
  struct Input { float3 worldPos; };
  void surf(Input i,inout SurfaceOutputStandard o){
    if(_BorisCabOnSnow>.5){
      float3 cab=mul(_BorisCabInverse,float4(i.worldPos,1)).xyz;
      clip(max(max(abs(cab.x)-1.085,abs(cab.z+.13)-1.50),max(-cab.y,cab.y-2.6)));
    }
    float2 p=i.worldPos.xz;
    float ripple=sin(p.x*3.1-p.y*1.7+.65*sin(p.y*.59)+1.2*sin(p.x*.43+p.y*.19));
    o.Albedo=_Color.rgb*(.94+.045*ripple+.014*sin(p.x*10-p.y*5));o.Smoothness=.22+.055*ripple;
  }
  ENDCG
 }
 Fallback "Standard"
}
