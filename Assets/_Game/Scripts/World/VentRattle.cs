using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Temblor de una rejilla de ventilación: algo viene por dentro del ducto (Fausto).
    /// Solo mueve el dibujo de la rejilla (un hijo); el punto de interacción y la salida no se mueven.
    /// </summary>
    public class VentRattle : MonoBehaviour
    {
        [SerializeField] Transform grille;
        [Tooltip("Amplitud máxima del temblor en unidades (1 unidad = 32 px)")]
        [SerializeField] float amplitude = 0.22f;
        [SerializeField] float frequency = 38f;

        Vector3 basePos;
        float until = -1f;
        float started;

        public bool IsRattling => Time.time < until;

        void Awake()
        {
            if (grille == null && transform.childCount > 0) grille = transform.GetChild(0);
            if (grille != null) basePos = grille.localPosition;
        }

        /// <summary>Tiembla durante 'seconds', cada vez más fuerte hasta el final.</summary>
        public void Rattle(float seconds)
        {
            if (!IsRattling) started = Time.time;
            until = Mathf.Max(until, Time.time + seconds);
            scale = 1f;
        }

        float scale = 1f;

        /// <summary>Traqueteo corto y suave (el jugador entra o sale): no se confunde con el aviso de Fausto.</summary>
        public void Nudge(float seconds)
        {
            started = Time.time;
            until = Time.time + seconds;
            scale = 0.3f;
        }

        public void Stop()
        {
            until = -1f;
            if (grille != null) grille.localPosition = basePos;
        }

        void Update()
        {
            if (grille == null) return;
            if (!IsRattling)
            {
                if (grille.localPosition != basePos) grille.localPosition = basePos;
                return;
            }
            float total = Mathf.Max(0.01f, until - started);
            float k = Mathf.Lerp(0.45f, 1f, Mathf.Clamp01((Time.time - started) / total)) * scale;
            float t = Time.time * frequency;
            // Sacudida irregular (dos senos desfasados + ruido): se nota como golpes desde dentro.
            float x = (Mathf.Sin(t) * 0.6f + Mathf.Sin(t * 1.7f + 1.3f) * 0.4f) * amplitude * k;
            float y = (Mathf.PerlinNoise(t * 0.35f, 0.5f) - 0.5f) * 2f * amplitude * 0.7f * k;
            grille.localPosition = basePos + new Vector3(x, y, 0f);
        }
    }
}
