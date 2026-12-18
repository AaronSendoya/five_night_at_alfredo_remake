// Hueco de una puerta: la sala del otro lado en vivo (RenderTexture de DoorPortals), iluminada como si fuera
// espacio real detrás del vano.
//
// - La imagen en vivo llega dibujada con una luz neutra conocida (_AlbedoGain = 1 / esa luz), así que aquí se
//   recupera el color propio del suelo y se ilumina de nuevo: luz ambiente REAL de la sala vecina (oscura) con
//   penumbra que crece con la distancia, más la linterna del jugador calculada en el espacio virtual que hay detrás
//   del vano (más fuerte cerca, más débil lejos; si apunta a otro lado, no llega; las jambas la recortan).
// - Profundidad sin aplastar: lo que se ve se hace más pequeño hacia el fondo con la MISMA escala en alto y en
//   ancho (nada se deforma), hasta la escala _Geom.z al final del suelo.
// - Puertas de arriba: la parte alta (_WallFrac) muestra la pared del fondo de la sala vecina, de frente y a esa
//   misma escala, tomada de su imagen de fondo (_WallTex).
// - Jambas y dintel en sombra, más anchas hacia el fondo, para que el marco tenga grosor.
// Todo se calcula por píxel del arte (_PixelWorld), no por píxel de pantalla, para que siga leyéndose como pixel art.
Shader "Alfredo/DoorPortal"
{
    Properties
    {
        _MainTex ("Suelo de la otra sala (en vivo)", 2D) = "black" {}
        _WallTex ("Pared del fondo (imagen de fondo de la sala vecina)", 2D) = "black" {}
        _WallFrac ("Parte de arriba que ocupa la pared", Range(0, 0.6)) = 0
        _WallST ("Mundo a UV de la pared (escala xy, desplazamiento zw)", Vector) = (0, 0, 0, 0)
        _FarDir ("Hacia el fondo (mundo)", Vector) = (0, 1, 0, 0)
        _Geom ("Fondo H, ancho W, escala al fondo s, profundidad D (mundo)", Vector) = (1, 1, 1, 1)
        _Threshold ("Umbral (xy); x de la pared y base de la pared en la sala vecina (zw)", Vector) = (0, 0, 0, 0)
        _Ambient ("Luz ambiente de la sala vecina", Color) = (0.1, 0.1, 0.1, 1)
        _AlbedoGain ("1 / luz con la que se dibuja la imagen", Float) = 2
        _FogLen ("Distancia a la que la penumbra se come la luz ambiente", Float) = 6
        _WallGap ("Distancia extra hasta la pared del fondo", Float) = 8
        _EdgeShade ("Sombra de jambas y dintel", Range(0, 1)) = 0.75
        _PixelWorld ("Tamaño de un píxel del arte (mundo)", Float) = 0.134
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
                float4 _WallST;
                float4 _FarDir;
                float4 _Geom;
                float4 _Threshold;
                half4 _Ambient;
                half _WallFrac;
                half _AlbedoGain;
                float _FogLen;
                float _WallGap;
                half _EdgeShade;
                float _PixelWorld;
            CBUFFER_END

            // Linterna del jugador (DoorPortals las pone cada fotograma): haz, centro del haz y halo.
            // Pos: xy posición, zw dirección. A: radio exterior, radio interior, cos(media apertura exterior), cos(interior)
            // (A.z < -1: luz sin cono). B: rgb color * intensidad, w exponente de caída.
            float4 _DPLightPos[3];
            float4 _DPLightA[3];
            float4 _DPLightB[3];
            half4 _DPSpill;     // luz de la sala del jugador (la global en pantalla): entra un poco por el umbral
            float _DPSpillLen;  // distancia (mundo) a la que se apaga

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                return o;
            }

            half4 frag (Varyings i) : SV_Target
            {
                float2 far = _FarDir.xy;
                bool vert = abs(far.y) > 0.5;
                float H = _Geom.x, W = _Geom.y, s = _Geom.z, D = _Geom.w;
                float2 across = vert ? float2(1, 0) : float2(0, 1);

                // Por píxel del arte.
                float2 holeSize = vert ? float2(W, H) : float2(H, W);
                float2 px = max(holeSize / _PixelWorld, float2(1, 1));
                float2 uv = (floor(i.uv * px) + 0.5) / px;

                float depth01 = vert ? (far.y > 0 ? uv.y : 1 - uv.y) : (far.x > 0 ? uv.x : 1 - uv.x);   // 0 en el umbral
                float a = vert ? uv.x : uv.y;                                                          // a lo ancho
                float y = depth01 * H;
                float Hf = H * (1 - _WallFrac);

                half3 albedo;
                float dv, aw, wallH = 0, wall = 0;
                if (y <= Hf || _WallFrac < 0.001)
                {
                    // Suelo: la escala baja de 1 (en el umbral) a s (al fondo) igual en alto y en ancho.
                    float t = y / max(Hf, 1e-4);
                    float sig = lerp(1.0, s, t);
                    dv = abs(1 - s) < 1e-3 ? y : Hf / (s - 1) * log(sig);
                    aw = (a - 0.5) * W / sig;
                    float d01 = dv / max(D, 1e-4);
                    float c01 = aw / (W / s) + 0.5;
                    float2 rt = vert ? float2(c01, far.y > 0 ? d01 : 1 - d01) : float2(far.x > 0 ? d01 : 1 - d01, c01);
                    albedo = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, rt).rgb * _AlbedoGain;
                }
                else
                {
                    // Pared del fondo de la sala vecina, de frente, a la escala del final del suelo.
                    wall = 1;
                    float wy = (y - Hf) / s;
                    aw = (a - 0.5) * W / s;
                    float2 wuv = float2(_Threshold.z + aw, _Threshold.w + wy) * _WallST.xy + _WallST.zw;
                    float inside = all(wuv == saturate(wuv)) ? 1.0 : 0.0;
                    albedo = SAMPLE_TEXTURE2D(_WallTex, sampler_WallTex, wuv).rgb * inside;
                    dv = D + _WallGap;
                    wallH = (y - Hf) / max(H - Hf, 1e-4);
                }

                // Punto equivalente detrás del vano, en el mundo del jugador.
                float2 T = _Threshold.xy;
                float2 V = T + far * dv + across * aw;

                half3 light = _Ambient.rgb * exp(-dv / max(_FogLen, 0.01));
                half3 flashSum = 0;
                [unroll] for (int k = 0; k < 3; k++)
                {
                    float2 lp = _DPLightPos[k].xy;
                    float2 dvec = V - lp;
                    float dist = length(dvec);
                    float4 A = _DPLightA[k];
                    float att = pow(saturate((A.x - dist) / max(A.x - A.y, 1e-3)), _DPLightB[k].w);
                    float cosang = dot(dvec / max(dist, 1e-4), _DPLightPos[k].zw);
                    float cone = A.z < -1 ? 1.0 : smoothstep(A.z, A.w, cosang);
                    // El muro recorta la luz: el rayo tiene que pasar por el vano (entre las jambas) al cruzar el umbral.
                    float fd = dot(lp - T, far);
                    float fa = dot(lp - T, across);
                    float gate = 1;
                    if (fd < 0)
                    {
                        float tt = -fd / max(dv - fd, 1e-4);
                        float cr = fa + tt * (aw - fa);
                        gate = 1 - smoothstep(W * 0.5 - _PixelWorld, W * 0.5 + _PixelWorld, abs(cr));
                    }
                    flashSum += _DPLightB[k].rgb * att * cone * gate;
                }
                // El suelo se pierde en la oscuridad antes de llegar a la pared: sin escalón entre suelo y pared.
                float floorFade = wall > 0.5 ? 1.0 : 1.0 - 0.85 * smoothstep(0.5, 1.0, dv / max(D, 1e-4));
                light = light * floorFade + flashSum * floorFade;
                // Algo de la luz de esta sala entra por el umbral (da la primera pista de profundidad).
                light += _DPSpill.rgb * exp(-dv / max(_DPSpillLen, 0.01)) * (1 - wall);
                light *= lerp(1.0, 0.45, wall * wallH);   // la pared se apaga hacia arriba (sombra del dintel)

                // Jambas y dintel: bandas en sombra que se ensanchan hacia el fondo (grosor del marco).
                float side = abs(a - 0.5) * 2;
                float reveal = 1 - (0.08 + 0.12 * depth01);
                float jamb = step(reveal, side) * lerp(0.75, 1.0, depth01);
                float lintel = step(0.93, depth01);
                half shade = saturate(max(jamb, lintel)) * _EdgeShade;

                half3 c = albedo * light * (1 - shade);
                return half4(c, 1);
            }
            ENDHLSL
        }
    }
}
