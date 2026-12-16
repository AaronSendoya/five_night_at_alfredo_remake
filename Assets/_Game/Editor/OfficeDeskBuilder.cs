using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Alfredo.EditorTools
{
    /// <summary>
    /// Escritorio de la oficina: capa de pantallas apagadas (sp_pantallas_apagadas) con las luces de cada
    /// pantalla, y el miniventilador animado (sp_ventilador_escritorio, 4 cuadros) con su sonido.
    /// Las posiciones están en píxeles del fondo sp_fondo_camaras y se convierten con la misma escala de la zona.
    /// </summary>
    static class OfficeDeskBuilder
    {
        // Rectángulo de la capa de pantallas en el fondo (488 x 258 px).
        const float ScreensX = 1486f, ScreensY = 336f, ScreensW = 488f, ScreensH = 258f;
        // Ventilador: 96 x 120 px, donde estaba la pila de hojas.
        const float FanX = 1352f, FanY = 468f, FanW = 96f, FanH = 120f;
        const int DeskOrder = -29990;   // justo sobre el fondo y bajo todo lo demás

        public static void Build(Transform parent, MapData map, List<Light2D> screenLights)
        {
            var z = map.zones.Find(q => q.name == "Oficina");
            if (z == null) { Debug.LogError("[Alfredo] Escritorio: falta la zona Oficina"); return; }
            Vector3 At(float px, float py) => (Vector3)GameUnits.FromGm(z.x + px * z.sx, z.y + py * z.sy);
            var scale = new Vector3(z.sx, z.sy, 1f);

            var off = BuilderUtil.Child("Pantallas del escritorio", parent);
            off.transform.position = At(ScreensX + ScreensW * 0.5f, ScreensY + ScreensH * 0.5f);
            off.transform.localScale = scale;
            var osr = BuilderUtil.AddSprite(off, BuilderUtil.First("sp_pantallas_apagadas"));
            osr.sortingOrder = DeskOrder;
            osr.enabled = false;
            var screens = off.AddComponent<OfficeScreens>();
            BuilderUtil.SetRef(screens, "offOverlay", osr);
            BuilderUtil.SetRefs(screens, "screenLights", screenLights.ToArray());
            // Imagen en vivo de seis habitaciones en las pantallas (cámaras propias, una por fotograma).
            var feeds = off.AddComponent<OfficeMonitorFeeds>();
            BuilderUtil.SetRef(feeds, "overlay", osr);
            var feedShader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Game/Shaders/MonitorFeed.shader");
            if (feedShader == null) Debug.LogWarning("[Alfredo] Falta Shaders/MonitorFeed.shader");
            BuilderUtil.SetRef(feeds, "shader", feedShader);

            var fan = BuilderUtil.Child("Ventilador de escritorio", parent);
            fan.transform.position = At(FanX + FanW * 0.5f, FanY + FanH * 0.5f);
            fan.transform.localScale = scale;
            var frames = BuilderUtil.Frames("sp_ventilador_escritorio");
            var fsr = BuilderUtil.AddSprite(fan, frames.Length > 0 ? frames[0] : null);
            fsr.sortingOrder = DeskOrder;
            var src = fan.AddComponent<AudioSource>();
            src.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/ventilador_escritorio.wav");
            if (src.clip == null) Debug.LogWarning("[Alfredo] Falta Audio/ventilador_escritorio.wav");
            src.loop = true;
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.volume = 0f;
            var df = fan.AddComponent<DeskFan>();
            BuilderUtil.SetRef(df, "sr", fsr);
            BuilderUtil.SetRefs(df, "frames", frames);
            BuilderUtil.SetRef(df, "source", src);
        }
    }
}
