// Recopie une texture de couleur en changeant la teinte de la zone du masque : ombres, usure et détails gardés.
// Exécuté une fois au choix de la couleur (ModelPainter), jamais pendant le rendu. Même calcul que repaint() dans tools/paint_masks.py.
Shader "Hidden/Game/PaintBake"
{
    Properties
    {
        _MainTex ("Base", 2D) = "white" {}
        _Mask ("Mask", 2D) = "black" {}
    }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            sampler2D _Mask;
            float4 _Paint;      // couleur voulue, valeurs sRGB brutes
            float _Reference;
            float _Contrast;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };

            v2f vert (appdata_img v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord;
                return o;
            }

            float3 ToSrgb (float3 c) { return c <= 0.0031308 ? c * 12.92 : 1.055 * pow(max(c, 1e-5), 1.0 / 2.4) - 0.055; }
            float3 ToLinear (float3 c) { return c <= 0.04045 ? c / 12.92 : pow((c + 0.055) / 1.055, 2.4); }

            float4 frag (v2f i) : SV_Target
            {
                float4 base = tex2D(_MainTex, i.uv);
                float amount = saturate((tex2D(_Mask, i.uv).r - 0.5) * 1.6 + 0.5);
                float3 srgb = ToSrgb(saturate(base.rgb));
                float shade = pow(max(dot(srgb, float3(0.299, 0.587, 0.114)) / _Reference, 1e-4), _Contrast);
                float3 painted = _Paint.rgb * min(shade, 1.0);
                painted += (1.0 - painted) * saturate(shade - 1.0) * 0.45;
                return float4(lerp(base.rgb, ToLinear(painted), amount), base.a);
            }
            ENDHLSL
        }
    }
}
