using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Fausto (noche 5 en adelante). Vive en la Sala clausurada y sale a la 1:00 AM. Velocidad normal (como Bongo
    /// y Matilda), pero es el más listo:
    /// - Usa las ventilaciones como el jugador (1 s para entrar + lo que tarda en elegir la salida) y las prefiere
    ///   a las puertas al cambiar de sala, aunque también usa puertas.
    /// - Si te escondes en un escondite mientras te tiene localizado, no se va de la sala: guarda tu última
    ///   ubicación, se aparta un poco del escondite y espera mirando hasta que salgas (el aire se acaba).
    /// - Si escapas por una rejilla mientras te sigue, entra detrás y sale por la misma rejilla que tú.
    /// - Antes de salir por una rejilla de la sala donde estás, esa rejilla tiembla y suena (aviso).
    /// - Al salir de una rejilla no puede atraparte durante 2 s (evita muertes injustas en la salida).
    /// La única forma segura de librarse de él es encerrarse en la oficina con las puertas cerradas.
    /// </summary>
    public class FaustoBrain : AnimatronicBrain
    {
        [Header("Ventilaciones")]
        [Tooltip("Lo mismo que mantiene el jugador para entrar (1 s)")]
        [SerializeField] float enterSeconds = 1f;
        [Tooltip("Lo que tarda en 'elegir' la salida en el mapa de ductos, como el jugador")]
        [SerializeField] float chooseSeconds = 2f;
        [Tooltip("Segundos de temblor y ruido de la rejilla de salida si el jugador está en esa sala")]
        [SerializeField] float warnSeconds = 2f;
        [Tooltip("Tras salir de una rejilla no puede atrapar por contacto durante este tiempo")]
        [SerializeField] float noCatchAfterVentSeconds = 2f;
        [Tooltip("Probabilidad de ir por los ductos cuando la ruta es igual de buena que por puertas")]
        [SerializeField, Range(0f, 1f)] float ventPreference = 0.75f;
        [Tooltip("Si el jugador sigue dentro de los ductos, lo espera dentro como mucho esto (su aire dura 5 s)")]
        [SerializeField] float waitPlayerInVentsMax = 6f;

        [Header("Espera junto al escondite")]
        [Tooltip("Distancia (mín, máx) al escondite donde se queda esperando")]
        [SerializeField] Vector2 ambushDistance = new Vector2(4.5f, 8f);
        [SerializeField] float ambushMaxSeconds = 60f;
        [Tooltip("Si te vio hace menos de esto cuando te escondes, sabe dónde estás")]
        [SerializeField] float awareSeconds = 4f;

        [Header("Sonidos propios (opcionales: si faltan se usan los de la rejilla, más graves)")]
        [SerializeField] AudioClip ventEnterClip;
        [SerializeField] AudioClip ventExitClip;
        [SerializeField] AudioClip ventWarnClip;
        [Tooltip("Tono de los sonidos normales de la rejilla cuando los hace Fausto (más pesado)")]
        [SerializeField] float ventPitch = 0.72f;
        [SerializeField] float ventHearRange = 150f;
        [SerializeField, Range(0f, 1f)] float ventVolume = 1f;

        enum Mode { Normal, Ambush, ToVent, Venting }
        Mode mode;

        // Espera junto al escondite
        HidingSpot ambushSpot;
        Vector2 ambushPoint;
        bool ambushReached;
        float ambushTimer;
        float fidgetTimer;

        // Ductos
        HidingSpot ventIn, ventOut, exitVent, playerExit;
        bool following;
        float ventStart;
        float exitAt = -1f;
        bool warned;
        float waitTimer;
        float noCatchUntil;

        AudioSource heavySource, ownSource;
        SpriteMotion motion;
        PlayerController subscribed;

        /// <summary>Dentro de los ductos (no está en ninguna sala).</summary>
        public bool InVent => mode == Mode.Venting && Time.time - ventStart >= enterSeconds * 0.5f;
        /// <summary>Oye el ruido del jugador hasta 2 salas de distancia.</summary>
        public override int NoiseHearRooms => 2;
        protected override bool CanCatch => mode != Mode.Venting && Time.time >= noCatchUntil;
        bool Aware => IsHunting || senses.TimeSinceSeen <= awareSeconds;

        protected override void Awake()
        {
            base.Awake();
            heavySource = NewSource();
            ownSource = NewSource();
            if (visual != null) motion = visual.GetComponent<SpriteMotion>();
        }

        AudioSource NewSource()
        {
            var s = gameObject.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            return s;
        }

        void OnEnable()
        {
            HidingSpot.VentEntered += OnPlayerEnteredVent;
            HidingSpot.Travelled += OnPlayerTravelled;
        }

        void OnDisable()
        {
            HidingSpot.VentEntered -= OnPlayerEnteredVent;
            HidingSpot.Travelled -= OnPlayerTravelled;
            if (subscribed != null) subscribed.HiddenChanged -= OnPlayerHiddenChanged;
            subscribed = null;
        }

        protected override void OnConfigured(NightConfig night)
        {
            if (subscribed != player)
            {
                if (subscribed != null) subscribed.HiddenChanged -= OnPlayerHiddenChanged;
                if (player != null) player.HiddenChanged += OnPlayerHiddenChanged;
                subscribed = player;
            }
            ClearState();
        }

        protected override void OnResetToHome() => ClearState();

        void ClearState()
        {
            if (exitVent != null && exitVent.TryGetComponent<VentRattle>(out var r)) r.Stop();
            bool wasHidden = mode == Mode.Venting;
            mode = Mode.Normal;
            ambushSpot = null;
            ventIn = ventOut = exitVent = playerExit = null;
            following = false;
            exitAt = -1f;
            noCatchUntil = 0f;
            if (wasHidden && motion != null) motion.Appear(false);
        }

        // ---------------- Eventos del jugador ----------------

        void OnPlayerHiddenChanged(bool hidden)
        {
            if (!hidden || !IsActive || player == null) return;
            var spot = player.CurrentHidingSpot;
            if (spot == null || spot.IsVent) return;                    // las rejillas van por VentEntered
            if (mode == Mode.Venting || (mode == Mode.ToVent && following)) return;
            if (!Aware) return;
            StartAmbush(spot);
        }

        void OnPlayerEnteredVent(HidingSpot vent)
        {
            if (!IsActive || player == null || mode == Mode.Venting) return;
            if (!Aware) return;
            // Lo estaba siguiendo: va a esa rejilla y entra detrás.
            mode = Mode.ToVent;
            ventIn = vent;
            ventOut = null;
            playerExit = null;
            following = true;
            ambushSpot = null;
        }

        void OnPlayerTravelled(HidingSpot from, HidingSpot to)
        {
            if (following && (mode == Mode.ToVent || mode == Mode.Venting)) playerExit = to;
        }

        // ---------------- Cerebro ----------------

        protected override void Think(float dt)
        {
            switch (mode)
            {
                case Mode.Venting: TickVent(); return;
                case Mode.ToVent: if (TickToVent(dt)) return; break;
                case Mode.Ambush: if (TickAmbush(dt)) return; break;
            }
            if (HuntPlayer(ChaseSpeed, dt, 6f)) return;
            Patrol(dt, PatrolSpeed);
        }

        // ---- Espera junto al escondite ----

        void StartAmbush(HidingSpot spot)
        {
            if (IsChasing) EndChase();   // no ocupa turno de persecución mientras espera
            mode = Mode.Ambush;
            ambushSpot = spot;
            ambushReached = false;
            ambushTimer = 0f;
            fidgetTimer = Random.Range(3f, 6f);
            ambushPoint = PickAmbushPoint(spot.transform.position);
            senses.Alerted = true;
        }

        /// <summary>Un punto de la misma sala, a unos pasos del escondite y con vista directa a él si se puede.</summary>
        Vector2 PickAmbushPoint(Vector2 spot)
        {
            Vector2 best = spot + Vector2.down * ambushDistance.x;
            float bestScore = float.NegativeInfinity;
            float mid = (ambushDistance.x + ambushDistance.y) * 0.5f;
            Vector2 eye = Vector2.up * 0.5f;
            for (int i = 0; i < 16; i++)
            {
                if (!NavGrid.Instance.RandomPointNear(spot, ambushDistance.x, ambushDistance.y, out Vector2 p, 6)) continue;
                float score = Random.value * 0.5f - Mathf.Abs(Vector2.Distance(p, spot) - mid) * 0.2f;
                if (!Physics2D.Linecast(p + eye, spot + eye, senses.SightBlockers)) score += 2f;
                score -= Vector2.Distance(p, motor.Position) * 0.01f;
                if (score > bestScore) { bestScore = score; best = p; }
            }
            return best;
        }

        bool TickAmbush(float dt)
        {
            if (player == null || ambushSpot == null) { mode = Mode.Normal; return false; }

            // Salió del escondite: sabe dónde está y va por él.
            if (!player.IsHidden || player.CurrentHidingSpot != ambushSpot)
            {
                mode = Mode.Normal;
                ambushSpot = null;
                if (!player.IsUndetectable) MarkChasing();
                else EndHunt();
                return false;
            }

            ambushTimer += dt;
            if (ambushTimer > ambushMaxSeconds) { mode = Mode.Normal; ambushSpot = null; EndHunt(); return false; }
            senses.Alerted = true;

            var zones = MapZones.Instance;
            var spotZone = zones.NearestZone(ambushSpot.transform.position);
            if (!ambushReached)
            {
                bool moving = NavigateTo(ambushPoint, PatrolSpeed * 1.1f, dt, 0.4f);
                if (Arrived(ambushPoint, 0.8f) || !moving)
                {
                    // No puede llegar a esa sala (p. ej. la oficina con las puertas cerradas): se rinde.
                    if (!moving && zones.NearestZone(motor.Position) != spotZone) { mode = Mode.Normal; ambushSpot = null; EndHunt(); return false; }
                    ambushReached = true;
                    motor.Stop();
                }
                return true;
            }

            // Quieto, mirando al escondite. De vez en cuando da un paso corto, sin salir de la sala.
            if (!motor.HasPath)
                motor.Face(FacingUtil.FromVector((Vector2)ambushSpot.transform.position - motor.Position, motor.Facing));
            fidgetTimer -= dt;
            if (fidgetTimer <= 0f)
            {
                fidgetTimer = Random.Range(3f, 6f);
                motor.Speed = PatrolSpeed * 0.6f;
                if (NavGrid.Instance.RandomPointNear(ambushPoint, 0.5f, 2f, out Vector2 p, 4) && zones.NearestZone(p) == spotZone)
                    motor.SetDestination(p);
            }
            return true;
        }

        // ---- Ductos ----

        /// <summary>Al cambiar de sala prefiere los ductos si la rejilla de destino le deja igual o más cerca.</summary>
        protected override bool RoamVia(ZoneInfo here, ZoneInfo target)
        {
            if (mode != Mode.Normal) return false;
            var vIn = VentIn(here);
            if (vIn == null) return false;
            int doorHops = ZoneRouter.Hops(here, target);
            HidingSpot best = null;
            int bestHops = int.MaxValue;
            var zones = MapZones.Instance;
            foreach (var v in HidingSpot.Vents)
            {
                if (v == null || v == vIn) continue;
                int h = ZoneRouter.Hops(zones.NearestZone(v.ExitPoint), target);
                if (h < bestHops || (h == bestHops && Random.value < 0.5f)) { bestHops = h; best = v; }
            }
            if (best == null || bestHops == int.MaxValue || bestHops > doorHops) return false;
            float chance = bestHops < doorHops ? 0.95f : ventPreference;
            if (Random.value > chance) return false;
            mode = Mode.ToVent;
            ventIn = vIn;
            ventOut = best;
            following = false;
            return true;
        }

        static HidingSpot VentIn(ZoneInfo zone)
        {
            var zones = MapZones.Instance;
            foreach (var v in HidingSpot.Vents)
                if (v != null && zones.NearestZone(v.ExitPoint) == zone) return v;
            return null;
        }

        bool TickToVent(float dt)
        {
            if (ventIn == null) { mode = Mode.Normal; following = false; return false; }
            // Lo ve (salió por la misma rejilla o se cruzó con él): deja la rejilla y persigue.
            if (senses.CanSeePlayer) { mode = Mode.Normal; following = false; return false; }
            Vector2 goal = ventIn.ExitPoint;
            if (Arrived(goal, 1.2f)) { StartVenting(); return true; }
            if (!NavigateTo(goal, following ? ChaseSpeed : PatrolSpeed, dt, 0.3f))
            {
                if (Vector2.Distance(motor.Position, goal) < 2.5f) { StartVenting(); return true; }
                mode = Mode.Normal;
                following = false;
                return false;
            }
            return true;
        }

        void StartVenting()
        {
            if (IsChasing) EndChase();
            motor.Stop();
            motor.Face(Facing.Up);
            mode = Mode.Venting;
            ventStart = Time.time;
            exitAt = -1f;
            exitVent = null;
            warned = false;
            waitTimer = 0f;
            if (motion != null) motion.Vanish(ventIn.transform.position, true);
            PlayVentSound(ventIn, ventEnterClip, AudioManager.GetClip(Sfx.VentIn));
            if (!following) ScheduleExit(ventOut != null ? ventOut : ventIn);
        }

        void TickVent()
        {
            if (exitAt < 0f)
            {
                if (!following) ScheduleExit(ventOut != null ? ventOut : ventIn);
                else if (playerExit != null) ScheduleExit(playerExit);
                else if (player == null || !(player.IsHidden && player.CurrentHidingSpot != null && player.CurrentHidingSpot.IsVent))
                    ScheduleExit(ventIn);   // ya no está en los ductos y no se sabe por dónde salió
                else if ((waitTimer += Time.deltaTime) > waitPlayerInVentsMax)
                    ScheduleExit(ventIn);
                if (exitAt < 0f) return;
            }

            // Aviso: si el jugador está en la sala de la rejilla de salida, tiembla y suena unos segundos antes.
            if (!warned && Time.time >= exitAt - warnSeconds && PlayerInZoneOf(exitVent)) Warn();
            if (Time.time >= exitAt) ExitVent();
        }

        void ScheduleExit(HidingSpot v)
        {
            exitVent = v;
            exitAt = Mathf.Max(ventStart + enterSeconds + chooseSeconds, Time.time + 0.3f);
            if (PlayerInZoneOf(v)) exitAt = Mathf.Max(exitAt, Time.time + warnSeconds);
        }

        bool PlayerInZoneOf(HidingSpot v)
        {
            if (player == null || v == null) return false;
            var zones = MapZones.Instance;
            return zones.NearestZone(player.Position) == zones.NearestZone(v.ExitPoint);
        }

        void Warn()
        {
            warned = true;
            float left = Mathf.Max(1.2f, exitAt - Time.time);
            exitAt = Time.time + left;
            if (exitVent.TryGetComponent<VentRattle>(out var rattle)) rattle.Rattle(left);
            // Golpeteo del ducto: el propio si existe; si no, el golpeteo del ambiente, más grave.
            PlayVentSound(exitVent, ventWarnClip, AudioManager.GetClip(Sfx.Amb2), 1.15f);
            PlayVentSound(exitVent, null, AudioManager.GetClip(Sfx.VentIn), 0.8f);
        }

        void ExitVent()
        {
            var zones = MapZones.Instance;
            var from = zones.NearestZone(motor.Position);
            var v = exitVent != null ? exitVent : ventIn;
            if (v.TryGetComponent<VentRattle>(out var rattle)) rattle.Stop();
            motor.TeleportTo(v.ExitPoint);
            motor.Face(Facing.Down);
            AfterTeleport(from, v.ExitPoint);
            if (motion != null) motion.Appear(true);
            PlayVentSound(v, ventExitClip, AudioManager.GetClip(Sfx.VentOut));
            noCatchUntil = Time.time + noCatchAfterVentSeconds;

            bool wasFollowing = following;
            mode = Mode.Normal;
            following = false;
            ventIn = ventOut = exitVent = playerExit = null;
            exitAt = -1f;
            // Si venía siguiéndote, sale ya en caza (rastrea tu posición unos segundos aunque no te vea).
            if (wasFollowing && player != null && !player.IsUndetectable) MarkChasing();
        }

        /// <summary>
        /// Sonido de la rejilla: el clip normal más grave (tono pesado) y, encima, el propio de Fausto si está asignado.
        /// Volumen por la distancia real hasta la rejilla y paneo hacia su lado.
        /// </summary>
        void PlayVentSound(HidingSpot v, AudioClip own, AudioClip generic, float volumeScale = 1f)
        {
            if (player == null || v == null) return;
            float d = AnimatronicVoice.PathDistance(player.Position, v.ExitPoint);
            float k = SoundFalloff.Volume(d, ventHearRange, 0f);
            if (k <= 0f) return;
            float vol = Mathf.Clamp01(k * ventVolume * volumeScale) * SaveSystem.SfxVolume;
            float pan = SoundFalloff.Pan(v.ExitPoint, player.Position);
            if (generic != null)
            {
                heavySource.pitch = ventPitch;
                heavySource.panStereo = pan;
                heavySource.PlayOneShot(generic, vol);
            }
            if (own != null)
            {
                ownSource.pitch = 1f;
                ownSource.panStereo = pan;
                ownSource.PlayOneShot(own, vol);
            }
        }
    }
}
