using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Cámara por zonas, como el original: muestra la zona donde está el jugador. En móvil se ajusta
    /// para llenar la pantalla sin franjas negras y sigue al jugador dentro de la zona.
    /// El monitor de cámaras puede tomar el control para mostrar otra zona.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class ZoneCamera : MonoBehaviour
    {
        [SerializeField] PlayerController player;
        [SerializeField] float followSharpness = 8f;
        [SerializeField] float maxOrthoSize = 24f;
        [Header("Monitor de cámaras")]
        [Tooltip("Acercamiento en las cámaras de seguridad para que haya margen para el paneo")]
        [SerializeField] float monitorZoom = 0.8f;
        [Tooltip("Segundos que tarda el motor en ir de un extremo al otro")]
        [SerializeField] float panTravel = 6.5f;
        [Tooltip("Segundos detenida en cada extremo")]
        [SerializeField] float panDwell = 2.2f;
        [Tooltip("Acercamiento extra al cambiar de cámara que se corrige solo (reenfoque del lente)")]
        [SerializeField] float refocusZoom = 0.07f;

        float panStart, panOffset;
        Vector2 lastJitter;
        /// <summary>Sacudida momentánea (interferencias del monitor), en unidades.</summary>
        public Vector2 Jitter { get; set; }

        Camera cam;
        ZoneInfo currentZone;
        ZoneInfo overrideZone;

        public ZoneInfo ShownZone => overrideZone ?? currentZone;

        void Awake()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
        }

        void Start()
        {
            player.Warped += _ => Snap();
            Snap();
        }

        public void ShowZone(ZoneInfo zone)
        {
            if (zone != overrideZone)
            {
                panStart = Time.unscaledTime;
                // Cada cámara está en un punto distinto de su barrido (no todas arrancan en la izquierda).
                panOffset = Random.value * 2f * (panTravel + panDwell);
            }
            overrideZone = zone;
            Snap();
        }

        public void ClearOverride()
        {
            overrideZone = null;
            Snap();
        }

        public void Snap()
        {
            currentZone = MapZones.Instance.NearestZone(player.Position);
            Apply(1f);
        }

        void LateUpdate()
        {
            if (overrideZone == null)
            {
                var z = MapZones.Instance.NearestZone(player.Position);
                if (z != currentZone) { currentZone = z; Apply(1f); return; }
            }
            Apply(1f - Mathf.Exp(-followSharpness * Time.unscaledDeltaTime));
        }

        void Apply(float blend)
        {
            var zone = ShownZone;
            if (zone == null) return;
            Rect r = zone.rect;
            float aspect = cam.aspect;
            float size = Mathf.Min(maxOrthoSize, r.height * 0.5f, r.width * 0.5f / aspect);
            if (overrideZone != null) size *= monitorZoom;
            cam.orthographicSize = size;
            float halfW = size * aspect, halfH = size;
            Vector2 focus = player.Position + Vector2.up * 2.5f;
            if (overrideZone != null)
            {
                // Cámara de seguridad con motor: arranca y frena suave, se detiene en cada extremo y vuelve.
                float since = Time.unscaledTime - panStart;
                float cycle = 2f * (panTravel + panDwell);
                float t = Mathf.Repeat(since + panOffset, cycle);
                float k;
                bool moving;
                if (t < panTravel) { k = Mathf.SmoothStep(-1f, 1f, t / panTravel); moving = true; }
                else if (t < panTravel + panDwell) { k = 1f; moving = false; }
                else if (t < 2f * panTravel + panDwell) { k = Mathf.SmoothStep(1f, -1f, (t - panTravel - panDwell) / panTravel); moving = true; }
                else { k = -1f; moving = false; }
                float range = Mathf.Max(0f, r.width * 0.5f - halfW);
                focus = new Vector2(r.center.x + k * range, r.center.y);
                // Vibración mínima del motor mientras gira.
                if (moving) focus += new Vector2(0f, (Mathf.PerlinNoise(Time.unscaledTime * 18f, 0.3f) - 0.5f) * 0.05f);
                // Reenfoque al cambiar de cámara: entra un poco cerrada y se ajusta con un pequeño rebote.
                float fz = refocusZoom * Mathf.Exp(-5.5f * since) * Mathf.Cos(since * 11f);
                size *= 1f - fz;
                cam.orthographicSize = size;
                halfW = size * aspect; halfH = size;
                if (blend < 1f) blend = Mathf.Max(blend, 0.25f);
            }
            Vector2 target = new Vector2(
                Mathf.Clamp(focus.x, r.xMin + halfW, r.xMax - halfW),
                Mathf.Clamp(focus.y, r.yMin + halfH, r.yMax - halfH));
            Vector2 pos = Vector2.Lerp((Vector2)transform.position - lastJitter, target, blend);
            lastJitter = overrideZone != null ? Jitter : Vector2.zero;
            pos += lastJitter;
            transform.position = new Vector3(pos.x, pos.y, -10f);
        }
    }
}
