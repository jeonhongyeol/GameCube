Shader "Taltalk/TrailGround"
{
    Properties
    {
        _Zenith ("Sky", Color) = (.4,.77,1,1)
        _Region ("Region", Float) = 0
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
            half3 _Grass, _Dust, _Mist, _Zenith, _Beyond, _NextPath;
            float _Region, _Breeze, _Dome, _Border;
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
            half trailContact(float2 p)
            {
                p = (p - float2(.12,.07)) * float2(1.26,1.82);
                float r = dot(p,p);
                return .32 * exp2(-r * 2.2) + .24 * exp2(-r * 8);
            }
            fixed4 frag(Trail t) : SV_Target
            {
                if (_Dome > .5)
                {
                    float3 ray = normalize(-t.eye);
                    half3 sky = lerp(_Mist,_Zenith,smoothstep(-.02,.27,ray.y));
                    float2 q = ray.xz / max(.045,ray.y) + float2(.055,.012)*_Breeze;
                    float bank = sin(q.x*.78+sin(q.y)) + sin(q.y*1.6) + .29*cos(q.x*2.8-q.y);
                    half clouds = smoothstep(.77,1.55,bank)*smoothstep(.04,.15,ray.y);
                    half sun = saturate(dot(ray,normalize(float3(.76,.18,.67))));
                    half lining = smoothstep(.48,.96,bank) * (1-clouds) * smoothstep(.07,.2,ray.y);
                    sky = lerp(sky,half3(1,.99,.93),.74*clouds);
                    sky += half3(1,.87,.61) * (.12*lining*sun + (.41-.17*clouds)*pow(sun,68));
                    return fixed4(sky,1);
                }
                float2 p = t.ground;
                float distanceToEye = length(t.eye);
                float fade = 1 - smoothstep(6,19,distanceToEye);
                float edge = abs(p.x - .17*sin(p.y*.48)) - 1.78 - .12*sin(p.y*1.3);
                edge += fade*(.035*sin(p.y*9.3)+.02*cos(p.y*22));
                half grass = smoothstep(-.09,.09,edge);
                float wind = .42*sin(_Breeze*1.2+p.y*.4);
                float dapples = sin(p.x*2.1+p.y*.6+wind)*cos(p.y*1.6+wind) + .53*sin(p.y*3.4-p.x*1.9);
                float2 cell = frac(float2(p.x*6+p.y*2,p.y*8))-.5;
                half flecks = (1-smoothstep(.006,.061,dot(cell,cell))) * fade;
                half3 surface = lerp(_Dust,_Grass,grass);
                half blend = smoothstep(_Border-2,_Border+4,p.y+.84*sin(p.x*1.4));
                surface = lerp(surface,lerp(_NextPath,_Beyond,grass),blend);
                surface *= 1 + .044*dapples + .07*flecks - .11*saturate(1-abs(edge)*2.6);
                surface *= 1 - .25*smoothstep(3,10,abs(p.x)) - .10*smoothstep(.1,1.3,dapples);
                if (abs(_Region-1) < .5)
                {
                    // Wind ripples on the sand, fading before they alias at the horizon.
                    float ripple = sin(p.x*3.5+p.y*16+sin(p.x*3)+wind);
                    surface *= 1 + .066*ripple*grass*fade;
                }
                if (_Region > 2.5)
                    surface *= .93 + .1*cos(p.x*4+wind)*sin(p.y*4+wind)*fade;
                // Rotate a soft cast shadow along with both wooden panels.
                float2 hinge = float2(_Gate.y - abs(p.x - .22), p.y - _Gate.x - .19);
                float reach = clamp(dot(hinge, _Gate.zw),0,_Gate.y);
                float2 delta = hinge - reach * _Gate.zw;
                surface *= 1 - .23 * saturate(_Gate.y) * exp2(-dot(delta,delta)*9);
                float2 visitor = (p - _Visitor.xy) / max(.01, _Visitor.w);
                half ring = 1-smoothstep(.014,.063,abs(length(visitor)-.91));
                surface = lerp(surface,half3(1,.86,.39),ring*_Visitor.z);
                // The challenge ring fades on departure, but the cast shadow travels
                // with the animal. A jump spreads the penumbra and softens its centre.
                half airborne = saturate(_Walker.z * 2.3);
                half guest = trailContact(visitor / (1 + .38 * airborne)) * (1 - .53 * airborne);
                half leap = saturate(_Walker.w * 2.3);
                surface *= (1 - trailContact((p-_Walker.xy)/(1+.34*leap))*(1-.54*leap)) * (1 - guest);
                if (_Region < .5)
                {
                    // TrailLight pairs are spaced twelve units apart, starting at z=-7.
                    float2 lamp = float2(abs(p.x)-4.7, frac((p.y+13)/12)*12-6);
                    half pool = saturate(1-dot(lamp,lamp)*.42);
                    surface += half3(.21,.12,.032)*pool*pool*(.85+.15*sin(_Breeze*4.4+p.y));
                }
                return fixed4(lerp(surface,_Mist,.74*smoothstep(16,40,distanceToEye)),1);
            }
            ENDCG
        }
    }
    Fallback Off
}
