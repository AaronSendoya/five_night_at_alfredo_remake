using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>
    /// Ambientación de presión para las noches avanzadas (desde la 5, y cualquier noche futura). Solo es atmósfera:
    /// no cambia reglas, rutas, energía ni lo que ven los animatrónicos, y no bloquea toques (nada recibe raycasts).
    /// - Viñeta oscura que late despacio, como un pulso.
    /// - Cada 10-22 s (algo más seguido en la noche 6) un suceso al azar:
    ///   un sonido lejano (golpe metálico, susurros, caja de música, respiración, zumbido, pasos arriba),
    ///   un parpadeo de luz, un fogonazo subliminal de la cara de un
    ///   animatrónico (2-3 cuadros, casi transparente) o un texto que aparece y desaparece.
    /// Se pausa con el juego y se apaga en cuanto la partida deja de estar en curso (susto, victoria, menú).
    /// </summary>
    public class NightDreadFx : MonoBehaviour
    {
        [SerializeField] int fromNight = 5;
        [SerializeField] RawImage vignette;
        [SerializeField] Image dim;
        [SerializeField] Image subliminal;
        [SerializeField] RectTransform tearLine;
        [SerializeField] Text whisperText;
        [SerializeField] AudioClip[] sounds;
        [SerializeField, Range(0f, 1f)] float soundVolume = 0.8f;
        [SerializeField] Vector2 eventGap = new Vector2(10f, 22f);
        [SerializeField, Range(0f, 1f)] float vignetteStrength = 0.55f;

        static readonly string[] Whispers = { "TE VEO", "NO ESTÁS SOLO", "SIGO AQUÍ", "DETRÁS DE TI", "QUÉDATE" };

        [Header("Fogonazo de una cara (el más llamativo: poco frecuente)")]
        [Tooltip("Segundos mínimos entre dos fogonazos de cara")]
        [SerializeField] Vector2 faceGap = new Vector2(80f, 130f);
        [Tooltip("La cara de Fausto, aún menos: segundos mínimos entre dos fogonazos suyos")]
        [SerializeField] float faustoFaceGap = 240f;

        /// <summary>Hay un sobresalto visual en pantalla (Shadow Alfredo espera a que termine).</summary>
        public static bool VisualBusy { get; private set; }

        Texture2D vignetteTex;
        float nextFaceAt, nextFaustoFaceAt;
        AnimatronicBrain[] brains;
        float timer;
        int lastSound = -1;
        bool active;
        Coroutine running;

        void Start()
        {
            var gm = GameManager.Instance;
            active = gm != null && gm.Night != null && gm.Night.night >= fromNight;
            if (!active) { gameObject.SetActive(false); return; }
            if (gm.Night.night >= fromNight + 1) eventGap *= 0.8f;   // noche 6 en adelante: un poco más seguido
            brains = FindObjectsByType<AnimatronicBrain>(FindObjectsSortMode.None);
            BuildVignette();
            ClearAll();
            timer = Random.Range(eventGap.x, eventGap.y);
            nextFaceAt = Time.time + Random.Range(faceGap.x, faceGap.y) * 0.5f;
            nextFaustoFaceAt = Time.time + faustoFaceGap;
        }

        /// <summary>Shadow Alfredo tiene la pantalla o está a punto de tenerla: ningún sobresalto visual ahora.</summary>
        static bool ShadowNear => Time.time < ShadowFreddy.BusyUntil || ShadowFreddy.NextHauntAt - Time.time < 3f;

        void Update()
        {
            if (!active) return;
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying)
            {
                if (gm == null || gm.State != GameState.Playing) StopEvent();   // susto/victoria: nada encima
                vignette.color = new Color(0f, 0f, 0f, 0f);
                return;
            }
            // Pulso lento de la viñeta (~50 latidos por minuto, con doble golpe como un corazón).
            float beat = Mathf.Repeat(Time.time * 0.85f, 1f);
            float pulse = Mathf.Exp(-beat * 9f) + 0.6f * Mathf.Exp(-Mathf.Abs(beat - 0.22f) * 14f);
            vignette.color = new Color(0.05f, 0f, 0f, vignetteStrength * (0.75f + 0.25f * Mathf.Clamp01(pulse)));

            timer -= Time.deltaTime;
            if (timer > 0f || running != null) return;
            timer = Random.Range(eventGap.x, eventGap.y);
            running = StartCoroutine(Event());
        }

        IEnumerator Event()
        {
            int pick = Random.Range(0, 6);
            // Con Shadow Alfredo en pantalla (o a punto de salir) solo suena algo: nada visual encima de su susto.
            if (pick >= 2 && pick != 3 && ShadowNear) pick = 0;
            // El fogonazo de una cara es el sobresalto más fuerte: como mucho uno cada 80-130 s.
            if (pick == 4 && Time.time < nextFaceAt) pick = 2 + Random.Range(0, 2) * 3;   // parpadeo o texto en su lugar
            VisualBusy = pick == 2 || pick == 4 || pick == 5;
            switch (pick)
            {
                case 0: case 1: PlayDreadSound(); break;   // el sonido es lo más frecuente
                case 2: yield return Flicker(); break;
                case 3: PlayDreadSound(); break;           // (antes también una línea que cruzaba la pantalla: quitada, confundía)
                case 4: yield return Subliminal(); break;
                default: yield return Whisper(); break;
            }
            VisualBusy = false;
            running = null;
        }

        void PlayDreadSound()
        {
            if (sounds == null || sounds.Length == 0) return;
            int i = Random.Range(0, sounds.Length);
            if (sounds.Length > 1 && i == lastSound) i = (i + 1) % sounds.Length;
            lastSound = i;
            if (sounds[i] != null) AudioManager.PlayClip(sounds[i], soundVolume, Random.Range(0.92f, 1.04f));
        }

        IEnumerator Flicker()
        {
            int n = Random.Range(2, 5);
            for (int k = 0; k < n; k++)
            {
                dim.color = new Color(0f, 0f, 0f, Random.Range(0.35f, 0.6f));
                yield return Wait(Random.Range(0.04f, 0.09f));
                dim.color = new Color(0f, 0f, 0f, 0f);
                yield return Wait(Random.Range(0.05f, 0.18f));
            }
        }

        IEnumerator Subliminal()
        {
            nextFaceAt = Time.time + Random.Range(faceGap.x, faceGap.y);
            var b = brains != null && brains.Length > 0 ? brains[Random.Range(0, brains.Length)] : null;
            // Fausto sale mucho menos que los demás: si no le toca, se elige otra cara.
            if (b != null && b.Id == AnimatronicId.Fausto && Time.time < nextFaustoFaceAt)
                for (int k = 0, o = Random.Range(0, brains.Length); k < brains.Length; k++)
                {
                    var other = brains[(o + k) % brains.Length];
                    if (other != null && other.Id != AnimatronicId.Fausto) { b = other; break; }
                }
            if (b != null && b.Id == AnimatronicId.Fausto) nextFaustoFaceAt = Time.time + faustoFaceGap;
            if (b == null) yield break;
            var frames = b.JumpscareFrames;
            var s = frames != null && frames.Length > 0 && frames[0] != null ? frames[0] : b.JumpscareSprite;
            if (s == null) yield break;
            subliminal.sprite = s;
            subliminal.color = new Color(1f, 1f, 1f, Random.Range(0.08f, 0.14f));
            yield return Wait(0.06f);
            subliminal.color = new Color(1f, 1f, 1f, 0f);
        }

        IEnumerator Whisper()
        {
            whisperText.text = Whispers[Random.Range(0, Whispers.Length)];
            var rt = whisperText.rectTransform;
            rt.anchoredPosition = new Vector2(Random.Range(-500f, 500f), Random.Range(-260f, 260f));
            for (float t = 0f; t < 1.2f; t += Time.deltaTime)
            {
                // Aparece entrecortado, como una señal que se cuela.
                float a = Mathf.Sin(t / 1.2f * Mathf.PI) * (Random.value < 0.8f ? 0.28f : 0.05f);
                whisperText.color = new Color(0.75f, 0.1f, 0.1f, a);
                yield return null;
            }
            whisperText.color = new Color(0f, 0f, 0f, 0f);
        }

        static IEnumerator Wait(float s) { for (float t = 0f; t < s; t += Time.deltaTime) yield return null; }

        void StopEvent()
        {
            VisualBusy = false;
            if (running != null) { StopCoroutine(running); running = null; }
            ClearAll();
        }

        void ClearAll()
        {
            dim.color = subliminal.color = whisperText.color = new Color(0f, 0f, 0f, 0f);
            tearLine.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0f);
        }

        /// <summary>Viñeta radial generada una vez: transparente al centro, opaca en los bordes.</summary>
        void BuildVignette()
        {
            const int n = 128;
            vignetteTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.4142f;
                    vignetteTex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.SmoothStep(0f, 1f, (d - 0.35f) / 0.6f)));
                }
            vignetteTex.Apply(false, true);
            vignette.texture = vignetteTex;
        }

        void OnDestroy()
        {
            VisualBusy = false;
            if (vignetteTex != null) Destroy(vignetteTex);
        }
    }
}
