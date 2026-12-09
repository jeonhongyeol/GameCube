Shader "Taltalk/ToyContact"
{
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
                float opacity = pow(saturate(1 - dot(center, center)), 2) * .39;
                return fixed4(.16, .09, .046, opacity);
            }
            ENDCG
        }
    }
    Fallback Off
}
