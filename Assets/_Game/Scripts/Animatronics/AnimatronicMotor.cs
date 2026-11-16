using System;
using System.Collections.Generic;
using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Movimiento de un animatrónico sobre la cuadrícula de rutas. No decide nada: solo va adonde
    /// le indica su cerebro, anima el sprite según la dirección y cruza los pasos entre zonas.
    /// </summary>
    public class AnimatronicMotor : MonoBehaviour
    {
        [SerializeField] SpriteFrameAnimator anim;
        [SerializeField] DirectionalSprites sprites;
        [SerializeField] float warpPauseSeconds = 0.5f;
        [SerializeField] float warpCooldownSeconds = 2f;

        [Header("Movimiento mecánico (solo lo visual: los estados de la IA no cambian)")]
        [Tooltip("Segundos para alcanzar la velocidad al arrancar en patrulla / en caza")]
        [SerializeField] float accelPatrol = 0.45f;
        [SerializeField] float accelHunt = 0.16f;
        [Tooltip("Pausa antes de girar en patrulla (se detiene, gira y vuelve a arrancar)")]
        [SerializeField] float turnPause = 0.16f;
        [Tooltip("Andar a tirones (Fausto): pausas cortas e irregulares que compensa acelerando después")]
        [SerializeField] bool jerkyGait;
        [Tooltip("Cada cuántos segundos hace un tic cuando está quieto")]
        [SerializeField] Vector2 twitchEvery = new Vector2(2.5f, 6f);

        readonly List<Vector2> path = new List<Vector2>(64);
        int pathIndex;
        float pauseTimer;
        float warpCooldown;
        float stuckTimer;
        Vector2 lastPos;

        public float Speed { get; set; } = 3f;
        /// <summary>Lo fija el cerebro: en caza (persigue, rastrea o busca) se mueve y se ve distinto.</summary>
        public bool HuntMode { get; set; }
        /// <summary>Velocidad real en este momento (con aceleración, pausas y tirones).</summary>
        public float CurrentSpeed => curSpeed;
        public Vector2 Position => transform.position;
        public Facing Facing { get; private set; } = Facing.Down;
        public Vector2 FacingDir => Facing.ToVector();
        public bool HasPath => pathIndex < path.Count;
        public bool IsMoving => HasPath && pauseTimer <= 0f;
        /// <summary>Distancia que le falta recorrer por su ruta actual (0 si no tiene ruta).</summary>
        public float PathLeft
        {
            get
            {
                float d = 0f; Vector2 p = Position;
                for (int i = pathIndex; i < path.Count; i++) { d += Vector2.Distance(p, path[i]); p = path[i]; }
                return d;
            }
        }
        public Vector2 Destination => path.Count > 0 ? path[path.Count - 1] : Position;
        public SpriteFrameAnimator Animator => anim;

        public event Action<Warp> Warped;

        // Pulido visual: balanceo al caminar y postura de ataque al estar por atrapar al jugador.
        Transform visual;
        Vector3 visualBasePos;
        Vector3 visualBaseScale;
        float bobPhase;
        float curSpeed, hunt01;
        float faceHold;
        bool turning; Facing pendingFacing; float turnTimer;
        float jerkTimer, jerkStop;
        float twitchTimer = 3f;
        float attack01;
        bool attacking;
        Vector2 attackDir;

        void Awake()
        {
            if (anim != null)
            {
                visual = anim.transform;
                visualBasePos = visual.localPosition;
                visualBaseScale = visual.localScale;
            }
        }

        /// <summary>Lo llama el cerebro: muy cerca del jugador se estira hacia él (postura de ataque).</summary>
        public void SetAttack(bool on, Vector2 towards)
        {
            attacking = on;
            if (towards.sqrMagnitude > 0.0001f) attackDir = towards.normalized;
        }

        void LateUpdate()
        {
            if (visual == null) return;
            attack01 = Mathf.MoveTowards(attack01, attacking ? 1f : 0f, Time.deltaTime * 6f);
            hunt01 = Mathf.MoveTowards(hunt01, HuntMode ? 1f : 0f, Time.deltaTime * 3f);
            if (motion == null) motion = visual.GetComponent<SpriteMotion>();
            if (motion != null) { motion.SetAttack(attack01, attackDir); motion.Hunt01 = hunt01; }
        }

        SpriteMotion motion;

        public bool SetDestination(Vector2 target)
        {
            pathIndex = 0;
            if (NavGrid.Instance == null || !NavGrid.Instance.FindPath(Position, target, path))
            {
                path.Clear();
                return false;
            }
            stuckTimer = 0f;
            return true;
        }

        public void Stop()
        {
            path.Clear();
            pathIndex = 0;
            turning = false;
        }

        public void Pause(float seconds) => pauseTimer = Mathf.Max(pauseTimer, seconds);

        public void Face(Facing f)
        {
            Facing = f;
            if (anim != null) anim.SetFrames(sprites.Get(f));
        }

        public void TeleportTo(Vector2 p)
        {
            Stop();
            transform.position = p;
            lastPos = p;
            curSpeed = 0f;
        }

        /// <summary>Punto del recorrido unos metros más adelante: la dirección del cuerpo sigue la ruta, no cada esquina.</summary>
        Vector2 LookAhead(Vector2 pos, float distance)
        {
            Vector2 p = pos;
            for (int i = pathIndex; i < path.Count; i++)
            {
                float d = Vector2.Distance(p, path[i]);
                if (d >= distance) return p + (path[i] - p) / d * distance;
                distance -= d;
                p = path[i];
            }
            return p;
        }

        /// <summary>Quieto y despierto: de vez en cuando un tic mecánico (Fausto, más seguido).</summary>
        void IdleTwitch(float dt)
        {
            twitchTimer -= dt;
            if (twitchTimer > 0f) return;
            twitchTimer = UnityEngine.Random.Range(twitchEvery.x, twitchEvery.y);
            if (motion == null && visual != null) motion = visual.GetComponent<SpriteMotion>();
            if (motion != null) motion.Twitch(HuntMode ? 1.3f : 1f);
        }

        /// <summary>Avanza un paso. Lo llama el cerebro solo cuando el animatrónico está activo.</summary>
        public void Tick(float dt)
        {
            if (warpCooldown > 0f) warpCooldown -= dt;
            if (faceHold > 0f) faceHold -= dt;
            if (pauseTimer > 0f)
            {
                pauseTimer -= dt;
                curSpeed = 0f;
                if (anim != null) anim.Play(false);
                IdleTwitch(dt);
                return;
            }
            if (!HasPath)
            {
                curSpeed = 0f;
                turning = false;
                if (anim != null) anim.Play(false);
                IdleTwitch(dt);
                return;
            }

            Vector2 pos = Position;

            // Giro mecánico en patrulla: se detiene, gira y vuelve a arrancar.
            if (turning)
            {
                turnTimer -= dt;
                if (anim != null) anim.Play(false);
                if (turnTimer > 0f) return;
                turning = false;
                Face(pendingFacing);
                faceHold = 0.3f;
            }

            // La dirección del cuerpo sigue la ruta un poco más adelante (no parpadea en cada esquina).
            Vector2 look = LookAhead(pos, 1.6f) - pos;
            if (look.sqrMagnitude > 0.0001f)
            {
                var want = FacingUtil.FromVector(look, Facing);
                if (want != Facing && (faceHold <= 0f || Vector2.Angle(look, Facing.ToVector()) > 110f))
                {
                    bool sharp = Vector2.Angle(look, Facing.ToVector()) > 60f;
                    if (!HuntMode && sharp && turnPause > 0f && curSpeed > Speed * 0.3f)
                    {
                        turning = true; pendingFacing = want; turnTimer = turnPause;
                        curSpeed = 0f;
                        if (anim != null) anim.Play(false);
                        return;
                    }
                    Face(want);
                    faceHold = 0.3f;
                    if (sharp) curSpeed *= HuntMode ? 0.75f : 0.4f;
                }
            }

            // Arranque y frenado: pesado en patrulla, brusco en caza.
            float target = Speed * Jerk(dt);
            float accel = Speed / Mathf.Max(0.01f, HuntMode ? accelHunt : accelPatrol);
            curSpeed = Mathf.MoveTowards(curSpeed, target, accel * dt);

            Vector2 tp = path[pathIndex];
            Vector2 delta = tp - pos;
            float step = curSpeed * dt;
            if (delta.magnitude <= step)
            {
                pos = tp;
                pathIndex++;
            }
            else pos += delta.normalized * step;
            transform.position = pos;

            if (anim != null)
            {
                // Cadencia según la velocidad real: en caza zancadas más cortas y rápidas.
                anim.fps = Mathf.Clamp(curSpeed * 1.1f * (HuntMode ? 1.18f : 1f), 3f, 15f);
                anim.Play(curSpeed > Speed * 0.12f && jerkStop <= 0f);
            }

            stuckTimer = (pos - lastPos).sqrMagnitude < 0.0001f && curSpeed > Speed * 0.5f ? stuckTimer + dt : 0f;
            lastPos = pos;
            if (stuckTimer > 1f) Stop();

            if (warpCooldown <= 0f)
            {
                var w = Warp.At(pos);
                if (w != null) DoWarp(w);
            }
        }

        /// <summary>
        /// Andar a tirones: tramos de ~1 s algo más rápidos y frenazos cortos (0,08-0,16 s) casi en seco, con un tic.
        /// La velocidad media queda igual a la normal.
        /// </summary>
        float Jerk(float dt)
        {
            if (!jerkyGait) return 1f;
            if (jerkStop > 0f)
            {
                jerkStop -= dt;
                return 0.08f;
            }
            jerkTimer -= dt;
            if (jerkTimer <= 0f)
            {
                jerkTimer = UnityEngine.Random.Range(0.8f, 1.5f);
                jerkStop = UnityEngine.Random.Range(0.08f, 0.16f);
                curSpeed *= 0.2f;
                if (motion == null && visual != null) motion = visual.GetComponent<SpriteMotion>();
                if (motion != null) motion.Twitch(0.8f);
            }
            return 1.12f;
        }

        void DoWarp(Warp w)
        {
            TeleportTo(w.destination);
            Face(w.arrivalFacing);
            faceHold = 0.3f;
            pauseTimer = warpPauseSeconds;
            warpCooldown = warpCooldownSeconds;
            Warped?.Invoke(w);
        }

        public void Freeze()
        {
            if (anim != null) anim.Play(false);
        }
    }
}
