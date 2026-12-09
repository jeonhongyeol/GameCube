Shader "Taltalk/Toy"
{
    Properties { _Color ("Color", Color) = (1,1,1,1) }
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
            struct Output
            {
                float4 pos : SV_POSITION;
                half3 normal : TEXCOORD0;
                float3 model : TEXCOORD1;
            };
            Output vert(appdata_base input)
            {
                Output o;
                o.pos = UnityObjectToClipPos(input.vertex);
                o.normal = UnityObjectToWorldNormal(input.normal);
                o.model = input.vertex.xyz;
                return o;
            }
            fixed4 frag(Output input) : SV_Target
            {
                half3 n = normalize(input.normal);
                half3 key = normalize(half3(-.50,.72,-.48));
                half3 fill = normalize(half3(.76,.25,-.52));
                half3 view = half3(0,0,-1);
                half diffuse = .57 + .40 * saturate(dot(n,key)) + .18 * saturate(dot(n,fill));
                half rim = pow(saturate(1 - dot(n,view)), 3) * saturate(n.y + .35);
                half spec = pow(saturate(dot(n,normalize(key + view))), 23) * .22;
                half grain = sin(input.model.y * 96 + sin(input.model.x * 15 + input.model.z * 9) * 3);
                half variation = .98 + grain * .009 + input.model.y * .055;
                half3 surface = _Color.rgb * diffuse * variation;
                surface += half3(1,.87,.62) * (.075 * rim + spec);
                return fixed4(surface, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
