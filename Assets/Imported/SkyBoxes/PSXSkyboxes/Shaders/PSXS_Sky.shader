// PSX Skyboxes: PS1 style sky from a cube map (point filtered, no mipmaps), with optional animation layers.
// Static skies use only the cube map; the animated versions turn on some of:
//   clouds     a tileable cloud layer drifting over the sky (flat ceiling projection)
//   twinkle    bright texels (stars) flicker, each with its own phase; a disc (the moon) can be excluded
//   lightning  flashes over the whole sky with a jagged bolt (PSXSDemo.SkyFlash mirrors the envelope)
//   particles  snow, rain, ash, sand or embers drifting in front of the sky
//   wave       the upper sky ripples sideways (aurora curtains, dreams)
//   rotate     the whole sky turns slowly about the vertical axis
// Same shader and parameters as the Godot version (psx_sky.gdshader). The math runs in sky axes (right handed,
// -Z north, +X east): Unity's view direction is mirrored on X, and the Unity cube maps are mirrored to match.
// Use it as the Skybox Material (Window > Rendering > Lighting > Environment).
Shader "Lime730/PSX Skyboxes/Sky"
{
    Properties
    {
        [NoScaleOffset] _SkyCube ("Sky Cube Map", Cube) = "grey" {}
        _Tint ("Tint", Color) = (1, 1, 1, 1)
        _Exposure ("Exposure", Range(0, 4)) = 1
        _Rotation ("Rotation (degrees)", Range(-180, 180)) = 0
        [Toggle] _Animate ("Animate", Float) = 0
        _RotateSpeed ("Rotate Speed (deg/s)", Float) = 0

        [Header(Clouds)]
        [NoScaleOffset] _CloudTex ("Cloud Texture", 2D) = "black" {}
        _CloudColor ("Cloud Color", Color) = (1, 1, 1, 1)
        _CloudOpacity ("Cloud Opacity", Range(0, 1)) = 0
        _CloudCoverage ("Cloud Coverage", Range(0, 1)) = 0.5
        _CloudSpeed ("Cloud Speed", Float) = 1
        _CloudScale ("Cloud Scale", Float) = 1

        [Header(Twinkle)]
        _TwinkleAmount ("Twinkle Amount", Range(0, 1)) = 0
        _TwinkleThreshold ("Twinkle Threshold", Range(0, 1)) = 0.4
        _TwinkleSpeed ("Twinkle Speed", Float) = 3
        _TwinkleExclude ("Twinkle Exclude (dir xyz, cos radius)", Vector) = (0, 1, 0, 2)

        [Header(Lightning)]
        _LightningStrength ("Lightning Strength", Range(0, 4)) = 0
        _LightningInterval ("Lightning Interval (s)", Float) = 5
        _LightningColor ("Lightning Color", Color) = (0.85, 0.87, 1, 1)

        [Header(Particles)]
        [Enum(None,0,Snow,1,Rain,2,Ash,3,Sand,4,Embers,5)] _ParticleKind ("Particle Kind", Float) = 0
        _ParticleColor ("Particle Color", Color) = (1, 1, 1, 1)
        _ParticleDensity ("Particle Density", Range(0, 1)) = 0.5
        _ParticleSpeed ("Particle Speed", Float) = 1

        [Header(Wave)]
        _WaveStrength ("Wave Strength", Range(0, 0.2)) = 0
        _WaveBand ("Wave Band (min, max elevation)", Vector) = (10, 70, 0, 0)
        _WaveSpeed ("Wave Speed", Float) = 0.5
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURECUBE(_SkyCube);
            SAMPLER(sampler_SkyCube);
            TEXTURE2D(_CloudTex);
            SAMPLER(sampler_CloudTex);
            float4 _SkyCube_TexelSize;

            CBUFFER_START(UnityPerMaterial)
            float4 _Tint;
            float _Exposure;
            float _Rotation;
            float _Animate;
            float _RotateSpeed;
            float4 _CloudColor;
            float _CloudOpacity;
            float _CloudCoverage;
            float _CloudSpeed;
            float _CloudScale;
            float _TwinkleAmount;
            float _TwinkleThreshold;
            float _TwinkleSpeed;
            float4 _TwinkleExclude;
            float _LightningStrength;
            float _LightningInterval;
            float4 _LightningColor;
            float _ParticleKind;
            float4 _ParticleColor;
            float _ParticleDensity;
            float _ParticleSpeed;
            float _WaveStrength;
            float4 _WaveBand;
            float _WaveSpeed;
            CBUFFER_END

            // Set by scripts that drive the time (the demo keeps the lightning in sync with the scene light):
            // x = time, y > 0.5 = use x instead of _Time.y.
            float4 _PSXS_TimeOverride;

            static const float PSXS_PI = 3.14159265;

            float psx_mod(float x, float y) { return x - y * floor(x / y); }

            float psx_hash(float3 p)
            {
                p = frac(p * float3(0.1031, 0.1030, 0.0973));
                p += dot(p, p.yxz + 33.33);
                return frac((p.x + p.y) * p.z);
            }

            float psx_hash1(float n) { return frac(sin(n * 12.9898) * 43758.5453); }

            // Lightning envelope: one strike per interval at a random moment, a flash and a weaker second flicker.
            float psx_sky_flash(float t, float interval)
            {
                float k = floor(t / interval);
                // Golden ratio sequence: the same strike times in float (shader) and double (scripts) math.
                float dt = t - k * interval - frac(k * 0.6180339887 + 0.31) * interval * 0.6;
                float f = dt >= 0.0 ? exp(-dt * 9.0) : 0.0;
                float d2 = dt - 0.18;
                f += d2 >= 0.0 ? 0.7 * exp(-d2 * 12.0) : 0.0;
                return min(f, 1.0);
            }

            float3 rotate_y(float3 d, float a)
            {
                float c = cos(a), s = sin(a);
                return float3(d.x * c - d.z * s, d.y, d.x * s + d.z * c);
            }

            // Integer texel id of a cube map direction (face, column, row): twinkle phases stay per texel.
            float3 cube_texel(float3 d, float size)
            {
                float3 a = abs(d);
                float2 st;
                float face;
                if (a.x >= a.y && a.x >= a.z) { face = d.x > 0.0 ? 0.0 : 1.0; st = d.zy / a.x; }
                else if (a.y >= a.z) { face = d.y > 0.0 ? 2.0 : 3.0; st = d.xz / a.y; }
                else { face = d.z > 0.0 ? 4.0 : 5.0; st = d.xy / a.z; }
                return float3(face, floor((st * 0.5 + 0.5) * size));
            }

            float3 sample_sky(float3 s)
            {
                // Sky axes -> Unity axes (the Unity cube maps are mirrored east-west).
                return SAMPLE_TEXTURECUBE_LOD(_SkyCube, sampler_SkyCube, float3(-s.x, s.y, s.z), 0).rgb;
            }

            float4 particles(float3 d, float t)
            {
                int kind = (int)round(_ParticleKind);
                if (kind == 0 || d.y < -0.2)
                    return 0;
                float az = atan2(d.x, -d.z);
                float el = asin(clamp(d.y, -1.0, 1.0));
                // 180 cells around the horizon keep the pattern continuous across the azimuth wrap.
                float cell = 2.0 * PSXS_PI / 180.0;
                float2 vel;
                float2 shape;
                float size;
                if (kind == 1) { vel = float2(0.004, -0.035); shape = float2(1.0, 1.0); size = 0.10; }
                else if (kind == 2) { vel = float2(0.006, -0.50); shape = float2(1.0, 0.10); size = 0.05; }
                else if (kind == 3) { vel = float2(0.010, -0.020); shape = float2(1.0, 0.7); size = 0.09; }
                else if (kind == 4) { vel = float2(0.22, -0.004); shape = float2(0.12, 1.0); size = 0.05; }
                else { vel = float2(0.006, 0.040); shape = float2(1.0, 1.0); size = 0.06; }
                float alpha = 0.0;
                [unroll]
                for (int layer = 0; layer < 2; layer++)
                {
                    float fl = (float)layer;
                    float scale = 1.0 + fl * 0.6;
                    float2 p = float2(az, el) / cell * scale - vel * _ParticleSpeed * t / cell * (1.0 - fl * 0.35);
                    if (kind == 1 || kind == 3)
                        p.x += sin(t * 0.8 + p.y * 0.35 + fl * 2.0) * 0.35;
                    float2 id = floor(p);
                    id.x = psx_mod(id.x, 180.0 * scale);
                    float2 f = frac(p);
                    float h = psx_hash(float3(id, fl + 7.0));
                    float2 pos = float2(psx_hash(float3(id, fl + 13.0)), psx_hash(float3(id, fl + 29.0))) * 0.7 + 0.15;
                    float2 q = (f - pos) * shape;
                    float on = step(h, _ParticleDensity) * step(length(q), size);
                    alpha = max(alpha, on * (1.0 - fl * 0.35));
                }
                float fade = smoothstep(-0.2, -0.02, d.y) * (1.0 - smoothstep(0.55, 0.85, d.y));
                return float4(_ParticleColor.rgb, alpha * fade * _ParticleColor.a);
            }

            float3 psx_sky(float3 eye, float t, bool animated)
            {
                float3 d = rotate_y(eye, radians(_Rotation + (animated ? _RotateSpeed * t : 0.0)));
                if (animated && _WaveStrength > 0.0)
                {
                    float el = degrees(asin(clamp(d.y, -1.0, 1.0)));
                    float m = smoothstep(_WaveBand.x, _WaveBand.x + 8.0, el) * (1.0 - smoothstep(_WaveBand.y - 8.0, _WaveBand.y, el));
                    float az = atan2(d.x, -d.z);
                    d = rotate_y(d, _WaveStrength * m * sin(az * 5.0 + el * 0.12 + t * _WaveSpeed * 2.0));
                }
                float3 color = sample_sky(d);
                if (!animated)
                    return color;
                if (_TwinkleAmount > 0.0 && dot(d, _TwinkleExclude.xyz) < _TwinkleExclude.w)
                {
                    float luma = dot(color, float3(0.299, 0.587, 0.114));
                    float3 id = cube_texel(d, _SkyCube_TexelSize.z);
                    float phase = psx_hash(id) * 6.2832;
                    float rate = 0.6 + psx_hash(id + 17.0) * 0.8;
                    float k = 0.5 + 0.5 * sin(t * _TwinkleSpeed * rate + phase);
                    color *= 1.0 - _TwinkleAmount * smoothstep(_TwinkleThreshold, _TwinkleThreshold + 0.1, luma) * k;
                }
                if (_CloudOpacity > 0.0 && eye.y > 0.0)
                {
                    float2 uv = eye.xz / (eye.y + 0.12) * 0.22 * _CloudScale + float2(1.0, 0.35) * t * _CloudSpeed * 0.006;
                    // Godot samples textures with V down, Unity with V up: flip so both show the same clouds.
                    float n = SAMPLE_TEXTURE2D_LOD(_CloudTex, sampler_CloudTex, float2(uv.x, -uv.y), 0).r;
                    float a = smoothstep(1.0 - _CloudCoverage, 1.0 - _CloudCoverage + 0.3, n) * smoothstep(0.0, 0.15, eye.y);
                    color = lerp(color, _CloudColor.rgb, a * _CloudOpacity);
                }
                if (_LightningStrength > 0.0)
                {
                    float flash = psx_sky_flash(t, _LightningInterval);
                    float luma = dot(color, float3(0.299, 0.587, 0.114));
                    color += _LightningColor.rgb * flash * _LightningStrength * (0.18 + luma * 1.5);
                    // The bolt: a jagged line from the cloud base down to the horizon at this strike's azimuth.
                    float k = floor(t / _LightningInterval);
                    float az = atan2(eye.x, -eye.z);
                    float el = asin(clamp(eye.y, -1.0, 1.0));
                    float x = psx_hash1(k + 3.7) * 6.2832 - PSXS_PI + 0.05 * sin(el * 41.0 + k) + 0.025 * sin(el * 97.0 + k * 3.0);
                    float dx = abs(psx_mod(az - x + PSXS_PI, 2.0 * PSXS_PI) - PSXS_PI) * cos(el);
                    float bolt = step(dx, 0.0045) * step(0.0, el) * step(el, 0.42);
                    color = lerp(color, _LightningColor.rgb, bolt * step(0.25, flash));
                }
                float4 p = particles(eye, t);
                return lerp(color, p.rgb, p.a);
            }

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes input)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                o.dir = input.positionOS.xyz;
                return o;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 u = normalize(input.dir);
                float3 eye = float3(-u.x, u.y, u.z);
                float t = _PSXS_TimeOverride.y > 0.5 ? _PSXS_TimeOverride.x : _Time.y;
                float3 color = psx_sky(eye, t, _Animate > 0.5) * _Tint.rgb * _Exposure;
                return half4(color, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
