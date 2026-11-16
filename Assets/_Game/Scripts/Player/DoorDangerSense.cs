using UnityEngine;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>
    /// Aviso de que un animatrónico va a entrar a TU sala. Hay dos fuentes:
    /// 1) Predicción: cada animatrónico despierto que va camino de otra sala calcula su ruta por las puertas; si pasa
    ///    por la sala del jugador, se sabe por qué puerta entrará y en cuántos segundos llega a ella. Avisa desde
    ///    'warnAheadSeconds' antes, esté donde esté el jugador (también en salas enormes, lejos de cualquier puerta).
    /// 2) Cercanía: si te acercas a una puerta y del otro lado hay un animatrónico cerca de la salida (como antes).
    /// El borde de la pantalla del lado de la puerta late en rojo (cada vez más rápido y fuerte al acercarse), puedes
    /// tener avisos en varios lados a la vez, y suenan sus pasos apagados como a través de la pared.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class DoorDangerSense : MonoBehaviour
    {
        [Header("Predicción de entrada")]
        [Tooltip("Segundos de antelación con que avisa antes de que entre por la puerta")]
        [SerializeField] float warnAheadSeconds = 6.5f;
        [Header("Cercanía a una puerta")]
        [SerializeField] float doorRange = 17f;      // a qué distancia de la puerta empiezas a notarlo
        [SerializeField] float otherSideRange = 22f; // a qué distancia de la salida debe estar el animatrónico
        [Header("Aviso")]
        [SerializeField, Range(0f, 1f)] float maxVolume = 0.75f;
        [SerializeField, Range(0f, 1f)] float maxGlow = 0.85f;
        [SerializeField] float lowPassHz = 650f;

        PlayerController player;
        AnimatronicDirector director;
        AudioSource source;
        RawImage[] edges;            // 0 arriba, 1 abajo, 2 izquierda, 3 derecha
        readonly float[] sideDanger = new float[4];
        readonly float[] sideGlow = new float[4];
        readonly float[] sidePhase = new float[4];
        float evalTimer, soundTimer;
        float danger;
        int side = -1;
        AnimatronicBrain culprit;

        void Awake()
        {
            player = GetComponent<PlayerController>();
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            var lp = gameObject.AddComponent<AudioLowPassFilter>();
            lp.cutoffFrequency = lowPassHz;
            lp.lowpassResonanceQ = 1.2f;
            BuildEdges();
        }

        void Start() => director = FindFirstObjectByType<AnimatronicDirector>();

        void Update()
        {
            var gm = GameManager.Instance;
            bool live = gm != null && gm.IsPlaying && director != null && !player.IsUndetectable;
            evalTimer -= Time.deltaTime;
            if (evalTimer <= 0f) { evalTimer = 0.1f; Evaluate(live); }

            // Sonido: pasos apagados cada poco, más seguidos cuanto más peligro.
            soundTimer -= Time.deltaTime;
            if (live && danger > 0.05f && culprit != null && soundTimer <= 0f)
            {
                var voice = culprit.GetComponent<AnimatronicVoice>();
                var clip = voice != null ? voice.Clip : null;
                if (clip != null)
                {
                    source.panStereo = side == 2 ? -0.6f : side == 3 ? 0.6f : 0f;
                    source.PlayOneShot(clip, Mathf.Lerp(0.3f, 1f, danger) * maxVolume * SaveSystem.SfxVolume);
                }
                soundTimer = Mathf.Lerp(1.8f, 0.8f, danger) + Random.Range(0f, 0.3f);
            }

            // Borde rojo por lado: sube rápido (que se note) y baja más lento (que no parpadee si la predicción vacila).
            for (int i = 0; i < edges.Length; i++)
            {
                float target = live ? sideDanger[i] * maxGlow : 0f;
                sideGlow[i] = Mathf.MoveTowards(sideGlow[i], target, Time.deltaTime * (target > sideGlow[i] ? 3f : 1.2f));
                sidePhase[i] += Time.deltaTime * Mathf.Lerp(3.5f, 9f, sideDanger[i]);   // late más rápido cuanto más cerca
                float pulse = 0.68f + 0.32f * Mathf.Sin(sidePhase[i]);
                var c = edges[i].color;
                c.a = sideGlow[i] * pulse;
                edges[i].color = c;
                edges[i].enabled = c.a > 0.003f;
            }
        }

        int SideOf(Vector2 point)
        {
            Vector2 d = point - player.Position;
            return Mathf.Abs(d.y) >= Mathf.Abs(d.x) ? (d.y > 0f ? 0 : 1) : (d.x < 0f ? 2 : 3);
        }

        void Evaluate(bool live)
        {
            danger = 0f;
            culprit = null;
            System.Array.Clear(sideDanger, 0, sideDanger.Length);
            if (!live) return;
            var zone = player.CurrentZone;
            if (zone == null) return;
            var zones = MapZones.Instance;

            // 1) Predicción: quién va a entrar a esta sala y por dónde.
            foreach (var a in director.All)
            {
                if (a == null || !a.IsAwake) continue;
                if (a is FaustoBrain fb && fb.InVent) continue;   // por los ductos no usa puertas
                if (zones.NearestZone(a.Motor.Position) == zone) continue;
                if (!a.PredictEntry(zone, out var via, out float eta) || eta > warnAheadSeconds) continue;
                float k = Mathf.Lerp(0.45f, 1f, 1f - Mathf.Clamp01(eta / warnAheadSeconds));
                int s = SideOf(via.destination);
                sideDanger[s] = Mathf.Max(sideDanger[s], k);
                if (k > danger) { danger = k; culprit = a; side = s; }
            }

            // 2) Cercanía: alguien al otro lado de una puerta que tienes cerca.
            foreach (var w in Warp.All)
            {
                if (w == null || w.FromZone != zone || w.ToZone == null) continue;
                float dDoor = Vector2.Distance(player.Position, w.area.center);
                if (dDoor > doorRange) continue;
                foreach (var a in director.All)
                {
                    if (a == null || !a.IsAwake) continue;
                    if (zones.NearestZone(a.Motor.Position) != w.ToZone) continue;
                    float dA = Vector2.Distance(a.Motor.Position, w.destination);
                    if (dA > otherSideRange) continue;
                    // Se nota desde lejos (mínimo claro) y crece al acercarte a la puerta o al acercarse él a la salida.
                    float k = Mathf.Lerp(0.35f, 1f, 1f - dDoor / doorRange) * Mathf.Lerp(0.45f, 1f, 1f - dA / otherSideRange);
                    int s = SideOf(w.area.center);
                    sideDanger[s] = Mathf.Max(sideDanger[s], k);
                    if (k > danger) { danger = k; culprit = a; side = s; }
                }
            }
        }

        void BuildEdges()
        {
            var canvasGo = new GameObject("Peligro tras la puerta", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = -5; // sobre el mundo, bajo el HUD y los paneles
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            var grad = new Texture2D(1, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
            {
                float t = y / 63f;                 // 1 = borde de la pantalla
                grad.SetPixel(0, y, new Color(1f, 1f, 1f, t * t));
            }
            grad.Apply();
            var red = new Color(0.92f, 0.04f, 0.03f, 0f);
            edges = new RawImage[4];
            // anchorMin, anchorMax, tamaño, rotación del degradado
            (Vector2 min, Vector2 max, Vector2 size, float rot)[] cfg =
            {
                (new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 260f), 0f),
                (new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 260f), 180f),
                (new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(320f, 0f), 90f),
                (new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(320f, 0f), -90f),
            };
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject("Borde " + i, typeof(RectTransform), typeof(RawImage));
                go.transform.SetParent(canvasGo.transform, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = cfg[i].min; rt.anchorMax = cfg[i].max;
                rt.pivot = new Vector2(cfg[i].min.x == cfg[i].max.x ? cfg[i].min.x : 0.5f, cfg[i].min.y == cfg[i].max.y ? cfg[i].min.y : 0.5f);
                rt.sizeDelta = cfg[i].size;
                rt.anchoredPosition = Vector2.zero;
                var img = go.GetComponent<RawImage>();
                img.texture = grad;
                img.raycastTarget = false;
                img.color = red;
                img.enabled = false;
                // El degradado es vertical (opaco arriba); en los bordes laterales se usa girado en UV.
                if (i == 1) img.uvRect = new Rect(0f, 1f, 1f, -1f);
                edges[i] = img;
            }
            // Laterales: textura horizontal propia (más simple que rotar el RectTransform).
            var gradH = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 64; x++) { float t = 1f - x / 63f; gradH.SetPixel(x, 0, new Color(1f, 1f, 1f, t * t)); }
            gradH.Apply();
            edges[2].texture = gradH;
            edges[3].texture = gradH;
            edges[3].uvRect = new Rect(1f, 0f, -1f, 1f);
        }
    }
}
