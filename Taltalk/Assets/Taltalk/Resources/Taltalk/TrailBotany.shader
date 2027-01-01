Shader "Taltalk/TrailBotany"
{
    Properties
    {
        _MainTex ("Bark and foliage", 2D) = "white" {}
        _Seconds ("Breeze", Float) = 0
        _Mist ("Horizon", Color) = (.84,.89,.72,1)
    }
    SubShader
    {
        Tags { "Queue"="AlphaTest" "RenderType"="TransparentCutout" }
        Cull Off
        ZWrite On
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float _Seconds;
            half3 _Mist;
            struct Input
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
                fixed4 color : COLOR;
            };
            struct Output
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 light : TEXCOORD1;
            };
            Output vert(Input v)
            {
                Output o;
                float phase = dot(v.vertex.xz, float2(.73, .51));
                float sway = .055 * v.color.a * sin(_Seconds * 1.68 + phase);
                v.vertex.xz += float2(sway, .28 * sway);
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                o.light.rgb = v.color.rgb;
                o.light.a = .62 * smoothstep(13, 35, o.pos.w);
                return o;
            }
            fixed4 frag(Output i) : SV_Target
            {
                fixed4 texel = tex2D(_MainTex, i.uv);
                clip(texel.a - .33);
                return fixed4(lerp(texel.rgb * i.light.rgb, _Mist, i.light.a), 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
