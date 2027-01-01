Shader "Taltalk/CanopyShade"
{
    Properties { _MainTex ("Leaf atlas", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent-8" "RenderType"="Transparent" }
        Cull Off
        ZWrite Off
        Blend DstColor Zero
        ColorMask RGB
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Seconds;
            struct Shadow { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
            Shadow vert(appdata_base v)
            {
                Shadow o;
                v.vertex.x += .034*sin(_Seconds*1.68+dot(v.vertex.xz,float2(.73,.51)));
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                return o;
            }
            fixed4 frag(Shadow i) : SV_Target
            {
                half coverage = tex2Dbias(_MainTex, float4(i.uv,0,1.35)).a;
                return fixed4(1 - coverage*half3(.103,.088,.065),1);
            }
            ENDCG
        }
    }
    Fallback Off
}
