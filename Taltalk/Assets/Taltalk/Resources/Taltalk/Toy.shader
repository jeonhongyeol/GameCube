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
                // Soft short pile. _Detail is a high-contrast scratch grain, so the coat
                // uses a smooth combed noise instead of that texture.
                float2 pileP = float2(p.x * 168.0 + p.z * 18.0, p.y * 96.0 + p.z * 8.0);
                pileP.x += .35 * sin(p.y * 9.0 + p.x * 4.0);
                float2 pileI = floor(pileP);
                float2 pileF = frac(pileP);
                pileF = pileF * pileF * (3.0 - 2.0 * pileF);
                float pileA = frac(sin(dot(pileI, float2(127.1, 311.7))) * 43758.5453);
                float pileB = frac(sin(dot(pileI + float2(1, 0), float2(127.1, 311.7))) * 43758.5453);
                float pileC = frac(sin(dot(pileI + float2(0, 1), float2(127.1, 311.7))) * 43758.5453);
                float pileD = frac(sin(dot(pileI + float2(1, 1), float2(127.1, 311.7))) * 43758.5453);
                half pile = lerp(lerp(pileA, pileB, pileF.x), lerp(pileC, pileD, pileF.x), pileF.y) - .5;
                float2 clumpP = float2(p.x * 28.0 + p.z * 4.0, p.y * 18.0);
                float2 clumpI = floor(clumpP);
                float2 clumpF = frac(clumpP);
                clumpF = clumpF * clumpF * (3.0 - 2.0 * clumpF);
                float clumpA = frac(sin(dot(clumpI, float2(127.1, 311.7))) * 43758.5453);
                float clumpB = frac(sin(dot(clumpI + float2(1, 0), float2(127.1, 311.7))) * 43758.5453);
                float clumpC = frac(sin(dot(clumpI + float2(0, 1), float2(127.1, 311.7))) * 43758.5453);
                float clumpD = frac(sin(dot(clumpI + float2(1, 1), float2(127.1, 311.7))) * 43758.5453);
                half clump = lerp(lerp(clumpA, clumpB, clumpF.x), lerp(clumpC, clumpD, clumpF.x), clumpF.y) - .5;
                half fiber = pile * .78 + clump * .18;
                half undercoat = clump * .22;
                half tuft = clump * .34;
                // Only the darkest face paint stays glossy. Cocoa feet and warm stripes keep fur.
                half shine = 1 - smoothstep(.04,.16,max(max(input.tint.r,input.tint.g),input.tint.b));
                half3 ambient = half3(.48,.51,.38);
                if (_High > .5)
                {
                    float2 fineP = pileP * 1.55 + float2(.37, .19);
                    float2 fineI = floor(fineP);
                    float2 fineF = frac(fineP);
                    fineF = fineF * fineF * (3.0 - 2.0 * fineF);
                    float fineA = frac(sin(dot(fineI, float2(127.1, 311.7))) * 43758.5453);
                    float fineB = frac(sin(dot(fineI + float2(1, 0), float2(127.1, 311.7))) * 43758.5453);
                    float fineC = frac(sin(dot(fineI + float2(0, 1), float2(127.1, 311.7))) * 43758.5453);
                    float fineD = frac(sin(dot(fineI + float2(1, 1), float2(127.1, 311.7))) * 43758.5453);
                    half finer = lerp(lerp(fineA, fineB, fineF.x), lerp(fineC, fineD, fineF.x), fineF.y) - .5;
                    fiber = fiber * .86 + finer * .22;
                    // Reuse the regional light probe for view-dependent glass reflections.
                    half2 probe = lerp(n.xy, reflect(-view,n).xy, shine);
                    ambient = tex2D(_Environment, float2(.5,.5)+probe*float2(.28,.19)).rgb;
                }
                // Soften the nap when a pixel covers a wide patch of the model.
                half fade = saturate(1.45 - length(fwidth(p)) * 1.6);
                fiber *= fade;
                undercoat *= fade;
                tuft *= fade;
                half maxc = max(max(input.tint.r,input.tint.g),input.tint.b);
                half minc = min(min(input.tint.r,input.tint.g),input.tint.b);
                half iris = saturate((.60 - maxc) / .22) * saturate((maxc - .34) / .10);
                half blush = saturate((input.tint.r - input.tint.g - .10) / .18)
                           * saturate((input.tint.r - input.tint.b - .12) / .18)
                           * saturate((.20 - abs(input.tint.g - input.tint.b)) / .12);
                half catchlight = smoothstep(.90, .98, minc);
                half paint = saturate(max(shine, max(iris, max(blush, catchlight))));
                half coatMask = 1 - paint;
                // Wing membranes keep the short coat and pick up a transmitted edge light.
                half greenWing = step(input.tint.r + .02, input.tint.g) * step(input.tint.b + .06, input.tint.g);
                half wingPaint = saturate((abs(p.x) - .50) * 4.2) * saturate((p.y - .42) * 3.0) * saturate((1.36 - p.y) * 3.0) * coatMask * greenWing;
                half3 coatTint = lerp(input.tint, half3(.48, .66, .32), wingPaint * .18);
                half luma = dot(coatTint, half3(.30,.59,.11));
                // Cream belly, muzzle and paw pads stay lighter, slightly fluffier fur.
                half belly = saturate((luma - .74) / .14) * saturate((coatTint.r - coatTint.b) / .16) * coatMask;
                fiber = lerp(fiber, fiber * .62, belly);
                // A small strand tilt is enough. Large normal swings read as carved grooves.
                half3 strand = normalize(n + half3(fiber * .28, tuft * .16, undercoat * .10) * coatMask);
                half wrap = saturate((dot(strand,key) + .68) / 1.68);
                half fillWrap = saturate((dot(strand,fill) + .52) / 1.52);
                half formLight = saturate((dot(n,key) + .46) / 1.46);
                half furLight = (.34 + .46 * wrap + .16 * fillWrap) * lerp(1, .92 + .08 * formLight, coatMask);
                half warmth = saturate(dot(n,key) * .34 + .58);
                half3 bounce = lerp(half3(.97,.94,.91), half3(1.02,1.01,.98), warmth);
                half3 felt = coatTint * bounce * (.22 + .74 * furLight);
                // Low-contrast directional nap. Valleys darken only a little.
                half breakup = (fiber * .12 + tuft * .04 + undercoat * .03) * coatMask;
                felt *= 1 + breakup;
                felt *= 1 - coatMask * saturate(-fiber) * .05;
                felt += coatTint * pow(edge, 1.55) * .07 * coatMask;
                // Wings keep the same short coat. Backlight shows through the thin membrane.
                half wing = wingPaint;
                felt = lerp(felt, felt * .78 + coatTint * .22, wing);
                felt += coatTint * half3(.12, .18, .07) * wing * saturate(-dot(n, key) + .52);
                felt += coatTint * half3(.10, .14, .06) * wing * pow(edge, 1.25);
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
                felt += half3(1,.97,.94) * spec * (.86 * shine);
                // Glass depth stays on the dark eye paint, which remains part of the head.
                half skyBand = smoothstep(.10,.58,n.y) * (1 - smoothstep(.58,.98,n.y));
                felt += ambient * skyBand * shine * .32;
                half cornea = pow(saturate(dot(n, normalize(key + view))), 18) * shine;
                felt += half3(1,.98,.94) * cornea * .64;
                felt *= 1 - shine * .06 * edge;
                felt *= 1 - shine * .14 * saturate(.46 - n.y);
                felt *= 1 - shine * .08 * saturate(-n.z);
                // Eyes, nose and mouth stay on the head mesh; only their form lighting changes.
                half form = saturate(n.y * .42 + .50) * paint;
                felt *= 1 - form * .08;
                felt += input.tint * paint * saturate(dot(n, key)) * .12;
                half cavity = paint * (1 - shine) * saturate(-n.z);
                felt *= 1 - cavity * .22;
                felt += input.tint * paint * (1 - shine) * saturate(n.z) * .06;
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
                half coat = 1 - saturate(max(max(shine, blush), max(catchlight, canvas)));
                #if !defined(SOFT_COAT) && !defined(PLUSH_FABRIC)
                coat = 0;
                #endif
                float2 napP = float2(input.vertex.x * 140.0 + input.vertex.z * 12.0, input.vertex.y * 88.0);
                half nap = frac(sin(dot(floor(napP), float2(127.1, 311.7))) * 43758.5453);
                half luma = dot(tint, half3(.30, .59, .11));
                half belly = saturate((luma - .72) / .16) * coat;
                // Short silhouette fringe. Cream belly and paws grow a little farther.
                float len = (.014 + .008 * nap + .006 * belly) * coat;
                input.vertex.xyz += input.normal * len;
                o.pos = UnityObjectToClipPos(input.vertex);
                o.model = input.vertex.xyz;
                o.tint = tint;
                o.coat = coat;
                o.normal = UnityObjectToWorldNormal(input.normal);
                return o;
            }
            fixed4 furFrag(FurOut input) : SV_Target
            {
                clip(input.coat - .42);
                float2 napP = float2(input.model.x * 140.0 + input.model.z * 12.0, input.model.y * 88.0);
                half nap = frac(sin(dot(floor(napP), float2(127.1, 311.7))) * 43758.5453);
                // Short dense fringe. A sparse cut leaves gaps along the outline.
                clip(nap - .28);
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
