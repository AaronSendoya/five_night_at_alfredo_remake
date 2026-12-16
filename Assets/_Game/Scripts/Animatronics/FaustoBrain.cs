using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Fausto (noche 5 en adelante). Vive en la Sala clausurada y sale a la 1:00 AM. Más rápido que Bongo y Matilda
    /// pero más lento que Alfredo y Rufus, y es el más listo (tiene conciencia):
    /// - Usa las ventilaciones como el jugador (1 s para entrar + lo que tarda en elegir la salida) y las prefiere
    ///   a las puertas al cambiar de sala, aunque también usa puertas.
    /// - Si te escondes mientras te tiene localizado, finge que se va: se aleja a media sala y merodea, pero recuerda
    ///   dónde te escondiste. Cuando sales y vuelves a entrar en su vista, te persigue de nuevo; si sales sin que te
    ///   vea, va a revisar el escondite.
    /// - Si escapas por una rejilla mientras te sigue, entra detrás y sale por la misma rejilla que tú.
    /// - Antes de salir por una rejilla de la sala donde estás, esa rejilla tiembla y suena (aviso).
    /// - Al salir de una rejilla no puede atraparte durante 2 s (evita muertes injustas en la salida).
    /// - Mientras va por los ductos se le oye (golpes metálicos pesados, más fuertes cuanto más cerca) y aparece
    ///   en el mapa de ventilaciones del jugador.
    /// - Oye el golpe de las rejillas cuando el jugador entra o sale de una ventilación hasta 2 salas de distancia
    ///   (igual que Bongo con el ruido) y va a revisar esa rejilla. Los demás animatrónicos no lo oyen.
    /// La única forma segura de librarse de él es encerrarse en la oficina con las puertas cerradas: te pierde
    /// el rastro, se va a otras salas y espera a volver a encontrarte.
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

        [Header("Oído: rejillas del jugador")]
        [Tooltip("Hasta cuántas salas de distancia oye al jugador entrar o salir de una ventilación")]
        [SerializeField] int ventHearRooms = 2;
        [Tooltip("Cuánto tiempo va a revisar la rejilla que oyó (incluye el viaje hasta ella)")]
        [SerializeField] float ventHeardSeconds = 22f;

        [Header("Velocidad (px por cuadro del original)")]
        [Tooltip("Bongo y Matilda 2,75 · Alfredo 2,9 · Rufus 3,3")]
        [SerializeField] float walkSpeedPx = 2.85f;
        [Tooltip("Bongo y Matilda 4,25 · Alfredo 4,6 (embestida) · Rufus 5,5")]
        [SerializeField] float huntSpeedPx = 4.45f;

        [Header("Escondite: finge que se va")]
        [Tooltip("Distancia (mín, máx) al escondite del punto donde merodea")]
        [SerializeField] Vector2 ambushDistance = new Vector2(12.5f, 20f);
        [SerializeField] float ambushMaxSeconds = 60f;
        [Tooltip("Si te vio hace menos de esto cuando te escondes o cambias de sala, sabe dónde estás")]
        [SerializeField] float awareSeconds = 7f;
        [Tooltip("Si sales del escondite sin que te vea, revisa el escondite durante esto")]
        [SerializeField] float stalkSeconds = 7f;
        [Tooltip("Tras perderte por encerrarte en la oficina, no 'recuerda' dónde estabas durante esto")]
        [SerializeField] float forgetSeconds = 25f;

        [Header("Aprendizaje: predice dónde estarás")]
        [Tooltip("Probabilidad de ir a donde predice que estarás cada vez que decide a dónde patrullar")]
        [SerializeField, Range(0f, 1f)] float predictChance = 0.48f;
        [Tooltip("Cada cuánto decide a dónde patrullar (segundos, mín y máx)")]
        [SerializeField] Vector2 decideEvery = new Vector2(12f, 20f);
        [Tooltip("Si te vio hace menos de esto, predice desde esa sala; si no, desde tus costumbres en general")]
        [SerializeField] float memorySeconds = 90f;

        [Header("Ductos: ruido mientras se arrastra por dentro")]
        [SerializeField] AudioClip ductLoopClip;
        [SerializeField] float ductHearRange = 260f;
        [SerializeField, Range(0f, 1f)] float ductFarVolume = 0.22f;
        [SerializeField, Range(0f, 1f)] float ductVolume = 1f;

        [Header("Sonidos propios (opcionales: si faltan se usan los de la rejilla, más graves)")]
        [SerializeField] AudioClip ventEnterClip;
        [SerializeField] AudioClip ventExitClip;
        [SerializeField] AudioClip ventWarnClip;
        [Tooltip("Volumen mínimo del aviso de la rejilla cuando estás en esa sala")]
        [SerializeField, Range(0f, 1f)] float minWarnVolume = 0.9f;
        [Tooltip("Tono de los sonidos normales de la rejilla cuando los hace Fausto (más pesado)")]
        [SerializeField] float ventPitch = 0.72f;
        [SerializeField] float ventHearRange = 150f;
        [SerializeField, Range(0f, 1f)] float ventVolume = 1f;

        enum Mode { Normal, Ambush, Stalk, ToVent, Venting }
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
        /// <summary>Visualmente de caza también mientras te sigue, te acecha o va hacia una rejilla.</summary>
        protected override bool LooksHunting => IsHunting || following || mode == Mode.Stalk || mode == Mode.ToVent;
        float ventStart;
        float exitAt = -1f;
        bool warned;
        float waitTimer;
        float noCatchUntil;

        AudioSource heavySource, ownSource, ductSource;
        float ductTarget, ductPan, ductRecalc;
        Vector2 stalkPoint;
        bool predicting;
        Vector2 predictPoint;
        float decideTimer = 6f, lingerTimer;
        float stalkTimer;
        float forgetUntil;
        SpriteMotion motion;
        PlayerController subscribed;

        /// <summary>Dentro de los ductos (no está en ninguna sala).</summary>
        public bool InVent => mode == Mode.Venting && Time.time - ventStart >= enterSeconds * 0.5f;
        /// <summary>Oye el ruido del jugador hasta 2 salas de distancia.</summary>
        public override int NoiseHearRooms => 2;
        protected override bool CanCatch => mode != Mode.Venting && Time.time >= noCatchUntil;
        bool Aware => Time.time >= forgetUntil && (IsHunting || senses.TimeSinceSeen <= awareSeconds);
        // Desde la noche 4: patrulla fija en 4,40 px/f; caza fija en 7,15 (noche 5) y 7,30 (noche 6).
        float FWalk => Late(Px(walkSpeedPx), 4.40f);
        float FChase => NightNumber >= 6 ? GameUnits.Speed(7.30f) : NightNumber == 5 ? GameUnits.Speed(7.15f) : PxChase(huntSpeedPx) * HuntEase;

        protected override void Awake()
        {
            base.Awake();
            heavySource = NewSource();
            ownSource = NewSource();
            ductSource = NewSource();
            ductSource.loop = true;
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
            HidingSpot.VentNoise += OnVentNoise;
        }

        void OnDisable()
        {
            HidingSpot.VentEntered -= OnPlayerEnteredVent;
            HidingSpot.Travelled -= OnPlayerTravelled;
            HidingSpot.VentNoise -= OnVentNoise;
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
            predicting = false;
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

        /// <summary>
        /// El jugador golpeó una rejilla al entrar o salir: si está a 2 salas o menos, Fausto va a revisarla.
        /// No interrumpe cuando ya lo está siguiendo por los ductos ni cuando está dentro de ellos.
        /// </summary>
        void OnVentNoise(Vector2 at)
        {
            if (!IsActive || player == null || mode == Mode.Venting || (mode == Mode.ToVent && following)) return;
            if (PlayerSealedInOffice()) return;
            var zones = MapZones.Instance;
            if (zones == null) return;
            int rooms = ZoneRouter.Hops(zones.NearestZone(motor.Position), zones.NearestZone(at));
            if (rooms > ventHearRooms) return;
            if (!NavGrid.Instance.RandomPointNear(at, 0f, 2.5f, out Vector2 p, 8)) p = at;
            if (IsChasing && !IsHunting) EndChase();
            predicting = false;
            ambushSpot = null;
            mode = Mode.Stalk;
            stalkPoint = p;
            stalkTimer = ventHeardSeconds;
            fidgetTimer = 0f;
            SoundFalloff.Log($"Fausto oyó una rejilla a {rooms} sala(s)", true);
        }

        void OnPlayerTravelled(HidingSpot from, HidingSpot to)
        {
            if (following && (mode == Mode.ToVent || mode == Mode.Venting)) playerExit = to;
        }

        // ---------------- Cerebro ----------------

        protected override void Think(float dt)
        {
            if (mode == Mode.Venting) { TickVent(); return; }

            // Encerrado en la oficina con las dos puertas cerradas: le pierde el rastro y se va a otras salas.
            if (PlayerSealedInOffice())
            {
                if (mode != Mode.Normal || IsHunting || following) LoseTrack();
                Patrol(dt, FWalk);
                return;
            }

            switch (mode)
            {
                case Mode.ToVent: if (TickToVent(dt)) return; break;
                case Mode.Ambush: if (TickAmbush(dt)) return; break;
                case Mode.Stalk: if (TickStalk(dt)) return; break;
            }
            if (HuntPlayer(FChase, dt, 6f)) { predicting = false; return; }
            if (TickPrediction(dt)) return;
            Patrol(dt, FWalk);
        }

        /// <summary>
        /// Patrulla "inteligente": cada cierto tiempo decide a dónde ir. Con un 48 % de probabilidad usa lo que
        /// aprendió de ti (PlayerPatterns) y va a donde cree que estarás; si no, patrulla normal. No hace trampa:
        /// no sabe dónde estás ahora, solo dónde sueles estar y qué rutas sueles tomar.
        /// </summary>
        bool TickPrediction(float dt)
        {
            if (predicting)
            {
                if (!Arrived(predictPoint, 1.8f))
                {
                    if (NavigateTo(predictPoint, FWalk * 1.1f, dt, 0.4f)) return true;
                    predicting = false;      // no se puede llegar (p. ej. la oficina cerrada)
                    return false;
                }
                // Llegó: se queda mirando alrededor, como quien busca a alguien.
                lingerTimer -= dt;
                if (lingerTimer > 0f)
                {
                    fidgetTimer -= dt;
                    if (fidgetTimer <= 0f) { fidgetTimer = Random.Range(0.8f, 1.6f); motor.Face((Facing)Random.Range(0, 4)); }
                    return true;
                }
                predicting = false;
                decideTimer = Random.Range(decideEvery.x, decideEvery.y);
                return false;
            }
            decideTimer -= dt;
            if (decideTimer > 0f) return false;
            decideTimer = Random.Range(decideEvery.x, decideEvery.y);
            if (Random.value >= predictChance) return false;

            string from = null;
            if (senses.TimeSinceSeen <= memorySeconds)
            {
                var z = MapZones.Instance.NearestZone(senses.LastKnownPosition);
                if (z != null) from = z.name;
            }
            if (!PlayerPatterns.Instance.TryPredict(from, out Vector2 guess, out string zoneName)) return false;
            if (!NavGrid.Instance.RandomPointNear(guess, 0f, 3f, out Vector2 p, 6)) return false;
            predicting = true;
            predictPoint = p;
            lingerTimer = Random.Range(3f, 6f);
            fidgetTimer = 0f;
            Debug.Log($"[Fausto] Predice que estarás en {zoneName} (aprendido de {PlayerPatterns.Instance.Samples} muestras)");
            return true;
        }

        bool PlayerSealedInOffice()
        {
            if (player == null || OfficeDoor.All.Count == 0) return false;
            var z = MapZones.Instance.NearestZone(player.Position);
            if (z == null || z.name != "Oficina") return false;
            foreach (var d in OfficeDoor.All) if (d != null && !d.IsClosed) return false;
            return true;
        }

        void LoseTrack()
        {
            predicting = false;
            mode = Mode.Normal;
            ambushSpot = null;
            following = false;
            ventIn = ventOut = exitVent = playerExit = null;
            EndHunt();
            forgetUntil = Time.time + forgetSeconds;
        }

        // ---- Revisa el escondite del que saliste sin que te viera ----
        bool TickStalk(float dt)
        {
            if (senses.CanSeePlayer && player != null && !player.IsUndetectable) { mode = Mode.Normal; MarkChasing(); return false; }
            stalkTimer -= dt;
            if (stalkTimer <= 0f) { mode = Mode.Normal; senses.Alerted = false; return false; }
            senses.Alerted = true;
            if (!Arrived(stalkPoint, 1.5f) && NavigateTo(stalkPoint, FWalk * 1.2f, dt, 0.4f)) return true;
            // Llegó: mira alrededor y da pasos cortos.
            if (!motor.HasPath)
            {
                fidgetTimer -= dt;
                if (fidgetTimer <= 0f)
                {
                    fidgetTimer = Random.Range(0.6f, 1.3f);
                    motor.Speed = FWalk * 0.8f;
                    if (!NavGrid.Instance.RandomPointNear(stalkPoint, 2f, 6f, out Vector2 p, 4) || !motor.SetDestination(p))
                        motor.Face((Facing)Random.Range(0, 4));
                }
            }
            return true;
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

            // Salió del escondite: si lo ve, lo persigue otra vez; si no, va a revisar el escondite.
            if (!player.IsHidden || player.CurrentHidingSpot != ambushSpot)
            {
                Vector2 spotPos = ambushSpot.transform.position;
                ambushSpot = null;
                if (!player.IsUndetectable && senses.CanSeePlayer) { mode = Mode.Normal; MarkChasing(); return false; }
                mode = Mode.Stalk;
                stalkPoint = spotPos;
                stalkTimer = stalkSeconds;
                fidgetTimer = 0f;
                return true;
            }

            ambushTimer += dt;
            if (ambushTimer > ambushMaxSeconds) { mode = Mode.Normal; ambushSpot = null; EndHunt(); return false; }
            senses.Alerted = true;

            var zones = MapZones.Instance;
            var spotZone = zones.NearestZone(ambushSpot.transform.position);
            if (!ambushReached)
            {
                bool moving = NavigateTo(ambushPoint, FWalk, dt, 0.4f);
                if (Arrived(ambushPoint, 0.8f) || !moving)
                {
                    // No puede llegar a esa sala (p. ej. la oficina con las puertas cerradas): se rinde.
                    if (!moving && zones.NearestZone(motor.Position) != spotZone) { mode = Mode.Normal; ambushSpot = null; EndHunt(); return false; }
                    ambushReached = true;
                    motor.Stop();
                }
                return true;
            }

            // Merodea lejos del escondite como si se hubiera ido; a ratos le da la espalda y a ratos lo vigila.
            fidgetTimer -= dt;
            if (fidgetTimer <= 0f)
            {
                fidgetTimer = Random.Range(2.5f, 5f);
                motor.Speed = FWalk * 0.6f;
                if (Random.value < 0.6f && NavGrid.Instance.RandomPointNear(ambushPoint, 1f, 3.5f, out Vector2 p, 4) && zones.NearestZone(p) == spotZone)
                    motor.SetDestination(p);
                else if (!motor.HasPath)
                {
                    Vector2 toSpot = (Vector2)ambushSpot.transform.position - motor.Position;
                    motor.Face(FacingUtil.FromVector(Random.value < 0.55f ? toSpot : -toSpot, motor.Facing));
                }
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
            if (!NavigateTo(goal, following ? FChase : FWalk, dt, 0.3f))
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
            // Aviso fuerte: golpes que se aceleran y la rejilla temblando. Estás en la misma sala, así que se oye
            // claro aunque haya otros animatrónicos haciendo ruido (nunca por debajo de minWarnVolume).
            PlayVentSound(exitVent, ventWarnClip, AudioManager.GetClip(Sfx.Amb2), 1.4f, minWarnVolume);
            PlayVentSound(exitVent, null, AudioManager.GetClip(Sfx.VentIn), 1f, minWarnVolume * 0.7f);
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
        /// Ruta actual dentro de los ductos para el mapa de ventilaciones: rejilla de entrada, rejilla de salida
        /// (la misma si aún no eligió) y avance 0..1. False si no está dentro de los ductos.
        /// </summary>
        public bool TryGetVentRoute(out HidingSpot from, out HidingSpot to, out float progress)
        {
            from = ventIn; to = exitVent != null ? exitVent : ventIn; progress = 0f;
            if (!InVent || from == null) return false;
            if (exitAt > 0f)
            {
                float start = ventStart + enterSeconds * 0.5f;
                progress = Mathf.Clamp01(Mathf.InverseLerp(start, exitAt, Time.time));
            }
            return true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        /// <summary>Solo pruebas (tecla V): entra ya por una rejilla al azar y sale por otra en unos 10 s.</summary>
        public void DebugVentNow()
        {
            var vents = HidingSpot.Vents;
            if (vents.Count < 2 || mode == Mode.Venting) return;
            ventIn = vents[Random.Range(0, vents.Count)];
            do ventOut = vents[Random.Range(0, vents.Count)]; while (ventOut == ventIn);
            following = false;
            motor.TeleportTo(ventIn.ExitPoint);
            StartVenting();
            exitAt += 7f;
        }
#endif

        /// <summary>Golpes pesados dentro del ducto mientras se arrastra: se oyen en todo el mapa, más fuerte cerca.</summary>
        void LateUpdate()
        {
            if (ductSource == null) return;
            var gm = GameManager.Instance;
            bool playing = gm != null && gm.IsPlaying;
            if (playing && player != null && ductLoopClip != null && TryGetVentRoute(out var from, out var to, out float t))
            {
                ductRecalc -= Time.deltaTime;
                if (ductRecalc <= 0f)
                {
                    ductRecalc = 0.2f;
                    float d0 = AnimatronicVoice.PathDistance(player.Position, from.ExitPoint);
                    float d1 = to == from ? d0 : AnimatronicVoice.PathDistance(player.Position, to.ExitPoint);
                    float k = SoundFalloff.Volume(Mathf.Lerp(d0, d1, t), ductHearRange, ductFarVolume);
                    // Si el jugador también está en los ductos, lo tiene al lado.
                    if (player.IsHidden && player.CurrentHidingSpot != null && player.CurrentHidingSpot.IsVent) k = Mathf.Max(k, 0.75f);
                    ductTarget = k * ductVolume;
                    ductPan = SoundFalloff.Pan(Vector2.Lerp(from.ExitPoint, to.ExitPoint, t), player.Position);
                }
                if (ductSource.clip != ductLoopClip) ductSource.clip = ductLoopClip;
                if (!ductSource.isPlaying) { ductSource.volume = 0f; ductSource.time = Random.Range(0f, ductLoopClip.length * 0.9f); ductSource.Play(); }
            }
            else
            {
                ductTarget = 0f;
                if (!playing && ductSource.isPlaying) { ductSource.Stop(); return; }
            }
            float goal = ductTarget * SaveSystem.SfxVolume;
            ductSource.volume = Mathf.MoveTowards(ductSource.volume, goal, Time.deltaTime * 1.5f);
            ductSource.panStereo = Mathf.MoveTowards(ductSource.panStereo, ductPan, Time.deltaTime * 2f);
            if (ductSource.isPlaying && ductTarget <= 0f && ductSource.volume <= 0.001f) ductSource.Stop();
        }

        /// <summary>
        /// Sonido de la rejilla: el clip normal más grave (tono pesado) y, encima, el propio de Fausto si está asignado.
        /// Volumen por la distancia real hasta la rejilla y paneo hacia su lado.
        /// </summary>
        void PlayVentSound(HidingSpot v, AudioClip own, AudioClip generic, float volumeScale = 1f, float minVolume = 0f)
        {
            if (player == null || v == null) return;
            float d = AnimatronicVoice.PathDistance(player.Position, v.ExitPoint);
            float k = SoundFalloff.Volume(d, ventHearRange, 0f);
            if (k <= 0f && minVolume <= 0f) return;
            float vol = Mathf.Max(minVolume, Mathf.Clamp01(k * ventVolume * volumeScale)) * SaveSystem.SfxVolume;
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
