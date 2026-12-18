using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Alfredo.EditorTools
{
    /// <summary>
    /// Hornea, para cada cuadro de un animatrónico, dos capas de luz de ojos sacadas de su propio dibujo:
    /// - Emisión: exactamente los píxeles del ojo dibujado (esclerótica e iris), aclarados y teñidos del color
    ///   del brillo. Conserva la forma y el sombreado del ojo, así que no parece un punto pegado encima.
    /// - Resplandor: la luz que el ojo echa sobre lo que lo rodea (párpados, mejillas, hocico), calculada como
    ///   el píxel del sprite iluminado por ese color, con caída por distancia y más corta hacia arriba (el
    ///   párpado superior hace sombra). Los contornos negros siguen negros, así la cuenca conserva su hueco.
    /// El ojo se localiza a partir de la tabla de centros (Data/ojos_animatronicos.txt): relleno desde el
    /// centro por los píxeles que se distinguen del pelaje de alrededor, dentro de una ventana de 7×5 px.
    /// Todo queda en un atlas en Generated/ (un .asset por personaje, con los sprites como subrecursos).
    /// </summary>
    public static class EyeMaskBaker
    {
        const float HaloReach = 2.6f;      // píxeles
        const float HaloUpSquash = 1.6f;   // hacia arriba la luz llega menos
        const float HaloStrength = 0.9f;
        const float HaloGain = 1.5f;       // cuánto aclara el color del ojo la superficie

        public struct Result { public Sprite[] emission, halo; }

        public static Result Bake(string prefix, IList<string> names, IList<Vector2> eyeA, IList<Vector2> eyeB, Color glow)
        {
            var frames = new List<Sprite>();
            foreach (var n in names)
            {
                string folder = n.Substring(0, n.LastIndexOf('_'));
                var s = AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Game/Art/Characters/{folder}/{n}.png");
                if (s == null) Debug.LogWarning("[Alfredo] Ojos: falta el cuadro " + n);
                frames.Add(s);
            }

            int cw = 1, ch = 1;
            foreach (var s in frames) if (s != null) { cw = Mathf.Max(cw, (int)s.rect.width); ch = Mathf.Max(ch, (int)s.rect.height); }
            int pad = 1, stepX = cw + pad, stepY = ch + pad;
            var atlas = new Texture2D(stepX * names.Count, stepY * 2, TextureFormat.RGBA32, false)
            { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "ojos_" + prefix };
            var clear = new Color32[atlas.width * atlas.height];
            atlas.SetPixels32(clear);

            var sourceCache = new Dictionary<string, Texture2D>();
            var emisRects = new Rect?[names.Count];
            var haloRects = new Rect?[names.Count];
            for (int i = 0; i < names.Count; i++)
            {
                var s = frames[i];
                if (s == null) continue;
                var px = ReadTopLeft(s, sourceCache, out int w, out int h);
                var mask = new HashSet<Vector2Int>();
                AddEye(px, w, h, eyeA[i], mask);
                AddEye(px, w, h, eyeB[i], mask);
                if (mask.Count == 0) continue;

                int ox = i * stepX;
                // Fila de abajo del atlas: emisión. Fila de arriba: resplandor.
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        var p = px[x, y];
                        if (p.a < 0.01f) continue;
                        int ty = h - 1 - y;
                        var q = new Vector2Int(x, y);
                        if (mask.Contains(q))
                        {
                            float white = Lum(p) * (1f - Sat(p));
                            var e = new Color(
                                Mathf.Clamp01((p.r * 0.5f + 0.5f) * glow.r + (1f - glow.r) * white * 0.7f),
                                Mathf.Clamp01((p.g * 0.5f + 0.5f) * glow.g + (1f - glow.g) * white * 0.7f),
                                Mathf.Clamp01((p.b * 0.5f + 0.5f) * glow.b + (1f - glow.b) * white * 0.7f), 1f);
                            atlas.SetPixel(ox + x, ty, e);
                            continue;
                        }
                        float d = HaloDistance(q, mask);
                        if (d > HaloReach) continue;
                        float k = Mathf.Pow(1f - d / HaloReach, 1.5f) * HaloStrength;
                        var lit = new Color(Mathf.Clamp01(p.r * glow.r * HaloGain), Mathf.Clamp01(p.g * glow.g * HaloGain),
                                            Mathf.Clamp01(p.b * glow.b * HaloGain), k);
                        atlas.SetPixel(ox + x, stepY + ty, lit);
                    }
                emisRects[i] = new Rect(ox, 0, w, h);
                haloRects[i] = new Rect(ox, stepY, w, h);
            }
            atlas.Apply(false, false);
            foreach (var t in sourceCache.Values) Object.DestroyImmediate(t);

            Directory.CreateDirectory(BuilderUtil.GeneratedRoot);
            string path = BuilderUtil.GeneratedRoot + "ojos_" + prefix + ".asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(atlas, path);
            var res = new Result { emission = new Sprite[names.Count], halo = new Sprite[names.Count] };
            for (int i = 0; i < names.Count; i++)
            {
                if (emisRects[i] == null) continue;
                var s = frames[i];
                var pivot = new Vector2(s.pivot.x / s.rect.width, s.pivot.y / s.rect.height);
                res.emission[i] = Sprite.Create(atlas, emisRects[i].Value, pivot, s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                res.emission[i].name = names[i] + "_ojos";
                res.halo[i] = Sprite.Create(atlas, haloRects[i].Value, pivot, s.pixelsPerUnit, 0, SpriteMeshType.FullRect);
                res.halo[i].name = names[i] + "_resplandor";
                AssetDatabase.AddObjectToAsset(res.emission[i], atlas);
                AssetDatabase.AddObjectToAsset(res.halo[i], atlas);
            }
            AssetDatabase.SaveAssets();
            return res;
        }

        /// <summary>Píxeles del cuadro con el origen arriba a la izquierda, como la tabla de ojos.</summary>
        static Color[,] ReadTopLeft(Sprite s, Dictionary<string, Texture2D> cache, out int w, out int h)
        {
            string file = AssetDatabase.GetAssetPath(s);
            if (!cache.TryGetValue(file, out var tex))
            {
                tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                tex.LoadImage(File.ReadAllBytes(file));
                cache[file] = tex;
            }
            var r = s.rect;
            w = (int)r.width; h = (int)r.height;
            var px = new Color[w, h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    px[x, y] = tex.GetPixel((int)r.x + x, (int)r.y + h - 1 - y);
            return px;
        }

        static void AddEye(Color[,] px, int w, int h, Vector2 c, HashSet<Vector2Int> mask)
        {
            if (c.x < 0f) return;
            // Color del pelaje: mediana por luminancia del anillo de 4 a 6 px alrededor del ojo.
            var ring = new List<Color>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c);
                    if (d >= 4f && d <= 6f && px[x, y].a > 0f && Lum(px[x, y]) > 0.15f) ring.Add(px[x, y]);
                }
            ring.Sort((a, b) => Lum(a).CompareTo(Lum(b)));
            var fur = ring.Count > 0 ? ring[ring.Count / 2] : Color.gray;

            bool InWindow(int x, int y) => x >= 0 && y >= 0 && x < w && y < h && Mathf.Abs(x + 0.5f - c.x) <= 3f && Mathf.Abs(y + 0.5f - c.y) <= 2f;
            bool IsEye(Color p) => p.a > 0f && (Lum(p) > 0.14f || (Sat(p) > 0.5f && Lum(p) > 0.06f)) && Dist(p, fur) > 0.22f;

            var seen = new HashSet<Vector2Int>();
            var stack = new Stack<Vector2Int>();
            for (int y = (int)c.y - 2; y <= (int)c.y + 2; y++)
                for (int x = (int)c.x - 2; x <= (int)c.x + 2; x++)
                    if (InWindow(x, y) && Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), c) <= 1.6f && IsEye(px[x, y]))
                    { var q = new Vector2Int(x, y); if (seen.Add(q)) stack.Push(q); }
            var dirs = new[] { Vector2Int.right, Vector2Int.left, Vector2Int.up, Vector2Int.down };
            while (stack.Count > 0)
            {
                var q = stack.Pop();
                foreach (var d in dirs)
                {
                    var n = q + d;
                    if (seen.Contains(n) || !InWindow(n.x, n.y) || !IsEye(px[n.x, n.y])) continue;
                    seen.Add(n); stack.Push(n);
                }
            }
            // Rellena huecos de cada fila (pupila o iris del mismo tono que el pelaje), sin pasar por contornos negros.
            var rows = new Dictionary<int, Vector2Int>();
            foreach (var q in seen)
                rows[q.y] = rows.TryGetValue(q.y, out var mm) ? new Vector2Int(Mathf.Min(mm.x, q.x), Mathf.Max(mm.y, q.x)) : new Vector2Int(q.x, q.x);
            foreach (var kv in rows)
                for (int x = kv.Value.x; x <= kv.Value.y; x++)
                    if (px[x, kv.Key].a > 0f && Lum(px[x, kv.Key]) > 0.06f) seen.Add(new Vector2Int(x, kv.Key));
            mask.UnionWith(seen);
        }

        static float HaloDistance(Vector2Int p, HashSet<Vector2Int> mask)
        {
            float best = float.MaxValue;
            foreach (var q in mask)
            {
                float dy = p.y - q.y;                 // y crece hacia abajo
                if (dy < 0f) dy *= HaloUpSquash;
                float dx = p.x - q.x;
                best = Mathf.Min(best, Mathf.Sqrt(dx * dx + dy * dy));
            }
            return best;
        }

        static float Lum(Color p) => 0.299f * p.r + 0.587f * p.g + 0.114f * p.b;
        static float Sat(Color p) { float mx = Mathf.Max(p.r, Mathf.Max(p.g, p.b)); return mx <= 0f ? 0f : (mx - Mathf.Min(p.r, Mathf.Min(p.g, p.b))) / mx; }
        static float Dist(Color a, Color b) => Mathf.Sqrt((a.r - b.r) * (a.r - b.r) + (a.g - b.g) * (a.g - b.g) + (a.b - b.b) * (a.b - b.b));
    }
}
