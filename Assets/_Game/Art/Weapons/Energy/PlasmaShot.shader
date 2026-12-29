// Tir de plasma : quatre dessins sur de simples carrés tournés vers la caméra, choisis par _Kind.
// 0 boule et ses éclairs, 1 traînée, 2 éclat électrique à l'impact, 3 lueur au canon. Additif, sans lumière réelle.
Shader "Game/PlasmaShot"
{
    Properties
    {
        [NoScaleOffset] _Veins ("Éclairs (R) et lueur (G)", 2D) = "black" {}
        _Glow ("Lueur", Color) = (0.1, 0.42, 1, 1)
        _Bolt ("Éclairs", Color) = (0.75, 0.93, 1, 1)
        _Kind ("Dessin", Float) = 0
        _Age ("Âge (0-1)", Range(0, 1)) = 0
        _Seed ("Hasard", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _Glow, _Bolt;
            float _Kind, _Age, _Seed;
            CBUFFER_END
            TEXTURE2D(_Veins); SAMPLER(sampler_Veins);
            struct Input { float4 position : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 position : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vertex(Input i)
            {
                Varyings o;
                o.position = TransformObjectToHClip(i.position.xyz);
                o.uv = i.uv * 2 - 1;
                return o;
            }
            half2 Veins(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_Veins, sampler_Veins, uv, 1).rg; }
            half4 Fragment(Varyings i) : SV_Target
            {
                float r = length(i.uv), turn = atan2(i.uv.y, i.uv.x) / 6.28318, t = _Time.y;
                half edge = saturate(1 - r), calm = 1 - _Age;
                half3 color = 0;
                if (_Kind < 0.5)
                {
                    half core = smoothstep(0.32, 0.12, r);
                    half arcs = Veins(float2(turn + t * 1.7 + _Seed, r * 0.45 - t * 0.6)).r + Veins(float2(turn * 2 - t * 2.3, r * 0.3 + _Seed)).r;
                    color = _Bolt.rgb * core + _Glow.rgb * (edge * edge * edge * 1.6) + _Bolt.rgb * (arcs * edge * smoothstep(0.12, 0.4, r) * 1.1);
                }
                else if (_Kind < 1.5)
                {
                    float along = i.uv.y * 0.5 + 0.5; // 0 = queue, 1 = boule
                    half zigzag = (Veins(float2(_Seed, along * 0.7 - t)).g - 0.35) * 0.9;
                    half beam = exp(-i.uv.x * i.uv.x * 9) * saturate(1 - abs(i.uv.x));
                    half bolt = saturate(1 - abs(i.uv.x - zigzag * (1 - along)) * 7);
                    color = (_Glow.rgb * beam + _Bolt.rgb * bolt * 0.6) * along * along * calm;
                }
                else if (_Kind < 2.5)
                {
                    half front = sqrt(_Age);
                    half ring = saturate(1 - abs(r - front * 0.85) * 14) * edge * 2;
                    half arcs = Veins(float2(turn * 2 + _Seed, r * 0.35 - _Age * 0.5)).r * smoothstep(front + 0.12, front - 0.25, r) * edge;
                    half heart = smoothstep(0.35, 0, r) * saturate(1 - _Age * 3);
                    color = (_Glow.rgb * ring + _Bolt.rgb * (arcs * 1.6 + heart) + _Glow.rgb * edge * edge * 0.5) * calm * calm;
                }
                else
                {
                    half rays = Veins(float2(turn + _Seed, r * 0.2)).r;
                    color = (_Glow.rgb * (edge * edge) + _Bolt.rgb * (rays * edge * 0.7 + smoothstep(0.3, 0, r) * 0.6)) * calm;
                }
                return half4(color, 0);
            }
            ENDHLSL
        }
    }
}
