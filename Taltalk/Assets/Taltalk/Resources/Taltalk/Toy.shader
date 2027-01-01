Shader "Taltalk/Toy"
{
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        [HideInInspector] _VertexPaint ("Vertex paint", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            CGPROGRAM
            #pragma multi_compile_local _ PLUSH_FABRIC MAPLE_SHELF SOFT_COAT CANOPY
            #pragma multi_compile_instancing
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            half _VertexPaint;
            #if defined(PLUSH_FABRIC)
            half4 _Fabric0, _Fabric1, _Fabric2, _Fabric3, _Fabric4, _Fabric5;
            #endif
            #if defined(CANOPY)
            float4 _Plant, _Wind, _Gust;
            #endif
            struct Input { float4 vertex : POSITION; half3 normal : NORMAL; fixed4 color : COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Output
            {
                float4 pos : SV_POSITION;
                half3 normal : TEXCOORD0;
                float3 model : TEXCOORD1;
                fixed3 tint : TEXCOORD2;
                float3 view : TEXCOORD3;
            };
            Output vert(Input input)
            {
                UNITY_SETUP_INSTANCE_ID(input);
                Output o;
                #if defined(CANOPY)
                // Linearized three-joint bend. Different phases travel through the same grove.
                float h = max(.01,_Plant.x);
                float3 lever = max(0, input.vertex.y - h * float3(0,.36,.70));
                float phase = .5 + .5 * sin(_Plant.z);
                float3 bend = lerp(_Wind.xyz, _Gust.xyz, phase) * _Plant.y;
                float lean = dot(bend,lever);
                float slope = dot(bend, smoothstep(0,h*.2,lever));
                input.vertex.x -= lean;
                input.vertex.z += lean * .45;
                input.normal.y += slope * (input.normal.x - .45 * input.normal.z);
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
                half3 key = normalize(half3(-.50,.72,-.48));
                half3 fill = normalize(half3(.76,.25,-.52));
                half3 view = normalize(input.view);
                half diffuse = .46 + .48 * saturate(dot(n,key) * .82 + .18) + .16 * saturate(dot(n,fill));
                half edge = saturate(1 - dot(n,view));
                half rim = edge * edge * edge * saturate(n.y + .45);
                half coat = saturate(dot(n, normalize(key + view)));
                half glossy = smoothstep(.66, 1, coat);
                half spec = glossy * glossy * .14 + pow(coat, 48) * .16;
                // Hemispherical light and a soft occlusion proxy on downward-facing folds.
                half occlusion = 1 - .18 * saturate(-n.y - .08);
                diffuse *= occlusion;
                #if defined(SOFT_COAT)
                // Broad cloth highlights and a cooler edge on the shadow side.
                half warmth = saturate(dot(n,key)*.54+.54);
                half3 bounce = lerp(half3(.82,.81,.94),half3(1.08,1.025,.95),warmth);
                half3 felt = input.tint * bounce * (.23 + .79 * diffuse);
                half shine = 1 - smoothstep(.08,.36,max(max(input.tint.r,input.tint.g),input.tint.b));
                // Gentle sky fill on the shaded side. Keep dark facial features
                // dark at grazing angles instead of drawing a bright halo around them.
                half fuzz = edge * edge * (.035 + .115 * saturate(n.y+.25)) * (1-.7*shine);
                felt += input.tint * half3(.042,.067,.10) * (1-warmth) * occlusion;
                half kicker = saturate(dot(n,half3(.68,.65,.33))) * edge;
                felt += half3(1,.89,.73) * (fuzz + .12*kicker*(1-shine) + spec * (.15+.55*shine));
                return fixed4(felt,1);
                #elif defined(CANOPY)
                half height = saturate(input.model.y / max(.01,_Plant.x));
                half3 leaf = input.tint * (.32 + .73 * diffuse);
                leaf *= lerp(half3(.56,.63,.69),half3(1.10,1.07,.92),sqrt(height));
                half sunThrough = saturate(dot(-n,key)) * height;
                leaf += input.tint * half3(.33,.23,.072) * sunThrough + half3(1,.96,.67)*.11*rim;
                return fixed4(lerp(leaf,half3(.76,.84,.88),.48*smoothstep(13,36,length(input.view))),1);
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
                #elif defined(PLUSH_FABRIC)
                // Object-space nap stays attached while the child turns the doll.
                float3 cell = floor(input.model * 142.0);
                float3 hash = frac(cell * float3(.1031, .1030, .0973));
                hash += dot(hash, hash.yzx + 33.33);
                half fleck = frac((hash.x + hash.y) * hash.z) - .5;
                half detail = 1 - smoothstep(.002,.012,length(fwidth(input.model)));
                half underChin = 1.0 - .19 * saturate(1.0 - abs(input.model.y + .185) * 7.0)
                                    * saturate(1.4 - abs(input.model.x) * 3.0);
                half3 cotton = input.tint * (.39 + .60 * diffuse + fleck * detail * .19) * underChin;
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
    }
    Fallback Off
}
