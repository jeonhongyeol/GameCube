Shader "Taltalk/ToyStageComposite"
{
    Properties { [PerRendererData] _MainTex ("Stage", 2D) = "black" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend One OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_local _ SOFT_BLOOM
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            half3 highlight(float2 uv)
            {
                half3 c = tex2D(_MainTex, uv).rgb;
                return c * smoothstep(.72, 1, dot(c,half3(.27,.65,.08)));
            }
            struct Output { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            Output vert(appdata_full input)
            {
                Output o;
                o.pos = UnityObjectToClipPos(input.vertex);
                o.uv = input.texcoord.xy;
                o.color = input.color;
                return o;
            }
            fixed4 frag(Output input) : SV_Target
            {
                fixed4 stage = tex2D(_MainTex, input.uv);
                // Stay premultiplied: no coloured fringe over illustrated scenes or UI.
                half3 c = stage.rgb;
                half luma = dot(c,half3(.27,.65,.08));
                c = lerp(luma.xxx,c,.965);
                c += c * (stage.a-c) * (c-.42*stage.a) * .26;
                c *= half3(1.018,1.004,.974);
                #if defined(SOFT_BLOOM)
                float2 d = abs(_MainTex_TexelSize.xy) * 2.5;
                half3 light = highlight(input.uv + d) + highlight(input.uv - d)
                    + highlight(input.uv + float2(d.x,-d.y)) + highlight(input.uv + float2(-d.x,d.y));
                c += light * .049 * (stage.a - saturate(luma));
                #endif
                stage.rgb = min(c,stage.a);
                return fixed4(stage.rgb * input.color.rgb * input.color.a, stage.a * input.color.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
