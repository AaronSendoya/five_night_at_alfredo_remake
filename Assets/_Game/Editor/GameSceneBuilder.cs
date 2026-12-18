using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Alfredo.EditorTools
{
    /// <summary>Arma la escena de juego a partir de los datos del mapa original (rm_oficina_camaras).</summary>
    public static class GameSceneBuilder
    {
        public const string ScenePath = "Assets/_Game/Scenes/Game.unity";

        static Dictionary<string, SpriteMeta> meta;

        // Escalas de los personajes. El jugador (sprite de 52 px) mide unos 215 px del mapa y los animatrónicos
        // (sprites de 47-48 px) unos 230 px: siempre algo más grandes que él, en proporción con los muebles.
        const float PlayerScale = 4.3f;
        // Área mínima (unidades²) de un bloque de colisión para proyectar sombra de la linterna.
        const float WallShadowMinArea = 4f;
        const float ObstacleShadowMinArea = 9f;
        const float AnimatronicScale = 4.9f;
        const float ShadowScale = 7.6f;
        const float PlayerFootWidth = 1.8f, PlayerFootHeight = 0.9f;
        static Vector2 Gm(float x, float y) => GameUnits.FromGm(x, y);
        /// <summary>Franja negra al pie del fondo de la Oficina (filas 1436-1536 de la imagen × sy 1,1517 = 115 px del mapa).</summary>
        const float OfficeBottomVoidGm = 115.2f;

        public static void Build(NightConfig[] nights)
        {
            meta = new Dictionary<string, SpriteMeta>();
            foreach (var s in JsonUtility.FromJson<SpriteMetaList>(File.ReadAllText(BuilderUtil.GameRoot + "Data/sprites.json")).sprites) meta[s.name] = s;
            var map = BuilderUtil.LoadMap();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var white = BuilderUtil.GeneratedSprite("blanco", 4, false);

            // ---------- Cámara y luz ----------
            var camGo = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener));
            camGo.tag = "MainCamera";
            var cam = camGo.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 24f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Color.black;
            camGo.transform.position = new Vector3(0, 0, -10);
            var zoneCam = camGo.AddComponent<ZoneCamera>();
            // Postprocesado: viñeta y corrección de color siempre; visión nocturna solo en el monitor sin luz.
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            PostFxBuilder.Build(out var nightVisionVolume);

            var globalLight = NewLight("Luz global", null, Light2D.LightType.Global, 0.75f, Color.white);

            // ---------- Sistemas ----------
            var systems = new GameObject("Sistemas");
            var zones = systems.AddComponent<MapZones>();
            var nav = systems.AddComponent<NavGrid>();
            var clock = systems.AddComponent<NightClock>();
            var power = systems.AddComponent<PowerSystem>();
            var lighting = systems.AddComponent<LightingController>();
            var director = systems.AddComponent<AnimatronicDirector>();
            var spawner = systems.AddComponent<FuseSpawner>();
            var audio = systems.AddComponent<AudioManager>();
            var gm = systems.AddComponent<GameManager>();
            var debugTools = systems.AddComponent<DebugTools>();
            int blockMask = (1 << BuilderUtil.WallsLayer) | (1 << BuilderUtil.ObstaclesLayer);
            int sightMask = 1 << BuilderUtil.WallsLayer;
            BuilderUtil.SetValue(nav, "blockingLayers", p => p.intValue = blockMask);
            // La Entrada está debajo de la Despensa en el mapa: la cuadrícula llega hasta y = 9952 px.
            BuilderUtil.SetValue(nav, "heightCells", p => p.intValue = 312);
            BuilderUtil.SetRef(lighting, "globalLight", globalLight);
            BuilderUtil.SetRef(lighting, "zoneCamera", zoneCam);
            BuilderUtil.SetRef(lighting, "nightVisionVolume", nightVisionVolume);
            AudioBuilder.Configure(audio);

            // ---------- Mapa ----------
            var mapRoot = new GameObject("Mapa").transform;
            var zonesRoot = BuilderUtil.Child("Zonas", mapRoot).transform;
            var zoneList = new List<ZoneInfo>();
            foreach (var z in map.zones)
            {
                var m = meta[z.sprite];
                var go = BuilderUtil.Child("Zona " + z.name, zonesRoot);
                go.transform.position = Gm(z.x + m.ox * z.sx, z.y + m.oy * z.sy);
                go.transform.localScale = new Vector3(z.sx, z.sy, 1f);
                var sr = BuilderUtil.AddSprite(go, BuilderUtil.First(z.sprite));
                sr.sortingOrder = -30000;
                go.isStatic = true;
                // La imagen de la Oficina termina con ~100 filas negras bajo el muro inferior; como esa sala es más alta que la
                // vista, la cámara (que se limita al rectángulo de la zona) llegaba a mostrarlas. Se recorta solo ese borde.
                float trim = z.name == "Oficina" ? OfficeBottomVoidGm : 0f;
                zoneList.Add(new ZoneInfo { name = z.name, rect = new Rect(z.x / 32f, -(z.y + z.h - trim) / 32f, z.w / 32f, (z.h - trim) / 32f) });
            }
            BuilderUtil.SetValue(zones, "zones", p =>
            {
                p.arraySize = zoneList.Count;
                for (int i = 0; i < zoneList.Count; i++)
                {
                    var e = p.GetArrayElementAtIndex(i);
                    e.FindPropertyRelative("name").stringValue = zoneList[i].name;
                    e.FindPropertyRelative("rect").rectValue = zoneList[i].rect;
                }
            });

            var walls = BuilderUtil.Child("Paredes", mapRoot).transform;
            var obstacles = BuilderUtil.Child("Obstaculos", mapRoot).transform;
            var warps = BuilderUtil.Child("Pasos", mapRoot).transform;
            var hides = BuilderUtil.Child("Escondites", mapRoot).transform;
            var vents = BuilderUtil.Child("Ventilaciones", mapRoot).transform;
            var props = BuilderUtil.Child("Objetos", mapRoot).transform;
            var lights = BuilderUtil.Child("Luces", mapRoot).transform;
            var pickups = BuilderUtil.Child("Fusibles", mapRoot).transform;

            // ---------- Jugador ----------
            var playerData = map.instances.Find(i => i.obj == "obj_jugador");
            var playerGo = new GameObject("Jugador");
            playerGo.transform.position = Gm(playerData.x, playerData.y);
            var rb = playerGo.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            // Colisión en los pies (vista cenital 3/4): el cuerpo puede tapar la pared o un mueble que está
            // detrás, pero los pies nunca pisan un mueble ni la pared.
            var box = playerGo.AddComponent<BoxCollider2D>();
            box.size = new Vector2(PlayerFootWidth, PlayerFootHeight);
            box.offset = new Vector2(0f, PlayerFootHeight * 0.5f);
            playerGo.AddComponent<Inventory>();
            var playerVisual = BuilderUtil.Child("Visual", playerGo.transform);
            playerVisual.transform.localScale = new Vector3(PlayerScale, PlayerScale, 1f);
            var psr = BuilderUtil.AddSprite(playerVisual, BuilderUtil.First("sp_player_caminar_frente"));
            var panim = playerVisual.AddComponent<SpriteFrameAnimator>();
            playerGo.AddComponent<YSort>();
            var player = playerGo.AddComponent<PlayerController>();
            playerGo.AddComponent<DoorDangerSense>();
            playerGo.AddComponent<NoiseMeter>();   // ruido al correr (atrae a los animatrónicos cercanos)   // pasos apagados + borde rojo si hay alguien tras la puerta
            BuilderUtil.SetRef(player, "anim", panim);
            // Sin linterna hasta recogerla; luego, los cuadros con la linterna en la mano.
            BuilderUtil.SetDirectional(player, "sprites", BuilderUtil.Directional("sp_player", "_sinlinterna"));
            BuilderUtil.SetDirectional(player, "runSprites", new DirectionalSprites
            {
                down = BuilderUtil.Frames("sp_player_correr_frente_sinlinterna"), up = BuilderUtil.Frames("sp_player_correr_atras_sinlinterna"),
                right = BuilderUtil.Frames("sp_player_correr_derecha_sinlinterna"), left = BuilderUtil.Frames("sp_player_correr_izquierda_sinlinterna")
            });
            // Respiración en reposo (2 cuadros por dirección, generados a partir del cuadro parado).
            BuilderUtil.SetDirectional(player, "idleSprites", new DirectionalSprites
            {
                down = BuilderUtil.Frames("sp_player_reposo_frente"), up = BuilderUtil.Frames("sp_player_reposo_atras"),
                right = BuilderUtil.Frames("sp_player_reposo_derecha"), left = BuilderUtil.Frames("sp_player_reposo_izquierda")
            });
            psr.sprite = BuilderUtil.First("sp_player_caminar_frente_sinlinterna");
            var pmotion = playerVisual.AddComponent<SpriteMotion>();
            // Sin girar ni estrechar el dibujo (pixel art nítido); la linterna en la mano ya marca la dirección real.
            BuilderUtil.SetValue(pmotion, "leanDegrees", p => p.floatValue = 0f);
            BuilderUtil.SetValue(pmotion, "turnSquash", p => p.floatValue = 0f);
            BuilderUtil.SetRef(player, "motion", pmotion);
            BuilderUtil.SetRefs(player, "hideFrames", BuilderUtil.Frames("sp_player_esconderse_sinlinterna"));
            // Linterna en la mano: objeto aparte que gira 360° y se coloca en el puño de cada cuadro.
            var heldGo = BuilderUtil.Child("Linterna en la mano", playerVisual.transform);
            var heldSr = BuilderUtil.AddSprite(heldGo, BuilderUtil.First("sp_linterna_mano"));
            var held = playerVisual.AddComponent<HeldFlashlight>();
            BuilderUtil.SetRef(held, "body", psr);
            BuilderUtil.SetRef(held, "held", heldSr);
            BuilderUtil.SetRefs(held, "angles", BuilderUtil.Frames("sp_linterna_mano"));
            LoadHandTable(held);
            var interactor = playerGo.AddComponent<PlayerInteractor>();
            var spawn = new GameObject("Inicio del jugador").transform;
            spawn.position = playerGo.transform.position;

            var flashGo = new GameObject("Linterna");
            var flashlight = flashGo.AddComponent<Flashlight>();
            BuilderUtil.SetRef(player, "flashlight", flashlight);
            var beam = NewLight("Haz", flashGo.transform, Light2D.LightType.Point, 1.1f, new Color(1f, 0.93f, 0.78f));
            // Haz más largo y ancho; Flashlight.Illuminates usa estos mismos valores (lo que ves es lo que alumbra a Rufus).
            // Alcance visual 29 y apertura 66° (antes 38 y 52°). Flashlight.detectionRange/detectionAngle conservan
            // 38 y 52° para que la detección de Rufus no cambie.
            beam.pointLightOuterRadius = 34f;
            beam.pointLightInnerRadius = 6f;
            beam.pointLightOuterAngle = 84f;
            beam.pointLightInnerAngle = 46f;
            beam.falloffIntensity = 0.55f;
            // Centro del haz más intenso (como una linterna real: punto caliente en el medio y bordes suaves).
            var core = NewLight("Centro del haz", flashGo.transform, Light2D.LightType.Point, 1f, new Color(1f, 0.97f, 0.88f));
            core.pointLightOuterRadius = 28f;
            core.pointLightInnerRadius = 2f;
            core.pointLightOuterAngle = 36f;
            core.pointLightInnerAngle = 12f;
            core.falloffIntensity = 0.7f;
            // Rebote suave de la luz alrededor del jugador.
            var halo = NewLight("Halo", flashGo.transform, Light2D.LightType.Point, 0.6f, new Color(1f, 0.93f, 0.8f));
            halo.pointLightOuterRadius = 9f;
            halo.pointLightInnerRadius = 0.5f;
            halo.falloffIntensity = 0.8f;
            // Solo la linterna proyecta sombras (paredes y muebles grandes); las luces de sala no, por rendimiento.
            foreach (var fl in new[] { beam, core, halo }) { fl.shadowsEnabled = true; fl.shadowIntensity = 0.9f; }
            BuilderUtil.SetRef(flashlight, "core", core);
            BuilderUtil.SetRef(flashlight, "held", held);
            BuilderUtil.SetRef(flashlight, "player", player);
            BuilderUtil.SetValue(flashlight, "lightHeight", p => p.floatValue = 1.1f * PlayerScale / 3.6f);
            BuilderUtil.SetValue(flashlight, "spritePixel", p => p.floatValue = PlayerScale / 32f);
            BuilderUtil.SetRef(flashlight, "beam", beam);
            BuilderUtil.SetRef(flashlight, "halo", halo);
            BuilderUtil.SetValue(flashlight, "sightBlockers", p => p.intValue = sightMask);

            // ---------- Objetos del mapa ----------
            int hideCount = 0;
            var warpByGm = new Dictionary<Vector2, Warp>();
            FusePanel panel = null;
            var poweredLights = new List<Light2D>();
            CameraMonitor monitor = null;
            ArcadeMachine arcadeMachine = null;
            PhoneCall phone = null;
            foreach (var it in map.instances)
            {
                Vector2 at = Gm(it.x, it.y);
                switch (it.obj)
                {
                    case "obj_pared":
                    case "obj_pared_2":
                    {
                        bool wall = it.obj == "obj_pared";
                        var go = BuilderUtil.Child(wall ? "Pared" : "Obstaculo", wall ? walls : obstacles);
                        go.transform.position = at;
                        go.transform.rotation = Quaternion.Euler(0f, 0f, it.rot);
                        go.layer = wall ? BuilderUtil.WallsLayer : BuilderUtil.ObstaclesLayer;
                        go.isStatic = true;
                        var c = go.AddComponent<BoxCollider2D>();
                        c.size = new Vector2(Mathf.Abs(it.sx), Mathf.Abs(it.sy));
                        c.offset = new Vector2(it.sx * 0.5f, -it.sy * 0.5f);
                        // Sombras de la linterna: paredes y muebles grandes. Los objetos pequeños no proyectan.
                        float boxArea = Mathf.Abs(it.sx * it.sy);
                        if (boxArea >= (wall ? WallShadowMinArea : ObstacleShadowMinArea)) go.AddComponent<ShadowCaster2D>();
                        break;
                    }
                    case "obj_warp":
                    {
                        var go = BuilderUtil.Child("Paso", warps);
                        go.transform.position = at;
                        var w = go.AddComponent<Warp>();
                        float wpx = it.sx, hpx = it.sy;
                        w.area = new Rect(it.x / 32f, -(it.y / 32f + hpx), wpx, hpx);
                        // El paso del original es una franja de 1 casilla pegada al muro: con la perspectiva
                        // 3/4 el jugador ya está dentro del marco y aún no cruza. Se alarga hacia el piso
                        // (abajo en puertas superiores, arriba en las inferiores) para cruzar al pisar el umbral.
                        var wz = map.zones.Find(z => z.x <= it.x + 1f && it.x <= z.x + z.w && z.y <= it.y + 1f && it.y <= z.y + z.h);
                        // Puerta lateral (franja vertical, como la de la Entrada): se alarga hacia el piso en horizontal.
                        bool sideDoor = hpx > wpx;
                        bool topDoor = wz == null || it.y < wz.y + wz.h * 0.5f;
                        bool leftDoor = wz != null && it.x < wz.x + wz.w * 0.5f;
                        if (sideDoor) { if (leftDoor) w.area.xMax += 1.0f; else w.area.xMin -= 1.0f; }
                        else if (topDoor) w.area.yMin -= 1.0f; else w.area.yMax += 1.2f;
                        w.destination = Gm(it.tx, it.ty);
                        string arrival = it.arrival ?? "";
                        w.arrivalFacing = arrival.Contains("atras") ? Facing.Up : arrival.Contains("derecha") ? Facing.Right
                            : arrival.Contains("izquierda") ? Facing.Left : Facing.Down;
                        warpByGm[new Vector2(it.x, it.y)] = w;
                        break;
                    }
                    case "obj_escondite":
                    {
                        var go = BuilderUtil.Child("Escondite " + (++hideCount), hides);
                        go.transform.position = Gm(it.x + 16f, it.y + 16f);
                        var h = go.AddComponent<HidingSpot>();
                        string zoneName = ZoneName(zoneList, go.transform.position);
                        BuilderUtil.SetValue(h, "displayName", p => p.stringValue = "Escondite (" + zoneName + ")");
                        BuilderUtil.SetValue(h, "radius", p => p.floatValue = 3.4f);
                        break;
                    }
                    case "obj_ventilation":
                    {
                        var go = BuilderUtil.Child("Ventilacion", vents);
                        go.transform.position = at;
                        // La rejilla va en un hijo: puede temblar (Fausto viene por el ducto) sin mover la salida.
                        var grille = BuilderUtil.Child("Rejilla", go.transform);
                        var sr = BuilderUtil.AddSprite(grille, BuilderUtil.First("sp_ventilation"));
                        sr.sortingOrder = -20000;
                        var rattle = go.AddComponent<VentRattle>();
                        BuilderUtil.SetRef(rattle, "grille", grille.transform);
                        var h = go.AddComponent<HidingSpot>();
                        string zoneName = ZoneName(zoneList, at);
                        BuilderUtil.SetValue(h, "isVent", p => p.boolValue = true);
                        BuilderUtil.SetValue(h, "displayName", p => p.stringValue = zoneName);
                        BuilderUtil.SetValue(h, "airSeconds", p => p.floatValue = 5f); // 4 s del original + 1 s extra
                        BuilderUtil.SetValue(h, "cooldownSeconds", p => p.floatValue = 8f);
                        BuilderUtil.SetValue(h, "enterHoldSeconds", p => p.floatValue = 1f);
                        BuilderUtil.SetValue(h, "exitOffset", p => p.vector2Value = new Vector2(0f, -150f / 32f));
                        BuilderUtil.SetValue(h, "radius", p => p.floatValue = 4.5f);
                        break;
                    }
                    case "obj_panel_fusibles":
                    {
                        var go = BuilderUtil.Child("Panel de fusibles", props);
                        go.transform.position = Gm(it.x, it.y - 100f);
                        var body = BuilderUtil.Child("Panel", go.transform, new Vector3(0f, -100f / 32f, 0f));
                        BuilderUtil.AddSprite(body, BuilderUtil.First("sp_panel")).sortingOrder = -20000;
                        var slots = new Object[PowerSystem.FuseCount];
                        // Centro de cada ranura del dibujo del panel (sp_panel, 200x200), medido en píxeles desde su
                        // centro: las ranuras no están repartidas de forma simétrica.
                        float[] slotX = { -52.5f, -15.5f, 21.5f, 58f };
                        for (int i = 0; i < slots.Length; i++)
                        {
                            float sx = i < slotX.Length ? slotX[i] : -60f + i * 40f;
                            var f = BuilderUtil.Child("Fusible " + (i + 1), go.transform, new Vector3(sx / 32f, -1f / 32f, 0f));
                            var fsr = BuilderUtil.AddSprite(f, BuilderUtil.First("sp_fusible_1"));
                            fsr.sortingOrder = -19990;
                            f.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
                            slots[i] = fsr;
                        }
                        panel = go.AddComponent<FusePanel>();
                        BuilderUtil.SetRefs(panel, "fuseSlots", slots);
                        BuilderUtil.SetRef(panel, "fuseOk", BuilderUtil.First("sp_fusible_1"));
                        BuilderUtil.SetRef(panel, "fuseBroken", BuilderUtil.First("sp_fusible_0"));
                        BuilderUtil.SetValue(panel, "radius", p => p.floatValue = 6f);
                        BuilderUtil.SetValue(panel, "workSpotOffset", p => p.vector2Value = new Vector2(33f / 32f, -148f / 32f));
                        break;
                    }
                    case "obj_switch_general":
                    {
                        var go = BuilderUtil.Child("Interruptor general", props);
                        go.transform.position = Gm(it.x, it.y - 68f);
                        var body = BuilderUtil.Child("Sprite", go.transform, new Vector3(0f, -68f / 32f, 0f));
                        var frames = BuilderUtil.Frames("sp_interruptor");
                        var sr = BuilderUtil.AddSprite(body, frames.Length > 1 ? frames[1] : null);
                        sr.sortingOrder = -20000;
                        var sw = go.AddComponent<PowerSwitch>();
                        BuilderUtil.SetRef(sw, "spriteRenderer", sr);
                        if (frames.Length > 1) { BuilderUtil.SetRef(sw, "offSprite", frames[0]); BuilderUtil.SetRef(sw, "onSprite", frames[1]); }
                        BuilderUtil.SetValue(sw, "radius", p => p.floatValue = 3.5f);
                        break;
                    }
                    case "obj_telefono":
                    {
                        var go = BuilderUtil.Child("Telefono", props);
                        go.transform.position = at;
                        var body = BuilderUtil.Child("Sprite", go.transform);
                        body.transform.localScale = new Vector3(it.sx, it.sy, 1f);
                        BuilderUtil.AddSprite(body, BuilderUtil.First("sp_telefono")).sortingOrder = -20000;
                        phone = go.AddComponent<PhoneCall>();
                        BuilderUtil.SetRef(phone, "visual", body.transform);
                        BuilderUtil.SetValue(phone, "radius", p => p.floatValue = 14f);
                        break;
                    }
                    case "obj_pc_trigger":
                    {
                        var go = BuilderUtil.Child("Monitor de camaras", props);
                        go.transform.position = at;
                        monitor = go.AddComponent<CameraMonitor>();
                        BuilderUtil.SetRef(monitor, "zoneCamera", zoneCam);
                        BuilderUtil.SetValue(monitor, "radius", p => p.floatValue = 14f);
                        break;
                    }
                    case "obj_linterna_pickup":
                    {
                        var go = BuilderUtil.Child("Linterna (recoger)", props);
                        go.transform.position = at;
                        BuilderUtil.AddSprite(go, BuilderUtil.First("spr_linterna_item")).sortingOrder = -19000;
                        var lp = go.AddComponent<FlashlightPickup>();
                        BuilderUtil.SetRef(lp, "flashlight", flashlight);
                        BuilderUtil.SetValue(lp, "radius", p => p.floatValue = 3.4f);
                        break;
                    }
                    case "obj_arcade_trigger":
                    {
                        var go = BuilderUtil.Child("Maquina del arcade", props);
                        go.transform.position = at;
                        arcadeMachine = go.AddComponent<ArcadeMachine>();
                        BuilderUtil.SetValue(arcadeMachine, "radius", p => p.floatValue = 4.5f);
                        var glow = NewLight("Pantalla encendida", go.transform, Light2D.LightType.Point, 1.3f, new Color(0.55f, 0.75f, 1f));
                        glow.transform.localPosition = new Vector3(0f, 2.2f, 0f);
                        glow.pointLightOuterRadius = 7f;
                        glow.pointLightInnerRadius = 0.4f;
                        BuilderUtil.SetRef(arcadeMachine, "screenGlow", glow.transform);
                        break;
                    }
                    case "obj_fusible_pickup":
                        CreateFusePickup("Fusible", pickups, at);
                        break;
                    case "obj_luz_disco":
                    {
                        var l = NewLight("Foco de colores", lights, Light2D.LightType.Point, 1.2f, Color.red);
                        l.transform.position = at;
                        l.pointLightOuterRadius = 5f;
                        l.pointLightInnerRadius = 0.5f;
                        l.gameObject.AddComponent<DiscoLight>();
                        BuilderUtil.SetRef(l.GetComponent<DiscoLight>(), "light2D", l);
                        poweredLights.Add(l);
                        break;
                    }
                    case "obj_luz_mantenimiento":
                    {
                        var zone = zoneList.Find(z => z.name == "Mantenimiento");
                        var go = BuilderUtil.Child("Falla de luz (Mantenimiento)", lights);
                        go.transform.position = zone.rect.center;
                        go.transform.localScale = new Vector3(zone.rect.width, zone.rect.height, 1f);
                        var sr = BuilderUtil.AddSprite(go, white, false);
                        sr.color = new Color(0f, 0f, 0f, 0f);
                        sr.sortingOrder = 32000;
                        go.AddComponent<FlickerOverlay>();
                        break;
                    }
                }
            }
            var screenLights = new List<Light2D>();
            RoomLightsBuilder.Build(lights, map, poweredLights, screenLights);
            OfficeDeskBuilder.Build(props, map, screenLights);
            ArcadeSoundsBuilder.Build(props, map);
            MaintenanceEmergencyBuilder.Build(lights, map);
            EntranceBuilder.Build(props, lights, map);   // Sala de entrada: puerta cerrada, easter eggs y luz de luna
            FragmentBuilder.Build(props, map);           // F11-F25: recortes de periódico pegados en las paredes de cada sala
            AmbienceBuilder.Build(mapRoot, map, poweredLights);   // decorados y luces decorativas (mismo registro de luces)
            BuilderUtil.SetRefs(lighting, "poweredLights", poweredLights.ToArray());

            // ---------- Puerta de la noche 5: Cuarto secreto (arriba) <-> Sala clausurada (abajo) ----------
            var doorPatch = BuildNightFiveDoor(mapRoot, warpByGm);

            // ---------- Puertas de la oficina (cortina + placa) ----------
            var doorsRoot = BuilderUtil.Child("Puertas", mapRoot).transform;
            // Cortina: centro y ancho medidos sobre el hueco real del fondo de la oficina (px del mapa original).
            // Orientación: ambas puertas están arriba en la oficina, así que llevan a la parte de ABAJO
            // de la sala siguiente (izquierda -> Arcade, derecha -> Comedor, como en el minimapa).
            var arcadeDoor = BuildOfficeDoor("Puerta al arcade", doorsRoot, warpByGm, new Vector2(800f, 416f), new Vector2(1280f, 3168f), 941.7f, 240f, 1151.5f,
                "sp_puerta_lejos_arcade", Rect.MinMaxRect(1256f, 3160f, 1555f, 3208f));
            var diningDoor = BuildOfficeDoor("Puerta al comedor", doorsRoot, warpByGm, new Vector2(2336f, 416f), new Vector2(4354f, 1472f), 2470.5f, 240f, 2680f,
                "sp_puerta_lejos_comedor", Rect.MinMaxRect(4354f, 1417f, 4607f, 1552f));

            // ---------- Puerta nueva: Comedor <-> Escenario (sin carteles) ----------
            BuildSideDoor("Puerta Comedor-Escenario", doorsRoot, warps, new Vector2(3086f, 1250f),
                new Rect(3070f / 32f, -1330f / 32f, 65f / 32f, 160f / 32f), Gm(2700f, 4480f), Facing.Left);
            BuildSideDoor("Puerta Escenario-Comedor", doorsRoot, warps, new Vector2(2814f, 4470f),
                new Rect(2770f / 32f, -4560f / 32f, 60f / 32f, 180f / 32f), Gm(3200f, 1260f), Facing.Right);

            // ---------- Huecos de puerta con la sala del otro lado en vivo (solo visual) ----------
            DoorPortalBuilder.Build(mapRoot, warpByGm, arcadeDoor, diningDoor);

            // Plantilla de fusible para el generador (desactivada).
            var template = CreateFusePickup("Plantilla de fusible", pickups, Vector2.zero);
            template.gameObject.SetActive(false);
            BuilderUtil.SetRef(spawner, "template", template);
            BuilderUtil.SetRef(spawner, "container", pickups);

            // ---------- Animatrónicos ----------
            var animRoot = new GameObject("Animatronicos").transform;
            var brains = new List<Object>();
            brains.Add(Animatronic<BongoBrain>(map, "obj_bonnie_guitarra", "Bongo", AnimatronicId.Bongo, "sp_bonnie", "_guitarra", animRoot, sightMask, 1100f, 70f, "mov_bongo.wav"));
            var matilda = Animatronic<MatildaBrain>(map, "obj_chica", "Matilda", AnimatronicId.Matilda, "sp_chica", "", animRoot, sightMask, 1100f, 70f, "mov_matilda.wav");
            BuilderUtil.SetRef(matilda, "panel", panel);
            brains.Add(matilda);
            brains.Add(Animatronic<AlfredoBrain>(map, "obj_freddy", "Alfredo", AnimatronicId.Alfredo, "sp_freddy", "", animRoot, sightMask, 650f, 45f, "mov_alfredo.wav"));
            var rufus = Animatronic<RufusBrain>(map, "obj_foxy", "Rufus", AnimatronicId.Rufus, "sp_foxy", "", animRoot, sightMask, 1100f, 70f, "mov_rufus.wav");
            BuilderUtil.SetRef(rufus, "flashlight", flashlight);
            brains.Add(rufus);
            // Fausto: guarida en la Sala clausurada; solo se activa desde la noche 5, a la 1:00 AM (NightConfig).
            // Vista de 240° (los demás 140°): su único punto ciego es justo detrás de él.
            var fausto = Animatronic<FaustoBrain>(map, "obj_fausto", "Fausto", AnimatronicId.Fausto, "sp_springbonnie", "", animRoot, sightMask, 1100f, 120f, "mov_fausto.wav");
            BuilderUtil.SetValue(fausto, "trackSeconds", p => p.floatValue = 7f);   // conciencia: sigue tu rastro real mucho más que los demás
            BuilderUtil.SetRef(fausto, "ductLoopClip", Audio("fausto_ducto_loop"));
            // Andar a tirones y tics más seguidos: se mueve distinto a los demás.
            var faustoMotor = fausto.GetComponent<AnimatronicMotor>();
            BuilderUtil.SetValue(faustoMotor, "jerkyGait", p => p.boolValue = true);
            BuilderUtil.SetValue(faustoMotor, "twitchEvery", p => p.vector2Value = new Vector2(1f, 2.6f));
            BuilderUtil.SetRef(fausto, "ventEnterClip", Audio("fausto_ventila_entrar"));
            BuilderUtil.SetRef(fausto, "ventExitClip", Audio("fausto_ventila_salir"));
            BuilderUtil.SetRef(fausto, "ventWarnClip", Audio("fausto_ventila_aviso"));
            // Presencia: algo más grande que los demás, con brillo frío en los ojos y una sombra más ancha.
            var faustoVisual = fausto.transform.Find("Visual");
            if (faustoVisual != null)
            {
                faustoVisual.localScale = new Vector3(AnimatronicScale * 1.12f, AnimatronicScale * 1.12f, 1f);
                var fm = faustoVisual.GetComponent<SpriteMotion>();
                if (fm != null) BuilderUtil.SetValue(fm, "shadowWidth", p => p.floatValue = 2.3f);
                // La luz de los ojos de Fausto ahora la crea EyeGlow, igual que en los demás: sigue los ojos de cada cuadro.
            }
            brains.Add(fausto);
            BuilderUtil.SetRefs(director, "animatronics", brains.ToArray());

            // ---------- Shadow Alfredo (cuarto secreto, nunca se mueve) ----------
            var shadowGo = new GameObject("Shadow Alfredo");
            shadowGo.transform.SetParent(animRoot, false);
            shadowGo.transform.position = Gm(5216f, 6096f);
            var shadowVisual = BuilderUtil.Child("Visual", shadowGo.transform);
            shadowVisual.transform.localScale = new Vector3(ShadowScale, ShadowScale, 1f);
            var shadowSr = BuilderUtil.AddSprite(shadowVisual, BuilderUtil.First("sp_shadow_caminar_frente"));
            shadowGo.AddComponent<YSort>();
            var shadowEyes = NewLight("Ojos", shadowGo.transform, Light2D.LightType.Point, 0f, new Color(0.7f, 0.3f, 1f));
            shadowEyes.transform.localPosition = new Vector3(0f, 3.2f * ShadowScale / 4.2f, 0f);
            shadowEyes.pointLightOuterRadius = 4f;
            shadowEyes.pointLightInnerRadius = 0.3f;
            var shadow = shadowGo.AddComponent<ShadowFreddy>();
            BuilderUtil.SetRef(shadow, "body", shadowSr);
            BuilderUtil.SetRef(shadow, "eyes", shadowEyes);
            BuilderUtil.SetRefs(shadow, "screamers", new Object[] { BuilderUtil.UiSprite("screamer_shadow_1"), BuilderUtil.UiSprite("screamer_shadow_2"), BuilderUtil.UiSprite("screamer_shadow_3") });
            var voices = new Object[5];
            for (int i = 0; i < 5; i++) voices[i] = Audio($"voz_shadow_{i + 1}");   // frases en español (voces.md, vo.shadow.01-05)
            BuilderUtil.SetRefs(shadow, "voices", voices);
            BuilderUtil.SetValue(shadow, "lines", p =>
            {
                string[] l = { "¡Bienvenidos, amiguitos! Pasen, pasen... ¡la fiesta está por empezar!", "¡Todos cierren los ojos! Y nadie los abre hasta que yo diga...", "Uno... dos... tres... ¡Escóndanse bien, que ya voy!", "¿Y dónde se metió nuestro amiguito? ¡Un aplauso bien fuerte para que salga!", "¡Nadie se va antes de la hora! Los papás pasan por ustedes a las seis." };
                p.arraySize = l.Length;
                for (int i = 0; i < l.Length; i++) p.GetArrayElementAtIndex(i).stringValue = l[i];
            });
            BuilderUtil.SetRef(shadow, "screamSound", Audio("screamer_shadow"));

            // ---------- Interfaz ----------
            var ui = GameUiBuilder.Build(white, player, interactor, flashlight, clock, director, zoneCam);
            BuilderUtil.SetRef(monitor, "monitorPanel", ui.monitorPanel);
            BuilderUtil.SetRef(monitor, "cameraName", ui.cameraName);
            BuilderUtil.SetRef(monitor, "staticOverlay", ui.staticOverlay);
            BuilderUtil.SetRef(monitor, "signalLost", ui.signalLost);
            BuilderUtil.SetRef(monitor, "hudGroup", ui.hudGroup);
            BuilderUtil.SetRef(monitor, "recText", ui.recText);
            GameUiBuilder.WireMonitorButtons(ui, monitor);
            BuilderUtil.SetRefs(monitor, "mapHighlights", ui.mapHighlights);
            BuilderUtil.SetRef(ui.hud, "monitor", monitor);
            if (arcadeMachine != null) BuilderUtil.SetRef(arcadeMachine, "game", ui.arcade);
            BuilderUtil.SetRef(shadow, "view", ui.screamer);
            systems.AddComponent<AmbientEvents>();
            var advisor = systems.AddComponent<TipAdvisor>();
            BuilderUtil.SetRef(advisor, "player", player);
            BuilderUtil.SetRef(advisor, "flashlight", flashlight);
            BuilderUtil.SetRef(advisor, "director", director);
            WirePhoneCalls(phone);
            BuilderUtil.SetRef(phone, "subtitleText", ui.subtitleText);
            BuilderUtil.SetRef(phone, "subtitlePanel", ui.subtitlePanel);
            GameUiBuilder.WirePhone(ui, phone);

            // ---------- GameManager ----------
            // NewScene descarga los objetos en memoria: se cargan de nuevo desde disco.
            var nightAssets = new Object[nights.Length];
            for (int i = 0; i < nights.Length; i++)
                nightAssets[i] = AssetDatabase.LoadAssetAtPath<NightConfig>($"Assets/_Game/Data/Noches/Noche{i + 1}.asset");
            BuilderUtil.SetRefs(gm, "nights", nightAssets);
            BuilderUtil.SetRef(gm, "clock", clock);
            BuilderUtil.SetRef(gm, "player", player);
            BuilderUtil.SetRef(gm, "director", director);
            BuilderUtil.SetRef(gm, "power", power);
            BuilderUtil.SetRef(gm, "fuseSpawner", spawner);
            BuilderUtil.SetRef(gm, "screens", ui.screens);
            BuilderUtil.SetRef(gm, "paycheck", ui.paycheck);
            BuilderUtil.SetRef(gm, "zoneCamera", zoneCam);
            BuilderUtil.SetRef(gm, "playerSpawn", spawn);
            BuilderUtil.SetRef(gm, "night5Cinematic", BuildNight5Cinematic(cam, zoneCam, lighting, globalLight, doorPatch, fausto, player));
            BuilderUtil.SetRef(gm, "introCinematic", BuildIntroCinematic(cam, zoneCam, lighting, globalLight, player));
            BuilderUtil.SetRef(gm, "endingCinematic", BuildEndingCinematic(cam, zoneCam, lighting, globalLight, fausto, player));
            // Avisos breves de historia en el HUD (noches 4 y 5).
            var narrativeHud = new GameObject("Avisos de historia").AddComponent<NarrativeHud>();
            BuilderUtil.SetRef(narrativeHud, "player", player);
            // Sonido del susto en capas: golpe grave + chillido mecánico (generados en Audio/).
            BuilderUtil.SetRef(gm, "impactClip", Audio("susto_golpe"));
            BuilderUtil.SetRef(gm, "screechClip", Audio("susto_chirrido"));
            BuilderUtil.SetRef(zoneCam, "player", player);
            BuilderUtil.SetRef(debugTools, "clock", clock);
            BuilderUtil.SetRef(debugTools, "director", director);
            BuilderUtil.SetRef(debugTools, "player", player);
            GameUiBuilder.WireGameButtons(ui, gm);

            Directory.CreateDirectory("Assets/_Game/Scenes");
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[Alfredo] Escena de juego creada: " + ScenePath);
        }

        // Hueco de la puerta en el fondo de la oficina (px del mapa): parte alta y alto de la cortina.
        const float ShutterTopGm = 144.7f;
        const float ShutterHeightGm = 380f;
        // Umbral de la puerta en el dibujo (pie de la cortina, y en px del mapa).
        const float DoorThresholdGm = ShutterTopGm + ShutterHeightGm;
        // Centro (y) de la placa en la pared: alineada con la caja de interruptor dibujada en el fondo.
        const float PlateCenterGm = 324f;

        /// <summary>Cortina metálica que rellena el hueco de la puerta y placa en la pared, junto a ella.</summary>
        static OfficeDoor BuildOfficeDoor(string name, Transform parent, Dictionary<Vector2, Warp> warpByGm, Vector2 insideGm, Vector2 outsideGm, float centerXGm, float widthGm, float plateXGm,
            string farSpriteName, Rect farGapGm)
        {
            var root = BuilderUtil.Child(name, parent);
            var pivot = BuilderUtil.Child("Cortina", root.transform);
            pivot.transform.position = Gm(centerXGm, ShutterTopGm);
            // El sprite mide 96x118 px (32 px = 1 unidad): la escala lo estira hasta el hueco exacto.
            var sprite = BuilderUtil.Child("Sprite", pivot.transform, new Vector3(0f, -ShutterHeightGm / 32f / 2f, 0f));
            sprite.transform.localScale = new Vector3(widthGm / 96f, ShutterHeightGm / 118f, 1f);
            BuilderUtil.AddSprite(sprite, BuilderUtil.First("sp_puerta_oficina")).sortingOrder = -25000;

            var plateGo = BuilderUtil.Child("Placa", root.transform);
            plateGo.transform.position = Gm(plateXGm, 430f);
            var plateSprite = BuilderUtil.Child("Sprite", plateGo.transform, new Vector3(0f, (430f - PlateCenterGm) / 32f, 0f));
            plateSprite.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
            var plateFrames = BuilderUtil.Frames("sp_interruptor_puerta");
            var psr = BuilderUtil.AddSprite(plateSprite, plateFrames.Length > 1 ? plateFrames[1] : null);
            psr.sortingOrder = -20000;

            var door = root.AddComponent<OfficeDoor>();
            BuilderUtil.SetValue(door, "doorName", p => p.stringValue = name);
            warpByGm.TryGetValue(insideGm, out var inside);
            warpByGm.TryGetValue(outsideGm, out var outside);
            if (inside != null)
            {
                // Se cruza al pisar el umbral (la franja amarilla al pie de la cortina), no tras meterse en el marco.
                var a = inside.area;
                a.yMin = Mathf.Min(a.yMin, -(DoorThresholdGm + 16f) / 32f);
                inside.area = a;
                // Cerrada: un tope invisible en el hueco deja al jugador al pie de la puerta (antes subía dentro del
                // marco hasta la pared). Capa Default: no lo ven la cuadrícula de rutas ni la vista de los animatrónicos.
                var stop = BuilderUtil.Child("Tope (puerta cerrada)", root.transform);
                stop.transform.position = new Vector3(a.xMin, -insideGm.y / 32f, 0f);
                var bc = stop.AddComponent<BoxCollider2D>();
                float h = (DoorThresholdGm - 4f - insideGm.y) / 32f;
                bc.size = new Vector2(a.width, h);
                bc.offset = new Vector2(a.width * 0.5f, -h * 0.5f);
                stop.SetActive(false);
                BuilderUtil.SetRef(door, "closedBlocker", stop);
            }
            if (inside == null || outside == null) Debug.LogError("[Alfredo] No se encontraron los pasos de " + name);
            BuilderUtil.SetRef(door, "insideWarp", inside);
            BuilderUtil.SetRef(door, "outsideWarp", outside);
            BuilderUtil.SetRef(door, "shutter", pivot.transform);
            BuilderUtil.SetRef(door, "plateRenderer", psr);
            if (plateFrames.Length > 1) { BuilderUtil.SetRef(door, "plateClosed", plateFrames[0]); BuilderUtil.SetRef(door, "plateOpen", plateFrames[1]); }

            var plate = plateGo.AddComponent<DoorPlate>();
            BuilderUtil.SetRef(plate, "door", door);
            BuilderUtil.SetValue(plate, "radius", p => p.floatValue = 4f);

            // La misma cortina vista desde la sala de enfrente (puerta de abajo del Arcade o del Comedor): baja sobre
            // el umbral a la vez que la de la oficina. Solo visual: el paso ya se cierra desde OfficeDoor.
            // Llena exactamente el vano pintado en el muro de abajo (medido sobre el fondo: px del mapa, y hacia
            // abajo), con un sprite hecho a su medida (mismas lamas y franja que la de la oficina, sin estirarlas).
            if (outside != null)
            {
                var far = BuilderUtil.Child("Cortina (lado de enfrente)", root.transform);
                far.transform.position = new Vector3(farGapGm.center.x / 32f, -farGapGm.yMax / 32f, 0f);   // pie, en el umbral
                var farPivot = BuilderUtil.Child("Cortina", far.transform, new Vector3(0f, farGapGm.height / 32f, 0f));
                var farSprite = BuilderUtil.Child("Sprite", farPivot.transform, new Vector3(0f, -farGapGm.height / 32f / 2f, 0f));
                var fs = BuilderUtil.First(farSpriteName);
                if (fs != null)
                {
                    Vector2 size = fs.bounds.size;
                    farSprite.transform.localScale = new Vector3(farGapGm.width / 32f / size.x, farGapGm.height / 32f / size.y, 1f);
                }
                BuilderUtil.AddSprite(farSprite, fs);
                // Está en el muro de abajo, delante de todo lo que hay en la sala (orden por altura desde el umbral).
                far.AddComponent<YSort>();
                BuilderUtil.SetRef(door, "farShutter", farPivot.transform);
            }
            return door;
        }

        /// <summary>Puerta de madera en una pared lateral (sprite 44x160 px a escala 1:1) y su paso hacia la otra sala.</summary>
        static void BuildSideDoor(string name, Transform parent, Transform warps, Vector2 doorGm, Rect area, Vector2 destination, Facing facing)
        {
            // El vano, el marco y la hoja abierta están pintados en el fondo de cada sala (encajan con la pared);
            // aquí solo queda el paso.
            var root = BuilderUtil.Child(name, parent);

            var go = BuilderUtil.Child("Paso", warps);
            go.transform.position = area.center;
            var w = go.AddComponent<Warp>();
            w.area = area;
            w.destination = destination;
            w.arrivalFacing = facing;
        }

        /// <summary>
        /// Grito del jumpscare: si en Audio/ hay un archivo "ignited-[freddy|chica|bonnie|foxy]-jumpscare..." (cualquier
        /// formato) se usa ese; si no, el generado susto_[nombre].wav.
        /// </summary>
        static AudioClip FindScream(string who)
        {
            // Fausto: su propio grito si existe (susto_fausto.*); si no, el chillido común del juego (Sfx.Jumpscare).
            // Versión nueva (Audio/v2/susto_<quien>): grito con la voz propia del personaje; tiene prioridad.
            if (AudioBuilder.UseV2)
            {
                var own = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/v2/susto_" + who + ".wav");
                if (own != null) return own;
            }
            if (who == "fausto") return Audio("susto_fausto");
            string gm = who == "alfredo" ? "freddy" : who == "matilda" ? "chica" : who == "bongo" ? "bonnie" : "foxy";
            foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Game/Audio" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileName(path).ToLowerInvariant().StartsWith("ignited-" + gm + "-jumpscare"))
                    return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            }
            return AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Game/Audio/susto_" + who + ".wav");
        }

        /// <summary>Audio de Assets/_Game/Audio por nombre, sin importar la extensión (.wav, .ogg o .mp3). Null si no existe.</summary>
        static AudioClip Audio(string stem) => AudioBuilder.Find(stem);   // prefiere Audio/v2/ si existe

        /// <summary>prefix1, prefix2... hasta el primero que falte (todas de la misma versión: v2 si existe la 1).</summary>
        static Object[] StepSet(string prefix)
        {
            var list = new List<Object>();
            for (int i = 1; i <= 8; i++)
            {
                var c = Audio(prefix + i);
                if (c == null) break;
                list.Add(c);
            }
            return list.ToArray();
        }

        // Puerta de arriba del Cuarto secreto (px del mapa): pasos en map.json y hueco del dibujo de la puerta.
        static readonly Vector2 SecretTopWarpGm = new Vector2(4263f, 5265f);
        static readonly Vector2 ClosedRoomBottomWarpGm = new Vector2(4252f, 8224f);
        static readonly Vector2 OpenDoorPatchGm = new Vector2(2976f + 1316f, 5056f + 72f);

        /// <summary>
        /// Noche 5 en adelante: la puerta tapiada (tablas en X, pintadas en el fondo) se ve abierta y funciona el par de
        /// pasos Cuarto secreto ↔ Sala clausurada. Antes de la noche 5 todo esto queda apagado (NightGate).
        /// </summary>
        static GameObject BuildNightFiveDoor(Transform mapRoot, Dictionary<Vector2, Warp> warpByGm)
        {
            var root = BuilderUtil.Child("Puerta noche 5 (Cuarto secreto - Sala clausurada)", mapRoot);
            var gated = new List<Object>();

            var patch = BuilderUtil.Child("Puerta abierta (tapa las tablas)", root.transform);
            patch.transform.position = Gm(OpenDoorPatchGm.x, OpenDoorPatchGm.y);
            var psr = BuilderUtil.AddSprite(patch, BuilderUtil.First("sp_puerta_abierta_secreto"));
            psr.sortingOrder = -29990;   // encima del fondo de la sala, debajo de muebles y personajes
            gated.Add(patch);

            foreach (var gmPos in new[] { SecretTopWarpGm, ClosedRoomBottomWarpGm })
            {
                if (warpByGm.TryGetValue(gmPos, out var w)) gated.Add(w.gameObject);
                else Debug.LogError($"[Alfredo] Falta el paso de la noche 5 en {gmPos} (map.json)");
            }
            foreach (var o in gated) ((GameObject)o).SetActive(false);

            // Antes de la noche 5 la puerta está tapiada: un sólido en el hueco deja al jugador al pie de la puerta
            // (sobre la rampa), sin poder pararse encima de las tablas. Desde la noche 5 se quita y se puede cruzar.
            var blocker = BuilderUtil.Child("Tapiada (solido hasta la noche 5)", root.transform);
            blocker.transform.position = Gm(4233f, 5264f);
            blocker.layer = BuilderUtil.WallsLayer;
            blocker.isStatic = true;
            var bc = blocker.AddComponent<BoxCollider2D>();
            float bw = (4567f - 4233f) / 32f, bh = (5448f - 5264f) / 32f;
            bc.size = new Vector2(bw, bh);
            bc.offset = new Vector2(bw * 0.5f, -bh * 0.5f);

            var gate = root.AddComponent<NightGate>();
            BuilderUtil.SetValue(gate, "fromNight", p => p.intValue = 5);
            BuilderUtil.SetRefs(gate, "enableFromNight", gated.ToArray());
            BuilderUtil.SetRefs(gate, "disableFromNight", new Object[] { blocker });
            return patch;
        }

        /// <summary>
        /// Corto de la noche 5 (vista cenital del juego): linterna del guardia (haz + halo), lámpara del techo de la
        /// Sala clausurada, los cuadros del guardia con la linterna en la mano y los sonidos.
        /// </summary>
        static Night5Cinematic BuildNight5Cinematic(Camera cam, ZoneCamera zoneCam, LightingController lighting, Light2D globalLight, GameObject doorPatch, FaustoBrain fausto, PlayerController player)
        {
            var root = new GameObject("Corto noche 5");
            var cine = root.AddComponent<Night5Cinematic>();
            WireCinematicBase(cine, root, cam, zoneCam, lighting, globalLight, player);
            // Luz tenue y lateral sobre Fausto, al fondo de la sala (el corto la coloca).
            var lamp = NewLight("Lampara (corto)", root.transform, Light2D.LightType.Point, 0.85f, new Color(0.8f, 0.95f, 0.85f));
            lamp.transform.position = Gm(4384f, 7690f);
            lamp.pointLightOuterRadius = 17f; lamp.pointLightInnerRadius = 3f; lamp.falloffIntensity = 0.7f;
            lamp.enabled = false;
            BuilderUtil.SetRef(cine, "lamp", lamp);
            BuilderUtil.SetRef(cine, "doorPatch", doorPatch);
            BuilderUtil.SetRef(cine, "fausto", fausto != null ? fausto.transform : null);
            BuilderUtil.SetRef(cine, "faustoSprite", BuilderUtil.First("sp_springbonnie_caminar_frente"));
            BuilderUtil.SetRef(cine, "faustoEyesSprite", BuilderUtil.First("sp_fausto_ojos"));
            BuilderUtil.SetRef(cine, "ambience", Audio("cine_ambiente"));
            BuilderUtil.SetRef(cine, "boards", Audio("cine_tablas"));
            BuilderUtil.SetRef(cine, "presence", Audio("cine_presencia"));
            BuilderUtil.SetRef(cine, "eyesSting", Audio("cine_ojos"));
            BuilderUtil.SetRef(cine, "scream", Audio("cine_grito"));
            BuilderUtil.SetRef(cine, "panting", Audio("cine_jadeo"));
            BuilderUtil.SetRef(cine, "reveal", Audio("cine_revelacion"));
            BuilderUtil.SetRef(cine, "thuds", Audio("cine_golpes_puerta"));
            BuilderUtil.SetRef(cine, "closedDoorSprite", BuilderUtil.First("sp_puerta_tapiada_secreto"));
            BuilderUtil.SetRefs(cine, "plankSprites", BuilderUtil.Frames("sp_tabla_puerta"));
            // Voz del guardia (cine_guardia_1..N) con sus subtítulos (una línea por clip en cine_guardia.txt).
            // Subtítulos: los de Audio/v2/ si existen; si no, los originales.
            WireGuardLines(cine, "cine_guardia");
            return cine;
        }

        /// <summary>
        /// Corto final (noche 6, después del cheque): rama principal «Seis noches» o alternativa «Te encontré»
        /// según los fragmentos ★ (la elige GameManager). Reutiliza a Fausto del mapa, como el corto de la noche 5.
        /// </summary>
        static EndingCinematic BuildEndingCinematic(Camera cam, ZoneCamera zoneCam, LightingController lighting, Light2D globalLight, FaustoBrain fausto, PlayerController player)
        {
            var root = new GameObject("Corto final");
            var cine = root.AddComponent<EndingCinematic>();
            WireCinematicBase(cine, root, cam, zoneCam, lighting, globalLight, player);
            // Franja de sol de la puerta WELCOME (el corto la coloca y la enciende).
            var lamp = NewLight("Sol de la puerta (corto)", root.transform, Light2D.LightType.Point, 0f, new Color(1f, 0.9f, 0.7f));
            lamp.pointLightOuterRadius = 11f; lamp.pointLightInnerRadius = 1f; lamp.falloffIntensity = 0.6f;
            lamp.enabled = false;
            BuilderUtil.SetRef(cine, "lamp", lamp);
            BuilderUtil.SetRef(cine, "fausto", fausto != null ? fausto.transform : null);
            BuilderUtil.SetRef(cine, "dawnAmbience", Audio("amanecer_ambiente"));
            BuilderUtil.SetRef(cine, "neonHum", Audio("corto_neon"));
            BuilderUtil.SetRef(cine, "musicBox", Audio("pavor_caja_musica"));
            BuilderUtil.SetRef(cine, "lockClick", Audio("cine_final_cerradura"));
            BuilderUtil.SetRef(cine, "doorClose", Audio("entrada_puerta_cerrada"));
            BuilderUtil.SetRef(cine, "doorOpen", Audio("corto_puerta_entrada"));
            BuilderUtil.SetRef(cine, "breath", Audio("respiracion_cansada"));
            BuilderUtil.SetRef(cine, "phoneCall", Audio("Llamadas/llamada_noche2"));
            BuilderUtil.SetRefs(cine, "keyHalves", BuilderUtil.Frames("sp_llave_mitad"));
            BuilderUtil.SetRef(cine, "epilogueDrawing", BuilderUtil.First("sp_epilogo_dibujo"));
            // Voz del guardia: cine_final_guardia_1..3 (principal, alternativa, alternativa) con sus subtítulos.
            WireGuardLines(cine, "cine_final_guardia");
            return cine;
        }

        /// <summary>
        /// Lo común de los cortos (CinematicBase): cámara, luces del juego, jugador, cuadros del guardia con la
        /// linterna en la mano (copia exacta de la del juego: haz, centro y halo bajo un mismo padre).
        /// </summary>
        static void WireCinematicBase(CinematicBase cine, GameObject root, Camera cam, ZoneCamera zoneCam, LightingController lighting, Light2D globalLight, PlayerController player)
        {
            var flashRoot = BuilderUtil.Child("Linterna (corto)", root.transform);
            var flash = NewLight("Haz", flashRoot.transform, Light2D.LightType.Point, 2.3f, new Color(1f, 0.93f, 0.78f));
            flash.pointLightOuterRadius = 38f; flash.pointLightInnerRadius = 6f;
            flash.pointLightOuterAngle = 52f; flash.pointLightInnerAngle = 28f;
            flash.falloffIntensity = 0.55f;
            flash.enabled = false;
            var core = NewLight("Centro del haz", flashRoot.transform, Light2D.LightType.Point, 1.6f, new Color(1f, 0.97f, 0.88f));
            core.pointLightOuterRadius = 32f; core.pointLightInnerRadius = 3f;
            core.pointLightOuterAngle = 24f; core.pointLightInnerAngle = 8f;
            core.falloffIntensity = 0.7f;
            core.enabled = false;
            var halo = NewLight("Halo", flashRoot.transform, Light2D.LightType.Point, 0.45f, new Color(1f, 0.93f, 0.8f));
            halo.pointLightOuterRadius = 6f; halo.pointLightInnerRadius = 0.5f; halo.falloffIntensity = 0.8f;
            halo.enabled = false;
            BuilderUtil.SetRef(cine, "cam", cam);
            BuilderUtil.SetRef(cine, "zoneCamera", zoneCam);
            BuilderUtil.SetRef(cine, "lighting", lighting);
            BuilderUtil.SetRef(cine, "globalLight", globalLight);
            BuilderUtil.SetRef(cine, "flashlight", flash);
            BuilderUtil.SetRef(cine, "core", core);
            BuilderUtil.SetRef(cine, "halo", halo);
            BuilderUtil.SetRef(cine, "player", player);
            // Cuerpo sin la linterna dibujada: la lleva en la mano igual que el jugador (HeldFlashlight).
            BuilderUtil.SetDirectional(cine, "guardSprites", BuilderUtil.Directional("sp_player", "_sinlinterna"));
            BuilderUtil.SetDirectional(cine, "guardRunSprites", new DirectionalSprites
            {
                down = BuilderUtil.Frames("sp_player_correr_frente_sinlinterna"), up = BuilderUtil.Frames("sp_player_correr_atras_sinlinterna"),
                right = BuilderUtil.Frames("sp_player_correr_derecha_sinlinterna"), left = BuilderUtil.Frames("sp_player_correr_izquierda_sinlinterna")
            });
            BuilderUtil.SetValue(cine, "guardScale", p => p.floatValue = PlayerScale);
        }

        /// <summary>Voz del guardia: stem_1..N con sus subtítulos (una línea por clip en stem.txt, Audio/v2/ primero).</summary>
        static void WireGuardLines(CinematicBase cine, string stem)
        {
            var path = AudioBuilder.UseV2 && File.Exists($"Assets/_Game/Audio/v2/{stem}.txt")
                ? $"Assets/_Game/Audio/v2/{stem}.txt" : $"Assets/_Game/Audio/{stem}.txt";
            if (!File.Exists(path)) { Debug.LogWarning("[Alfredo] Faltan los subtítulos " + path); return; }
            var lines = new List<string>();
            foreach (var l in File.ReadAllLines(path)) if (!string.IsNullOrWhiteSpace(l)) lines.Add(l.Trim());
            var clips = new Object[lines.Count];
            for (int i = 0; i < lines.Count; i++) clips[i] = Audio(stem + "_" + (i + 1));
            BuilderUtil.SetRefs(cine, "guardLines", clips);
            BuilderUtil.SetValue(cine, "guardTexts", p => { p.arraySize = lines.Count; for (int i = 0; i < lines.Count; i++) p.GetArrayElementAtIndex(i).stringValue = lines[i]; });
        }

        /// <summary>
        /// Corto de inicio de la noche 1 (después del periódico): carretera, fachada con el letrero y recorrido hasta la
        /// oficina. Sus decorados se crean lejos del mapa al reproducirse; aquí quedan sus luces, sprites y sonidos.
        /// </summary>
        static IntroCinematic BuildIntroCinematic(Camera cam, ZoneCamera zoneCam, LightingController lighting, Light2D globalLight, PlayerController player)
        {
            var root = new GameObject("Corto de inicio (noche 1)");
            var cine = root.AddComponent<IntroCinematic>();
            WireCinematicBase(cine, root, cam, zoneCam, lighting, globalLight, player);
            var head = NewLight("Faros", root.transform, Light2D.LightType.Point, 1.7f, new Color(1f, 0.95f, 0.78f));
            head.pointLightOuterRadius = 26f; head.pointLightInnerRadius = 2f;
            head.pointLightOuterAngle = 48f; head.pointLightInnerAngle = 18f; head.falloffIntensity = 0.6f;
            var tail = NewLight("Luz trasera", root.transform, Light2D.LightType.Point, 0.9f, new Color(1f, 0.15f, 0.1f));
            tail.pointLightOuterRadius = 3.5f; tail.pointLightInnerRadius = 0.3f; tail.falloffIntensity = 0.7f;
            var neon = NewLight("Neon del letrero", root.transform, Light2D.LightType.Point, 0.7f, new Color(1f, 0.35f, 0.7f));
            neon.pointLightOuterRadius = 30f; neon.pointLightInnerRadius = 4f; neon.falloffIntensity = 0.75f;
            var lampA = NewLight("Farola A", root.transform, Light2D.LightType.Point, 1.1f, new Color(1f, 0.62f, 0.28f));
            lampA.pointLightOuterRadius = 13f; lampA.pointLightInnerRadius = 2f; lampA.falloffIntensity = 0.7f;
            var lampB = NewLight("Farola B", root.transform, Light2D.LightType.Point, 1.1f, new Color(1f, 0.62f, 0.28f));
            lampB.pointLightOuterRadius = 13f; lampB.pointLightInnerRadius = 2f; lampB.falloffIntensity = 0.7f;
            foreach (var l in new[] { head, tail, neon, lampA, lampB }) l.enabled = false;
            BuilderUtil.SetRef(cine, "headlight", head);
            BuilderUtil.SetRef(cine, "tailLight", tail);
            BuilderUtil.SetRef(cine, "neonGlow", neon);
            BuilderUtil.SetRef(cine, "streetLampA", lampA);
            BuilderUtil.SetRef(cine, "streetLampB", lampB);
            BuilderUtil.SetRef(cine, "exterior", BuilderUtil.First("sp_corto_exterior"));
            BuilderUtil.SetRefs(cine, "signLetters", BuilderUtil.Frames("sp_corto_letrero"));
            // Retratos originales de las cuatro cabezas, en el orden de encendido del letrero.
            BuilderUtil.SetRefs(cine, "signFaces", BuilderUtil.Frames("sp_corto_caras"));
            BuilderUtil.SetRefs(cine, "wheelFrames", BuilderUtil.Frames("sp_corto_rueda"));
            // La fachada no tiene ventanas (como la sala de entrada): la silueta se asoma tras el cristal de la puerta.
            BuilderUtil.SetRef(cine, "windowFigure", BuilderUtil.First("sp_corto_puerta_silueta"));
            BuilderUtil.SetRef(cine, "sky", BuilderUtil.First("sp_corto_cielo"));
            BuilderUtil.SetRef(cine, "houses", BuilderUtil.First("sp_corto_casas"));
            BuilderUtil.SetRef(cine, "street", BuilderUtil.First("sp_corto_calle"));
            BuilderUtil.SetRef(cine, "pole", BuilderUtil.First("sp_corto_poste"));
            BuilderUtil.SetRef(cine, "car", BuilderUtil.First("sp_corto_auto"));
            BuilderUtil.SetRef(cine, "music", Audio("corto_inicio_musica"));
            BuilderUtil.SetRef(cine, "rain", Audio("corto_lluvia"));
            BuilderUtil.SetRef(cine, "thunder", Audio("corto_trueno"));
            BuilderUtil.SetRef(cine, "engine", Audio("corto_motor"));
            BuilderUtil.SetRef(cine, "brake", Audio("corto_frenado"));
            BuilderUtil.SetRef(cine, "carDoor", Audio("corto_puerta_auto"));
            BuilderUtil.SetRef(cine, "neon", Audio("corto_neon"));
            BuilderUtil.SetRef(cine, "entranceDoor", Audio("corto_puerta_entrada"));
            BuilderUtil.SetRef(cine, "eyesSting", Audio("corto_ojos"));
            BuilderUtil.SetValue(cine, "guardSpeedScale", p => p.floatValue = 0.7f);
            WireGuardLines(cine, "corto_inicio_guardia");
            return cine;
        }

        /// <summary>
        /// Llamadas grabadas por noche: Audio/Llamadas/llamada_nocheN.(wav|mp3|ogg) con sus subtítulos en
        /// llamada_nocheN.srt (formato SRT estándar: número, "00:00:01,200 --> 00:00:04,000", texto, línea en blanco).
        /// La noche 1 usa la grabación de siempre (snd_phone_guy_hello) si no hay otra en Llamadas/.
        /// Sin .srt pero con .txt (una línea por renglón), reparte las líneas a lo largo del audio según su largo.
        /// </summary>
        static void WirePhoneCalls(PhoneCall phone)
        {
            if (phone == null) return;
            var so = new SerializedObject(phone);
            var list = so.FindProperty("calls");
            list.arraySize = 0;
            for (int night = 1; night <= 5; night++)
            {
                string stem = "Llamadas/llamada_noche" + night;
                var clip = Audio(stem) ?? (night == 1 ? Audio("snd_phone_guy_hello") : null);
                if (clip == null) continue;
                var starts = new List<float>(); var ends = new List<float>(); var lines = new List<string>();
                string srt = "Assets/_Game/Audio/" + stem + ".srt", txt = "Assets/_Game/Audio/" + stem + ".txt";
                if (File.Exists(srt)) ParseSrt(File.ReadAllText(srt), starts, ends, lines);
                else if (File.Exists(txt))
                {
                    foreach (var l in File.ReadAllLines(txt)) if (!string.IsNullOrWhiteSpace(l)) lines.Add(l.Trim());
                    int total = 0; foreach (var l in lines) total += l.Length;
                    float t = 0f, len = clip.length;
                    foreach (var l in lines) { starts.Add(t); t += len * l.Length / Mathf.Max(1, total); ends.Add(t); }
                    Debug.LogWarning($"[Alfredo] {stem}: sin .srt, subtítulos repartidos a ojo (usa Herramientas/sincronizar_llamada.py)");
                }
                else Debug.LogWarning($"[Alfredo] {stem}: sin subtítulos (.srt)");
                int i = list.arraySize;
                list.arraySize++;
                var e = list.GetArrayElementAtIndex(i);
                e.FindPropertyRelative("night").intValue = night;
                e.FindPropertyRelative("clip").objectReferenceValue = clip;
                void Fill(string name, int n, System.Action<SerializedProperty, int> set)
                {
                    var arr = e.FindPropertyRelative(name); arr.arraySize = n;
                    for (int k = 0; k < n; k++) set(arr.GetArrayElementAtIndex(k), k);
                }
                Fill("starts", starts.Count, (pp, k) => pp.floatValue = starts[k]);
                Fill("ends", ends.Count, (pp, k) => pp.floatValue = ends[k]);
                Fill("lines", lines.Count, (pp, k) => pp.stringValue = lines[k]);
                Debug.Log($"[Alfredo] Llamada noche {night}: {clip.name}, {lines.Count} subtítulos");
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        static void ParseSrt(string text, List<float> starts, List<float> ends, List<string> lines)
        {
            var blocks = text.Replace("\r", "").Split(new[] { "\n\n" }, System.StringSplitOptions.RemoveEmptyEntries);
            foreach (var block in blocks)
            {
                var rows = block.Trim().Split('\n');
                int timeRow = System.Array.FindIndex(rows, r => r.Contains("-->"));
                if (timeRow < 0 || timeRow + 1 >= rows.Length) continue;
                var parts = rows[timeRow].Split(new[] { "-->" }, System.StringSplitOptions.None);
                starts.Add(SrtTime(parts[0])); ends.Add(SrtTime(parts[1]));
                lines.Add(string.Join(" ", rows, timeRow + 1, rows.Length - timeRow - 1).Trim());
            }
        }

        static float SrtTime(string s)
        {
            s = s.Trim().Replace(',', '.');
            var p = s.Split(':');
            float sec = float.Parse(p[p.Length - 1], System.Globalization.CultureInfo.InvariantCulture);
            if (p.Length >= 2) sec += int.Parse(p[p.Length - 2]) * 60;
            if (p.Length >= 3) sec += int.Parse(p[p.Length - 3]) * 3600;
            return sec;
        }

        /// <summary>Puño del guardia en cada cuadro (Data/manos_jugador.txt: "nombre x y").</summary>
        static void LoadHandTable(HeldFlashlight held)
        {
            const string path = "Assets/_Game/Data/manos_jugador.txt";
            if (!File.Exists(path)) { Debug.LogError("[Alfredo] Falta " + path); return; }
            var names = new List<string>(); var px = new List<Vector2>();
            foreach (var raw in File.ReadAllLines(path))
            {
                var l = raw.Trim();
                if (l.Length == 0 || l.StartsWith("#")) continue;
                var t = l.Split(' ');
                if (t.Length < 3) continue;
                names.Add(t[0]);
                px.Add(new Vector2(float.Parse(t[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(t[2], System.Globalization.CultureInfo.InvariantCulture)));
            }
            BuilderUtil.SetValue(held, "handSprites", p => { p.arraySize = names.Count; for (int i = 0; i < names.Count; i++) p.GetArrayElementAtIndex(i).stringValue = names[i]; });
            BuilderUtil.SetValue(held, "handPixels", p => { p.arraySize = px.Count; for (int i = 0; i < px.Count; i++) p.GetArrayElementAtIndex(i).vector2Value = px[i]; });
        }

        /// <summary>
        /// Brillo de ojos sobre los ojos del dibujo (Data/ojos_animatronicos.txt: "nombre xA yA xB yB", -1 = sin ojo).
        /// Solo se cargan los cuadros de este personaje.
        /// </summary>
        static EyeGlow AddEyeGlow(GameObject visual, SpriteRenderer body, AnimatronicMotor motor, string prefix, Color color, float idleLevel)
        {
            const string path = "Assets/_Game/Data/ojos_animatronicos.txt";
            if (!File.Exists(path)) { Debug.LogError("[Alfredo] Falta " + path); return null; }
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            var names = new List<string>(); var a = new List<Vector2>(); var b = new List<Vector2>();
            foreach (var raw in File.ReadAllLines(path))
            {
                var l = raw.Trim();
                if (l.Length == 0 || l.StartsWith("#") || !l.StartsWith(prefix + "_")) continue;
                var t = l.Split(' ');
                if (t.Length < 5) continue;
                names.Add(t[0]);
                a.Add(new Vector2(float.Parse(t[1], inv), float.Parse(t[2], inv)));
                b.Add(new Vector2(float.Parse(t[3], inv), float.Parse(t[4], inv)));
            }
            if (names.Count == 0) return null;
            var g = visual.AddComponent<EyeGlow>();
            // Luz puntual del color de los ojos; EyeGlow la coloca sobre los ojos del dibujo en cada cuadro.
            // Cuelga de la raíz (escala 1) para que su radio no dependa de la escala del sprite.
            var eyeLight = NewLight("Luz de ojos", visual.transform.parent, Light2D.LightType.Point, 0f, color);
            eyeLight.pointLightOuterRadius = 2.6f;
            eyeLight.pointLightInnerRadius = 0.15f;
            eyeLight.falloffIntensity = 0.8f;
            eyeLight.enabled = false;
            BuilderUtil.SetRef(g, "eyeLight", eyeLight);
            BuilderUtil.SetValue(g, "darkLevel", p => p.floatValue = prefix == "sp_springbonnie" || prefix == "sp_foxy" ? 0.85f : 0.7f);
            BuilderUtil.SetRef(g, "body", body);
            BuilderUtil.SetRef(g, "motor", motor);
            BuilderUtil.SetRef(g, "unlitMaterial", BuilderUtil.SpriteUnlit);
            BuilderUtil.SetValue(g, "color", p => p.colorValue = color);
            BuilderUtil.SetValue(g, "idleLevel", p => p.floatValue = idleLevel);
            BuilderUtil.SetValue(g, "frames", p => { p.arraySize = names.Count; for (int i = 0; i < names.Count; i++) p.GetArrayElementAtIndex(i).stringValue = names[i]; });
            BuilderUtil.SetValue(g, "eyeA", p => { p.arraySize = a.Count; for (int i = 0; i < a.Count; i++) p.GetArrayElementAtIndex(i).vector2Value = a[i]; });
            BuilderUtil.SetValue(g, "eyeB", p => { p.arraySize = b.Count; for (int i = 0; i < b.Count; i++) p.GetArrayElementAtIndex(i).vector2Value = b[i]; });
            // Capas de luz sacadas del propio dibujo de cada cuadro (forma del ojo y luz sobre la cara).
            var baked = EyeMaskBaker.Bake(prefix, names, a, b, color);
            BuilderUtil.SetValue(g, "emission", p => { p.arraySize = names.Count; for (int i = 0; i < names.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = baked.emission[i]; });
            BuilderUtil.SetValue(g, "halo", p => { p.arraySize = names.Count; for (int i = 0; i < names.Count; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = baked.halo[i]; });
            return g;
        }

        static string ZoneName(List<ZoneInfo> zones, Vector2 p)
        {
            foreach (var z in zones) if (z.rect.Contains(p)) return z.name;
            return "?";
        }

        static FusePickup CreateFusePickup(string name, Transform parent, Vector2 at)
        {
            var go = BuilderUtil.Child(name, parent);
            go.transform.position = at;
            var visual = BuilderUtil.Child("Sprite", go.transform, new Vector3(0f, 0.6f, 0f));
            BuilderUtil.AddSprite(visual, BuilderUtil.First("sp_fusible_1"));
            go.AddComponent<YSort>();
            var light = NewLight("Brillo", go.transform, Light2D.LightType.Point, 0.6f, new Color(1f, 0.85f, 0.4f));
            light.pointLightOuterRadius = 2.2f;
            light.pointLightInnerRadius = 0.2f;
            var pickup = go.AddComponent<FusePickup>();
            BuilderUtil.SetRef(pickup, "visual", visual.transform);
            BuilderUtil.SetValue(pickup, "radius", p => p.floatValue = 3.4f);
            return pickup;
        }

        static T Animatronic<T>(MapData map, string obj, string displayName, AnimatronicId id, string prefix, string suffix, Transform parent, int sightMask, float viewPx, float halfAngle, string moveSound) where T : AnimatronicBrain
        {
            var data = map.instances.Find(i => i.obj == obj);
            var go = new GameObject(displayName);
            go.transform.SetParent(parent, false);
            go.transform.position = GameUnits.FromGm(data.x, data.y);
            var visual = BuilderUtil.Child("Visual", go.transform);
            visual.transform.localScale = new Vector3(AnimatronicScale, AnimatronicScale, 1f);
            var sprites = BuilderUtil.Directional(prefix, suffix);
            BuilderUtil.AddSprite(visual, sprites.down.Length > 0 ? sprites.down[0] : null);
            var anim = visual.AddComponent<SpriteFrameAnimator>();
            var amotion = visual.AddComponent<SpriteMotion>();
            BuilderUtil.SetValue(amotion, "leanDegrees", p => p.floatValue = 4f);
            BuilderUtil.SetValue(amotion, "shadowWidth", p => p.floatValue = 1.8f);
            go.AddComponent<YSort>();

            var motor = go.AddComponent<AnimatronicMotor>();
            BuilderUtil.SetRef(motor, "anim", anim);
            BuilderUtil.SetDirectional(motor, "sprites", sprites);
            // Ojos que se encienden al cazar, sobre los ojos del dibujo (Fausto: siempre tenues).
            string eyeWho = prefix.Replace("sp_", "");
            Color eyeColor = eyeWho == "freddy" ? new Color(0.55f, 0.8f, 1f) : eyeWho == "bonnie" ? new Color(1f, 0.25f, 0.4f)
                : eyeWho == "chica" ? new Color(1f, 0.45f, 1f) : eyeWho == "foxy" ? new Color(1f, 0.8f, 0.2f) : new Color(0.75f, 1f, 0.55f);
            AddEyeGlow(visual, visual.GetComponent<SpriteRenderer>(), motor, prefix, eyeColor, eyeWho == "springbonnie" ? 0.55f : 0f);
            var senses = go.AddComponent<AnimatronicSenses>();
            BuilderUtil.SetRef(senses, "motor", motor);
            BuilderUtil.SetValue(senses, "sightBlockers", p => p.intValue = sightMask);
            BuilderUtil.SetValue(senses, "viewDistancePx", p => p.floatValue = viewPx);
            BuilderUtil.SetValue(senses, "halfAngle", p => p.floatValue = halfAngle);

            var brain = go.AddComponent<T>();
            BuilderUtil.SetValue(brain, "id", p => p.enumValueIndex = (int)id);
            BuilderUtil.SetValue(brain, "displayName", p => p.stringValue = displayName);
            BuilderUtil.SetRef(brain, "motor", motor);
            BuilderUtil.SetRef(brain, "senses", senses);
            BuilderUtil.SetRef(brain, "visual", visual.transform);
            BuilderUtil.SetRef(brain, "jumpscareSprite", sprites.down.Length > 0 ? sprites.down[0] : null);
            // Susto en primer plano: cuadros penumbra / iluminado / invertido generados a partir de su propio sprite.
            var scareFrames = BuilderUtil.Frames("sp_susto_" + moveSound.Replace("mov_", "").Replace(".wav", ""));
            if (scareFrames.Length > 0) BuilderUtil.SetRefs(brain, "jumpscareFrames", scareFrames);
            BuilderUtil.SetValue(brain, "catchRadius", p => p.floatValue = 2.3f);
            var voice = go.AddComponent<AnimatronicVoice>();
            BuilderUtil.SetRef(voice, "brain", brain);
            BuilderUtil.SetRef(voice, "clip", Audio(Path.GetFileNameWithoutExtension(moveSound)));
            BuilderUtil.SetRef(voice, "huntClip", Audio(Path.GetFileNameWithoutExtension(moveSound).Replace("mov_", "caza_")));
            string stepWho = moveSound.Replace("mov_", "").Replace(".wav", "");
            // Pasos propios de cada animatrónico (patrulla) y otros al correr (caza): de la misma familia de sonido
            // pero distintos. Solo si no tiene ninguno propio se usan los comunes (nunca se mezclan).
            var stepClips = StepSet($"paso_{stepWho}_");
            if (stepClips.Length == 0) stepClips = StepSet("paso_animatronico_");
            BuilderUtil.SetRefs(voice, "steps", stepClips);
            BuilderUtil.SetRefs(voice, "runSteps", StepSet($"paso_{stepWho}_run_"));
            string whoStep = moveSound.Replace("mov_", "").Replace(".wav", "");
            float pitch = whoStep == "alfredo" ? 0.82f : whoStep == "matilda" ? 1f : whoStep == "rufus" ? 1.15f : whoStep == "fausto" ? 0.88f : 0.95f;
            BuilderUtil.SetValue(voice, "stepPitch", sp => sp.floatValue = pitch);
            // Bongo: su guitarra sonaba casi sin pausa (clip de ~5 s cada 3-4,5 s). Ahora deja respirar.
            if (whoStep == "bongo") BuilderUtil.SetValue(voice, "intervalSeconds", iv => iv.vector2Value = new Vector2(11f, 17f));
            string who = moveSound.Replace("mov_", "").Replace(".wav", "");
            BuilderUtil.SetRef(brain, "scream", FindScream(who));
            var lines = new System.Collections.Generic.List<Object>();
            for (int i = 1; i <= 4; i++)
            {
                var c = Audio($"frase_{who}_{i}");
                if (c != null) lines.Add(c);
            }
            BuilderUtil.SetRefs(brain, "deathLines", lines.ToArray());
            // Subtítulos de las frases: Audio/frases_<quien>.txt, una frase por línea en el mismo orden que frase_<quien>_N.
            string textsPath = $"Assets/_Game/Audio/frases_{who}.txt";
            if (File.Exists(textsPath))
            {
                var texts = new List<string>();
                foreach (var l in File.ReadAllLines(textsPath)) if (!string.IsNullOrWhiteSpace(l)) texts.Add(l.Trim());
                BuilderUtil.SetValue(brain, "deathLineTexts", p => { p.arraySize = texts.Count; for (int i = 0; i < texts.Count; i++) p.GetArrayElementAtIndex(i).stringValue = texts[i]; });
            }
            if (brain is RufusBrain) BuilderUtil.SetRef(brain, "songClip", Audio("rufus_cancion"));
            if (brain is MatildaBrain) BuilderUtil.SetRef(brain, "sabotageClip", Audio("matilda_sabotaje"));
            return brain;
        }

        internal static Light2D NewLight(string name, Transform parent, Light2D.LightType type, float intensity, Color color)
        {
            var go = new GameObject(name);
            if (parent != null) go.transform.SetParent(parent, false);
            var l = go.AddComponent<Light2D>();
            l.intensity = intensity;
            l.color = color;
            l.shadowsEnabled = false;   // sin casters daba igual; ahora solo la linterna lo activa (rendimiento en móvil)
            var so = new SerializedObject(l);
            var typeProp = so.FindProperty("m_LightType");
            if (typeProp != null) typeProp.intValue = (int)type;
            var layers = so.FindProperty("m_ApplyToSortingLayers");
            if (layers != null)
            {
                var all = SortingLayer.layers;
                layers.arraySize = all.Length;
                for (int i = 0; i < all.Length; i++) layers.GetArrayElementAtIndex(i).intValue = all[i].id;
                so.ApplyModifiedPropertiesWithoutUndo();
            }
            return l;
        }
    }
}
