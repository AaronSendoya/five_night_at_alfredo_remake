using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Alfredo
{
    /// <summary>
    /// Brillo de los ojos de un animatrónico, exactamente sobre los ojos que ya tiene su dibujo (tabla medida
    /// cuadro por cuadro: cada dirección y cada paso de la caminata). No cambia el sprite: son dos puntos de luz
    /// sin sombrear encima, que se ven aunque la sala esté a oscuras.
    /// - Fausto: siempre encendidos (tenues), más fuertes al cazar.
    /// - El resto: apagados en patrulla con luz; se encienden al cazar. Así el modo caza se ve, no solo se oye.
    /// - Sin luz (apagón): todos brillan algo más, para distinguirlos en la penumbra.
    /// Además de los puntos hay una luz puntual del color de los ojos, colocada sobre los ojos visibles de ESE cuadro
    /// (la media de los dos ojos, o el único que se ve), así el resplandor coincide con el dibujo.
    /// De espaldas no hay ojos que encender.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class EyeGlow : MonoBehaviour
    {
        [SerializeField] SpriteRenderer body;
        [SerializeField] AnimatronicMotor motor;
        [SerializeField] Color color = Color.white;
        [Tooltip("Brillo en patrulla (0 = apagados)")]
        [SerializeField, Range(0f, 1f)] float idleLevel;
        [SerializeField, Range(0f, 1f)] float huntLevel = 1f;
        [Tooltip("Brillo mínimo cuando no hay luz en el edificio")]
        [SerializeField, Range(0f, 1f)] float darkLevel = 0.7f;
        [Tooltip("Luz puntual sobre los ojos (la coloca este script)")]
        [SerializeField] Light2D eyeLight;
        [SerializeField] float lightIntensity = 0.9f;
        [Tooltip("Tamaño del punto en píxeles del dibujo")]
        [SerializeField] float sizePixels = 3.2f;
        [SerializeField] Material unlitMaterial;
        [Tooltip("Cuadro → ojos, en píxeles desde la esquina superior izquierda (centro del ojo)")]
        [SerializeField] string[] frames;
        [SerializeField] Vector2[] eyeA;
        [SerializeField] Vector2[] eyeB;

        const float PixelsPerUnit = 32f;
        static Sprite glow;
        readonly Dictionary<string, int> index = new Dictionary<string, int>();
        SpriteRenderer a, b;
        float level, flick, dipUntil, dark01;

        /// <summary>Destello forzado (0-1), por ejemplo en el corto: se suma al brillo normal.</summary>
        public float Flash { get; set; }
        /// <summary>Multiplica el brillo (0 = apagados del todo, p. ej. "parece solo un traje").</summary>
        public float Master { get; set; } = 1f;

        void Awake()
        {
            if (frames != null) for (int i = 0; i < frames.Length; i++) index[frames[i]] = i;
            a = MakeDot("Ojo A");
            b = MakeDot("Ojo B");
        }

        SpriteRenderer MakeDot(string n)
        {
            var go = new GameObject(n);
            go.transform.SetParent(body != null ? body.transform : transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Glow();
            if (unlitMaterial != null) sr.sharedMaterial = unlitMaterial;
            sr.enabled = false;
            return sr;
        }

        static Sprite Glow()
        {
            if (glow != null) return glow;
            const int N = 16;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f)) / (N / 2f);
                    float core = Mathf.Clamp01(1f - d / 0.35f);                 // centro casi blanco
                    float halo = Mathf.Clamp01(1f - d); halo = halo * halo * 0.55f;
                    float al = Mathf.Clamp01(core + halo);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, al));
                }
            tex.Apply(false);
            glow = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            return glow;
        }

        void Place(SpriteRenderer dot, Vector2 px, Rect r, float alpha)
        {
            bool on = alpha > 0.01f && px.x >= 0f;
            dot.enabled = on;
            if (!on) return;
            dot.transform.localPosition = new Vector3((px.x - r.width * 0.5f) / PixelsPerUnit, (r.height - px.y) / PixelsPerUnit, 0f);
            dot.transform.localRotation = Quaternion.identity;
            dot.transform.localScale = Vector3.one * (sizePixels / PixelsPerUnit) * (0.85f + 0.3f * alpha);
            dot.sortingLayerID = body.sortingLayerID;
            dot.sortingOrder = body.sortingOrder + 2;
            var c = color; c.a = alpha * body.color.a;
            dot.color = c;
        }

        void LateUpdate()
        {
            if (body == null || a == null) return;
            bool hunting = motor != null && motor.HuntMode;
            var power = PowerSystem.Instance;
            dark01 = Mathf.MoveTowards(dark01, power != null && !power.HasLight ? 1f : 0f, Time.deltaTime * 1.2f);
            float calm = Mathf.Lerp(idleLevel, Mathf.Max(idleLevel, darkLevel), dark01);
            level = Mathf.MoveTowards(level, hunting ? Mathf.Max(huntLevel, calm) : calm, Time.deltaTime * (hunting ? 4f : 1.5f));
            // Parpadeo eléctrico muy leve; de vez en cuando una caída breve.
            flick -= Time.deltaTime;
            float f = 0.9f + 0.1f * Mathf.PerlinNoise(Time.time * 9f, transform.position.x);
            if (flick <= 0f) { flick = Random.Range(2.5f, 7f); dipUntil = Time.time + Random.Range(0.05f, 0.12f); }
            if (Time.time < dipUntil) f = 0.35f;
            float alpha = Mathf.Clamp01((level * f + Flash) * Master);

            var s = body.sprite;
            if (s == null || !body.enabled || !index.TryGetValue(s.name, out int i)) { a.enabled = b.enabled = false; SetLight(Vector3.zero, 0f); return; }
            Place(a, eyeA[i], s.rect, alpha);
            Place(b, eyeB[i], s.rect, alpha);
            // La luz va a la media de los ojos que se ven en este cuadro.
            if (a.enabled && b.enabled) SetLight((a.transform.position + b.transform.position) * 0.5f, alpha);
            else if (a.enabled) SetLight(a.transform.position, alpha);
            else if (b.enabled) SetLight(b.transform.position, alpha);
            else SetLight(Vector3.zero, 0f);
        }

        void SetLight(Vector3 at, float alpha)
        {
            if (eyeLight == null) return;
            bool on = alpha > 0.02f;
            if (eyeLight.enabled != on) eyeLight.enabled = on;
            if (!on) return;
            at.z = eyeLight.transform.position.z;
            eyeLight.transform.position = at;
            eyeLight.intensity = alpha * lightIntensity;
            eyeLight.color = color;
        }
    }
}
