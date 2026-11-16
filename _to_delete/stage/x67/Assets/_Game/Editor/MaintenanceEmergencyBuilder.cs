using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Alfredo.EditorTools
{
    /// <summary>
    /// Luz de emergencia de Mantenimiento: la lámpara está pintada (apagada) en el fondo sp_fondo_deposito,
    /// centrada en (1946, 262) px, justo encima del panel de fusibles. Aquí se añaden la lente encendida
    /// (sp_emergencia_luz, 64 x 52 px, sin iluminación) y la luz roja. No forman parte de poweredLights:
    /// las controla EmergencyLight según los fusibles y el interruptor.
    /// </summary>
    static class MaintenanceEmergencyBuilder
    {
        const float LampX = 1946f, LampY = 262f;

        public static void Build(Transform parent, MapData map)
        {
            var z = map.zones.Find(q => q.name == "Mantenimiento");
            if (z == null) { Debug.LogError("[Alfredo] Luz de emergencia: falta la zona Mantenimiento"); return; }
            Vector3 At(float px, float py) => (Vector3)GameUnits.FromGm(z.x + px * z.sx, z.y + py * z.sy);

            var root = BuilderUtil.Child("Luz de emergencia (Mantenimiento)", parent);
            root.transform.position = At(LampX, LampY);

            var lens = BuilderUtil.Child("Lente encendida", root.transform);
            lens.transform.localScale = new Vector3(z.sx, z.sy, 1f);
            var sr = BuilderUtil.AddSprite(lens, BuilderUtil.First("sp_emergencia_luz"), false);
            sr.sortingOrder = -29980;
            sr.enabled = false;

            // Luz alta y roja, por debajo de la lámpara para bañar el panel y el piso de delante. Radio 15 con el
            // centro a 15 unidades del borde superior: no se cuela en el Comedor, que está justo encima.
            var l = GameSceneBuilder.NewLight("Luz roja de emergencia", root.transform, Light2D.LightType.Point, 2.4f, new Color(1f, 0.13f, 0.08f));
            l.transform.position = At(LampX, LampY + 200f);
            l.pointLightOuterRadius = 15f;
            l.pointLightInnerRadius = 1.5f;
            l.falloffIntensity = 0.55f;
            l.enabled = false;

            var em = root.AddComponent<EmergencyLight>();
            BuilderUtil.SetRef(em, "lamp", l);
            BuilderUtil.SetRef(em, "lensOn", sr);
        }
    }
}
