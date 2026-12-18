using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Alfredo
{
    /// <summary>
    /// Brillo de los ojos de un animatrónico, sacado de su propio dibujo cuadro por cuadro (lo hornea
    /// EyeMaskBaker en el editor). Dos capas sin iluminar, alineadas píxel a píxel con el sprite:
    /// - Emisión: los píxeles del ojo dibujado, aclarados y teñidos; conservan su forma y su sombreado.
    /// - Resplandor: la luz del ojo sobre párpados, mejillas y hocico; los contornos siguen negros y el
    ///   párpado superior queda en sombra, así la cuenca tiene hueco y el brillo sale de dentro.
    /// Se ven aunque la sala esté a oscuras.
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
        [SerializeField] Material unlitMaterial;
        [Tooltip("Cuadro → ojos, en píxeles desde la esquina superior izquierda (centro del ojo)")]
        [SerializeField] string[] frames;
        [SerializeField] Vector2[] eyeA;
        [SerializeField] Vector2[] eyeB;
        [Tooltip("Por cuadro: píxeles del ojo encendidos (null = sin ojos visibles)")]
        [SerializeField] Sprite[] emission;
        [Tooltip("Por cuadro: luz del ojo sobre lo que lo rodea")]
        [SerializeField] Sprite[] halo;

        const float PixelsPerUnit = 32f;
        readonly Dictionary<string, int> index = new Dictionary<string, int>();
        SpriteRenderer eyes, glowRim;
        float level, flick, dipUntil, dark01;

        /// <summary>Destello forzado (0-1), por ejemplo en el corto: se suma al brillo normal.</summary>
        public float Flash { get; set; }
        /// <summary>Multiplica el brillo (0 = apagados del todo, p. ej. "parece solo un traje").</summary>
        public float Master { get; set; } = 1f;

        /// <summary>Centro aproximado de los ojos en el mundo (donde se pone su luz); para encuadres de los cortos.</summary>
        public Bounds BodyBounds => body != null ? body.bounds : new Bounds(transform.position, Vector3.one * 3f);

        public Vector3 EyeCenter => eyeLight != null ? eyeLight.transform.position : transform.position;

        void Awake()
        {
            if (frames != null) for (int i = 0; i < frames.Length; i++) index[frames[i]] = i;
            glowRim = MakeLayer("Ojos (resplandor)");
            eyes = MakeLayer("Ojos (emisión)");
        }

        SpriteRenderer MakeLayer(string n)
        {
            var go = new GameObject(n);
            go.transform.SetParent(body != null ? body.transform : transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            if (unlitMaterial != null) sr.sharedMaterial = unlitMaterial;
            sr.enabled = false;
            return sr;
        }

        void Show(SpriteRenderer sr, Sprite sprite, int order, float alpha)
        {
            bool on = sprite != null && alpha > 0.01f;
            sr.enabled = on;
            if (!on) return;
            sr.sprite = sprite;
            sr.flipX = body.flipX;
            sr.sortingLayerID = body.sortingLayerID;
            sr.sortingOrder = body.sortingOrder + order;
            sr.color = new Color(1f, 1f, 1f, alpha * body.color.a);
        }

        /// <summary>Centro de un ojo de la tabla (píxeles desde arriba a la izquierda) en el mundo.</summary>
        Vector3 EyeWorld(Vector2 px, Rect r)
        {
            float x = body.flipX ? r.width - px.x : px.x;
            return body.transform.TransformPoint(new Vector3((x - r.width * 0.5f) / PixelsPerUnit, (r.height - px.y) / PixelsPerUnit, 0f));
        }

        void LateUpdate()
        {
            if (body == null || eyes == null) return;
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
            if (s == null || !body.enabled || !index.TryGetValue(s.name, out int i)) { eyes.enabled = glowRim.enabled = false; SetLight(Vector3.zero, 0f); return; }
            // El resplandor crece más deprisa que el ojo: tenue en patrulla, la cara se ilumina al cazar.
            Show(eyes, emission != null && i < emission.Length ? emission[i] : null, 2, alpha);
            Show(glowRim, halo != null && i < halo.Length ? halo[i] : null, 1, Mathf.Clamp01(alpha * alpha * (0.6f + 0.4f * alpha) * 1.25f));
            // La luz puntual va a la media de los ojos que se ven en este cuadro.
            bool ha = eyeA[i].x >= 0f, hb = eyeB[i].x >= 0f;
            if (!eyes.enabled) SetLight(Vector3.zero, 0f);
            else if (ha && hb) SetLight((EyeWorld(eyeA[i], s.rect) + EyeWorld(eyeB[i], s.rect)) * 0.5f, alpha);
            else if (ha) SetLight(EyeWorld(eyeA[i], s.rect), alpha);
            else if (hb) SetLight(EyeWorld(eyeB[i], s.rect), alpha);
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
