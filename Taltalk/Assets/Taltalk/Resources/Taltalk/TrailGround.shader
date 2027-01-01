Shader "Taltalk/TrailGround"
{
    Properties
    {
        _Zenith ("Sky", Color) = (.4,.77,1,1)
        _Region ("Region", Float) = 0
        _NextRegion ("Beyond gate", Float) = 0
        _High ("High detail", Float) = 0
        [NoScaleOffset] _Environment ("Panorama", 2D) = "black" {}
        [NoScaleOffset] _Vista ("Distant ridge", 2D) = "gray" {}
        [NoScaleOffset] _Soil ("Earth", 2D) = "white" {}
        [NoScaleOffset] _SoilDetail ("Earth XZ Roughness AO", 2D) = "gray" {}
        [NoScaleOffset] _Moss ("Moss", 2D) = "white" {}
        [NoScaleOffset] _MossDetail ("Moss XZ Roughness AO", 2D) = "gray" {}
        [NoScaleOffset] _Sand ("Sand", 2D) = "white" {}
        [NoScaleOffset] _SandDetail ("Sand XZ Roughness AO", 2D) = "gray" {}
        [NoScaleOffset] _Variation ("Warp, canopy and erosion", 2D) = "gray" {}
        _Breeze ("Ambient seconds", Float) = 0
        _Dome ("Sky dome", Float) = 0
        _Border ("Region boundary", Float) = 20
        _Beyond ("Next field", Color) = (.55, .78, .42, 1)
        _NextPath ("Next trail", Color) = (.96, .78, .54, 1)
        _Grass ("Season", Color) = (.56, .78, .35, 1)
        _Dust ("Path", Color) = (.94, .76, .48, 1)
        _Mist ("Horizon", Color) = (.6,.8,.97,1)
        _Walker ("Walker", Vector) = (0,0,0,0)
        _Visitor ("Visitor", Vector) = (0,0,0,0)
        _Gate ("Gate centre, width and angle", Vector) = (0,0,1,0)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _Environment, _Vista, _Soil, _Moss, _Sand, _Variation;
            sampler2D _SoilDetail, _MossDetail, _SandDetail;
            float4 _Environment_TexelSize;
            half3 _Grass, _Dust, _Mist, _Zenith, _Beyond, _NextPath;
            float _Region, _NextRegion, _High, _Breeze, _Dome, _Border;
            float4 _Walker, _Visitor, _Gate;
            struct Trail { float4 pos : SV_POSITION; float2 ground : TEXCOORD0; float3 eye : TEXCOORD1; };
            Trail vert(appdata_base v)
            {
                Trail o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.ground = v.vertex.xy * 78 + float2(0,6);
                o.eye = UnityWorldSpaceViewDir(mul(unity_ObjectToWorld,v.vertex).xyz);
                return o;
            }
            half3 panorama(float3 ray)
            {
                if (_Environment_TexelSize.z < 16)
                    return lerp(_Mist, _Zenith, smoothstep(-.02,.27,ray.y));
                float2 uv = float2(atan2(ray.x,ray.z), asin(clamp(ray.y,-1,1)))
                          * float2(.159154943,.318309886) + .5;
                // Match the fixed camera's viewing cone. Reuse the region painting already
                // loaded for fallback; the sky probe supplies indirect light and the poles.
                float2 window = float2(.5+(uv.x-.528)*3.52,.72+1.31*ray.y);
                half3 ridge = tex2Dlod(_Vista,float4(clamp(window,.002,.998),0,0)).rgb;
                half3 sky = tex2Dlod(_Environment,float4(uv,0,0)).rgb;
                return lerp(ridge,sky,.08+.92*smoothstep(.13,.4,ray.y));
            }

            half trailContact(float2 p, half jump)
            {
                // A short core under the feet and an offset, softer silhouette.
                float2 core = p * float2(1.42,2.08);
                float2 cast = (p - float2(.26,-.25)*(1+jump)) / (1+.31*jump);
                cast = float2(cast.x + cast.y, cast.x - cast.y) * float2(.94,.59);
                return .62 * exp2(-dot(core,core)*3.2) * (1-.85*jump)
                     + .46 * exp2(-dot(cast,cast)*2.25) * (1-.44*jump);
            }

            // Dielectric GGX distribution, Schlick visibility and Fresnel.
            // Keep the grazing-angle denominators finite on half precision GPUs.
            half gloss(half3 n, half3 l, half3 v, half roughness)
            {
                half3 h = normalize(l+v);
                half nh = saturate(dot(n,h));
                half nv = saturate(dot(n,v));
                half nl = saturate(dot(n,l));
                half a = roughness*roughness;
                half a2 = a*a;
                half d = nh*nh*(a2-1)+1;
                half k = .125*(roughness+1)*(roughness+1);
                half invG = lerp(nv,1,k)*lerp(nl,1,k);
                half f = 1-saturate(dot(v,h));
                half fresnel = .04 + .96*f*f*f*f*f;
                return min(.28, .25*a2*fresnel / max(.0001,d*d*invG));
            }
            fixed4 frag(Trail t) : SV_Target
            {
                // Both the dome and the far ground sample the same fixed ray.
                // Never pan the forest with the breeze or scroll it with the guide.
                float distanceToEye = length(t.eye);
                float3 view = t.eye / distanceToEye;
                UNITY_BRANCH if (_Dome > .5) return fixed4(panorama(-view),1);

                float2 p = t.ground;
                half4 terrain = tex2D(_Variation,p*.061);
                half4 wear = tex2D(_Variation,p*.207 + .32);
                float2 warped = p + (terrain.rg-.5)*.56;
                float edge = abs(p.x - .17*sin(p.y*.48)) - 1.78 - .12*sin(p.y*1.3)
                           + .75*(terrain.a-.5) + 1.09*(wear.a-.5);
                half grass = smoothstep(-.27,.17,edge);
                half blend = smoothstep(_Border-2,_Border+3,p.y + 3*(terrain.g-.5) + 2*(wear.a-.5));
                half desertHere = saturate(1-abs(_Region-1));
                half desertThere = saturate(1-abs(_NextRegion-1));
                half desert = lerp(desertHere,desertThere,blend);
                half jungle = lerp(saturate(_Region-2),saturate(_NextRegion-2),blend);
                half meadow = lerp(saturate(1-abs(_Region-2)),saturate(1-abs(_NextRegion-2)),blend);

                float2 soilUV = warped*.238;
                float2 mossUV = warped*.314 + .18;
                half3 albedo = tex2D(_Soil,soilUV).rgb;
                half4 material = tex2D(_SoilDetail,soilUV);
                albedo = lerp(albedo,tex2D(_Moss,mossUV).rgb,grass);
                material = lerp(material,tex2D(_MossDetail,mossUV),grass);
                // The branch is uniform across a draw, including at the gate.
                UNITY_BRANCH if (desertHere + desertThere > .5)
                {
                    float2 sandUV = warped*.215;
                    half3 sand = tex2D(_Sand,sandUV).rgb;
                    // Pale, compacted centre with deeper ochre sand on the sides.
                    sand *= lerp(half3(1.00,.93,.78),half3(.82,.70,.52),grass);
                    half grit = tex2D(_SandDetail,sandUV*1.7).g;
                    sand *= .88 + .18*grit;
                    // Wind ripples across the compacted path and the loose verge.
                    half ripple = sin(p.y * 7.4 + terrain.r * 3.6) * sin(p.x * 1.55 + wear.g);
                    sand *= 1 + .055 * ripple;
                    sand += (wear.r-.5)*half3(.06,.04,.02)*desert;
                    albedo = lerp(albedo,sand,desert);
                    material = lerp(material,tex2D(_SandDetail,sandUV),desert);
                }

                half3 tint = lerp(lerp(_Dust,_Grass,grass),lerp(_NextPath,_Beyond,grass),blend);
                #ifdef UNITY_COLORSPACE_GAMMA
                    // Approximate sRGB conversion for lighting on mobile gamma projects.
                    albedo *= albedo;
                    tint *= tint;
                #endif
                albedo *= .84 + .38*tint;
                albedo *= lerp(half3(1,1,1),half3(.65,.92,1.55),grass*jungle);
                albedo *= lerp(half3(1,1,1),half3(.94,.90,.78),desert*grass);
                albedo *= 1 + .41*(terrain.r-.5) + .24*(wear.g-.5) - .17*saturate(1-abs(edge)*2);
                albedo *= 1 - .08*desert*saturate(wear.b);

                half2 slope = (material.rg*2-1) * (1.1 + .32*desert);
                slope += desert * half2(.07 * sin(p.y * 7.4 + terrain.r * 3.6), .045 * cos(p.y * 7.4));
                half3 normal = normalize(half3(slope.x,sqrt(max(.01,1-dot(slope,slope))),slope.y));
                half3 lightDir = normalize(half3(-.57,.82,.48));
                half roughness = clamp(material.b-.15*jungle + .08*desert,.4,1);
                half sunlit = terrain.b + .47*(wear.b-.5);
                half specular = .014*(1-roughness);
                UNITY_BRANCH if (_High > .5)
                {
                    float2 drift = .006*float2(sin(_Breeze*.72),cos(_Breeze*.93));
                    half leaves = tex2D(_Variation,p*.376 + drift).b;
                    sunlit += .46*(leaves-.5);
                    specular = gloss(normal,lightDir,view,roughness);
                }
                half cover = 1 - desert - .78*meadow;
                half sun = lerp(1,smoothstep(.37,.65,sunlit),cover);
                sun *= 1 - .49*smoothstep(3.4,8,abs(p.x))*cover;
                half3 ambient = half3(.405,.466,.545) * (1-.14*jungle);
                half3 direct = half3(1.21,1.07,.87)*saturate(dot(normal,lightDir))*sun;
                half3 surface = (albedo * ambient + (albedo + specular) * direct) * material.a;

                // Rotate a soft cast shadow along with both wooden panels.
                float2 hinge = float2(_Gate.y - abs(p.x - .22), p.y - _Gate.x + .19);
                float reach = clamp(dot(hinge, _Gate.zw),0,_Gate.y);
                float2 delta = hinge - reach * _Gate.zw;
                surface *= 1 - .46 * saturate(_Gate.y) * exp2(-dot(delta,delta)*9);
                float2 visitor = (p - _Visitor.xy) / max(.01, _Visitor.w);
                half ring = 1-smoothstep(.014,.063,abs(length(visitor)-.91));
                surface = lerp(surface,half3(1,.71,.14),ring*_Visitor.z*.36);
                half guest = trailContact(visitor,saturate(_Walker.z*2.3));
                float2 paw = (float2(abs(visitor.x), visitor.y) - float2(.33,-.24)) * float2(5,6);
                guest += .25 * exp2(-dot(paw,paw)) * saturate(1 - _Walker.z * 5);
                half guide = trailContact(p-_Walker.xy,saturate(_Walker.w*2.3));
                surface *= (1-min(.91,guide)) * (1-min(.91,guest));
                if (_Region < .5)
                {
                    // TrailLight pairs are spaced twelve units apart, starting at z=-7.
                    float2 lamp = float2(abs(p.x)-4.7, frac((p.y+13)/12)*12-6);
                    half pool = saturate(1-dot(lamp,lamp)*.42);
                    surface += half3(.16,.075,.015)*pool*pool*(.85+.15*sin(_Breeze*4.4+p.y));
                }
                #ifdef UNITY_COLORSPACE_GAMMA
                    surface = sqrt(max(0,surface));
                #endif
                half mist = (1-exp2(-.031*max(0,distanceToEye-7)))*(.53 + .13*desert);
                surface = lerp(surface,_Mist,mist);
                UNITY_BRANCH if (distanceToEye>13)
                    surface = lerp(surface,panorama(-view),smoothstep(13,24,distanceToEye));
                return fixed4(surface,1);
            }
            ENDCG
        }
    }
    Fallback Off
}
