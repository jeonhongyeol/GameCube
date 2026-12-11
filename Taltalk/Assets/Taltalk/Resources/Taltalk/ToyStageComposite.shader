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
            #include "UnityCG.cginc"
            sampler2D _MainTex;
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
                return fixed4(stage.rgb * input.color.rgb * input.color.a, stage.a * input.color.a);
            }
            ENDCG
        }
    }
    Fallback Off
}
