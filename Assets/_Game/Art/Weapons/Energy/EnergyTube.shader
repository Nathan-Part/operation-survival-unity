// Tuyaux d'énergie : un liquide lumineux avance de l'orbe vers le canon (_Flow, en mètres, poussé par EnergyOrb), avec des bulles.
// Coordonnées : uv0.x = longueur le long du tuyau (m), uv0.y = numéro du tuyau, uv1 = (cos, sin) autour du tuyau.
Shader "Game/EnergyTube"
{
    Properties
    {
        [NoScaleOffset] _Veins ("Éclairs (R) et lueur (G)", 2D) = "black" {}
        _Deep ("Creux", Color) = (0.01, 0.045, 0.24, 1)
        _Glow ("Liquide", Color) = (0.1, 0.42, 1, 1)
        _Bolt ("Bulles", Color) = (0.75, 0.93, 1, 1)
        _Flow ("Avance (m)", Float) = 0
        _Boost ("Éclat au tir", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _Deep, _Glow, _Bolt;
        float _Flow;
        half _Boost;
        CBUFFER_END
        TEXTURE2D(_Veins); SAMPLER(sampler_Veins);
        struct Input { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; float2 around : TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half3 normal : TEXCOORD1; half3 view : TEXCOORD2; float2 around : TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
        Varyings Vertex(Input i)
        {
            Varyings o;
            UNITY_SETUP_INSTANCE_ID(i);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            float3 world = TransformObjectToWorld(i.position.xyz);
            o.position = TransformWorldToHClip(world);
            o.normal = TransformObjectToWorldNormal(i.normal);
            o.view = GetWorldSpaceNormalizeViewDir(world);
            o.uv = i.uv;
            o.around = float2(i.around.x, 1 - i.around.y); // l'import retourne la seconde coordonnée
            return o;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_instancing
            float2 Random(float2 p) { return frac(sin(float2(dot(p, float2(127.1, 311.7)), dot(p, float2(269.5, 183.3)))) * 43758.5453); }
            // Une bulle par case, qui avance avec le liquide.
            half Bubble(float at, float2 around, float tube, float cell)
            {
                float id = floor(at / cell);
                float2 r = Random(float2(id, tube + cell * 91));
                float angle = r.x * 6.2832, radius = lerp(0.0016, 0.0036, r.y);
                float2 turn = around - float2(cos(angle), sin(angle));
                float d = length(float2((frac(at / cell) - 0.3 - 0.4 * r.y) * cell, length(turn) * 0.009)) / radius;
                return saturate(1.25 - d) + 0.5 * saturate(1 - abs(d - 0.9) * 4);
            }
            half4 Fragment(Varyings i) : SV_Target
            {
                half facing = saturate(dot(normalize(i.normal), normalize(i.view)));
                float tube = round(i.uv.y), at = i.uv.x - _Flow + tube * 0.37;
                half haze = SAMPLE_TEXTURE2D(_Veins, sampler_Veins, float2(at * 3, 0.13 * tube + 0.06 * i.around.x)).g;
                half wave = 0.5 + 0.5 * sin(at * 68 + haze * 4);
                half liquid = wave * wave * 0.75 + haze * 0.6;
                half bubbles = Bubble(i.uv.x - _Flow * 1.3, i.around, tube, 0.031) + Bubble(i.uv.x - _Flow * 0.85, i.around, tube + 9, 0.047);
                half3 color = _Deep.rgb + _Glow.rgb * (liquid * (0.35 + 0.65 * facing)) + _Bolt.rgb * (bubbles * 0.85);
                color += _Glow.rgb * (1 - facing) * (1 - facing) * 0.3 + pow(facing, 24) * 0.12;
                return half4(color * (1.15 + 0.55 * _Boost), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            half Fragment(Varyings i) : SV_Target { return i.position.z; }
            ENDHLSL
        }
    }
}
