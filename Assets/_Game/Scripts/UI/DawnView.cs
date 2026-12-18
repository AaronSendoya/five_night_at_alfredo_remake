using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>
    /// Pantalla de noche superada como un amanecer tranquilo: el cielo pasa de azul noche a tonos cálidos, entra luz
    /// por las rendijas de la persiana, flota polvo en el aire, el reloj cambia de 5:59 a 6:00 y aparece una frase
    /// propia de cada noche. Los botones llegan al final, sin prisa (así tampoco se tocan sin querer).
    /// </summary>
    public class DawnView : MonoBehaviour
    {
        [SerializeField] Image sky;
        [SerializeField] RawImage glow;
        [SerializeField] RectTransform[] rays;
        [SerializeField] RectTransform motesRoot;
        [SerializeField] Text clock;
        [SerializeField] Text detail;
        [SerializeField] Text flavor;
        [SerializeField] CanvasGroup[] buttons;
        [SerializeField] AudioClip ambience;
        [SerializeField, Range(0f, 1f)] float ambienceVolume = 0.5f;

        [SerializeField] float skyFade = 3f;
        [SerializeField] float clockFlipAt = 1.1f;
        [SerializeField] float buttonsAt = 2.4f;

        static readonly Color Night = new Color(0.02f, 0.03f, 0.08f, 1f);
        static readonly Color Dawn = new Color(0.16f, 0.09f, 0.1f, 1f);
        static readonly Color Warm = new Color(1f, 0.72f, 0.42f, 1f);

        static readonly string[] Flavor =
        {
            "El sol entra por las persianas. Los animatrónicos vuelven a su escenario como si nada hubiera pasado.",
            "Huele a café frío y a pizza de ayer. Por hoy, ya terminó.",
            "Nadie contestó cuando volviste a llamar. Al menos hoy puedes respirar.",
            "Los golpes detrás del escenario se callaron al amanecer. Por ahora.",
            "Fausto vuelve a la oscuridad. Te vio salir... y lo va a recordar.",
            "Te ganaste el cheque. Alguien tiene que decidir qué hacer con lo que viste."
        };

        Texture2D gradient;
        RectTransform[] motes;
        Vector2[] moteSeed;

        public void Play(int night, string detailText)
        {
            if (!gameObject.activeInHierarchy) return;
            StopAllCoroutines();
            StartCoroutine(Routine(night, detailText));
        }

        IEnumerator Routine(int night, string detailText)
        {
            EnsureGradient();
            EnsureMotes();
            clock.text = "5:59 AM";
            detail.text = detailText;
            flavor.text = Flavor[Mathf.Clamp(night - 1, 0, Flavor.Length - 1)];
            SetAlpha(detail, 0f); SetAlpha(flavor, 0f);
            foreach (var b in buttons) { b.alpha = 0f; b.interactable = false; b.blocksRaycasts = false; }
            bool flipped = false, ambiencePlayed = false;
            Vector3 clockScale = clock.rectTransform.localScale;

            for (float t = 0f; ; t += Time.unscaledDeltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / skyFade);
                sky.color = Color.Lerp(Night, Dawn, k);
                glow.color = new Color(Warm.r, Warm.g, Warm.b, 0.75f * k);
                for (int i = 0; i < rays.Length; i++)
                {
                    var img = rays[i].GetComponent<Image>();
                    // Rendijas de luz que respiran despacio, cada una a su ritmo.
                    float breathe = 0.75f + 0.25f * Mathf.Sin(t * 0.6f + i * 1.7f);
                    img.color = new Color(Warm.r, Warm.g * 0.95f, Warm.b * 0.8f, 0.09f * k * breathe);
                }
                for (int i = 0; i < motes.Length; i++)
                {
                    var s = moteSeed[i];
                    float y = Mathf.Repeat(s.y + t * (0.015f + 0.02f * Mathf.Abs(Mathf.Sin(s.x))), 1f);
                    motes[i].anchoredPosition = new Vector2(s.x + Mathf.Sin(t * 0.5f + i) * 18f, Mathf.Lerp(-540f, 540f, y));
                    motes[i].GetComponent<Image>().color = new Color(1f, 0.88f, 0.65f, 0.35f * k * Mathf.Sin(y * Mathf.PI));
                }

                if (!flipped && t >= clockFlipAt)
                {
                    flipped = true;
                    clock.text = "6:00 AM";
                }
                if (flipped)
                {
                    float pop = Mathf.Clamp01((t - clockFlipAt) / 0.35f);
                    clock.rectTransform.localScale = clockScale * (1f + 0.08f * Mathf.Sin(pop * Mathf.PI));
                    SetAlpha(detail, Mathf.Clamp01((t - clockFlipAt - 0.2f) / 0.6f));
                    SetAlpha(flavor, Mathf.Clamp01((t - clockFlipAt - 0.7f) / 0.9f));
                }
                if (!ambiencePlayed && t >= clockFlipAt + 0.4f)
                {
                    ambiencePlayed = true;
                    if (ambience != null) AudioManager.PlayClip(ambience, ambienceVolume);
                }
                float bk = Mathf.Clamp01((t - buttonsAt) / 0.5f);
                foreach (var b in buttons)
                {
                    b.alpha = bk;
                    b.interactable = b.blocksRaycasts = bk > 0.5f;
                }
                yield return null;
            }
        }

        static void SetAlpha(Text t, float a) { var c = t.color; c.a = a; t.color = c; }

        /// <summary>Resplandor cálido desde abajo (la luz del sol que sube), generado una vez.</summary>
        void EnsureGradient()
        {
            if (gradient != null) return;
            gradient = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
            {
                float a = Mathf.Pow(1f - y / 63f, 1.8f);
                gradient.SetPixel(0, y, new Color(1f, 1f, 1f, a));
            }
            gradient.Apply(false, true);
            glow.texture = gradient;
        }

        void EnsureMotes()
        {
            if (motes != null) return;
            int n = 28;
            motes = new RectTransform[n];
            moteSeed = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("Polvo", typeof(RectTransform), typeof(Image));
                var r = (RectTransform)go.transform;
                r.SetParent(motesRoot, false);
                float size = Random.Range(3f, 7f);
                r.sizeDelta = new Vector2(size, size);
                go.GetComponent<Image>().raycastTarget = false;
                motes[i] = r;
                moteSeed[i] = new Vector2(Random.Range(-900f, 900f), Random.value);
            }
        }

        void OnDestroy()
        {
            if (gradient != null) Destroy(gradient);
        }
    }
}
