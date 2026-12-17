using System.Collections;
using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Easter egg: el peluche de Alfredo de la oficina. Al acercarse aparece el botón Usar; al tocarlo le aprieta la
    /// nariz (bocina) y el peluche se aplasta un instante. No hace ruido para los animatrónicos ni cambia nada.
    /// Las noches en que el decorado lo oculta (DecorVariant), tampoco se puede usar.
    /// </summary>
    public class PlushHonk : Interactable
    {
        [SerializeField] AudioClip honk;
        [SerializeField, Range(0f, 1f)] float volume = 0.9f;
        [SerializeField] float cooldown = 0.35f;
        [SerializeField] SpriteRenderer spriteRenderer;

        float nextHonk;
        Coroutine squash;

        public override int Priority => -10;
        public override string GetPrompt(PlayerController player) => "Apretar la nariz";
        public override bool IsTargetable(PlayerController player) => spriteRenderer == null || spriteRenderer.enabled;

        public override void Interact(PlayerController player)
        {
            if (Time.time < nextHonk) return;
            nextHonk = Time.time + cooldown;
            if (honk != null) AudioManager.PlayClip(honk, volume, Random.Range(0.97f, 1.03f));
            if (squash != null) StopCoroutine(squash);
            squash = StartCoroutine(Squash());
        }

        IEnumerator Squash()
        {
            var t = spriteRenderer != null ? spriteRenderer.transform : transform;
            Vector3 baseScale = t.localScale;
            for (float k = 0f; k < 0.22f; k += Time.deltaTime)
            {
                float s = Mathf.Sin(k / 0.22f * Mathf.PI);
                t.localScale = new Vector3(baseScale.x * (1f + 0.12f * s), baseScale.y * (1f - 0.12f * s), baseScale.z);
                yield return null;
            }
            t.localScale = baseScale;
            squash = null;
        }
    }
}
