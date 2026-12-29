// Orbe d'énergie : deux couches d'éclairs qui défilent en sens contraire, la seconde décalée selon le regard
// pour paraître au fond de la sphère. Sans lumière ni transparence : léger sur téléphone.
Shader "Game/EnergyOrb"
{
    Properties
    {
        [NoScaleOffset] _Veins ("Éclairs (R) et lueur (G)", 2D) = "black" {}
        _Deep ("Fond", Color) = (0.012, 0.05, 0.3, 1)
        _Glow ("Lueur", Color) = (0.14, 0.48, 1, 1)
        _Bolt ("Éclairs", Color) = (0.85, 0.95, 1, 1)
        _Brightness ("Intensité", Float) = 1.35
        _Pulse ("Pulsation", Range(0, 0.5)) = 0.14
        _Boost ("Éclat au tir", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        CBUFFER_START(UnityPerMaterial)
        half4 _Deep, _Glow, _Bolt;
        half _Brightness, _Pulse, _Boost;
        CBUFFER_END
        TEXTURE2D(_Veins); SAMPLER(sampler_Veins);
        struct Input { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; half3 normal : TEXCOORD1; half3 view : TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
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
            half4 Fragment(Varyings i) : SV_Target
            {
                half facing = saturate(dot(normalize(i.normal), normalize(i.view)));
                float t = _Time.y;
                float2 near = i.uv * float2(2, 1) + frac(t * float2(0.021, 0.013));
                float2 far = i.uv * float2(3, 2) + 0.12 * (1 - facing) + frac(t * float2(-0.047, 0.029));
                half2 a = SAMPLE_TEXTURE2D(_Veins, sampler_Veins, near).rg;
                half2 b = SAMPLE_TEXTURE2D(_Veins, sampler_Veins, far).rg;
                half pulse = 1 + _Pulse * (0.7 * sin(t * 2.3) + 0.3 * sin(t * 5.9));
                half glow = a.g * 0.75 + b.g * 0.55 + facing * facing * 0.16;
                half bolt = a.r + b.r * 0.55;
                half3 color = _Deep.rgb * (0.6 + 0.6 * facing) + _Glow.rgb * (glow * pulse) + _Bolt.rgb * (bolt * pulse) + _Glow.rgb * (1 - facing) * 0.25;
                return half4(color * (_Brightness * (1 + 0.35 * _Boost)), 1);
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
