using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>
    /// Base de los cortometrajes con la vista cenital del juego (corto de inicio de la noche 1 y corto de la noche 4):
    /// el guardia con su linterna en la mano, la cámara que lo sigue, la capa de cine (barras, viñeta, grano y
    /// fundidos), los subtítulos de su voz y el botón Saltar. Play() guarda el estado del juego, corre Scene() y
    /// lo deja todo como estaba.
    /// </summary>
    public abstract class CinematicBase : MonoBehaviour
    {
        [SerializeField] protected Camera cam;
        [SerializeField] protected ZoneCamera zoneCamera;
        [SerializeField] protected LightingController lighting;
        [SerializeField] protected Light2D globalLight;
        [Tooltip("Haz de la linterna (igual que el del juego)")]
        [SerializeField] protected Light2D flashlight;
        [Tooltip("Centro del haz (igual que el del juego)")]
        [SerializeField] protected Light2D core;
        [SerializeField] protected Light2D halo;
        [SerializeField] protected Light2D lamp;
        [SerializeField] protected PlayerController player;

        [Header("Guardia")]
        [SerializeField] protected DirectionalSprites guardSprites;
        [SerializeField] protected DirectionalSprites guardRunSprites;
        [SerializeField] protected float guardScale = 4.3f;
        [SerializeField] protected float guardSpeedScale = 0.55f;   // camina más despacio que en el juego: inseguro, alerta
        [Tooltip("Voz del guardia, en orden de la historia")]
        [SerializeField] protected AudioClip[] guardLines;
        [SerializeField] protected string[] guardTexts;

        [Header("Cámara")]
        [SerializeField] protected float orthoSize = 9f;
        [SerializeField] protected float followSmooth = 0.45f;

        protected AudioSource ambSrc, fxSrc, voiceSrc;
        protected bool running;
        protected Sprite pixel;
        protected Button skipButton;
        protected Image fade;
        protected Text caption, skipHint;
        protected RawImage grain;
        Texture2D grainTex;
        Color32[] grainPx;
        protected bool skip;

        // Guardia del corto
        protected GameObject guard;
        protected SpriteFrameAnimator guardAnim;
        protected HeldFlashlight guardHeld;
        protected float guardAim = 0f;
        protected Vector2 lastGuardPos;
        protected Facing guardFacing = Facing.Up;

        // Cámara
        protected bool follow;
        protected Vector2 camFocus, camVel, camOffset;
        protected float camSize, camSizeTarget, camSizeVel;
        protected float shakeAmount;
        /// <summary>Encuadre libre (fuera de las salas): no se limita a la sala de la cámara.</summary>
        protected bool freeCamera;

        protected static Vector2 Gm(float x, float y) => GameUnits.FromGm(x, y);
        protected Vector2 GuardPos => guard != null ? (Vector2)guard.transform.position : Vector2.zero;

        /// <summary>Nombre del lienzo de la capa de cine.</summary>
        protected abstract string OverlayName { get; }
        protected abstract IEnumerator Scene();
        /// <summary>Antes de la primera toma: guarda lo propio del corto.</summary>
        protected virtual void OnBegin() { }
        /// <summary>Después de la última toma (o al saltar): deja lo propio del corto como estaba.</summary>
        protected virtual void OnEnd() { }

        Canvas[] hiddenCanvases;
        bool zcWas, lcWas, playerLightWas;
        float prevSize, prevGlobal;
        Color prevColor;
        Flashlight playerLight;

        public IEnumerator Play()
        {
            // Todo lo demás de la interfaz se oculta; el juego aún no está en marcha (nada se mueve).
            hiddenCanvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var c in hiddenCanvases) if (c.isRootCanvas) c.enabled = false;
            skip = false;
            BuildOverlay();
            ambSrc = gameObject.AddComponent<AudioSource>();
            fxSrc = gameObject.AddComponent<AudioSource>();
            voiceSrc = gameObject.AddComponent<AudioSource>();
            ambSrc.loop = true; ambSrc.volume = 0f;

            zcWas = zoneCamera.enabled; lcWas = lighting.enabled;
            prevSize = cam.orthographicSize;
            prevGlobal = globalLight.intensity;
            prevColor = globalLight.color;
            zoneCamera.enabled = false;
            lighting.enabled = false;
            camSize = camSizeTarget = orthoSize;
            cam.orthographicSize = orthoSize;
            if (lamp != null) lamp.enabled = false;
            SetPlayerVisible(false);
            // La linterna real del jugador se apaga durante el corto (el guardia lleva la suya).
            playerLight = FindFirstObjectByType<Flashlight>();
            playerLightWas = playerLight != null && playerLight.gameObject.activeSelf;
            if (playerLightWas) playerLight.gameObject.SetActive(false);
            CreateGuard();
            OnBegin();

            StartCoroutine(Grain());
            StartCoroutine(SkipWatcher());

            if (!skip) yield return Scene();

            // Fin: restaura todo como estaba.
            follow = false;
            freeCamera = false;
            fade.color = Color.black;
            ambSrc.Stop(); fxSrc.Stop(); voiceSrc.Stop();
            OnEnd();
            AudioManager.StopLoop(Sfx.Heartbeat);
            SetFlashlight(false);
            if (lamp != null) lamp.enabled = false;
            globalLight.intensity = prevGlobal; globalLight.color = prevColor;
            cam.orthographicSize = prevSize;
            cam.transform.rotation = Quaternion.identity;
            if (guard != null) Destroy(guard);
            SetPlayerVisible(true);
            if (playerLightWas && playerLight != null) playerLight.gameObject.SetActive(true);
            zoneCamera.enabled = zcWas; lighting.enabled = lcWas;
            zoneCamera.Snap();
            foreach (var c in hiddenCanvases) if (c != null) c.enabled = true;
            StopAllCoroutines();
            Destroy(ambSrc); Destroy(fxSrc); Destroy(voiceSrc);
            if (grainTex != null) Destroy(grainTex);
            if (glowTex != null) Destroy(glowTex);
            if (vignetteTex != null) Destroy(vignetteTex);
            Destroy(overlayRoot);
        }

        protected IEnumerator PanCamera(Vector2 to, float size, float seconds)
        {
            Vector2 a = camFocus; float s0 = camSize;
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                camFocus = Vector2.Lerp(a, to, k);
                camSize = camSizeTarget = Mathf.Lerp(s0, size, k);
                yield return null;
            }
        }

        protected IEnumerator SlowPush(Vector2 to, float size, float seconds)
        {
            Vector2 a = camFocus; float s0 = camSize;
            for (float t = 0f; t < seconds && !skip && !follow; t += Time.deltaTime)
            {
                float k = t / seconds;
                camFocus = Vector2.Lerp(a, to, k);
                camSize = camSizeTarget = Mathf.Lerp(s0, size, k);
                yield return null;
            }
        }

        Texture2D glowTex;
        protected Texture GlowTexture()
        {
            if (glowTex != null) return glowTex;
            const int N = 64;
            glowTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f)) / (N / 2f);
                    float a = Mathf.Clamp01(1f - d); a = a * a;
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            glowTex.SetPixels32(px); glowTex.Apply(false);
            return glowTex;
        }

        Sprite softDot;
        /// <summary>Punto difuso (polvo, halos) de 1 unidad de diámetro.</summary>
        protected Sprite SoftDot()
        {
            if (softDot == null)
            {
                var g = (Texture2D)GlowTexture();
                softDot = Sprite.Create(g, new Rect(0, 0, g.width, g.height), new Vector2(0.5f, 0.5f), g.width);
            }
            return softDot;
        }

        /// <summary>Píxel blanco de 1 unidad (astillas, gotas).</summary>
        protected Sprite Pixel()
        {
            if (pixel == null)
            {
                var tex = new Texture2D(2, 2) { filterMode = FilterMode.Point };
                tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white }); tex.Apply();
                pixel = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
            }
            return pixel;
        }

        /// <summary>SpriteRenderer con el mismo material y capa que el guardia (lo ilumina la luz 2D de la escena).</summary>
        protected SpriteRenderer WorldSprite(string name, Sprite sprite, Vector2 pos, int order, Transform parent = null)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            var reference = guard != null ? guard.GetComponentInChildren<SpriteRenderer>() : null;
            if (reference != null) { sr.sharedMaterial = reference.sharedMaterial; sr.sortingLayerID = reference.sortingLayerID; }
            sr.sortingOrder = order;
            return sr;
        }

        // ---------- Voz del guardia ----------
        protected IEnumerator Say(int i, float tail = 0.35f)
        {
            if (skip || guardTexts == null || i >= guardTexts.Length) yield break;
            var clip = guardLines != null && i < guardLines.Length ? guardLines[i] : null;
            if (clip != null) voiceSrc.PlayOneShot(clip, SaveSystem.SfxVolume);
            yield return Caption(guardTexts[i], clip != null ? clip.length + tail : 2.4f, true);
        }

        protected IEnumerator SayAfter(int i, float delay)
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
            guardAnim.StepAdvanced += s => { if ((s & 1) == 1 && !skip && guardSteps) AudioManager.PlayStep(running ? 1f : 0.5f); };
            visual.AddComponent<SpriteMotion>().ConfigurePixelPerfect();
            // La misma linterna en la mano que el jugador (gira 360° y la luz sale de su lente).
            var template = player != null ? player.GetComponentInChildren<HeldFlashlight>(true) : null;
            if (template != null) guardHeld = HeldFlashlight.CloneOnto(template, sr);
            guard.AddComponent<YSort>();
        }

        /// <summary>Pasos del guardia audibles (fuera, sobre el asfalto mojado, los pone el propio corto).</summary>
        protected bool guardSteps = true;

        void SetPlayerVisible(bool visible)
        {
            if (player == null) return;
            foreach (var r in player.GetComponentsInChildren<SpriteRenderer>(true)) r.enabled = visible;
        }

        protected void Place(Vector2 p, Facing f)
        {
            guard.transform.position = p;
            lastGuardPos = p;
            Face(f);
            guardAim = f.ToAngle();
            guardAnim.Play(false);
        }

        protected void Face(Facing f)
        {
            guardFacing = f;
            guardAnim.SetFrames((running ? guardRunSprites : guardSprites).Get(f), true);
        }

        protected IEnumerator Look(Facing f, float hold)
        {
            Face(f);
            yield return Wait(hold);
        }

        /// <summary>Camina por el mapa (ruta A* de la NavGrid: rodea muebles y paredes).</summary>
        protected IEnumerator WalkTo(Vector2 target, float speedScale = 1f, bool run = false)
        {
            running = run;
            Face(guardFacing);
            var path = new List<Vector2>();
            if (NavGrid.Instance == null || !NavGrid.Instance.FindPath(GuardPos, target, path) || path.Count == 0)
            {
                path.Clear();
                path.Add(target);
            }
            float speed = run ? GameUnits.Speed(6f) * 1.55f * speedScale : GameUnits.Speed(6f) * guardSpeedScale * speedScale;
            guardAnim.fps = run ? 13f : 8f * guardSpeedScale * speedScale;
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
            if (running) { running = false; Face(guardFacing); }
        }

        /// <summary>Retrocede de golpe mirando al frente (susto).</summary>
        protected IEnumerator Recoil(float distance, float seconds)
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

        /// <summary>Mismos valores que la linterna del juego a oscuras: haz 2,3, centro 1,6 y halo 0,45.</summary>
        protected void SetFlashlight(bool on)
        {
            if (flashlight != null) { flashlight.enabled = on; flashlight.intensity = 2.3f; }
            if (core != null) { core.enabled = on; core.intensity = 1.6f; }
            if (halo != null) { halo.enabled = on; halo.intensity = 0.45f; }
            if (guardHeld != null) guardHeld.Visible = on || flashlightInHand;
        }

        /// <summary>La linterna se ve en la mano aunque esté apagada (dentro del edificio).</summary>
        protected bool flashlightInHand = true;

        /// <summary>Mano que sostiene la linterna, en píxeles del sprite (32x52, origen en los pies). Igual que Flashlight.</summary>
        static Vector2 HandOffset(Facing f)
        {
            switch (f)
            {
                case Facing.Down: return new Vector2(5f, 12f);
                case Facing.Up: return new Vector2(-5f, 16f);
                case Facing.Right: return new Vector2(9f, 13.5f);
                default: return new Vector2(-9f, 13.5f);
            }
        }

        // ---------- Cámara ----------
        /// <summary>Encuadre de la toma: desplazamiento respecto a los pies del guardia y tamaño.</summary>
        protected void Frame(Vector2 offset, float size, bool snap = false)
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

        /// <summary>Cámara fija en un punto (tomas sin seguir al guardia).</summary>
        protected void Hold(Vector2 focus, float size)
        {
            follow = false;
            camFocus = focus;
            camSize = camSizeTarget = size;
            camVel = Vector2.zero; camSizeVel = 0f;
        }

        protected virtual void LateUpdate()
        {
            if (guard == null) return;
            float dt = Time.deltaTime;

            // Linterna: igual que en el juego (nace en la mano y apunta a donde mira).
            // Apunta hacia donde camina (360°), girando como una mano y sin salirse del lado del cuerpo.
            Vector2 gp = GuardPos, mv = gp - lastGuardPos;
            lastGuardPos = gp;
            float aimTarget = guardAnim.IsPlaying && mv.sqrMagnitude > 1e-6f && mv.sqrMagnitude < 1f ? Mathf.Atan2(-mv.x, mv.y) * Mathf.Rad2Deg : guardFacing.ToAngle();
            guardAim = Mathf.MoveTowardsAngle(guardAim, aimTarget, 600f * dt);
            float faceAng = guardFacing.ToAngle();
            guardAim = Mathf.Repeat(faceAng + Mathf.Clamp(Mathf.DeltaAngle(faceAng, guardAim), -70f, 70f), 360f);
            Vector2 lens;
            if (guardHeld != null)
            {
                guardHeld.Visible = flashlightInHand || (flashlight != null && flashlight.enabled);
                guardHeld.Angle = guardAim;
                guardHeld.Behind = guardFacing == Facing.Up;
                lens = guardHeld.LensWorld;
            }
            else lens = GuardPos + HandOffset(guardFacing) * (guardScale / 32f);
            if (flashlight != null) flashlight.transform.parent.SetPositionAndRotation(lens, Quaternion.Euler(0f, 0f, guardAim));
            // Misma variación mínima de bombilla que la linterna del juego.
            if (flashlight != null && flashlight.enabled)
            {
                float k = 1f + (Mathf.PerlinNoise(Time.time * 7f, 0.3f) - 0.5f) * 0.06f;
                flashlight.intensity = 2.3f * k;
                if (core != null) core.intensity = 1.6f * k;
                if (halo != null) halo.intensity = 0.45f * k;
            }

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
            Vector2 p = (freeCamera ? camFocus : ClampToZone(camFocus, camSize)) + drift + shake;
            cam.orthographicSize = camSize;
            cam.transform.position = new Vector3(p.x, p.y, -10f);
        }

        /// <summary>Que el encuadre no muestre el vacío fuera de la sala.</summary>
        Vector2 ClampToZone(Vector2 c, float size)
        {
            var zones = MapZones.Instance;
            var z = zones != null ? zones.ZoneAt(follow ? GuardPos : camFocus) : null;
            if (z == null) return c;
            float hh = size, hw = size * cam.aspect;
            Rect r = z.rect;
            c.x = r.width > hw * 2f ? Mathf.Clamp(c.x, r.xMin + hw, r.xMax - hw) : r.center.x;
            c.y = r.height > hh * 2f ? Mathf.Clamp(c.y, r.yMin + hh, r.yMax - hh) : r.center.y;
            return c;
        }

        protected IEnumerator Wait(float s) { for (float t = 0f; t < s && !skip; t += Time.deltaTime) yield return null; }

        protected IEnumerator FadeTo(float alpha, float seconds)
        {
            float a0 = fade.color.a;
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime)
            {
                fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(a0, alpha, t / seconds));
                yield return null;
            }
            fade.color = new Color(0f, 0f, 0f, alpha);
        }

        protected IEnumerator Volume(AudioSource s, float target, float seconds)
        {
            float v0 = s.volume;
            target *= SaveSystem.AmbienceVolume;
            for (float t = 0f; t < seconds; t += Time.deltaTime) { s.volume = Mathf.Lerp(v0, target, t / seconds); yield return null; }
            s.volume = target;
        }

        /// <param name="guard">true = habla el guardia (blanco, normal); false = Fausto o un rótulo (cálido, en cursiva).</param>
        protected IEnumerator Caption(string text, float seconds, bool guard = false)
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

        protected virtual void Skip()
        {
            if (skip) return;
            skip = true;
            if (voiceSrc != null) voiceSrc.Stop();
            AudioManager.PlaySfx(Sfx.UiClick);
            if (skipButton != null) skipButton.interactable = false;
        }

        // ---------- Capa visual: barras de cine, viñeta, grano y fundidos ----------
        protected GameObject overlayRoot;
        /// <summary>Capa a pantalla completa bajo la viñeta (lluvia, destellos): lo que va encima de la imagen y debajo del cine.</summary>
        protected RectTransform screenFx;

        void BuildOverlay()
        {
            overlayRoot = new GameObject(OverlayName, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = overlayRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 950;
            var scaler = overlayRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            screenFx = Stretch("Efectos");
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
            t.font = GameFonts.Bold;
            t.text = "SALTAR  ►";
            t.fontSize = 32;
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

        protected RectTransform Stretch(string n, Transform parent = null)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(parent != null ? parent : overlayRoot.transform, false);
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

        protected Text Label(string n, Vector2 anchor, Vector2 pos, int size, FontStyle style, Transform parent = null)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(parent != null ? parent : overlayRoot.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(1600f, 90f);
            var t = go.AddComponent<Text>();
            t.fontSize = size; t.fontStyle = style; t.alignment = TextAnchor.MiddleCenter;
            GameFonts.Apply(t);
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

        protected virtual void OnDestroy()
        {
            if (vignetteTex != null) Destroy(vignetteTex);
        }
    }
}
