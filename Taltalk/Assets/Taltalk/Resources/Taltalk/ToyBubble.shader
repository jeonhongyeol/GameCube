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
                half rim = pow(saturate(1 + n.z), 2.4);
                half glint = pow(saturate(dot(n, normalize(half3(-.46,.50,-.73)))), 42);
                half reflected = pow(saturate(dot(n, normalize(half3(.62,-.32,-.72)))), 20) * .28;
                half3 pearl = lerp(half3(.40,.87,1), half3(1,.77,.86), saturate(n.x*.5+.50));
                half3 glass = lerp(_Color.rgb, pearl, .57 * rim) + (glint + reflected) * .65;
                return fixed4(glass, saturate(.25 + .55 * rim + .6 * glint + reflected));
            }
            ENDCG
        }
    }
    Fallback Off
}
