using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>
    /// Cortometraje antes de la noche 5 (solo la primera vez que se juega, después de superar la 4).
    /// Recorrido en primera persona por el propio mapa del juego (pixel art): oficina, arcade, escenario y
    /// cuarto secreto, con la linterna como única luz, pasos y balanceo de cabeza. En el cuarto secreto las
    /// tablas de la puerta caen; al cruzar, la linterna muere en la Sala clausurada, se encienden los ojos de
    /// Fausto en la oscuridad y una lámpara parpadea mostrándolo inactivo. Se puede saltar tocando la pantalla.
    /// </summary>
    public class Night5Cinematic : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] ZoneCamera zoneCamera;
        [SerializeField] LightingController lighting;
        [SerializeField] Light2D globalLight;
        [SerializeField] Light2D flashlight;
        [SerializeField] Light2D lamp;
        [SerializeField] GameObject doorPatch;
        [SerializeField] Transform fausto;

        [Header("Sonido")]
        [SerializeField] AudioClip ambience;
        [SerializeField] AudioClip boards;
        [SerializeField] AudioClip lampBuzz;
        [SerializeField] AudioClip reveal;
        [SerializeField] AudioClip faustoLine;
        [SerializeField] string faustoLineText = "You took so long... I have been waiting for you.";

        [Header("Cámara")]
        [SerializeField] float orthoSize = 9f;
        [SerializeField] float walkSpeed = 3.2f;

        AudioSource ambSrc, fxSrc;
        Image fade;
        Text caption, skipHint;
        RectTransform barTop, barBottom;
        RawImage grain;
        Texture2D grainTex;
        Color32[] grainPx;
        bool skip;
        float stepAcc;

        static Vector2 Gm(float x, float y) => GameUnits.FromGm(x, y);

        public IEnumerator Play()
        {
            // Todo lo demás de la interfaz se oculta; el juego aún no está en marcha (nada se mueve).
            var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var c in canvases) if (c.isRootCanvas) c.enabled = false;
            BuildOverlay();
            ambSrc = gameObject.AddComponent<AudioSource>();
            fxSrc = gameObject.AddComponent<AudioSource>();
            ambSrc.loop = true; ambSrc.clip = ambience; ambSrc.volume = 0f; ambSrc.Play();

            bool zc = zoneCamera.enabled, lc = lighting.enabled;
            float prevSize = cam.orthographicSize;
            float prevGlobal = globalLight.intensity;
            Color prevColor = globalLight.color;
            zoneCamera.enabled = false;
            lighting.enabled = false;
            globalLight.intensity = 0.16f;   // penumbra: las salas se distinguen, la linterna marca el camino
            globalLight.color = new Color(0.55f, 0.62f, 0.85f);
            cam.orthographicSize = orthoSize;
            flashlight.enabled = true;
            flashlight.intensity = 1.35f;
            flashlight.pointLightOuterRadius = 15f;
            flashlight.pointLightInnerRadius = 3f;
            lamp.enabled = false;
            if (doorPatch != null) doorPatch.SetActive(false);   // al principio la puerta sigue tapiada

            StartCoroutine(Grain());
            StartCoroutine(SkipWatcher());

            if (!skip) yield return Scene();

            // Fin: restaura todo como estaba y deja la puerta abierta (noche 5).
            fade.color = Color.black;
            ambSrc.Stop(); fxSrc.Stop();
            AudioManager.StopLoop(Sfx.Heartbeat);
            if (doorPatch != null) doorPatch.SetActive(true);   // noche 5: la puerta queda abierta
            flashlight.enabled = false; lamp.enabled = false;
            globalLight.intensity = prevGlobal; globalLight.color = prevColor;
            cam.orthographicSize = prevSize;
            cam.transform.rotation = Quaternion.identity;
            zoneCamera.enabled = zc; lighting.enabled = lc;
            zoneCamera.Snap();
            foreach (var c in canvases) if (c != null) c.enabled = true;
            StopAllCoroutines();
            if (grainTex != null) Destroy(grainTex);
            Destroy(overlayRoot);
        }

        IEnumerator Scene()
        {
            // Oficina: el turno empieza de nuevo.
            yield return FadeTo(0f, 1.6f, Gm(1420f, 1150f));
            StartCoroutine(Volume(ambSrc, 0.55f, 3f));
            yield return Caption("Cuarta noche... superada.", 2.6f);
            yield return Walk(Gm(1420f, 1150f), Gm(960f, 560f));
            if (skip) yield break;
            yield return FadeTo(1f, 0.5f, null);

            // Arcade
            yield return FadeTo(0f, 0.6f, Gm(1420f, 2980f));
            yield return Walk(Gm(1420f, 2980f), Gm(1400f, 2080f));
            if (skip) yield break;
            yield return FadeTo(1f, 0.5f, null);

            // Escenario: los animatrónicos quietos en su sitio.
            yield return FadeTo(0f, 0.6f, Gm(1407f, 4620f));
            AudioManager.PlayLoop(Sfx.Heartbeat);
            yield return Walk(Gm(1407f, 4620f), Gm(1408f, 3660f), 0.8f);
            if (skip) yield break;
            yield return FadeTo(1f, 0.5f, null);

            // Cuarto secreto: hasta la puerta tapiada.
            yield return FadeTo(0f, 0.6f, Gm(4402f, 6360f));
            yield return Walk(Gm(4402f, 6360f), Gm(4400f, 5560f));
            yield return Walk(Gm(4400f, 5560f), Gm(4400f, 5470f), 0.45f);
            if (skip) yield break;
            yield return Wait(1.2f);
            // Las tablas caen: la puerta se abre sola.
            fxSrc.PlayOneShot(boards, 1f);
            yield return Shake(0.35f, 0.5f);
            if (doorPatch != null) doorPatch.SetActive(true);
            yield return Wait(1.6f);
            yield return Walk(Gm(4400f, 5470f), Gm(4400f, 5330f), 0.5f);
            if (skip) yield break;
            yield return FadeTo(1f, 0.8f, null);

            // Sala clausurada: oscuridad total.
            AudioManager.StopLoop(Sfx.Heartbeat);
            globalLight.intensity = 0.0f;
            yield return FadeTo(0f, 0.8f, Gm(4384f, 8120f));
            yield return Walk(Gm(4384f, 8120f), Gm(4384f, 8070f), 0.4f);
            // La linterna falla y se apaga.
            for (int i = 0; i < 6 && !skip; i++)
            {
                flashlight.enabled = !flashlight.enabled;
                AudioManager.PlaySfx(i % 2 == 0 ? Sfx.FlashlightOff : Sfx.FlashlightOn, 0.7f);
                yield return Wait(Random.Range(0.06f, 0.22f));
            }
            flashlight.enabled = false;
            if (skip) yield break;
            StartCoroutine(Volume(ambSrc, 0.15f, 1.5f));
            yield return Wait(2.2f);   // negro absoluto: solo brillan sus ojos (luz propia de Fausto)
            // La lámpara del techo parpadea y lo muestra, inactivo, en medio de la sala.
            fxSrc.PlayOneShot(lampBuzz, 0.9f);
            float[] pattern = { 0.12f, 0.26f, 0.08f, 0.17f, 0.05f, 0.35f };
            for (int i = 0; i < pattern.Length && !skip; i++)
            {
                lamp.enabled = i % 2 == 0;
                lamp.intensity = Random.Range(0.6f, 1.1f);
                yield return Wait(pattern[i]);
            }
            lamp.enabled = true; lamp.intensity = 0.8f;
            fxSrc.PlayOneShot(reveal, 1f);
            yield return Shake(0.6f, 0.35f);
            // Acercamiento lento a su cara.
            Vector3 from = cam.transform.position;
            Vector3 to = new Vector3(fausto.position.x, fausto.position.y + 5.5f, from.z);
            for (float t = 0f; t < 4.5f && !skip; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 4.5f);
                cam.transform.position = Vector3.Lerp(from, to, k);
                cam.orthographicSize = Mathf.Lerp(orthoSize, 4.2f, k);
                if (Random.value < 0.015f) lamp.enabled = false; else lamp.enabled = true;
                yield return null;
            }
            lamp.enabled = true;
            if (faustoLine != null) fxSrc.PlayOneShot(faustoLine, 1f);
            yield return Caption("\"" + faustoLineText + "\"", faustoLine != null ? faustoLine.length + 0.6f : 3.5f);
            lamp.enabled = false;
            yield return FadeTo(1f, 0.2f, null);
            yield return Wait(1.2f);
        }

        // ---------- Movimiento de la cámara ----------
        IEnumerator Walk(Vector2 a, Vector2 b, float speedScale = 1f)
        {
            float dist = Vector2.Distance(a, b);
            float dur = Mathf.Max(0.3f, dist / (walkSpeed * speedScale));
            for (float t = 0f; t < dur && !skip; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / dur);
                Vector2 p = Vector2.Lerp(a, b, k);
                float phase = t * 6.2f * speedScale;
                // Balanceo de cabeza al caminar (primera persona).
                Vector2 bob = new Vector2(Mathf.Sin(phase * 0.5f) * 0.12f, Mathf.Abs(Mathf.Sin(phase)) * 0.22f);
                Place(p + bob);
                cam.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(phase * 0.5f) * 0.6f);
                stepAcc += Vector2.Distance(a, b) / dur * Time.deltaTime;
                if (stepAcc > 2.4f) { stepAcc = 0f; AudioManager.PlayStep(0.55f); }
                yield return null;
            }
            cam.transform.rotation = Quaternion.identity;
        }

        void Place(Vector2 p)
        {
            cam.transform.position = new Vector3(p.x, p.y, -10f);
            // La linterna apunta un poco por delante (hacia arriba en el mapa).
            flashlight.transform.position = new Vector3(p.x, p.y + 1.5f, 0f);
        }

        IEnumerator Shake(float seconds, float amount)
        {
            Vector3 b = cam.transform.position;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                cam.transform.position = b + (Vector3)(Random.insideUnitCircle * amount * (1f - t / seconds));
                yield return null;
            }
            cam.transform.position = b;
        }

        IEnumerator Wait(float s) { for (float t = 0f; t < s && !skip; t += Time.deltaTime) yield return null; }

        IEnumerator FadeTo(float alpha, float seconds, Vector2? moveCameraTo)
        {
            if (moveCameraTo.HasValue) Place(moveCameraTo.Value);
            float a0 = fade.color.a;
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime)
            {
                fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(a0, alpha, t / seconds));
                yield return null;
            }
            fade.color = new Color(0f, 0f, 0f, alpha);
        }

        IEnumerator Volume(AudioSource s, float target, float seconds)
        {
            float v0 = s.volume;
            target *= SaveSystem.AmbienceVolume;
            for (float t = 0f; t < seconds; t += Time.deltaTime) { s.volume = Mathf.Lerp(v0, target, t / seconds); yield return null; }
            s.volume = target;
        }

        IEnumerator Caption(string text, float seconds)
        {
            caption.text = text;
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime)
            {
                float a = Mathf.Min(1f, t / 0.5f) * Mathf.Min(1f, (seconds - t) / 0.5f);
                caption.color = new Color(0.92f, 0.86f, 0.78f, a);
                yield return null;
            }
            caption.text = "";
        }

        IEnumerator SkipWatcher()
        {
            yield return new WaitForSeconds(1.5f);
            skipHint.text = "Toca para saltar";
            while (!skip)
            {
                if (Input.GetMouseButtonDown(0) || Input.touchCount > 0 || Input.GetKeyDown(KeyCode.Escape)) skip = true;
                yield return null;
            }
        }

        // ---------- Capa visual: barras de cine, grano y fundidos ----------
        GameObject overlayRoot;

        void BuildOverlay()
        {
            overlayRoot = new GameObject("Corto noche 5", typeof(Canvas), typeof(CanvasScaler));
            var canvas = overlayRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 950;
            var scaler = overlayRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            var g = Stretch("Grano");
            grain = g.gameObject.AddComponent<RawImage>();
            grain.color = new Color(1f, 1f, 1f, 0.03f);   // grano sutil: la escena es oscura y el ruido no debe taparla
            grain.raycastTarget = false;
            barTop = Bar("Barra arriba", 1f);
            barBottom = Bar("Barra abajo", 0f);
            var f = Stretch("Fundido");
            fade = f.gameObject.AddComponent<Image>();
            fade.color = Color.black;
            fade.raycastTarget = false;
            caption = Label("Texto", new Vector2(0.5f, 0f), new Vector2(0f, 150f), 40, FontStyle.Italic);
            skipHint = Label("Saltar", new Vector2(1f, 0f), new Vector2(-180f, 50f), 24, FontStyle.Normal);
            skipHint.color = new Color(1f, 1f, 1f, 0.45f);
        }

        RectTransform Stretch(string n)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(overlayRoot.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        RectTransform Bar(string n, float y)
        {
            var rt = Stretch(n);
            rt.anchorMin = new Vector2(0f, y); rt.anchorMax = new Vector2(1f, y);
            rt.pivot = new Vector2(0.5f, y);
            rt.sizeDelta = new Vector2(0f, 120f);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Color.black; img.raycastTarget = false;
            return rt;
        }

        Text Label(string n, Vector2 anchor, Vector2 pos, int size, FontStyle style)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(overlayRoot.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(1600f, 90f);
            var t = go.AddComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.fontSize = size; t.fontStyle = style; t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.raycastTarget = false; t.text = "";
            go.AddComponent<Shadow>().effectColor = Color.black;
            return t;
        }

        IEnumerator Grain()
        {
            grainTex = new Texture2D(240, 135, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            grainPx = new Color32[240 * 135];
            grain.texture = grainTex;
            while (true)
            {
                for (int i = 0; i < grainPx.Length; i++) { byte v = (byte)Random.Range(40, 150); grainPx[i] = new Color32(v, v, v, 255); }
                grainTex.SetPixels32(grainPx);
                grainTex.Apply(false);
                yield return new WaitForSeconds(0.05f);
            }
        }
    }
}
