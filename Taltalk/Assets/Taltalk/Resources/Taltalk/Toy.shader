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
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            half _VertexPaint;
            struct Input { float4 vertex : POSITION; half3 normal : NORMAL; fixed4 color : COLOR; };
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
                Output o;
                o.pos = UnityObjectToClipPos(input.vertex);
                o.normal = UnityObjectToWorldNormal(input.normal);
                o.model = input.vertex.xyz;
                o.view = UnityWorldSpaceViewDir(mul(unity_ObjectToWorld, input.vertex).xyz);
                o.tint = lerp(_Color.rgb, input.color.rgb, _VertexPaint);
                return o;
            }
            fixed4 frag(Output input) : SV_Target
            {
                half3 n = normalize(input.normal);
                half3 key = normalize(half3(-.50,.72,-.48));
                half3 fill = normalize(half3(.76,.25,-.52));
                half3 view = normalize(input.view);
                half diffuse = .44 + .49 * saturate(dot(n,key) * .82 + .18) + .14 * saturate(dot(n,fill));
                half edge = saturate(1 - dot(n,view));
                half rim = edge * edge * edge * saturate(n.y + .43);
                half glossy = smoothstep(.68, 1, dot(n, normalize(key + view)));
                half coat = saturate(dot(n, normalize(key + view)));
                half spec = glossy * glossy * .12 + pow(coat, 52) * .14;
                half grain = sin(input.model.y * 32 + sin(input.model.x * 15 + input.model.z * 9) * 2);
                half variation = .98 + grain * .012;
                half3 shade = lerp(half3(.79,.78,.95), half3(1.10,1.03,.87), saturate(dot(n,key)*.6 + .44));
                half3 surface = input.tint * shade * diffuse * variation;
                surface += half3(1,.91,.72) * (.095 * rim + spec);
                return fixed4(surface, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
