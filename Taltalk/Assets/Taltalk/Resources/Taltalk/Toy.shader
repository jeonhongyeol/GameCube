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
            #pragma multi_compile_local _ PLUSH_FABRIC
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
                half diffuse = .46 + .48 * saturate(dot(n,key) * .82 + .18) + .16 * saturate(dot(n,fill));
                half edge = saturate(1 - dot(n,view));
                half rim = edge * edge * edge * saturate(n.y + .45);
                half glossy = smoothstep(.66, 1, dot(n, normalize(key + view)));
                half coat = saturate(dot(n, normalize(key + view)));
                half spec = glossy * glossy * .14 + pow(coat, 48) * .16;
                #if defined(PLUSH_FABRIC)
                // Object-space nap stays attached while the child turns the doll.
                float3 cell = floor(input.model * 285.0);
                float3 hash = frac(cell * float3(.1031, .1030, .0973));
                hash += dot(hash, hash.yzx + 33.33);
                half fleck = frac((hash.x + hash.y) * hash.z) - .5;
                half detail = saturate(1.0 - length(fwidth(input.model)) * 48.0);
                half3 cotton = input.tint * (.64 + .36 * diffuse + fleck * detail * .14);
                cotton += half3(1, .88, .80) * (.18 * edge * edge + .035 * spec);
                return fixed4(cotton, 1);
                #endif
                half grain = sin(input.model.y * 32 + sin(input.model.x * 15 + input.model.z * 9) * 2);
                half variation = .985 + grain * .011;
                half3 shade = lerp(half3(.83,.81,.94), half3(1.11,1.04,.89), saturate(dot(n,key)*.6 + .45));
                half3 surface = input.tint * shade * diffuse * variation;
                surface += half3(1,.93,.76) * (.11 * rim + spec);
                return fixed4(surface, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
