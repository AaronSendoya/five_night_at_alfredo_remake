using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Alfredo
{
    /// <summary>
    /// Monitores del escritorio de la oficina con imagen en vivo de seis habitaciones.
    ///
    /// Cada pantalla tiene una cámara ortográfica propia que dibuja su habitación en una RenderTexture pequeña
    /// (la pantalla mide ~80 px en el teléfono), recortada con la forma real del cristal (sp_pantallas_apagadas).
    /// Para no cargar el teléfono solo se dibuja UNA cámara por fotograma, por turnos (cada monitor se refresca a
    /// ~1/6 de los FPS, como un circuito cerrado), y únicamente con el jugador en la oficina, las cámaras con
    /// corriente (el mismo umbral que el monitor y OfficeScreens: 2 fusibles e interruptor arriba) y el monitor de
    /// cámaras cerrado.
    ///
    /// Iluminación: la escena tiene una sola luz global 2D cuya intensidad pone LightingController según la sala que
    /// se ve. Mientras dibuja una de estas cámaras se pone la luz global con el valor REAL de esa habitación (sus
    /// perfiles de LightingController, leídos tal cual: con luz, parpadeo o apagón, sin el realce del monitor) y al
    /// terminar se devuelve exactamente lo que había. Las luces de cada sala, la linterna y los animatrónicos salen
    /// como están. Sin luz en el edificio pero con cámaras (visión nocturna) se usa el mismo mecanismo que el monitor:
    /// el volumen de visión nocturna y la intensidad infrarroja de LightingController, solo para estas cámaras.
    /// No se modifica LightingController ni el sistema eléctrico: solo se leen sus valores.
    /// </summary>
    public class OfficeMonitorFeeds : MonoBehaviour
    {
        [System.Serializable]
        public class Feed
        {
            [Tooltip("Habitación (nombre de zona de map.json)")] public string zone;
            [Tooltip("Cristal de la pantalla en sp_pantallas_apagadas (px, origen arriba a la izquierda)")] public Rect glass;
        }

        [SerializeField] SpriteRenderer overlay;
        [SerializeField] Shader shader;
        [SerializeField] Feed[] feeds =
        {
            new Feed { zone = "Escenario",     glass = new Rect(6, 121, 107, 84) },
            new Feed { zone = "Comedor",       glass = new Rect(162, 6, 80, 59) },
            new Feed { zone = "Arcade",        glass = new Rect(151, 118, 107, 81) },
            new Feed { zone = "Cocina",        glass = new Rect(293, 48, 84, 58) },
            new Feed { zone = "Almacen",       glass = new Rect(296, 151, 79, 59) },
            new Feed { zone = "Mantenimiento", glass = new Rect(413, 149, 67, 104) },
        };
        [Tooltip("Alto de cada RenderTexture (el ancho sigue la proporción de su pantalla)")]
        [SerializeField] int textureHeight = 96;
        [Tooltip("Cámaras dibujadas por segundo en total (una por fotograma como máximo)")]
        [SerializeField] float renderPerSecond = 30f;
        [Tooltip("Cuánto de la sala abarca la cámara (1 = todo el alto)")]
        [SerializeField] float zoom = 0.9f;
        [SerializeField] float panTravel = 6.5f;
        [SerializeField] float panDwell = 2.2f;
        [SerializeField] string officeZone = "Oficina";

        Camera[] cams;
        RenderTexture[] targets;
        MeshRenderer[] quads;
        ZoneInfo[] zones;
        float[] panOffset, flickerTimer, flickerValue;
        int next = -1, rendering = -1;
        float budget;
        bool shown;
        PlayerController player;

        // Valores de LightingController (solo lectura).
        Light2D globalLight;
        Volume nightVolume;
        LightingController.RoomLight[] rooms;
        float nightIntensity = 0.9f, defOn = 0.75f, defLow = 0.25f, defOff = 0.065f;
        Color offColor = new Color(0.55f, 0.62f, 0.85f);
        // Lo que había antes de dibujar una cámara de monitor (se devuelve al terminar).
        float savedIntensity, savedWeight;
        Color savedColor;

        void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
            ReadLighting();
            if (overlay == null || shader == null || MapZones.Instance == null) { enabled = false; return; }

            var sprite = overlay.sprite;
            Texture mask = sprite != null ? sprite.texture : null;
            float ppu = sprite != null ? sprite.pixelsPerUnit : 32f;
            float sw = sprite != null ? sprite.rect.width : 488f, sh = sprite != null ? sprite.rect.height : 258f;
            Vector2 pivot = sprite != null ? sprite.pivot : new Vector2(sw * 0.5f, sh * 0.5f);   // en px, origen abajo
            var quadMesh = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            Camera main = Camera.main;

            int n = feeds.Length;
            cams = new Camera[n]; targets = new RenderTexture[n]; quads = new MeshRenderer[n]; zones = new ZoneInfo[n];
            panOffset = new float[n]; flickerTimer = new float[n]; flickerValue = new float[n];
            for (int i = 0; i < n; i++)
            {
                var f = feeds[i];
                zones[i] = FindZone(f.zone);
                if (zones[i] == null) { Debug.LogWarning("[Alfredo] Monitores: no existe la zona " + f.zone); continue; }

                float aspect = f.glass.width / f.glass.height;
                var rt = new RenderTexture(Mathf.Max(16, Mathf.RoundToInt(textureHeight * aspect)), textureHeight, 16, RenderTextureFormat.ARGB32)
                {
                    name = "Monitor " + f.zone, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, useMipMap = false
                };
                rt.Create();
                var prev = RenderTexture.active;
                RenderTexture.active = rt; GL.Clear(true, true, Color.black); RenderTexture.active = prev;
                targets[i] = rt;

                // Cámara de la habitación (apagada: se enciende un fotograma cuando le toca).
                var cgo = new GameObject("Camara de monitor (" + f.zone + ")");
                cgo.transform.SetParent(transform, false);
                var cam = cgo.AddComponent<Camera>();
                cam.enabled = false;
                cam.orthographic = true;
                cam.targetTexture = rt;
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = Color.black;
                cam.cullingMask = main != null ? main.cullingMask : ~0;
                cam.depth = (main != null ? main.depth : 0f) - 10f;
                cam.allowHDR = false;
                cam.allowMSAA = false;
                cam.useOcclusionCulling = false;
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;   // mismo ambiente de postproceso y, si toca, visión nocturna
                data.antialiasing = AntialiasingMode.None;
                cams[i] = cam;
                panOffset[i] = i * 1.7f;
                flickerValue[i] = 1f;

                // Pantalla: un quad sobre el cristal, del tamaño y con la forma de esa pantalla.
                var q = new GameObject("Imagen en vivo (" + f.zone + ")");
                q.transform.SetParent(overlay.transform, false);
                float cx = f.glass.x + f.glass.width * 0.5f, cy = sh - (f.glass.y + f.glass.height * 0.5f);
                q.transform.localPosition = new Vector3((cx - pivot.x) / ppu, (cy - pivot.y) / ppu, 0f);
                q.transform.localScale = new Vector3(f.glass.width / ppu, f.glass.height / ppu, 1f);
                q.AddComponent<MeshFilter>().sharedMesh = quadMesh;
                var mr = q.AddComponent<MeshRenderer>();
                var mat = new Material(shader) { name = "Monitor " + f.zone };
                mat.SetTexture("_MainTex", rt);
                if (mask != null) mat.SetTexture("_MaskTex", mask);
                mat.SetVector("_MaskRect", new Vector4(f.glass.x / sw, 1f - (f.glass.y + f.glass.height) / sh, f.glass.width / sw, f.glass.height / sh));
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.sortingLayerID = overlay.sortingLayerID;
                mr.sortingOrder = overlay.sortingOrder + 1;
                mr.enabled = false;
                quads[i] = mr;
            }
            RenderPipelineManager.beginCameraRendering += OnBeginCamera;
            RenderPipelineManager.endCameraRendering += OnEndCamera;
        }

        void OnDestroy()
        {
            RenderPipelineManager.beginCameraRendering -= OnBeginCamera;
            RenderPipelineManager.endCameraRendering -= OnEndCamera;
            if (targets != null) foreach (var rt in targets) if (rt != null) rt.Release();
        }

        static ZoneInfo FindZone(string name)
        {
            foreach (var z in MapZones.Instance.Zones) if (z != null && z.name == name) return z;
            return null;
        }

        /// <summary>Lee (sin cambiar nada) la luz global, los perfiles por sala y la visión nocturna de LightingController.</summary>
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
            nightVolume = Get<Volume>("nightVisionVolume", null);
            rooms = Get<LightingController.RoomLight[]>("rooms", null);
            nightIntensity = Get("nightVisionIntensity", nightIntensity);
            defOn = Get("onIntensity", defOn);
            defLow = Get("flickerLowIntensity", defLow);
            defOff = Get("offIntensity", defOff);
            offColor = Get("offColor", offColor);
        }

        void Update()
        {
            // El fotograma anterior se dibujó una cámara: se apaga.
            if (rendering >= 0 && cams[rendering] != null) cams[rendering].enabled = false;
            rendering = -1;

            var power = PowerSystem.Instance;
            bool powered = power != null && power.CamerasPowered;
            if (powered != shown)
            {
                shown = powered;
                foreach (var q in quads) if (q != null) q.enabled = powered;   // sin corriente queda la capa apagada de OfficeScreens
            }
            if (!powered || player == null) return;

            var here = MapZones.Instance.NearestZone(player.Position);
            var gm = GameManager.Instance;
            bool visible = here != null && here.name == officeZone && !CameraMonitor.AnyOpen && gm != null && gm.State == GameState.Playing;
            if (!visible) return;

            budget += renderPerSecond * Time.unscaledDeltaTime;
            if (budget < 1f) return;
            budget = Mathf.Min(budget - 1f, 1f);

            for (int k = 0; k < cams.Length; k++)
            {
                next = (next + 1) % cams.Length;
                if (cams[next] != null) break;
            }
            if (cams[next] == null) return;
            Frame(next);
            cams[next].enabled = true;
            rendering = next;
        }

        /// <summary>Encuadre de vigilancia: toda la altura de la sala y un barrido lento de lado a lado.</summary>
        void Frame(int i)
        {
            var cam = cams[i];
            Rect r = zones[i].rect;
            float aspect = (float)targets[i].width / targets[i].height;
            float size = Mathf.Min(r.height * 0.5f, r.width * 0.5f / aspect) * zoom;
            cam.orthographicSize = size;
            float halfW = size * aspect;
            float range = Mathf.Max(0f, r.width * 0.5f - halfW);
            float cycle = 2f * (panTravel + panDwell);
            float t = Mathf.Repeat(Time.time + panOffset[i] * 3f, cycle);
            float k;
            if (t < panTravel) k = Mathf.SmoothStep(-1f, 1f, t / panTravel);
            else if (t < panTravel + panDwell) k = 1f;
            else if (t < 2f * panTravel + panDwell) k = Mathf.SmoothStep(1f, -1f, (t - panTravel - panDwell) / panTravel);
            else k = -1f;
            cam.transform.position = new Vector3(r.center.x + k * range, r.center.y, -10f);
        }

        int IndexOf(Camera c)
        {
            if (cams == null) return -1;
            for (int i = 0; i < cams.Length; i++) if (cams[i] == c) return i;
            return -1;
        }

        void OnBeginCamera(ScriptableRenderContext ctx, Camera c)
        {
            int i = IndexOf(c);
            if (i < 0) return;
            var power = PowerSystem.Instance;
            if (globalLight != null) { savedIntensity = globalLight.intensity; savedColor = globalLight.color; }
            if (nightVolume != null) savedWeight = nightVolume.weight;
            if (power == null || globalLight == null) return;

            if (power.NightVision)
            {
                // Mismo efecto que el monitor de cámaras en un apagón: foco infrarrojo parejo y volumen nocturno.
                globalLight.intensity = nightIntensity;
                globalLight.color = Color.white;
                if (nightVolume != null) nightVolume.weight = 1f;
                return;
            }
            if (nightVolume != null) nightVolume.weight = 0f;
            // Iluminación real de la sala, como si el jugador estuviera dentro (sin el realce del monitor).
            Level(zones[i].name, out float on, out float low, out float off, out Color tint);
            float target;
            switch (power.State)
            {
                case PowerState.On: target = on; break;
                case PowerState.Off: target = off; break;
                default:
                    flickerTimer[i] -= Time.deltaTime * cams.Length;
                    if (flickerTimer[i] <= 0f) { flickerTimer[i] = Random.Range(0.05f, 0.35f); flickerValue[i] = Random.value < 0.5f ? 0f : 1f; }
                    target = flickerValue[i] > 0.5f ? on : low;
                    break;
            }
            globalLight.intensity = target;
            globalLight.color = Color.Lerp(tint, offColor, Mathf.InverseLerp(on, off, target));
        }

        void OnEndCamera(ScriptableRenderContext ctx, Camera c)
        {
            if (IndexOf(c) < 0) return;
            if (globalLight != null) { globalLight.intensity = savedIntensity; globalLight.color = savedColor; }
            if (nightVolume != null) nightVolume.weight = savedWeight;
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
