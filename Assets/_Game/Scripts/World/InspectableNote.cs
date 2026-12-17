using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Objeto que solo se mira: al usarlo muestra un texto en pantalla (y, si tiene, un sonido corto). Sirve para los
    /// easter eggs y para la puerta de entrada cerrada. Cada uso muestra el texto siguiente de la lista. No hace ruido
    /// para los animatrónicos ni cambia nada del juego.
    /// </summary>
    public class InspectableNote : Interactable
    {
        [SerializeField] string prompt = "Mirar";
        [SerializeField, TextArea] string[] lines;
        [SerializeField] AudioClip clip;
        [SerializeField, Range(0f, 1f)] float volume = 0.8f;
        [SerializeField] InteractIcon icon = InteractIcon.Inspect;
        [SerializeField] float cooldown = 0.6f;

        int next;
        float ready;

        public override int Priority => -10;   // nunca le gana a un escondite cercano
        public override InteractIcon Icon => icon;
        public override string GetPrompt(PlayerController player) => prompt;
        public override bool IsTargetable(PlayerController player) => lines != null && lines.Length > 0;

        public override void Interact(PlayerController player)
        {
            if (Time.time < ready || lines == null || lines.Length == 0) return;
            ready = Time.time + cooldown;
            HudMessages.Show(lines[next]);
            next = (next + 1) % lines.Length;
            if (clip != null) AudioManager.PlayClip(clip, volume, Random.Range(0.97f, 1.03f));
        }

        /// <summary>Configuración desde el constructor de la escena.</summary>
        public void Setup(string prompt, string[] lines, float radius, AudioClip clip = null, float volume = 0.8f, InteractIcon icon = InteractIcon.Inspect)
        {
            this.prompt = prompt; this.lines = lines; this.radius = radius; this.clip = clip; this.volume = volume; this.icon = icon;
        }
    }
}
