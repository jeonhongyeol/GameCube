Shader "Taltalk/StageLandscape"
{
    Properties
    {
        _Sky ("Sky", Float) = 0
        _Horizon ("Horizon", Color) = (.72,.82,.76,1)
        _Night ("Night", Float) = 0
        _High ("Detail", Float) = 0
        _Outdoor ("Outdoor", Float) = 0
        _Ground ("Moss", 2D) = "white" {}
        _Environment ("Distant vista", 2D) = "gray" {}
        _Detail ("Microstructure", 2D) = "gray" {}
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
            #pragma target 3.0
            #pragma fragment frag
            #include "UnityCG.cginc"
            half _Sky;
            half _High, _Outdoor;
            sampler2D _Environment, _Ground, _Detail;
            half _Night;
            float _Daylight;
            half _GroundShadow;
            fixed4 _Horizon;
            struct Input { float4 vertex : POSITION; half3 normal : NORMAL; fixed4 color : COLOR; float3 wind : TEXCOORD0; };
            struct Surface
            {
                float4 position : SV_POSITION;
                half3 normal : TEXCOORD0;
                float3 local : TEXCOORD1;
                fixed3 tint : TEXCOORD2;
                half glow : TEXCOORD3;
            };
            Surface vert(Input input)
            {
                Surface output;
                float wave = _Daylight * input.wind.y + input.wind.z;
                input.vertex.x += input.wind.x * (.81 * sin(wave) + .19 * sin(wave * 2.13));
                output.glow = 1 + .16 * sin(_Daylight * 3.4 + input.vertex.x * .65);
                output.position = UnityObjectToClipPos(input.vertex);
                output.normal = UnityObjectToWorldNormal(input.normal);
                output.local = input.vertex.xyz;
                output.tint = input.color.rgb;
                return output;
            }
            fixed4 frag(Surface input) : SV_Target
            {
                if (_Sky > .5)
                {
                    float2 uv = float2(.5,.53) + input.local.xy / float2(79,47);
                    half3 backdrop = tex2D(_Environment,saturate(uv)).rgb;
                    return fixed4(lerp(backdrop,input.tint,.13),1);
                }
                if (_GroundShadow > .5) return fixed4(.12,.12,.07,input.tint.r);
                half3 n = normalize(input.normal);
                half facingLight = saturate(dot(n, half3(-.65,.67,-.36)));
                half rim = .08 * saturate(dot(n, half3(.63,.25,.42)));
                // Broad patches read as grass or painted wood without flickering as the camera moves.
                half patch = sin(input.local.x * .8 + input.local.z * .54) *
                    sin(input.local.z * 1.32 - input.local.x * .25 + input.local.y);
                half3 ambient = lerp(half3(.61,.65,.67), half3(.55,.62,.73), _Night);
                half3 sunlight = lerp(half3(.52,.46,.36), half3(.46,.44,.39), _Night);
                half3 surface = input.tint * (ambient + sunlight * facingLight + rim);
                // Soft passing cloud shadows in world space. No camera-dependent texture drift.
                float shadeWave = sin(input.local.x*.65 + input.local.z*.41 + _Daylight*.33);
                half pool = smoothstep(.15,1.1,patch*.62 + shadeWave*.8);
                half skyWrap = saturate(n.y*.5+.5);
                surface *= 1 + .055 * patch * (.3 + .7 * skyWrap);
                surface *= 1 - .09 * pool * skyWrap * (1-_Night);
                surface += input.tint * lerp(half3(.058,.022,.01),half3(.018,.046,.065),skyWrap);
                if (_Night > .5)
                {
                    float3 arch = input.local - float3(-5.6,-.02,12.62);
                    float3 cottage = input.local - float3(8.25,-1.11,14.05);
                    half glow = saturate(1 - dot(arch,arch) * .062);
                    half window = saturate(1 - dot(cottage,cottage) * .14);
                    surface += half3(.32,.175,.055) * (glow * glow + .62 * window * window) * input.glow;
                }
                if (_Outdoor > .5)
                {
                    half turf = smoothstep(.57,.84,n.y) * (1-smoothstep(.07,.33,abs(input.local.y+2.76)))
                        * smoothstep(.01,.12,input.tint.g-input.tint.r);
                    half3 moss = tex2D(_Ground,input.local.xz*.19).rgb;
                    surface = lerp(surface,moss * (.51+.64*facingLight),.78*turf);
                    if (_High>.5)
                    {
                        half4 grain = tex2D(_Detail,input.local.xy*.67+input.local.z*float2(.46,.26));
                        surface *= .77 + .26*grain.b + .2*grain.g;
                    }
                    // Fly-agaric caps stay matte. Smooth red ovals otherwise read as plastic.
                    half cap = saturate((input.tint.r - input.tint.g - .16) * 3.1) * saturate(input.tint.r - .42);
                    half pore = sin(input.local.x * 27.0 + input.local.z * 19.0) * sin(input.local.y * 23.0);
                    surface = lerp(surface, input.tint * (.58 + .22 * facingLight) * (1 + .05 * pore), cap * .88);
                }
                half haze = 1-exp2(-.033*max(0,input.local.z-4));
                return fixed4(lerp(surface, _Horizon.rgb, haze), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
