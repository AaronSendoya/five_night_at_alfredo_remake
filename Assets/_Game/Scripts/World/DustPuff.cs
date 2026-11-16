using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Nube de polvo pequeña (motas suaves que se abren y se apagan). La usan los escondites y las rejillas al
    /// entrar o salir, y los animatrónicos al frenar en seco. Las motas se reciclan: no crea basura en cada uso.
    /// </summary>
    public class DustPuff : MonoBehaviour
    {
        static DustPuff instance;
        static Sprite dot;
        static Material lit;
        readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();

        /// <summary>El material de los personajes (iluminado por las luces 2D): el polvo solo se ve donde hay luz.</summary>
        public static void UseMaterial(Material m) { if (m != null) lit = m; }

        public static void Spawn(Vector2 at, int count, float size = 1f)
        {
            if (instance == null)
            {
                var go = new GameObject("Polvo");
                instance = go.AddComponent<DustPuff>();
            }
            instance.StartCoroutine(instance.Burst(at, count, size));
        }

        static Sprite Dot()
        {
            if (dot != null) return dot;
            const int N = 16;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f)) / (N / 2f);
                    float a = Mathf.Clamp01(1f - d); a *= a;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            tex.Apply(false);
            dot = Sprite.Create(tex, new Rect(0, 0, N, N), new Vector2(0.5f, 0.5f), N);
            return dot;
        }

        SpriteRenderer Get()
        {
            SpriteRenderer sr = pool.Count > 0 ? pool.Pop() : null;
            if (sr == null)
            {
                var go = new GameObject("Mota");
                go.transform.SetParent(transform, false);
                sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Dot();
                if (lit != null) sr.sharedMaterial = lit;
            }
            sr.gameObject.SetActive(true);
            return sr;
        }

        IEnumerator Burst(Vector2 at, int count, float size)
        {
            var motes = new List<(SpriteRenderer sr, Vector2 v, float s0, float life)>();
            for (int i = 0; i < count; i++)
            {
                var sr = Get();
                float ang = Random.Range(0f, Mathf.PI * 2f);
                Vector2 v = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang) * 0.45f) * Random.Range(0.8f, 2.2f) * size;
                sr.transform.position = at + new Vector2(Random.Range(-0.4f, 0.4f), Random.Range(-0.15f, 0.25f)) * size;
                float s0 = Random.Range(0.5f, 0.9f) * size;
                sr.transform.localScale = Vector3.one * s0;
                sr.sortingOrder = Mathf.RoundToInt(-at.y * 10f) + 3;
                motes.Add((sr, v, s0, Random.Range(0.45f, 0.75f)));
            }
            var done = new bool[motes.Count];
            for (float t = 0f; ; t += Time.deltaTime)
            {
                bool alive = false;
                for (int i = 0; i < motes.Count; i++)
                {
                    var m = motes[i];
                    if (done[i] || m.sr == null) continue;
                    float k = t / m.life;
                    if (k >= 1f) { done[i] = true; m.sr.gameObject.SetActive(false); pool.Push(m.sr); continue; }
                    alive = true;
                    m.sr.transform.position += (Vector3)(m.v * (1f - k) * Time.deltaTime);
                    m.sr.transform.localScale = Vector3.one * m.s0 * (1f + 0.9f * k);
                    m.sr.color = new Color(0.62f, 0.58f, 0.52f, 0.5f * (1f - k) * Mathf.Clamp01(k * 6f));
                }
                if (!alive) yield break;
                yield return null;
            }
        }
    }
}
