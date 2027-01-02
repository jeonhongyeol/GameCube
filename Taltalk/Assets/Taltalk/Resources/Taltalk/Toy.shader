Shader "Taltalk/Toy"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        [HideInInspector] _VertexPaint ("Vertex paint", Float) = 0
        [HideInInspector] _High ("Fine shading", Float) = 0
        [HideInInspector] _Lamp ("Lantern", Float) = 0
        [HideInInspector] _Environment ("Regional sky", 2D) = "gray" {}
        [HideInInspector] _Detail ("Nap, bark, moss, grit", 2D) = "gray" {}
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma multi_compile_local _ PLUSH_FABRIC MAPLE_SHELF SOFT_COAT CANOPY OUTDOOR CLAW_FINISH
            #pragma multi_compile_instancing
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            half _VertexPaint;
            half _High, _Lamp, _Seconds;
            sampler2D _Environment, _Detail;
            #if defined(PLUSH_FABRIC)
            half4 _Fabric0, _Fabric1, _Fabric2, _Fabric3, _Fabric4, _Fabric5;
            #endif
            #if defined(CANOPY)
            float4 _Wind, _Gust;
            UNITY_INSTANCING_BUFFER_START(Stand)
                UNITY_DEFINE_INSTANCED_PROP(float4, _Plant)
            UNITY_INSTANCING_BUFFER_END(Stand)
            #endif
            struct Input { float4 vertex : POSITION; half3 normal : NORMAL; fixed4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Output
            {
                float4 pos : SV_POSITION;
                half3 normal : TEXCOORD0;
                float3 model : TEXCOORD1;
                fixed3 tint : TEXCOORD2;
                float3 view : TEXCOORD3;
                #if defined(CANOPY)
                half2 plant : TEXCOORD4;
                #elif defined(CLAW_FINISH)
                half finish : TEXCOORD4;
                #elif defined(SOFT_COAT)
                half mark : TEXCOORD4;
                #endif
            };
            Output vert(Input input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Output o;
                #if defined(CANOPY)
                // Linearized three-joint bend. Different phases travel through the same grove.
                float4 plant = UNITY_ACCESS_INSTANCED_PROP(Stand, _Plant);
                float h = max(.01,plant.x);
                o.plant = half2(saturate(input.vertex.y/h),plant.w);
                float3 lever = max(0, input.vertex.y - h * float3(0,.36,.70));
                float phase = .5 + .5 * sin(plant.z);
                float3 bend = lerp(_Wind.xyz, _Gust.xyz, phase) * plant.y;
                float lean = dot(bend,lever);
                float slope = dot(bend, smoothstep(0,h*.2,lever));
                input.vertex.x -= lean;
                input.vertex.z += lean * .45;
                input.normal.y += slope * (input.normal.x - .45 * input.normal.z);
                #endif
                #if defined(CLAW_FINISH)
                o.finish = input.color.a;
                #endif
                #if defined(SOFT_COAT)
                o.mark = input.color.a;
                #endif
                o.pos = UnityObjectToClipPos(input.vertex);
                o.normal = UnityObjectToWorldNormal(input.normal);
                o.model = input.vertex.xyz;
                o.view = UnityWorldSpaceViewDir(mul(unity_ObjectToWorld, input.vertex).xyz);
                o.tint = lerp(_Color.rgb, input.color.rgb, _VertexPaint);
                #if defined(PLUSH_FABRIC)
                half slot = input.color.a * (255.0 / 32.0);
                if (slot < 6.0)
                    o.tint = slot < 2.5 ? (slot < .5 ? _Fabric0.rgb : slot < 1.5 ? _Fabric1.rgb : _Fabric2.rgb)
                                        : (slot < 3.5 ? _Fabric3.rgb : slot < 4.5 ? _Fabric4.rgb : _Fabric5.rgb);
                #endif
                return o;
            }
            half hash21(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float softNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            // Short overlapping hairs across the front, not only the silhouette.
            float shortFibre(float2 p, float seed, float span)
            {
                float cell = max(.0062, span * .55);
                float2 g = p / cell;
                float2 baseId = floor(g);
                float cover = 0;
                [unroll] for (int oy = -1; oy <= 1; oy++)
                [unroll] for (int ox = -1; ox <= 1; ox++)
                {
                    float2 id = baseId + float2(ox, oy);
                    [unroll] for (int k = 0; k < 2; k++)
                    {
                        float h = hash21(id + seed + k * 3.7);
                        float2 jitter = float2(hash21(id + seed + 2.3 + k), hash21(id + seed + 5.1 + k * 1.7));
                        float2 center = id + .15 + jitter * .70;
                        float2 d = g - center;
                        float ang = h * 6.2832 + (k - .5) * 1.70;
                        float2 dir = float2(cos(ang), sin(ang));
                        float along = dot(d, dir);
                        float across = dot(d, float2(-dir.y, dir.x));
                        // Short round nap. Long shafts linked into swirls and scratches.
                        float len = .32 + .06 * h;
                        float width = .22 + .04 * h;
                        float shaft = saturate(1.0 - abs(across) / width);
                        shaft = shaft * shaft;
                        float body = saturate(1.0 - abs(along) / len);
                        body = body * body * (3.0 - 2.0 * body);
                        float hair = shaft * body * .72;
                        cover = 1.0 - (1.0 - cover) * (1.0 - hair);
                    }
                }
                return cover;
            }

            half coatPile(float3 p, half3 n, float span, out half tips, out half cover)
            {
                // Object-locked short nap on every facing, including the front.
                half3 w = abs(n);
                w = w * w * w;
                w /= max(w.x + w.y + w.z, 1e-4);
                float2 front = float2(p.x, p.y);
                float2 side = float2(p.z, p.y);
                float2 top = float2(p.x, p.z);
                float a = shortFibre(front, .4, span) * .68 + shortFibre(front + .004, 2.1, span) * .32;
                float b = shortFibre(side, 1.7, span) * .68 + shortFibre(side + .004, 3.4, span) * .32;
                float c = shortFibre(top, 2.8, span) * .68 + shortFibre(top + .004, 4.6, span) * .32;
                half frontW = step(w.x, w.z) * step(w.y, w.z);
                half sideW = (1 - frontW) * step(w.y, w.x);
                half topW = 1 - frontW - sideW;
                float pile = a * frontW + b * sideW + c * topW;
                float clump = softNoise(float2(p.x / .030 + p.z / .032, p.y / .028));
                // Fine pile carries the coat. A strong clump printed blotches and swirls.
                cover = saturate(pile * .84 + clump * .16);
                tips = saturate(pile * .86 + clump * .14);
                return cover;
            }

            fixed4 frag(Output input) : SV_Target
            {
                half3 n = normalize(input.normal);
                half3 key = normalize(half3(-.65,.67,-.36));
                half3 fill = normalize(half3(.76,.25,-.52));
                half3 view = normalize(input.view);
                half diffuse = .39 + .59 * saturate(dot(n,key) * .82 + .18) + .15 * saturate(dot(n,fill));
                half edge = saturate(1 - dot(n,view));
                half rim = edge * edge * edge * saturate(n.y + .45);
                half coat = saturate(dot(n, normalize(key + view)));
                half glossy = smoothstep(.66, 1, coat);
                half spec = glossy * glossy * .14 + pow(coat, 48) * .16;
                // Hemispherical light and a soft occlusion proxy on downward-facing folds.
                half occlusion = 1 - .18 * saturate(-n.y - .08);
                diffuse *= occlusion;
                #if defined(SOFT_COAT)
                // Object-locked short fur. Vertices stay with the mesh so eyes, nose,
                // mouth and cheeks keep moving as one piece with the head.
                float3 p = input.model;
                // Short fur. Fine fibres stay on until the pixel is coarser than the nap.
                float strandSpan = length(fwidth(p));
                half tips;
                half cover;
                half pile = coatPile(p, n, strandSpan, tips, cover);
                half fiber = cover - .52;
                half undercoat = cover - .48;
                half tuft = cover - .46;
                // Only the darkest face paint stays glossy. Cocoa feet and warm stripes keep fur.
                half shine = 1 - smoothstep(.04,.16,max(max(input.tint.r,input.tint.g),input.tint.b));
                half3 ambient = half3(.48,.51,.38);
                if (_High > .5)
                {
                    fiber = fiber * .90 + (cover - .52) * .10;
                    // Reuse the regional light probe for view-dependent glass reflections.
                    half2 probe = lerp(n.xy, reflect(-view,n).xy, shine);
                    ambient = tex2D(_Environment, float2(.5,.5)+probe*float2(.28,.19)).rgb;
                }
                // Quiz pixels still cover the short pile, so the coat does not fade to flat paint.
                // Keep the nap until a pixel is much coarser than one strand.
                half fade = saturate(1.55 - strandSpan * .18);
                fiber *= fade;
                undercoat *= fade;
                tuft *= fade;
                half maxc = max(max(input.tint.r,input.tint.g),input.tint.b);
                half minc = min(min(input.tint.r,input.tint.g),input.tint.b);
                half3 irisPaint = half3(.290, .196, .141);
                half iris = 1 - smoothstep(.035, .10, distance(input.tint, irisPaint));
                iris *= step(.96, p.y) * step(p.y, 1.38) * step(.40, -p.z);
                // Cheek paint is darker than a pink coat. A light pink body keeps its fur.
                half blush = saturate((input.tint.r - input.tint.g - .10) / .18)
                           * saturate((input.tint.r - input.tint.b - .12) / .18)
                           * saturate((.20 - abs(input.tint.g - input.tint.b)) / .12)
                           * step(.40, input.tint.g)
                           * step(input.tint.g, .58);
                half catchlight = smoothstep(.90, .98, minc);
                half glass = saturate(max(shine, iris));
                // Cheeks keep the short coat. A flat blush patch reads as a sticker.
                half paint = saturate(max(glass, catchlight));
                half coatMask = 1 - paint;
                // Jelly, seal and axolotl stay smooth. Alpha 236 is outside the wing band.
                half smoothSkin = step(.915, input.mark) * step(input.mark, .945);
                coatMask *= 1 - smoothSkin;
                // Wing membranes are marked in vertex alpha. The soft edge blends toward the body.
                half wingPaint = step(input.mark, .968) * step(.72, input.mark) * (1 - smoothSkin) * coatMask;
                // Soft grooves follow the combed pile. Eyes and membranes keep the mesh normal.
                float3 px = ddx(p);
                float3 py = ddy(p);
                half dx = ddx(pile);
                half dy = ddy(pile);
                float3 grad = px * dx / max(dot(px, px), 1e-8) + py * dy / max(dot(py, py), 1e-8);
                grad -= n * dot(n, grad);
                half3 coatN = normalize(n - grad * .008);
                n = normalize(lerp(n, coatN, coatMask * (1 - wingPaint) * .12));
                half3 coatTint = input.tint;
                fiber *= 1 - wingPaint * .86;
                tuft *= 1 - wingPaint * .86;
                undercoat *= 1 - wingPaint * .86;
                half luma = dot(coatTint, half3(.30,.59,.11));
                // Follow the painted cream. A tight luma gate turned the fade into a rim.
                // Soft belly. A tight luma gate drew a cream panel with a hard rim.
                // Cream paint only. The green coat is bright enough to trip a luma gate and draw a pale panel.
                // Cream paint has red close to green. A red-minus-green gate missed the belly.
                half belly = smoothstep(.52, .78, luma) * saturate((coatTint.r - coatTint.b - .08) / .16) * saturate((coatTint.g - coatTint.b - .06) / .16) * saturate((coatTint.r - coatTint.g + .16) / .14) * coatMask;
                // Keep the body nap on the belly. A second stripe field made a hard panel.
                half bellyTips = tips;
                half bellyCover = cover;
                half bellyPile = pile;
                // Light the coat from the surface. The pile only shifts the colour.
                half wrap = saturate((dot(n,key) + .62) / 1.62);
                half fillWrap = saturate((dot(n,fill) + .46) / 1.46);
                half furLight = .58 + .32 * wrap + .12 * fillWrap;
                half warmth = saturate(dot(n,key) * .34 + .58);
                half3 bounce = lerp(half3(.98,.96,.92), half3(1.03,1.02,.98), warmth);
                half3 felt = coatTint * bounce * furLight;
                // Fine short nap. Fibre roots sit in the coat and tips catch a little light.
                half coatFur = fade * coatMask * (1 - wingPaint);
                half valley = saturate(1.0 - cover);
                half napAmt = coatFur * lerp(1.0, 1.22, belly);
                felt *= 1 - valley * napAmt * .42;
                felt *= 1 + (cover - .50) * napAmt * .46;
                felt += coatTint * tips * cover * napAmt * .22;
                // Cream feathers into the nap. A hard belly mix printed a pale panel.
                felt = lerp(felt, coatTint * .98, belly * .42);
                felt = lerp(felt, coatTint * .62 + half3(.95, .88, .64) * .38, belly * .58);
                felt *= 1 - valley * napAmt * belly * .06;
                felt *= 1 + belly * .04 * sin(p.y * 46.0 + p.x * 9.0);
                half lock = softNoise(float2(p.x / .048 + p.z / .054, p.y / .050));
                felt *= 1 + (lock - .5) * .03 * coatFur;
                half3 halfV = normalize(key + view);
                half3 comb = normalize(float3(p.x * .22 + p.z * .08, -.42, p.z * .18 - p.x * .06));
                half tDotH = dot(comb, halfV);
                half aniso = pow(saturate(1.0 - tDotH * tDotH), 8.0);
                felt += coatTint * aniso * .018 * coatMask * (1 - wingPaint);
                // Cheek fur stays pink. The coat only softens the painted blush.
                felt = lerp(felt, felt * half3(1.04, .96, .98) + coatTint * .04, blush * coatMask * .35);
                felt += coatTint * pow(edge, 1.55) * .07 * coatMask;
                // Leaf membrane keeps the cupped form. Thin edges and the rim pass light.
                half wing = wingPaint;
                half grain = softNoise(float2(p.y * 5.6 + p.x * 1.1, p.x * 4.4 - p.z * 1.2));
                half back = saturate(-dot(n, key));
                half lumaWing = dot(coatTint, half3(.30,.59,.11));
                half veinDark = saturate((.74 - lumaWing) / .16);
                half thin = saturate((lumaWing - .34) / .20) * (1 - veinDark * .70);
                half rimPass = pow(saturate((edge - .10) / .90), .90);
                half through = saturate(.36 + back * .48 + rimPass * .62) * (1 - veinDark * .40);
                half wingLit = .52 + .30 * saturate(dot(n, key)) + .16 * saturate(dot(n, fill));
                half3 leaf = coatTint * wingLit;
                leaf *= 1 + (grain - .5) * .046 * thin;
                half3 glowTint = coatTint * half3(1.04, 1.08, .94) + half3(.02, .04, .02);
                leaf = lerp(leaf, glowTint, through * thin * .78);
                leaf = lerp(leaf, glowTint, rimPass * (1 - veinDark) * .62);
                leaf *= 1 - veinDark * .38;
                leaf += coatTint * pow(saturate(dot(n, key)), 8) * .10 * (1 - veinDark);
                leaf += glowTint * rimPass * thin * .50;
                felt = lerp(felt, leaf, wing);
                felt = lerp(felt, felt * half3(1.01,1.01,1.00) + coatTint * .015, belly * .02);
                // Smooth skin keeps form light, a soft sheen and the same contact shade.
                half3 satin = coatTint * (.40 + .46 * saturate((dot(n, key) + .50) / 1.50) + .16 * saturate(dot(n, fill)));
                satin += coatTint * pow(edge, 1.7) * .08;
                satin += half3(1,.97,.94) * pow(saturate(dot(n, normalize(key + view))), 18) * .10;
                satin *= 1 - .12 * saturate(-n.y - .05);
                felt = lerp(felt, satin, smoothSkin * (1 - glass) * (1 - catchlight));
                // Downward paw faces stay a touch darker so the pads read as soft soles.
                half sole = coatMask * saturate(-n.y - .18) * saturate(.42 - p.y);
                felt *= 1 - sole * .10;
                felt += coatTint * ambient * (.12 - .04 * warmth);
                // Rim fuzz and a wide sheen. Tight highlights stay on dark face paint only.
                half fuzzNoise = .86 + .14 * saturate(cover);
                half fuzz = pow(edge, 1.05) * (.18 + .28 * saturate(n.y + .22)) * coatMask * fuzzNoise;
                felt += input.tint * half3(.055,.072,.095) * (1 - warmth) * occlusion;
                half kicker = saturate(dot(n, half3(.56,.66,.38))) * edge;
                half sheen = pow(saturate(dot(n, normalize(key + view))), 8) * .028;
                // Coat sheen stays wide and weak. A tight highlight reads as plastic.
                felt += half3(1,.90,.72) * (fuzz + .08 * kicker * coatMask + sheen * .40 * coatMask);
                felt += half3(1,.97,.94) * spec * (.86 * glass);
                // Glass depth stays on the eye paint, which remains part of the head.
                half skyBand = smoothstep(.08,.55,n.y) * (1 - smoothstep(.55,.98,n.y));
                felt += ambient * skyBand * glass * .40;
                half cornea = pow(saturate(dot(n, normalize(key + view))), 36) * glass;
                felt += half3(1,.99,.96) * cornea * .06;
                felt += half3(1,.97,.92) * pow(saturate(dot(n, normalize(fill + view))), 36) * glass * .18;
                felt += half3(.72,.86,1) * glass * pow(edge, 2.2) * .18;
                felt *= 1 - glass * .16 * pow(edge, 1.15);
                felt += half3(.62,.78,.98) * glass * pow(edge, 1.5) * .20;
                felt += ambient * glass * saturate(n.y) * .12;
                felt += half3(.20,.28,.40) * glass * saturate(-n.z) * .06;
                half irisRing = glass * smoothstep(.08, .36, edge) * (1 - smoothstep(.52, .90, edge));
                felt *= 1 - irisRing * .16;
                felt *= 1 - iris * .06 * smoothstep(.22, .62, edge);
                felt *= 1 - glass * .10 * edge;
                felt *= 1 - glass * .12 * saturate(.58 - n.y);
                felt *= 1 - iris * .08 * saturate(n.y - .08);
                felt *= 1 - shine * .10 * saturate(-n.z);
                felt = lerp(felt, felt * half3(1.06, .98, .86) + coatTint * .14, iris * .72);
                felt *= 1 - glass * .03;
                felt *= lerp(.78 + .22 * saturate(dot(n, view)), .90 + .10 * saturate(dot(n, view)), iris);
                // Eyes, nose and mouth stay on the head mesh; only their form lighting changes.
                half feature = paint * (1 - glass);
                half form = saturate(n.y * .55 + .42) * feature;
                felt *= 1 - form * .06;
                felt += input.tint * feature * saturate(dot(n, key)) * .18;
                half cavity = feature * saturate(-n.z * .22 + saturate(-n.y) * .78);
                felt *= 1 - cavity * .28;
                felt += input.tint * feature * saturate(n.z) * .14;
                felt += half3(1,.96,.92) * feature * pow(saturate(dot(n, normalize(key + view))), 22) * .28;
                felt *= 1 - feature * .10 * saturate(.42 - n.y);
                // Roll off highlights before writing the 8-bit stage, preserving the fur hue.
                half peak = max(felt.r, max(felt.g, felt.b));
                half excess = max(0, peak - .76);
                felt *= 1 - excess * excess / ((.24 + excess) * max(.76, peak));
                // Wings are drawn in the transparent pass so the trail shows through.
                clip(.5 - wingPaint);
                return fixed4(felt,1);
                #elif defined(CANOPY)
                half height = input.plant.x;
                half4 detail = tex2D(_Detail,input.model.xy*.67+input.model.z*float2(.24,.12));
                half3 leaf = input.tint * (.32 + .73 * diffuse);
                leaf *= lerp(half3(.46,.50,.56),half3(1.06,1.02,.81),sqrt(height));
                leaf *= .65+.50*detail.b+.2*detail.a;
                half wood = step(.18, input.tint.r - input.tint.b) * step(input.tint.g, .48) * (1 - step(.70, input.tint.r));
                if (wood > .5)
                {
                    float2 barkUV = float2(input.model.x + input.model.z*.7, input.model.y);
                    half4 grain = tex2D(_Detail, barkUV*float2(.84,.31));
                    half ridge = grain.g - .5;
                    leaf = input.tint * half3(.78,.70,.60) * (.86 + ridge*.92 + grain.a*.14) * (.38 + .7*diffuse);
                    leaf *= .9 + .18*grain.b;
                }
                half toad = step(.5, input.plant.y);
                half cap = 0;
                if (toad > .5)
                {
                    // Foreground toadstool meshes stay matte. A tight highlight reads as plastic.
                    cap = step(input.tint.g*1.35, input.tint.r) * step(.28, input.tint.r);
                    half rib = detail.g-.5;
                    half grit = 1-smoothstep(.035,.45,height+.19*detail.b);
                    half3 oak = half3(.46,.33,.21) * (.52 + .42*diffuse) * (.88+.16*detail.b);
                    half3 cream = input.tint * half3(.90,.84,.72) * (.46 + .48*diffuse);
                    half3 flesh = input.tint * (.48 + .46*diffuse) * (.92 + .10*detail.b);
                    leaf = lerp(cream, lerp(flesh, oak, cap), .88);
                    leaf *= 1 + rib*.16*(1-cap) - grit*.36;
                    leaf *= 1 - cap * .10 * saturate(detail.r);
                    // Photographed cap highlights otherwise read as wet plastic.
                    half capPeak = max(leaf.r, max(leaf.g, leaf.b));
                    leaf = lerp(leaf, leaf * (.40 / max(capPeak, .40)), cap * saturate((capPeak - .28) * 4.6));
                }
                half sunThrough = saturate(dot(-n,key)) * height * (1-wood) * (1-toad);
                leaf += input.tint * half3(.33,.23,.072) * sunThrough
                    + half3(1,.96,.67)*.11*rim*(1-wood)*(1-toad);
                return fixed4(lerp(leaf,half3(.88,.90,.74),1-exp2(-.039*max(0,length(input.view)-7))),1);
                #elif defined(OUTDOOR)
                float2 grainUV = float2(input.model.x + input.model.z*.78,input.model.y);
                half4 texel = tex2D(_Detail,grainUV*float2(1.15,.38));
                half rough = texel.g - .5;
                half grainline = abs(sin(grainUV.y * 27.0 + texel.r * 5.5));
                half3 wood = input.tint * half3(.62,.52,.40) * (.68+rough*1.42+texel.a*.26);
                wood *= .84 + .22*grainline;
                half stain = smoothstep(.42,.84,texel.b) * saturate(1.08-input.model.y*.48);
                wood = lerp(wood,half3(.16,.20,.07),stain*.82);
                wood *= .90 + .14*texel.r;
                half3 weather = wood*diffuse + .05*rim;
                if (_Lamp>.5)
                {
                    // Cream pane (255,246,172) stays glass in gamma and linear.
                    // Brass bands (255,196,87) have g near .77, so they read as metal, not glass.
                    half glass = step(.36, input.tint.b) * step(.84, input.tint.g);
                    half brass = step(.88, input.tint.r) * step(.48, input.tint.g) * (1 - glass);
                    half metal = saturate(brass + step(1.36, input.model.y) * (1 - glass));
                    half3 bronze = half3(.34,.24,.14)*(.62+texel.b*.42)*diffuse
                        + half3(.55,.40,.22)*spec*.28 + half3(.18,.12,.07)*rim;
                    weather = lerp(weather,bronze,metal);
                    half flame = .91+.05*sin(_Seconds*4.1)+.04*sin(_Seconds*7.7);
                    half3 room = tex2D(_Environment,.5 + reflect(-view,n).xy*float2(.25,.19)).rgb;
                    half3 pane = half3(1.14,.70,.26)*flame*(1.22-.08*texel.a);
                    weather = lerp(weather, pane + pane*.28*saturate(n.y) + room*.06*edge, glass);
                    weather += half3(.64,.30,.06)*flame*saturate(1-abs(input.model.y-1.59)*2.7)*(.42+.70*glass);
                }
                return fixed4(lerp(weather,half3(.9,.91,.78),1-exp2(-.023*max(0,length(input.view)-9))),1);
                #elif defined(MAPLE_SHELF)
                // Rear planks run vertically, the shelf edges horizontally.
                float2 panel = input.model.xy;
                half rear = step(3.14, input.model.z);
                float2 uv = lerp(panel.yx, panel.xy, rear);
                float growth = uv.x * 85 + 1.7 * sin(uv.y * 1.35 + uv.x * 8);
                half rings = .022 * sin(growth) + .012 * sin(growth * 2.17);
                half bevel = saturate(n.y * .7 + .84);
                half vignette = 1 - .13 * smoothstep(4.2,6.3,abs(panel.x));
                half3 timber = input.tint * (bevel + rings) * vignette;
                // Match the wire in DisplayShelves with a soft pool around each bulb.
                float dx = frac(panel.x * 2 + .5) * .5 - .25;
                float dy = panel.y - (2.476 + .23 * cos((panel.x - dx) * 1.5707963));
                float d2 = dx * dx + dy * dy;
                timber += half3(1,.76,.33) * (.26 * exp2(-d2 * 36) + .34 * exp2(-d2 * 430));
                return fixed4(timber, 1);
                #elif defined(CLAW_FINISH)
                // Brushed brass, lacquer and maple share one batched cabinet mesh.
                half woodMask = 1 - step(.16, input.finish);
                half metalMask = step(.5, input.finish);
                half lampMask = step(.90, input.finish);
                float3 localPos = input.model;
                float2 grainUV = float2(localPos.x + .025*sin(localPos.y*9), localPos.y*.21);
                half grainSample = tex2D(_Detail, grainUV).r - .5;
                half3 reflected = reflect(-view,n);
                half3 roomLight = tex2D(_Environment, .5 + reflected.xy*.29).rgb;
                half softbox = smoothstep(.68,.96, dot(reflected,normalize(half3(-.4,.57,-.72))));
                half3 enamel = input.tint * (.32 + .67*diffuse + woodMask*grainSample*.29);
                enamel += (.06 + metalMask*.32) * roomLight * input.tint;
                enamel += (softbox*.26 + spec*.58 + edge*edge*.13) *
                          lerp(half3(1,.97,.92), input.tint, metalMask) * (1 + metalMask - woodMask*.85);
                // Recess the back wall under the rail and behind both pillars.
                half recess = smoothstep(.45,.69,localPos.z);
                half recessShade = smoothstep(2.46,3.32,abs(localPos.x)) + smoothstep(1.16,1.84,abs(localPos.y));
                enamel *= 1 - recess * saturate(recessShade) * .44;
                return fixed4(lerp(enamel, half3(1,.94,.72), lampMask),1);
                #elif defined(PLUSH_FABRIC)
                // Object-space nap stays attached while the child turns the doll.
                float3 cell = floor(input.model * 142.0);
                float3 hash = frac(cell * float3(.1031, .1030, .0973));
                hash += dot(hash, hash.yzx + 33.33);
                half fleck = frac((hash.x + hash.y) * hash.z) - .5;
                half detail = 1 - smoothstep(.002,.012,length(fwidth(input.model)));
                half underChin = 1.0 - .19 * saturate(1.0 - abs(input.model.y + .185) * 7.0)
                                    * saturate(1.4 - abs(input.model.x) * 3.0);
                half2 pileUV = input.model.xy * half2(.94,.52) + input.model.z * half2(.43,.28);
                half pile = tex2D(_Detail, pileUV).r - .5;
                half3 cotton = input.tint * (.29 + .68 * diffuse + fleck * detail * .11 + pile * .21) * underChin;
                cotton *= lerp(half3(1,.91,.91), half3(1,1,.99), saturate(n.y+.55));
                half nap = edge * edge * (.09 + .13 * saturate(dot(n,fill)+.2));
                cotton += half3(1,.90,.83) * (nap + .05 * spec);
                cotton += input.tint * half3(.045,.035,.055) * saturate(-n.y);
                // The polished bead eyes keep their glint at oblique viewing angles.
                float2 lens = (abs(input.model.xy) - float2(.188,.19)) * float2(11.2,8.9);
                half bead = step(.428,-input.model.z) * step(0,input.model.y) *
                            (1 - smoothstep(.85,1.05,dot(lens,lens)));
                cotton += half3(1,.97,.94) * bead * spec * .42;
                return fixed4(cotton, 1);
                #endif
                // Filter fine grain at distance and wrap skylight around rounded silhouettes.
                half detailFade = saturate(1 - length(fwidth(input.model)) * 7);
                half grain = sin(input.model.y * 32 + sin(input.model.x * 15 + input.model.z * 9) * 2) * detailFade;
                half variation = .985 + grain * .011;
                half3 shade = lerp(half3(.83,.81,.94), half3(1.11,1.04,.89), saturate(dot(n,key)*.6 + .45));
                half3 surface = input.tint * shade * diffuse * variation;
                half sky = saturate(n.y * .5 + .5);
                half backLight = saturate(dot(n, half3(.44,.72,.53)));
                surface += input.tint * lerp(half3(.085,.047,.025), half3(.04,.063,.089),sky);
                surface += half3(1,.93,.76) * (.2 * rim + .15 * backLight * edge + spec * .78);
                half aerial = smoothstep(15,41,length(input.view)) * .42;
                surface = lerp(surface, half3(.78,.83,.90), aerial);
                return fixed4(surface, 1);
            }
            ENDCG
        }
        // Short fringe outside the coat. Face paint, canvas hats and leaves stay smooth.
        Pass
        {
            Tags { "Queue"="Transparent" "RenderType"="Transparent" }
            Blend SrcAlpha OneMinusSrcAlpha
            Cull Off
            ZWrite Off
            CGPROGRAM
            #pragma multi_compile_local _ SOFT_COAT PLUSH_FABRIC
            #pragma target 3.0
            #pragma vertex furVert
            #pragma fragment furFrag
            #include "UnityCG.cginc"
            fixed4 _Color;
            half _VertexPaint;
            sampler2D _Detail;
            #if defined(PLUSH_FABRIC)
            half4 _Fabric0, _Fabric1, _Fabric2, _Fabric3, _Fabric4, _Fabric5;
            #endif
            struct FurIn { float4 vertex : POSITION; half3 normal : NORMAL; fixed4 color : COLOR; };
            struct FurOut
            {
                float4 pos : SV_POSITION;
                float3 model : TEXCOORD0;
                fixed3 tint : TEXCOORD1;
                half coat : TEXCOORD2;
                half3 normal : TEXCOORD3;
                half mark : TEXCOORD4;
                half3 view : TEXCOORD5;
            };
            FurOut furVert(FurIn input)
            {
                FurOut o;
                fixed3 tint = lerp(_Color.rgb, input.color.rgb, _VertexPaint);
                #if defined(PLUSH_FABRIC)
                half slot = input.color.a * (255.0 / 32.0);
                if (slot < 6.0)
                    tint = slot < 2.5 ? (slot < .5 ? _Fabric0.rgb : slot < 1.5 ? _Fabric1.rgb : _Fabric2.rgb)
                                      : (slot < 3.5 ? _Fabric3.rgb : slot < 4.5 ? _Fabric4.rgb : _Fabric5.rgb);
                #endif
                half maxc = max(max(tint.r, tint.g), tint.b);
                half minc = min(min(tint.r, tint.g), tint.b);
                half shine = 1 - smoothstep(.04, .16, maxc);
                half catchlight = smoothstep(.90, .98, minc);
                half canvas = saturate((tint.r - tint.b - .22) * 2.4) * saturate(tint.g - .52) * saturate(.92 - tint.b);
                half iris = 1 - smoothstep(.035, .10, distance(tint, half3(.290, .196, .141)));
                half coat = 1 - saturate(max(shine, max(max(catchlight, canvas), iris)));
                #if !defined(SOFT_COAT) && !defined(PLUSH_FABRIC)
                coat = 0;
                #endif
                half nap = frac(sin(dot(floor(float2(input.vertex.x * 48.0, input.vertex.y * 18.0)), float2(127.1, 311.7))) * 43758.5453);
                half luma = dot(tint, half3(.30, .59, .11));
                half smoothWing = step(.915, input.color.a) * step(input.color.a, .945);
                half wing = step(input.color.a, .968) * step(.72, input.color.a) * (1 - smoothWing);
                half smoothSkin = step(.915, input.color.a) * step(input.color.a, .945);
                // Paw pads stay inside the foot. A long cream shell read as a white halo.
                half pad = step(.78, luma) * step(input.vertex.y, .30);
                // Chin shelf stays smooth. A shell there printed the dark jagged line.
                half chin = step(.84, input.vertex.y) * step(input.vertex.y, .93) * step(input.vertex.z, -1.08) * step(abs(input.vertex.x), .14);
                // Short silhouette fringe. Wing membranes and smooth skin stay clean.
                // Quiz-size coats need clumps of fur, not a second smooth oval.
                half strand = frac(sin(dot(input.vertex.xy * float2(36.0, 26.0), float2(12.7, 8.3))) * 43758.5453);
                // Short fringe. A long shell read as spikes at quiz size.
                // Short fringe. A longer shell printed triangle teeth on horns, feet and the crown.
                // Short fringe long enough to round horns, feet and the crown. A longer shell printed teeth.
                // Short shell. A longer offset printed thin teeth on horns, feet and the crown.
                float len = (.0064 + .0022 * strand) * coat * (1 - wing) * (1 - smoothSkin) * (1 - pad) * (1 - chin);
                input.vertex.xyz += input.normal * len;
                o.pos = UnityObjectToClipPos(input.vertex);
                o.model = input.vertex.xyz;
                o.tint = tint;
                o.coat = coat;
                o.normal = UnityObjectToWorldNormal(input.normal);
                o.mark = input.color.a;
                o.view = UnityWorldSpaceViewDir(mul(unity_ObjectToWorld, input.vertex).xyz);
                return o;
            }
            fixed4 furFrag(FurOut input) : SV_Target
            {
                clip(input.coat - .42);
                // Wing sheets stay open. A fur shell there would hide the trail.
                half smoothWing = step(.915, input.mark) * step(input.mark, .945);
                half wing = step(input.mark, .968) * step(.72, input.mark) * (1 - smoothWing);
                clip(.5 - wing);
                half3 n = normalize(input.normal);
                half3 view = normalize(input.view);
                half facing = abs(dot(n, view));
                // Keep the fringe on the silhouette. A full shell reads as a smooth oval.
                half rim = smoothstep(.00, .82, 1.0 - facing);
                clip(rim - .01);
                // Soft continuous fringe. A hash clip left square speckles on the outline.
                half tuft = smoothstep(.00, .72, rim);
                half alpha = tuft * saturate(.48 + .42 * rim);
                clip(alpha - .02);
                half lit = .50 + .50 * saturate(dot(n, normalize(half3(-.65, .67, -.36))));
                half3 tip = input.tint * (lit + .04) + input.tint * .02;
                return fixed4(tip, saturate(alpha));
            }
            ENDCG
        }
        // Leaf wings let the trail show through. The body pass clips these sheets.
        Pass
        {
            Tags { "Queue"="Transparent" "RenderType"="Transparent" }
            // Premultiplied leaf over the trail already in the stage.
            Blend One OneMinusSrcAlpha, One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma multi_compile_local _ SOFT_COAT
            #pragma target 3.0
            #pragma vertex wingVert
            #pragma fragment wingFrag
            #include "UnityCG.cginc"
            fixed4 _Color;
            half _VertexPaint;
            struct WingIn { float4 vertex : POSITION; half3 normal : NORMAL; fixed4 color : COLOR; };
            struct WingOut
            {
                float4 pos : SV_POSITION;
                half3 normal : TEXCOORD0;
                float3 model : TEXCOORD1;
                fixed3 tint : TEXCOORD2;
                float3 view : TEXCOORD3;
                half mark : TEXCOORD4;
            };
            WingOut wingVert(WingIn input)
            {
                WingOut o;
                o.pos = UnityObjectToClipPos(input.vertex);
                o.normal = UnityObjectToWorldNormal(input.normal);
                o.model = input.vertex.xyz;
                o.tint = lerp(_Color.rgb, input.color.rgb, _VertexPaint);
                o.view = UnityWorldSpaceViewDir(mul(unity_ObjectToWorld, input.vertex).xyz);
                o.mark = input.color.a;
                return o;
            }
            fixed4 wingFrag(WingOut input) : SV_Target
            {
                #if !defined(SOFT_COAT)
                clip(-1);
                #endif
                half smoothWing = step(.915, input.mark) * step(input.mark, .945);
                half wing = step(input.mark, .968) * step(.72, input.mark) * (1 - smoothWing);
                clip(wing - .5);
                half3 n = normalize(input.normal);
                half3 key = normalize(half3(-.65,.67,-.36));
                half3 fill = normalize(half3(.76,.25,-.52));
                half3 view = normalize(input.view);
                half edge = saturate(1 - dot(n, view));
                half luma = dot(input.tint, half3(.30,.59,.11));
                half vein = saturate((.70 - luma) / .16);
                half lit = .46 + .28 * saturate(dot(n, key)) + .14 * saturate(dot(n, fill));
                half3 leaf = input.tint * lit;
                half3 glow = input.tint * half3(.98, 1.03, .92) + half3(.004, .008, .003);
                leaf = lerp(leaf, glow, saturate(.06 + edge * .14) * (1 - vein * .55));
                leaf += glow * pow(edge, 1.6) * .05 * (1 - vein);
                // Soft rim. A hard leaf edge read as a flat card in front of the trail.
                half rim = smoothstep(.04, 1.0, edge);
                // Faint translucent leaf. An opaque blade read as a cut card.
                half alpha = lerp(.52, .28, rim);
                alpha = lerp(alpha, min(.74, alpha + .06), vein);
                // Continuous fade across the whole rim. A stepped edge printed dots.
                alpha = lerp(alpha, .34, rim * rim * (3.0 - 2.0 * rim));
                // Geometric leaf rim is marked in vertex alpha. A view rim alone left a hard cut.
                half edgeMark = saturate((.96 - input.mark) / .28);
                alpha = lerp(alpha, .32, edgeMark * edgeMark);
                // Premultiply. The stage composite blends One OneMinusSrcAlpha over the trail.
                return fixed4(leaf * alpha, alpha);
            }
            ENDCG
        }
    }
    Fallback Off
}
