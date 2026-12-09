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
            struct Output { float4 pos : SV_POSITION; half3 normal : TEXCOORD0; };
            Output vert(appdata_base input)
            {
                Output o;
                o.pos = UnityObjectToClipPos(input.vertex);
                o.normal = UnityObjectToWorldNormal(input.normal);
                return o;
            }
            fixed4 frag(Output input) : SV_Target
            {
                half3 n = normalize(input.normal);
                half3 light = normalize(half3(-.44,.77,-.52));
                half diffuse = .63 + .36 * saturate(dot(n, light));
                half spec = .24 * pow(saturate(dot(n, normalize(light + half3(0,0,-1)))), 17);
                return fixed4(_Color.rgb * diffuse + spec, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
