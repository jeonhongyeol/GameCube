Shader "Taltalk/StageLandscape"
{
    Properties
    {
        _Sky ("Sky", Float) = 0
        _Horizon ("Horizon", Color) = (.72,.82,.76,1)
        _Night ("Night", Float) = 0
        [HideInInspector] _GroundShadow ("Ground shadows", Float) = 0
        [HideInInspector] _SrcBlend ("Source blend", Float) = 1
        [HideInInspector] _DstBlend ("Destination blend", Float) = 0
        [HideInInspector] _DepthWrite ("Depth write", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Blend [_SrcBlend] [_DstBlend], One OneMinusSrcAlpha
            ZWrite [_DepthWrite]
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            half _Sky;
            half _Night;
            half _GroundShadow;
            fixed4 _Horizon;
            struct Input { float4 vertex : POSITION; half3 normal : NORMAL; fixed4 color : COLOR; };
            struct Surface
            {
                float4 position : SV_POSITION;
                half3 normal : TEXCOORD0;
                float3 local : TEXCOORD1;
                fixed3 tint : TEXCOORD2;
            };
            Surface vert(Input input)
            {
                Surface output;
                output.position = UnityObjectToClipPos(input.vertex);
                output.normal = UnityObjectToWorldNormal(input.normal);
                output.local = input.vertex.xyz;
                output.tint = input.color.rgb;
                return output;
            }
            fixed4 frag(Surface input) : SV_Target
            {
                if (_Sky > .5) return fixed4(input.tint,1);
                if (_GroundShadow > .5) return fixed4(.12,.12,.07,input.tint.r);
                half3 n = normalize(input.normal);
                half light = .61 + .39 * saturate(dot(n, half3(-.34,.84,-.42)));
                half rim = .07 * saturate(dot(n,half3(.63,.25,.42)));
                half flecks = sin(16 * input.local.x + 2.4 * sin(16 * input.local.z + 1.7 * input.local.y));
                half variation = 1 + .023 * flecks;
                half3 surface = input.tint * (light + rim) * variation;
                if (_Night > .5)
                {
                    float2 lamp = input.local.xz - float2(-5.6, 12.6);
                    half pool = saturate(1 - dot(lamp,lamp) * .135);
                    surface += half3(.095,.054,.012) * pool * pool;
                }
                half haze = .42 * smoothstep(5, 47, input.local.z);
                return fixed4(lerp(surface, _Horizon.rgb, haze), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
