using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Alfredo.EditorTools
{
    /// <summary>
    /// Piel visual industrial de la interfaz ("consola de seguridad de una instalación abandonada").
    /// Todo sale de aquí para que menús, pausa y controles compartan el mismo lenguaje:
    ///  - Material: acero gastado con bisel (claro arriba-izquierda, oscuro abajo-derecha), remaches, contorno casi negro.
    ///  - Color: hueso para textos e íconos; ámbar de señalización para resaltar; rojo solo para la acción principal o
    ///    alertas; LED verde/ámbar/rojo para estados.
    ///  - Pixel art sin suavizado: 1 píxel del dibujo = 4 unidades de interfaz (lienzo de referencia 1920x1080).
    ///  - Estados: normal, resaltado (borde ámbar), presionado (bisel invertido, más oscuro), desactivado (apagado).
    ///  - Transparencia moderada en los controles táctiles para no tapar el escenario.
    /// Solo cambia la presentación: no agrega ni quita eventos, referencias ni áreas de toque.
    /// Gráficos en Assets/_Game/UI/Industrial (generados por el script de la piel; ver LEEME.txt).
    /// </summary>
    public static class UiSkin
    {
        public const float Px = 4f;                      // unidades de interfaz por píxel del dibujo
        const string Root = "Assets/_Game/UI/Industrial/";
        const string FontRoot = "Assets/_Game/Resources/Fonts/";

        public static readonly Color Bone = new Color(0.91f, 0.886f, 0.816f);
        public static readonly Color BoneMuted = new Color(0.66f, 0.64f, 0.58f);
        public static readonly Color Amber = new Color(0.886f, 0.643f, 0.235f);
        public static readonly Color AlarmRed = new Color(0.8f, 0.21f, 0.17f);
        public static readonly Color TextShadow = new Color(0.03f, 0.03f, 0.03f, 0.9f);
        /// <summary>Velo detrás de los paneles de menú: oscuro pero deja adivinar lo que hay atrás.</summary>
        public static readonly Color Veil = new Color(0.02f, 0.02f, 0.025f, 0.78f);

        /// <summary>Sprite de pixel art de la piel: filtro puntual, sin compresión, con bordes para 9-slice.</summary>
        public static Sprite Get(string name, int border = 0)
        {
            string path = Root + name + ".png";
            var ti = AssetImporter.GetAtPath(path) as TextureImporter;
            if (ti == null) { Debug.LogError("[Alfredo] Falta " + path); return null; }
            var b = new Vector4(border, border, border, border);
            // Las texturas que se repiten en mosaico (líneas CRT, franja de peligro) van en Repeat y malla completa:
            // así Unity no limita la cantidad de mosaicos ni agranda el patrón.
            bool tiled = name == "lineas_crt" || name == "franja_peligro";
            var wrap = tiled ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            if (ti.wrapMode != wrap || ti.textureType != TextureImporterType.Sprite || ti.filterMode != FilterMode.Point || ti.mipmapEnabled
                || ti.textureCompression != TextureImporterCompression.Uncompressed || ti.spriteBorder != b || ti.spritePixelsPerUnit != 100f)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.filterMode = FilterMode.Point;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.wrapMode = wrap;
                var st = new TextureImporterSettings(); ti.ReadTextureSettings(st);
                st.spriteMeshType = SpriteMeshType.FullRect; ti.SetTextureSettings(st);
                ti.textureCompression = TextureImporterCompression.Uncompressed;
                ti.spritePixelsPerUnit = 100f;
                ti.spriteBorder = b;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>Fuentes del juego: renderizado con hinting suave (bordes nítidos sin dientes al escalar).</summary>
        public static void EnsureFonts()
        {
            foreach (var n in new[] { "Handjet-Regular", "Handjet-Medium", "Handjet-SemiBold", "Handjet-Bold" })
            {
                var ti = AssetImporter.GetAtPath(FontRoot + n + ".ttf") as TrueTypeFontImporter;
                if (ti == null) { Debug.LogError("[Alfredo] Falta la fuente " + n); continue; }
                if (ti.fontRenderingMode != FontRenderingMode.HintedSmooth || ti.fontTextureCase != FontTextureCase.Dynamic)
                {
                    ti.fontRenderingMode = FontRenderingMode.HintedSmooth;
                    ti.fontTextureCase = FontTextureCase.Dynamic;
                    ti.SaveAndReimport();
                }
            }
        }

        /// <summary>Imagen de pixel art a escala del juego (9-slice si el sprite tiene bordes).</summary>
        public static Image Pixel(Image img, Sprite s, bool sliced = false, bool tiled = false)
        {
            img.sprite = s;
            img.type = tiled ? Image.Type.Tiled : sliced ? Image.Type.Sliced : Image.Type.Simple;
            img.pixelsPerUnitMultiplier = 1f / Px;
            if (sliced || tiled) img.fillCenter = true;
            return img;
        }

        public static Image AddPixel(RectTransform rt, string sprite, int border = 0, bool raycast = false, bool tiled = false)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.raycastTarget = raycast;
            img.color = Color.white;
            return Pixel(img, Get(sprite, border), border > 0, tiled);
        }

        /// <summary>Tamaño en unidades de interfaz de un sprite dibujado a 'scale' unidades por píxel.</summary>
        public static Vector2 Size(Sprite s, float scale = Px) => s == null ? Vector2.zero : s.rect.size * scale;

        /// <summary>
        /// Botón de menú como placa de chapa atornillada. Mantiene el botón, su texto y sus eventos; solo cambia
        /// la imagen y usa intercambio de sprites para los estados (resaltado, presionado, seleccionado, desactivado).
        /// </summary>
        public static Button Plate(Button b, bool alert = false)
        {
            var img = b.GetComponent<Image>();
            Pixel(img, Get(alert ? "placa_alerta" : "placa_normal", 5), true);
            img.color = Color.white;
            b.transition = Selectable.Transition.SpriteSwap;
            var hi = Get(alert ? "placa_alerta_resaltada" : "placa_resaltada", 5);
            b.spriteState = new SpriteState
            {
                highlightedSprite = hi,
                selectedSprite = hi,
                pressedSprite = Get(alert ? "placa_alerta_presionada" : "placa_presionada", 5),
                disabledSprite = Get("placa_desactivada", 5),
            };
            foreach (var o in b.GetComponents<Outline>()) Object.DestroyImmediate(o);
            var label = b.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.font = GameFonts.SemiBold;
                label.fontStyle = FontStyle.Normal;
                label.color = Bone;
                foreach (var sh in label.GetComponents<Shadow>()) Object.DestroyImmediate(sh);
                var s = label.gameObject.AddComponent<Shadow>();
                s.effectColor = TextShadow;
                s.effectDistance = new Vector2(Px * 0.5f, -Px * 0.5f);
            }
            return b;
        }

        /// <summary>Marco de consola: acero grueso con remaches y una pantalla oscura con líneas de monitor viejo.</summary>
        public static RectTransform Console(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = UiFactory.Rect(name, parent, anchor, anchor, pos, size);
            AddPixel(rt, "marco_consola", 12);
            var lines = UiFactory.Rect("Lineas", rt, Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-12f * Px * 2f, -12f * Px * 2f));
            AddPixel(lines, "lineas_crt", 0, false, true);
            rt.SetAsFirstSibling();
            return rt;
        }

        /// <summary>Franja de peligro ámbar y negra (en mosaico).</summary>
        public static RectTransform Hazard(string name, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = UiFactory.Rect(name, parent, anchor, anchor, pos, size);
            AddPixel(rt, "franja_peligro", 0, false, true);
            return rt;
        }

        /// <summary>Título con la tipografía del juego en negrita y sombra dura de 1 píxel.</summary>
        public static Text Title(Text t, Color? color = null, Color? shadow = null)
        {
            t.font = GameFonts.Bold;
            t.fontStyle = FontStyle.Normal;
            t.color = color ?? Bone;
            foreach (var sh in t.GetComponents<Shadow>()) Object.DestroyImmediate(sh);
            var s = t.gameObject.AddComponent<Shadow>();
            s.effectColor = shadow ?? TextShadow;
            s.effectDistance = new Vector2(Px, -Px);
            return t;
        }

        /// <summary>
        /// Botón hueco para pantallas que no deben taparse (monitor de cámaras): solo un marco fino de 1 píxel con
        /// esquinas reforzadas; el centro queda transparente. Se tiñe con el color del botón (ColorTint): tenue en
        /// reposo, más claro al pasar y ámbar al apretar. El área de toque sigue siendo todo el rectángulo.
        /// </summary>
        public static Button Hollow(Button b, Color tint)
        {
            var img = b.targetGraphic as Image;
            if (img != null) { Pixel(img, Get("marco_hueco", 4), true); img.color = Color.white; }
            b.transition = Selectable.Transition.ColorTint;
            var cb = b.colors;
            cb.normalColor = new Color(tint.r, tint.g, tint.b, 0.45f);
            cb.highlightedColor = new Color(tint.r, tint.g, tint.b, 0.8f);
            cb.pressedColor = Amber;
            cb.selectedColor = cb.normalColor;
            cb.disabledColor = new Color(tint.r, tint.g, tint.b, 0.12f);
            cb.colorMultiplier = 1f;
            cb.fadeDuration = 0.05f;
            b.colors = cb;
            return b;
        }

        /// <summary>Cuatro esquinas de visor de cámara (no reciben toques): enmarcan la imagen sin taparla.</summary>
        public static RectTransform Viewfinder(string name, Transform parent, float inset, Color color)
        {
            var root = UiFactory.Rect(name, parent, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            var sprite = Get("esquina_visor");
            var size = Size(sprite);
            var half = size * 0.5f;
            foreach (var c in new[] { new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0f, 0f), new Vector2(1f, 0f) })
            {
                float sx = c.x < 0.5f ? 1f : -1f, sy = c.y > 0.5f ? 1f : -1f;
                var rt = UiFactory.Rect("Esquina", root, c, c, new Vector2(sx * (inset + half.x), -sy * (inset + half.y)), size);
                rt.localScale = new Vector3(sx, sy, 1f);
                AddPixel(rt, "esquina_visor").color = color;
            }
            return root;
        }

        /// <summary>Deslizador como palanca en un canal hundido, con relleno ámbar. Conserva el Slider y su valor.</summary>
        public static Slider SliderSkin(Slider s)
        {
            var bg = s.GetComponent<Image>();
            if (bg != null) { Pixel(bg, Get("slider_canal", 3), true); bg.color = Color.white; }
            var fill = s.fillRect != null ? s.fillRect.GetComponent<Image>() : null;
            if (fill != null) { Pixel(fill, Get("slider_relleno", 2), true); fill.color = Color.white; }
            var handle = s.handleRect != null ? s.handleRect.GetComponent<Image>() : null;
            if (handle != null)
            {
                Pixel(handle, Get("slider_tirador"));
                handle.color = Color.white;
                var area = s.handleRect.parent as RectTransform;
                if (area != null) { area.offsetMin = new Vector2(5f * Px, 0f); area.offsetMax = new Vector2(-5f * Px, 0f); }
                // 10x16 px del dibujo: 40 de ancho y 64 de alto (sobresale del canal como una palanca).
                float h = ((RectTransform)s.transform).sizeDelta.y;
                s.handleRect.sizeDelta = new Vector2(10f * Px, 16f * Px - (h > 0f ? h : 50f));
                var colors = s.colors;
                colors.highlightedColor = new Color(1f, 0.92f, 0.75f);
                colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
                s.colors = colors;
            }
            return s;
        }
    }
}
