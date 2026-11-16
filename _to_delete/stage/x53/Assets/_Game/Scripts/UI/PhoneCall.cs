using UnityEngine;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>Una llamada grabada con sus subtítulos (inicio y fin de cada línea, en segundos del audio).</summary>
    [System.Serializable]
    public class PhoneCallTrack
    {
        public int night = 1;
        public AudioClip clip;
        public float[] starts;
        public float[] ends;
        public string[] lines;
    }

    /// <summary>
    /// Teléfono de la oficina (obj_telefono): suena a los 2 s en las noches que tienen llamada grabada; al contestar
    /// se oye el mensaje con subtítulos. Corrige el original, que se podía contestar desde 2000 px.
    /// La llamada es opcional: se puede colgar (botón de la llamada) o ignorar; deja de sonar sola.
    /// Subtítulos sincronizados con el audio: se leen del tiempo real de reproducción (no de un reloj aparte),
    /// así que no se adelantan ni se atrasan aunque el juego se pause o el teléfono vaya lento. Los tiempos salen de
    /// un archivo .srt junto a cada grabación (Audio/Llamadas/llamada_nocheN.srt).
    /// </summary>
    public class PhoneCall : Interactable
    {
        [SerializeField] Transform visual;
        [SerializeField] float ringDelay = 2f;
        [Tooltip("Segundos que suena antes de cortarse solo si nadie contesta")]
        [SerializeField] float ringTimeout = 25f;
        [SerializeField] Text subtitleText;
        [SerializeField] GameObject subtitlePanel;
        [SerializeField] PhoneCallTrack[] calls;
        [Tooltip("Una línea sigue en pantalla hasta este tiempo después de su fin si la siguiente tarda en llegar")]
        [SerializeField] float holdAfterEnd = 1.2f;

        PhoneCallTrack track;
        AudioSource voice;
        float playedTime, lastSourceTime;

        /// <summary>Línea que corresponde a ese segundo de la grabación (vacía en las pausas largas).</summary>
        string LineAt(float t)
        {
            if (track == null || track.lines == null || track.starts == null) return "";
            int line = -1;
            for (int i = 0; i < track.starts.Length; i++) if (t >= track.starts[i]) line = i;
            if (line < 0) return "";
            float end = track.ends != null && line < track.ends.Length ? track.ends[line] : float.MaxValue;
            bool nextComing = line + 1 < track.starts.Length;
            if (t > end + holdAfterEnd || (!nextComing && t > end + holdAfterEnd)) return "";
            return line < track.lines.Length ? track.lines[line] : "";
        }

        enum State { Waiting, Ringing, Talking, Done }
        State state = State.Waiting;
        float timer;
        Vector3 basePos;

        void Start()
        {
            if (visual != null) basePos = visual.localPosition;
            int night = GameManager.Instance.Night.night;
            if (calls != null) foreach (var c in calls) if (c != null && c.night == night && c.clip != null) { track = c; break; }
            if (track == null) state = State.Done;
            subtitlePanel.SetActive(false);
            voice = gameObject.AddComponent<AudioSource>();
            voice.playOnAwake = false;
            voice.loop = false;
            voice.spatialBlend = 0f;
        }

        public override bool CanInteract(PlayerController player) => state == State.Ringing;
        public override bool IsTargetable(PlayerController player) => state == State.Ringing;
        public override InteractIcon Icon => InteractIcon.Phone;
        public override string GetPrompt(PlayerController player) => state == State.Ringing ? "Contestar el teléfono" : "Teléfono";

        public override void Interact(PlayerController player)
        {
            if (state != State.Ringing) return;
            AudioManager.StopLoop(Sfx.PhoneRing);
            voice.clip = track.clip;
            voice.volume = SaveSystem.SfxVolume;
            voice.time = 0f;
            voice.Play();
            playedTime = 0f; lastSourceTime = 0f;
            state = State.Talking;
            timer = 0f;
            subtitleText.text = "";
            subtitlePanel.SetActive(true);
            if (visual != null) visual.localPosition = basePos;
        }

        /// <summary>Botón de la llamada: mientras suena la cuelga; durante el mensaje lo corta.</summary>
        public void SkipCall()
        {
            if (state == State.Ringing)
            {
                StopRinging();
                HudMessages.Show("Colgaste la llamada");
                return;
            }
            if (state != State.Talking) return;
            voice.Stop();
            Finish();
        }

        void StopRinging()
        {
            AudioManager.StopLoop(Sfx.PhoneRing);
            if (visual != null) visual.localPosition = basePos;
            Finish();
        }

        void Finish()
        {
            state = State.Done;
            subtitlePanel.SetActive(false);
        }

        void Update()
        {
            var gm = GameManager.Instance;
            switch (state)
            {
                case State.Waiting:
                    if (gm.State != GameState.Playing) return;
                    timer += Time.deltaTime;
                    if (timer >= ringDelay)
                    {
                        state = State.Ringing;
                        timer = 0f;
                        AudioManager.PlayLoop(Sfx.PhoneRing);
                        HudMessages.Show("Está sonando el teléfono de la oficina");
                        subtitlePanel.SetActive(true);
                        subtitleText.text = "Llamada entrante... contesta en la oficina o cuelga";
                    }
                    break;
                case State.Ringing:
                    if (visual != null) visual.localPosition = basePos + (Vector3)(Random.insideUnitCircle * 0.06f);
                    if (gm.State != GameState.Playing || gm.IsPaused) { AudioManager.StopLoop(Sfx.PhoneRing); break; }
                    AudioManager.PlayLoop(Sfx.PhoneRing);
                    timer += Time.deltaTime;
                    if (timer >= ringTimeout)
                    {
                        StopRinging();
                        HudMessages.Show("El teléfono dejó de sonar");
                    }
                    break;
                case State.Talking:
                    if (gm.State == GameState.Caught) { voice.Stop(); Finish(); return; }
                    if (gm.IsPaused) return;
                    // Tiempo del audio que de verdad sonó (no un reloj aparte): los subtítulos van con la voz.
                    if (voice.isPlaying)
                    {
                        float st = voice.time;
                        if (st >= lastSourceTime) playedTime = st;
                        lastSourceTime = st;
                    }
                    else if (!AudioListener.pause) { Finish(); return; }   // terminó la grabación
                    subtitleText.text = LineAt(playedTime);
                    break;
            }
        }
    }
}
