using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Alfredo
{
    /// <summary>
    /// Luz de emergencia roja sobre el panel de fusibles de Mantenimiento. Solo se enciende en el apagón con
    /// el panel en 2 o 1 fusibles; se apaga con 0 fusibles, con el interruptor general bajado y, por supuesto,
    /// cuando vuelve la luz (3 o 4 fusibles). Es una lámpara vieja: zumba con una leve variación de brillo,
    /// pero nunca falla del todo.
    /// </summary>
    public class EmergencyLight : MonoBehaviour
    {
        [SerializeField] Light2D lamp;
        [Tooltip("Lente encendida (material sin iluminación) sobre la lámpara pintada en el fondo")]
        [SerializeField] SpriteRenderer lensOn;
        [SerializeField, Range(0f, 0.3f)] float wobble = 0.1f;

        float baseIntensity;
        bool? last;

        void Start()
        {
            if (lamp != null) baseIntensity = lamp.intensity;
        }

        void Update()
        {
            var p = PowerSystem.Instance;
            if (p == null) return;
            int fuses = p.ActiveFuses;
            bool on = p.SwitchOn && fuses >= 1 && fuses <= 2;
            if (last != on)
            {
                last = on;
                if (lamp != null) lamp.enabled = on;
                if (lensOn != null) lensOn.enabled = on;
            }
            if (!on || lamp == null) return;
            float n = Mathf.PerlinNoise(Time.time * 3.1f, 0.7f);
            lamp.intensity = baseIntensity * (1f - wobble * 0.5f + wobble * n);
            if (lensOn != null) { var c = lensOn.color; c.a = 0.85f + 0.15f * n; lensOn.color = c; }
        }
    }
}
