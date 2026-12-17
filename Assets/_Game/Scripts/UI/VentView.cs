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
        [Header("Marca de Fausto (sprites de la interfaz)")]
        [SerializeField] Sprite frameSprite;
        [SerializeField] Sprite plateSprite;
        [SerializeField] Sprite ledSprite;
        [Tooltip("Ficha pixel art con la cabeza de Fausto que avanza por el ducto (si falta, se usa el piloto rojo)")]
        [SerializeField] Sprite faustoSprite;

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
        RectTransform faustoMark, faustoPlate, ductRoot, bannerPlate;
        Text faustoLabel, bannerLabel;
        Image faustoDot, bannerLed;
        Image[] roomFrames, ductDots;
        int faustoTarget = -1;
        const int DuctDotCount = 14;
        static readonly Color Amber = new Color(0.886f, 0.643f, 0.235f);
        static readonly Color Alarm = new Color(0.9f, 0.16f, 0.12f);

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

        /// <summary>
        /// Marca de Fausto sobre el mapa, con el mismo estilo de chapa del resto de la interfaz:
        /// un cartel fijo "FAUSTO EN LOS DUCTOS" (siempre visible mientras se arrastra por ahí), marcos en la rejilla
        /// de la que salió (ámbar) y en la que va a salir (rojo, late), una línea de puntos entre ambas y un piloto rojo
        /// con su placa de nombre que avanza por el ducto.
        /// </summary>
        void BuildFaustoMark()
        {
            if (roomButtons == null || roomButtons.Length == 0 || roomButtons[0] == null) return;
            var parent = (RectTransform)roomButtons[0].transform.parent;

            // Marcos por sala (sin relleno: solo el borde de chapa).
            roomFrames = new Image[roomButtons.Length];
            for (int i = 0; i < roomButtons.Length; i++)
            {
                if (roomButtons[i] == null) continue;
                var fgo = new GameObject("Marco Fausto", typeof(RectTransform), typeof(Image));
                fgo.transform.SetParent(roomButtons[i].transform, false);
                var frt = (RectTransform)fgo.transform;
                frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one; frt.offsetMin = new Vector2(-6f, -6f); frt.offsetMax = new Vector2(6f, 6f);
                var fi = fgo.GetComponent<Image>();
                fi.sprite = frameSprite; fi.type = Image.Type.Sliced; fi.fillCenter = false; fi.raycastTarget = false;
                fi.color = new Color(1f, 1f, 1f, 0f);
                roomFrames[i] = fi;
            }

            // Línea de puntos del ducto.
            var dotsGo = new GameObject("Ducto de Fausto", typeof(RectTransform));
            dotsGo.transform.SetParent(parent, false);
            ductDots = new Image[DuctDotCount];
            for (int i = 0; i < ductDots.Length; i++)
            {
                var d = new GameObject("Punto", typeof(RectTransform), typeof(Image));
                d.transform.SetParent(dotsGo.transform, false);
                var drt = (RectTransform)d.transform;
                drt.sizeDelta = new Vector2(10f, 10f);
                ductDots[i] = d.GetComponent<Image>();
                ductDots[i].raycastTarget = false;
            }
            ductRoot = (RectTransform)dotsGo.transform;

            // Piloto + placa con el nombre.
            var go = new GameObject("Fausto en los ductos", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            faustoMark = (RectTransform)go.transform;
            float iconSize = faustoSprite != null ? 92f : 56f;
            faustoMark.sizeDelta = new Vector2(iconSize, iconSize);
            var dot = new GameObject(faustoSprite != null ? "Ficha de Fausto" : "Piloto", typeof(RectTransform), typeof(Image));
            dot.transform.SetParent(faustoMark, false);
            ((RectTransform)dot.transform).sizeDelta = new Vector2(iconSize, iconSize);
            faustoDot = dot.GetComponent<Image>();
            faustoDot.sprite = faustoSprite != null ? faustoSprite : ledSprite;
            faustoDot.preserveAspect = true;
            faustoDot.raycastTarget = false;
            faustoDot.color = Color.white;
            faustoPlate = MakePlate("Placa", faustoMark, new Vector2(0f, iconSize * 0.5f + 26f), new Vector2(150f, 36f), "FAUSTO", out faustoLabel);

            // Cartel fijo arriba del mapa.
            bannerPlate = MakePlate("Cartel Fausto", parent, new Vector2(0f, -34f), new Vector2(420f, 44f), "FAUSTO EN LOS DUCTOS", out bannerLabel);
            var brt = bannerPlate;
            brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 1f);
            brt.anchoredPosition = new Vector2(0f, -34f);
            bannerLed = new GameObject("Luz", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            bannerLed.transform.SetParent(bannerPlate, false);
            var lrt = (RectTransform)bannerLed.transform;
            lrt.anchorMin = lrt.anchorMax = new Vector2(0f, 0.5f);
            lrt.anchoredPosition = new Vector2(26f, 0f); lrt.sizeDelta = new Vector2(32f, 32f);
            bannerLed.sprite = ledSprite; bannerLed.raycastTarget = false;
            SetFaustoVisible(false);
        }

        RectTransform MakePlate(string name, Transform parent, Vector2 pos, Vector2 size, string text, out Text label)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = plateSprite; img.type = Image.Type.Sliced; img.raycastTarget = false;
            var tgo = new GameObject("Texto", typeof(RectTransform), typeof(Text), typeof(Shadow));
            tgo.transform.SetParent(go.transform, false);
            var trt = (RectTransform)tgo.transform;
            trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = new Vector2(30f, 0f); trt.offsetMax = new Vector2(-10f, 0f);
            label = tgo.GetComponent<Text>();
            label.font = GameFonts.Bold; label.fontSize = 26;
            label.alignment = TextAnchor.MiddleCenter;
            label.horizontalOverflow = HorizontalWrapMode.Overflow; label.verticalOverflow = VerticalWrapMode.Overflow;
            label.color = new Color(0.91f, 0.886f, 0.816f, 1f);
            label.raycastTarget = false;
            label.text = text;
            tgo.GetComponent<Shadow>().effectColor = new Color(0.03f, 0.03f, 0.03f, 0.9f);
            return rt;
        }

        void SetFaustoVisible(bool on)
        {
            if (faustoMark != null) faustoMark.gameObject.SetActive(on);
            if (ductRoot != null) ductRoot.gameObject.SetActive(on);
            if (bannerPlate != null) bannerPlate.gameObject.SetActive(on);
            if (!on && roomFrames != null)
                foreach (var f in roomFrames) if (f != null) { var c = f.color; c.a = 0f; f.color = c; }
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
            if (fausto == null || !fausto.TryGetVentRoute(out var from, out var to, out float t)) { SetFaustoVisible(false); return; }
            SetFaustoVisible(true);
            float beat = Mathf.Abs(Mathf.Sin(pulse * 6f));
            bannerLed.color = new Color(1f, 1f, 1f, 0.4f + 0.6f * beat);
            int a = RoomIndex(from), b = RoomIndex(to);
            bool known = a >= 0 && roomButtons[a] != null;
            faustoMark.gameObject.SetActive(known);
            ductRoot.gameObject.SetActive(known);
            foreach (var f in roomFrames) if (f != null) { var c = f.color; c.a = 0f; f.color = c; }
            if (!known) { bannerLabel.text = "FAUSTO EN LOS DUCTOS"; return; }
            if (b < 0 || roomButtons[b] == null) b = a;
            bool moving = b != a;
            bannerLabel.text = moving ? "FAUSTO EN LOS DUCTOS" : "FAUSTO ACECHA EN LA REJILLA";

            // Marcos: de dónde salió (ámbar fijo) y a dónde va (rojo que late).
            SetFrame(a, moving ? Amber : Alarm, moving ? 0.9f : 0.55f + 0.45f * beat);
            if (moving) { SetFrame(b, Alarm, 0.5f + 0.5f * beat); faustoTarget = b; }

            Vector3 pa = roomButtons[a].transform.position, pb = roomButtons[b].transform.position;
            Vector3 p = Vector3.Lerp(pa, pb, t);
            faustoMark.SetAsLastSibling();
            faustoMark.position = p;
            faustoMark.localScale = Vector3.one * (0.95f + 0.1f * beat);
            if (faustoSprite != null)
            {
                // Se arrastra: la cabeza se mece y da tirones; quieto en la rejilla, asoma y se agazapa.
                float sway = moving ? Mathf.Sin(pulse * 9f) * 9f : Mathf.Sin(pulse * 2.2f) * 4f;
                float bob = moving ? Mathf.Abs(Mathf.Sin(pulse * 9f)) * 6f : Mathf.Sin(pulse * 2.2f) * 3f;
                var drt = faustoDot.rectTransform;
                drt.localRotation = Quaternion.Euler(0f, 0f, sway);
                drt.anchoredPosition = new Vector2(0f, bob);
                drt.localScale = new Vector3(pb.x < pa.x ? -1f : 1f, 1f, 1f);
                faustoDot.color = Color.Lerp(new Color(1f, 0.78f, 0.72f, 1f), Color.white, beat);
            }
            else faustoDot.color = Color.Lerp(new Color(1f, 0.55f, 0.5f, 1f), Color.white, beat);

            // Línea de puntos: los ya recorridos, brillantes; los que faltan, apagados.
            for (int i = 0; i < ductDots.Length; i++)
            {
                float k = ductDots.Length > 1 ? i / (float)(ductDots.Length - 1) : 0f;
                ductDots[i].enabled = moving;
                ductDots[i].transform.position = Vector3.Lerp(pa, pb, k);
                ductDots[i].color = k <= t ? new Color(Alarm.r, Alarm.g, Alarm.b, 0.95f) : new Color(Amber.r, Amber.g, Amber.b, 0.45f);
            }
            if (moving) ductRoot.SetAsLastSibling();
            faustoMark.SetAsLastSibling();
            bannerPlate.SetAsLastSibling();
        }

        void SetFrame(int room, Color col, float alpha)
        {
            if (roomFrames == null || room < 0 || room >= roomFrames.Length || roomFrames[room] == null) return;
            col.a = alpha;
            roomFrames[room].color = col;
            roomFrames[room].transform.SetAsLastSibling();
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
                t.font = GameFonts.Bold;
                t.fontSize = 18; t.alignment = TextAnchor.MiddleCenter;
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
            SetFaustoVisible(false);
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
