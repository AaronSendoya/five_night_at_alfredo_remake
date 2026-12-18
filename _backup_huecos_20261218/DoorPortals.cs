using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Alfredo
{
    /// <summary>
    /// Huecos de puerta con la sala del otro lado en tiempo real.
    ///
    /// Cada hueco (el vano oscuro pintado en el fondo de la sala) se cubre con una imagen en vivo de la sala vecina
    /// como una VENTANA 1:1: una cámara ortográfica, sin girar y a la misma escala que la del jugador, que mira la
    /// franja de la otra sala que empieza en el umbral de su puerta y se aleja de él. Los sprites del juego están
    /// tumbados en el plano del suelo, así que cualquier cámara inclinada (perspectiva) los aplasta y meter toda la
    /// sala en el vano la convierte en una miniatura: por eso aquí no hay perspectiva ni reducción. La profundidad la
    /// da el shader, que oscurece hacia el fondo y junto a las jambas.
    ///
    /// Lo que solo existe para el jugador de la otra sala (la cortina del lado de enfrente de las puertas de la
    /// oficina) no se dibuja en los huecos: si no, al cerrar la puerta se veía bajar una segunda cortina en el vano.
    ///
    /// Coste: una cámara por hueco que solo se dibuja cuando el hueco está en pantalla (la cámara del jugador o el
    /// monitor de cámaras, que usa la misma cámara), por turnos y con un tope de cámaras por segundo y por fotograma.
    /// Cada RenderTexture mide lo que el hueco en píxeles del juego (como mucho 512 de lado).
    ///
    /// Luz: igual que los monitores del escritorio, mientras se dibuja un hueco se pone la luz global con el valor
    /// REAL de la sala del otro lado (perfiles de LightingController, solo lectura) y al terminar se devuelve lo que
    /// había. Con el monitor de cámaras en visión nocturna se usa la intensidad infrarroja. No cambia mecánicas:
    /// los pasos, las puertas y la electricidad siguen igual.
    /// </summary>
    public class DoorPortals : MonoBehaviour
    {
        [System.Serializable]
        public class Portal
        {
            public string name;
            [Tooltip("Hueco de este lado, en unidades del mundo")] public Rect hole;
            [Tooltip("Lo que se ve por él: franja de la otra sala, en unidades del mundo")] public Rect view;
            [Tooltip("Sala del otro lado (zona de map.json): da la luz")] public string viewZone;
            [Tooltip("Hacia dónde mira la cámara en la otra sala, en el mundo (arriba = (0,1))")] public Vector2 farDir = Vector2.up;
            [Tooltip("Hacia dónde queda lo lejano dentro del hueco, en pantalla. (0,0) = igual que farDir")] public Vector2 holeUp;
            [Tooltip("Umbral de la puerta de enfrente (borde del suelo de la otra sala), en unidades del mundo")] public Vector2 origin;
            [Tooltip("Paso de esta puerta: si está apagado (puerta tapiada) no se ve nada")] public Warp warp;
            [Tooltip("Cortina de la oficina, si la hay: cerrada tapa el hueco")] public OfficeDoor door;
            [Tooltip("Alto de la pared del fondo de la otra sala (desde su borde superior hasta donde empieza el suelo), en unidades. 0 = sin pared de frente")]
            public float wallBand;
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

        const float PixelsPerUnit = 32f;

        Camera[] cams, wallCams;
        RenderTexture[] targets;
        MeshRenderer[] quads;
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
        float nightIntensity = 0.9f, defOn = 0.75f, defLow = 0.25f, defOff = 0.065f;
        Color offColor = new Color(0.55f, 0.62f, 0.85f);
        float savedIntensity; Color savedColor;
        float flickerTimer; bool flickerHigh = true;

        void Start()
        {
            if (portals == null || portals.Length == 0 || shader == null) { enabled = false; return; }
            ReadLighting();
            main = Camera.main;
            var mesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            int n = portals.Length;
            cams = new Camera[n]; wallCams = new Camera[n]; targets = new RenderTexture[n]; quads = new MeshRenderer[n];
            lastRender = new float[n]; wasShown = new bool[n];
            for (int i = 0; i < n; i++)
            {
                var p = portals[i];
                Vector2 far = Axis(p.farDir.sqrMagnitude > 0.01f ? p.farDir : Vector2.up);
                Rect view = ViewRect(p.hole, p.origin, far);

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
                mat.SetTexture("_WallTex", rt);
                mat.SetFloat("_WallFrac", 0f);
                mat.SetVector("_FarDir", far);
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
        /// Franja de la otra sala del mismo tamaño que el hueco que empieza en el umbral de enfrente (origin) y se
        /// aleja de él hacia "far": el borde del hueco que toca esta sala enseña el umbral, y lo de dentro, lo que
        /// sigue. Centrada en el umbral a lo ancho.
        /// </summary>
        static Rect ViewRect(Rect hole, Vector2 origin, Vector2 far)
        {
            float w = hole.width, h = hole.height;
            if (far.y > 0.5f) return new Rect(origin.x - w * 0.5f, origin.y, w, h);
            if (far.y < -0.5f) return new Rect(origin.x - w * 0.5f, origin.y - h, w, h);
            if (far.x > 0.5f) return new Rect(origin.x, origin.y - h * 0.5f, w, h);
            return new Rect(origin.x - w, origin.y - h * 0.5f, w, h);
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            if (targets != null) foreach (var rt in targets) if (rt != null) rt.Release();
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
            offColor = Get("offColor", offColor);
        }

        /// <summary>El hueco se ve: la puerta no está tapiada y, si tiene cortina, no está cerrada del todo.</summary>
        bool Open(Portal p)
        {
            if (p.door != null) return p.door.ShutterShown < 0.999f;
            return p.warp == null || p.warp.gameObject.activeInHierarchy;
        }

        void Update()
        {
            foreach (int i in drawing)
            {
                if (cams[i] != null) cams[i].enabled = false;
                if (wallCams[i] != null) wallCams[i].enabled = false;
            }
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
                if (wallCams[i] != null) wallCams[i].enabled = true;
                lastRender[i] = Time.unscaledTime;
                drawing.Add(i);
            }
        }

        int IndexOf(Camera cam)
        {
            if (cams == null) return -1;
            for (int i = 0; i < cams.Length; i++) if (cams[i] == cam || wallCams[i] == cam) return i;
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
            var power = PowerSystem.Instance;
            if (power == null) return;
            if (power.NightVision && CameraMonitor.AnyOpen)
            {
                globalLight.intensity = nightIntensity;
                globalLight.color = Color.white;
                return;
            }
            Level(portals[i].viewZone, out float on, out float low, out float off, out Color tint);
            float target;
            switch (power.State)
            {
                case PowerState.On: target = on; break;
                case PowerState.Off: target = off; break;
                default:
                    flickerTimer -= Time.unscaledDeltaTime;
                    if (flickerTimer <= 0f) { flickerTimer = Random.Range(0.05f, 0.35f); flickerHigh = Random.value < 0.5f; }
                    target = flickerHigh ? on : low;
                    break;
            }
            globalLight.intensity = target;
            globalLight.color = Color.Lerp(tint, offColor, Mathf.InverseLerp(on, off, target));
        }

        void OnEndCamera(ScriptableRenderContext ctx, Camera cam)
        {
            if (IndexOf(cam) < 0) return;
            foreach (var q in quads) if (q != null) q.forceRenderingOff = false;
            foreach (var r in hidden) if (r != null) r.forceRenderingOff = false;
            if (globalLight != null) { globalLight.intensity = savedIntensity; globalLight.color = savedColor; }
        }

        void Level(string zone, out float on, out float low, out float off, out Color tint)
        {
            if (rooms != null)
                foreach (var r in rooms)
                    if (r != null && r.zone == zone) { on = r.on; low = r.flickerLow; off = r.off; tint = r.tint; return; }
            on = defOn; low = defLow; off = defOff; tint = Color.white;
        }
    }
}
