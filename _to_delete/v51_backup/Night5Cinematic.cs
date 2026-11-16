using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>
    /// Cortometraje antes de la noche 5 (solo la primera vez, después de superar la 4), con la misma vista
    /// cenital del juego y sobre el mapa real. El guardia recorre la pizzería con la linterna como única luz:
    /// oficina, arcade, escenario (pasa entre los animatrónicos quietos), cuarto secreto (caen las tablas de la
    /// puerta) y la Sala clausurada, donde la linterna muere, se encienden los ojos de Fausto en la oscuridad y
    /// una lámpara parpadea mostrándolo de pie frente al guardia. Cámara con seguimiento suave, encuadres por
    /// toma y un acercamiento final que no pasa del tamaño en el que el pixel art se lee bien.
    /// Historia: el guardia termina la cuarta noche y oye golpes detrás del escenario; en el escenario cae en la
    /// cuenta de que en las fotos viejas del local había cinco animatrónicos y ahí solo hay cuatro; en el cuarto
    /// secreto las tablas de la puerta caen solas (las arrancaron desde dentro) y en la Sala clausurada encuentra
    /// al quinto: Fausto. El guardia habla (voz propia, con subtítulos).
    /// Se reproduce siempre antes de la noche 5 y se puede saltar con el botón Saltar.
    /// </summary>
    public class Night5Cinematic : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] ZoneCamera zoneCamera;
        [SerializeField] LightingController lighting;
        [SerializeField] Light2D globalLight;
        [SerializeField] Light2D flashlight;
        [SerializeField] Light2D halo;
        [SerializeField] Light2D lamp;
        [SerializeField] GameObject doorPatch;
        [SerializeField] Transform fausto;
        [SerializeField] PlayerController player;

        [Header("Guardia")]
        [SerializeField] DirectionalSprites guardSprites;
        [SerializeField] float guardScale = 4.3f;
        [SerializeField] float guardSpeedScale = 0.55f;   // camina más despacio que en el juego: inseguro, alerta

        [Header("Sonido")]
        [SerializeField] AudioClip ambience;
        [SerializeField] AudioClip boards;
        [SerializeField] AudioClip lampBuzz;
        [SerializeField] AudioClip reveal;
        [SerializeField] AudioClip faustoLine;
        [SerializeField] string faustoLineText = "You took so long... I have been waiting for you.";
        [Tooltip("Voz del guardia, en orden de la historia")]
        [SerializeField] AudioClip[] guardLines;
        [SerializeField] string[] guardTexts;

        [Header("Cámara")]
        [SerializeField] float orthoSize = 9f;
        [SerializeField] float closeOrtho = 6.5f;         // acercamiento final: más cerca el dibujo se ve "en bloques"
        [SerializeField] float followSmooth = 0.45f;

        AudioSource ambSrc, fxSrc, voiceSrc;
        Button skipButton;
        Image fade;
        Text caption, skipHint;
        RawImage grain;
        Texture2D grainTex;
        Color32[] grainPx;
        bool skip;

        // Guardia del corto
        GameObject guard;
        SpriteFrameAnimator guardAnim;
        Facing guardFacing = Facing.Up;
        float flashAngle;

        // Cámara
        bool follow;
        Vector2 camFocus, camVel, camOffset;
        float camSize, camSizeTarget, camSizeVel;
        float shakeAmount;

        static Vector2 Gm(float x, float y) => GameUnits.FromGm(x, y);
        Vector2 GuardPos => guard != null ? (Vector2)guard.transform.position : Vector2.zero;
        float GuardBody => 52f / 32f * guardScale * 0.5f;   // centro del cuerpo sobre los pies

        public IEnumerator Play()
        {
            // Todo lo demás de la interfaz se oculta; el juego aún no está en marcha (nada se mueve).
            var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var c in canvases) if (c.isRootCanvas) c.enabled = false;
            BuildOverlay();
            ambSrc = gameObject.AddComponent<AudioSource>();
            fxSrc = gameObject.AddComponent<AudioSource>();
            voiceSrc = gameObject.AddComponent<AudioSource>();
            ambSrc.loop = true; ambSrc.clip = ambience; ambSrc.volume = 0f; ambSrc.Play();

            bool zc = zoneCamera.enabled, lc = lighting.enabled;
            float prevSize = cam.orthographicSize;
            float prevGlobal = globalLight.intensity;
            Color prevColor = globalLight.color;
            zoneCamera.enabled = false;
            lighting.enabled = false;
            globalLight.intensity = 0.3f;    // penumbra azulada: se reconocen las salas, la linterna marca el camino
            globalLight.color = new Color(0.5f, 0.58f, 0.85f);
            camSize = camSizeTarget = orthoSize;
            cam.orthographicSize = orthoSize;
            lamp.enabled = false;
            if (doorPatch != null) doorPatch.SetActive(false);   // al principio la puerta sigue tapiada
            SetPlayerVisible(false);
            // La linterna real del jugador se apaga durante el corto (el guardia lleva la suya).
            var playerLight = FindFirstObjectByType<Flashlight>();
            bool playerLightActive = playerLight != null && playerLight.gameObject.activeSelf;
            if (playerLightActive) playerLight.gameObject.SetActive(false);
            CreateGuard();

            StartCoroutine(Grain());
            StartCoroutine(SkipWatcher());

            if (!skip) yield return Scene();

            // Fin: restaura todo como estaba y deja la puerta abierta (noche 5).
            follow = false;
            fade.color = Color.black;
            ambSrc.Stop(); fxSrc.Stop(); voiceSrc.Stop();
            AudioManager.StopLoop(Sfx.Heartbeat);
            if (doorPatch != null) doorPatch.SetActive(true);
            flashlight.enabled = false; halo.enabled = false; lamp.enabled = false;
            globalLight.intensity = prevGlobal; globalLight.color = prevColor;
            cam.orthographicSize = prevSize;
            cam.transform.rotation = Quaternion.identity;
            if (guard != null) Destroy(guard);
            SetPlayerVisible(true);
            if (playerLightActive && playerLight != null) playerLight.gameObject.SetActive(true);
            zoneCamera.enabled = zc; lighting.enabled = lc;
            zoneCamera.Snap();
            foreach (var c in canvases) if (c != null) c.enabled = true;
            StopAllCoroutines();
            if (grainTex != null) Destroy(grainTex);
            if (vignetteTex != null) Destroy(vignetteTex);
            Destroy(overlayRoot);
        }

        IEnumerator Scene()
        {
            // 1. Oficina: plano cerrado del guardia que se va abriendo mientras sale.
            Place(Gm(656f, 1376f), Facing.Up);
            Frame(new Vector2(0f, 1.2f), 6.2f, snap: true);
            SetFlashlight(true);
            yield return FadeTo(0f, 1.8f);
            StartCoroutine(Volume(ambSrc, 0.55f, 3f));
            yield return Look(Facing.Left, 0.7f);
            yield return Look(Facing.Up, 0.3f);
            yield return Say(0);                       // Cuarta noche... sobreviví.
            yield return Wait(0.5f);
            AudioManager.PlaySfx(Sfx.Amb3);            // un golpe lejano, detrás del escenario
            shakeAmount = 0.2f;
            yield return Wait(0.6f);
            yield return Look(Facing.Right, 0.5f);
            yield return Look(Facing.Up, 0.2f);
            yield return Say(1);                       // Ese golpe otra vez...
            Frame(new Vector2(0f, 2.2f), orthoSize);
            yield return WalkTo(Gm(944f, 470f));
            if (skip) yield break;
            yield return FadeTo(1f, 0.5f);

            // 2. Arcade: de punta a punta, la cámara lo sigue con un poco de adelanto.
            Place(Gm(1420f, 2990f), Facing.Up);
            Frame(new Vector2(0f, 3f), orthoSize, snap: true);
            yield return FadeTo(0f, 0.6f);
            StartCoroutine(SayAfter(2, 1.2f));         // Las máquinas siguen encendidas...
            yield return WalkTo(Gm(1408f, 1910f));
            if (skip) yield break;
            yield return FadeTo(1f, 0.5f);

            // 3. Escenario: pasa entre los animatrónicos quietos; se detiene y mira a los lados.
            Place(Gm(1407f, 4670f), Facing.Up);
            Frame(new Vector2(0f, 4.5f), orthoSize + 1f, snap: true);
            AudioManager.PlayLoop(Sfx.Heartbeat);
            yield return FadeTo(0f, 0.6f);
            yield return WalkTo(Gm(1400f, 4150f), 0.85f);
            if (skip) yield break;
            Face(Facing.Up);
            Frame(new Vector2(0f, 3.2f), orthoSize - 0.5f);
            yield return Wait(0.6f);
            yield return Look(Facing.Left, 0.9f);
            yield return Look(Facing.Right, 0.9f);
            yield return Look(Facing.Up, 0.3f);
            yield return Say(3);                       // Quietos... por ahora.
            yield return Wait(0.4f);
            yield return Say(4);                       // En las fotos viejas eran cinco...
            Frame(new Vector2(0f, 2.5f), orthoSize);
            yield return WalkTo(Gm(1408f, 3610f), 0.8f);
            if (skip) yield break;
            yield return FadeTo(1f, 0.5f);

            // 4. Cuarto secreto: hasta la puerta tapiada; las tablas caen y retrocede del susto.
            AudioManager.StopLoop(Sfx.Heartbeat);
            Place(Gm(4402f, 6386f), Facing.Up);
            Frame(new Vector2(0f, 3.5f), orthoSize, snap: true);
            yield return FadeTo(0f, 0.6f);
            StartCoroutine(SayAfter(5, 1.5f));         // El cuarto que nadie menciona.
            yield return WalkTo(Gm(4400f, 5490f));
            if (skip) yield break;
            Face(Facing.Up);   // de cara a la puerta tapiada (la ruta puede terminar con un paso lateral)
            Frame(new Vector2(0f, 2.6f), orthoSize - 1.2f);
            yield return Wait(1.3f);
            fxSrc.PlayOneShot(boards, 1f);
            shakeAmount = 0.55f;
            if (doorPatch != null) doorPatch.SetActive(true);
            yield return Recoil(1.1f, 0.18f);
            yield return Say(6);                       // ¿Qué fue eso?
            yield return Wait(0.5f);
            yield return Say(7);                       // Las arrancaron... desde adentro.
            Frame(new Vector2(0f, 2.2f), orthoSize - 1.2f);
            yield return WalkTo(Gm(4400f, 5320f), 0.6f);
            if (skip) yield break;
            yield return FadeTo(1f, 0.8f);

            // 5. Sala clausurada: Fausto espera de pie a pocos pasos de la puerta.
            globalLight.intensity = 0f;
            Place(Gm(4384f, 8150f), Facing.Up);
            Frame(new Vector2(0f, 7.2f), orthoSize, snap: true);   // sus ojos quedan dentro del cuadro, no bajo la barra
            yield return FadeTo(0f, 0.8f);
            yield return WalkTo(Gm(4384f, 8105f), 0.4f);
            if (skip) yield break;
            Face(Facing.Up);   // mirando hacia él
            // La linterna falla y se apaga.
            for (int i = 0; i < 7 && !skip; i++)
            {
                bool on = i % 2 == 1;
                flashlight.enabled = on; halo.enabled = on;
                AudioManager.PlaySfx(on ? Sfx.FlashlightOn : Sfx.FlashlightOff, 0.7f);
                yield return Wait(Random.Range(0.06f, 0.24f));
            }
            SetFlashlight(false);
            if (skip) yield break;
            StartCoroutine(Say(8));                    // No, no, no... ahora no, por favor. (a oscuras)
            // En el negro, sus ojos brillan más de lo normal.
            var eyes = fausto != null ? fausto.Find("Ojos") : null;
            var eyesLight = eyes != null ? eyes.GetComponent<Light2D>() : null;
            float eyesBase = eyesLight != null ? eyesLight.intensity : 0f;
            if (eyesLight != null) eyesLight.intensity = eyesBase * 2.4f;
            StartCoroutine(Volume(ambSrc, 0.15f, 1.5f));
            yield return Wait(2.4f);   // negro absoluto: solo brillan sus ojos (luz propia de Fausto)
            // La lámpara del techo parpadea y lo muestra, inmóvil, frente al guardia.
            fxSrc.PlayOneShot(lampBuzz, 0.9f);
            float[] pattern = { 0.12f, 0.26f, 0.08f, 0.17f, 0.05f, 0.35f };
            for (int i = 0; i < pattern.Length && !skip; i++)
            {
                lamp.enabled = i % 2 == 0;
                lamp.intensity = Random.Range(0.6f, 1.1f);
                yield return Wait(pattern[i]);
            }
            lamp.enabled = true; lamp.intensity = 0.85f;
            if (eyesLight != null) eyesLight.intensity = eyesBase;
            fxSrc.PlayOneShot(reveal, 1f);
            shakeAmount = 0.45f;
            yield return Wait(0.6f);
            yield return Say(9, 0.2f);                 // El quinto...
            // Acercamiento lento por encima del hombro del guardia hasta su cara (sin pasar de closeOrtho).
            float faceY = fausto != null ? fausto.position.y + 48f / 32f * 4.9f * 1.12f * 0.68f : GuardPos.y + 10f;
            follow = false;
            Vector2 from = camFocus, to = new Vector2(fausto != null ? fausto.position.x : from.x, faceY - closeOrtho * 0.35f);
            float s0 = camSize;
            for (float t = 0f; t < 5f && !skip; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 5f);
                camFocus = Vector2.Lerp(from, to, k);
                camSize = camSizeTarget = Mathf.Lerp(s0, closeOrtho, k);
                lamp.enabled = Random.value >= 0.012f;
                yield return null;
            }
            lamp.enabled = true;
            if (faustoLine != null) fxSrc.PlayOneShot(faustoLine, 1f);
            yield return Caption("\"" + faustoLineText + "\"", faustoLine != null ? faustoLine.length + 0.6f : 3.5f);
            // La lámpara muere: quedan solo sus ojos, un instante, y negro.
            lamp.enabled = false;
            fxSrc.PlayOneShot(lampBuzz, 0.5f);
            yield return Wait(1.4f);
            yield return FadeTo(1f, 0.25f);
            yield return Wait(1.2f);
        }

        // ---------- Voz del guardia ----------
        IEnumerator Say(int i, float tail = 0.35f)
        {
            if (skip || guardTexts == null || i >= guardTexts.Length) yield break;
            var clip = guardLines != null && i < guardLines.Length ? guardLines[i] : null;
            if (clip != null) voiceSrc.PlayOneShot(clip, SaveSystem.SfxVolume);
            yield return Caption(guardTexts[i], clip != null ? clip.length + tail : 2.4f, true);
        }

        IEnumerator SayAfter(int i, float delay)
        {
            yield return Wait(delay);
            yield return Say(i);
        }

        // ---------- Guardia ----------
        void CreateGuard()
        {
            SpriteRenderer reference = player != null ? player.GetComponentInChildren<SpriteRenderer>(true) : null;
            guard = new GameObject("Guardia (corto)");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(guard.transform, false);
            visual.transform.localScale = new Vector3(guardScale, guardScale, 1f);
            var sr = visual.AddComponent<SpriteRenderer>();
            if (reference != null) { sr.sharedMaterial = reference.sharedMaterial; sr.sortingLayerID = reference.sortingLayerID; }
            guardAnim = visual.AddComponent<SpriteFrameAnimator>();
            guardAnim.SetFrames(guardSprites.Get(guardFacing), false);
            guardAnim.StepAdvanced += s => { if ((s & 1) == 1 && !skip) AudioManager.PlayStep(0.5f); };
            visual.AddComponent<SpriteMotion>();
            guard.AddComponent<YSort>();
        }

        void SetPlayerVisible(bool visible)
        {
            if (player == null) return;
            foreach (var r in player.GetComponentsInChildren<SpriteRenderer>(true)) r.enabled = visible;
        }

        void Place(Vector2 p, Facing f)
        {
            guard.transform.position = p;
            Face(f);
            guardAnim.Play(false);
            flashAngle = f.ToAngle();
        }

        void Face(Facing f)
        {
            guardFacing = f;
            guardAnim.SetFrames(guardSprites.Get(f), true);
        }

        IEnumerator Look(Facing f, float hold)
        {
            Face(f);
            yield return Wait(hold);
        }

        /// <summary>Camina por el mapa (ruta A* de la NavGrid: rodea muebles y paredes).</summary>
        IEnumerator WalkTo(Vector2 target, float speedScale = 1f)
        {
            var path = new List<Vector2>();
            if (NavGrid.Instance == null || !NavGrid.Instance.FindPath(GuardPos, target, path) || path.Count == 0)
            {
                path.Clear();
                path.Add(target);
            }
            float speed = GameUnits.Speed(6f) * guardSpeedScale * speedScale;
            guardAnim.fps = 8f * guardSpeedScale * speedScale;
            guardAnim.Play(true);
            foreach (var wp in path)
            {
                while (!skip)
                {
                    Vector2 p = GuardPos;
                    Vector2 d = wp - p;
                    float step = speed * Time.deltaTime;
                    if (d.magnitude <= step) { guard.transform.position = wp; break; }
                    Vector2 dir = d.normalized;
                    var f = FacingUtil.FromVector(dir, guardFacing);
                    if (f != guardFacing) Face(f);
                    guard.transform.position = p + dir * step;
                    yield return null;
                }
                if (skip) break;
            }
            guardAnim.Play(false);
        }

        /// <summary>Retrocede de golpe mirando al frente (susto).</summary>
        IEnumerator Recoil(float distance, float seconds)
        {
            Vector2 a = GuardPos, b = a + Vector2.down * distance;
            guardAnim.fps = 14f;
            guardAnim.Play(true);
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime)
            {
                guard.transform.position = Vector2.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            guard.transform.position = b;
            guardAnim.Play(false);
        }

        void SetFlashlight(bool on)
        {
            flashlight.enabled = on;
            halo.enabled = on;
        }

        // ---------- Cámara ----------
        /// <summary>Encuadre de la toma: desplazamiento respecto a los pies del guardia y tamaño.</summary>
        void Frame(Vector2 offset, float size, bool snap = false)
        {
            camOffset = offset;
            camSizeTarget = size;
            follow = true;
            if (snap)
            {
                camFocus = GuardPos + offset;
                camVel = Vector2.zero;
                camSize = size;
                camSizeVel = 0f;
            }
        }

        void LateUpdate()
        {
            if (guard == null) return;
            float dt = Time.deltaTime;

            // Linterna: en la mano, apuntando hacia donde mira (gira suave, como una mano real).
            float target = guardFacing.ToAngle();
            flashAngle = Mathf.LerpAngle(flashAngle, target, 1f - Mathf.Exp(-9f * dt));
            Vector2 hand = GuardPos + Vector2.up * (GuardBody * 0.75f);
            flashlight.transform.SetPositionAndRotation(hand, Quaternion.Euler(0f, 0f, flashAngle));
            halo.transform.position = hand;

            if (follow)
            {
                Vector2 lead = guardAnim.IsPlaying ? guardFacing.ToVector() * 1.2f : Vector2.zero;
                camFocus = Vector2.SmoothDamp(camFocus, GuardPos + camOffset + lead, ref camVel, followSmooth);
                camSize = Mathf.SmoothDamp(camSize, camSizeTarget, ref camSizeVel, 0.9f);
            }
            // Cámara en mano muy leve: casi imperceptible, pero quita la rigidez.
            float tt = Time.time;
            Vector2 drift = new Vector2(Mathf.PerlinNoise(tt * 0.35f, 3.1f) - 0.5f, Mathf.PerlinNoise(7.7f, tt * 0.3f) - 0.5f) * 0.25f;
            shakeAmount = Mathf.MoveTowards(shakeAmount, 0f, dt * 1.2f);
            Vector2 shake = shakeAmount > 0f ? Random.insideUnitCircle * shakeAmount : Vector2.zero;
            Vector2 p = ClampToZone(camFocus, camSize) + drift + shake;
            cam.orthographicSize = camSize;
            cam.transform.position = new Vector3(p.x, p.y, -10f);
        }

        /// <summary>Que el encuadre no muestre el vacío fuera de la sala.</summary>
        Vector2 ClampToZone(Vector2 c, float size)
        {
            var zones = MapZones.Instance;
            var z = zones != null ? zones.ZoneAt(GuardPos) : null;
            if (z == null) return c;
            float hh = size, hw = size * cam.aspect;
            Rect r = z.rect;
            c.x = r.width > hw * 2f ? Mathf.Clamp(c.x, r.xMin + hw, r.xMax - hw) : r.center.x;
            c.y = r.height > hh * 2f ? Mathf.Clamp(c.y, r.yMin + hh, r.yMax - hh) : r.center.y;
            return c;
        }

        IEnumerator Wait(float s) { for (float t = 0f; t < s && !skip; t += Time.deltaTime) yield return null; }

        IEnumerator FadeTo(float alpha, float seconds)
        {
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

        /// <param name="guard">true = habla el guardia (blanco, normal); false = Fausto o un rótulo (cálido, en cursiva).</param>
        IEnumerator Caption(string text, float seconds, bool guard = false)
        {
            caption.text = text;
            caption.fontStyle = guard ? FontStyle.Normal : FontStyle.Italic;
            Color baseColor = guard ? new Color(0.95f, 0.95f, 0.95f) : new Color(0.92f, 0.86f, 0.78f);
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime)
            {
                float a = Mathf.Min(1f, t / 0.25f) * Mathf.Min(1f, (seconds - t) / 0.35f);
                caption.color = new Color(baseColor.r, baseColor.g, baseColor.b, a);
                yield return null;
            }
            if (caption.text == text) caption.text = "";
        }

        /// <summary>El botón Saltar aparece al segundo; el botón Atrás de Android (Escape) también salta.</summary>
        IEnumerator SkipWatcher()
        {
            yield return new WaitForSeconds(1f);
            if (skipButton != null) skipButton.gameObject.SetActive(true);
            while (!skip)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) Skip();
                yield return null;
            }
        }

        void Skip()
        {
            if (skip) return;
            skip = true;
            if (voiceSrc != null) voiceSrc.Stop();
            AudioManager.PlaySfx(Sfx.UiClick);
            if (skipButton != null) skipButton.interactable = false;
        }

        // ---------- Capa visual: barras de cine, viñeta, grano y fundidos ----------
        GameObject overlayRoot;

        void BuildOverlay()
        {
            overlayRoot = new GameObject("Corto noche 5", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = overlayRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 950;
            var scaler = overlayRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            var v = Stretch("Viñeta").gameObject.AddComponent<RawImage>();
            v.texture = VignetteTexture();
            v.color = new Color(0f, 0f, 0f, 0.85f);
            v.raycastTarget = false;
            grain = Stretch("Grano").gameObject.AddComponent<RawImage>();
            grain.color = new Color(1f, 1f, 1f, 0.025f);   // grano sutil: la escena es oscura y el ruido no debe taparla
            grain.raycastTarget = false;
            Bar("Barra arriba", 1f);
            Bar("Barra abajo", 0f);
            fade = Stretch("Fundido").gameObject.AddComponent<Image>();
            fade.color = Color.black;
            fade.raycastTarget = false;
            caption = Label("Texto", new Vector2(0.5f, 0f), new Vector2(0f, 150f), 40, FontStyle.Italic);
            skipHint = Label("Saltar (texto)", new Vector2(1f, 0f), new Vector2(-180f, 50f), 24, FontStyle.Normal);
            skipHint.text = "";
            BuildSkipButton();
        }

        /// <summary>Botón Saltar abajo a la derecha, sobre la barra de cine: opcional, no se salta por accidente.</summary>
        void BuildSkipButton()
        {
            var go = new GameObject("Boton saltar", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            go.transform.SetParent(overlayRoot.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-40f, 22f);
            rt.sizeDelta = new Vector2(250f, 78f);
            var img = go.GetComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.55f);
            go.GetComponent<Outline>().effectColor = new Color(1f, 1f, 1f, 0.45f);
            skipButton = go.GetComponent<Button>();
            skipButton.onClick.AddListener(Skip);
            var label = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(go.transform, false);
            var lrt = (RectTransform)label.transform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            var t = label.GetComponent<Text>();
            t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text = "SALTAR  \u25BA";
            t.fontSize = 32; t.fontStyle = FontStyle.Bold;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(1f, 1f, 1f, 0.9f);
            t.raycastTarget = false;
            go.SetActive(false);
        }

        Texture2D vignetteTex;
        Texture2D VignetteTexture()
        {
            const int W = 128, H = 72;
            vignetteTex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x + 0.5f) / W * 2f - 1f, dy = (y + 0.5f) / H * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 1.1f);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.25f, d));
                    px[y * W + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            vignetteTex.SetPixels32(px);
            vignetteTex.Apply(false);
            return vignetteTex;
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
                for (int i = 0; i < grainPx.Length; i++) { byte b = (byte)Random.Range(40, 150); grainPx[i] = new Color32(b, b, b, 255); }
                grainTex.SetPixels32(grainPx);
                grainTex.Apply(false);
                yield return new WaitForSeconds(0.05f);
            }
        }

        void OnDestroy()
        {
            if (vignetteTex != null) Destroy(vignetteTex);
        }
    }
}
