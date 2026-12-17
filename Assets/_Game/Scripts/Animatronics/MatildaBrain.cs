using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Matilda (Chica): la saboteadora. Patrulla como los demás, pero cada cierto tiempo va al panel
    /// y quema un fusible. Durante la misión ignora al jugador. Corrige el original, donde el tiempo
    /// de sabotaje solo corría cuando estaba quieta.
    /// </summary>
    public class MatildaBrain : AnimatronicBrain
    {
        protected override bool UsesLatePatrolBoost => true;
        enum Mode { Normal, Travel, Work }

        [SerializeField] FusePanel panel;
        [SerializeField] float firstSabotageSeconds = 30f;
        [SerializeField] float sabotageCooldownSeconds = 60f;
        [SerializeField] float workSeconds = 2f;
        [SerializeField] float missionSpeedPx = 3.5f;
        [Tooltip("Metal arrancado y cables al sabotear el panel (se oye según la distancia real por el mapa)")]
        [SerializeField] AudioClip sabotageClip;
        [SerializeField] float sabotageHearRange = 120f;

        Mode mode;
        float sabotageTimer;
        float workTimer;

        protected override void OnConfigured(NightConfig night)
        {
            mode = Mode.Normal;
            sabotageTimer = firstSabotageSeconds;
            // Según la IA: 80 s - 2 s por nivel, entre 40 y 80 s.
            // IA 5 (noche 1) = 70 s · IA 10 (noche 2) = 60 s · IA 15 (noche 3) = 50 s · IA 20 (noches 4 a 6) = 40 s.
            sabotageCooldownSeconds = Mathf.Clamp(80f - 2f * night.AiLevel(id), 40f, 80f);
        }

        protected override void OnResetToHome()
        {
            mode = Mode.Normal;
            sabotageTimer = Mathf.Max(sabotageTimer, firstSabotageSeconds);
        }

        protected override void Think(float dt)
        {
            switch (mode)
            {
                case Mode.Normal:
                    sabotageTimer -= dt;
                    if (sabotageTimer <= 0f && StartMission()) return;
                    if (HuntPlayer(ChaseSpeed, dt)) return;
                    Patrol(dt, PatrolSpeed);
                    break;

                case Mode.Travel:
                    if (Arrived(panel.WorkSpot, 1.2f))
                    {
                        mode = Mode.Work;
                        workTimer = workSeconds;
                        motor.Stop();
                        motor.Face(Facing.Up);
                        PlaySabotageSound();
                        break;
                    }
                    if (!NavigateTo(panel.WorkSpot, Px(missionSpeedPx), dt, 1f))
                    {
                        mode = Mode.Normal;
                        sabotageTimer = 2f;
                    }
                    break;

                case Mode.Work:
                    motor.Face(Facing.Up);
                    workTimer -= dt;
                    if (workTimer > 0f) break;
                    PowerSystem.Instance.BurnRandomFuse();
                    mode = Mode.Normal;
                    sabotageTimer = sabotageCooldownSeconds;
                    break;
            }
        }

        void PlaySabotageSound()
        {
            if (sabotageClip == null || player == null) return;
            float d = AnimatronicVoice.PathDistance(player.Position, motor.Position);
            float k = SoundFalloff.Volume(d, sabotageHearRange, 0f);
            if (k > 0f) AudioManager.PlayClip(sabotageClip, k);
        }

        bool StartMission()
        {
            if (panel == null || PowerSystem.Instance.ActiveFuses == 0)
            {
                sabotageTimer = sabotageCooldownSeconds;
                return false;
            }
            EndHunt();
            mode = Mode.Travel;
            return true;
        }
    }
}
