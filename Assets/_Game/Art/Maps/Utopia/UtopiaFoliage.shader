// Végétation d'Utopia : même couleur que la matière glTF mate, sans son calcul de relief, de métal et de reflets.
// Soleil avec une seule lecture d'ombre, sondes de lumière par sommet, occlusion ambiante et brouillard.
Shader "Game/UtopiaFoliage"
{
    Properties
    {
        baseColorTexture("Feuilles", 2D) = "white" {}
        baseColorFactor("Teinte", Color) = (1, 1, 1, 1)
        alphaCutoff("Decoupe", Range(0, 1)) = 0.45
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull Back

        HLSLINCLUDE
        #define _ALPHATEST_ON 1
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(baseColorTexture); SAMPLER(sampler_baseColorTexture);
        CBUFFER_START(UnityPerMaterial)
            float4 baseColorTexture_ST;
            half4 baseColorFactor;
            half alphaCutoff;
        CBUFFER_END
        half4 Leaf(float2 uv) { return SAMPLE_TEXTURE2D(baseColorTexture, sampler_baseColorTexture, uv); }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; float4 positionWS : TEXCOORD1; half3 normalWS : TEXCOORD2; half3 ambient : TEXCOORD3; };

            Varyings Vert(Attributes i)
            {
                Varyings o;
                o.positionWS.xyz = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS.xyz);
                o.positionWS.w = ComputeFogFactor(o.positionCS.z);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS);
                o.ambient = SampleSH(o.normalWS);
                o.uv = TRANSFORM_TEX(i.uv, baseColorTexture);
                o.color = i.color * baseColorFactor;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half4 leaf = Leaf(i.uv) * i.color;
                half alpha = AlphaDiscard(leaf.a, alphaCutoff);
                half3 diffuse = leaf.rgb * 0.96;
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.positionWS.xyz), i.positionWS.xyz, half4(1, 1, 1, 1));
                AmbientOcclusionFactor ao = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.positionCS));
                half3 direct = sun.color * (sun.distanceAttenuation * sun.shadowAttenuation * ao.directAmbientOcclusion * saturate(dot(normalize(i.normalWS), sun.direction)));
                half3 color = direct * (diffuse + 0.01) + i.ambient * (ao.indirectAmbientOcclusion * (diffuse + 0.02));
                return half4(MixFog(color, InitializeInputDataFog(float4(i.positionWS.xyz, 1), i.positionWS.w)), OutputAlpha(alpha, false));
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection; float3 _LightPosition;
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(Attributes i)
            {
                Varyings o;
                float3 p = TransformObjectToWorld(i.positionOS.xyz), n = TransformObjectToWorldNormal(i.normalOS);
                #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 l = normalize(_LightPosition - p);
                #else
                float3 l = _LightDirection;
                #endif
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, n, l)));
                o.uv = TRANSFORM_TEX(i.uv, baseColorTexture);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target { clip(Leaf(i.uv).a - alphaCutoff); return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float4 p : POSITION, float2 uv : TEXCOORD0) { Varyings o; o.positionCS = TransformObjectToHClip(p.xyz); o.uv = TRANSFORM_TEX(uv, baseColorTexture); return o; }
            half4 Frag(Varyings i) : SV_Target { clip(Leaf(i.uv).a - alphaCutoff); return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 normalWS : TEXCOORD1; };
            Varyings Vert(Attributes i) { Varyings o; o.positionCS = TransformObjectToHClip(i.positionOS.xyz); o.uv = TRANSFORM_TEX(i.uv, baseColorTexture); o.normalWS = TransformObjectToWorldNormal(i.normalOS); return o; }
            half4 Frag(Varyings i) : SV_Target { clip(Leaf(i.uv).a - alphaCutoff); return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
