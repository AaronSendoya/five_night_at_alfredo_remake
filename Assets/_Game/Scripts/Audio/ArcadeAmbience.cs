using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Sonidos decorativos de las máquinas del Arcade: cada máquina encendida tiene su propio bucle (sonidos
    /// sintetizados al estilo de los arcades de los 80). Solo suenan con el jugador dentro del Arcade, con luz
    /// en el edificio y la partida en curso; se apagan junto con las máquinas al cortarse la luz.
    /// El volumen baja con la distancia a cada máquina y se reparte a izquierda/derecha según su posición.
    /// </summary>
    public class ArcadeAmbience : MonoBehaviour
    {
        [SerializeField] string zoneName = "Arcade";
        [SerializeField] AudioSource[] machines;
        [Tooltip("Volumen de cada máquina estando al lado (antes del volumen de ambiente de las opciones)")]
        [SerializeField, Range(0f, 1f)] float volume = 0.16f;
        [Tooltip("Distancia (unidades) hasta la que se oye a volumen completo")]
        [SerializeField] float fullDistance = 6f;
        [Tooltip("Distancia a la que una máquina deja de oírse")]
        [SerializeField] float maxDistance = 48f;
        [SerializeField] float fadeSpeed = 3f;

        PlayerController player;
        float level, ambience = 1f, ambienceCheck;

        void Start()
        {
            player = FindFirstObjectByType<PlayerController>();
            ambience = SaveSystem.AmbienceVolume;
            // Cada bucle arranca en un punto distinto para que no suenen sincronizados.
            foreach (var s in machines)
                if (s != null && s.clip != null) s.time = Random.value * s.clip.length;
        }

        void Update()
        {
            var gm = GameManager.Instance;
            var power = PowerSystem.Instance;
            bool inRoom = false;
            if (player != null && MapZones.Instance != null)
            {
                var z = MapZones.Instance.NearestZone(player.Position);
                inRoom = z != null && z.name == zoneName;
            }
            bool active = inRoom && power != null && power.HasLight && gm != null && gm.IsPlaying;
            level = Mathf.MoveTowards(level, active ? 1f : 0f, Time.unscaledDeltaTime * fadeSpeed);

            ambienceCheck -= Time.unscaledDeltaTime;
            if (ambienceCheck <= 0f) { ambienceCheck = 1f; ambience = SaveSystem.AmbienceVolume; }

            foreach (var s in machines)
            {
                if (s == null) continue;
                if (level <= 0.001f || player == null)
                {
                    if (s.isPlaying) s.Pause();
                    continue;
                }
                Vector2 d = (Vector2)s.transform.position - player.Position;
                float att = 1f - Mathf.InverseLerp(fullDistance, maxDistance, d.magnitude);
                s.volume = volume * level * ambience * att * att;
                s.panStereo = Mathf.Clamp(d.x / 40f, -0.6f, 0.6f);
                if (!s.isPlaying) s.UnPause();
                if (!s.isPlaying) s.Play();
            }
        }
    }
}
