Shader "Taltalk/TrailBotany"
{
    Properties
    {
        _MainTex ("Bark and foliage", 2D) = "white" {}
        _BloomTex ("Saguaro bloom", 2D) = "white" {}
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
            #pragma multi_compile_local _ CACTUS_SKIN
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            sampler2D _BloomTex;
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
                #if defined(CACTUS_SKIN)
                // Spine cards sit outside the wrap. They keep the vista dusty areole.
                if (i.uv.x >= 3.0)
                {
                    // Photographed vista bloom. A flat petal colour read as a pink star.
                    fixed4 bloom = tex2D(_BloomTex, float2(saturate(i.uv.x - 3.0), saturate(i.uv.y)));
                    clip(bloom.a - .12);
                    return fixed4(lerp(bloom.rgb * i.light.rgb, _Mist, i.light.a), 1);
                }
                if (i.uv.x > 1.2)
                {
                    // Dusty areole sits in the same desert light as the photographed stem.
                    half3 hair = half3(.36, .35, .20) * i.light.rgb;
                    return fixed4(lerp(hair, _Mist, i.light.a), 1);
                }
                // Full-stem wrap. The old atlas stamp crushed ridge spines into ticks.
                half cactus = 1;
                fixed4 texel = tex2D(_MainTex, i.uv);
                #else
                // Painted ribs wander. A straight photo wrap reads as a machined stripe.
                float cactusBand = step(.611, i.uv.x) * step(i.uv.x, .784) * step(.021, i.uv.y) * step(i.uv.y, .226);
                // Keep the wander under a tile pixel. A wider swing smears the spine clusters.
                i.uv.x += cactusBand * .0016 * sin(i.uv.y * 34.0 + i.uv.x * 6.0);
                i.uv.y += cactusBand * .0012 * sin(i.uv.x * 22.0 + i.uv.y * 11.0);
                i.uv.x = lerp(i.uv.x, clamp(i.uv.x, .614, .781), cactusBand);
                i.uv.y = lerp(i.uv.y, clamp(i.uv.y, .024, .223), cactusBand);
                fixed4 texel = tex2D(_MainTex, i.uv);
                half cactus = step(.611, i.uv.x) * step(i.uv.x, .784) * step(.021, i.uv.y) * step(i.uv.y, .226);
                #endif
                clip(texel.a - .33);
                half3 view = normalize(i.view);
                half wrap = .74 + .26 * saturate(view.y + .35);
                half bark = saturate((texel.r - texel.g) * 3.4) * saturate((texel.g - texel.b) * 2.2 + .15);
                // Red caps are not bark. Keep the photographed fly-agaric colour.
                bark *= 1 - saturate((texel.r - texel.g - .28) * 3.2);
                bark *= 1 - cactus;
                half foliage = saturate((texel.g - texel.r) * 2.6);
                half dry = saturate((texel.r - .42) * (texel.g - .32) * 2.1) * (1 - foliage);
                half3 albedo = texel.rgb;
                albedo *= lerp(half3(1,1,1), half3(.78,.72,.62), bark);
                albedo *= 1 - bark * .08;
                // The wrap already carries photographed ridge light. A second crush sank the stem below the vista.
                half groove = saturate((.42 - texel.g) * 1.8 + (.34 - texel.b));
                // Photographed grooves already darken. A second crush hid the vista ribs.
                albedo *= 1 - cactus * groove * .06;
                half luma = (texel.r + texel.g + texel.b) * .333;
                // The wrap carries flesh and ribs. Spine cards supply the pale areole clusters.
                half spine = saturate((luma - .52) * 1.8) * saturate((texel.r - texel.b) * 1.2) * cactus;
                albedo = lerp(albedo, albedo * half3(.94, .95, .90) + half3(.010, .012, .006), spine * .28);
                // Vista trunks are dusty olive. A lime stem sat off that light.
                albedo = lerp(albedo, albedo * half3(.94, 1.00, .90) + half3(.004, .004, .002), cactus * (1 - groove) * .16);
                // Keep the photographed contrast and the vista brightness near 67.
                albedo *= lerp(1, .94, cactus);
                albedo = max(albedo, cactus * half3(.24, .24, .14));
                // Fly-agaric caps stay matte. View wrap and a bright texel otherwise read as plastic.
                half cap = saturate((texel.r - texel.g - .12) * 2.4) * saturate(texel.r - .28);
                half capPeak = max(albedo.r, max(albedo.g, albedo.b));
                albedo = lerp(albedo, albedo * (.40 / max(capPeak, .40)), cap * saturate((capPeak - .28) * 4.6));
                wrap = lerp(wrap, 1, cap);
                // Foreground stems sit in the same desert light as the painted saguaros.
                wrap = lerp(wrap, .98 + .04 * saturate(view.y + .35), cactus);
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
        // Ridge fringe stands off the stem. Painted ticks stayed inside the silhouette.
        Pass
        {
            Cull Off
            ZWrite Off
            CGPROGRAM
            #pragma target 3.0
            #pragma multi_compile_local _ CACTUS_SKIN
            #pragma vertex fringeVert
            #pragma fragment fringeFrag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            half3 _Mist;
            struct FringeIn
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };
            struct FringeOut
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 light : TEXCOORD1;
            };
            FringeOut fringeVert(FringeIn v)
            {
                FringeOut o;
                #if defined(CACTUS_SKIN)
                float crest = v.uv.x > 1.2 ? 0 : pow(saturate(cos(v.uv.x * 16.0 * 6.2831853)), 4.0);
                // Sparse silhouette dust. A regular crest lift reprints the ridge dashes.
                float broken = step(.62, frac(sin(dot(v.vertex.xy, float2(12.7, 8.3))) * 43758.5453));
                v.vertex.xyz += normalize(v.normal) * (.006 * crest * broken);
                #else
                v.vertex.xyz += v.normal * 0;
                #endif
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.light = v.color;
                o.light.a = .58 * smoothstep(13, 35, o.pos.w);
                return o;
            }
            fixed4 fringeFrag(FringeOut i) : SV_Target
            {
                #if !defined(CACTUS_SKIN)
                clip(-1);
                #endif
                // Spine clusters carry the areoles. A crest fringe reprinted pale ticks.
                clip(-1);
                return fixed4(0, 0, 0, 0);
            }
            ENDCG
        }
    }
    Fallback Off
}
