Shader "Taltalk/ToyContact"
{
    Properties
    {
        _Tint ("Shade", Color) = (.115,.079,.082,1)
        _Gain ("Strength", Float) = 1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        ZWrite Off
        Cull Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Tint;
            half _Gain;
            struct Output { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Output vert(appdata_base input)
            {
                Output o;
                o.pos = UnityObjectToClipPos(input.vertex);
                o.uv = input.texcoord.xy;
                return o;
            }
            fixed4 frag(Output input) : SV_Target
            {
                float2 center = input.uv * 2 - 1;
                half penumbra = saturate(1 - dot(center, center));
                half core = saturate(1 - 3.7 * dot(center, center));
                half opacity = (.31 * penumbra * penumbra + .23 * core * core) * _Gain;
                return fixed4(_Tint.rgb, opacity);
            }
            ENDCG
        }
    }
    Fallback Off
}
