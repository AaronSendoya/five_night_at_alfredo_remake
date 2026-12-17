using System;
using System.Collections.Generic;
using UnityEngine;

namespace Alfredo
{
    public enum Sfx
    {
        Jumpscare, SixAM, PowerOff, PowerOutHum, AlfredoLaugh, PhoneRing, PhoneVoice,
        CameraOn, CameraOpen, CameraStatic, FuseInstalled, FuseBurned, Pickup, Switch, UiClick, DoorClose, DoorOpen,
        // Efectos añadidos después (van al final para no mover los valores del enum ya guardados en las escenas)
        Step1, Step2, Step3, Step4, FlashlightOn, FlashlightOff, CrankLoop, BatteryLow, BatteryEmpty,
        HideIn, HideOut, VentIn, VentOut, DoorBump, PassDoor, Heartbeat, Gasp, AirTick, Tip, FuseAppear,
        FuseGrab, PowerOn, Denied, NightStart, Amb1, Amb2, Amb3,
        TiredBreath,
        // Tensión (noche de terror): golpe al despertar el primero y bucle de persecución
        Awaken, ChaseLoop,
        // Monitor: clic del selector y chasquido del tubo al cambiar de cámara
        CameraSwitch,
        // Monitor: apagado propio al cerrar y caída de señal cuando el corte de luz lo cierra; panel: manos trabajando
        CameraClose, CameraNoSignal, PanelWork
    }

    [Serializable]
    public class SfxClip
    {
        public Sfx id;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    /// <summary>
    /// Audio con tres canales independientes (música, ambiente y efectos). Los sonidos que el original
    /// no tenía (clic, recoger, instalar, chispazo y el zumbido de tensión) se generan por código.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        static AudioManager instance;

        [SerializeField] List<SfxClip> clips = new List<SfxClip>();
        [SerializeField] AudioClip ambience;
        [SerializeField, Range(0f, 1f)] float ambienceVolume = 0.5f;
        [SerializeField] AudioClip menuMusic;
        [SerializeField, Range(0f, 1f)] float menuMusicVolume = 1f;
        [SerializeField, Range(0f, 1f)] float droneMaxVolume = 0.55f;

        readonly Dictionary<Sfx, SfxClip> map = new Dictionary<Sfx, SfxClip>();
        readonly Dictionary<Sfx, AudioSource> loops = new Dictionary<Sfx, AudioSource>();
        AudioSource musicSource, ambienceSource, sfxSource, menuMusicSource, eventSource;
        float tension;
        int lastStep = -1;

        void Awake()
        {
            instance = this;
            musicSource = NewSource("Musica", true);
            ambienceSource = NewSource("Ambiente", true);
            sfxSource = NewSource("Efectos", false);
            eventSource = NewSource("EventosAmbiente", false);
            menuMusicSource = NewSource("MusicaMenu", true);
            menuMusicSource.clip = menuMusic;

            foreach (var c in clips) if (c.clip != null) map[c.id] = c;
            AddGenerated(Sfx.UiClick, ProceduralAudio.Blip(900f, 0.05f), 0.5f);
            AddGenerated(Sfx.Pickup, ProceduralAudio.Rise(600f, 950f, 0.16f), 0.6f);
            AddGenerated(Sfx.FuseInstalled, ProceduralAudio.Clunk(0.25f), 0.9f);
            AddGenerated(Sfx.FuseBurned, ProceduralAudio.Zap(0.4f), 0.8f);
            AddGenerated(Sfx.Switch, ProceduralAudio.Blip(320f, 0.07f), 0.7f);

            musicSource.clip = ProceduralAudio.Drone(8f);
            musicSource.volume = 0f;
            musicSource.Play();
            ambienceSource.clip = ambience;
            ambienceSource.volume = 0f;
            passiveSource = NewSource("AmbientePasivo", true);
            passiveSource.clip = Resources.Load<AudioClip>("amb_pasivo");
            passiveSource.volume = 0f;
            ApplyVolumes();
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        AudioSource NewSource(string sourceName, bool loop)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.loop = loop;
            return s;
        }

        void AddGenerated(Sfx id, AudioClip clip, float volume)
        {
            if (!map.ContainsKey(id)) map[id] = new SfxClip { id = id, clip = clip, volume = volume };
        }

        // Ambiente en dos capas: uno pasivo (sala vacía, zumbido, aire) mientras nadie se ha despertado
        // y el bucle de siempre en cuanto se levanta el primer animatrónico de la noche.
        AudioSource passiveSource;
        bool ambienceOn, threatActive;

        void Update()
        {
            float target = tension * droneMaxVolume * SaveSystem.MusicVolume;
            musicSource.volume = Mathf.MoveTowards(musicSource.volume, target, Time.unscaledDeltaTime * 0.5f);

            float baseVol = ambienceVolume * SaveSystem.AmbienceVolume;
            float threatTarget = ambienceOn && threatActive ? baseVol : 0f;
            float passiveTarget = ambienceOn && !threatActive ? baseVol * 0.9f : 0f;
            if (ambienceSource.clip != null)
            {
                ambienceSource.volume = Mathf.MoveTowards(ambienceSource.volume, threatTarget, Time.unscaledDeltaTime * baseVol / 3f);
                if (threatTarget > 0f && !ambienceSource.isPlaying) ambienceSource.Play();
                if (threatTarget <= 0f && ambienceSource.volume <= 0.001f && ambienceSource.isPlaying) ambienceSource.Stop();
            }
            if (passiveSource != null && passiveSource.clip != null)
            {
                passiveSource.volume = Mathf.MoveTowards(passiveSource.volume, passiveTarget, Time.unscaledDeltaTime * baseVol / 3f);
                if (passiveTarget > 0f && !passiveSource.isPlaying) passiveSource.Play();
                if (passiveTarget <= 0f && passiveSource.volume <= 0.001f && passiveSource.isPlaying) passiveSource.Stop();
            }
        }

        // ---------- API estática ----------

        public static void PlaySfx(Sfx id, float volumeScale = 1f)
        {
            if (instance == null || !instance.map.TryGetValue(id, out var c)) return;
            instance.sfxSource.PlayOneShot(c.clip, c.volume * volumeScale * SaveSystem.SfxVolume);
        }

        /// <summary>Un paso al azar entre cuatro variantes (nunca repite la misma dos veces seguidas).</summary>
        public static void PlayStep(float volumeScale = 1f)
        {
            if (instance == null) return;
            int n = UnityEngine.Random.Range(0, 4);
            if (n == instance.lastStep) n = (n + 1) % 4;
            instance.lastStep = n;
            PlaySfx((Sfx)((int)Sfx.Step1 + n), volumeScale);
        }

        /// <summary>Sonido lejano del edificio, con paneo a un lado (crujidos, golpes en las tuberías...).</summary>
        public static void PlayAmbientEvent(Sfx id, float volumeScale, float pan)
        {
            if (instance == null || !instance.map.TryGetValue(id, out var c)) return;
            instance.eventSource.panStereo = Mathf.Clamp(pan, -1f, 1f);
            instance.eventSource.PlayOneShot(c.clip, c.volume * volumeScale * SaveSystem.SfxVolume);
        }

        /// <summary>Latido del jugador: 0 = silencio, 1 = a todo volumen. Solo suena con el peligro cerca.</summary>
        public static void SetHeartbeat(float t)
        {
            if (instance == null) return;
            const float threshold = 0.3f;
            if (t < threshold)
            {
                if (IsPlaying(Sfx.Heartbeat)) StopLoop(Sfx.Heartbeat);
                return;
            }
            PlayLoop(Sfx.Heartbeat);
            if (instance.loops.TryGetValue(Sfx.Heartbeat, out var src) && instance.map.TryGetValue(Sfx.Heartbeat, out var c))
            {
                float k = Mathf.InverseLerp(threshold, 1f, t);
                src.volume = c.volume * (0.25f + 0.75f * k) * SaveSystem.SfxVolume;
                src.pitch = Mathf.Lerp(0.9f, 1.25f, k);
            }
        }

        public static void PlayMenuMusic()
        {
            if (instance == null || instance.menuMusicSource.clip == null) return;
            ApplyVolumes();
            if (!instance.menuMusicSource.isPlaying) instance.menuMusicSource.Play();
        }

        public static void StopMenuMusic()
        {
            if (instance != null) instance.menuMusicSource.Stop();
        }

        /// <summary>Reproduce un clip suelto en el canal de efectos (voces de Shadow Alfredo, etc.).</summary>
        public static void PlayClip(AudioClip clip, float volume = 1f, float pitch = 1f)
        {
            if (instance == null || clip == null) return;
            if (Mathf.Approximately(pitch, 1f)) { instance.sfxSource.PlayOneShot(clip, volume * SaveSystem.SfxVolume); return; }
            // Con otro tono va por una fuente propia para no cambiar el tono de los demás efectos.
            var src = instance.pitched ??= instance.NewSource("EfectosTono", false);
            src.pitch = pitch;
            src.PlayOneShot(clip, volume * SaveSystem.SfxVolume);
        }
        AudioSource pitched;

        /// <summary>Corta de golpe todo lo que suena (efectos, ambiente, música, bucles): el silencio previo al susto.</summary>
        // ---- Persecución: bucle que sube con la cercanía de quien te persigue ----
        AudioSource chaseSource;
        float chaseTarget;

        /// <summary>0 = nadie te persigue; 1 = lo tienes encima. El bucle entra y sale suave.</summary>
        public static void SetChase(float intensity)
        {
            if (instance == null) return;
            instance.chaseTarget = Mathf.Clamp01(intensity);
        }

        void LateUpdate()
        {
            if (chaseSource == null)
            {
                if (chaseTarget <= 0f || !map.TryGetValue(Sfx.ChaseLoop, out var c)) return;
                chaseSource = NewSource("Persecucion", true);
                chaseSource.clip = c.clip;
                chaseSource.volume = 0f;
            }
            float max = map.TryGetValue(Sfx.ChaseLoop, out var cl) ? cl.volume : 0.8f;
            float goal = chaseTarget * max * SaveSystem.SfxVolume;
            // Entra rápido (te alcanzan) y se apaga más despacio (lo perdiste).
            float speed = goal > chaseSource.volume ? 2.5f : 0.5f;
            chaseSource.volume = Mathf.MoveTowards(chaseSource.volume, goal, Time.unscaledDeltaTime * speed);
            chaseSource.pitch = 1f + 0.06f * chaseTarget;
            if (chaseSource.volume > 0.001f && !chaseSource.isPlaying) chaseSource.Play();
            else if (chaseSource.volume <= 0.001f && chaseSource.isPlaying) chaseSource.Stop();
        }

        public static void CutEverything()
        {
            if (instance == null) return;
            instance.chaseTarget = 0f;
            if (instance.chaseSource != null) { instance.chaseSource.Stop(); instance.chaseSource.volume = 0f; }
            instance.sfxSource.Stop();
            instance.eventSource.Stop();
            if (instance.pitched != null) instance.pitched.Stop();
            instance.ambienceSource.Stop(); instance.ambienceSource.volume = 0f;
            if (instance.passiveSource != null) { instance.passiveSource.Stop(); instance.passiveSource.volume = 0f; }
            instance.musicSource.volume = 0f;
            foreach (var s in instance.loops.Values) s.Stop();
            // Fuentes propias de los animatrónicos (pasos, risa, canción) y del jugador.
            foreach (var a in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                if (a.isPlaying && a.transform.root != instance.transform.root) a.Stop();
        }

        /// <summary>Para solo las fuentes propias de animatrónicos y jugador (risa, canción, pasos); no toca música ni sfx.</summary>
        public static void StopCreatureSources()
        {
            if (instance == null) return;
            foreach (var a in FindObjectsByType<AudioSource>(FindObjectsSortMode.None))
                if (a.isPlaying && a.transform.root != instance.transform.root) a.Stop();
        }

        public static AudioClip GetClip(Sfx id) => instance != null && instance.map.TryGetValue(id, out var c) ? c.clip : null;

        public static void PlayLoop(Sfx id, bool loop = true)
        {
            if (instance == null || !instance.map.TryGetValue(id, out var c)) return;
            if (!instance.loops.TryGetValue(id, out var src))
            {
                src = instance.NewSource("Loop_" + id, loop);
                instance.loops[id] = src;
            }
            src.loop = loop;
            if (src.clip != c.clip) src.clip = c.clip;
            src.volume = c.volume * SaveSystem.SfxVolume;
            if (!src.isPlaying) src.Play();
        }

        public static void StopLoop(Sfx id)
        {
            if (instance != null && instance.loops.TryGetValue(id, out var src)) src.Stop();
        }

        public static bool IsPlaying(Sfx id) => instance != null && instance.loops.TryGetValue(id, out var src) && src.isPlaying;

        public static void StopAllLoops()
        {
            if (instance == null) return;
            foreach (var s in instance.loops.Values) s.Stop();
        }

        public static void SetAmbience(bool on)
        {
            if (instance == null) return;
            instance.ambienceOn = on;
            if (!on) instance.threatActive = false;
        }

        /// <summary>true en cuanto hay al menos un animatrónico despierto: cambia del ambiente pasivo al de amenaza.</summary>
        public static void SetThreatAmbience(bool active)
        {
            if (instance != null) instance.threatActive = active;
        }

        /// <summary>0 = silencio, 1 = máxima tensión (zumbido grave).</summary>
        public static void SetTension(float value)
        {
            if (instance != null) instance.tension = Mathf.Clamp01(value);
        }

        public static void ApplyVolumes()
        {
            if (instance == null) return;
            instance.menuMusicSource.volume = instance.menuMusicVolume * SaveSystem.MusicVolume;
        }
    }
}
