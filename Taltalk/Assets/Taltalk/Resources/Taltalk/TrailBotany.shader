Shader "Taltalk/TrailBotany"
{
    Properties
    {
        _MainTex ("Bark and foliage", 2D) = "white" {}
        _Seconds ("Breeze", Float) = 0
        _Mist ("Horizon", Color) = (.84,.89,.72,1)
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Seconds;
            half3 _Mist;
            struct Input
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };
            struct Output
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 light : TEXCOORD1;
                half3 view : TEXCOORD2;
            };
            Output vert(Input v)
            {
                Output o;
                float phase = dot(v.vertex.xz, float2(.73, .51));
                // Only vertices with a wind lever move. Roots, stone and cactus bases stay put.
                float sway = .048 * v.color.a * sin(_Seconds * 1.68 + phase);
                v.vertex.xz += float2(sway, .28 * sway);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.light.rgb = v.color.rgb;
                o.light.a = .58 * smoothstep(13, 35, o.pos.w);
                o.view = UnityWorldSpaceViewDir(mul(unity_ObjectToWorld, v.vertex).xyz);
                return o;
            }
            fixed4 frag(Output i) : SV_Target
            {
                // Painted ribs wander. A straight photo wrap reads as a machined stripe.
                float cactusBand = step(.611, i.uv.x) * step(i.uv.x, .784) * step(.021, i.uv.y) * step(i.uv.y, .226);
                // Keep the wander under a tile pixel. A wider swing smears the spine clusters.
                i.uv.x += cactusBand * .0016 * sin(i.uv.y * 34.0 + i.uv.x * 6.0);
                i.uv.y += cactusBand * .0012 * sin(i.uv.x * 22.0 + i.uv.y * 11.0);
                i.uv.x = lerp(i.uv.x, clamp(i.uv.x, .614, .781), cactusBand);
                i.uv.y = lerp(i.uv.y, clamp(i.uv.y, .024, .223), cactusBand);
                fixed4 texel = tex2D(_MainTex, i.uv);
                clip(texel.a - .33);
                half3 view = normalize(i.view);
                half wrap = .74 + .26 * saturate(view.y + .35);
                half bark = saturate((texel.r - texel.g) * 3.4) * saturate((texel.g - texel.b) * 2.2 + .15);
                // Red caps are not bark. Keep the photographed fly-agaric colour.
                bark *= 1 - saturate((texel.r - texel.g - .28) * 3.2);
                // Cactus stamp lives in the atlas band at (626,22)-(802,230). Colour alone
                // also hits sandstone and straw, so the tile decides the saguaro shade.
                half cactus = step(.611, i.uv.x) * step(i.uv.x, .784) * step(.021, i.uv.y) * step(i.uv.y, .226);
                bark *= 1 - cactus;
                half foliage = saturate((texel.g - texel.r) * 2.6);
                half dry = saturate((texel.r - .42) * (texel.g - .32) * 2.1) * (1 - foliage);
                half3 albedo = texel.rgb;
                albedo *= lerp(half3(1,1,1), half3(.78,.72,.62), bark);
                albedo *= 1 - bark * .08;
                // Rib grooves stay visible without dropping the stem below the vista olive.
                half groove = saturate((.36 - texel.g) * 1.8 + (.32 - texel.b));
                albedo *= 1 - cactus * groove * .18;
                half luma = (texel.r + texel.g + texel.b) * .333;
                // Pale ridge fringe. Keep the warm hair colour; a white lift reads as a racing stripe.
                half spine = saturate((luma - .58) * 3.2) * saturate(1.15 - abs(texel.r - texel.g) * 4.0) * cactus;
                albedo = lerp(albedo, max(albedo, half3(.82, .78, .64)), spine * .22);
                // Dusty sunlit olive. Keep red near green so the stem is not forest green.
                albedo = lerp(albedo, albedo * half3(1.00, 1.01, .97) + half3(.006, .007, .004), cactus * (1 - groove) * (1 - spine) * .28);
                albedo = max(albedo, cactus * half3(.24, .25, .14));
                // Fly-agaric caps stay matte. View wrap and a bright texel otherwise read as plastic.
                half cap = saturate((texel.r - texel.g - .12) * 2.4) * saturate(texel.r - .28);
                half capPeak = max(albedo.r, max(albedo.g, albedo.b));
                albedo = lerp(albedo, albedo * (.40 / max(capPeak, .40)), cap * saturate((capPeak - .28) * 4.6));
                wrap = lerp(wrap, 1, cap);
                half3 leaf = albedo * i.light.rgb * wrap;
                // Bark stays matte; leaves and dry blades pick up a little transmitted light.
                leaf += albedo * i.light.rgb * half3(.08, .12, .04) * foliage * saturate(1 - view.y) * (1 - cap);
                leaf += albedo * i.light.rgb * half3(.07, .06, .03) * dry * saturate(.55 - view.y) * (1 - cap);
                leaf *= 1 - bark * .06 * saturate(1 - i.light.g);
                leaf *= 1 - cap * .07;
                return fixed4(lerp(leaf, _Mist, i.light.a), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
