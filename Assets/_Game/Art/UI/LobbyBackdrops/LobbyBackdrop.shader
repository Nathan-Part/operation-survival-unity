// Fond de l'accueil : une image, ou le fondu entre deux pendant un changement de carte. Opaque, sans variante.
Shader "Game/LobbyBackdrop"
{
    Properties
    {
        [MainTexture] _BaseMap ("Image", 2D) = "black" {}
        _FromMap ("Image précédente", 2D) = "black" {}
        _FromScale ("Cadrage de l'image précédente", Vector) = (1, 1, 0, 0)
        _Blend ("Fondu", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_FromMap); SAMPLER(sampler_FromMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _FromScale;
            float _Blend;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
        struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
        Varyings vert (Attributes v)
        {
            Varyings o;
            o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
            o.uv = v.uv;
            return o;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag (Varyings i) : SV_Target
            {
                half3 to = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half3 from = SAMPLE_TEXTURE2D(_FromMap, sampler_FromMap, (i.uv - 0.5) * _FromScale.xy + 0.5).rgb;
                return half4(lerp(from, to, _Blend), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half frag (Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
    }
}
