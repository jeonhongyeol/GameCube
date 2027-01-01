Shader "Taltalk/ClawWindow"
{
    SubShader
    {
        Tags { "Queue"="Transparent+10" "RenderType"="Transparent" }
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
            Output vert(appdata_base v)
            {
                Output o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }
            fixed4 frag(Output i) : SV_Target
            {
                float2 uv = i.uv;
                float2 border = min(uv, 1-uv) * float2(1.86,1);
                float edge = min(border.x,border.y);
                half rim = 1 - smoothstep(.002,.012,edge);
                half wash = 1 - smoothstep(0,.11,edge);
                // Static window reflections taper off above the dolls.
                float diagonal = uv.x - .32*uv.y;
                half streak = 1 - smoothstep(.018,.046,abs(diagonal+.11));
                streak += .55 * (1 - smoothstep(.003,.011,abs(diagonal+.038)));
                half reflection = streak * smoothstep(.52,.95,uv.y);
                return fixed4(.88,.97,1, .13*reflection + .20*rim + .065*wash);
            }
            ENDCG
        }
    }
}
