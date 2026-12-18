using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Alfredo
{
    /// <summary>
    /// Huecos de puerta con la sala del otro lado en tiempo real, con profundidad y luz.
    ///
    /// Cada hueco (el vano oscuro pintado en el fondo de la sala) se cubre con un quad que muestra la sala vecina.
    /// Una cámara ortográfica SIN GIRAR (los sprites están tumbados en el plano: inclinarla los aplasta) dibuja la
    /// franja de suelo de la otra sala que empieza en el umbral de su puerta. El shader (DoorPortal) la recompone:
    /// - Escala hacia el fondo igual en alto y ancho (lo lejano se ve más pequeño, nada se deforma).
    /// - Puertas de arriba: arriba del vano, la pared del fondo de la sala vecina, tomada de su imagen de fondo.
    /// - Luz: la imagen se dibuja con una luz neutra conocida y el shader la vuelve a iluminar con la luz ambiente
    ///   real de la sala vecina (penumbra que crece hacia el fondo) y con la linterna del jugador, calculada en el
    ///   espacio que hay detrás del vano y recortada por las jambas. Así el vano está oscuro por defecto y la
    ///   linterna lo ilumina de forma creíble.
    ///
    /// Lo que solo existe para el jugador de la otra sala (la cortina del lado de enfrente de las puertas de la
    /// oficina) no se dibuja en los huecos: si no, al cerrar la puerta se veía bajar una segunda cortina en el vano.
    ///
    /// Coste: una cámara por hueco que solo se dibuja cuando el hueco está en pantalla, por turnos y con tope de
    /// cámaras por segundo y por fotograma (igual que antes). Cada RenderTexture mide lo que la franja vista en
    /// píxeles del juego (como mucho 512 de lado). La pared del fondo no usa cámara: es la imagen de fondo de la sala.
    /// No cambia mecánicas: los pasos, las puertas y la electricidad siguen igual; la luz global solo se toca
    /// mientras se dibuja un hueco y se devuelve al terminar.
    /// </summary>
    public class DoorPortals : MonoBehaviour
    {
        [System.Serializable]
        public class Portal
        {
            public string name;
            [Tooltip("Hueco de este lado, en unidades del mundo")] public Rect hole;
            [Tooltip("(Sin uso: la franja se calcula a partir del hueco y del umbral de enfrente)")] public Rect view;
            [Tooltip("Sala del otro lado (zona de map.json): da la luz")] public string viewZone;
            [Tooltip("Hacia dónde queda la otra sala, en el mundo (arriba = (0,1))")] public Vector2 farDir = Vector2.up;
            [Tooltip("(Sin uso: lo lejano queda siempre hacia farDir)")] public Vector2 holeUp;
            [Tooltip("Umbral de la puerta de enfrente (borde del suelo de la otra sala), en unidades del mundo")] public Vector2 origin;
            [Tooltip("Paso de esta puerta: si está apagado (puerta tapiada) no se ve nada")] public Warp warp;
            [Tooltip("Cortina de la oficina, si la hay: cerrada tapa el hueco")] public OfficeDoor door;
            [Tooltip("Alto de la pared del fondo de la otra sala (desde su borde superior hasta donde empieza el suelo), en unidades. 0 = sin pared")]
            public float wallBand;
            [Tooltip("Imagen de fondo de la sala vecina (para la pared del fondo en las puertas de arriba)")]
            public SpriteRenderer wallSource;
        }

        [SerializeField] Portal[] portals;
        [SerializeField] Shader shader;
        [SerializeField] string sortingLayer = "Default";
        [Tooltip("Encima del fondo de la sala (-30000) y del parche de la noche 5; debajo de muebles, cortinas y personajes")]
        [SerializeField] int sortingOrder = -29980;
        [Tooltip("Huecos dibujados por segundo en total")]
        [SerializeField] float renderPerSecond = 60f;
        [Tooltip("Como mucho, huecos dibujados en un mismo fotograma")]
        [SerializeField] int maxPerFrame = 2;
        [Tooltip("Lado mayor máximo de cada imagen (px)")]
        [SerializeField] int maxTextureSize = 512;

        [Header("Profundidad")]
        [Tooltip("Puertas de arriba: parte alta del vano que ocupa la pared del fondo")]
        [SerializeField, Range(0f, 0.6f)] float wallFrac = 0.4f;
        [Tooltip("Puertas de arriba: escala de lo que se ve al final del suelo (1 = sin escorzo)")]
        [SerializeField, Range(0.3f, 1f)] float farScaleUp = 0.62f;
        [Tooltip("Puertas laterales y de abajo: escala al fondo (escorzo más suave: se ven desde arriba)")]
        [SerializeField, Range(0.3f, 1f)] float farScaleSide = 0.82f;
        [Tooltip("Distancia (unidades) a la que la penumbra se come la luz ambiente de la otra sala")]
        [SerializeField] float fogLength = 5f;
        [Tooltip("Distancia extra (unidades) entre el final del suelo visto y la pared del fondo")]
        [SerializeField] float wallGap = 8f;
        [SerializeField, Range(0f, 1f)] float edgeShade = 0.75f;
        [Tooltip("Tamaño de un píxel del arte en unidades (el del jugador: 4,3 / 32)")]
        [SerializeField] float pixelWorld = 0.134f;

        [Header("Luz")]
        [Tooltip("Luz global con la que se dibuja la imagen del hueco (el shader la divide y vuelve a iluminar). 0,5 deja margen a las luces propias de la sala")]
        [SerializeField] float neutralLight = 0.5f;
        [Tooltip("Multiplica la luz ambiente de la otra sala vista por el vano (< 1: más oscuro que la sala, la luz entra poco)")]
        [SerializeField] float ambientScale = 0.6f;
        [Tooltip("Parte de la luz de la sala del jugador que entra por el umbral")]
        [SerializeField] float spillScale = 0.45f;
        [Tooltip("Distancia (unidades) a la que se apaga esa luz dentro del vano")]
        [SerializeField] float spillLength = 1.6f;

        const float PixelsPerUnit = 32f;

        Camera[] cams;
        RenderTexture[] targets;
        MeshRenderer[] quads;
        Material[] mats;
        float[] lastRender;
        bool[] wasShown;
        readonly List<int> drawing = new List<int>();
        readonly List<int> candidates = new List<int>();
        readonly List<Renderer> hidden = new List<Renderer>();
        float budget;
        Camera main;

        // Valores de LightingController (solo lectura), como OfficeMonitorFeeds.
        Light2D globalLight;
        LightingController.RoomLight[] rooms;
        float nightIntensity = 0.9f, defOn = 0.75f, defLow = 0.25f, defOff = 0.065f, defCam = 1.25f;
        Color offColor = new Color(0.55f, 0.62f, 0.85f);
        float savedIntensity; Color savedColor;
        float flickerTimer; bool flickerHigh = true;

        // Linterna del jugador.
        Light2D[] flash = new Light2D[3];
        readonly Vector4[] lightPos = new Vector4[3], lightA = new Vector4[3], lightB = new Vector4[3];
        static readonly int LightPosId = Shader.PropertyToID("_DPLightPos"), LightAId = Shader.PropertyToID("_DPLightA"),
            LightBId = Shader.PropertyToID("_DPLightB"), AmbientId = Shader.PropertyToID("_Ambient"),
            SpillId = Shader.PropertyToID("_DPSpill"), SpillLenId = Shader.PropertyToID("_DPSpillLen");

        void Start()
        {
            if (portals == null || portals.Length == 0 || shader == null) { enabled = false; return; }
            ReadLighting();
            ReadFlashlight();
            main = Camera.main;
            var mesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            int n = portals.Length;
            cams = new Camera[n]; targets = new RenderTexture[n]; quads = new MeshRenderer[n]; mats = new Material[n];
            lastRender = new float[n]; wasShown = new bool[n];
            for (int i = 0; i < n; i++)
            {
                var p = portals[i];
                Vector2 far = Axis(p.farDir.sqrMagnitude > 0.01f ? p.farDir : Vector2.up);
                bool vertical = Mathf.Abs(far.y) > 0.5f;
                float H = vertical ? p.hole.height : p.hole.width;     // fondo del hueco (hacia far)
                float W = vertical ? p.hole.width : p.hole.height;     // ancho del hueco
                var zone = MapZones.Instance != null ? MapZones.Instance.ByName(p.viewZone) : null;
                bool hasWall = far.y > 0.5f && p.wallBand > 0f && p.wallSource != null && p.wallSource.sprite != null && zone != null;
                float frac = hasWall ? wallFrac : 0f;
                float s = far.y > 0.5f ? farScaleUp : farScaleSide;
                float Hf = H * (1f - frac);
                // Profundidad de suelo que se ve con la escala bajando de 1 a s de forma lineal en pantalla.
                float D = Mathf.Abs(1f - s) < 1e-3f ? Hf : Hf * Mathf.Log(1f / s) / (1f - s);
                float viewAcross = W / s;

                Rect view = ViewRect(p.origin, far, D, viewAcross);
                var rt = MakeTarget("Puerta " + p.name, view.width, view.height);
                targets[i] = rt;
                lastRender[i] = -1f;
                var cam = MakeCamera("Camara del hueco (" + p.name + ")", rt);
                cam.orthographic = true;
                cam.orthographicSize = view.height * 0.5f;
                cam.aspect = view.width / view.height;
                cam.nearClipPlane = 0.1f;
                cam.farClipPlane = 200f;
                cam.transform.SetPositionAndRotation(new Vector3(view.center.x, view.center.y, -100f), Quaternion.identity);
                cams[i] = cam;

                var q = new GameObject("Hueco en vivo (" + p.name + ")");
                q.transform.SetParent(transform, false);
                q.transform.SetPositionAndRotation(new Vector3(p.hole.center.x, p.hole.center.y, 0f), Quaternion.identity);
                q.transform.localScale = new Vector3(p.hole.width, p.hole.height, 1f);
                q.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = q.AddComponent<MeshRenderer>();
                var mat = new Material(shader) { name = "Hueco " + p.name };
                mat.SetTexture("_MainTex", rt);
                mat.SetFloat("_WallFrac", frac);
                mat.SetVector("_FarDir", far);
                mat.SetVector("_Geom", new Vector4(H, W, s, D));
                // Umbral de este lado: el borde del hueco que toca la sala (el contrario a far).
                Vector2 c = p.hole.center;
                Vector2 threshold = c - far * (H * 0.5f);
                float wallBase = 0f;
                if (hasWall)
                {
                    wallBase = zone.rect.yMax - p.wallBand;
                    var sp = p.wallSource.sprite;
                    var tex = sp.texture;
                    var b = p.wallSource.bounds;
                    Rect tr = sp.textureRect;
                    // Mundo -> UV de la textura del fondo de la sala vecina.
                    float sx = tr.width / tex.width / b.size.x, sy = tr.height / tex.height / b.size.y;
                    float ox = tr.x / tex.width - b.min.x * sx, oy = tr.y / tex.height - b.min.y * sy;
                    mat.SetTexture("_WallTex", tex);
                    mat.SetVector("_WallST", new Vector4(sx, sy, ox, oy));
                }
                mat.SetVector("_Threshold", new Vector4(threshold.x, threshold.y, p.origin.x, wallBase));
                mat.SetFloat("_AlbedoGain", 1f / Mathf.Max(0.05f, neutralLight));
                mat.SetFloat("_FogLen", fogLength);
                mat.SetFloat("_WallGap", wallGap);
                mat.SetFloat("_EdgeShade", edgeShade);
                mat.SetFloat("_PixelWorld", pixelWorld);
                mats[i] = mat;
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.sortingLayerName = sortingLayer;
                mr.sortingOrder = sortingOrder;
                mr.enabled = false;
                quads[i] = mr;
            }
            // Cortinas del lado de enfrente de las puertas de la oficina: solo para el jugador de esa sala.
            hidden.Clear();
            foreach (var d in FindObjectsByType<OfficeDoor>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (d.FarShutter != null) hidden.AddRange(d.FarShutter.GetComponentsInChildren<Renderer>(true));
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            RenderPipelineManager.endCameraRendering += OnEndCamera;
        }

        RenderTexture MakeTarget(string name, float wUnits, float hUnits)
        {
            float w = Mathf.Max(1f, wUnits * PixelsPerUnit), h = Mathf.Max(1f, hUnits * PixelsPerUnit);
            float k = Mathf.Min(1f, maxTextureSize / Mathf.Max(w, h));
            var rt = new RenderTexture(Mathf.Max(8, Mathf.RoundToInt(w * k)), Mathf.Max(8, Mathf.RoundToInt(h * k)), 16, RenderTextureFormat.ARGB32)
            { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, useMipMap = false };
            rt.Create();
            var prev = RenderTexture.active;
            RenderTexture.active = rt; GL.Clear(true, true, Color.black); RenderTexture.active = prev;
            return rt;
        }

        Camera MakeCamera(string name, RenderTexture rt)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var cam = go.AddComponent<Camera>();
            cam.enabled = false;
            cam.targetTexture = rt;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            cam.cullingMask = main != null ? main.cullingMask : ~0;
            cam.depth = (main != null ? main.depth : 0f) - 11f;
            cam.allowHDR = false;
            cam.allowMSAA = false;
            cam.useOcclusionCulling = false;
            var data = cam.GetUniversalAdditionalCameraData();
            data.renderPostProcessing = false;   // el postproceso lo pone la cámara principal sobre toda la imagen
            data.antialiasing = AntialiasingMode.None;
            return cam;
        }

        /// <summary>La dirección principal (arriba, abajo, izquierda o derecha) más cercana.</summary>
        static Vector2 Axis(Vector2 d) =>
            Mathf.Abs(d.x) > Mathf.Abs(d.y) ? new Vector2(Mathf.Sign(d.x), 0f) : new Vector2(0f, Mathf.Sign(d.y));

        /// <summary>
        /// Franja de suelo de la otra sala que empieza en el umbral de enfrente (origin) y se aleja de él hacia "far"
        /// una profundidad "depth"; de ancho "across" (lo que abarca el vano al fondo), centrada en el umbral.
        /// </summary>
        static Rect ViewRect(Vector2 origin, Vector2 far, float depth, float across)
        {
            if (far.y > 0.5f) return new Rect(origin.x - across * 0.5f, origin.y, across, depth);
            if (far.y < -0.5f) return new Rect(origin.x - across * 0.5f, origin.y - depth, across, depth);
            if (far.x > 0.5f) return new Rect(origin.x, origin.y - across * 0.5f, depth, across);
            return new Rect(origin.x - depth, origin.y - across * 0.5f, depth, across);
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            if (targets != null) foreach (var rt in targets) if (rt != null) rt.Release();
            if (mats != null) foreach (var m in mats) if (m != null) Destroy(m);
        }

        void ReadLighting()
        {
            var lc = FindFirstObjectByType<LightingController>();
            if (lc == null) return;
            const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
            var t = typeof(LightingController);
            T Get<T>(string field, T fallback)
            {
                var fi = t.GetField(field, F);
                return fi != null && fi.GetValue(lc) is T v ? v : fallback;
            }
            globalLight = Get<Light2D>("globalLight", null);
            rooms = Get<LightingController.RoomLight[]>("rooms", null);
            nightIntensity = Get("nightVisionIntensity", nightIntensity);
            defOn = Get("onIntensity", defOn);
            defLow = Get("flickerLowIntensity", defLow);
            defOff = Get("offIntensity", defOff);
            defCam = Get("cameraIntensity", defCam);
            offColor = Get("offColor", offColor);
        }

        void ReadFlashlight()
        {
            var fl = FindFirstObjectByType<Flashlight>(FindObjectsInactive.Include);
            if (fl == null) return;
            const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic;
            string[] names = { "beam", "core", "halo" };
            for (int k = 0; k < 3; k++) flash[k] = typeof(Flashlight).GetField(names[k], F)?.GetValue(fl) as Light2D;
        }

        /// <summary>El hueco se ve: la puerta no está tapiada y, si tiene cortina, no está cerrada del todo.</summary>
        bool Open(Portal p)
        {
            if (p.door != null) return p.door.ShutterShown < 0.999f;
            return p.warp == null || p.warp.gameObject.activeInHierarchy;
        }

        void Update()
        {
            foreach (int i in drawing) if (cams[i] != null) cams[i].enabled = false;
            drawing.Clear();
            if (main == null) main = Camera.main;
            if (main == null) return;

            // Lo que abarca la cámara principal (jugador o monitor de cámaras), con un margen.
            float halfH = main.orthographicSize + 1f, halfW = main.orthographicSize * main.aspect + 1f;
            Vector2 c = main.transform.position;
            var viewRect = new Rect(c.x - halfW, c.y - halfH, halfW * 2f, halfH * 2f);

            candidates.Clear();
            for (int i = 0; i < portals.Length; i++)
            {
                var p = portals[i];
                bool open = Open(p);
                if (quads[i].enabled != open) quads[i].enabled = open;
                bool shown = open && viewRect.Overlaps(p.hole);
                // Recién aparecido en pantalla: se dibuja ya, para no enseñar una imagen vieja.
                if (shown && !wasShown[i]) lastRender[i] = -1f;
                wasShown[i] = shown;
                if (shown) candidates.Add(i);
            }
            if (candidates.Count == 0) { budget = 0f; return; }

            // Luz de cada hueco visible (cada fotograma: la linterna y los parpadeos se mueven aunque no se redibuje la imagen).
            UpdateFlicker();
            UpdateFlashlight();
            // SetVector y no SetColor: el color ya va en espacio lineal (SetColor lo convertiría otra vez).
            foreach (int i in candidates) mats[i].SetVector(AmbientId, (Vector4)Ambient(portals[i].viewZone));

            budget = Mathf.Min(budget + renderPerSecond * Time.unscaledDeltaTime, maxPerFrame);
            // Primero los que llevan más tiempo sin dibujarse.
            candidates.Sort((a, b) => lastRender[a].CompareTo(lastRender[b]));
            foreach (int i in candidates)
            {
                bool fresh = lastRender[i] < 0f;
                if (!fresh && budget < 1f) break;
                if (drawing.Count >= maxPerFrame) break;
                if (!fresh) budget -= 1f;
                cams[i].enabled = true;
                lastRender[i] = Time.unscaledTime;
                drawing.Add(i);
            }
        }

        void UpdateFlicker()
        {
            flickerTimer -= Time.unscaledDeltaTime;
            if (flickerTimer <= 0f) { flickerTimer = Random.Range(0.05f, 0.35f); flickerHigh = Random.value < 0.5f; }
        }

        void UpdateFlashlight()
        {
            for (int k = 0; k < 3; k++)
            {
                var l = flash[k];
                bool on = l != null && l.isActiveAndEnabled && l.intensity > 0f;
                if (!on) { lightPos[k] = new Vector4(1e6f, 1e6f, 0f, 1f); lightA[k] = new Vector4(1f, 0f, -2f, -2f); lightB[k] = Vector4.zero; continue; }
                Vector2 pos = l.transform.position, dir = l.transform.up;
                lightPos[k] = new Vector4(pos.x, pos.y, dir.x, dir.y);
                bool cone = l.pointLightOuterAngle < 359f;
                lightA[k] = new Vector4(l.pointLightOuterRadius, l.pointLightInnerRadius,
                    cone ? Mathf.Cos(l.pointLightOuterAngle * 0.5f * Mathf.Deg2Rad) : -2f,
                    cone ? Mathf.Cos(l.pointLightInnerAngle * 0.5f * Mathf.Deg2Rad) : -2f);
                Color col = l.color.linear * l.intensity;
                lightB[k] = new Vector4(col.r, col.g, col.b, 1f + 2f * l.falloffIntensity);
            }
            Shader.SetGlobalVectorArray(LightPosId, lightPos);
            Shader.SetGlobalVectorArray(LightAId, lightA);
            Shader.SetGlobalVectorArray(LightBId, lightB);
            // La luz global en este momento es la de la sala que se ve (la del jugador o la del monitor).
            Color spill = globalLight != null ? globalLight.color.linear * (globalLight.intensity * spillScale) : Color.black;
            Shader.SetGlobalVector(SpillId, (Vector4)spill);
            Shader.SetGlobalFloat(SpillLenId, spillLength);
        }

        /// <summary>
        /// Luz ambiente real de la sala vecina en este momento (los mismos perfiles que LightingController): con
        /// corriente, parpadeo o apagón; con el monitor abierto, la de las cámaras; en visión nocturna, la infrarroja.
        /// </summary>
        Color Ambient(string zone)
        {
            var power = PowerSystem.Instance;
            Level(zone, out float on, out float low, out float off, out float camLevel, out Color tint);
            if (power == null) return (tint * on * ambientScale).linear;
            if (power.NightVision && CameraMonitor.AnyOpen) return Color.white * nightIntensity;
            float target = power.State == PowerState.On ? on : power.State == PowerState.Off ? off : (flickerHigh ? on : low);
            Color col = Color.Lerp(tint, offColor, Mathf.InverseLerp(on, off, target));
            float k = CameraMonitor.AnyOpen && power.HasLight ? camLevel / Mathf.Max(0.01f, on) : 1f;
            return col.linear * (target * k * ambientScale);
        }

        int IndexOf(Camera cam)
        {
            if (cams == null) return -1;
            for (int i = 0; i < cams.Length; i++) if (cams[i] == cam) return i;
            return -1;
        }

        void OnBeginCamera(ScriptableRenderContext ctx, Camera cam)
        {
            int i = IndexOf(cam);
            if (i < 0) return;
            // Un hueco no se ve dentro de otro (ni dentro de sí mismo).
            foreach (var q in quads) if (q != null) q.forceRenderingOff = true;
            foreach (var r in hidden) if (r != null) r.forceRenderingOff = true;
            if (globalLight == null) return;
            savedIntensity = globalLight.intensity; savedColor = globalLight.color;
            // Luz neutra conocida: el shader recupera el color del suelo y lo ilumina con la luz real.
            globalLight.intensity = neutralLight;
            globalLight.color = Color.white;
        }

        void OnEndCamera(ScriptableRenderContext ctx, Camera cam)
        {
            if (IndexOf(cam) < 0) return;
            foreach (var q in quads) if (q != null) q.forceRenderingOff = false;
            foreach (var r in hidden) if (r != null) r.forceRenderingOff = false;
            if (globalLight != null) { globalLight.intensity = savedIntensity; globalLight.color = savedColor; }
        }

        void Level(string zone, out float on, out float low, out float off, out float camLevel, out Color tint)
        {
            if (rooms != null)
                foreach (var r in rooms)
                    if (r != null && r.zone == zone) { on = r.on; low = r.flickerLow; off = r.off; camLevel = r.camera; tint = r.tint; return; }
            on = defOn; low = defLow; off = defOff; camLevel = defCam; tint = Color.white;
        }
    }
}
