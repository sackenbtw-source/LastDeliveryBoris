Shader "Boris/WindSnow"
{
 Properties { _Noise("Blown powder",2D)="gray" {} }
 SubShader { Tags { "Queue"="Transparent+15" "RenderType"="Transparent" "DisableBatching"="True" }
  Pass {
   Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   float4x4 _CabInverse,_RoomInverse;float _RoomActive,_Onset;
   float4 _Centre, _Weather, _Grade;
   sampler2D _Noise;
   struct Input { float4 vertex:POSITION; float2 uv:TEXCOORD0; float2 kind:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
   struct Vary { float4 pos:SV_POSITION; float2 uv:TEXCOORD0; float4 info:TEXCOORD1; float3 local:TEXCOORD2; float3 room:TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
   Vary vert(Input v) {
    Vary o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_OUTPUT(Vary,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 seed=v.vertex.xyz;float s=v.kind.x, ground=saturate(v.kind.y),veil=step(1.5,v.kind.y);
    float3 span=float3(58,12,68);
    float3 advection=float3(_Weather.y*(.83+.24*s),-_Weather.x*(.72+s),_Weather.y*.29);
    float3 offset=(frac(seed+(advection-_Centre.xyz)/span)-.5)*span;
    offset.y+=2.8;
    float3 world=_Centre.xyz+offset;
    world.y=lerp(world.y,_Centre.y+dot(offset.xz,_Grade.xy)+.28+s*.49+veil*(1.1+s*1.6),ground);
    float3 right=normalize(UNITY_MATRIX_V[0].xyz),up=normalize(UNITY_MATRIX_V[1].xyz);
    float2 wind=float2(dot(right,float3(1,-.38,.29)),dot(up,float3(1,-.38,.29)));
    wind=normalize(wind+float2(.001,.001));
    float3 axis=wind.x*right+wind.y*up, across=-wind.y*right+wind.x*up;
    world+=lerp(axis*v.uv.x*(.019+.061*s)*(.7+_Weather.z)+across*v.uv.y*(.008+.015*s),
                float3(.97,.03,.24)*v.uv.x*(2.5+3*s+veil*3.2)+float3(0,1,0)*v.uv.y*(.28+.28*s+veil*.72),ground);
    o.local=mul(_CabInverse,float4(world,1)).xyz;
    o.room=mul(_RoomInverse,float4(world,1)).xyz;
    float range=length(offset.xz);
    float radius=saturate((29-range)*.21);
    float headlights=smoothstep(.35,3.8,o.local.z)*(1-smoothstep(.28,.65,abs(o.local.x)/(o.local.z+.001)))
         *(1-smoothstep(.18,.48,abs(o.local.y-2.7+.10*o.local.z)/(max(1,o.local.z))))*_Weather.w;
    radius*=lerp(1,smoothstep(7,15,range),veil);
    o.info=float4(v.kind.y,s,radius,saturate(headlights)*(1-smoothstep(18,34,range)));
    o.pos=UnityWorldToClipPos(world);o.uv=v.uv;return o;
   }
   fixed4 frag(Vary i):SV_Target {
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 p=i.local;
    float box=max(max(abs(p.x)-1.48,abs(p.z+.12)-1.97),max(-.35-p.y,p.y-2.92));
    float outside=smoothstep(.04,.44,box);
    if(_RoomActive>.5){float3 r=i.room;clip(max(max(abs(r.x)-2.27,abs(r.z+.14)-1.83),max(-r.y-.1,r.y-2.62)));}
    float2 uv=i.uv;float core=saturate(1-dot(uv,uv)); float fleck=core*core;
    float2 flow=uv*float2(.54,.42)+float2(i.info.y*8-_Weather.y*.016,i.info.y*6);
    float n=tex2D(_Noise,flow).r*.74+tex2D(_Noise,flow*2.7+.13).r*.26;
    float plume=smoothstep(.31,.67,n)*core*core;
    float opacity=lerp(fleck*.84,plume*lerp(.40,.16,step(1.5,i.info.x)),saturate(i.info.x));
    float arrival=smoothstep(i.info.y*.72,i.info.y*.72+.28,_Onset);
    float alpha=opacity*i.info.z*outside*(.12+.88*_Weather.z)*(.25+.75*i.info.w)*arrival;
    return fixed4(lerp(float3(.39,.54,.67),float3(.88,.90,.86),i.info.w),alpha);
   }
   ENDCG
  }
 }
}
