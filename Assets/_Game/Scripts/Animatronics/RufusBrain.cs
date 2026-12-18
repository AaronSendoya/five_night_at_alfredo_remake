using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Rufus (Foxy): el cazador de la oscuridad. Con luz espera en su sitio del escenario.
    /// En un apagón sale a cazar: si te ve, te persigue (es el más rápido, pero solo un poco: ~13 % más que los demás) y te sigue entre zonas.
    /// Si la linterna lo alumbra directamente (cualquier parte de su cuerpo), huye a su sitio del
    /// escenario sin poder atraparte. Mientras lo sigas alumbrando allí se queda quieto; cuando deja
    /// de estar alumbrado espera un poco y, si sigue sin luz, vuelve a patrullar.
    /// </summary>
    public class RufusBrain : AnimatronicBrain
    {
        [Tooltip("Patrulla: mucho más rápido que todos (Alfredo 2,9 · Bongo y Matilda 2,75 · Fausto 2,85)")]
        [SerializeField] float roamSpeedPx = 4.6f;     // antes 3,3
        [Tooltip("Caza: el más rápido, algo por encima de Alfredo rastreando (5,3; 5,6 en las noches 1 a 3)")]
        [SerializeField] float huntSpeedPx = 5.9f;     // antes 5,5
        [SerializeField] float retreatSpeedPx = 7f;    // huir de la luz sigue siendo más rápido que cazar (antes 6,5)

        /// <summary>Rufus no usa el aumento de las noches 1 a 3: su velocidad ya es la más alta en todas las noches.</summary>
        protected override bool UsesEarlyBoost => false;
        [SerializeField] float huntMemorySeconds = 15f;
        [SerializeField] float stayHomeSeconds = 6f;
        [SerializeField] Flashlight flashlight;
        [Tooltip("Alto del sprite en unidades (para saber si el haz le toca pies, cuerpo o cabeza)")]
        [SerializeField] float bodyHeight = 7.2f;

        [Header("Canción en la oscuridad")]
        [Tooltip("Suena en los apagones, tanto patrullando como cazando")]
        [SerializeField] AudioClip songClip;
        [Tooltip("Cada cuántos minutos del juego vuelve a cantar (contados desde que empieza la canción anterior)")]
        [SerializeField] float songEveryGameMinutes = 8f;
        [Tooltip("Segundos desde que empieza el apagón hasta la primera canción")]
        [SerializeField] float songFirstDelaySeconds = 2f;
        [Tooltip("Velocidad extra al PATRULLAR mientras suena")]
        [SerializeField] float songSpeedMultiplier = 1.5f;
        [Tooltip("Velocidad extra al CAZAR mientras suena")]
        [SerializeField] float songHuntSpeedMultiplier = 1.5f;
        [SerializeField] float songHearRange = 220f;     // ~2 salas; más lejos queda un hilo de volumen
        [SerializeField, Range(0f, 1f)] float songFarVolume = 0.1f;
        [SerializeField, Range(0f, 1f)] float songVolume = 1f;

        float huntTimer;
        float homeTimer;
        float songTimer;
        float songLeft;
        float secondsPerHour = 70f;
        AudioSource songSource;
        bool SongPlaying => songLeft > 0f;
        bool retreating;
        bool wasDark;

        protected override bool CanCatch => !retreating;
        bool AtHome => Arrived(home, 1.5f);

        // Rufus solo caza a oscuras: con luz el ruido no lo saca de su sitio.
        protected override void OnHeardNoise(float seconds)
        {
            if (!PowerSystem.Instance.HasLight && !retreating) huntTimer = Mathf.Max(huntTimer, seconds);
        }

        protected override void OnConfigured(NightConfig night)
        {
            secondsPerHour = night.secondsPerHour > 0f ? night.secondsPerHour : 70f;
            songTimer = songFirstDelaySeconds;
            wasDark = false;
            StopSong();
        }

        float SongInterval => songEveryGameMinutes / 60f * secondsPerHour;

        void StartSong()
        {
            if (songClip == null) return;
            if (songSource == null)
            {
                songSource = gameObject.AddComponent<AudioSource>();
                songSource.playOnAwake = false;
                songSource.spatialBlend = 0f;
            }
            songSource.clip = songClip;
            songLeft = songClip.length;
            songTimer = SongInterval;
            UpdateSongVolume();   // volumen correcto desde el primer fotograma
            songSource.Play();
            SoundFalloff.Log($"Canción de Rufus: vol {songSource.volume:0.00}", true);
        }

        /// <summary>
        /// La canción se gestiona aparte de las decisiones de Think: suena en cualquier apagón mientras Rufus está
        /// activo (patrullando, cazando o volviendo a su sitio), así el temporizador ya no se queda parado al cazar.
        /// </summary>
        void TickSong(float dt)
        {
            bool dark = IsActive && !PowerSystem.Instance.HasLight;
            if (!dark)
            {
                if (SongPlaying) StopSong();
                wasDark = false;
                return;
            }
            if (!wasDark) { wasDark = true; songTimer = Mathf.Min(songTimer, songFirstDelaySeconds); }   // acaba de irse la luz
            songTimer -= dt;
            if (SongPlaying)
            {
                songLeft -= dt;
                UpdateSongVolume();
                if (songLeft <= 0f) StopSong();
            }
            else if (songTimer <= 0f) StartSong();
        }

        void StopSong()
        {
            songLeft = 0f;
            if (songSource != null) songSource.Stop();
        }

        /// <summary>Volumen por distancia real (también desde salas vecinas) y paneo hacia su lado.</summary>
        void UpdateSongVolume()
        {
            if (songSource == null || !SongPlaying || player == null) return;
            float d = AnimatronicVoice.PathDistance(player.Position, motor.Position);
            songSource.volume = SoundFalloff.Volume(d, songHearRange, songFarVolume) * songVolume * SaveSystem.SfxVolume;
            songSource.panStereo = SoundFalloff.Pan(motor.Position, player.Position);
        }

        protected override void OnResetToHome()
        {
            StopSong();
            songTimer = songFirstDelaySeconds;
            wasDark = false;
            huntTimer = 0f; homeTimer = 0f; retreating = false;
        }

        protected override void OnUnstuck() { huntTimer = 0f; retreating = false; }

        /// <summary>El haz toca los pies, el cuerpo o la cabeza.</summary>
        bool Lit()
        {
            if (flashlight == null || !flashlight.IsOn) return false;
            Vector2 p = motor.Position;
            return flashlight.Illuminates(p + Vector2.up * bodyHeight * 0.12f) || flashlight.Illuminates(p + Vector2.up * bodyHeight * 0.48f) || flashlight.Illuminates(p + Vector2.up * bodyHeight * 0.82f);
        }

        // Cada fotograma de juego, también si Think no corre (p. ej. mientras se aparta de una puerta).
        protected override void AlwaysTick(float dt) => TickSong(dt);

        protected override void Think(float dt)
        {
            bool lit = Lit();

            if (retreating)
            {
                if (AtHome)
                {
                    retreating = false;
                    homeTimer = stayHomeSeconds;
                    StandHome();
                }
                else NavigateTo(home, Late(Px(retreatSpeedPx), 11.00f), dt, 1f);
                return;
            }

            if (PowerSystem.Instance.HasLight)
            {
                huntTimer = 0f;
                GoHome(Px(huntSpeedPx), dt);
                return;
            }

            if (lit && !AtHome)
            {
                retreating = true;
                huntTimer = 0f;
                EndHunt();
                HudMessages.Show("¡Rufus huye de la luz!");
                NavigateTo(home, Late(Px(retreatSpeedPx), 11.00f), dt, 1f);
                return;
            }

            if (homeTimer > 0f)
            {
                if (lit) homeTimer = stayHomeSeconds; // alumbrado en su sitio: no se mueve
                homeTimer -= dt;
                StandHome();
                return;
            }

            float fast = Late(PxChase(huntSpeedPx), 10.00f) * (SongPlaying ? songHuntSpeedMultiplier : 1f);   // noches 4 en adelante: 10,00 fijo
            if (senses.CanSeePlayer) huntTimer = huntMemorySeconds;
            if (huntTimer > 0f)
            {
                huntTimer -= dt;
                if (!player.IsUndetectable && (IsChasing || director.RequestChase(this)))
                {
                    MarkChasing();
                    NavigateTo(player.Position, fast, dt);
                    return;
                }
                if (HuntPlayer(fast, dt)) return;
            }
            else EndHunt();
            // Mientras suena la canción patrulla (y caza) más rápido.
            Patrol(dt, Px(roamSpeedPx) * (SongPlaying ? songSpeedMultiplier : 1f));
        }

        void OnDisable() => StopSong();

        void StandHome()
        {
            EndHunt();
            motor.Stop();
            motor.Face(Facing.Down);
        }

        void GoHome(float speed, float dt)
        {
            EndHunt();
            if (Arrived(home, 0.4f)) { StandHome(); return; }
            NavigateTo(home, speed, dt, 1f);
        }
    }
}
