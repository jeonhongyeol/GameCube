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
                half facingLight = saturate(dot(n, half3(-.37,.83,-.42)));
                half rim = .08 * saturate(dot(n, half3(.63,.25,.42)));
                // Broad patches read as grass or painted wood without flickering as the camera moves.
                half patch = sin(input.local.x * .8 + input.local.z * .54) *
                    sin(input.local.z * 1.32 - input.local.x * .25 + input.local.y);
                half3 ambient = lerp(half3(.61,.65,.67), half3(.55,.62,.73), _Night);
                half3 sunlight = lerp(half3(.52,.46,.36), half3(.46,.44,.39), _Night);
                half3 surface = input.tint * (ambient + sunlight * facingLight + rim);
                surface *= 1 + .055 * patch * (.3 + .7 * saturate(n.y));
                if (_Night > .5)
                {
                    float3 arch = input.local - float3(-5.6,-.02,12.62);
                    float3 cottage = input.local - float3(8.25,-1.11,14.05);
                    half glow = saturate(1 - dot(arch,arch) * .062);
                    half window = saturate(1 - dot(cottage,cottage) * .14);
                    surface += half3(.28,.155,.041) * (glow * glow + .62 * window * window);
                }
                half haze = .42 * smoothstep(5, 47, input.local.z);
                return fixed4(lerp(surface, _Horizon.rgb, haze), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
