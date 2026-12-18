using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Alfredo.EditorTools
{
    /// <summary>
    /// Huecos de puerta con la sala del otro lado en vivo (DoorPortals).
    ///
    /// Cada entrada mide, en px del mapa original (origen arriba a la izquierda, como map.json):
    /// - el hueco oscuro pintado en el fondo de esta sala (medido sobre el dibujo),
    /// - su umbral: el borde del hueco que toca el marco de esta sala,
    /// - el umbral de la puerta de enfrente en la otra sala: el borde de su suelo junto a esa puerta.
    /// `view` es la franja de la otra sala del mismo tamaño que el hueco, colocada de modo que los dos umbrales
    /// coinciden. DoorPortals mira la otra sala desde el umbral de enfrente (origin), con escala hacia el fondo y la
    /// pared del fondo (WallBandGm, tomada de la imagen de fondo de esa sala) en las puertas de arriba.
    /// El hueco incluye el suelo oscuro del marco hasta donde empieza el suelo de la sala (en la oficina, el pie de la
    /// cortina), para que no quede una franja negra entre la imagen y la sala.
    /// Casi todas las puertas de abajo no tienen hueco dibujado (el suelo sigue hasta el borde de la sala), así que no
    /// llevan imagen; las dos que sí lo tienen (Cuarto secreto y Sala clausurada) miran hacia el sur.
    /// </summary>
    public static class DoorPortalBuilder
    {
        struct Entry
        {
            public string name, viewZone;
            public Rect holeGm;          // xMin, yMin, ancho, alto (px del mapa, y hacia abajo)
            public Vector2 thresholdGm, otherThresholdGm, farDir;
            public Vector2 holeUp;       // hacia dónde queda lo lejano en el hueco, en pantalla (por defecto, farDir)
            public Vector2? warpGm;      // paso de map.json de esta puerta (null: siempre abierta)
            public int door;             // 0 = sin cortina, 1 = oficina-arcade, 2 = oficina-comedor
        }

        static Entry E(string name, float x0, float y0, float x1, float y1, Vector2 threshold, string viewZone, Vector2 other, Vector2 far, Vector2? warp, int door = 0, Vector2? holeUp = null) =>
            new Entry { name = name, holeGm = Rect.MinMaxRect(x0, y0, x1, y1), thresholdGm = threshold, viewZone = viewZone, otherThresholdGm = other, farDir = far, warpGm = warp, door = door, holeUp = holeUp ?? far };

        static readonly Vector2 Up = Vector2.up, Down = Vector2.down, Left = Vector2.left, Right = Vector2.right;

        static readonly Entry[] Entries =
        {
            // Puertas de arriba: el umbral es el borde inferior del hueco; enfrente, el borde inferior de la otra sala.
            E("Oficina - Arcade",            818f,  144f, 1060f,  524f, new Vector2( 939f,  524f), "Arcade",          new Vector2(1408f, 3200f), Up, new Vector2( 800f,  416f), 1),
            E("Oficina - Comedor",          2350f,  144f, 2592f,  524f, new Vector2(2471f,  524f), "Comedor",         new Vector2(4479f, 1504f), Up, new Vector2(2336f,  416f), 2),
            E("Comedor - Mantenimiento",    4344f,   20f, 4618f,  300f, new Vector2(4481f,  300f), "Mantenimiento",   new Vector2(4480f, 3200f), Up, new Vector2(4352f,   96f)),
            E("Escenario - Cocina",           92f, 3638f,  360f, 3974f, new Vector2( 233f, 3974f), "Cocina",          new Vector2(1408f, 6592f), Up, new Vector2(  96f, 3770.5532f)),
            E("Escenario - Almacen",        2444f, 3638f, 2730f, 3974f, new Vector2(2593f, 3974f), "Almacen",         new Vector2(4384f, 4896f), Up, new Vector2(2464f, 3770.2766f)),
            E("Telon - Cuarto secreto",     1354f, 3334f, 1464f, 3645f, new Vector2(1409f, 3645f), "Cuarto secreto",  new Vector2(4402f, 6561f), Up, new Vector2(1321f, 3552f)),
            E("Arcade - Escenario",         1278f, 1742f, 1536f, 2072f, new Vector2(1407f, 2072f), "Escenario",       new Vector2(1408f, 4832f), Up, new Vector2(1280f, 1856f)),
            E("Cocina - Despensa",          1286f, 5098f, 1525f, 5456f, new Vector2(1410f, 5456f), "Despensa",        new Vector2(1408f, 8256f), Up, new Vector2(1312f, 5421f)),
            // Noche 5: hueco del dibujo de la puerta abierta (sp_puerta_abierta_secreto); antes, el paso está apagado.
            E("Cuarto secreto - Sala clausurada", 4267f, 5096f, 4551f, 5416f, new Vector2(4406f, 5416f), "Sala clausurada", new Vector2(4384f, 8256f), Up, new Vector2(4263f, 5265f)),
            // Puertas laterales: el umbral es el borde del hueco junto al marco; enfrente, el borde del suelo junto a la otra puerta.
            E("Entrada - Escenario",        2727f, 9608f, 2841f, 9756f, new Vector2(2727f, 9682f), "Escenario",       new Vector2(  88f, 4476f), Right, new Vector2(2717.395f, 9608f)),
            E("Escenario - Entrada",         -80f, 4384f,   88f, 4568f, new Vector2(  88f, 4476f), "Entrada",         new Vector2(2727f, 9682f), Left,  new Vector2(   0f, 4384f)),
            E("Comedor - Escenario",        2990f, 1170f, 3063f, 1330f, new Vector2(3063f, 1250f), "Escenario",       new Vector2(2782f, 4470f), Left,  null),
            E("Escenario - Comedor",        2830f, 4380f, 2880f, 4560f, new Vector2(2830f, 4470f), "Comedor",         new Vector2(3123f, 1250f), Right, null),
            // Puertas de abajo dibujadas como vano oscuro con marco: se mira la otra sala hacia el sur desde su puerta
            // de arriba (la cámara mira hacia abajo en el mundo), pero lo lejano queda arriba en el hueco, como en un cuadro.
            E("Cuarto secreto - Telon",     4267f, 6442f, 4537f, 6560f, new Vector2(4402f, 6560f), "Escenario",       new Vector2(1409f, 3588f), Down, new Vector2(4272f, 6529f), 0, Up),
            // Noche 5: la cinta de la sala clausurada; antes, el paso está apagado.
            E("Sala clausurada - Cuarto secreto", 4252f, 8214f, 4516f, 8256f, new Vector2(4384f, 8256f), "Cuarto secreto", new Vector2(4406f, 5398f), Down, new Vector2(4252f, 8224f), 0, Up),
        };

        // Pared del fondo de cada sala, vista de frente por las puertas de arriba: px del mapa desde el borde superior
        // de la sala hasta donde empieza el suelo (medido sobre cada fondo; las máquinas y estanterías apoyadas en la
        // pared van dentro de esa franja).
        static readonly Dictionary<string, float> WallBandGm = new Dictionary<string, float>
        {
            { "Arcade", 350f }, { "Comedor", 260f }, { "Mantenimiento", 340f }, { "Cocina", 300f }, { "Almacen", 320f },
            { "Cuarto secreto", 330f }, { "Escenario", 300f }, { "Despensa", 440f }, { "Sala clausurada", 480f },
        };

        public static DoorPortals Build(Transform parent, Dictionary<Vector2, Warp> warpByGm, OfficeDoor arcadeDoor, OfficeDoor diningDoor)
        {
            var go = BuilderUtil.Child("Huecos de puerta en vivo", parent);
            var portals = go.AddComponent<DoorPortals>();
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Game/Shaders/DoorPortal.shader");
            if (shader == null) Debug.LogWarning("[Alfredo] Falta Shaders/DoorPortal.shader");
            BuilderUtil.SetRef(portals, "shader", shader);

            BuilderUtil.SetValue(portals, "portals", list =>
            {
                list.arraySize = Entries.Length;
                for (int i = 0; i < Entries.Length; i++)
                {
                    var e = Entries[i];
                    var shift = e.otherThresholdGm - e.thresholdGm;
                    var viewGm = new Rect(e.holeGm.position + shift, e.holeGm.size);
                    var el = list.GetArrayElementAtIndex(i);
                    el.FindPropertyRelative("name").stringValue = e.name;
                    el.FindPropertyRelative("hole").rectValue = ToWorld(e.holeGm);
                    el.FindPropertyRelative("view").rectValue = ToWorld(viewGm);
                    el.FindPropertyRelative("viewZone").stringValue = e.viewZone;
                    el.FindPropertyRelative("farDir").vector2Value = e.farDir;
                    el.FindPropertyRelative("holeUp").vector2Value = e.holeUp;
                    el.FindPropertyRelative("origin").vector2Value = new Vector2(e.otherThresholdGm.x / 32f, -e.otherThresholdGm.y / 32f);
                    el.FindPropertyRelative("wallBand").floatValue = e.farDir == Up && WallBandGm.TryGetValue(e.viewZone, out var band) ? band / 32f : 0f;
                    Warp warp = null;
                    if (e.warpGm.HasValue && !TryWarp(warpByGm, e.warpGm.Value, out warp))
                        Debug.LogWarning($"[Alfredo] Hueco {e.name}: no se encontró el paso en {e.warpGm.Value}");
                    el.FindPropertyRelative("warp").objectReferenceValue = warp;
                    el.FindPropertyRelative("door").objectReferenceValue = e.door == 1 ? arcadeDoor : e.door == 2 ? diningDoor : null;
                    // Imagen de fondo de la sala vecina: de ella sale la pared del fondo que se ve por las puertas de arriba.
                    var bg = parent.Find("Zonas/Zona " + e.viewZone);
                    el.FindPropertyRelative("wallSource").objectReferenceValue = bg != null ? bg.GetComponent<SpriteRenderer>() : null;
                    if (bg == null) Debug.LogWarning($"[Alfredo] Hueco {e.name}: no se encontró el fondo de {e.viewZone}");
                }
            });
            return portals;
        }

        /// <summary>px del mapa (y hacia abajo) a unidades del mundo (y hacia arriba).</summary>
        static Rect ToWorld(Rect gm) => new Rect(gm.xMin / 32f, -gm.yMax / 32f, gm.width / 32f, gm.height / 32f);

        static bool TryWarp(Dictionary<Vector2, Warp> warpByGm, Vector2 gm, out Warp warp)
        {
            warp = null;
            float best = 2f;
            foreach (var kv in warpByGm)
            {
                float d = Vector2.Distance(kv.Key, gm);
                if (d < best) { best = d; warp = kv.Value; }
            }
            return warp != null;
        }
    }
}
