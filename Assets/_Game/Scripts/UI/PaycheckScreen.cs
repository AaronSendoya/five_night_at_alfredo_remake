using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>
    /// Fin de la última noche: llega el cheque de pago. Entra deslizándose y se asienta, queda flotando con un
    /// brillo que lo recorre y, mientras tanto, aparece "Toca para continuar". Al tocar, el cheque sale, se apaga
    /// la música y sigue la pantalla de noche completada.
    /// </summary>
    public class PaycheckScreen : MonoBehaviour
    {
        [SerializeField] CanvasGroup group;
        [SerializeField] Image veil;
        [SerializeField] RectTransform cheque;
        [SerializeField] RectTransform sheen;
        [SerializeField] Text tapText;
        [SerializeField] Button tapArea;
        [SerializeField] AudioSource music;
        [SerializeField] AudioClip landClip;

        [SerializeField] float enterSeconds = 1.15f;
        [SerializeField] float tapDelay = 1.3f;

        bool tapped;
        bool canTap;

        bool wired;

        public IEnumerator Play()
        {
            gameObject.SetActive(true);
            if (!wired && tapArea != null) { tapArea.onClick.AddListener(() => { if (canTap) tapped = true; }); wired = true; }
            tapped = false; canTap = false;
            group.alpha = 1f;
            tapText.color = new Color(tapText.color.r, tapText.color.g, tapText.color.b, 0f);
            veil.color = new Color(0f, 0f, 0f, 0f);
            float vol = SaveSystem.SfxVolume;
            if (music != null) { music.volume = 0f; music.loop = true; music.Play(); }
            if (landClip != null) AudioManager.PlayClip(landClip, 0.9f);

            Vector2 rest = new Vector2(0f, 40f);
            Vector2 from = new Vector2(-260f, -1100f);
            float t = 0f;
            float sheenTimer = 0.6f;
            float sheenW = cheque.rect.width;
            while (!tapped)
            {
                float dt = Time.unscaledDeltaTime;
                t += dt;
                veil.color = new Color(0f, 0f, 0f, Mathf.Clamp01(t / 0.45f) * 0.92f);
                if (music != null) music.volume = Mathf.Clamp01(t / 0.8f) * 0.85f * vol;

                if (t < enterSeconds)
                {
                    // Llega desde abajo girando, se pasa un poco y se asienta (rebote amortiguado).
                    float k = t / enterSeconds;
                    float e = 1f - Mathf.Pow(1f - k, 3f);
                    float wobble = Mathf.Sin(k * Mathf.PI * 2.5f) * (1f - k) * 0.08f;
                    cheque.anchoredPosition = Vector2.LerpUnclamped(from, rest, e + wobble);
                    cheque.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-18f, -2f, e) + Mathf.Sin(k * Mathf.PI * 3f) * (1f - k) * 6f);
                    cheque.localScale = Vector3.one * Mathf.Lerp(0.7f, 1f, e);
                }
                else
                {
                    // Flota suavemente.
                    float u = t - enterSeconds;
                    cheque.anchoredPosition = rest + new Vector2(0f, Mathf.Sin(u * 1.6f) * 7f);
                    cheque.localRotation = Quaternion.Euler(0f, 0f, -2f + Mathf.Sin(u * 1.1f) * 0.7f);
                    cheque.localScale = Vector3.one * (1f + Mathf.Sin(u * 1.6f + 1f) * 0.006f);

                    // Brillo que cruza el papel cada pocos segundos.
                    sheenTimer -= dt;
                    float p = 1f - sheenTimer / 0.9f;
                    if (sheen != null)
                    {
                        sheen.gameObject.SetActive(p >= 0f && p <= 1f);
                        sheen.anchoredPosition = new Vector2(Mathf.Lerp(-sheenW * 0.75f, sheenW * 0.75f, p), 0f);
                    }
                    if (sheenTimer <= 0f) sheenTimer = 3.2f;
                }

                if (t >= tapDelay)
                {
                    canTap = true;
                    float a = Mathf.Clamp01((t - tapDelay) / 0.4f) * (0.55f + 0.45f * Mathf.Sin((t - tapDelay) * 4f));
                    tapText.color = new Color(tapText.color.r, tapText.color.g, tapText.color.b, a);
                }
                yield return null;
            }

            // Salida: el cheque sube y se desvanece junto con la música.
            if (sheen != null) sheen.gameObject.SetActive(false);
            Vector2 start = cheque.anchoredPosition;
            float m0 = music != null ? music.volume : 0f;
            for (float x = 0f; x < 0.55f; x += Time.unscaledDeltaTime)
            {
                float k = x / 0.55f;
                cheque.anchoredPosition = Vector2.Lerp(start, start + new Vector2(120f, 1100f), k * k);
                cheque.localRotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(-2f, 10f, k));
                tapText.color = new Color(tapText.color.r, tapText.color.g, tapText.color.b, 1f - k);
                if (music != null) music.volume = m0 * (1f - k);
                group.alpha = 1f - Mathf.Clamp01((k - 0.5f) * 2f);
                yield return null;
            }
            if (music != null) music.Stop();
            gameObject.SetActive(false);
        }
    }
}
