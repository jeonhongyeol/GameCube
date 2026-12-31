Shader "Taltalk/TrailGround"
{
    Properties
    {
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
            half3 _Grass, _Dust, _Mist;
            float4 _Walker, _Visitor;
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
                float2 p = t.ground;
                float distanceToEye = length(t.eye);
                float fade = 1 - smoothstep(6,19,distanceToEye);
                float edge = abs(p.x - .17*sin(p.y*.48)) - 1.78 - .12*sin(p.y*1.3);
                edge += fade*(.035*sin(p.y*9.3)+.02*cos(p.y*22));
                half grass = smoothstep(-.09,.09,edge);
                float dapples = sin(p.x*2.1+p.y*.6)*cos(p.y*1.6) + .53*sin(p.y*3.4-p.x*1.9);
                float2 cell = frac(float2(p.x*6+p.y*2,p.y*8))-.5;
                half flecks = (1-smoothstep(.006,.061,dot(cell,cell))) * fade;
                half3 surface = lerp(_Dust,_Grass,grass);
                surface *= 1 + .044*dapples + .07*flecks - .11*saturate(1-abs(edge)*2.6);
                surface *= 1 - .25*smoothstep(3,10,abs(p.x)) - .10*smoothstep(.1,1.3,dapples);
                float2 visitor = p - _Visitor.xy;
                half ring = 1-smoothstep(.014,.063,abs(length(visitor)-.91));
                surface = lerp(surface,half3(1,.86,.39),ring*_Visitor.z);
                surface *= 1 - trailContact(p-_Walker.xy) - trailContact(visitor)*_Visitor.z;
                return fixed4(lerp(surface,_Mist,.74*smoothstep(16,40,distanceToEye)),1);
            }
            ENDCG
        }
    }
    Fallback Off
}
