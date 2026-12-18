using System.Collections;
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
        [Tooltip("Fragmento de la historia (1-25; 0 = ninguno). Cuenta como visto al mostrar la última línea")]
        [SerializeField] int fragmentId;

        public int FragmentId => fragmentId;

        int next;
        float ready;
        bool collected;

        /// <summary>Un fragmento ya recogido no vuelve a aparecer en la sala (ni en las noches siguientes).</summary>
        void Start()
        {
            if (fragmentId > 0 && SaveSystem.HasFragment(fragmentId)) gameObject.SetActive(false);
        }

        public override int Priority => -10;   // nunca le gana a un escondite cercano
        public override InteractIcon Icon => icon;
        public override string GetPrompt(PlayerController player) => prompt;
        public override bool IsTargetable(PlayerController player) => !collected && lines != null && lines.Length > 0;

        public override void Interact(PlayerController player)
        {
            if (collected || Time.time < ready || lines == null || lines.Length == 0) return;
            ready = Time.time + cooldown;
            // El fragmento cuenta al leer su última línea (así la pista ★ siempre se ha visto cuando cuenta).
            // Al leerla se recoge: desaparece de la sala y el contador de fragmentos se muestra (FragmentCounter).
            bool fresh = fragmentId > 0 && next == lines.Length - 1 && !SaveSystem.HasFragment(fragmentId);
            HudMessages.Show(lines[next]);
            next = (next + 1) % lines.Length;
            if (clip != null) AudioManager.PlayClip(clip, volume, Random.Range(0.97f, 1.03f));
            if (fresh)
            {
                collected = true;
                SaveSystem.MarkFragment(fragmentId);
                StartCoroutine(Vanish());
            }
        }

        /// <summary>El papel se desvanece y el objeto se apaga (fuera de Interact: el interactor recorre la lista).</summary>
        IEnumerator Vanish()
        {
            var srs = GetComponentsInChildren<SpriteRenderer>();
            var from = new Color[srs.Length];
            for (int i = 0; i < srs.Length; i++) from[i] = srs[i].color;
            for (float t = 0f; t < 0.8f; t += Time.deltaTime)
            {
                for (int i = 0; i < srs.Length; i++) { var c = from[i]; c.a *= 1f - t / 0.8f; srs[i].color = c; }
                yield return null;
            }
            gameObject.SetActive(false);
        }

        /// <summary>Configuración desde el constructor de la escena.</summary>
        public void Setup(string prompt, string[] lines, float radius, AudioClip clip = null, float volume = 0.8f, InteractIcon icon = InteractIcon.Inspect, int fragmentId = 0)
        {
            this.prompt = prompt; this.lines = lines; this.radius = radius; this.clip = clip; this.volume = volume; this.icon = icon;
            this.fragmentId = fragmentId;
        }
    }
}
