// Reflet du socle sur le sol mouillé, pour la photo de fond seulement (dossier Editor : absent du jeu).
Shader "Hidden/Game/PhotoMirror"
{
    Properties { _Mirror ("Reflet", 2D) = "black" {} _Noise ("Flaques", 2D) = "white" {} _Strength ("Force", Float) = 0.6 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Pass
        {
            Blend One One ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_Mirror); SAMPLER(sampler_Mirror);
            TEXTURE2D(_Noise); SAMPLER(sampler_Noise);
            float _Strength;
            struct V { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct F { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float4 s : TEXCOORD1; };
            F vert (V v) { F o; o.p = TransformObjectToHClip(v.p.xyz); o.uv = v.uv; o.s = ComputeScreenPos(o.p); return o; }
            half4 frag (F i) : SV_Target
            {
                float2 at = i.s.xy / i.s.w;
                half n = SAMPLE_TEXTURE2D(_Noise, sampler_Noise, i.uv * 2.3).r;
                half3 c = 0;
                [unroll] for (int k = -4; k <= 4; k++) c += SAMPLE_TEXTURE2D(_Mirror, sampler_Mirror, at + float2((n - 0.5) * 0.006, k * 0.0035)).rgb;
                half edge = saturate((1 - length(i.uv - 0.5) * 2) * 3);
                return half4(c / 9 * _Strength * edge * smoothstep(0.25, 0.7, n), 0);
            }
            ENDHLSL
        }
    }
}
