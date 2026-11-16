using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Movimiento del jugador, carrera con resistencia, esconderse y paso entre zonas.
    /// Valores del original (obj_jugador): caminar 6 px/cuadro, correr x1.8, resistencia 220,
    /// gasto 1.3 y recuperación 0.7 por cuadro, 2 s de agotamiento.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] SpriteFrameAnimator anim;
        [SerializeField] DirectionalSprites sprites;
        [SerializeField] DirectionalSprites runSprites;
        [Tooltip("Respiración en reposo: 2 cuadros por dirección (el segundo con el torso un píxel más abajo)")]
        [SerializeField] DirectionalSprites idleSprites;
        [SerializeField] float idleFps = 1.15f;
        [SerializeField] Flashlight flashlight;
        [SerializeField] SpriteMotion motion;
        [SerializeField] Sprite[] hideFrames;
        [SerializeField] float hideAnimSeconds = 0.3f;

        [Header("Movimiento (píxeles por cuadro del original)")]
        [SerializeField] float walkSpeedGm = 6f;
        [SerializeField] float runMultiplier = 1.8f;

        [Header("Resistencia")]
        [SerializeField] float staminaMax = 280f;        // ~5,5 s corriendo (antes ~2,8 s)
        [SerializeField] float drainPerFrame = 0.85f;
        [SerializeField] float recoverPerFrame = 0.8f;
        [SerializeField] float exhaustedSeconds = 2f;

        [Header("Cuerpo")]
        [Tooltip("Altura del centro del cuerpo sobre los pies (la colisión solo cubre los pies)")]
        [SerializeField] float bodyCenterHeight = 2.8f;

        [Header("Paso entre zonas")]
        [SerializeField] float warpFadeSeconds = 0.07f;
        [SerializeField] float warpFreezeSeconds = 0f;
        [Tooltip("Segundos sin poder ser atrapado justo después de cruzar una puerta")]
        [SerializeField] float warpInvulnerableSeconds = 0.5f;
        [Tooltip("Margen al salir de una ventilación por si un animatrónico espera en la rejilla")]
        [SerializeField] float ventExitInvulnerableSeconds = 1.5f;

        Rigidbody2D rb;
        BoxCollider2D body;
        Vector2 moveInput;
        float stamina;
        float exhaustedTimer;
        float warpCooldown;
        bool warping;
        float hideAnim;
        Facing animFacing;
        readonly HashSet<object> locks = new HashSet<object>();

        public Facing Facing { get; private set; } = Facing.Down;
        /// <summary>
        /// Hacia dónde apunta la linterna (grados, 0 = arriba, antihorario): sigue la dirección real del joystick en
        /// 360°, gira con la velocidad de una mano (no salta) y nunca se sale del lado hacia el que mira el cuerpo.
        /// </summary>
        public float AimAngle { get; private set; } = 180f;
        [Tooltip("Grados por segundo que gira la mano con la linterna")]
        [SerializeField] float aimTurnSpeed = 600f;
        [Tooltip("Cuánto puede apuntar la linterna fuera de la dirección del cuerpo")]
        [SerializeField] float aimMaxOffset = 70f;
        public Vector2 Position => rb != null ? rb.position : (Vector2)transform.position;
        /// <summary>Centro del cuerpo (los pies están en Position).</summary>
        public Vector2 BodyCenter => Position + Vector2.up * bodyCenterHeight;
        /// <summary>Huella de los pies (la caja de colisión): con ella se entra a los pasos y se choca con los muebles.</summary>
        public Rect FootRect => body != null ? new Rect(Position + body.offset - body.size * 0.5f, body.size) : new Rect(Position - new Vector2(0.9f, 0f), new Vector2(1.8f, 0.9f));
        public bool IsRunning { get; private set; }
        public bool IsMoving { get; private set; }
        public bool IsExhausted => exhaustedTimer > 0f;
        public float Stamina01 => stamina / staminaMax;
        public bool IsHidden { get; private set; }
        /// <summary>Jugando en la máquina del arcade: los animatrónicos no lo ven ni pueden atraparlo.</summary>
        public bool InArcade { get; private set; }
        /// <summary>Invisible e intocable para los animatrónicos (escondido o en la máquina del arcade).</summary>
        public bool IsUndetectable => IsHidden || InArcade;
        public HidingSpot CurrentHidingSpot { get; private set; }
        public Inventory Inventory { get; private set; }
        public ZoneInfo CurrentZone => MapZones.Instance != null ? MapZones.Instance.NearestZone(Position) : null;

        public event Action<bool> HiddenChanged;
        public event Action<ZoneInfo> Warped;

        public bool CanMove
        {
            get
            {
                var gm = GameManager.Instance;
                return locks.Count == 0 && !IsHidden && !warping && gm != null && gm.IsPlaying;
            }
        }

        void Awake()
        {
            HidingSpot.ResetAbuse();   // cada noche empieza sin bloqueo
            rb = GetComponent<Rigidbody2D>();
            body = GetComponent<BoxCollider2D>();
            Inventory = GetComponent<Inventory>();
            stamina = staminaMax;
            animFacing = Facing;
            // Pasos sincronizados con las piernas: suena cada vez que un pie se adelanta en el dibujo.
            if (anim != null) anim.StepAdvanced += OnAnimStep;
            if (anim != null) DustPuff.UseMaterial(anim.Renderer.sharedMaterial);
        }

        void OnDestroy()
        {
            if (anim != null) anim.StepAdvanced -= OnAnimStep;
        }

        public void Lock(object owner) => locks.Add(owner);
        public void Unlock(object owner) => locks.Remove(owner);

        float invulnerableUntil = -1f;
        ZoneInfo timerZone;

        /// <summary>Recién cruzó una puerta: ningún animatrónico puede atraparlo (0,5 s).</summary>
        public bool IsInvulnerable => Time.time < invulnerableUntil;
        /// <summary>Nadie puede atraparlo durante unos segundos (p. ej. al terminar el minijuego del arcade).</summary>
        public void GrantInvulnerability(float seconds) => invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + seconds);
        public bool IsWarping => warping;
        public float WarpCooldown => warpCooldown;

        /// <summary>Segundos seguidos en la misma sala (sin contar el tiempo escondido). Lo usa el Rastreo de Alfredo.</summary>
        public float ZoneSeconds { get; private set; }
        public void ResetZoneTimer() => ZoneSeconds = 0f;

        void Update()
        {
            float dt = Time.deltaTime;
            if (warpCooldown > 0f) warpCooldown -= dt;

            var gmNow = GameManager.Instance;
            if (gmNow != null && gmNow.IsPlaying)
            {
                var zone = CurrentZone;
                if (zone != timerZone) { timerZone = zone; ZoneSeconds = 0f; }
                else if (!IsUndetectable) ZoneSeconds += dt;
            }

            moveInput = CanMove ? TouchInput.Move : Vector2.zero;
            IsMoving = moveInput.sqrMagnitude > 0.01f;

            bool cranking = flashlight != null && flashlight.IsCranking;   // recargando la linterna: solo caminar
            bool wantsRun = IsMoving && TouchInput.RunHeld && stamina > 0f && exhaustedTimer <= 0f && !cranking;
            if (wantsRun)
            {
                stamina -= drainPerFrame * GameUnits.GmFps * dt;
                if (stamina <= 0f)
                {
                    stamina = 0f;
                    exhaustedTimer = exhaustedSeconds;
                    wantsRun = false;
                    AudioManager.PlaySfx(Sfx.Gasp);
                    AudioManager.PlaySfx(Sfx.TiredBreath);   // respiración cansada mientras se recupera
                }
            }
            else if (exhaustedTimer <= 0f)
            {
                stamina = Mathf.Min(staminaMax, stamina + recoverPerFrame * GameUnits.GmFps * dt);
            }
            if (exhaustedTimer > 0f) exhaustedTimer -= dt;
            IsRunning = wantsRun;

            Facing = FacingUtil.FromVector(moveInput, Facing);
            UpdateAim(dt);
            if (hideAnim > 0f)
            {
                hideAnim -= dt;
                if (hideAnim <= 0f && IsHidden) SetVisible(false);
            }
            else if (anim != null && !IsHidden)
            {
                // El "giro" visual solo al cambiar de dirección, no al pasar de caminar a correr.
                // Quieto respira (2 cuadros lentos); al moverse, la caminata o la carrera.
                bool idle = !IsMoving && HasIdle(Facing);
                anim.SetFrames(idle ? idleSprites.Get(Facing) : FramesFor(Facing, IsRunning), Facing != animFacing);
                animFacing = Facing;
                anim.fps = idle ? idleFps : IsRunning ? 12f : 8f;
                anim.Play(IsMoving || idle);
            }

            if (!warping && warpCooldown <= 0f && !IsHidden)
            {
                var warp = Warp.Overlapping(FootRect);
                if (warp != null) StartCoroutine(WarpRoutine(warp));
            }
        }

        /// <summary>Un paso en cada pisada del dibujo (más fuerte al correr).</summary>
        void OnAnimStep(int cycleStep)
        {
            if ((cycleStep & 1) == 0) return;
            if (!IsMoving || IsHidden || warping || !CanMove || hideAnim > 0f) return;
            AudioManager.PlayStep(IsRunning ? 1f : 0.6f);
        }

        /// <summary>
        /// Cuerpo sin la linterna dibujada: la linterna es un objeto aparte (HeldFlashlight) que gira 360° en la mano.
        /// </summary>
        Sprite[] FramesFor(Facing f, bool running)
        {
            if (running && runSprites != null)
            {
                var r = runSprites.Get(f);
                if (r != null && r.Length > 0) return r;
            }
            return sprites.Get(f);
        }

        bool HasIdle(Facing f)
        {
            if (idleSprites == null) return false;
            var i = idleSprites.Get(f);
            return i != null && i.Length > 0;
        }

        static float AngleOf(Vector2 v) => Mathf.Atan2(-v.x, v.y) * Mathf.Rad2Deg;

        void UpdateAim(float dt)
        {
            float target = moveInput.sqrMagnitude > 0.04f ? AngleOf(moveInput) : AimAngle;
            float aim = Mathf.MoveTowardsAngle(AimAngle, target, aimTurnSpeed * dt);
            // Sin salirse del lado del cuerpo: al darse vuelta, la mano gira con él.
            float facing = Facing.ToAngle();
            float off = Mathf.Clamp(Mathf.DeltaAngle(facing, aim), -aimMaxOffset, aimMaxOffset);
            AimAngle = Mathf.Repeat(facing + off, 360f);
        }

        void FixedUpdate()
        {
            float speed = GameUnits.Speed(walkSpeedGm) * (IsRunning ? runMultiplier : 1f);
            Vector2 dir = moveInput.sqrMagnitude > 1f ? moveInput.normalized : moveInput;
            rb.linearVelocity = CanMove ? dir * speed : Vector2.zero;
        }

        IEnumerator WarpRoutine(Warp warp)
        {
            warping = true;
            rb.linearVelocity = Vector2.zero;
            AudioManager.PlaySfx(Sfx.PassDoor);
            var fader = ScreenFader.Instance;
            if (fader != null && warpFadeSeconds > 0f) yield return fader.FadeOut(warpFadeSeconds);
            Teleport(warp.destination, warp.arrivalFacing);
            invulnerableUntil = Time.time + warpInvulnerableSeconds;
            Warped?.Invoke(CurrentZone);
            if (fader != null && warpFadeSeconds > 0f) yield return fader.FadeIn(warpFadeSeconds);
            if (warpFreezeSeconds > 0f) yield return new WaitForSeconds(warpFreezeSeconds);
            warping = false;
            warpCooldown = 0.75f;
        }

        public void Teleport(Vector2 position, Facing facing)
        {
            rb.position = position;
            transform.position = position;
            rb.linearVelocity = Vector2.zero;
            Facing = facing;
            AimAngle = facing.ToAngle();
            if (anim != null) { anim.SetFrames(FramesFor(facing, false), facing != animFacing); anim.Play(false); }
            animFacing = facing;
            Physics2D.SyncTransforms();
        }

        public void Hide(HidingSpot spot)
        {
            IsHidden = true;
            CurrentHidingSpot = spot;
            rb.linearVelocity = Vector2.zero;
            float dur = spot != null && spot.IsVent ? 0.42f : 0.36f;
            if (spot != null)
            {
                // Se gira hacia el escondite antes de meterse (sin histéresis: hacia donde está de verdad).
                Vector2 to = (Vector2)spot.transform.position - Position;
                if (to.sqrMagnitude > 0.04f)
                {
                    Facing = Mathf.Abs(to.y) >= Mathf.Abs(to.x) ? (to.y > 0f ? Facing.Up : Facing.Down) : (to.x > 0f ? Facing.Right : Facing.Left);
                    AimAngle = Facing.ToAngle();
                }
                if (motion != null) motion.Vanish(spot.transform.position, spot.IsVent);
            }
            // Se agacha mientras entra: de frente con los cuadros de agacharse; de lado o de espaldas, con la
            // postura baja de la respiración.
            Sprite[] crouch = Facing == Facing.Down && hideFrames != null && hideFrames.Length > 0 ? hideFrames
                : HasIdle(Facing) ? idleSprites.Get(Facing) : null;
            if (anim != null && crouch != null)
            {
                anim.Play(false);
                anim.SetFrames(crouch, Facing != animFacing);
                animFacing = Facing;
                anim.fps = crouch.Length / (dur * 0.6f);
                anim.Play(true, 0f);
                hideAnim = dur;
            }
            else if (motion != null) hideAnim = dur;
            else SetVisible(false);
            HiddenChanged?.Invoke(true);
        }

        public void Unhide(Vector2 exitPosition) => Unhide(exitPosition, exitPosition);

        /// <param name="from">Escondite o rejilla por donde sale: el cuerpo asoma desde ahí hasta 'exitPosition'.</param>
        public void Unhide(Vector2 exitPosition, Vector2 from)
        {
            if (!IsHidden) return;
            bool wasVent = CurrentHidingSpot != null && CurrentHidingSpot.IsVent;
            IsHidden = false;
            CurrentHidingSpot = null;
            hideAnim = 0f;
            // Sale mirando hacia afuera del escondite.
            Vector2 away = exitPosition - from;
            Facing exitFacing = away.sqrMagnitude < 0.04f ? Facing
                : Mathf.Abs(away.y) >= Mathf.Abs(away.x) ? (away.y > 0f ? Facing.Up : Facing.Down) : (away.x > 0f ? Facing.Right : Facing.Left);
            Teleport(exitPosition, exitFacing);
            if (motion != null) motion.Appear(wasVent, from);
            if (wasVent) invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + ventExitInvulnerableSeconds);
            SetVisible(true);
            HiddenChanged?.Invoke(false);
        }

        public void SetInArcade(bool on)
        {
            InArcade = on;
            rb.linearVelocity = Vector2.zero;
            if (on) { Facing = Facing.Up; AimAngle = 0f; }
            if (anim != null) { anim.SetFrames(FramesFor(Facing, false)); anim.Play(false); }
        }

        /// <summary>Tras una captura: sale de cualquier escondite y recupera la resistencia.</summary>
        public void ResetAfterCatch()
        {
            HidingSpot.ResetAbuse();
            var nm = GetComponent<NoiseMeter>(); if (nm != null) nm.ResetNoise();
            if (CurrentHidingSpot != null) CurrentHidingSpot.ForceRelease();
            IsHidden = false;
            InArcade = false;
            CurrentHidingSpot = null;
            SetVisible(true);
            stamina = staminaMax;
            exhaustedTimer = 0f;
            hideAnim = 0f;
            locks.Clear();
            StopAllCoroutines();
            warping = false;
            ZoneSeconds = 0f;
            invulnerableUntil = -1f;
        }

        void SetVisible(bool visible)
        {
            foreach (var r in GetComponentsInChildren<SpriteRenderer>(true)) r.enabled = visible;
        }
    }
}
