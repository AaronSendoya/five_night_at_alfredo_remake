using System.Collections;
using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Vaso de vidrio sobre una mesa de la cocina (en puntos fijos, lejos de los escondites). Con el botón Usar el
    /// jugador lo tira al suelo: se rompe con estruendo, el medidor de ruido salta al rojo y los animatrónicos que lo
    /// oyen van a buscarlo (el mismo sistema del ruido al correr). Sirve para atraerlos a propósito.
    /// Seguridad: si al empezar hay un escondite demasiado cerca, el vaso no aparece; y aunque estuviera cerca, el
    /// escondite siempre tiene prioridad en el botón Usar.
    /// </summary>
    public class GlassCup : Interactable
    {
        [SerializeField] SpriteRenderer cup;
        [SerializeField] SpriteRenderer shards;
        [Tooltip("Dónde cae, relativo al vaso (el suelo delante de la mesa)")]
        [SerializeField] Vector2 floorOffset = new Vector2(0.6f, -1.6f);
        [SerializeField] AudioClip shatter;
        [SerializeField, Range(0f, 1f)] float volume = 1f;
        [Tooltip("Distancia mínima extra a cualquier escondite (además de los dos radios de alcance)")]
        [SerializeField] float hideClearance = 1.5f;

        bool broken;

        public override int Priority => -10;
        public override string GetPrompt(PlayerController player) => "Tirar el vaso";
        public override bool IsTargetable(PlayerController player) => !broken;

        void Start()
        {
            if (shards != null) shards.enabled = false;
            HidingSpot tooClose = null;
            foreach (var it in All)
                if (it is HidingSpot h && Vector2.Distance(h.InteractPoint, InteractPoint) < h.Radius + radius + hideClearance) { tooClose = h; break; }
            if (tooClose != null)
            {
                Debug.LogWarning($"[Alfredo] {name}: demasiado cerca de {tooClose.name}; no se coloca para no estorbar al esconderse.");
                gameObject.SetActive(false);
            }
        }

        public override void Interact(PlayerController player)
        {
            if (broken) return;
            broken = true;
            StartCoroutine(Fall(player));
        }

        IEnumerator Fall(PlayerController player)
        {
            Vector3 from = cup.transform.position;
            Vector3 to = (Vector2)transform.position + floorOffset;
            // Pequeño arco: sale despedido hacia el suelo girando.
            for (float t = 0f; t < 0.28f; t += Time.deltaTime)
            {
                float k = t / 0.28f;
                cup.transform.position = Vector3.Lerp(from, to, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.6f;
                cup.transform.rotation = Quaternion.Euler(0f, 0f, -540f * k);
                yield return null;
            }
            cup.enabled = false;
            if (shards != null) { shards.transform.position = to; shards.enabled = true; }
            if (shatter != null) AudioManager.PlayClip(shatter, volume, Random.Range(0.95f, 1.05f));
            if (player != null && player.TryGetComponent<NoiseMeter>(out var noise)) noise.MakeNoise();
        }
    }
}
