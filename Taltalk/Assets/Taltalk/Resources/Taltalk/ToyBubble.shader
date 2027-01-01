Shader "Taltalk/ToyBubble"
{
    Properties
    {
        _Color ("Tint", Color) = (1,1,1,1)
        _Environment ("Regional sky", 2D) = "gray" {}
    }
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
            sampler2D _Environment;
            struct Output { float4 pos : SV_POSITION; half3 normal : TEXCOORD0; half3 view : TEXCOORD1; };
            Output vert(appdata_base input)
            {
                Output o;
                o.pos = UnityObjectToClipPos(input.vertex);
                o.normal = UnityObjectToWorldNormal(input.normal);
                o.view = UnityWorldSpaceViewDir(mul(unity_ObjectToWorld, input.vertex).xyz);
                return o;
            }
            fixed4 frag(Output input) : SV_Target
            {
                half3 n = normalize(input.normal);
                half fresnel = saturate(1 - dot(n, normalize(input.view)));
                half rim = pow(fresnel, 1.65);
                half tightRim = pow(fresnel, 3.8);

                // Thin-film soap-bubble iridescence (cyan -> magenta -> sunny gold -> violet)
                half sweep = saturate(.52 + n.x * .58 - n.y * .34);
                half3 iridA = lerp(half3(.34, .95, 1.0), half3(1.0, .54, .88), sweep);
                half3 iridB = lerp(half3(1.0, .95, .52), half3(.78, .62, 1.0), saturate(.5 + n.y * .65 + n.x * .25));
                half3 pearl = lerp(iridA, iridB, smoothstep(.20, .86, -n.y * .6 + n.x * .5 + .35) * .68);

                // Crisp upper-left curved gloss highlight + secondary tiny sparkle dot
                half2 hiMain = (n.xy - half2(-.38, .48)) / half2(.29, .15);
                half glintMain = 1 - smoothstep(.14, 1.0, dot(hiMain, hiMain));
                half2 hiDot = (n.xy - half2(-.56, .20)) / half2(.09, .09);
                half glintDot = (1 - smoothstep(.15, 1.0, dot(hiDot, hiDot))) * .72;

                // Soft warm lower-right bounce light & pearlescent inner ring
                half bounce = smoothstep(.78, .992, dot(n, half3(.58, -.42, -.69))) * .42;
                half innerRing = smoothstep(.42, .84, fresnel) * (1 - smoothstep(.93, 1.0, fresnel));

                half crescent = smoothstep(.54, .71, fresnel) * (1 - smoothstep(.71, .90, fresnel));
                half arc = crescent * saturate(.28 - n.x * .66 + n.y * .8);
                half3 glass = lerp(_Color.rgb * 1.08, pearl, .14 + .77 * rim);
                glass += half3(1.0, .99, .95) * (glintMain * .92 + glintDot * .65);
                glass += half3(1.0, .93, .76) * bounce;
                glass += lerp(pearl, half3(1, 1, 1), .55) * (innerRing * .34 + tightRim * .52);

                // Concentrate the region reflection at the edge to keep letters legible.
                half3 reflected = reflect(-normalize(input.view), n);
                half3 sky = tex2D(_Environment, .5 + reflected.xy * half2(.44,.36)).rgb;
                glass = lerp(glass, sky + pearl * .25, .32 * crescent);
                glass += half3(.82,.95,1) * arc;
                half alpha = saturate(.25 + .68 * rim + .24 * tightRim + .82 * glintMain + .42 * glintDot + bounce * .75 + innerRing * .28 + arc * .52);
                return fixed4(glass, alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
