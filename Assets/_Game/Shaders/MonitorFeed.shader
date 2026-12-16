// v2
// Pantalla de un monitor de la oficina: muestra la imagen en vivo de una cámara de vigilancia (RenderTexture)
// recortada con la forma real del cristal (alfa de sp_pantallas_apagadas). Sin iluminación propia: la pantalla
// emite su imagen. Añade líneas de barrido y un leve viñeteado de tubo para que se lea como un monitor CRT.
Shader "Alfredo/MonitorFeed"
{
    Properties
    {
        _MainTex ("Imagen de la cámara", 2D) = "black" {}
        _MaskTex ("Forma de las pantallas", 2D) = "white" {}
        _MaskRect ("Rectángulo en la máscara (x, y, ancho, alto en UV)", Vector) = (0, 0, 1, 1)
        _Tint ("Tinte del tubo", Color) = (0.92, 0.97, 1, 1)
        _Lines ("Número de líneas de barrido", Float) = 48
        _LineStrength ("Intensidad de las líneas", Range(0, 1)) = 0.18
        _Vignette ("Viñeteado del tubo", Range(0, 1)) = 0.35
        _Brightness ("Brillo de la pantalla", Range(0, 2)) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            TEXTURE2D(_MaskTex); SAMPLER(sampler_MaskTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _MaskRect;
                half4 _Tint;
                float _Lines;
                half _LineStrength;
                half _Vignette;
                half _Brightness;
            CBUFFER_END

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                half mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MaskTex, _MaskRect.xy + i.uv * _MaskRect.zw).a;
                half3 c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb;
                half scan = 1.0h - _LineStrength * step(0.5h, frac(i.uv.y * _Lines));
                float2 d = i.uv - 0.5;
                half vig = 1.0h - _Vignette * saturate(dot(d, d) * 2.2);
                c *= _Tint.rgb * scan * vig * _Brightness;
                return half4(c, mask * _Tint.a);
            }
            ENDHLSL
        }
    }
}
