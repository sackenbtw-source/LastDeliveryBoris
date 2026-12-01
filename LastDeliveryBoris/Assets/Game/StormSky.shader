Shader "Boris/StormSky"
{
 Properties { _Noise("Clouds",2D)="gray" {} _Air("Ground haze",Color)=(.14,.18,.22,1) _Storm("Wind",Float)=.4 _Travel("Cloud drift",Float)=0
    _Top("Clear zenith",Color)=(.002,.005,.012,1) _Horizon("Clear horizon",Color)=(.012,.019,.031,1) _Onset("Storm transition",Float)=0 }
 SubShader { Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
  Cull Off ZWrite Off Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   sampler2D _Noise;float4 _Air,_Top,_Horizon;float _Storm,_Travel,_Onset;
   struct Input {float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Vary {float4 pos:SV_POSITION;float3 dir:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
   Vary vert(Input v){Vary o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.pos=UnityObjectToClipPos(v.vertex);o.dir=v.vertex.xyz;return o;}
   fixed4 frag(Vary i):SV_Target {
    float3 d=normalize(i.dir);
    float2 uv=d.xz/(max(d.y,0)+.17)*.24+float2(-_Travel*.00018,.12);
    float cloud=tex2D(_Noise,uv*float2(.74,1.3)).r*.75+tex2D(_Noise,uv*2.8+.35).r*.25;
    float zenith=smoothstep(-.012,.62,d.y);
    float3 clear=lerp(_Horizon.rgb,_Top.rgb,pow(saturate(d.y),.45));
    float3 storm=_Air.rgb*lerp(1,.34+cloud*.48,zenith)+float3(.010,.015,.022)*cloud*zenith*_Storm;
    return float4(lerp(clear,storm,_Onset),1);
   }
   ENDCG
  }
 }
}
