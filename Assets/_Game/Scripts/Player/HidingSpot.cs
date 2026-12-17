using System.Collections.Generic;
using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Escondite (obj_escondite) o ventilación (obj_ventilation). Mientras el jugador está dentro,
    /// los animatrónicos no lo ven, pero el aire se acaba: al agotarse sale a la fuerza y debe esperar.
    /// Escondite: 11 s de aire, 8 s de espera al quedarse sin aire. Ventilación: hay que mantener 1 s para entrar,
    /// 5 s de aire, 8 s de espera al quedarse sin aire, y se puede salir por cualquier otra ventilación.
    /// Anti-abuso: a la tercera entrada seguida (45 s) el bloqueo de 8 s empieza en cuanto sales, sin esperar a
    /// otro intento.
    /// </summary>
    public class HidingSpot : Interactable
    {
        public static readonly List<HidingSpot> Vents = new List<HidingSpot>();

        [SerializeField] bool isVent;
        [SerializeField] string displayName = "Escondite";
        [SerializeField] float airSeconds = 11f;
        [SerializeField] float cooldownSeconds = 8f;
        [SerializeField] float enterHoldSeconds;
        [SerializeField] Vector2 exitOffset;

        PlayerController occupant;
        Vector2 savedPosition;
        float air;
        float cooldown;
        int lastTick = int.MaxValue;

        public bool IsVent => isVent;
        /// <summary>Segundos que faltan para poder volver a usar este escondite (tras salir sin aire).</summary>
        public float CooldownLeft => Mathf.Max(0f, cooldown);
        /// <summary>El último escondite o ventilación del que el jugador salió sin aire (para el contador del HUD).</summary>
        public static HidingSpot LastExhausted { get; private set; }
        public string DisplayName => displayName;
        public bool Occupied => occupant != null;
        public float Air01 => airSeconds > 0f ? air / airSeconds : 0f;
        public Vector2 ExitPoint => (Vector2)transform.position + exitOffset;

        public override bool RequiresHold => !Occupied && enterHoldSeconds > 0f;
        public override int Priority => 100;   // esconderse siempre gana a cualquier otro objeto cercano
        public override InteractIcon Icon => Occupied ? InteractIcon.Exit : isVent ? InteractIcon.Vent : InteractIcon.Hide;
        public override float HoldSeconds => enterHoldSeconds;

        public static event System.Action<HidingSpot> VentEntered;
        public static event System.Action VentExited;
        public static event System.Action<string> Message;
        /// <summary>El jugador salió de la red de ventilaciones: (por cuál entró, por cuál salió). Lo usa Fausto para seguirlo.</summary>
        public static event System.Action<HidingSpot, HidingSpot> Travelled;
        /// <summary>Golpe fuerte de la rejilla al entrar o salir de una ventilación, en ese punto. Solo lo oye Fausto.</summary>
        public static event System.Action<Vector2> VentNoise;

        // ---- Anti-abuso: entrar y salir sin parar de escondites/ventilaciones para pasar la noche sin jugar ----
        const int MaxEntries = 3;          // entradas permitidas seguidas...
        const float EntryWindow = 45f;     // ...dentro de esta ventana de tiempo
        const float BanSeconds = 8f;       // bloqueo de todos los escondites y ventilaciones
        static readonly List<float> recentEntries = new List<float>();
        static float bannedUntil = -1f;
        public static bool Banned => Time.time < bannedUntil;
        public static float BanLeft => Mathf.Max(0f, bannedUntil - Time.time);

        /// <summary>Registra un intento de entrar. Devuelve false (y bloquea) si ya se abusó de los escondites.</summary>
        static bool RegisterEntry()
        {
            float now = Time.time;
            recentEntries.RemoveAll(t => now - t > EntryWindow);
            if (recentEntries.Count >= MaxEntries) { StartBan(); return false; }   // por si se llegó aquí sin haber salido antes
            recentEntries.Add(now);
            return true;
        }

        static void StartBan()
        {
            recentEntries.Clear();
            bannedUntil = Time.time + BanSeconds;
            AudioManager.PlaySfx(Sfx.Denied);
            HudMessages.Show($"Escondites bloqueados {BanSeconds:0} s");
            HudTips.Show($"Te escondiste muchas veces seguidas. Espera {BanSeconds:0} segundos.", true);
        }

        /// <summary>
        /// Al salir de la tercera entrada seguida el bloqueo empieza ya (antes solo empezaba al pulsar de nuevo
        /// "Esconderse", y el jugador no sabía que lo había activado).
        /// </summary>
        static void CheckBanAfterExit()
        {
            float now = Time.time;
            recentEntries.RemoveAll(t => now - t > EntryWindow);
            if (recentEntries.Count >= MaxEntries && !Banned) StartBan();
        }

        /// <summary>Nueva noche o captura: se olvida el historial.</summary>
        public static void ResetAbuse() { recentEntries.Clear(); bannedUntil = -1f; LastExhausted = null; }

        protected override void OnEnable() { base.OnEnable(); if (isVent) Vents.Add(this); }
        protected override void OnDisable() { base.OnDisable(); Vents.Remove(this); }

        public override bool CanInteract(PlayerController player) => Occupied || (cooldown <= 0f && !player.IsHidden && !Banned);

        public override string GetPrompt(PlayerController player)
        {
            if (Occupied) return "Salir";
            if (Banned) return $"Escondites bloqueados ({Mathf.CeilToInt(BanLeft)} s)";
            if (cooldown > 0f) return $"Recuperando el aliento ({Mathf.CeilToInt(cooldown)} s)";
            return isVent ? "Entrar a la ventilación (mantén)" : "Esconderse";
        }

        public override void Interact(PlayerController player)
        {
            if (Occupied) Exit(false, savedPosition, transform.position);
            else if (!Banned && RegisterEntry()) Enter(player);
        }

        void Enter(PlayerController player)
        {
            occupant = player;
            savedPosition = player.Position;
            air = airSeconds;
            lastTick = int.MaxValue;
            AudioManager.PlaySfx(isVent ? Sfx.VentIn : Sfx.HideIn);
            player.Hide(this);
            StartCoroutine(Physical(true));
            if (isVent) { VentEntered?.Invoke(this); VentNoise?.Invoke(transform.position); }
        }

        /// <summary>
        /// Lo que se ve del escondite al entrar o salir: polvo que se levanta y, en las rejillas, un traqueteo corto
        /// (más suave que el aviso de Fausto). Al entrar llega cuando el cuerpo ya está adentro.
        /// </summary>
        System.Collections.IEnumerator Physical(bool entering)
        {
            if (entering) yield return new WaitForSeconds(isVent ? 0.22f : 0.18f);
            Vector2 at = transform.position;
            DustPuff.Spawn(at + (isVent ? Vector2.zero : Vector2.down * 0.6f), isVent ? 9 : 6, isVent ? 1.1f : 0.8f);
            if (isVent)
            {
                var rattle = GetComponent<VentRattle>();
                if (rattle != null && !rattle.IsRattling) rattle.Nudge(0.22f);
            }
        }

        void Exit(bool forced, Vector2 at) => Exit(forced, at, transform.position);

        void Exit(bool forced, Vector2 at, Vector2 from)
        {
            if (occupant == null) return;
            var p = occupant;
            occupant = null;
            cooldown = forced ? cooldownSeconds : 0f;
            if (forced) LastExhausted = this;
            AudioManager.PlaySfx(isVent ? Sfx.VentOut : Sfx.HideOut);
            if (forced) AudioManager.PlaySfx(Sfx.Gasp);
            p.Unhide(at, from);
            if (isVent) { VentExited?.Invoke(); VentNoise?.Invoke(at); }
            if (forced) Message?.Invoke("Te quedaste sin aire");
            CheckBanAfterExit();
            if (isActiveAndEnabled && (from - (Vector2)transform.position).sqrMagnitude < 0.01f) StartCoroutine(Physical(false));
        }

        /// <summary>Salir por otra ventilación de la red.</summary>
        public void ExitThrough(HidingSpot otherVent)
        {
            if (!Occupied || otherVent == null) return;
            Travelled?.Invoke(this, otherVent);
            Exit(false, otherVent == this ? savedPosition : otherVent.ExitPoint, otherVent.transform.position);
            if (otherVent != this) otherVent.StartCoroutine(otherVent.Physical(false));
        }

        /// <summary>Vacía el escondite sin mover al jugador (tras una captura).</summary>
        public void ForceRelease()
        {
            occupant = null;
            cooldown = 0f;
            if (isVent) VentExited?.Invoke();
        }

        void Update()
        {
            if (cooldown > 0f) cooldown -= Time.deltaTime;
            if (!Occupied) return;
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying) return;
            air -= Time.deltaTime;
            // Tictac en los últimos 3 s para avisar de que el aire se acaba.
            int sec = Mathf.CeilToInt(air);
            if (sec <= 3 && sec > 0 && sec < lastTick)
            {
                lastTick = sec;
                AudioManager.PlaySfx(Sfx.AirTick);
            }
            if (air <= 0f)
            {
                if (isVent) Travelled?.Invoke(this, this);
                Exit(true, savedPosition, transform.position);
            }
        }
    }
}
