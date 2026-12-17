using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Alfredo.EditorTools
{
    /// <summary>
    /// Luces reales (estables) puestas sobre cada fuente de luz dibujada en los fondos de las habitaciones:
    /// monitores, lámparas, neones, pantallas, brasas. Las posiciones están en píxeles del fondo original
    /// (2816 de ancho, origen arriba a la izquierda), así que se convierten con la misma regla con la que
    /// el constructor coloca cada fondo. Todas se apagan con el sistema eléctrico (poweredLights).
    /// Las pantallas de la oficina van aparte (screens): siguen a las cámaras, que funcionan con 2 fusibles.
    /// La Sala clausurada no lleva luces propias: se explora con la linterna. El Cuarto secreto tiene la bombilla
    /// colgante y dos apliques de pared añadidos a su fondo.
    /// Los focos del escenario ya existen (obj_luz_disco) y las pantallas del arcade que se juega también.
    /// </summary>
    static class RoomLightsBuilder
    {
        /// <summary>Hasta dónde se deja que una luz se salga de su habitación (unidades): el vacío entre salas.</summary>
        const float SpillAllowance = 6f;

        struct Def
        {
            public string zone, name;
            public float px, py;
            public Color color;
            public float intensity, radius, inner;
            public bool screen;   // pantalla de la oficina: depende de las cámaras, no de la luz
        }

        static Def L(string zone, string name, float px, float py, Color color, float intensity, float radius, float inner = 0.6f) =>
            new Def { zone = zone, name = name, px = px, py = py, color = color, intensity = intensity, radius = radius, inner = inner };

        static Def Scr(string name, float px, float py, Color color, float intensity, float radius)
        {
            var d = L("Oficina", name, px, py, color, intensity, radius, 0.5f);
            d.screen = true;
            return d;
        }

        static readonly Color Monitor = new Color(0.65f, 0.82f, 1f);
        static readonly Color Warm = new Color(1f, 0.85f, 0.55f);
        static readonly Color Fluor = new Color(0.85f, 0.96f, 1f);

        static readonly Def[] Defs =
        {
            // ---------------- Oficina ----------------
            // Las 6 pantallas encendidas del escritorio (se apagan con las cámaras: OfficeScreens).
            Scr("Pantalla 1 (estatica)",       1545, 498, new Color(0.75f, 0.82f, 0.95f), 0.80f, 8f),
            Scr("Pantalla 2 (estatica arriba)", 1688, 371, new Color(0.75f, 0.82f, 0.95f), 0.65f, 7f),
            Scr("Pantalla 3 (azul)",           1690, 494, new Color(0.60f, 0.80f, 1f),    0.80f, 8f),
            Scr("Pantalla 4 (grafico)",        1820, 412, new Color(0.60f, 0.88f, 0.95f), 0.60f, 6f),
            Scr("Pantalla 5 (barras de color)", 1821, 516, new Color(0.95f, 0.85f, 0.95f), 0.70f, 7f),
            Scr("Pantalla 6 (inclinada)",      1932, 536, new Color(0.50f, 0.70f, 1f),    0.85f, 9f),
            L("Oficina", "Lampara de escritorio",   1881, 600, new Color(1f, 0.82f, 0.5f),    1.10f, 13f, 1.0f),
            L("Oficina", "LED de pared",            1177, 352, new Color(0.4f, 1f, 0.5f),     0.50f, 4.5f, 0.3f),

            // ---------------- Cocina ----------------
            L("Cocina", "Lampara colgante izquierda", 760, 200,  Fluor,                          1.00f, 12f, 1.5f),
            L("Cocina", "Lampara colgante derecha",  2090, 200,  Fluor,                          1.00f, 12f, 1.5f),
            L("Cocina", "Horno de lena (brasas)",    1892, 500,  new Color(1f, 0.5f, 0.18f),     1.00f,  9f, 0.8f),
            L("Cocina", "Hornillas",                 1000, 860,  new Color(0.45f, 0.65f, 1f),    0.60f,  6f, 0.5f),
            L("Cocina", "Congelador",                2445, 420,  new Color(0.7f, 0.9f, 1f),      0.50f,  7f, 0.5f),

            // ---------------- Despensa ----------------
            L("Despensa", "Tubo fluorescente",       1892, 600,  new Color(0.74f, 0.9f, 0.92f),  0.90f, 10f, 0.6f),   // localizada bajo la luminaria
            L("Despensa", "Tubo fluorescente (mesa izquierda)", 750, 600, new Color(0.74f, 0.9f, 0.92f), 0.90f, 10f, 0.6f),
            L("Despensa", "Foco de pared (nuevo)",    840, 170,  Warm,                           0.80f, 11f, 1.0f),

            // ---------------- Comedor ----------------
            L("Comedor", "Lampara colgante (mesas izquierda)", 781, 760,  new Color(1f, 0.85f, 0.6f), 0.75f, 16f, 2f),
            L("Comedor", "Lampara colgante (mesas derecha)",  1969, 760,  new Color(1f, 0.85f, 0.6f), 0.75f, 16f, 2f),
            L("Comedor", "Aplique cartel 1",          341, 260,  new Color(1f, 0.78f, 0.5f),     0.70f,  8f, 0.8f),
            L("Comedor", "Aplique cartel 2",          946, 260,  new Color(1f, 0.78f, 0.5f),     0.70f,  8f, 0.8f),
            L("Comedor", "Aplique cartel 3",         1914, 260,  new Color(1f, 0.78f, 0.5f),     0.70f,  8f, 0.8f),
            L("Comedor", "Aplique cartel 4",         2464, 260,  new Color(1f, 0.78f, 0.5f),     0.70f,  8f, 0.8f),

            // ---------------- Escenario (los 4 focos ya son obj_luz_disco) ----------------
            L("Escenario", "Luz del escenario",      1408, 330,  new Color(1f, 0.8f, 0.55f),     0.80f, 18f, 3f),

            // ---------------- Arcade (neones y tubos movidos ~5 unidades hacia el piso para no invadir la sala vecina) ----------------
            L("Arcade", "Tubo del mostrador",         308, 170,  new Color(1f, 0.95f, 0.7f),     1.10f, 11f, 1f),
            L("Arcade", "Neon PRIZE",                 957, 170,  new Color(1f, 0.35f, 0.65f),    1.30f, 12f, 1f),
            L("Arcade", "Tubo cian",                 1800, 170,  new Color(0.4f, 0.95f, 1f),     1.20f, 12f, 1f),
            L("Arcade", "Neon derecho",              2290, 170,  new Color(1f, 0.4f, 0.95f),     1.30f, 12f, 1f),
            L("Arcade", "Pantalla maquina 1",         994, 330,  new Color(0.5f, 1f, 0.6f),      1.20f,  9f, 0.8f),
            L("Arcade", "Pantalla maquina 2",        1177, 330,  new Color(0.9f, 0.95f, 1f),     1.20f,  9f, 0.8f),
            L("Arcade", "Pantalla maquina 3",        1646, 330,  new Color(0.75f, 0.7f, 1f),     1.20f,  9f, 0.8f),
            L("Arcade", "Pantalla maquina 5",        2372, 330,  new Color(0.95f, 0.95f, 1f),    1.10f,  9f, 0.8f),
            L("Arcade", "Maquina izquierda",          154, 860,  new Color(0.5f, 1f, 0.6f),      1.00f,  8f, 0.8f),
            // Gabinetes de abajo a la derecha: panel superior iluminado en el fondo (cian y magenta).
            L("Arcade", "Gabinete inferior (cian)",  1795, 1200, new Color(0.45f, 0.9f, 1f),  1.40f, 11f, 1f),
            L("Arcade", "Gabinete inferior (magenta)", 2019, 1200, new Color(1f, 0.45f, 0.85f), 1.40f, 11f, 1f),
            // Los tres gabinetes de abajo a la izquierda: misma luz que los de la derecha, cada uno con su color.
            L("Arcade", "Gabinete inferior izquierdo 1 (verde)", 555, 1200, new Color(0.45f, 1f, 0.6f),  1.40f, 11f, 1f),
            L("Arcade", "Gabinete inferior izquierdo 2 (ambar)", 795, 1200, new Color(1f, 0.72f, 0.35f), 1.40f, 11f, 1f),
            L("Arcade", "Gabinete inferior izquierdo 3 (violeta)", 1025, 1200, new Color(0.62f, 0.55f, 1f), 1.40f, 11f, 1f),
            // Cadenas de focos LED pixel art en las esquinas inferiores (pintadas en el fondo).
            L("Arcade", "LED esquina izquierda (cian)",   260, 1330, new Color(0.35f, 0.92f, 1f),  1.40f, 14f, 1.5f),
            L("Arcade", "LED esquina derecha (magenta)", 2556, 1330, new Color(1f, 0.35f, 0.86f), 1.40f, 14f, 1.5f),
            L("Arcade", "Maquina derecha",           2673, 590,  new Color(1f, 0.75f, 0.4f),     1.00f,  8f, 0.8f),

            // ---------------- Almacén ----------------
            L("Almacen", "Bombilla colgante",        1408, 300,  new Color(1f, 0.85f, 0.5f),     1.10f, 15f, 1.5f),
            // Apliques de pared añadidos al fondo (300,130) y (2446,140): la luz cae al piso delante de ellos.
            L("Almacen", "Aplique de pared izquierdo",  420, 420, new Color(1f, 0.84f, 0.55f),   2.00f, 20f, 2.5f),
            L("Almacen", "Aplique de pared derecho",   2380, 430, new Color(1f, 0.84f, 0.55f),   2.00f, 20f, 2.5f),
            L("Almacen", "Monitor viejo",             568, 1250, new Color(0.5f, 0.85f, 1f),     0.50f,  5f, 0.4f),

            // ---------------- Cuarto secreto (bombilla añadida al fondo en x 1690; la luz cae al piso bajo ella) ----------------
            L("Cuarto secreto", "Bombilla colgante", 1690, 330, new Color(1f, 0.85f, 0.5f), 1.50f, 16f, 2f),
            // Apliques de pared añadidos al fondo (295,150) y (2401,100).
            L("Cuarto secreto", "Aplique de pared izquierdo",  420, 440, new Color(1f, 0.84f, 0.55f), 2.00f, 20f, 2.5f),
            L("Cuarto secreto", "Aplique de pared derecho",   2380, 400, new Color(1f, 0.84f, 0.55f), 2.00f, 20f, 2.5f),

            // ---------------- Entrada (bombillas de pared del fondo en (872,160) y (2302,156); la de (2196,430) está fundida) ----------------
            L("Entrada", "Bombilla de pared izquierda", 872, 330, new Color(1f, 0.80f, 0.50f), 1.30f, 15f, 1.8f),
            L("Entrada", "Bombilla de pared derecha",  2302, 330, new Color(1f, 0.80f, 0.50f), 1.10f, 14f, 1.6f),

            // ---------------- Mantenimiento ----------------
            L("Mantenimiento", "Foco de pared (nuevo)", 1232, 300, new Color(1f, 0.85f, 0.55f),  0.90f, 14f, 1.2f),
            // Apliques de pared añadidos al fondo (300,150) y (2280,150).
            L("Mantenimiento", "Aplique de pared izquierdo",  420, 440, new Color(1f, 0.84f, 0.55f), 2.00f, 20f, 2.5f),
            L("Mantenimiento", "Aplique de pared derecho",   2300, 440, new Color(1f, 0.84f, 0.55f), 2.00f, 20f, 2.5f),
            L("Mantenimiento", "LED del interruptor general",  616, 470, new Color(0.3f, 1f, 0.4f), 0.50f,  4f, 0.3f),
            L("Mantenimiento", "Chispa de cable 1",     473, 300,  new Color(1f, 0.55f, 0.2f),   0.50f,  3.5f, 0.3f),
            L("Mantenimiento", "Chispa de cable 2",    1952, 330,  new Color(1f, 0.55f, 0.2f),   0.50f,  3.5f, 0.3f),
            L("Mantenimiento", "Chispa de cable 3",    2190, 225,  new Color(1f, 0.55f, 0.2f),   0.50f,  3.5f, 0.3f),
        };

        public static void Build(Transform parent, MapData map, List<Light2D> powered, List<Light2D> screens)
        {
            var roomRoots = new Dictionary<string, Transform>();
            int created = 0;
            foreach (var d in Defs)
            {
                var z = map.zones.Find(q => q.name == d.zone);
                if (z == null) { Debug.LogWarning("[Alfredo] Luces: no existe la zona " + d.zone); continue; }
                if (!roomRoots.TryGetValue(d.zone, out var root))
                {
                    root = BuilderUtil.Child("Luces de " + d.zone, parent).transform;
                    roomRoots[d.zone] = root;
                }
                // Píxel del fondo -> unidades: igual que la colocación del fondo (origen en la esquina de la zona).
                Vector2 pos = GameUnits.FromGm(z.x + d.px * z.sx, z.y + d.py * z.sy);
                // La luz no debe invadir la habitación vecina: se limita al vacío que hay entre salas.
                float x0 = z.x / 32f, x1 = (z.x + z.w) / 32f, yTop = -z.y / 32f, yBot = -(z.y + z.h) / 32f;
                float edge = Mathf.Min(Mathf.Min(pos.x - x0, x1 - pos.x), Mathf.Min(yTop - pos.y, pos.y - yBot));
                float radius = Mathf.Min(d.radius, edge + SpillAllowance);
                if (radius < d.radius - 0.01f)
                    Debug.Log($"[Alfredo] Luz '{d.name}' ({d.zone}): radio {d.radius:0.#} limitado a {radius:0.#} (a {edge:0.#} del borde)");

                var l = GameSceneBuilder.NewLight(d.name, root, Light2D.LightType.Point, d.intensity, d.color);
                l.transform.position = new Vector3(pos.x, pos.y, 0f);
                l.pointLightOuterRadius = radius;
                l.pointLightInnerRadius = Mathf.Min(d.inner, radius * 0.5f);
                l.falloffIntensity = 0.6f;
                (d.screen ? screens : powered).Add(l);
                created++;
            }
            Debug.Log($"[Alfredo] Luces de sala creadas: {created}");
        }
    }
}
