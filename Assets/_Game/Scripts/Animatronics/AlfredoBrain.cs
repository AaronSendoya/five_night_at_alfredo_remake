using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Alfredo (Freddy): el acechador. Lento y con visión corta (650 px, 90°), pero cada 20 a 30 s
    /// embiste durante 9 s con su risa: corre al doble y, si estás en su zona, va directo hacia ti.
    /// Corrige el original, donde tras embestir pasaba a un estado que no existía y se quedaba congelado.
    ///
    /// Modo Rastreo (desde la noche 2): es una habilidad con enfriamiento que se activa SIEMPRE, se mueva
    /// o no el jugador: noche 2 cada hora del juego, noche 3 cada 50 minutos, noche 4 cada 40 minutos.
    /// Al activarse, Alfredo despierta (aunque no le toque esa noche) y va a por el jugador esté donde esté,
    /// un poco más rápido que en su caza normal. Solo lo pierde si el jugador se esconde o usa una
    /// ventilación (cambia de sala sin que lo vea) o si una puerta cerrada de la oficina le corta el paso.
    /// Al perderlo, el enfriamiento vuelve a empezar.
    /// </summary>
    public class AlfredoBrain : AnimatronicBrain
    {
        /// <summary>
        /// Alfredo no usa el aumento de las noches 1 a 3: su velocidad sube noche a noche y nunca supera
        /// a la de las noches 4 y 5 (patrulla 2,9 y rastreo 5,3 px/cuadro antes del ajuste por noche).
        /// </summary>
        protected override bool UsesEarlyBoost => false;

        [SerializeField] float stalkSpeedPx = 2.9f;   // patrulla (antes 2,5)
        [Tooltip("Patrulla / caza normal por noche (px/cuadro). Posiciones: noche 1..6. La noche 6 = la 5")]
        [SerializeField] float[] stalkPxByNight = { 2.9f, 3.85f, 4.30f, 4.70f, 5.00f, 5.00f };
        [Tooltip("Vista por noche (px del original). Posiciones: noche 1..6. La noche 6 = la 5")]
        [SerializeField] float[] viewPxByNight = { 650f, 780f, 880f, 960f, 1040f, 1040f };
        /// <summary>Patrulla / caza normal: sube cada noche hasta la 5 (la 6 igual que la 5).</summary>
        float StalkSpeed => GameUnits.Speed(stalkPxByNight[Mathf.Clamp(nightNumber, 1, stalkPxByNight.Length) - 1]);
        [SerializeField] float rushSpeedPx = 4.6f;
        [SerializeField] float rushSeconds = 9f;
        [SerializeField] Vector2 firstRushRange = new Vector2(20f, 30f);
        [SerializeField] Vector2 rushCooldownRange = new Vector2(25f, 35f);
        [Tooltip("Minutos del juego entre Rastreos en las noches 2, 3, 4 y 5 en adelante")]
        [SerializeField] float[] trackEveryGameMinutes = { 55f, 45f, 35f, 30f };   // 5 menos que antes en cada noche
        [Tooltip("Primera noche en que funciona el Rastreo")]
        [SerializeField] int trackFromNight = 2;
        [Tooltip("Rastreo: velocidad base (px/cuadro) antes de multiplicadores. Noche 2 = base × 1,32 (caza) = 7,00; noche 3 = +10 % = 7,70; noche 4 en adelante: 8,50 fijo")]
        [SerializeField] float trackSpeedPx = 5.30303f;
        [Tooltip("Subida del Rastreo por cada noche después de la 2 (0,10 = +10 %)")]
        [SerializeField] float trackNightStep = 0.10f;
        [Tooltip("Rastreo desde la noche 4 (px/cuadro, fijo)")]
        [SerializeField] float trackLatePx = 8.50f;
        /// <summary>Rastreo con su propio multiplicador por noche: N2 7,00 · N3 7,70 · N4+ 8,50 fijo.</summary>
        float TrackSpeed => Late(GameUnits.Speed(trackSpeedPx) * ChaseBoost * (1f + trackNightStep * Mathf.Max(0, DifficultyNight - 2)), trackLatePx);

        bool tracking;
        bool returningHome;
        float blockedTimer;

        int nightNumber;
        float secondsPerHour = 70f;
        float rastreoTimer = float.PositiveInfinity;
        float TrackInterval
        {
            get
            {
                int i = Mathf.Clamp(nightNumber - trackFromNight, 0, trackEveryGameMinutes.Length - 1);
                return trackEveryGameMinutes[i] / 60f * secondsPerHour;
            }
        }
        bool WantsToTrack => nightNumber >= trackFromNight && player != null && rastreoTimer <= 0f && !player.IsUndetectable;
        // Desde la noche 2: aunque Alfredo aún no haya despertado en el escenario,
        // despierta para ir por quien se queda quieto; al terminar vuelve a su sitio.
        protected override bool ForceAwake => tracking || returningHome || WantsToTrack;
        bool rushing;
        float rushTimer;
        float cooldown;

        public bool IsRushing => rushing;
        public bool IsTracking => tracking;

        protected override void OnConfigured(NightConfig night)
        {
            nightNumber = night.night;
            // Vista propia de Alfredo, progresiva por noche (reemplaza el multiplicador general).
            if (senses != null && senses.viewDistancePx > 0f)
                senses.NightRange = viewPxByNight[Mathf.Clamp(nightNumber, 1, viewPxByNight.Length) - 1] / senses.viewDistancePx;
            secondsPerHour = night.secondsPerHour > 0f ? night.secondsPerHour : 70f;
            rastreoTimer = nightNumber >= trackFromNight ? TrackInterval : float.PositiveInfinity;
            rushing = false;
            tracking = false;
            returningHome = false;
            cooldown = Random.Range(firstRushRange.x, firstRushRange.y);
        }

        protected override void OnResetToHome()
        {
            StopTracking(false); returningHome = false; StopRush();
            if (nightNumber >= trackFromNight) rastreoTimer = TrackInterval;
        }

        // El enfriamiento corre siempre (aunque Alfredo esté dormido en el escenario).
        protected override void AlwaysTick(float dt)
        {
            if (!tracking && nightNumber >= trackFromNight && rastreoTimer > 0f && rastreoTimer < float.PositiveInfinity) rastreoTimer -= dt;
        }

        // Ruido: si ya está despierto, embiste.
        protected override void OnHeardNoise(float seconds)
        {
            if (tracking || rushing || returningHome) return;
            rushing = true;
            rushTimer = Mathf.Max(seconds, rushSeconds * 0.6f);
            StartLaugh();
        }

        protected override void Think(float dt)
        {
            if (tracking) { Track(dt); return; }
            if (WantsToTrack)
            {
                StartTracking();
                Track(dt);
                return;
            }

            if (rushing)
            {
                rushTimer -= dt;
                if (rushTimer <= 0f) { StopRush(); return; }
                float speed = Late(PxChase(rushSpeedPx), 8.00f);
                bool sameZone = MapZones.Instance.NearestZone(player.Position) == MapZones.Instance.NearestZone(motor.Position);
                if (!player.IsUndetectable && sameZone && director.RequestChase(this))
                {
                    MarkChasing();
                    NavigateTo(player.Position, speed, dt);
                    return;
                }
                if (HuntPlayer(speed, dt)) return;
                Patrol(dt, speed);
                return;
            }

            if (returningHome)
            {
                // Dormido esta noche (o aún no despierta): vuelve al escenario tras el Rastreo.
                if (Arrived(home, 1.2f) || !NavigateTo(home, StalkSpeed, dt, 0.5f)) { returningHome = false; motor.Stop(); }
                return;
            }

            cooldown -= dt;
            if (cooldown <= 0f)
            {
                rushing = true;
                rushTimer = rushSeconds;
                StartLaugh();
                return;
            }
            float stalk = StalkSpeed;
            if (HuntPlayer(stalk, dt)) return;
            Patrol(dt, stalk);
        }

        void StartTracking()
        {
            if (rushing) { rushing = false; StopLaugh(); }
            tracking = true;
            blockedTimer = 0f;
            MarkChasing();
            StartLaugh();
            HudMessages.Show("¡Alfredo te está rastreando! Escóndete");
        }

        void Track(float dt)
        {
            // Se esconde (escondite, ventilación o arcade): Alfredo pierde el rastro.
            if (player.IsUndetectable) { StopTracking(true); return; }
            MarkChasing();
            if (NavigateTo(player.Position, TrackSpeed, dt, 0.2f)) { blockedTimer = 0f; return; }
            // Sin camino (puerta cerrada): si además ya no lo ve, se rinde.
            motor.Stop();
            if (senses.CanSeePlayer) { blockedTimer = 0f; return; }
            blockedTimer += dt;
            if (blockedTimer > 0.6f) StopTracking(true);
        }

        void StopTracking(bool lostPlayer)
        {
            if (!tracking) return;
            tracking = false;
            StopLaugh();
            if (player != null) player.ResetZoneTimer();
            rastreoTimer = TrackInterval;   // vuelve a empezar el enfriamiento
            EndHunt();
            cooldown = Mathf.Max(cooldown, rushCooldownRange.x);
            if (lostPlayer) HudMessages.Show("Alfredo perdió tu rastro");
            returningHome = !IsActive;
        }

        void StopRush()
        {
            if (rushing) StopLaugh();
            rushing = false;
            cooldown = Random.Range(rushCooldownRange.x, rushCooldownRange.y);
            EndHunt();
        }

        // ---- Risa con volumen según la distancia real al jugador ----
        [SerializeField] float laughHearRange = 220f;   // ~2 salas; más lejos queda un hilo de risa
        [SerializeField, Range(0f, 1f)] float laughFarVolume = 0.12f;
        AudioSource laughSource;

        void StartLaugh()
        {
            var clip = AudioManager.GetClip(Sfx.AlfredoLaugh);
            if (clip == null) return;
            if (laughSource == null)
            {
                laughSource = gameObject.AddComponent<AudioSource>();
                laughSource.playOnAwake = false;
                laughSource.loop = true;
                laughSource.spatialBlend = 0f;
            }
            laughSource.clip = clip;
            UpdateLaughVolume();
            if (!laughSource.isPlaying) laughSource.Play();
            SoundFalloff.Log($"Risa de Alfredo: vol {laughSource.volume:0.00}", true);
        }

        void StopLaugh()
        {
            if (laughSource != null) laughSource.Stop();
        }

        void UpdateLaughVolume()
        {
            if (laughSource == null || player == null) return;
            laughSource.volume = SoundFalloff.Volume(AnimatronicVoice.PathDistance(player.Position, motor.Position), laughHearRange, laughFarVolume) * SaveSystem.SfxVolume;
            laughSource.panStereo = SoundFalloff.Pan(motor.Position, player.Position);
        }

        /// <summary>Curva de volumen por distancia: casi nada a lo lejos, sube de forma progresiva al acercarse.</summary>
        public static float DistanceVolume(float d, float range)
        {
            if (float.IsInfinity(d) || d >= range) return 0.04f;
            float k = 1f - d / range;
            return Mathf.Lerp(0.04f, 1f, Mathf.Pow(k, 1.6f));
        }

        void LateUpdate() { if (laughSource != null && laughSource.isPlaying) UpdateLaughVolume(); }

        void OnDisable() => StopLaugh();
    }
}
