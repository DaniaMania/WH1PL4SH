// PSX Skyboxes: full screen PS1 output for the demo (low resolution image + 15 bit color dither).
// Used by PSXSDemo on a UI RawImage that shows the point filtered low resolution camera texture.
Shader "Lime730/PSX Skyboxes/Screen"
{
    Properties
    {
        [PerRendererData] _MainTex ("Texture", 2D) = "white" {}
        _ColorDepth ("Color Depth", Range(2, 256)) = 32
        _DitherStrength ("Dither Strength", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" "PreviewType" = "Plane" }
        Cull Off
        ZWrite Off
        ZTest Always
        Blend Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _ColorDepth;
            float _DitherStrength;

            static const float BAYER4[16] = {
                0.0, 8.0, 2.0, 10.0,
                12.0, 4.0, 14.0, 6.0,
                3.0, 11.0, 1.0, 9.0,
                15.0, 7.0, 13.0, 5.0 };

            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 color = tex2D(_MainTex, i.uv).rgb;
                // Dither per virtual (low resolution) pixel, not per screen pixel.
                uint2 p = (uint2)floor(i.uv * _MainTex_TexelSize.zw) % 4;
                float threshold = (BAYER4[p.x + p.y * 4] + 0.5) / 16.0 - 0.5;
                float levels = max(_ColorDepth - 1.0, 1.0);
                // Quantize in display (gamma) space, like the PS1 frame buffer.
                float3 g = LinearToGammaSpace(color);
                g = saturate(floor(g * levels + 0.5 + threshold * _DitherStrength) / levels);
                return fixed4(GammaToLinearSpace(g), 1.0);
            }
            ENDCG
        }
    }
}
