using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Miniventilador del escritorio de la oficina. Gira y suena solo cuando hay luz en el edificio
    /// (4 o 3 fusibles con el interruptor arriba): se apaga junto con la luz y las puertas, sea por
    /// fusibles o por el interruptor general. Arranca y frena con inercia. El sonido baja con la
    /// distancia al jugador y se detiene en pausa.
    /// </summary>
    public class DeskFan : MonoBehaviour
    {
        [SerializeField] SpriteRenderer sr;
        [SerializeField] Sprite[] frames;
        [SerializeField] float fps = 20f;
        [SerializeField] AudioSource source;
        [SerializeField, Range(0f, 1f)] float volume = 0.35f;
        [Tooltip("Distancia (unidades) a la que el sonido deja de oírse")]
        [SerializeField] float hearDistance = 26f;

        Transform player;
        float spin, frame, sfxVolume = 1f, volumeCheck;

        void Start()
        {
            var pc = FindFirstObjectByType<PlayerController>();
            if (pc != null) player = pc.transform;
            sfxVolume = SaveSystem.SfxVolume;
        }

        void Update()
        {
            var power = PowerSystem.Instance;
            var gm = GameManager.Instance;
            bool on = power != null && power.HasLight;
            bool playing = gm != null && gm.IsPlaying;

            spin = Mathf.MoveTowards(spin, on ? 1f : 0f, Time.deltaTime * (on ? 0.9f : 0.45f));
            frame += Time.deltaTime * fps * spin;
            if (frames != null && frames.Length > 0) sr.sprite = frames[(int)frame % frames.Length];

            volumeCheck -= Time.unscaledDeltaTime;
            if (volumeCheck <= 0f) { volumeCheck = 1f; sfxVolume = SaveSystem.SfxVolume; }

            float vol = 0f;
            if (playing && player != null && spin > 0.01f)
            {
                float d = Vector2.Distance(player.position, transform.position);
                vol = volume * spin * Mathf.Clamp01(1f - d / hearDistance) * sfxVolume;
            }
            if (source == null) return;
            if (vol > 0.001f)
            {
                if (!source.isPlaying) source.Play();
                source.volume = vol;
                source.pitch = 0.6f + 0.4f * spin;   // el motor baja de tono al frenar
            }
            else if (source.isPlaying) source.Pause();
        }
    }
}
