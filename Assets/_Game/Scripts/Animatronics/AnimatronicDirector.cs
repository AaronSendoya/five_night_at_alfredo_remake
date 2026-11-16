using System.Collections.Generic;
using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Coordina a los animatrónicos: configura la noche, limita cuántos persiguen a la vez
    /// (max_chases existía en el original pero nunca se usaba) y los devuelve al escenario tras una captura.
    /// </summary>
    public class AnimatronicDirector : MonoBehaviour
    {
        [SerializeField] List<AnimatronicBrain> animatronics = new List<AnimatronicBrain>();

        readonly HashSet<AnimatronicBrain> chasers = new HashSet<AnimatronicBrain>();
        readonly Dictionary<ZoneInfo, float> lastVisit = new Dictionary<ZoneInfo, float>();
        readonly Dictionary<AnimatronicBrain, ZoneInfo> roamTargets = new Dictionary<AnimatronicBrain, ZoneInfo>();
        int maxChases = 2;
        PlayerController player;

        public IReadOnlyList<AnimatronicBrain> All => animatronics;
        public int ActiveChases => chasers.Count;

        public void Setup(NightConfig night, PlayerController player)
        {
            maxChases = Mathf.Max(1, night.maxChases);
            nightNumber = night.night;
            if (this.player != player)
            {
                if (this.player != null) this.player.Warped -= OnPlayerWarped;
                if (player != null) player.Warped += OnPlayerWarped;
            }
            this.player = player;
            chasers.Clear();
            roamTargets.Clear();
            lastVisit.Clear();
            foreach (var a in animatronics) a.Configure(player, this, night);
        }

        public bool RequestChase(AnimatronicBrain who)
        {
            if (chasers.Contains(who)) return true;
            if (chasers.Count >= maxChases) return false;
            chasers.Add(who);
            return true;
        }

        public void ReleaseChase(AnimatronicBrain who) => chasers.Remove(who);

        int nightNumber = 1;
        bool awakenPlayed;

        /// <summary>
        /// Ruido al máximo: lo oyen los animatrónicos despiertos de la sala del jugador y de las salas
        /// conectadas por una puerta (p. ej. desde la oficina: Arcade y Comedor).
        /// </summary>
        public int NoiseAlert(PlayerController p, float seconds)
        {
            var zones = MapZones.Instance;
            if (zones == null || p == null) return 0;
            var here = zones.NearestZone(p.Position);
            // Distancia en salas desde la del jugador (0 = la misma, 1 = vecinas, 2 = vecinas de las vecinas).
            var dist = new Dictionary<ZoneInfo, int> { { here, 0 } };
            var frontier = new List<ZoneInfo> { here };
            for (int step = 1; step <= 2; step++)
            {
                var next = new List<ZoneInfo>();
                foreach (var z in frontier)
                    foreach (var w in Warp.All)
                        if (w != null && w.FromZone == z && w.ToZone != null && !dist.ContainsKey(w.ToZone)) { dist[w.ToZone] = step; next.Add(w.ToZone); }
                frontier = next;
            }
            int heard = 0;
            foreach (var a in animatronics)
            {
                if (!a.IsAwake) continue;
                if (!dist.TryGetValue(zones.NearestZone(a.Motor.Position), out int rooms) || rooms > a.NoiseHearRooms) continue;
                a.HearNoise(seconds);
                heard++;
                SoundFalloff.Log($"{a.DisplayName} oyó el ruido a {rooms} sala(s)", true);
            }
            return heard;
        }

        [Tooltip("Segundos sin poder atacar para los animatrónicos que están junto a la puerta por la que entras")]
        [SerializeField] float doorSafeSeconds = 1.5f;
        [SerializeField] float doorSafeRadius = 8f;

        void OnPlayerWarped(ZoneInfo zone)
        {
            if (player == null) return;
            var zones = MapZones.Instance;
            foreach (var a in animatronics)
            {
                if (!a.IsAwake) continue;
                if (zones != null && zones.NearestZone(a.Motor.Position) != zone) continue;
                if (Vector2.Distance(a.Motor.Position, player.Position) > doorSafeRadius) continue;
                a.HoldOff(player.Position, doorSafeSeconds);
            }
        }

        public void ResetAll(float grace)
        {
            chasers.Clear();
            roamTargets.Clear();
            // Escalonados: si salen todos a la vez del escenario terminan recorriendo juntos las mismas salas.
            // Desde la noche 2, tras atraparte vuelven a salir antes (la mitad de espera y menos escalonado).
            bool late = nightNumber >= 2;
            if (late) grace *= 0.5f;
            for (int i = 0; i < animatronics.Count; i++)
                animatronics[i].ResetToHome(grace + i * (late ? 1.5f : 3f) + Random.Range(0f, late ? 1.2f : 2.5f));
        }

        void Update()
        {
            // Registro de qué salas se han visitado hace poco (para repartir las patrullas).
            var zones = MapZones.Instance;
            if (zones == null) return;
            bool anyAwake = false;
            float nearestChase = float.PositiveInfinity;
            foreach (var a in animatronics)
            {
                if (!a.IsActive) continue;
                anyAwake = true;
                var z = zones.NearestZone(a.Motor.Position); if (z != null) lastVisit[z] = Time.time;
                if (a.IsChasing && player != null && !player.IsUndetectable)
                    nearestChase = Mathf.Min(nearestChase, AnimatronicVoice.PathDistance(player.Position, a.Motor.Position));
            }
            // El bucle de ambiente "de amenaza" suena solo cuando ya se levantó el primer animatrónico,
            // y ese momento se marca con un golpe metálico y servos que arrancan (una vez por noche).
            if (anyAwake && !awakenPlayed && GameManager.Instance != null && GameManager.Instance.IsPlaying)
            {
                awakenPlayed = true;
                AudioManager.PlaySfx(Sfx.Awaken);
            }
            AudioManager.SetThreatAmbience(anyAwake);
            // Persecución: presión que crece cuanto más cerca está el que te persigue (por el recorrido real).
            bool playing = GameManager.Instance != null && GameManager.Instance.IsPlaying;
            float chase = !playing || float.IsInfinity(nearestChase) ? 0f : Mathf.Lerp(0.35f, 1f, 1f - Mathf.Clamp01(nearestChase / 70f));
            AudioManager.SetChase(chase);
        }

        /// <summary>Cuántos animatrónicos activos (sin contar a 'except') están en la zona o van hacia ella.</summary>
        public int Occupancy(ZoneInfo zone, AnimatronicBrain except)
        {
            int n = 0;
            var zones = MapZones.Instance;
            foreach (var a in animatronics)
            {
                if (a == except || !a.IsActive) continue;
                if (zones.NearestZone(a.Motor.Position) == zone) n++;
                else if (roamTargets.TryGetValue(a, out var t) && t == zone) n++;
            }
            return n;
        }

        /// <summary>
        /// Elige la próxima sala a recorrer: prefiere las que nadie visita hace rato y las que no tienen
        /// a otro animatrónico; con más IA, se inclina hacia la zona del jugador (la presión crece en la noche).
        /// </summary>
        public ZoneInfo PickRoamZone(AnimatronicBrain who, ZoneInfo here)
        {
            var zones = MapZones.Instance;
            ZoneInfo best = null;
            float bestScore = float.NegativeInfinity;
            var playerZone = player != null && !player.IsUndetectable ? zones.NearestZone(player.Position) : null;
            float pressure = Mathf.Clamp01(who.AiLevel / 20f);
            foreach (var z in zones.Zones)
            {
                if (z == here) continue;
                int hops = ZoneRouter.Hops(here, z);
                if (hops == int.MaxValue) continue;
                float since = lastVisit.TryGetValue(z, out float t) ? Time.time - t : 90f;
                float score = Mathf.Min(since, 90f) + Random.Range(0f, 25f) - Occupancy(z, who) * 45f - hops * 5f;
                if (playerZone != null)
                {
                    int toPlayer = ZoneRouter.Hops(z, playerZone);
                    if (toPlayer == 0) score += 20f + 30f * pressure;
                    else if (toPlayer == 1) score += 10f * pressure;
                }
                if (score > bestScore) { bestScore = score; best = z; }
            }
            if (best != null) roamTargets[who] = best; else roamTargets.Remove(who);
            return best;
        }

        public void ClearRoam(AnimatronicBrain who) => roamTargets.Remove(who);

        /// <summary>Distancia al animatrónico activo más cercano que no sea 'except' (para separar sus patrullas).</summary>
        public float NearestOther(AnimatronicBrain except, Vector2 point)
        {
            float best = float.PositiveInfinity;
            foreach (var a in animatronics)
                if (a != except && a.IsActive) best = Mathf.Min(best, Vector2.Distance(a.Motor.Position, point));
            return best;
        }

        /// <summary>Distancia al animatrónico activo más cercano (para la tensión del sonido).</summary>
        public float NearestActiveDistance(Vector2 point)
        {
            float best = float.PositiveInfinity;
            foreach (var a in animatronics)
                if (a.IsActive) best = Mathf.Min(best, Vector2.Distance(a.Motor.Position, point));
            return best;
        }
    }
}
