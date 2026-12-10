Shader "Taltalk/ToyBubble"
{
    Properties { _Color ("Tint", Color) = (1,1,1,1) }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            struct Output { float4 pos : SV_POSITION; half3 normal : TEXCOORD0; };
            Output vert(appdata_base input)
            {
                Output o;
                o.pos = UnityObjectToClipPos(input.vertex);
                o.normal = UnityObjectToWorldNormal(input.normal);
                return o;
            }
            fixed4 frag(Output input) : SV_Target
            {
                half3 n = normalize(input.normal);
                half edge = saturate(1 + n.z);
                half rim = edge * edge;
                half arc = saturate(.54 + n.x * .63 - n.y * .25);
                half3 pearl = lerp(half3(.42,.93,1), half3(1,.61,.91), arc);
                pearl = lerp(pearl, half3(.97,1,.56), smoothstep(.24,.88,-n.y+n.x*.35)*.73);
                half2 highlight = (n.xy - half2(-.39,.47)) / half2(.27,.15);
                half glint = 1 - smoothstep(.17,1, dot(highlight,highlight));
                half reflected = smoothstep(.85,.994, dot(n,half3(.61,-.35,-.71))) * .32;
                half line = smoothstep(.38,.85,edge) * (1 - smoothstep(.92,1,edge));
                half3 glass = lerp(_Color.rgb, pearl, .24 + .69 * rim);
                glass += .74 * glint + reflected + line * .24;
                return fixed4(glass, saturate(.16 + .64 * rim + .72 * glint + reflected + line * .26));
            }
            ENDCG
        }
    }
    Fallback Off
}
