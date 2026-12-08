// PSX Skyboxes demo: opaque PS1 style material for the demo terrain and props
// (vertex lit by the main light + ambient, vertex wobble, affine texture warp, ordered dither, point filtering, fog).
Shader "Lime730/PSX Skyboxes/Ground"
{
    Properties
    {
        [MainTexture] _BaseMap ("Albedo", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _SnapResolution ("Snap Resolution", Range(0, 1080)) = 240
        _AffineStrength ("Affine Strength", Range(0, 1)) = 1
        _DitherStrength ("Dither Strength", Range(0, 1)) = 1
        _ColorDepth ("Color Depth", Range(2, 256)) = 32
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        float4 _BaseColor;
        float _SnapResolution;
        float _AffineStrength;
        float _DitherStrength;
        float _ColorDepth;
        CBUFFER_END

        // Clip space position snapped to a low virtual resolution (the PS1 "wobble").
        float4 PSXSSnap(float3 positionOS)
        {
            float4 clip = TransformObjectToHClip(positionOS);
            if (_SnapResolution > 0.0 && clip.w > 0.0001)
            {
                float2 grid = float2(_SnapResolution * _ScreenParams.x / max(_ScreenParams.y, 1.0), _SnapResolution) * 0.5;
                clip.xy = round(clip.xy / clip.w * grid) / grid * clip.w;
            }
            return clip;
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            static const float BAYER4[16] = {
                0.0, 8.0, 2.0, 10.0,
                12.0, 4.0, 14.0, 6.0,
                3.0, 11.0, 1.0, 9.0,
                15.0, 7.0, 13.0, 5.0 };

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 affine : TEXCOORD0;
                float2 uv : TEXCOORD1;
                half3 light : TEXCOORD2;
                half fog : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                float4 clip = PSXSSnap(input.positionOS.xyz);
                o.positionCS = clip;
                float2 uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.uv = uv;
                // Perspective correct interpolation of (uv * w, w) divided back per pixel = screen space (affine) UVs.
                float w = max(abs(clip.w), 0.0001);
                o.affine = float3(uv * w, w);
                // Vertex lighting: main light (Lambert) + ambient, like the PS1's per vertex light.
                float3 n = TransformObjectToWorldNormal(input.normalOS);
                Light mainLight = GetMainLight();
                o.light = mainLight.color * saturate(dot(n, mainLight.direction)) + SampleSH(n);
                o.fog = ComputeFogFactor(clip.z);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float2 uv = lerp(input.uv, input.affine.xy / input.affine.z, _AffineStrength);
                float3 color = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).rgb * _BaseColor.rgb;
                uint2 p = (uint2)floor(input.positionCS.xy) % 4;
                float threshold = (BAYER4[p.x + p.y * 4] + 0.5) / 16.0 - 0.5;
                float levels = max(_ColorDepth - 1.0, 1.0);
                // Quantize the albedo in display (gamma) space, like the PS1 texture palettes.
                float3 g = LinearToSRGB(color);
                g = saturate(floor(g * levels + 0.5 + threshold * _DitherStrength) / levels);
                color = SRGBToLinear(g) * input.light;
                return half4(MixFog(color, input.fog), 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            float4 vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return PSXSSnap(positionOS.xyz);
            }

            half frag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings vert(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings o;
                o.positionCS = PSXSSnap(positionOS.xyz);
                o.normalWS = TransformObjectToWorldNormal(normalOS);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                return half4(NormalizeNormalPerPixel(input.normalWS), 0.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
