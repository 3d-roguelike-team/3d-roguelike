// Full-screen CRT filter for URP's Full Screen Pass Renderer Feature.
// Use with Injection Point = After Rendering Post Processing, Requirements = Color.
// All tuning lives on the material (M_CRT), not in code.
Shader "Roguelike/CRTFullscreen"
{
    Properties
    {
        _ScanlineCount ("Scanline Count", Range(100, 1200)) = 540
        _ScanlineIntensity ("Scanline Intensity", Range(0, 1)) = 0.25
        _MaskIntensity ("RGB Mask Intensity", Range(0, 1)) = 0.15
        _Aberration ("Chromatic Aberration", Range(0, 0.02)) = 0.002
        _Vignette ("Vignette Strength", Range(0, 1)) = 0.3
        _Noise ("Noise", Range(0, 0.2)) = 0.03
        _Flicker ("Flicker", Range(0, 0.1)) = 0.01
        _Brightness ("Brightness Compensation", Range(0.5, 2)) = 1.15
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off
        ZTest Always
        Cull Off
        Blend Off

        Pass
        {
            Name "CRT"

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _ScanlineCount;
                float _ScanlineIntensity;
                float _MaskIntensity;
                float _Aberration;
                float _Vignette;
                float _Noise;
                float _Flicker;
                float _Brightness;
            CBUFFER_END

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453);
            }

            float3 SampleColor(float2 uv)
            {
                return SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, _BlitMipLevel).rgb;
            }

            float4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

                float2 uv = input.texcoord;

                // Chromatic aberration: split R and B outward from the center.
                float2 offset = (uv - 0.5) * _Aberration;
                float3 col;
                col.r = SampleColor(uv + offset).r;
                col.g = SampleColor(uv).g;
                col.b = SampleColor(uv - offset).b;

                // Horizontal scanlines.
                float scan = 0.5 + 0.5 * sin(uv.y * _ScanlineCount * TWO_PI);
                col *= lerp(1.0, scan, _ScanlineIntensity);

                // Vertical RGB aperture-grille mask, one stripe per screen pixel.
                float stripe = fmod(floor(input.positionCS.x), 3.0);
                float3 mask = float3(stripe == 0.0, stripe == 1.0, stripe == 2.0);
                col *= lerp(1.0, 0.5 + mask, _MaskIntensity);

                // Vignette.
                float2 v = uv * (1.0 - uv);
                col *= lerp(1.0, saturate(pow(16.0 * v.x * v.y, 0.25)), _Vignette);

                // Noise and flicker.
                col += (Hash(uv * _ScreenParams.xy + _Time.y) - 0.5) * _Noise;
                col *= 1.0 - _Flicker * (0.5 + 0.5 * sin(_Time.y * 60.0));

                col *= _Brightness;
                return float4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
