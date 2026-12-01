Shader "Boris/StationTimber"{
 Properties{_Color("Stain",Color)=(.60,.45,.29,1) _Grain("Board grain",2D)="gray"{}}
 SubShader {Tags{"RenderType"="Opaque"}
 CGPROGRAM
 #pragma surface surf Standard fullforwardshadows
 #pragma target 3.0
 sampler2D _Grain;fixed4 _Color;
 struct Input{float3 worldPos;float3 worldNormal;};
 void surf(Input i,inout SurfaceOutputStandard o){
   float3 p=i.worldPos;float2 b=abs(i.worldNormal.y)>.58?p.xz:float2(p.y,p.x*.8+p.z);
   float n=tex2D(_Grain,b*float2(.7,3.8)).r;
   float fiber=tex2D(_Grain,float2(b.x*.9,b.y*20+n*.72)).r;
   float annual=.5+.5*sin(b.y*182+n*10+.4*sin(b.x*5));float streak=smoothstep(.70,.98,annual)*fiber;
   o.Albedo=_Color.rgb*(.85+.22*n+.12*fiber-.13*streak);o.Smoothness=.23+fiber*.10;
 }
 ENDCG}
 Fallback "Standard"
}
