using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Alfredo.EditorTools
{
    /// <summary>
    /// Pantalla del cheque de pago (fin de la noche 6). Usa la imagen del cheque tal cual la entregó el autor
    /// (UI/Cheque/cheque_pago.png), con filtro bilineal porque no es pixel art a escala entera.
    /// </summary>
    public static class PaycheckBuilder
    {
        const string ChequePath = "Assets/_Game/UI/Cheque/cheque_pago.png";
        const string SheenPath = "Assets/_Game/UI/Cheque/brillo_cheque.png";

        public static PaycheckScreen Build(Transform parent)
        {
            var rootRt = UiFactory.Stretch("Cheque de pago", parent);
            var group = rootRt.gameObject.AddComponent<CanvasGroup>();
            var veil = UiFactory.AddImage(rootRt, new Color(0f, 0f, 0f, 0f), true);
            var tap = rootRt.gameObject.AddComponent<Button>();
            tap.transition = Selectable.Transition.None;
            tap.targetGraphic = veil;

            var sprite = ImportCheque();
            float w = 1320f, h = sprite != null ? w * sprite.rect.height / sprite.rect.width : 760f;
            var cheque = UiFactory.Rect("Cheque", rootRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(w, h));
            // Sombra suave debajo del papel.
            var shadow = UiFactory.Rect("Sombra", cheque, Vector2.zero, Vector2.one, new Vector2(14f, -18f), Vector2.zero);
            UiFactory.AddImage(shadow, new Color(0f, 0f, 0f, 0.55f), false, sprite);
            shadow.SetAsFirstSibling();
            var paperRt = UiFactory.Stretch("Papel", cheque);
            var paper = UiFactory.AddImage(paperRt, Color.white, false, sprite);
            paper.preserveAspect = true;
            var mask = paperRt.gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;

            var sheen = UiFactory.Rect("Brillo", paperRt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(240f, h * 1.8f));
            sheen.localRotation = Quaternion.Euler(0f, 0f, -22f);
            var sheenImg = UiFactory.AddImage(sheen, new Color(1f, 1f, 1f, 0.35f), false, SheenSprite());
            sheen.gameObject.SetActive(false);

            var tapText = UiFactory.AddText("Toca para continuar", rootRt, "Toca para continuar", 50, new Vector2(0.5f, 0f), new Vector2(0f, 90f), new Vector2(1000f, 80f), TextAnchor.MiddleCenter, UiSkin.Bone);
            tapText.raycastTarget = false;
            var outline = tapText.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0f, 0f, 0f, 0.85f);
            outline.effectDistance = new Vector2(3f, -3f);

            var music = rootRt.gameObject.AddComponent<AudioSource>();
            music.playOnAwake = false;
            music.loop = true;
            music.spatialBlend = 0f;
            music.ignoreListenerPause = true;
            music.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/musica_cheque.wav");
            if (music.clip == null) Debug.LogWarning("[Alfredo] Falta Audio/musica_cheque.wav");
            var land = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/cheque_caja.wav");
            if (land == null) Debug.LogWarning("[Alfredo] Falta Audio/cheque_caja.wav");

            var screen = rootRt.gameObject.AddComponent<PaycheckScreen>();
            BuilderUtil.SetRef(screen, "group", group);
            BuilderUtil.SetRef(screen, "veil", veil);
            BuilderUtil.SetRef(screen, "cheque", cheque);
            BuilderUtil.SetRef(screen, "sheen", sheen);
            BuilderUtil.SetRef(screen, "tapText", tapText);
            BuilderUtil.SetRef(screen, "tapArea", tap);
            BuilderUtil.SetRef(screen, "music", music);
            BuilderUtil.SetRef(screen, "landClip", land);
            rootRt.gameObject.SetActive(false);
            return screen;
        }

        static Sprite ImportCheque()
        {
            var ti = AssetImporter.GetAtPath(ChequePath) as TextureImporter;
            if (ti == null) { Debug.LogError("[Alfredo] Falta " + ChequePath); return null; }
            var android = ti.GetPlatformTextureSettings("Android");
            if (ti.textureType != TextureImporterType.Sprite || ti.filterMode != FilterMode.Bilinear || ti.mipmapEnabled || !android.overridden)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.spriteImportMode = SpriteImportMode.Single;
                ti.filterMode = FilterMode.Bilinear;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = 2048;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                android.overridden = true;
                android.maxTextureSize = 2048;
                android.format = TextureImporterFormat.ASTC_4x4;
                ti.SetPlatformTextureSettings(android);
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(ChequePath);
        }

        /// <summary>Franja de brillo: blanco en el centro que se desvanece hacia los lados.</summary>
        static Sprite SheenSprite()
        {
            if (!File.Exists(SheenPath))
            {
                var tex = new Texture2D(64, 4, TextureFormat.RGBA32, false);
                for (int x = 0; x < 64; x++)
                {
                    float d = Mathf.Abs(x - 31.5f) / 31.5f;
                    float a = Mathf.Pow(1f - d, 2.2f);
                    for (int y = 0; y < 4; y++) tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
                File.WriteAllBytes(SheenPath, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(SheenPath);
            }
            var ti = AssetImporter.GetAtPath(SheenPath) as TextureImporter;
            if (ti != null && ti.textureType != TextureImporterType.Sprite)
            {
                ti.textureType = TextureImporterType.Sprite;
                ti.filterMode = FilterMode.Bilinear;
                ti.mipmapEnabled = false;
                ti.alphaIsTransparency = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(SheenPath);
        }
    }
}
