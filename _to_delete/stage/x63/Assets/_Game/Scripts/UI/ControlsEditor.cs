using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>
    /// Posición y tamaño guardados de los 4 botones de acción (Usar, Correr, Manivela, Linterna) y del joystick,
    /// y la opacidad de todos los controles. Los botones van en la mitad derecha; el joystick, en el cuadrante
    /// inferior izquierdo (mitad izquierda y mitad inferior) para que no tape las estadísticas de arriba.
    /// </summary>
    public static class ControlLayout
    {
        public static readonly string[] Names = { "Usar", "Correr", "Manivela", "Linterna" };
        public const float MinScale = 0.8f, MaxScale = 1.7f;
        public const string StickName = "Joystick";
        public const float MinOpacity = 0.3f, MaxOpacity = 1f;
        /// <summary>Altura máxima del joystick, en fracción de la pantalla (0,5 = mitad inferior).</summary>
        public const float StickMaxHeight01 = 0.5f;
        const string OpacityKey = "ctl_opacity";

        public static float Opacity
        {
            get => Mathf.Clamp(PlayerPrefs.GetFloat(OpacityKey, 1f), MinOpacity, MaxOpacity);
            set { PlayerPrefs.SetFloat(OpacityKey, Mathf.Clamp(value, MinOpacity, MaxOpacity)); PlayerPrefs.Save(); }
        }

        public static VirtualJoystick FindStick() => Object.FindFirstObjectByType<VirtualJoystick>(FindObjectsInactive.Include);

        /// <summary>La placa del joystick (lo que se mueve en el editor), o null.</summary>
        public static RectTransform StickBase()
        {
            var s = FindStick();
            return s != null ? s.Background : null;
        }

        public static string NameOf(RectTransform rt) => rt != null && rt.GetComponentInParent<VirtualJoystick>() != null ? StickName : rt.name;
        public static bool IsStick(RectTransform rt) => NameOf(rt) == StickName;

        /// <summary>Opacidad en el grupo raíz de los controles (botones y joystick).</summary>
        public static void ApplyOpacity(float alpha)
        {
            var buttons = Find();
            if (buttons.Count == 0) return;
            var root = buttons[0].parent;
            var cg = root.GetComponent<CanvasGroup>();
            if (cg == null) cg = root.gameObject.AddComponent<CanvasGroup>();
            cg.alpha = alpha;
        }

        static readonly Dictionary<string, (Vector2 pos, float scale)> defaults = new Dictionary<string, (Vector2, float)>();

        public static List<RectTransform> Find()
        {
            var list = new List<RectTransform>();
            foreach (var b in Object.FindObjectsByType<TouchButton>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (System.Array.IndexOf(Names, b.name) >= 0) list.Add((RectTransform)b.transform);
            return list;
        }

        static string Key(string name, string field) => $"ctl_{name}_{field}";

        public static void RememberDefaults(List<RectTransform> buttons)
        {
            foreach (var rt in buttons)
                if (!defaults.ContainsKey(NameOf(rt))) defaults[NameOf(rt)] = (rt.anchoredPosition, rt.localScale.x);
        }

        static void SetStickRest(RectTransform rt)
        {
            var s = rt.GetComponentInParent<VirtualJoystick>();
            if (s != null) s.SetRest(rt.anchoredPosition);
        }

        /// <summary>Al empezar la partida: aplica lo que el jugador guardó.</summary>
        public static void ApplySaved()
        {
            var buttons = Find();
            var stick = StickBase();
            if (stick != null) buttons.Add(stick);
            RememberDefaults(buttons);
            foreach (var rt in buttons)
            {
                string n = NameOf(rt);
                if (!PlayerPrefs.HasKey(Key(n, "x"))) continue;
                rt.anchoredPosition = new Vector2(PlayerPrefs.GetFloat(Key(n, "x")), PlayerPrefs.GetFloat(Key(n, "y")));
                rt.localScale = Vector3.one * Mathf.Clamp(PlayerPrefs.GetFloat(Key(n, "s"), 1f), MinScale, MaxScale);
                if (IsStick(rt)) { ClampStick(rt); SetStickRest(rt); }
                SyncRing(rt);
            }
            ApplyOpacity(Opacity);
        }

        public static void Save(List<RectTransform> buttons)
        {
            foreach (var rt in buttons)
            {
                string n = NameOf(rt);
                PlayerPrefs.SetFloat(Key(n, "x"), rt.anchoredPosition.x);
                PlayerPrefs.SetFloat(Key(n, "y"), rt.anchoredPosition.y);
                PlayerPrefs.SetFloat(Key(n, "s"), rt.localScale.x);
                if (IsStick(rt)) SetStickRest(rt);
            }
            PlayerPrefs.Save();
        }

        public static void ResetAll(List<RectTransform> buttons)
        {
            foreach (var rt in buttons)
            {
                string n = NameOf(rt);
                if (defaults.TryGetValue(n, out var d)) { rt.anchoredPosition = d.pos; rt.localScale = Vector3.one * d.scale; }
                PlayerPrefs.DeleteKey(Key(n, "x")); PlayerPrefs.DeleteKey(Key(n, "y")); PlayerPrefs.DeleteKey(Key(n, "s"));
                if (IsStick(rt)) SetStickRest(rt);
                SyncRing(rt);
            }
            PlayerPrefs.DeleteKey(OpacityKey);
            ApplyOpacity(1f);
            PlayerPrefs.Save();
        }

        /// <summary>El anillo de progreso de "Usar" acompaña al botón.</summary>
        public static void SyncRing(RectTransform rt)
        {
            if (rt.name != "Usar" || rt.parent == null) return;
            var ring = rt.parent.Find("Progreso") as RectTransform;
            if (ring == null) return;
            ring.anchoredPosition = rt.anchoredPosition;
            ring.localScale = rt.localScale;
        }

        /// <summary>
        /// Joystick: entero dentro de la mitad izquierda y de la mitad inferior de la pantalla
        /// (no puede subir hasta las estadísticas del jugador).
        /// </summary>
        public static void ClampStick(RectTransform rt)
        {
            var area = rt.parent as RectTransform;
            var root = area != null ? area.parent as RectTransform : null;
            if (root == null) return;
            var c = new Vector3[4];
            root.GetWorldCorners(c);   // 0 abajo izq., 1 arriba izq., 2 arriba der.
            float halfW = rt.rect.width * rt.lossyScale.x * 0.5f, halfH = rt.rect.height * rt.lossyScale.y * 0.5f;
            float xMin = c[0].x + halfW, xMax = (c[0].x + c[2].x) * 0.5f - halfW;
            float yMin = c[0].y + halfH, yMax = c[0].y + (c[1].y - c[0].y) * StickMaxHeight01 - halfH;
            Vector3 p = rt.position;
            p.x = Mathf.Clamp(p.x, xMin, Mathf.Max(xMin, xMax));
            p.y = Mathf.Clamp(p.y, yMin, Mathf.Max(yMin, yMax));
            rt.position = p;
        }

        /// <summary>Mantiene el botón entero en la mitad derecha de la pantalla.</summary>
        public static void Clamp(RectTransform rt)
        {
            if (IsStick(rt)) { ClampStick(rt); return; }
            var parent = rt.parent as RectTransform;
            if (parent == null) return;
            Rect r = parent.rect;
            float half = rt.rect.width * rt.localScale.x * 0.5f;
            Vector3 p = rt.localPosition;
            p.x = Mathf.Clamp(p.x, r.center.x + half, r.xMax - half);
            p.y = Mathf.Clamp(p.y, r.yMin + half, r.yMax - half);
            rt.localPosition = p;
            SyncRing(rt);
        }
    }

    /// <summary>Arrastre de un botón en el modo de edición de controles.</summary>
    public class ControlDragHandle : MonoBehaviour, IPointerDownHandler, IDragHandler
    {
        public ControlsEditor editor;
        Vector2 grabOffset;

        public void OnPointerDown(PointerEventData e)
        {
            var rt = (RectTransform)transform;
            editor.Select(rt);
            RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)rt.parent, e.position, e.pressEventCamera, out var local);
            grabOffset = (Vector2)rt.localPosition - local;
        }

        public void OnDrag(PointerEventData e)
        {
            var rt = (RectTransform)transform;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle((RectTransform)rt.parent, e.position, e.pressEventCamera, out var local)) return;
            rt.localPosition = local + grabOffset;
            ControlLayout.Clamp(rt);
        }
    }

    /// <summary>
    /// Opción "Controles" de la pausa: permite mover y agrandar los 4 botones de acción (mitad derecha) y el
    /// joystick (cuadrante inferior izquierdo), y cambiar la opacidad de los controles.
    /// La interfaz del editor se crea en tiempo de ejecución.
    /// </summary>
    public class ControlsEditor : MonoBehaviour
    {
        [SerializeField] GameObject pausePanel;
        [Header("Piel (solo visual; si faltan, se usan colores planos)")]
        [SerializeField] Sprite consoleFrame;
        [SerializeField] Sprite plate, plateHighlighted, platePressed;
        [SerializeField] Sprite alertPlate, alertHighlighted, alertPressed;
        static readonly Color Bone = new Color(0.91f, 0.886f, 0.816f);

        /// <summary>Mientras es true, el HUD muestra los 4 botones aunque no estén disponibles en ese momento.</summary>
        public static bool Editing { get; private set; }

        List<RectTransform> buttons;
        RectTransform selected;
        GameObject overlay;
        Text sizeLabel, opacityLabel;
        RectTransform stick;
        VirtualJoystick stickInput;
        Image stickImage;
        bool stickRaycast;
        readonly List<Image> highlights = new List<Image>();

        public void Open()
        {
            buttons = ControlLayout.Find();
            if (buttons.Count == 0) return;
            stick = ControlLayout.StickBase();
            if (stick != null)
            {
                buttons.Add(stick);
                stickInput = stick.GetComponentInParent<VirtualJoystick>();
                if (stickInput != null) stickInput.enabled = false;   // mientras se edita no mueve al jugador
                stickImage = stick.GetComponent<Image>();
                if (stickImage != null) { stickRaycast = stickImage.raycastTarget; stickImage.raycastTarget = true; }
            }
            ControlLayout.RememberDefaults(buttons);
            Editing = true;
            foreach (var rt in buttons) rt.gameObject.SetActive(true);
            if (pausePanel != null) pausePanel.SetActive(false);
            BuildOverlay();
            foreach (var rt in buttons)
            {
                var tb = rt.GetComponent<TouchButton>(); if (tb != null) tb.enabled = false;
                var h = rt.gameObject.AddComponent<ControlDragHandle>(); h.editor = this;
                var ring = new GameObject("Seleccion", typeof(RectTransform), typeof(Image));
                ring.transform.SetParent(rt, false);
                var rrt = (RectTransform)ring.transform;
                rrt.anchorMin = Vector2.zero; rrt.anchorMax = Vector2.one; rrt.offsetMin = new Vector2(-10f, -10f); rrt.offsetMax = new Vector2(10f, 10f);
                rrt.SetAsFirstSibling();
                var img = ring.GetComponent<Image>();
                img.sprite = rt.GetComponent<Image>() != null ? rt.GetComponent<Image>().sprite : null;
                img.color = new Color(1f, 0.8f, 0.2f, 0f);
                img.raycastTarget = false;
                highlights.Add(img);
            }
            Select(buttons[0]);
        }

        public void Select(RectTransform rt)
        {
            selected = rt;
            for (int i = 0; i < buttons.Count; i++) highlights[i].color = new Color(1f, 0.8f, 0.2f, buttons[i] == rt ? 0.9f : 0f);
            UpdateLabel();
        }

        void Resize(float delta)
        {
            if (selected == null) return;
            float s = Mathf.Clamp(Mathf.Round((selected.localScale.x + delta) * 10f) / 10f, ControlLayout.MinScale, ControlLayout.MaxScale);
            selected.localScale = Vector3.one * s;
            ControlLayout.Clamp(selected);
            UpdateLabel();
        }

        void UpdateLabel()
        {
            if (sizeLabel != null && selected != null) sizeLabel.text = $"{ControlLayout.NameOf(selected)}: {Mathf.RoundToInt(selected.localScale.x * 100f)} %";
            if (opacityLabel != null) opacityLabel.text = $"Opacidad: {Mathf.RoundToInt(ControlLayout.Opacity * 100f)} %";
        }

        void ChangeOpacity(float delta)
        {
            float a = Mathf.Clamp(Mathf.Round((ControlLayout.Opacity + delta) * 10f) / 10f, ControlLayout.MinOpacity, ControlLayout.MaxOpacity);
            ControlLayout.Opacity = a;
            ControlLayout.ApplyOpacity(a);
            UpdateLabel();
        }

        void Done()
        {
            ControlLayout.Save(buttons);
            Close();
        }

        void ResetLayout()
        {
            ControlLayout.ResetAll(buttons);
            UpdateLabel();
        }

        void OnDisable() { if (Editing && overlay != null) Close(); }

        void Close()
        {
            Editing = false;
            foreach (var rt in buttons)
            {
                var tb = rt.GetComponent<TouchButton>(); if (tb != null) tb.enabled = true;
                var h = rt.GetComponent<ControlDragHandle>(); if (h != null) Destroy(h);
                var sel = rt.Find("Seleccion"); if (sel != null) Destroy(sel.gameObject);
            }
            highlights.Clear();
            if (stickInput != null) stickInput.enabled = true;
            if (stickImage != null) stickImage.raycastTarget = stickRaycast;
            if (overlay != null) Destroy(overlay);
            if (pausePanel != null) pausePanel.SetActive(true);
        }

        void BuildOverlay()
        {
            var parent = (RectTransform)buttons[0].parent;
            overlay = new GameObject("EditorControles", typeof(RectTransform));
            overlay.transform.SetParent(parent, false);
            overlay.transform.SetAsLastSibling();    // encima del joystick; la mitad derecha no bloquea toques, así los botones se pueden arrastrar
            var ort = (RectTransform)overlay.transform;
            ort.anchorMin = Vector2.zero; ort.anchorMax = Vector2.one; ort.offsetMin = ort.offsetMax = Vector2.zero;
            // Lienzo propio por encima del joystick (que tapa la mitad izquierda). La mitad derecha no bloquea toques,
            // así los 4 botones de abajo se siguen pudiendo arrastrar.
            var cv = overlay.AddComponent<Canvas>();
            cv.overrideSorting = true;
            cv.sortingOrder = 800;
            overlay.AddComponent<GraphicRaycaster>();

            // La opacidad elegida no debe atenuar al propio editor.
            overlay.AddComponent<CanvasGroup>().ignoreParentGroups = true;

            // Panel en el cuadrante superior izquierdo (sobre las estadísticas): abajo a la izquierda queda libre para el joystick.
            var q0 = new Vector2(0f, 0.5f); var q1 = new Vector2(0.5f, 1f);
            Panel("Oscuro", ort, q0, q1, new Color(0f, 0f, 0f, 0.88f));
            if (consoleFrame != null)
            {
                var frame = Panel("Consola", ort, q0, q1, Color.white);
                frame.offsetMin = new Vector2(16f, 16f); frame.offsetMax = new Vector2(-16f, -16f);
                var fimg = frame.GetComponent<Image>();
                fimg.sprite = consoleFrame; fimg.type = Image.Type.Sliced; fimg.pixelsPerUnitMultiplier = 0.25f;
                fimg.color = new Color(1f, 1f, 1f, 0.9f);
            }
            Panel("ZonaPermitida", ort, new Vector2(0.5f, 0f), Vector2.one, new Color(1f, 1f, 1f, 0.06f));
            Panel("ZonaJoystick", ort, Vector2.zero, new Vector2(0.5f, 0.5f), new Color(0.4f, 0.8f, 1f, 0.06f));
            Panel("Linea", ort, new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Color(1f, 0.8f, 0.2f, 0.7f)).offsetMax = new Vector2(3f, 0f);
            Panel("LineaJoystick", ort, new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Color(1f, 0.8f, 0.2f, 0.7f)).offsetMax = new Vector2(0f, 3f);

            var c = new Vector2(0.25f, 0.75f);
            var title = Label(ort, "CONTROLES", 52, c, new Vector2(0f, 205f), new Vector2(800f, 70f), FontStyle.Bold);
            title.color = Bone;
            title.gameObject.AddComponent<Shadow>().effectColor = new Color(0.03f, 0.03f, 0.03f, 0.9f);
            Label(ort, "Arrastra un control para moverlo.\nBotones: mitad derecha. Joystick: abajo a la izquierda.", 24, c, new Vector2(0f, 143f), new Vector2(860f, 70f), FontStyle.Normal);
            sizeLabel = Label(ort, "", 30, c, new Vector2(0f, 82f), new Vector2(800f, 44f), FontStyle.Bold);
            sizeLabel.color = new Color(1f, 0.8f, 0.2f);
            Button(ort, "−", c, new Vector2(-100f, 30f), new Vector2(140f, 70f), () => Resize(-0.1f));
            Button(ort, "+", c, new Vector2(100f, 30f), new Vector2(140f, 70f), () => Resize(0.1f));
            opacityLabel = Label(ort, "", 30, c, new Vector2(0f, -40f), new Vector2(800f, 44f), FontStyle.Bold);
            opacityLabel.color = new Color(1f, 0.8f, 0.2f);
            Button(ort, "−", c, new Vector2(-100f, -92f), new Vector2(140f, 70f), () => ChangeOpacity(-0.1f));
            Button(ort, "+", c, new Vector2(100f, -92f), new Vector2(140f, 70f), () => ChangeOpacity(0.1f));
            Button(ort, "Restablecer", c, new Vector2(-150f, -190f), new Vector2(270f, 80f), ResetLayout);
            Button(ort, "Listo", c, new Vector2(150f, -190f), new Vector2(270f, 80f), Done, true);
            UpdateLabel();
        }

        static RectTransform Panel(string name, RectTransform parent, Vector2 min, Vector2 max, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = min; rt.anchorMax = max; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>(); img.color = c; img.raycastTarget = name == "Oscuro";
            return rt;
        }

        static Text Label(RectTransform parent, string text, int size, Vector2 anchor, Vector2 pos, Vector2 box, FontStyle style)
        {
            var go = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = box;
            var t = go.GetComponent<Text>();
            t.fontSize = size; t.fontStyle = style; t.alignment = TextAnchor.MiddleCenter; t.color = new Color(0.9f, 0.9f, 0.9f);
            GameFonts.Apply(t);
            t.raycastTarget = false; t.text = text;
            return t;
        }

        void Button(RectTransform parent, string text, Vector2 anchor, Vector2 pos, Vector2 size, UnityEngine.Events.UnityAction onClick, bool accent = false)
        {
            var go = new GameObject("Boton " + text, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            var button = go.GetComponent<Button>();
            img.color = accent ? new Color(0.75f, 0.12f, 0.12f) : new Color(0.2f, 0.2f, 0.22f);
            var normal = accent ? alertPlate : plate;
            if (normal != null)
            {
                // Placa de chapa como en la pausa: intercambio de sprites para resaltado y presionado.
                img.sprite = normal; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 0.25f; img.color = Color.white;
                button.transition = Selectable.Transition.SpriteSwap;
                var hi = accent ? alertHighlighted : plateHighlighted;
                button.spriteState = new SpriteState { highlightedSprite = hi, selectedSprite = hi, pressedSprite = accent ? alertPressed : platePressed };
            }
            button.onClick.AddListener(onClick);
            var t = Label(rt, text, 40, new Vector2(0.5f, 0.5f), Vector2.zero, size, FontStyle.Bold);
            t.color = Bone;
            t.gameObject.AddComponent<Shadow>().effectColor = new Color(0.03f, 0.03f, 0.03f, 0.9f);
        }
    }
}
