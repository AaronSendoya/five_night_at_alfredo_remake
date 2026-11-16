using UnityEngine;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>
    /// Mapa de ventilaciones (obj_vent_ui): dentro de una ventilación se muestra el mismo mapa del monitor.
    /// Solo las salas con rejilla se pueden tocar para salir por ahí; la sala actual se marca y el
    /// botón con el ícono de salida deja al jugador donde entró.
    /// Si Fausto va por los ductos, una marca muestra en tiempo real por dónde se arrastra (de qué rejilla salió
    /// y hacia cuál va) y la sala de destino avisa "FAUSTO VA HACIA AQUÍ".
    /// </summary>
    public class VentView : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] string[] roomNames;
        [SerializeField] Button[] roomButtons;
        [SerializeField] GameObject[] hereMarkers;
        [SerializeField] Image airFill;

        [Tooltip("Distancia a la rejilla para el aviso fuerte (te espera en la salida)")]
        [SerializeField] float grilleDangerRange = 9f;

        HidingSpot current;
        float pulse;
        Image[] danger;
        Text[] dangerText;
        int[] dangerLevel;      // 0 nada, 1 hay un animatrónico en la sala, 2 está junto a la rejilla
        float scan;
        AnimatronicDirector director;
        FaustoBrain fausto;
        RectTransform faustoMark;
        Text faustoLabel;
        Image faustoDot;
        int faustoTarget = -1;

        void Awake()
        {
            HidingSpot.VentEntered += Open;
            HidingSpot.VentExited += Close;
            panel.SetActive(false);
            BuildDangerMarks();
        }

        void Start()
        {
            director = FindFirstObjectByType<AnimatronicDirector>();
            if (director != null)
                foreach (var a in director.All) if (a is FaustoBrain f) fausto = f;
            BuildFaustoMark();
        }

        /// <summary>Marca de Fausto sobre el mapa: un punto que late y su nombre.</summary>
        void BuildFaustoMark()
        {
            if (roomButtons == null || roomButtons.Length == 0 || roomButtons[0] == null) return;
            var parent = roomButtons[0].transform.parent;
            var go = new GameObject("Fausto en los ductos", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            faustoMark = (RectTransform)go.transform;
            faustoMark.sizeDelta = new Vector2(46f, 46f);
            var dot = new GameObject("Punto", typeof(RectTransform), typeof(Image));
            dot.transform.SetParent(faustoMark, false);
            var drt = (RectTransform)dot.transform;
            drt.sizeDelta = new Vector2(30f, 30f);
            drt.localRotation = Quaternion.Euler(0f, 0f, 45f);
            faustoDot = dot.GetComponent<Image>();
            faustoDot.color = new Color(1f, 0.8f, 0.15f, 1f);
            faustoDot.raycastTarget = false;
            dot.AddComponent<Outline>().effectColor = new Color(0.25f, 0f, 0f, 1f);
            var lgo = new GameObject("Nombre", typeof(RectTransform), typeof(Text), typeof(Shadow));
            lgo.transform.SetParent(faustoMark, false);
            var lrt = (RectTransform)lgo.transform;
            lrt.anchoredPosition = new Vector2(0f, 34f);
            lrt.sizeDelta = new Vector2(200f, 30f);
            faustoLabel = lgo.GetComponent<Text>();
            var any = parent.GetComponentInChildren<Text>();
            faustoLabel.font = any != null ? any.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            faustoLabel.fontSize = 20; faustoLabel.fontStyle = FontStyle.Bold;
            faustoLabel.alignment = TextAnchor.MiddleCenter;
            faustoLabel.horizontalOverflow = HorizontalWrapMode.Overflow;
            faustoLabel.color = new Color(1f, 0.85f, 0.2f, 1f);
            faustoLabel.raycastTarget = false;
            faustoLabel.text = "FAUSTO";
            lgo.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.95f);
            go.SetActive(false);
        }

        int RoomIndex(HidingSpot v)
        {
            if (v == null) return -1;
            for (int i = 0; i < roomNames.Length; i++) if (roomNames[i] == v.DisplayName) return i;
            return -1;
        }

        /// <summary>Mueve la marca entre la rejilla de entrada y la de salida según su avance por los ductos.</summary>
        void UpdateFaustoMark()
        {
            faustoTarget = -1;
            if (faustoMark == null) return;
            if (fausto == null || !fausto.TryGetVentRoute(out var from, out var to, out float t)) { faustoMark.gameObject.SetActive(false); return; }
            int a = RoomIndex(from), b = RoomIndex(to);
            if (a < 0 || roomButtons[a] == null) { faustoMark.gameObject.SetActive(false); return; }
            if (b < 0 || roomButtons[b] == null) b = a;
            faustoMark.gameObject.SetActive(true);
            faustoMark.SetAsLastSibling();
            Vector3 pa = roomButtons[a].transform.position, pb = roomButtons[b].transform.position;
            Vector3 p = Vector3.Lerp(pa, pb, t);
            faustoMark.position = p;
            float beat = Mathf.Abs(Mathf.Sin(pulse * 5f));
            faustoMark.localScale = Vector3.one * (0.9f + 0.25f * beat);
            faustoDot.color = Color.Lerp(new Color(1f, 0.55f, 0.1f, 1f), new Color(1f, 0.9f, 0.2f, 1f), beat);
            faustoLabel.text = b != a ? "FAUSTO" : "FAUSTO (QUIETO)";
            if (b != a) faustoTarget = b;
        }

        /// <summary>Capa roja + rótulo sobre cada sala del mapa (se crean en tiempo de ejecución).</summary>
        void BuildDangerMarks()
        {
            int n = roomButtons.Length;
            danger = new Image[n]; dangerText = new Text[n]; dangerLevel = new int[n];
            for (int i = 0; i < n; i++)
            {
                if (roomButtons[i] == null) continue;
                var parent = roomButtons[i].transform;
                var go = new GameObject("Peligro", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(parent, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = new Vector2(4f, 4f); rt.offsetMax = new Vector2(-4f, -4f);
                go.transform.SetAsFirstSibling(); // debajo del nombre de la sala
                danger[i] = go.GetComponent<Image>();
                danger[i].color = new Color(0.9f, 0.08f, 0.06f, 0f);
                danger[i].raycastTarget = false;

                var label = parent.GetComponentInChildren<Text>();
                var tgo = new GameObject("Aviso", typeof(RectTransform), typeof(Text), typeof(Shadow));
                tgo.transform.SetParent(parent, false);
                var trt = (RectTransform)tgo.transform;
                trt.anchorMin = new Vector2(0f, 0f); trt.anchorMax = new Vector2(1f, 0f); trt.pivot = new Vector2(0.5f, 0f);
                trt.anchoredPosition = new Vector2(0f, 6f); trt.sizeDelta = new Vector2(-8f, 30f);
                var t = tgo.GetComponent<Text>();
                t.font = label != null ? label.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                t.fontSize = 18; t.fontStyle = FontStyle.Bold; t.alignment = TextAnchor.MiddleCenter;
                t.color = Color.white; t.raycastTarget = false;
                t.horizontalOverflow = HorizontalWrapMode.Overflow;
                tgo.GetComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.9f);
                t.text = "";
                dangerText[i] = t;
            }
        }

        /// <summary>¿Hay un animatrónico despierto en esa sala? ¿Está junto a su rejilla?</summary>
        void ScanDanger()
        {
            var zones = MapZones.Instance;
            for (int i = 0; i < roomNames.Length && i < dangerLevel.Length; i++)
            {
                int level = 0;
                var vent = VentIn(roomNames[i]);
                if (director != null && zones != null && vent != null && vent != current)
                {
                    var zone = zones.NearestZone(vent.transform.position);
                    foreach (var a in director.All)
                    {
                        if (a == null || !a.IsAwake || zones.NearestZone(a.Motor.Position) != zone) continue;
                        if (a is FaustoBrain f && f.InVent) continue;   // dentro de los ductos no está "en la sala"
                        level = Mathf.Max(level, Vector2.Distance(a.Motor.Position, vent.ExitPoint) <= grilleDangerRange ? 2 : 1);
                    }
                }
                if (i == faustoTarget) level = Mathf.Max(level, 2);
                dangerLevel[i] = level;
                if (dangerText[i] != null) dangerText[i].text = i == faustoTarget && level == 2 ? "¡FAUSTO VA HACIA AQUÍ!"
                    : level == 2 ? "¡TE ESPERA EN LA REJILLA!" : level == 1 ? "ANIMATRÓNICO AQUÍ" : "";
            }
        }

        void OnDestroy()
        {
            HidingSpot.VentEntered -= Open;
            HidingSpot.VentExited -= Close;
        }

        static HidingSpot VentIn(string room)
        {
            foreach (var v in HidingSpot.Vents)
                if (v != null && v.DisplayName == room) return v;
            return null;
        }

        void Open(HidingSpot vent)
        {
            current = vent;
            panel.SetActive(true);
            scan = 0f;
            for (int i = 0; i < roomButtons.Length; i++)
            {
                var v = VentIn(roomNames[i]);
                if (roomButtons[i] != null) roomButtons[i].interactable = v != null && v != vent;
                if (hereMarkers[i] != null) hereMarkers[i].SetActive(v == vent);
            }
        }

        void Close()
        {
            current = null;
            panel.SetActive(false);
            if (faustoMark != null) faustoMark.gameObject.SetActive(false);
        }

        void Update()
        {
            if (current == null) return;
            if (airFill != null) airFill.fillAmount = current.Air01;
            pulse += Time.unscaledDeltaTime;
            float a = 0.3f + 0.35f * Mathf.Abs(Mathf.Sin(pulse * 3f));
            foreach (var m in hereMarkers)
                if (m != null && m.activeSelf && m.TryGetComponent<Image>(out var img)) { var c = img.color; c.a = a; img.color = c; }

            UpdateFaustoMark();
            scan -= Time.unscaledDeltaTime;
            if (scan <= 0f) { scan = 0.2f; ScanDanger(); }
            for (int i = 0; i < danger.Length; i++)
            {
                if (danger[i] == null) continue;
                int lv = dangerLevel[i];
                float speed = lv == 2 ? 9f : 4f;
                float alpha = lv == 0 ? 0f : (lv == 2 ? 0.45f : 0.25f) + (lv == 2 ? 0.3f : 0.2f) * Mathf.Abs(Mathf.Sin(pulse * speed));
                var c = danger[i].color; c.a = Mathf.MoveTowards(c.a, alpha, Time.unscaledDeltaTime * 4f); danger[i].color = c;
            }
        }

        /// <summary>Tocar una sala del mapa: salir por su ventilación.</summary>
        public void Choose(int index)
        {
            if (current == null || index < 0 || index >= roomNames.Length) return;
            var target = VentIn(roomNames[index]);
            if (target == null) return;
            AudioManager.PlaySfx(Sfx.UiClick);
            current.ExitThrough(target);
        }

        /// <summary>Botón con el ícono de salida: salir por la misma rejilla.</summary>
        public void ExitHere()
        {
            if (current == null) return;
            AudioManager.PlaySfx(Sfx.UiClick);
            current.ExitThrough(current);
        }
    }
}
