Shader "Boris/PreserveGlass" {
 SubShader { Tags {"Queue"="Transparent" "RenderType"="Transparent"}
  Pass { Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Back
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   struct A {float4 vertex:POSITION;float3 normal:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct V {float4 pos:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
   V vert(A v){V o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
     o.pos=UnityObjectToClipPos(v.vertex);o.world=mul(unity_ObjectToWorld,v.vertex).xyz;o.normal=UnityObjectToWorldNormal(v.normal);return o;}
   half4 frag(V i):SV_Target{UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
     float3 n=normalize(i.normal),v=normalize(UnityWorldSpaceViewDir(i.world));
     float edge=pow(1-saturate(dot(n,v)),2.8);
     float3 refl=reflect(-v,n);
     float window=pow(saturate(dot(refl,normalize(float3(.45,.23,-.83)))),19);
     float lamp=pow(saturate(dot(refl,normalize(float3(.74,.52,.32)))),38);
     return half4(lerp(float3(.39,.55,.49),float3(1,.93,.73),saturate(window+lamp)),
         saturate(.036+.35*edge+.50*window+.62*lamp));}
   ENDCG
  }
 }
}
