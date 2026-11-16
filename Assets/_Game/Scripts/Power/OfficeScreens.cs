using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Alfredo
{
    /// <summary>
    /// Pantallas del escritorio de la oficina. Siguen el mismo umbral que el monitor de cámaras: encendidas
    /// con 2 fusibles o más (aunque el edificio esté a oscuras) y apagadas con 1 o 0 fusibles o con el
    /// interruptor general bajado. Apagadas se muestra la capa con los cristales oscuros y sin luz.
    /// Encendidas, cada pantalla tiene su luz con un titileo leve de tubo de rayos catódicos.
    /// </summary>
    public class OfficeScreens : MonoBehaviour
    {
        [SerializeField] SpriteRenderer offOverlay;
        [SerializeField] Light2D[] screenLights;
        [Tooltip("Variación de brillo de cada pantalla (0 = fija)")]
        [SerializeField] float flicker = 0.12f;

        float[] baseIntensity;
        bool? last;

        void Start()
        {
            baseIntensity = new float[screenLights != null ? screenLights.Length : 0];
            for (int i = 0; i < baseIntensity.Length; i++)
                if (screenLights[i] != null) baseIntensity[i] = screenLights[i].intensity;
        }

        void Update()
        {
            var power = PowerSystem.Instance;
            if (power == null) return;
            bool on = power.CamerasPowered;
            if (last != on)
            {
                last = on;
                if (offOverlay != null) offOverlay.enabled = !on;
                foreach (var l in screenLights) if (l != null) l.enabled = on;
            }
            if (!on) return;
            for (int i = 0; i < baseIntensity.Length; i++)
            {
                var l = screenLights[i];
                if (l == null) continue;
                float n = Mathf.PerlinNoise(Time.time * 6f, i * 3.7f);
                l.intensity = baseIntensity[i] * (1f - flicker * 0.5f + flicker * n);
            }
        }
    }
}
