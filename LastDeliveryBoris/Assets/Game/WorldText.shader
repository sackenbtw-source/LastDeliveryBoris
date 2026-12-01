Shader "Boris/WorldText"
{
 Properties { _MainTex("Font atlas",2D)="white" {} _Color("Paint",Color)=(1,1,1,1) _Cutoff("Cutoff",Range(0,1))=.35 }
 SubShader
 {
  Tags {"Queue"="AlphaTest+10" "RenderType"="TransparentCutout"}
  Cull Off Offset -1,-1
  CGPROGRAM
  #pragma surface surf Lambert alphatest:_Cutoff fullforwardshadows addshadow vertex:vert
  #pragma target 3.0
  sampler2D _MainTex;fixed4 _Color;
  struct Input {float2 uv_MainTex;float4 color:COLOR;};
  void vert(inout appdata_full v){v.normal=float3(0,0,-1);}
  void surf(Input IN,inout SurfaceOutput o)
  {
   o.Albedo=IN.color.rgb*_Color.rgb;
   o.Alpha=tex2D(_MainTex,IN.uv_MainTex).a*IN.color.a*_Color.a;
   o.Emission=0;
  }
  ENDCG
 }
 Fallback "Transparent/Cutout/Diffuse"
}
