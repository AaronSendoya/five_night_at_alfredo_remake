using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Animación procedural sobre los cuadros de un personaje (jugador o animatrónico), para que no se vea
    /// como una simple sucesión de imágenes:
    /// - rebote de 1 píxel sincronizado con los cuadros de caminata (sube con cada zancada, nunca a destiempo
    ///   de las piernas) y ajustado a la rejilla de píxeles del dibujo para que no "tiemble";
    /// - inclinación hacia la dirección REAL del movimiento (el joystick gira 360°: en diagonal el cuerpo
    ///   se inclina aunque el sprite sea de 4 direcciones);
    /// - un pequeño "giro" (estrechamiento horizontal) al cambiar de dirección, que disimula el salto de cuadro;
    /// - sombra suave en el suelo;
    /// - embestida al atacar y transiciones al esconderse / entrar en una rejilla.
    /// Va en el objeto que tiene el SpriteRenderer (hijo del personaje, con pivote en los pies).
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteMotion : MonoBehaviour
    {
        [SerializeField] float bobPixels = 1f;
        [SerializeField] float strideUnits = 1.5f;         // unidades recorridas por paso
        [SerializeField] float leanDegrees = 3f;          // poco: rotar pixel art lo deforma
        [SerializeField] float leanSpeedRef = 10f;         // a esta velocidad se alcanza la inclinación máxima
        [SerializeField] float turnSquash = 0.12f;
        [SerializeField] float landSquash = 0f;            // aplastamiento al pisar (0 = el dibujo nunca se deforma)
        [SerializeField] float shadowWidth = 1.4f;
        [SerializeField] bool castShadow = true;

        SpriteRenderer sr, shadow;
        SpriteFrameAnimator anim;
        Transform root;
        Vector3 basePos, baseScale;
        Vector2 lastRoot;
        Vector2 velocity;
        float bobPhase, lean, turn, pixel;

        // Ataque (lo fija AnimatronicMotor)
        float attack01; Vector2 attackDir;

        // Transiciones de esconderse / rejilla
        float fx = 1f, fxDir, fxDur = 0.3f; bool fxVent, fxOut; Vector3 fxTarget, fxFrom;
        public float Alpha { get; private set; } = 1f;

        // Animatrónicos: postura de caza (0-1) y tics mecánicos
        /// <summary>0 = patrulla, 1 = caza: más inclinado, encorvado y con pisadas más marcadas.</summary>
        public float Hunt01 { get; set; }
        float twitch; Vector2 twitchOffset; float twitchRot;

        static Sprite shadowSprite;

        void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            anim = GetComponent<SpriteFrameAnimator>();
            root = transform.parent != null ? transform.parent : transform;
            basePos = transform.localPosition;
            baseScale = transform.localScale;
            pixel = baseScale.y / 32f;
            lastRoot = root.position;
            if (anim != null) anim.FramesChanged += () => turn = 1f;
        }

        void Start()
        {
            // Creada en Start: así YSort (que reúne sus renderers en Awake) no la ordena como al personaje.
            if (!castShadow) return;
            var go = new GameObject("Sombra");
            go.transform.SetParent(root, false);
            go.transform.localPosition = new Vector3(0f, 0.05f, 0f);
            shadow = go.AddComponent<SpriteRenderer>();
            shadow.sprite = ShadowSprite();
            shadow.sharedMaterial = sr.sharedMaterial;
            shadow.color = new Color(0f, 0f, 0f, 0.35f);
            float w = shadowWidth * Mathf.Max(0.6f, baseScale.x / 1f);
            go.transform.localScale = new Vector3(w, w * 0.35f, 1f);
        }

        /// <summary>Sin inclinar ni estrechar el dibujo (pixel art nítido): para el guardia.</summary>
        public void ConfigurePixelPerfect() { leanDegrees = 0f; turnSquash = 0f; }

        /// <summary>Postura de ataque (0-1) hacia una dirección.</summary>
        public void SetAttack(float amount01, Vector2 dir)
        {
            attack01 = amount01;
            if (dir.sqrMagnitude > 0.0001f) attackDir = dir.normalized;
        }

        /// <summary>
        /// Se mete en un escondite o rejilla situado en 'target' (mundo): primero se agacha (anticipación), luego entra
        /// hasta el fondo encogiéndose; en la rejilla se hunde desde los pies.
        /// </summary>
        public void Vanish(Vector3 target, bool vent)
        {
            fxDir = -1f; fxOut = true; fxVent = vent; fxTarget = target; fx = 1f;
            fxDur = vent ? 0.42f : 0.36f;
        }
        /// <summary>Sale del escondite o rejilla (desde 'from', en el mundo): asoma, se estira un poco y se asienta.</summary>
        public void Appear(bool vent, Vector3 from)
        {
            fxDir = 1f; fxOut = false; fxVent = vent; fx = 0f; fxFrom = from;
            fxDur = vent ? 0.34f : 0.28f;
        }
        public void Appear(bool vent) => Appear(vent, root != null ? root.position : transform.position);

        /// <summary>Tic mecánico: un sacudón de 1 píxel y un mínimo giro que se apaga enseguida.</summary>
        public void Twitch(float strength = 1f)
        {
            twitch = 1f;
            twitchOffset = new Vector2(Random.value < 0.5f ? -1f : 1f, Random.value < 0.35f ? 1f : 0f) * strength;
            twitchRot = Random.Range(-1.6f, 1.6f) * strength;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector2 p = root.position;
            Vector2 d = p - lastRoot;
            lastRoot = p;
            Vector2 v = d.sqrMagnitude > 9f ? Vector2.zero : d / dt;   // teletransporte: no cuenta
            velocity = Vector2.Lerp(velocity, v, 1f - Mathf.Exp(-14f * dt));
            float speed = velocity.magnitude;
            bool moving = speed > 0.4f;

            float stepAmt = Mathf.Clamp01(speed / leanSpeedRef);
            float lift;   // 0..1: 1 en el punto alto de la zancada
            if (anim != null && anim.IsPlaying && moving)
            {
                // Sincronizado con las piernas: sube durante los cuadros de zancada (pasos impares del ciclo).
                float cycle = anim.CyclePosition;
                lift = Mathf.Abs(Mathf.Sin((cycle - 0.5f) * Mathf.PI * 0.5f));
                bobPhase = 0f;
            }
            else
            {
                // Sin cuadros (o detenido): fase por distancia recorrida, que se apaga al parar.
                if (moving) bobPhase += speed * dt / strideUnits * Mathf.PI;
                else bobPhase = Mathf.MoveTowards(bobPhase, Mathf.Round(bobPhase / Mathf.PI) * Mathf.PI, dt * 6f);
                lift = moving ? Mathf.Abs(Mathf.Sin(bobPhase)) : 0f;
            }
            // En píxeles enteros del dibujo: un rebote limpio de 1 píxel en vez de un temblor de medio píxel.
            float bobPx = bobPixels * (1f + Hunt01);   // en caza pisa más fuerte: 2 píxeles
            float bob = Mathf.Floor(lift * bobPx * (0.6f + 0.6f * stepAmt) + 0.3f) * pixel;
            float land = 1f - lift;
            float squashY = 1f - landSquash * land * stepAmt;
            float squashX = 1f + landSquash * 0.7f * land * stepAmt;

            // Inclinación hacia el movimiento real (incluye las diagonales del joystick).
            float targetLean = -Mathf.Clamp(velocity.x / leanSpeedRef, -1f, 1f) * leanDegrees * (1f + 0.8f * Hunt01);
            lean = Mathf.Lerp(lean, targetLean, 1f - Mathf.Exp(-10f * dt));

            // Giro al cambiar de dirección.
            turn = Mathf.MoveTowards(turn, 0f, dt / 0.12f);
            float turnX = 1f - turnSquash * Mathf.Sin(turn * Mathf.PI);

            // Ataque: se estira y se adelanta.
            Vector3 lunge = (Vector3)(attackDir * attack01 * pixel * 4f);
            float stretch = 1f + 0.08f * attack01;

            // Esconderse / rejilla.
            if (fxDir != 0f)
            {
                fx = Mathf.Clamp01(fx + fxDir * dt / fxDur);
                if ((fxDir < 0f && fx <= 0f) || (fxDir > 0f && fx >= 1f)) fxDir = 0f;
            }
            Vector3 fxOffset = Vector3.zero; float fxSX = 1f, fxSY = 1f;
            Alpha = 1f;
            if (fx < 1f)
            {
                if (fxOut)
                {
                    float t = 1f - fx;                                            // 0 → 1 mientras entra
                    float antic = Mathf.Sin(Mathf.Clamp01(t / 0.3f) * Mathf.PI);   // se agacha y suelta
                    float m = Mathf.SmoothStep(0f, 1f, (t - 0.18f) / 0.82f);       // avance hacia el escondite
                    Vector3 to = root.InverseTransformVector(fxTarget - root.position);
                    if (fxVent)
                    {
                        // Se mete por la rejilla: avanza hasta ella y se hunde desde los pies.
                        fxOffset = to * m + Vector3.down * 0.35f * m * m;
                        fxSY = Mathf.Lerp(1f, 0.06f, m * m) * (1f - 0.08f * antic);
                        fxSX = Mathf.Lerp(1f, 1.16f, m) * (1f + 0.05f * antic);
                        Alpha = 1f - Mathf.SmoothStep(0f, 1f, (t - 0.6f) / 0.4f);
                    }
                    else
                    {
                        fxOffset = to * m;
                        fxSX = fxSY = Mathf.Lerp(1f, 0.82f, m);
                        fxSY *= 1f - 0.07f * antic; fxSX *= 1f + 0.05f * antic;
                        Alpha = 1f - Mathf.SmoothStep(0f, 1f, (t - 0.45f) / 0.55f);
                    }
                }
                else
                {
                    float t = fx;                                                  // 0 → 1 mientras sale
                    Vector3 from = root.InverseTransformVector(fxFrom - root.position);
                    if (fxVent)
                    {
                        // Asoma desde la rejilla, se estira un poco más de la cuenta y se asienta.
                        float up = Mathf.SmoothStep(0f, 1f, t / 0.62f);
                        fxSY = t < 0.62f ? Mathf.Lerp(0.06f, 1.1f, up) : Mathf.Lerp(1.1f, 1f, Mathf.SmoothStep(0f, 1f, (t - 0.62f) / 0.38f));
                        fxSX = t < 0.62f ? Mathf.Lerp(1.16f, 0.95f, up) : Mathf.Lerp(0.95f, 1f, (t - 0.62f) / 0.38f);
                        fxOffset = from * (1f - up);
                        Alpha = Mathf.SmoothStep(0f, 1f, t / 0.3f);
                    }
                    else
                    {
                        float m = Mathf.SmoothStep(0f, 1f, t);
                        fxOffset = from * (1f - m);
                        fxSX = fxSY = Mathf.Lerp(0.85f, 1f, m);
                        Alpha = Mathf.SmoothStep(0f, 1f, t / 0.45f);
                    }
                }
            }

            // Postura de caza: encorvado hacia adelante (más ancho y más bajo).
            float huntSX = 1f + 0.04f * Hunt01, huntSY = 1f - 0.05f * Hunt01;

            // Tic: un píxel de sacudida que se apaga en ~0,12 s.
            twitch = Mathf.MoveTowards(twitch, 0f, dt / 0.12f);
            Vector3 twitchPos = twitch > 0f ? (Vector3)(twitchOffset * (twitch > 0.45f ? 1f : 0f)) * pixel : Vector3.zero;
            float twitchAngle = twitchRot * twitch;

            transform.localPosition = basePos + Vector3.up * bob + lunge + fxOffset + twitchPos;
            transform.localRotation = Quaternion.Euler(0f, 0f, lean + twitchAngle);
            transform.localScale = new Vector3(baseScale.x * squashX * turnX * stretch * fxSX * huntSX, baseScale.y * squashY * stretch * fxSY * huntSY, baseScale.z);
            var c = sr.color; c.a = Alpha; sr.color = c;

            if (shadow != null)
            {
                shadow.enabled = sr.enabled;
                shadow.sortingOrder = sr.sortingOrder - 1;
                float s = 1f - 0.15f * lift * stepAmt;
                shadow.color = new Color(0f, 0f, 0f, 0.35f * Alpha * s);
            }
        }

        static Sprite ShadowSprite()
        {
            if (shadowSprite != null) return shadowSprite;
            const int N = 32;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float a = Mathf.Clamp01(1f - Mathf.Sqrt(dx * dx + dy * dy));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            tex.Apply();
            shadowSprite = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            return shadowSprite;
        }
    }
}
