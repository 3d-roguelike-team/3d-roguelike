// Triplanar, world-space lit surface shader for URP.
//
// Samples the base (and optional normal) map three times using WORLD POSITION
// projected down each world axis, then blends by the surface's world normal.
// This makes one tile repeat every "_TileSize" world units on ANY mesh,
// regardless of how the mesh is scaled -- so our scaled-cube greybox walls,
// floors, pillars and cover all share one material and tile consistently.
//
// Authored by hand (not Shader Graph) so it reviews and merges as plain text.
// Lives under Art/ because it is a rendering asset, not part of a script module.
Shader "Roguelike/TriplanarLit"
{
    Properties
    {
        [MainTexture] _BaseMap   ("Base Map (RGB)", 2D) = "white" {}
        [MainColor]   _BaseColor ("Tint", Color) = (1, 1, 1, 1)

        _TileSize        ("World units per tile", Float) = 4
        _BlendSharpness  ("Blend Sharpness", Range(1, 32)) = 6

        _Smoothness ("Smoothness", Range(0, 1)) = 0.1
        _Metallic   ("Metallic", Range(0, 1)) = 0

        [Toggle(_NORMALMAP)] _UseNormalMap ("Use Normal Map", Float) = 0
        [NoScaleOffset][Normal] _BumpMap   ("Normal Map", 2D) = "bump" {}
        _NormalStrength ("Normal Strength", Range(0, 2)) = 1
    }

    SubShader
    {
        Tags
        {
            "RenderType" = "Opaque"
            "RenderPipeline" = "UniversalPipeline"
            "Queue" = "Geometry"
        }
        LOD 300

        // ------------------------------------------------------------------
        //  Forward lit pass
        // ------------------------------------------------------------------
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment

            // Material keyword
            #pragma shader_feature_local _NORMALMAP

            // URP lighting keywords
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);    SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);    SAMPLER(sampler_BumpMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4  _BaseColor;
                float  _TileSize;
                float  _BlendSharpness;
                half   _Smoothness;
                half   _Metallic;
                half   _NormalStrength;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                half3  vertexLight  : TEXCOORD2;
                half   fogFactor    : TEXCOORD3;
            };

            // Blend weights from the world normal: how much each axis projection contributes.
            float3 TriplanarWeights(float3 normalWS)
            {
                float3 w = pow(abs(normalWS), _BlendSharpness);
                return w / max(w.x + w.y + w.z, 1e-5);
            }

            // Average the three axis projections of a texture, using world-space coords.
            half4 SampleTriplanar(TEXTURE2D_PARAM(tex, texSampler), float3 positionWS, float3 weights)
            {
                float2 uvX = positionWS.zy / _TileSize;
                float2 uvY = positionWS.xz / _TileSize;
                float2 uvZ = positionWS.xy / _TileSize;

                half4 cX = SAMPLE_TEXTURE2D(tex, texSampler, uvX);
                half4 cY = SAMPLE_TEXTURE2D(tex, texSampler, uvY);
                half4 cZ = SAMPLE_TEXTURE2D(tex, texSampler, uvZ);

                return cX * weights.x + cY * weights.y + cZ * weights.z;
            }

#ifdef _NORMALMAP
            // Triplanar normal mapping via the "whiteout" blend (reorients each
            // tangent-space sample into world space, then blends).
            float3 TriplanarNormal(float3 positionWS, float3 geomNormalWS, float3 weights)
            {
                float2 uvX = positionWS.zy / _TileSize;
                float2 uvY = positionWS.xz / _TileSize;
                float2 uvZ = positionWS.xy / _TileSize;

                float3 tX = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvX), _NormalStrength);
                float3 tY = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvY), _NormalStrength);
                float3 tZ = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, uvZ), _NormalStrength);

                float3 n = normalize(geomNormalWS);

                tX = float3(tX.xy + n.zy, abs(tX.z) * n.x);
                tY = float3(tY.xy + n.xz, abs(tY.z) * n.y);
                tZ = float3(tZ.xy + n.xy, abs(tZ.z) * n.z);

                return normalize(tX.zyx * weights.x + tY.xzy * weights.y + tZ.xyz * weights.z);
            }
#endif

            Varyings Vertex(Attributes input)
            {
                Varyings output = (Varyings)0;

                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs   nrmInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS   = nrmInputs.normalWS;
                output.vertexLight = VertexLighting(posInputs.positionWS, nrmInputs.normalWS);
                output.fogFactor  = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 weights = TriplanarWeights(input.normalWS);

                half4 baseSample = SampleTriplanar(TEXTURE2D_ARGS(_BaseMap, sampler_BaseMap), input.positionWS, weights);
                half3 albedo = baseSample.rgb * _BaseColor.rgb;

                float3 normalWS;
#ifdef _NORMALMAP
                normalWS = TriplanarNormal(input.positionWS, input.normalWS, weights);
#else
                normalWS = normalize(input.normalWS);
#endif

                // --- Build URP inputs and let the standard PBR path do the lighting ---
                SurfaceData surfaceData = (SurfaceData)0;
                surfaceData.albedo     = albedo;
                surfaceData.metallic   = _Metallic;
                surfaceData.smoothness = _Smoothness;
                surfaceData.occlusion  = 1.0h;
                surfaceData.alpha      = 1.0h;

                InputData inputData = (InputData)0;
                inputData.positionWS      = input.positionWS;
                inputData.normalWS        = normalWS;
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.shadowCoord     = TransformWorldToShadowCoord(input.positionWS);
                inputData.fogCoord        = input.fogFactor;
                inputData.vertexLighting  = input.vertexLight;
                inputData.bakedGI         = SampleSH(normalWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowMask      = half4(1, 1, 1, 1);

                half4 color = UniversalFragmentPBR(inputData, surfaceData);
                color.rgb = MixFog(color.rgb, input.fogFactor);
                return color;
            }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        //  Shadow caster pass (opaque, no alpha clip)
        // ------------------------------------------------------------------
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;
            float3 _LightPosition;

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings   { float4 positionCS : SV_POSITION; };

            Varyings ShadowVertex(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS   = TransformObjectToWorldNormal(input.normalOS);

            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirWS = _LightDirection;
            #endif

                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirWS));
            #if UNITY_REVERSED_Z
                positionCS.z = min(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #else
                positionCS.z = max(positionCS.z, UNITY_NEAR_CLIP_VALUE);
            #endif
                output.positionCS = positionCS;
                return output;
            }

            half4 ShadowFragment(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }

        // ------------------------------------------------------------------
        //  Depth prepass
        // ------------------------------------------------------------------
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; };
            struct Varyings   { float4 positionCS : SV_POSITION; };

            Varyings DepthVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthFragment(Varyings input) : SV_Target { return 0; }
            ENDHLSL
        }
    }

    FallBack "Universal Render Pipeline/Lit"
}
