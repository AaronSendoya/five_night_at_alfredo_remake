using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>
    /// Cortometraje antes de la noche 5 (solo la primera vez, después de superar la 4), en PRIMERA PERSONA.
    /// Cada sala se arma en 3D con su propio fondo pixel art: la parte de abajo del dibujo se tiende como piso en
    /// perspectiva y la de arriba se levanta como pared del fondo. Una cámara a la altura de los ojos camina con
    /// balanceo de cabeza y linterna: oficina, arcade, escenario (los animatrónicos quietos en su sitio) y cuarto
    /// secreto, donde caen las tablas de la puerta. En la Sala clausurada la linterna muere, brillan los ojos de
    /// Fausto en la oscuridad y una lámpara parpadea mostrándolo inactivo. Se puede saltar tocando la pantalla.
    /// Todo se construye en una capa propia lejos del mapa y se destruye al terminar.
    /// </summary>
    public class Night5Cinematic : MonoBehaviour
    {
        [System.Serializable]
        public class Room
        {
            public string name;
            public Sprite background;
            [Tooltip("Fila (px desde arriba) donde termina la pared del fondo y empieza el piso")]
            public float wallSplitPx = 560f;
            [Tooltip("Inicio y fin del recorrido (px del dibujo, desde arriba-izquierda)")]
            public Vector2 fromPx, toPx;
        }

        [SerializeField] Camera mainCamera;
        [SerializeField] GameObject doorPatch;
        [SerializeField] Material unlitMaterial;
        [SerializeField] Room[] rooms;   // oficina, arcade, escenario, cuarto secreto, sala clausurada
        [SerializeField] Sprite openDoorSprite;
        [SerializeField] Vector2 openDoorPx = new Vector2(1316f, 72f);
        [SerializeField] Sprite faustoSprite;
        [SerializeField] float faustoHeight = 8.2f;
        [SerializeField] Vector2 faustoPx = new Vector2(1408f, 1180f);
        [SerializeField] Sprite[] stageSprites;
        [SerializeField] Vector2[] stagePx;
        [SerializeField] float animatronicHeight = 7.35f;
        [SerializeField] Sprite glowSprite;

        [Header("Sonido")]
        [SerializeField] AudioClip ambience;
        [SerializeField] AudioClip boards;
        [SerializeField] AudioClip lampBuzz;
        [SerializeField] AudioClip reveal;
        [SerializeField] AudioClip faustoLine;
        [SerializeField] string faustoLineText = "You took so long... I have been waiting for you.";

        [Header("Cámara en primera persona")]
        [SerializeField] float eyeHeight = 5.2f;
        [SerializeField] float fov = 64f;
        [SerializeField] float walkSpeed = 4.2f;
        [SerializeField] float wallScale = 0.75f;
        [SerializeField] float ambient = 0.72f;

        const int Layer = 31;
        const float Ppu = 32f;
        static readonly Vector3 Origin = new Vector3(-20000f, 0f, 0f);

        Camera cam;
        AudioSource ambSrc, fxSrc;
        Image fade;
        RawImage vignette, grain;
        Text caption, skipHint;
        Texture2D grainTex, vignetteTex;
        Color32[] grainPx;
        GameObject overlayRoot, roomRoot;
        SpriteRenderer[] lit = new SpriteRenderer[0];
        Room cur;
        bool skip;
        float stepAcc, yaw, bobT;

        public IEnumerator Play()
        {
            var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var c in canvases) if (c.isRootCanvas) c.enabled = false;
            BuildOverlay();
            ambSrc = gameObject.AddComponent<AudioSource>();
            fxSrc = gameObject.AddComponent<AudioSource>();
            ambSrc.loop = true; ambSrc.clip = ambience; ambSrc.volume = 0f; ambSrc.Play();

            var camGo = new GameObject("Camara primera persona");
            camGo.transform.SetParent(transform, false);
            cam = camGo.AddComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = fov;
            cam.nearClipPlane = 0.05f; cam.farClipPlane = 300f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = 1 << Layer;
            cam.depth = 50f;
            if (mainCamera != null) mainCamera.enabled = false;
            if (doorPatch != null) doorPatch.SetActive(false);

            StartCoroutine(Grain());
            StartCoroutine(SkipWatcher());
            yield return Scene();

            // Fin: todo vuelve a como estaba; la puerta queda abierta (noche 5).
            fade.color = Color.black;
            ambSrc.Stop(); fxSrc.Stop();
            AudioManager.StopLoop(Sfx.Heartbeat);
            if (doorPatch != null) doorPatch.SetActive(true);
            if (mainCamera != null) mainCamera.enabled = true;
            foreach (var c in canvases) if (c != null) c.enabled = true;
            StopAllCoroutines();
            if (roomRoot != null) Destroy(roomRoot);
            Destroy(cam.gameObject);
            if (grainTex != null) Destroy(grainTex);
            if (vignetteTex != null) Destroy(vignetteTex);
            Destroy(overlayRoot);
        }

        IEnumerator Scene()
        {
            // Oficina
            Build(0);
            yield return FadeTo(0f, 1.6f);
            StartCoroutine(Volume(ambSrc, 0.55f, 3f));
            yield return Caption("Cuarta noche... superada.", 2.6f);
            yield return Walk(cur.fromPx, cur.toPx);
            if (skip) yield break;
            yield return FadeTo(1f, 0.5f);

            // Arcade
            Build(1);
            yield return FadeTo(0f, 0.6f);
            yield return Walk(cur.fromPx, cur.toPx);
            if (skip) yield break;
            yield return FadeTo(1f, 0.5f);

            // Escenario: los animatrónicos quietos en su sitio, mirando.
            Build(2);
            AddStageAnimatronics();
            AudioManager.PlayLoop(Sfx.Heartbeat);
            yield return FadeTo(0f, 0.6f);
            yield return Walk(cur.fromPx, cur.toPx, 0.7f);
            if (skip) yield break;
            yield return FadeTo(1f, 0.5f);

            // Cuarto secreto: hasta la puerta tapiada.
            Build(3);
            var patch = AddOnWall(openDoorSprite, openDoorPx, 2);
            patch.gameObject.SetActive(false);
            yield return FadeTo(0f, 0.6f);
            yield return Walk(cur.fromPx, cur.toPx, 0.8f);
            if (skip) yield break;
            yield return Wait(1.0f);
            fxSrc.PlayOneShot(boards, 1f);
            yield return Shake(0.45f, 0.18f);
            patch.gameObject.SetActive(true);
            yield return Wait(1.4f);
            Vector2 inDoor = new Vector2(cur.toPx.x, cur.wallSplitPx - 6f);
            yield return Walk(cur.toPx, inDoor, 0.5f);
            if (skip) yield break;
            yield return FadeTo(1f, 0.6f);

            // Sala clausurada: oscuridad total.
            AudioManager.StopLoop(Sfx.Heartbeat);
            Build(4);
            var fausto = AddBillboard(faustoSprite, faustoPx, faustoHeight, 3);
            var eyes = AddEyes(fausto.transform);
            SetLight(0.32f);
            yield return FadeTo(0f, 0.8f);
            yield return Walk(cur.fromPx, Vector2.Lerp(cur.fromPx, cur.toPx, 0.35f), 0.45f);
            // La linterna falla y se apaga.
            for (int i = 0; i < 7 && !skip; i++)
            {
                SetLight(i % 2 == 0 ? 0.02f : 0.32f);
                AudioManager.PlaySfx(i % 2 == 0 ? Sfx.FlashlightOff : Sfx.FlashlightOn, 0.7f);
                yield return Wait(Random.Range(0.06f, 0.22f));
            }
            SetLight(0f);
            vignette.color = Color.black;
            if (skip) yield break;
            StartCoroutine(Volume(ambSrc, 0.15f, 1.5f));
            yield return Wait(1.0f);
            eyes.SetActive(true);          // en el negro absoluto solo brillan sus ojos
            yield return Wait(2.2f);
            // La lámpara del techo parpadea y lo muestra, inactivo, en medio de la sala.
            fxSrc.PlayOneShot(lampBuzz, 0.9f);
            vignette.color = new Color(0f, 0f, 0f, 0.55f);
            float[] pattern = { 0.12f, 0.26f, 0.08f, 0.17f, 0.05f, 0.35f };
            for (int i = 0; i < pattern.Length && !skip; i++)
            {
                SetLight(i % 2 == 0 ? Random.Range(0.45f, 0.75f) : 0f);
                yield return Wait(pattern[i]);
            }
            SetLight(0.6f);
            fxSrc.PlayOneShot(reveal, 1f);
            yield return Shake(0.6f, 0.12f);
            // Se acerca despacio y levanta la vista hasta su cara.
            Vector3 from = cam.transform.position;
            Vector3 face = fausto.transform.position + Vector3.up * faustoHeight * 0.72f;
            Vector3 to = new Vector3(face.x, eyeHeight + 0.4f, face.z - 3.2f);
            for (float t = 0f; t < 4.5f && !skip; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / 4.5f);
                cam.transform.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(t * 1.3f) * 0.03f;
                cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, Quaternion.LookRotation(face - cam.transform.position), Time.deltaTime * 2.5f);
                cam.fieldOfView = Mathf.Lerp(fov, fov * 0.8f, k);
                SetLight(Random.value < 0.02f ? 0.05f : 0.6f);
                yield return null;
            }
            SetLight(0.6f);
            if (faustoLine != null) fxSrc.PlayOneShot(faustoLine, 1f);
            yield return Caption("\"" + faustoLineText + "\"", faustoLine != null ? faustoLine.length + 0.6f : 3.5f);
            SetLight(0f); eyes.SetActive(false);
            yield return FadeTo(1f, 0.15f);
            yield return Wait(1.2f);
        }

        // ---------- Construcción de una sala en 3D a partir de su fondo ----------
        void Build(int index)
        {
            if (roomRoot != null) Destroy(roomRoot);
            cur = rooms[index];
            roomRoot = new GameObject("Sala (corto) " + cur.name);
            roomRoot.transform.SetParent(transform, false);
            roomRoot.transform.position = Origin;
            var tex = cur.background.texture;
            Rect r = cur.background.rect;
            // En el teléfono el fondo puede venir reducido (máx. 2048): f pasa de px del dibujo original a px de la textura.
            float f = r.width / OrigW;
            float split = cur.wallSplitPx * f;
            float ppu = Ppu * f;
            // Piso: parte de abajo del dibujo, tendida desde z = 0 (borde inferior) hacia el fondo.
            var floorSprite = Sprite.Create(tex, new Rect(r.x, r.y, r.width, r.height - split), new Vector2(0.5f, 0f), ppu, 0, SpriteMeshType.FullRect);
            var floor = NewRenderer("Piso", floorSprite, 0);
            floor.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            // Pared del fondo: parte de arriba del dibujo, de pie al final del piso.
            var wallSprite = Sprite.Create(tex, new Rect(r.x, r.y + r.height - split, r.width, split), new Vector2(0.5f, 0f), ppu, 0, SpriteMeshType.FullRect);
            var wall = NewRenderer("Pared", wallSprite, 1);
            wall.transform.localPosition = new Vector3(0f, 0f, Depth);
            wall.transform.localScale = new Vector3(1f, wallScale, 1f);   // mismo ancho que el piso, algo más baja
            lit = new[] { floor, wall };
            SetLight(ambient);
            vignette.color = new Color(0f, 0f, 0f, 0.92f);
        }

        // Tamaño del dibujo original en px (el mundo usa 32 px por unidad aunque la textura venga reducida).
        float OrigW => cur.background.bounds.size.x * Ppu;
        float OrigH => cur.background.bounds.size.y * Ppu;
        float Depth => (OrigH - cur.wallSplitPx) / Ppu;

        /// <summary>Punto del piso para una posición del dibujo (px desde arriba-izquierda).</summary>
        Vector3 FloorPoint(Vector2 px)
        {
            return Origin + new Vector3((px.x - OrigW * 0.5f) / Ppu, 0f, (OrigH - px.y) / Ppu);
        }

        SpriteRenderer NewRenderer(string n, Sprite s, int order)
        {
            var go = new GameObject(n);
            go.layer = Layer;
            go.transform.SetParent(roomRoot.transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            if (unlitMaterial != null) sr.sharedMaterial = unlitMaterial;
            sr.sortingOrder = order;
            return sr;
        }

        /// <summary>Un sprite pegado a la pared del fondo, en la posición que tiene en el dibujo (px desde arriba-izquierda).</summary>
        SpriteRenderer AddOnWall(Sprite s, Vector2 topLeftPx, int order)
        {
            var copy = Sprite.Create(s.texture, s.rect, new Vector2(0.5f, 0.5f), Ppu, 0, SpriteMeshType.FullRect);
            var sr = NewRenderer("Puerta abierta", copy, order);
            float x = (topLeftPx.x + s.rect.width * 0.5f - OrigW * 0.5f) / Ppu;
            float y = (cur.wallSplitPx - topLeftPx.y - s.rect.height * 0.5f) / Ppu * wallScale;
            sr.transform.localPosition = new Vector3(x, y, Depth - 0.02f);
            sr.transform.localScale = new Vector3(1f, wallScale, 1f);
            var l = new SpriteRenderer[lit.Length + 1]; lit.CopyTo(l, 0); l[lit.Length] = sr; lit = l; sr.color = LightColor(lightNow);
            return sr;
        }

        SpriteRenderer AddBillboard(Sprite s, Vector2 px, float height, int order)
        {
            var sr = NewRenderer("Figura", s, order);
            sr.transform.position = FloorPoint(px);
            float k = height / Mathf.Max(0.001f, s.bounds.size.y);
            sr.transform.localScale = new Vector3(k, k, 1f);
            var l = new SpriteRenderer[lit.Length + 1]; lit.CopyTo(l, 0); l[lit.Length] = sr; lit = l; sr.color = LightColor(lightNow);
            return sr;
        }

        void AddStageAnimatronics()
        {
            if (stageSprites == null || stagePx == null) return;
            for (int i = 0; i < stageSprites.Length && i < stagePx.Length; i++)
                if (stageSprites[i] != null) AddBillboard(stageSprites[i], stagePx[i], animatronicHeight, 3 + i);
        }

        GameObject AddEyes(Transform body)
        {
            var root = new GameObject("Ojos");
            root.layer = Layer;
            root.transform.SetParent(roomRoot.transform, false);
            root.transform.position = body.position + new Vector3(0f, faustoHeight * 0.69f, -0.05f);
            foreach (float x in new[] { -0.42f, 0.42f })
            {
                var g = new GameObject("Ojo");
                g.layer = Layer;
                g.transform.SetParent(root.transform, false);
                g.transform.localPosition = new Vector3(x, 0f, 0f);
                var sr = g.AddComponent<SpriteRenderer>();
                sr.sprite = glowSprite;
                if (unlitMaterial != null) sr.sharedMaterial = unlitMaterial;
                sr.color = new Color(0.7f, 1f, 0.45f, 1f);
                sr.sortingOrder = 20;
                float k = 0.28f / Mathf.Max(0.001f, glowSprite != null ? glowSprite.bounds.size.x : 1f);
                g.transform.localScale = new Vector3(k, k, 1f);
            }
            root.SetActive(false);
            return root;
        }

        float lightNow = 1f;
        static Color LightColor(float v) => new Color(v, v * 0.97f, v * 0.92f, 1f);

        void SetLight(float v)
        {
            lightNow = v;
            var c = LightColor(v);
            foreach (var sr in lit) if (sr != null) sr.color = c;
        }

        // ---------- Cámara ----------
        IEnumerator Walk(Vector2 aPx, Vector2 bPx, float speedScale = 1f)
        {
            Vector3 a = FloorPoint(aPx), b = FloorPoint(bPx);
            float dist = Vector3.Distance(a, b);
            float dur = Mathf.Max(0.3f, dist / (walkSpeed * speedScale));
            Vector3 dir = (b - a).normalized;
            if (dir.sqrMagnitude < 0.01f) dir = Vector3.forward;
            yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            for (float t = 0f; t < dur && !skip; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / dur);
                Vector3 p = Vector3.Lerp(a, b, k);
                bobT += Time.deltaTime * 7.5f * speedScale;
                // Balanceo de cabeza, vaivén lateral y mirada que busca alrededor (primera persona).
                float bob = Mathf.Abs(Mathf.Sin(bobT)) * 0.16f;
                float sway = Mathf.Sin(bobT * 0.5f) * 0.09f;
                Vector3 right = Quaternion.Euler(0f, yaw, 0f) * Vector3.right;
                cam.transform.position = p + Vector3.up * (eyeHeight + bob) + right * sway;
                float look = Mathf.Sin(t * 0.7f) * 9f + Mathf.PerlinNoise(t * 0.4f, 3f) * 6f - 3f;
                cam.transform.rotation = Quaternion.Euler(6f + Mathf.Sin(bobT) * 0.6f, yaw + look, Mathf.Sin(bobT * 0.5f) * 1.2f);
                stepAcc += dist / dur * Time.deltaTime;
                if (stepAcc > 2.6f) { stepAcc = 0f; AudioManager.PlayStep(0.6f); }
                yield return null;
            }
        }

        IEnumerator Shake(float seconds, float amount)
        {
            Vector3 b = cam.transform.position;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                cam.transform.position = b + Random.insideUnitSphere * amount * (1f - t / seconds);
                yield return null;
            }
            cam.transform.position = b;
        }

        IEnumerator Wait(float s) { for (float t = 0f; t < s && !skip; t += Time.deltaTime) yield return null; }

        IEnumerator FadeTo(float alpha, float seconds)
        {
            if (cam != null && alpha < 0.5f && cur != null)
            {
                // Al aparecer en una sala: de pie en el punto de partida, mirando hacia el destino.
                Vector3 a = FloorPoint(cur.fromPx), b = FloorPoint(cur.toPx);
                Vector3 d = (b - a); yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                if (fade.color.a > 0.9f) { cam.transform.position = a + Vector3.up * eyeHeight; cam.transform.rotation = Quaternion.Euler(6f, yaw, 0f); cam.fieldOfView = fov; }
            }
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

        // ---------- Capa visual: linterna (viñeta), grano, barras y fundidos ----------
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

            vignette = Stretch("Linterna").gameObject.AddComponent<RawImage>();
            vignette.texture = vignetteTex = VignetteTexture();
            vignette.raycastTarget = false;
            grain = Stretch("Grano").gameObject.AddComponent<RawImage>();
            grain.color = new Color(1f, 1f, 1f, 0.022f);
            grain.raycastTarget = false;
            Bar("Barra arriba", 1f); Bar("Barra abajo", 0f);
            fade = Stretch("Fundido").gameObject.AddComponent<Image>();
            fade.color = Color.black;
            fade.raycastTarget = false;
            caption = Label("Texto", new Vector2(0.5f, 0f), new Vector2(0f, 150f), 40, FontStyle.Italic);
            skipHint = Label("Saltar", new Vector2(1f, 0f), new Vector2(-180f, 50f), 24, FontStyle.Normal);
            skipHint.color = new Color(1f, 1f, 1f, 0.45f);
        }

        /// <summary>Círculo de luz de linterna: centro transparente, bordes negros (oscuridad alrededor).</summary>
        static Texture2D VignetteTexture()
        {
            const int W = 256, H = 144;
            var t = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x - W * 0.5f) / (W * 0.5f) * 1.25f, dy = (y - H * 0.47f) / (H * 0.5f);
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.28f, 1.05f, d));
                    px[y * W + x] = new Color32(0, 0, 0, (byte)(a * 255));
                }
            t.SetPixels32(px); t.Apply(false, true);
            return t;
        }

        RectTransform Stretch(string n)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(overlayRoot.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        void Bar(string n, float y)
        {
            var rt = Stretch(n);
            rt.anchorMin = new Vector2(0f, y); rt.anchorMax = new Vector2(1f, y);
            rt.pivot = new Vector2(0.5f, y);
            rt.sizeDelta = new Vector2(0f, 110f);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Color.black; img.raycastTarget = false;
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
