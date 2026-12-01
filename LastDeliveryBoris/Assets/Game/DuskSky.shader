Shader "Boris/DuskSky"
{
    Properties {_Top("Zenith",Color)=(.075,.12,.24,1) _Horizon("Horizon",Color)=(.30,.36,.46,1)}
    SubShader
    {
        Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
        Cull Off ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            struct appdata {float4 vertex:POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct v2f {float4 pos:SV_POSITION;float3 direction:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
            float4 _Top,_Horizon;
            v2f vert(appdata v){v2f o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.pos=UnityObjectToClipPos(v.vertex);o.direction=v.vertex.xyz;return o;}
            fixed4 frag(v2f i):SV_Target
            {
                float3 dir=normalize(i.direction);float t=pow(saturate(dir.y),.45);
                float3 col=lerp(_Horizon.rgb,_Top.rgb,t);
                return float4(col,1);
            }
            ENDCG
        }
    }
}
