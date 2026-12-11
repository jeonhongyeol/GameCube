Shader "Taltalk/WritingWood"
{
    Properties
    {
        [PerRendererData] _MainTex ("Button texture", 2D) = "white" {}
        _FaceTint ("Face tint", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "CanUseSpriteAtlas"="True" }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct Input { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            struct Output { float4 vertex : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
            sampler2D _MainTex;
            fixed4 _FaceTint;

            Output vert(Input input)
            {
                Output output;
                output.vertex = UnityObjectToClipPos(input.vertex);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            fixed4 frag(Output input) : SV_Target
            {
                fixed4 wood = tex2D(_MainTex, input.uv);
                // The warm wood border is more saturated than the ivory inset face.
                half face = smoothstep(.56, .83, wood.b / max(.01, wood.r)) * smoothstep(.38, .73, wood.g);
                wood.rgb *= lerp(fixed3(1, 1, 1), _FaceTint.rgb, face);
                return wood * input.color;
            }
            ENDCG
        }
    }
}
