Shader "Boris/TeaSteam"{
 SubShader {Tags{"Queue"="Transparent+26" "RenderType"="Transparent"} Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
 Pass {CGPROGRAM
 #pragma vertex vert
 #pragma fragment frag
 #pragma multi_compile_instancing
 #include "UnityCG.cginc"
 struct A{float4 v:POSITION;float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID};
 struct V{float4 p:SV_POSITION;float2 uv:TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO};
 V vert(A v){V o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.p=UnityObjectToClipPos(v.v);o.uv=v.uv;return o;}
 fixed4 frag(V i):SV_Target{float h=i.uv.y,t=_Time.y;float x=i.uv.x-.5-(sin(10*h-t*2.7)*.09+sin(h*8.4+t*1.6)*.12)*h;
 float w=.035+h*.16;float a=exp(-x*x/(w*w))*smoothstep(0,.1,h)*(1-smoothstep(.22,1,h))*(.60+.25*sin(14*h-t*2));
 return float4(.91,.855,.72,.28*a);}
 ENDCG}}
}
