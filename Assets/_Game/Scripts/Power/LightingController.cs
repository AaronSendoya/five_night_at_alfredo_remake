using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Alfredo
{
    /// <summary>
    /// Luz ambiental según el sistema eléctrico. En el original la oscuridad era 0.3 con luz,
    /// 0.6 en los parpadeos y 0.85 en el apagón; aquí se traduce a la intensidad de la luz global 2D.
    /// </summary>
    public class LightingController : MonoBehaviour
    {
        /// <summary>
        /// Ambiente propio de una habitación. Las habitaciones sin perfil usan los valores generales de abajo,
        /// así se puede migrar sala por sala sin alterar las demás.
        /// </summary>
        [System.Serializable]
        public class RoomLight
        {
            [Tooltip("Nombre de la zona (igual que en map.json)")] public string zone;
            [Tooltip("Luz ambiental con 4 fusibles")] [Range(0f, 1.5f)] public float on = 0.28f;
            [Tooltip("Valor bajo del parpadeo (3 fusibles)")] [Range(0f, 1.5f)] public float flickerLow = 0.09f;
            [Tooltip("Valor en apagón")] [Range(0f, 1f)] public float off = 0.03f;
            [Tooltip("Valor mientras se mira esta sala por el monitor de cámaras")] [Range(0f, 2f)] public float camera = 0.9f;
            [Tooltip("Tinte de la luz ambiental con corriente")] public Color tint = Color.white;
        }

        [SerializeField] Light2D globalLight;
        [SerializeField] ZoneCamera zoneCamera;
        [Header("Perfiles por habitación (las que no estén aquí usan los valores generales)")]
        [SerializeField] RoomLight[] rooms = DefaultRooms();
        [SerializeField] float onIntensity = 0.75f;
        [SerializeField] float flickerLowIntensity = 0.25f;
        [Tooltip("Sin luz la sala apenas se adivina: solo se intuye el entorno. La linterna es la única forma de ver bien")]
        [SerializeField] float offIntensity = 0.065f;
        [SerializeField] Color offColor = new Color(0.55f, 0.62f, 0.85f);   // tono frío de oscuridad
        [SerializeField] float blendSpeed = 4f;
        [Tooltip("Intensidad mientras se mira el monitor de cámaras (las salas son oscuras y no se distinguían)")]
        [SerializeField] float cameraIntensity = 1.25f;
        [SerializeField] Light2D[] poweredLights;
        [Header("Visión nocturna (monitor sin luz en el edificio)")]
        [Tooltip("Volumen de postprocesado en blanco y negro con grano; se activa solo con el monitor abierto en visión nocturna")]
        [SerializeField] Volume nightVisionVolume;
        [Tooltip("Iluminación pareja que simula el foco infrarrojo de la cámara")]
        [SerializeField] float nightVisionIntensity = 0.9f;

        PowerSystem power;
        float target;
        float flickerTimer;
        ZoneInfo lastZone;
        bool blackout;

        static RoomLight[] DefaultRooms() => new[]
        {
            // Media: el refugio. Se distingue la sala entera, pero en penumbra.
            Room("Oficina",         0.32f, 0.10f, 0.07f,  1.00f, new Color(1.00f, 0.95f, 0.86f)),
            // Baja: siluetas y formas; los detalles los dan las luces de cada objeto y la linterna.
            Room("Cocina",          0.16f, 0.05f, 0.06f,  0.95f, new Color(0.90f, 0.97f, 1.00f)),
            Room("Despensa",        0.14f, 0.045f, 0.06f, 0.95f, new Color(0.88f, 0.95f, 0.95f)),
            Room("Comedor",         0.15f, 0.05f, 0.06f,  0.95f, new Color(1.00f, 0.92f, 0.88f)),
            Room("Escenario",       0.51f, 0.15f, 0.19f,  0.95f, new Color(0.95f, 0.90f, 1.00f)),
            Room("Arcade",          0.17f, 0.045f, 0.06f, 0.95f, new Color(0.95f, 0.90f, 1.00f)),
            // Escenario, Almacén, Mantenimiento y Cuarto secreto: sus fondos son mucho más oscuros que los del resto
            // (en luz lineal reflejan de 3 a 5 veces menos que el Comedor), así que llevan más luz ambiental para que
            // en pantalla se vean parecidas a las demás salas, con y sin corriente. Calculado con el brillo medio de cada fondo.
            Room("Almacen",         0.36f, 0.11f, 0.134f, 0.80f, new Color(0.90f, 0.95f, 1.00f)),
            Room("Mantenimiento",   0.49f, 0.15f, 0.185f, 0.80f, new Color(1.00f, 0.90f, 0.85f)),
            Room("Cuarto secreto",  0.56f, 0.17f, 0.21f,  0.75f, new Color(0.80f, 0.85f, 1.00f)),
            // Entrada: fondo de brillo medio (0,037 en luz lineal); mismo brillo en pantalla que el resto.
            Room("Entrada",         0.22f, 0.07f, 0.08f,  0.90f, new Color(0.95f, 0.92f, 1.00f)),
            // Prácticamente nula: solo se ve lo que alumbra una fuente o la linterna.
            Room("Sala clausurada", 0.04f, 0.015f, 0.035f, 0.75f, new Color(0.85f, 0.80f, 1.00f)),
        };

        static RoomLight Room(string zone, float on, float low, float off, float camera, Color tint) =>
            new RoomLight { zone = zone, on = on, flickerLow = low, off = off, camera = camera, tint = tint };

        struct Level { public float on, low, off, camera; public Color tint; }

        Level LevelFor(ZoneInfo zone)
        {
            if (zone != null && rooms != null)
                foreach (var r in rooms)
                    if (r != null && r.zone == zone.name)
                        return new Level { on = r.on, low = r.flickerLow, off = r.off, camera = r.camera, tint = r.tint };
            return new Level { on = onIntensity, low = flickerLowIntensity, off = offIntensity, camera = cameraIntensity, tint = Color.white };
        }

        void Start()
        {
            power = PowerSystem.Instance;
            power.StateChanged += OnPowerChanged;
            if (zoneCamera == null) zoneCamera = FindFirstObjectByType<ZoneCamera>();
            lastZone = zoneCamera != null ? zoneCamera.ShownZone : null;
            target = LevelFor(lastZone).on;
            if (globalLight != null) globalLight.intensity = target;
        }

        void OnDestroy()
        {
            if (power != null) power.StateChanged -= OnPowerChanged;
        }

        void OnPowerChanged(PowerState state)
        {
            if (state == PowerState.Off)
            {
                AudioManager.PlaySfx(Sfx.PowerOff);
                // Suena una sola vez al irse la luz (fusibles o interruptor general), no en bucle durante todo el apagón.
                AudioManager.PlayLoop(Sfx.PowerOutHum, false);
                blackout = true;
                // Distingue el apagón por fusibles del interruptor general bajado a mano.
                HudMessages.Show(!power.SwitchOn ? "Bajaste el interruptor general: sin luz" :
                    power.CamerasPowered ? "¡Apagón! Las cámaras siguen en visión nocturna" : "¡Apagón! Repara los fusibles");
            }
            else
            {
                // La luz vuelve: se oye al salir de un apagón aunque el sonido del apagón ya haya terminado.
                if (blackout) AudioManager.PlaySfx(Sfx.PowerOn);
                blackout = false;
                AudioManager.StopLoop(Sfx.PowerOutHum);
            }
        }

        void Update()
        {
            if (power == null || globalLight == null) return;
            // La zona mostrada es la del jugador o, con el monitor abierto, la de la cámara que se mira.
            var zone = zoneCamera != null ? zoneCamera.ShownZone : null;
            var lv = LevelFor(zone);
            bool zoneChanged = zone != lastZone;
            lastZone = zone;
            switch (power.State)
            {
                case PowerState.On: target = lv.on; break;
                case PowerState.Off: target = lv.off; break;
                case PowerState.Flickering:
                    flickerTimer -= Time.deltaTime;
                    if (flickerTimer <= 0f || zoneChanged)
                    {
                        flickerTimer = Random.Range(0.05f, 0.35f);
                        target = Random.value < 0.5f ? lv.low : lv.on;
                    }
                    break;
            }
            float speed = power.State == PowerState.Flickering ? 30f : blendSpeed;
            float goal = target;
            bool nightVision = CameraMonitor.AnyOpen && power.NightVision;
            if (nightVision) { goal = nightVisionIntensity; speed = 100f; }
            else if (CameraMonitor.AnyOpen && power.HasLight) { goal = lv.camera * (target / lv.on); speed = Mathf.Max(speed, 12f); }
            // La cámara corta de una sala a otra sin transición: la luz también, para no ver un fundido entre ambientes.
            globalLight.intensity = zoneChanged ? goal : Mathf.MoveTowards(globalLight.intensity, goal, speed * Time.deltaTime);
            if (nightVision) globalLight.color = Color.white;
            else
            {
                float dark = Mathf.InverseLerp(lv.on, lv.off, globalLight.intensity);
                globalLight.color = Color.Lerp(lv.tint, offColor, dark);
            }
            if (nightVisionVolume != null) nightVisionVolume.weight = nightVision ? 1f : 0f;
            if (poweredLights != null)
                foreach (var l in poweredLights) if (l != null) l.enabled = power.HasLight;
        }
    }
}
