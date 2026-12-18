// Hueco de una puerta: muestra en vivo la sala del otro lado (RenderTexture de DoorPortals).
// Dos imágenes: el suelo en perspectiva y, arriba, la pared del fondo de frente. Ya vienen iluminadas con la
// luz real de esa sala; aquí solo se componen y se les da profundidad:
// se oscurece hacia el fondo (lo que está más lejos del umbral) y junto a las jambas, en escalones
// del tamaño de un píxel de la imagen para que siga leyéndose como pixel art.
Shader "Alfredo/DoorPortal"
{
    Properties
    {
        _MainTex ("Suelo de la otra sala (perspectiva)", 2D) = "black" {}
        _WallTex ("Pared del fondo (de frente)", 2D) = "black" {}
        _WallFrac ("Parte de arriba que ocupa la pared", Range(0, 0.6)) = 0
        _FarDir ("Hacia el fondo (UV)", Vector) = (0, 1, 0, 0)
        _Shade ("Brillo general", Range(0, 1.5)) = 0.82
        _FarFade ("Oscuro al fondo", Range(0, 1)) = 0.5
        _EdgeShade ("Sombra de las jambas", Range(0, 1)) = 0.45
        _Fog ("Color de la penumbra", Color) = (0.02, 0.02, 0.035, 1)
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
            TEXTURE2D(_WallTex); SAMPLER(sampler_WallTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _MainTex_TexelSize;
                float4 _FarDir;
                half _WallFrac;
                half _Shade;
                half _FarFade;
                half _EdgeShade;
                half4 _Fog;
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
                // Arriba, la pared del fondo de frente; debajo, el suelo en perspectiva.
                float split = 1.0 - _WallFrac;
                half3 c;
                if (_WallFrac > 0.001 && i.uv.y >= split)
                    c = SAMPLE_TEXTURE2D(_WallTex, sampler_WallTex, float2(i.uv.x, (i.uv.y - split) / _WallFrac)).rgb;
                else
                    c = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, float2(i.uv.x, i.uv.y / max(split, 0.001))).rgb;
                c *= _Shade;
                // Sombreado por píxel de la imagen, no por píxel de pantalla.
                float2 size = max(_MainTex_TexelSize.zw, float2(1, 1));
                float2 q = (floor(i.uv * size) + 0.5) / size - 0.5;
                float2 dir = normalize(_FarDir.xy + float2(1e-5, 0));
                float far = saturate(dot(q, dir) + 0.5);                 // 0 en el umbral, 1 al fondo
                float side = saturate(abs(dot(q, float2(-dir.y, dir.x))) * 2.0);   // 0 en el centro, 1 en las jambas
                half depth = _FarFade * smoothstep(0.1, 1.0, far) * far;
                half jamb = _EdgeShade * smoothstep(0.55, 1.0, side);
                half dark = saturate(depth + jamb * (1.0h - depth));
                c = lerp(c, _Fog.rgb, dark);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
