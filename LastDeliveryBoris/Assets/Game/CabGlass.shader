Shader "Boris/CabGlass" {
 Properties { _Noise("Condensation",2D)="gray" {} }
 SubShader {Tags {"Queue"="Transparent+25" "RenderType"="Transparent"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass { CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 sampler2D _Noise;
 struct App {float4 pos:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V {float4 pos:SV_POSITION;float3 n:TEXCOORD0;float3 w:TEXCOORD1;float2 uv:TEXCOORD2;UNITY_VERTEX_OUTPUT_STEREO};
 V vert(App a){V o;UNITY_SETUP_INSTANCE_ID(a);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.pos=UnityObjectToClipPos(a.pos);o.w=mul(unity_ObjectToWorld,a.pos).xyz;o.n=UnityObjectToWorldNormal(a.n);o.uv=a.uv;return o;}
 fixed4 frag(V i):SV_Target{
   UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
   float3 look=normalize(_WorldSpaceCameraPos-i.w),n=normalize(i.n);
   float grazing=pow(1-saturate(abs(dot(look,n))),2.4);
   float2 edge=min(i.uv,1-i.uv);float d=min(edge.x*1.8,edge.y);
   float grain=tex2D(_Noise,i.uv*float2(6,4)).r;
   float mist=1-smoothstep(.004,.042+grain*.035,d);
   float3 refl=reflect(-look,n);
   float sheen=pow(saturate(1-abs(refl.y-.28)*4.5),4)*(.16+.84*grazing);
   float a=.024+.14*grazing+.12*sheen+mist*(.11+.18*grain);
   return float4(lerp(float3(.29,.44,.47),float3(.74,.82,.83),mist*.68+sheen*.24),a);
 }
 ENDCG } }
}
