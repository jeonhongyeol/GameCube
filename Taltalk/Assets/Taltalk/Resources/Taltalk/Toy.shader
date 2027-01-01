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

            // Soft combed pile. Locks stay wide enough for quiz size. Short hairs
            // overlap, so a close coat reads as fur instead of dots or scratches.
            half combedPile(float across, float along, float acrossScale, float alongScale, float seed, float flow, float warpAmt)
            {
                float ang = (softNoise(float2(across / .16, along / .20 + seed)) - .5) * flow;
                float warp = (softNoise(float2(across / .07, along / .09 + seed)) - .5) * warpAmt;
                float u = across + warp;
                float ca = cos(ang);
                float sa = sin(ang);
                float x = u * ca + along * sa;
                float y = -u * sa + along * ca;
                return softNoise(float2(x / acrossScale, y / alongScale + seed));
            }

            half strandLayer(float across, float along, float spacing, float hairLen, float width, float seed, float sway)
            {
                float flow = (softNoise(float2(across / .22, along / .26 + seed)) - .5) * sway;
                float ca = cos(flow);
                float sa = sin(flow);
                float u = across * ca + along * sa;
                float v = -across * sa + along * ca;
                float cx = floor(u / spacing);
                float cy = floor(v / spacing);
                float acc = 0;
                [unroll] for (int oy = -1; oy <= 2; oy++)
                {
                    [unroll] for (int ox = -1; ox <= 1; ox++)
                    {
                        float ix = cx + ox;
                        float iy = cy + oy;
                        float h1 = hash21(float2(ix + seed, iy * 1.7));
                        float h2 = hash21(float2(ix * 1.3 + 8.1, iy + seed));
                        float h3 = hash21(float2(ix - 3.3, iy + seed * 2.0));
                        float rootU = (ix + .15 + .70 * h1) * spacing;
                        float rootV = (iy + h2) * spacing;
                        float ang = (h3 - .5) * .22;
                        float ax = sin(ang);
                        float ay = cos(ang);
                        float du = u - rootU;
                        float dv = v - rootV;
                        float t = du * ax + dv * ay;
                        float dist = length(float2(du - t * ax, dv - t * ay));
                        float len = hairLen * (.78 + .36 * h1);
                        float hairW = width * (.80 + .35 * h2);
                        float radial = exp(-(dist / max(hairW, 1e-4)) * (dist / max(hairW, 1e-4)));
                        float shaft = saturate(t / (len * .18)) * saturate((len - t) / (len * .28));
                        acc += radial * shaft * (.55 + .45 * h3);
                    }
                }
                return 1 - exp(-acc * 1.35);
            }

            half coatPlane(float across, float along, half fineKeep, float seed, out half tips)
            {
                half broad = combedPile(across, along, .026, .058, seed, .10, .006);
                half mid = combedPile(across, along, .015, .036, seed + 2.4, .08, .004);
                half locks = saturate(broad * .64 + mid * .36);
                half hairs = strandLayer(across, along, .012, .052, .0056, seed + 1.7, .10);
                half fine = strandLayer(across, along, .0074, .032, .0034, seed + 4.2, .08);
                half pile = .48 + (locks - .50) * .62;
                pile += (hairs - .48) * .26 * (.42 + .58 * fineKeep);
                pile += (fine - .48) * .10 * fineKeep;
                tips = saturate(hairs * .65 + fine * .35 * fineKeep);
                return saturate(pile);
            }

            half coatPile(float3 p, half3 n, half fineKeep, out half tips)
            {
                // Stable object planes. A reconstructed tangent frame swirls and turns hairs into dots.
                half3 w = abs(n);
                w = w * w * w;
                w /= max(w.x + w.y + w.z, 1e-4);
                half frontTips, sideTips, topTips;
                half front = coatPlane(p.x * .98, -p.y + abs(p.x) * .08, fineKeep, .3, frontTips);
                half side = coatPlane(p.z, -p.y, fineKeep, 1.6, sideTips);
                half top = coatPlane(p.x, p.z * .92, fineKeep, 2.9, topTips);
                tips = frontTips * w.z + sideTips * w.x + topTips * w.y;
                return front * w.z + side * w.x + top * w.y;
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
                // Short combed pile. Broad locks stay visible at quiz size.
                float strandSpan = length(fwidth(p));
                half fineKeep = saturate(1.05 - strandSpan * 42.0);
                half tips;
                half pile = coatPile(p, n, fineKeep, tips);
                half fiber = (pile - .50) * lerp(.90, 1.0, fineKeep);
                half undercoat = pile - .46;
                half tuft = pile - .44;
                // Only the darkest face paint stays glossy. Cocoa feet and warm stripes keep fur.
                half shine = 1 - smoothstep(.04,.16,max(max(input.tint.r,input.tint.g),input.tint.b));
                half3 ambient = half3(.48,.51,.38);
                if (_High > .5)
                {
                    fiber = fiber * .90 + (pile - .50) * .10;
                    // Reuse the regional light probe for view-dependent glass reflections.
                    half2 probe = lerp(n.xy, reflect(-view,n).xy, shine);
                    ambient = tex2D(_Environment, float2(.5,.5)+probe*float2(.28,.19)).rgb;
                }
                // Quiz pixels still cover the short pile, so the coat does not fade to flat paint.
                half fade = saturate(1.58 - strandSpan * 1.15);
                fiber *= fade;
                undercoat *= fade;
                tuft *= fade;
                half maxc = max(max(input.tint.r,input.tint.g),input.tint.b);
                half minc = min(min(input.tint.r,input.tint.g),input.tint.b);
                half3 irisPaint = half3(.384, .188, .094);
                half iris = 1 - smoothstep(.035, .09, distance(input.tint, irisPaint));
                iris *= step(.96, p.y) * step(p.y, 1.38) * step(.40, -p.z);
                half blush = saturate((input.tint.r - input.tint.g - .10) / .18)
                           * saturate((input.tint.r - input.tint.b - .12) / .18)
                           * saturate((.20 - abs(input.tint.g - input.tint.b)) / .12)
                           * step(.40, input.tint.g);
                half catchlight = smoothstep(.90, .98, minc);
                half glass = saturate(max(shine, iris));
                half paint = saturate(max(glass, max(blush, catchlight)));
                half coatMask = 1 - paint;
                // Wing membranes are marked in vertex alpha. Coat paint stays on the body.
                half wingPaint = step(input.mark, .92) * step(.78, input.mark) * coatMask;
                // Soft grooves follow the combed pile. Eyes and membranes keep the mesh normal.
                float3 px = ddx(p);
                float3 py = ddy(p);
                half dx = ddx(pile);
                half dy = ddy(pile);
                float3 grad = px * dx / max(dot(px, px), 1e-8) + py * dy / max(dot(py, py), 1e-8);
                grad -= n * dot(n, grad);
                half3 coatN = normalize(n - grad * .012);
                n = normalize(lerp(n, coatN, coatMask * (1 - wingPaint) * .55));
                half3 coatTint = input.tint;
                fiber *= 1 - wingPaint * .86;
                tuft *= 1 - wingPaint * .86;
                undercoat *= 1 - wingPaint * .86;
                half luma = dot(coatTint, half3(.30,.59,.11));
                // Cream belly, muzzle and paw pads stay lighter, slightly fluffier fur.
                half belly = saturate((luma - .74) / .14) * saturate((coatTint.r - coatTint.b) / .16) * coatMask;
                fiber = lerp(fiber, fiber * .78, belly);
                // Light the coat from the surface. The pile only shifts the colour.
                half wrap = saturate((dot(n,key) + .62) / 1.62);
                half fillWrap = saturate((dot(n,fill) + .46) / 1.46);
                half furLight = .36 + .48 * wrap + .16 * fillWrap;
                half warmth = saturate(dot(n,key) * .34 + .58);
                half3 bounce = lerp(half3(.97,.94,.91), half3(1.02,1.01,.98), warmth);
                half3 felt = coatTint * bounce * furLight;
                // Low-contrast directional nap. Valleys darken only a little.
                half nap = (pile - .50) * fade * coatMask * (1 - wingPaint * .9);
                nap *= lerp(1.0, .48, belly);
                felt *= 1 + nap * .74;
                felt += coatTint * tips * fade * coatMask * (1 - wingPaint) * .08;
                felt *= 1 - saturate(.44 - pile) * fade * coatMask * (1 - wingPaint) * .16;
                half3 halfV = normalize(key + view);
                half aniso = pow(saturate(1.0 - abs(dot(normalize(float3(p.x * .22, -1, p.z * .05)), halfV))), 5.0);
                felt += coatTint * aniso * .045 * coatMask * (1 - wingPaint);
                felt += coatTint * pow(edge, 1.55) * .07 * coatMask;
                // Thin membranes pick up transmitted light and a soft rim, without coat scratches.
                half wing = wingPaint;
                // Thin membrane: light passes through, rim stays soft. No drawn veins.
                half through = saturate(.58 - dot(n, key) * .30);
                half wingLit = .54 + .30 * saturate(dot(n, key)) + .28 * through;
                felt = lerp(felt, coatTint * wingLit, wing);
                felt += coatTint * half3(.18, .20, .10) * wing * through * .22;
                felt += coatTint * wing * pow(edge, 1.08) * .22;
                felt *= 1 - wing * saturate(.62 - abs(p.x)) * .10;
                felt = lerp(felt, felt * half3(1.06,1.04,1.00) + coatTint * .10, belly * .64);
                // Downward paw faces stay a touch darker so the pads read as soft soles.
                half sole = coatMask * saturate(-n.y - .18) * saturate(.42 - p.y);
                felt *= 1 - sole * .10;
                felt += coatTint * ambient * (.12 - .04 * warmth);
                // Rim fuzz and a wide sheen. Tight highlights stay on dark face paint only.
                half fuzzNoise = .82 + .18 * saturate(fiber + .5);
                half fuzz = pow(edge, 1.28) * (.12 + .22 * saturate(n.y + .22)) * coatMask * fuzzNoise;
                felt += input.tint * half3(.055,.072,.095) * (1 - warmth) * occlusion;
                half kicker = saturate(dot(n, half3(.56,.66,.38))) * edge;
                half sheen = pow(saturate(dot(n, normalize(key + view))), 8) * .028;
                // Coat sheen stays wide and weak. A tight highlight reads as plastic.
                felt += half3(1,.90,.72) * (fuzz + .08 * kicker * coatMask + sheen * .40 * coatMask);
                felt += half3(1,.97,.94) * spec * (.86 * glass);
                // Glass depth stays on the eye paint, which remains part of the head.
                half skyBand = smoothstep(.08,.55,n.y) * (1 - smoothstep(.55,.98,n.y));
                felt += ambient * skyBand * glass * .40;
                half cornea = pow(saturate(dot(n, normalize(key + view))), 22) * glass;
                felt += half3(1,.98,.94) * cornea * 1.25;
                felt *= 1 - glass * .22 * pow(edge, 1.4);
                felt += half3(.62,.78,.98) * glass * pow(edge, 2.1) * .16;
                felt += half3(.20,.28,.40) * glass * saturate(-n.z) * .08;
                half irisRing = glass * smoothstep(.16, .58, edge) * (1 - smoothstep(.70, .98, edge));
                felt *= 1 - irisRing * .16;
                felt *= 1 - glass * .16 * edge;
                felt *= 1 - glass * .18 * saturate(.52 - n.y);
                felt *= 1 - shine * .16 * saturate(-n.z);
                felt = lerp(felt, felt * half3(1.22, 1.02, .86) + coatTint * .18, iris * .55);
                felt *= .78 + .22 * saturate(dot(n, view));
                // Eyes, nose and mouth stay on the head mesh; only their form lighting changes.
                half feature = paint * (1 - glass);
                half form = saturate(n.y * .55 + .42) * feature;
                felt *= 1 - form * .06;
                felt += input.tint * feature * saturate(dot(n, key)) * .18;
                half cavity = feature * saturate(-n.z * .28 + saturate(-n.y) * .72);
                felt *= 1 - cavity * .34;
                felt += input.tint * feature * saturate(n.z) * .14;
                felt += half3(1,.96,.92) * feature * pow(saturate(dot(n, normalize(key + view))), 22) * .28;
                felt *= 1 - feature * .10 * saturate(.42 - n.y);
                // Roll off highlights before writing the 8-bit stage, preserving the fur hue.
                half peak = max(felt.r, max(felt.g, felt.b));
                half excess = max(0, peak - .76);
                felt *= 1 - excess * excess / ((.24 + excess) * max(.76, peak));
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
                cotton += half3(1,.97,.94) * bead * spec * .68;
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
            Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
            Cull Off
            ZWrite On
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
                half blush = saturate((tint.r - tint.g - .10) / .18) * saturate((tint.r - tint.b - .12) / .18);
                half catchlight = smoothstep(.90, .98, minc);
                half canvas = saturate((tint.r - tint.b - .22) * 2.4) * saturate(tint.g - .52) * saturate(.92 - tint.b);
                half iris = 1 - smoothstep(.035, .09, distance(tint, half3(.384, .188, .094)));
                half coat = 1 - saturate(max(max(shine, blush), max(max(catchlight, canvas), iris)));
                #if !defined(SOFT_COAT) && !defined(PLUSH_FABRIC)
                coat = 0;
                #endif
                half nap = frac(sin(dot(floor(float2(input.vertex.x * 48.0, input.vertex.y * 18.0)), float2(127.1, 311.7))) * 43758.5453);
                half luma = dot(tint, half3(.30, .59, .11));
                half belly = saturate((luma - .72) / .16) * coat;
                half wing = step(input.color.a, .92) * step(.78, input.color.a);
                // Short silhouette fringe. Wing membranes stay smooth.
                float len = (.011 + .005 * nap + .004 * belly) * coat * (1 - wing);
                input.vertex.xyz += input.normal * len;
                o.pos = UnityObjectToClipPos(input.vertex);
                o.model = input.vertex.xyz;
                o.tint = tint;
                o.coat = coat;
                o.normal = UnityObjectToWorldNormal(input.normal);
                o.mark = input.color.a;
                return o;
            }
            fixed4 furFrag(FurOut input) : SV_Target
            {
                clip(input.coat - .42);
                float u = input.model.x * 48.0 + input.model.z * 5.0;
                float uid = floor(u);
                float uf = abs(u - uid - .5);
                half nap = frac(sin(dot(float2(uid, floor(input.model.y * 18.0)), float2(127.1, 311.7))) * 43758.5453);
                // Soft silhouette fringe. A sparse clip reads as separate spikes.
                clip(nap - uf * .78 - .08);
                half3 n = normalize(input.normal);
                half lit = .40 + .60 * saturate(dot(n, normalize(half3(-.65, .67, -.36))));
                half3 tip = input.tint * (lit + .10) + input.tint * .05;
                return fixed4(tip, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
