using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Alfredo.EditorTools
{
    /// <summary>
    /// Ambientación de las salas: decorados (sprites sp_deco_* y sprites de personajes como peluches/foto) y luces
    /// decorativas. NO cambia el sistema de iluminación: las luces nuevas se crean como las de RoomLightsBuilder
    /// (Light2D puntual, radio limitado a su sala) y se registran en LightingController.poweredLights, así que se
    /// apagan y encienden con la corriente igual que las demás. Los decorados no tienen colisionador.
    /// Posiciones en píxeles del fondo de cada sala (origen arriba a la izquierda), escala = escala de la zona × k.
    /// k: 3 en carteles e imágenes de pared (conservan su detalle), 2 en la foto y el peluche de Freddy (sprites v1),
    /// 4 en apliques, guirnaldas, candilejas y el peluche de Bongo; 1 (resolución nativa del fondo) en las luminarias de
    /// la Despensa, los pilotos rojos, los focos enjaulados y los paneles de Mantenimiento.
    /// </summary>
    static class AmbienceBuilder
    {
        const string RootName = "Ambientacion";
        const int DecoOrder = -29980;          // sobre el fondo (-30000) y la capa del escritorio, bajo muebles y personajes
        const float SpillAllowance = 6f;

        struct P
        {
            public Vector2 offset; public float angle; public bool flipX; public int sprite; public bool hidden;
        }

        static P V(float angle = 0f, bool flip = false, int sprite = -1, bool hidden = false, float ox = 0f, float oy = 0f) =>
            new P { angle = angle, flipX = flip, sprite = sprite, hidden = hidden, offset = new Vector2(ox, oy) };

        struct Deco
        {
            public string zone, name, sprite; public int frame; public float px, py, k, angle; public P[] nights;
        }

        static Deco D(string zone, string name, string sprite, float px, float py, float k, int frame = 0, float angle = 0f, params P[] nights) =>
            new Deco { zone = zone, name = name, sprite = sprite, frame = frame, px = px, py = py, k = k, angle = angle, nights = nights };

        struct Lite
        {
            public string zone, name; public float px, py, intensity, radius, inner; public Color color;
        }

        static Lite L(string zone, string name, float px, float py, Color c, float intensity, float radius, float inner = 0.4f) =>
            new Lite { zone = zone, name = name, px = px, py = py, color = c, intensity = intensity, radius = radius, inner = inner };

        static readonly Color Warm = new Color(1f, 0.82f, 0.55f);
        static readonly Color Red = new Color(1f, 0.25f, 0.2f);

        static readonly Deco[] Decos =
        {
            // ---------- Oficina ----------
            D("Oficina", "Foto grupal de la banda", "sp_deco_foto_grupal", 565, 205, 2, 0, 0,
                V(), V(), V(-3), V(-5), V(-8, sprite: 1), V(-12, sprite: 1)),
            D("Oficina", "Aplique del retrato", "sp_deco_aplique", 565, 140, 4),
            D("Oficina", "Peluche de Alfredo (litera superior)", "sp_peluche_alfredo", 262, 700, 3, 0, 0,
                V(), V(flip: true), V(25), V(-20, true, oy: 0.6f), V(90, oy: -0.3f), V(hidden: true)),
            D("Oficina", "Nota amarilla", "sp_deco_nota", 1235, 300, 3, 0, 4),
            D("Oficina", "Nota blanca", "sp_deco_nota", 1238, 350, 3, 1, -3),
            D("Oficina", "Nota rosa", "sp_deco_nota", 1232, 398, 3, 2, 6,
                V(), V(), V(-15, ox: 0.4f, oy: -0.2f), V(-15, ox: 0.4f, oy: -0.2f), V(0, sprite: 3), V(20, sprite: 3, oy: -0.5f)),
            D("Oficina", "Indicador sobre la puerta al arcade", "sp_deco_indicador_rojo", 985, 183, 1),
            D("Oficina", "Indicador sobre la puerta al comedor", "sp_deco_indicador_rojo", 2391, 183, 1),

            // ---------- Comedor ----------
            D("Comedor", "Guirnalda izquierda", "sp_deco_guirnalda", 640, 100, 4),
            D("Comedor", "Guirnalda derecha", "sp_deco_guirnalda", 2185, 100, 4),
            D("Comedor", "Globo rojo", "sp_deco_globo", 95, 215, 3, 0, -6, V(), V(), V(), V(hidden: true), V(hidden: true), V(hidden: true)),
            D("Comedor", "Globo azul", "sp_deco_globo", 135, 205, 3, 1, 2),
            D("Comedor", "Globo amarillo", "sp_deco_globo", 172, 220, 3, 2, 7, V(), V(), V(), V(), V(sprite: 3), V(sprite: 3)),
            D("Comedor", "Globo rojo (derecha)", "sp_deco_globo", 2700, 210, 3, 0, 5, V(), V(), V(sprite: 3), V(sprite: 3), V(hidden: true), V(hidden: true)),
            D("Comedor", "Dibujo infantil (Alfredo)", "sp_deco_dibujo", 1060, 185, 3, 0, -4),
            D("Comedor", "Dibujo infantil (la banda)", "sp_deco_dibujo", 1150, 180, 3, 1, 3,
                V(), V(), V(), V(sprite: 2), V(sprite: 2, angle: 9), V(sprite: 2, angle: 14)),
            D("Comedor", "Aplique izquierdo de la entrada", "sp_deco_aplique", 1200, 150, 4),
            D("Comedor", "Aplique derecho de la entrada", "sp_deco_aplique", 1560, 150, 4),

            // ---------- Escenario ----------
            D("Escenario", "Candileja 1", "sp_deco_candileja", 700, 615, 4),
            D("Escenario", "Candileja 2", "sp_deco_candileja", 1000, 615, 4),
            D("Escenario", "Candileja 3", "sp_deco_candileja", 1408, 615, 4),
            D("Escenario", "Candileja 4", "sp_deco_candileja", 1800, 615, 4),
            D("Escenario", "Candileja 5", "sp_deco_candileja", 2100, 615, 4),
            D("Escenario", "Cable del amplificador", "sp_deco_cable_escenario", 1060, 470, 3),
            D("Escenario", "Lista de canciones", "sp_deco_setlist", 1650, 520, 3, 0, -8),
            D("Escenario", "Estrella del telon (izquierda)", "sp_deco_estrella", 680, 250, 3),
            D("Escenario", "Estrella del telon (derecha)", "sp_deco_estrella", 2120, 250, 3, 0, 0,
                V(), V(), V(15), V(35, oy: -0.8f), V(70, sprite: 1, oy: -4.5f), V(hidden: true)),

            // ---------- Comedor: peluche de Rufus sentado en la mesa de arriba a la izquierda (lejos de los escondites
            // de las cabeceras). Solo decorado. ----------
            D("Comedor", "Peluche de Rufus (mesa)", "sp_peluche_rufus", 749, 546, 3, 0, 0,
                V(), V(), V(flip: true), V(15), V(-75, oy: -0.4f), V(hidden: true)),

            // ---------- Arcade ----------
            D("Arcade", "Peluche de premio (Bongo)", "sp_peluche_bongo", 560, 395, 3.5f, 0, 0,
                V(), V(), V(flip: true), V(flip: true), V(-80, oy: -0.4f), V(-80, oy: -0.4f)),
            D("Arcade", "Tira de tickets", "sp_deco_tickets", 380, 440, 3),
            D("Arcade", "Marcador de puntuaciones", "sp_deco_marcador", 1180, 105, 3),

            // ---------- Mantenimiento ----------
            D("Mantenimiento", "Foco de trabajo", "sp_deco_foco_enjaulado", 1235, 95, 1),

            // ---------- Almacén ----------
            D("Almacen", "Cartel solo personal", "sp_deco_cartel_personal", 900, 95, 3),
            D("Almacen", "Caja de merchandising", "sp_deco_caja_merch", 960, 1270, 3),
            D("Almacen", "Foco enjaulado", "sp_deco_foco_enjaulado", 2050, 110, 1),

            // ---------- Cuarto secreto ----------
            D("Cuarto secreto", "Documento en el suelo 1", "sp_deco_nota", 800, 760, 3, 1, 20),
            D("Cuarto secreto", "Documento en el suelo 2", "sp_deco_nota", 875, 800, 3, 1, -15,
                V(), V(), V(), V(), V(sprite: 3, angle: -15), V(sprite: 3, angle: -15)),

            // ---------- Cocina / Despensa / Sala clausurada (solo decorados) ----------
            D("Cocina", "Comandas antiguas", "sp_deco_comandas", 1640, 170, 3),
            // Peluche de Matilda sentado sobre la mesa de acero de la derecha (lejos del horno-escondite y de los vasos). Solo decorado.
            D("Cocina", "Peluche de Matilda (mesa)", "sp_peluche_matilda", 2050, 790, 3, 0, 0,
                V(), V(), V(flip: true), V(-15), V(70, oy: -0.4f), V(hidden: true)),
            D("Despensa", "Etiqueta de inventario", "sp_deco_cartel_inventario", 1408, 520, 3),
            // Soportes de los tubos fluorescentes pintados en el fondo (cables al techo y carcasa): sin luces nuevas.
            D("Despensa", "Soporte del tubo fluorescente (izquierda)", "sp_deco_luminaria_tubo", 748, 320, 1),
            D("Despensa", "Soporte del tubo fluorescente (derecha)", "sp_deco_luminaria_tubo", 1892, 320, 1),
            D("Despensa", "Foco de pared", "sp_deco_foco_enjaulado", 840, 50, 1),
            D("Sala clausurada", "Pancarta de cumpleanos rota", "sp_deco_banner_roto", 1100, 330, 3, 0, 0,
                V(), V(), V(), V(), V(sprite: 1), V(sprite: 1, angle: -6)),
            D("Sala clausurada", "Dibujo infantil olvidado", "sp_deco_dibujo", 520, 330, 3, 0, -3,
                V(), V(), V(8), V(8), V(14, sprite: 2), V(14, sprite: 2)),
        };

        static readonly Lite[] Lights =
        {
            L("Oficina", "Luz del retrato", 565, 180, Warm, 0.45f, 5f),
            L("Oficina", "Indicador rojo (puerta al arcade)", 985, 190, Red, 0.55f, 3.5f, 0.3f),
            L("Oficina", "Indicador rojo (puerta al comedor)", 2391, 190, Red, 0.55f, 3.5f, 0.3f),
            L("Comedor", "Aplique de la entrada (izquierda)", 1200, 160, Warm, 0.60f, 7f, 0.6f),
            L("Comedor", "Aplique de la entrada (derecha)", 1560, 160, Warm, 0.60f, 7f, 0.6f),
            L("Escenario", "Candilejas (izquierda)", 850, 600, Warm, 0.50f, 6f, 0.6f),
            L("Escenario", "Candilejas (centro)", 1408, 600, Warm, 0.50f, 6f, 0.6f),
            L("Escenario", "Candilejas (derecha)", 1950, 600, Warm, 0.50f, 6f, 0.6f),
            L("Arcade", "Marcador de puntuaciones", 1180, 110, new Color(1f, 0.4f, 0.85f), 0.50f, 4.5f, 0.3f),
            L("Mantenimiento", "Foco de trabajo", 1235, 150, Warm, 0.50f, 5f, 0.3f),      // luz localizada bajo el foco
            L("Almacen", "Foco enjaulado", 2050, 170, new Color(0.85f, 0.9f, 1f), 0.55f, 8f, 0.6f),
        };

        public static void Build(Transform mapRoot, MapData map, List<Light2D> powered)
        {
            var root = BuilderUtil.Child(RootName, mapRoot).transform;
            var rooms = new Dictionary<string, Transform>();
            Transform Room(string zone)
            {
                if (!rooms.TryGetValue(zone, out var t)) rooms[zone] = t = BuilderUtil.Child(zone, root).transform;
                return t;
            }
            int decos = 0, lights = 0;
            // Peluches en pixel art (Pixel Engine): se importan nítidos antes de que los decorados los carguen.
            foreach (var w in new[] { "alfredo", "bongo", "rufus", "matilda" }) PropSprite($"sp_peluche_{w}/sp_peluche_{w}_0");
            foreach (var d in Decos)
            {
                var z = map.zones.Find(q => q.name == d.zone);
                if (z == null) { Debug.LogWarning("[Alfredo] Ambientación: no existe la zona " + d.zone); continue; }
                var frames = BuilderUtil.Frames(d.sprite);
                if (frames.Length == 0) continue;
                var go = BuilderUtil.Child(d.name, Room(d.zone));
                go.transform.position = GameUnits.FromGm(z.x + d.px * z.sx, z.y + d.py * z.sy);
                go.transform.localScale = new Vector3(z.sx * d.k, z.sy * d.k, 1f);
                go.transform.localRotation = Quaternion.Euler(0f, 0f, d.angle);
                go.isStatic = d.nights == null || d.nights.Length == 0;
                var sr = BuilderUtil.AddSprite(go, frames[Mathf.Clamp(d.frame, 0, frames.Length - 1)]);
                sr.sortingOrder = DecoOrder;
                if (d.nights != null && d.nights.Length > 0)
                {
                    var v = go.AddComponent<DecorVariant>();
                    var so = new SerializedObject(v);
                    so.FindProperty("sr").objectReferenceValue = sr;
                    var sp = so.FindProperty("sprites"); sp.arraySize = frames.Length;
                    for (int i = 0; i < frames.Length; i++) sp.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
                    var bn = so.FindProperty("byNight"); bn.arraySize = d.nights.Length;
                    for (int i = 0; i < d.nights.Length; i++)
                    {
                        var e = bn.GetArrayElementAtIndex(i); var p = d.nights[i];
                        e.FindPropertyRelative("offset").vector2Value = p.offset;
                        e.FindPropertyRelative("angle").floatValue = p.angle == 0f && !p.hidden && p.sprite < 0 && !p.flipX && p.offset == Vector2.zero ? d.angle : p.angle;
                        e.FindPropertyRelative("flipX").boolValue = p.flipX;
                        e.FindPropertyRelative("sprite").intValue = p.sprite;
                        e.FindPropertyRelative("hidden").boolValue = p.hidden;
                    }
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
                decos++;
            }
            foreach (var d in Lights)
            {
                var z = map.zones.Find(q => q.name == d.zone);
                if (z == null) continue;
                Vector2 pos = GameUnits.FromGm(z.x + d.px * z.sx, z.y + d.py * z.sy);
                // Igual que RoomLightsBuilder: la luz no invade la habitación vecina.
                float x0 = z.x / 32f, x1 = (z.x + z.w) / 32f, yTop = -z.y / 32f, yBot = -(z.y + z.h) / 32f;
                float edge = Mathf.Min(Mathf.Min(pos.x - x0, x1 - pos.x), Mathf.Min(yTop - pos.y, pos.y - yBot));
                float radius = Mathf.Min(d.radius, edge + SpillAllowance);
                var l = GameSceneBuilder.NewLight(d.name, Room(d.zone), Light2D.LightType.Point, d.intensity, d.color);
                l.transform.position = new Vector3(pos.x, pos.y, 0f);
                l.pointLightOuterRadius = radius;
                l.pointLightInnerRadius = Mathf.Min(d.inner, radius * 0.5f);
                l.falloffIntensity = 0.6f;
                powered.Add(l);
                lights++;
            }
            Debug.Log($"[Alfredo] Ambientación: {decos} decorados y {lights} luces decorativas");
            BuildInteractiveProps(map, Room);
        }

        // ---------- Objetos con los que se puede interactuar ----------
        // Vasos de la cocina: SOLO en estos puntos fijos (px desde la esquina de la sala, en el fondo ya escalado),
        // elegidos sobre las mesadas de abajo, lejos del único escondite de la cocina (el horno) y de las puertas.
        // 'fall' = hacia dónde cae (el suelo del lado por donde se acerca el jugador), en unidades.
        static readonly (string name, float x, float y, Vector2 fall)[] GlassSpots =
        {
            ("Vaso (mesada de abajo, izquierda)", 740f, 1300f, new Vector2(0.4f, 1.7f)),
            ("Vaso (mesada de abajo, derecha)", 2090f, 1300f, new Vector2(-0.4f, 1.7f)),
        };

        static void BuildInteractiveProps(MapData map, System.Func<string, Transform> room)
        {
            // Peluche de Alfredo en la litera de la oficina: easter egg de la nariz.
            var plush = room("Oficina").Find("Peluche de Alfredo (litera superior)");
            if (plush != null)
            {
                var honk = plush.gameObject.AddComponent<PlushHonk>();
                // Si se agrega el sonido original (Audio/nariz_freddy_original.*), se usa ese; si no, el generado.
                BuilderUtil.SetRef(honk, "honk", AudioBuilder.Find("nariz_freddy_original") ?? AudioBuilder.Find("nariz_peluche"));
                BuilderUtil.SetRef(honk, "spriteRenderer", plush.GetComponent<SpriteRenderer>());
                BuilderUtil.SetValue(honk, "radius", p => p.floatValue = 4.5f);
            }
            else Debug.LogWarning("[Alfredo] No se encontró el peluche de la oficina para el easter egg");

            var kitchen = map.zones.Find(q => q.name == "Cocina");
            var cupSprite = PropSprite("sp_vaso");
            var shardSprite = PropSprite("sp_vaso_roto");
            if (kitchen == null || cupSprite == null) return;
            foreach (var s in GlassSpots)
            {
                var go = BuilderUtil.Child(s.name, room("Cocina"));
                go.transform.position = GameUnits.FromGm(kitchen.x + s.x, kitchen.y + s.y);
                var cupGo = BuilderUtil.Child("Vaso", go.transform);
                cupGo.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
                var cup = BuilderUtil.AddSprite(cupGo, cupSprite);
                cup.sortingOrder = DecoOrder + 5;
                var shardGo = BuilderUtil.Child("Vidrios", go.transform);
                shardGo.transform.localScale = new Vector3(1.2f, 1.2f, 1f);
                var shards = BuilderUtil.AddSprite(shardGo, shardSprite);
                shards.sortingOrder = DecoOrder + 4;
                shards.enabled = false;
                var glass = go.AddComponent<GlassCup>();
                BuilderUtil.SetRef(glass, "cup", cup);
                BuilderUtil.SetRef(glass, "shards", shards);
                BuilderUtil.SetRef(glass, "shatter", AudioBuilder.Find("vaso_romper"));
                BuilderUtil.SetValue(glass, "floorOffset", p => p.vector2Value = s.fall);
                BuilderUtil.SetValue(glass, "radius", p => p.floatValue = 2.8f);
            }
        }

        /// <summary>Sprite de Art/Props (pixel art propio): se importa como sprite nítido a 32 px por unidad.</summary>
        static Sprite PropSprite(string file)
        {
            string path = "Assets/_Game/Art/Props/" + file + ".png";
            AssetDatabase.ImportAsset(path);
            if (AssetImporter.GetAtPath(path) is TextureImporter imp &&
                (imp.textureType != TextureImporterType.Sprite || imp.spritePixelsPerUnit != 32f || imp.filterMode != FilterMode.Point))
            {
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = 32f;
                imp.filterMode = FilterMode.Point;
                imp.mipmapEnabled = false;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
                imp.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>
        /// Aplica (o vuelve a aplicar) la ambientación a la escena de juego abierta sin reconstruirla: borra solo el
        /// grupo "Ambientacion" anterior, lo crea de nuevo y añade sus luces a poweredLights conservando las demás.
        /// </summary>
        [MenuItem("Alfredo/6. Aplicar ambientación a la escena abierta", priority = 40)]
        public static void ApplyToOpenScene()
        {
            var scene = EditorSceneManager.GetActiveScene();
            var mapRoot = scene.GetRootGameObjects().FirstOrDefault(g => g.name == "Mapa");
            var lighting = Object.FindFirstObjectByType<LightingController>();
            if (mapRoot == null || lighting == null) { Debug.LogError("[Alfredo] Abre la escena de juego (falta Mapa o LightingController)"); return; }

            var so = new SerializedObject(lighting);
            var arr = so.FindProperty("poweredLights");
            var old = mapRoot.transform.Find(RootName);
            var oldLights = old != null ? new HashSet<Light2D>(old.GetComponentsInChildren<Light2D>(true)) : new HashSet<Light2D>();
            var keep = new List<Light2D>();
            for (int i = 0; i < arr.arraySize; i++)
            {
                var l = arr.GetArrayElementAtIndex(i).objectReferenceValue as Light2D;
                if (l != null && !oldLights.Contains(l)) keep.Add(l);
            }
            if (old != null) Object.DestroyImmediate(old.gameObject);

            var added = new List<Light2D>();
            Build(mapRoot.transform, BuilderUtil.LoadMap(), added);
            keep.AddRange(added);
            arr.arraySize = keep.Count;
            for (int i = 0; i < keep.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = keep[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"[Alfredo] Ambientación aplicada: poweredLights {keep.Count - added.Count} existentes + {added.Count} nuevas");
        }
    }
}
