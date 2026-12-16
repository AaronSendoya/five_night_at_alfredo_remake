using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Alfredo.EditorTools
{
    /// <summary>
    /// Un AudioSource por cada máquina del Arcade que se ve encendida, colocado sobre su pantalla
    /// (píxeles del fondo sp_fondo_arcade). Las máquinas rotas o apagadas no tienen sonido.
    /// </summary>
    static class ArcadeSoundsBuilder
    {
        const string AudioDir = "Assets/_Game/Audio/Arcade/";

        static readonly (string name, float px, float py, string clip)[] Machines =
        {
            ("Maquina 1 (verde)",           994,  330, "arcade_jingle"),
            ("Maquina 2 (estatica)",       1177,  330, "arcade_estatica"),
            ("Maquina 3 (azul)",           1646,  330, "arcade_disparos"),
            ("Maquina 4 (la que se juega)", 1800,  330, "arcade_monedas"),
            ("Maquina 5 (puntos)",         2372,  330, "arcade_rebote"),
            ("Maquina lateral izquierda",   154,  860, "arcade_carreras"),
            ("Maquina lateral derecha",    2673,  590, "arcade_melodia"),
            ("Gabinete inferior (cian)",   1795, 1160, "arcade_marcha"),
            ("Gabinete inferior (magenta)", 2019, 1160, "arcade_powerup"),
            ("Gabinete inferior izquierdo 1", 555, 1160, "arcade_zumbido"),
            ("Gabinete inferior izquierdo 2", 795, 1160, "arcade_interferencia"),
            ("Gabinete inferior izquierdo 3", 1025, 1160, "arcade_ventilacion"),
        };

        public static void Build(Transform parent, MapData map)
        {
            var z = map.zones.Find(q => q.name == "Arcade");
            if (z == null) { Debug.LogError("[Alfredo] Sonidos del arcade: falta la zona Arcade"); return; }
            var root = BuilderUtil.Child("Sonidos del arcade", parent);
            var sources = new List<AudioSource>();
            foreach (var m in Machines)
            {
                var clip = AssetDatabase.LoadAssetAtPath<AudioClip>(AudioDir + m.clip + ".wav");
                if (clip == null) { Debug.LogWarning("[Alfredo] Falta " + AudioDir + m.clip + ".wav"); continue; }
                var go = BuilderUtil.Child(m.name, root.transform);
                go.transform.position = (Vector3)GameUnits.FromGm(z.x + m.px * z.sx, z.y + m.py * z.sy);
                var s = go.AddComponent<AudioSource>();
                s.clip = clip;
                s.loop = true;
                s.playOnAwake = false;
                s.spatialBlend = 0f;
                s.volume = 0f;
                sources.Add(s);
            }
            var amb = root.AddComponent<ArcadeAmbience>();
            BuilderUtil.SetRefs(amb, "machines", sources.ToArray());
        }
    }
}
