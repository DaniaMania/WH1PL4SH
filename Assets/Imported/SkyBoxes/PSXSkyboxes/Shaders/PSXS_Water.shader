// PSX Skyboxes demo: still water that mirrors the sky cube map (PSXSDemo sets the current sky's cube map).
Shader "Lime730/PSX Skyboxes/Water"
{
    Properties
    {
        [NoScaleOffset] _SkyCube ("Sky Cube Map", Cube) = "grey" {}
        _SkyRotation ("Sky Rotation (degrees)", Float) = 0
        _SkyExposure ("Sky Exposure", Range(0, 4)) = 1
        [MainTexture] _BaseMap ("Ripple Texture", 2D) = "grey" {}
        _WaterColor ("Water Color", Color) = (0.10, 0.13, 0.16, 1)
        _ReflectionGrazing ("Reflection (grazing)", Range(0, 1)) = 0.85
        _ReflectionTop ("Reflection (from above)", Range(0, 1)) = 0.35
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        TEXTURECUBE(_SkyCube);
        SAMPLER(sampler_SkyCube);
        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;
        float _SkyRotation;
        float _SkyExposure;
        float4 _WaterColor;
        float _ReflectionGrazing;
        float _ReflectionTop;
        CBUFFER_END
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

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half fog : TEXCOORD1;
            };

            Varyings vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 view = normalize(input.positionWS - GetCameraPositionWS());
                // A slow ripple of the normal from the (point sampled) ripple texture.
                float ripple = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.positionWS.xz / 6.0 + _Time.y * 0.01).r - 0.5;
                float3 n = normalize(float3(ripple * 0.06, 1.0, ripple * 0.04));
                float3 r = reflect(view, n);
                r.y = abs(r.y);
                // Same turn as the sky shader: sky axes are Unity axes mirrored on X.
                float3 s = float3(-r.x, r.y, r.z);
                float a = radians(_SkyRotation);
                s = float3(s.x * cos(a) - s.z * sin(a), s.y, s.x * sin(a) + s.z * cos(a));
                float3 sky = SAMPLE_TEXTURECUBE_LOD(_SkyCube, sampler_SkyCube, float3(-s.x, s.y, s.z), 0).rgb * _SkyExposure;
                float fresnel = lerp(_ReflectionTop, _ReflectionGrazing, pow(1.0 - abs(view.y), 3.0));
                float3 color = lerp(_WaterColor.rgb, sky, fresnel);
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

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            float4 vert(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half frag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
