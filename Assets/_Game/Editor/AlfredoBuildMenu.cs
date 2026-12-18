using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Alfredo.EditorTools
{
    /// <summary>Menú "Alfredo" del editor: construye todo el proyecto y genera el APK.</summary>
    public static class AlfredoBuildMenu
    {
        const string NightsFolder = "Assets/_Game/Data/Noches";
        const string ApkPath = "Builds/CincoNochesConAlfredo.apk";
        const string AppName = "Five Nights at Alfredo's";
        const string IconFolder = "Assets/_Game/Icono";

        [MenuItem("Alfredo/1. Construir escenas", priority = 10)]
        public static void BuildScenes()
        {
            BuilderUtil.EnsureLayers();
            AudioBuilder.ConfigureImport();
            var nights = CreateNights();
            MenuSceneBuilder.Build();
            // Al crear una escena nueva Unity descarga los objetos recién creados: se recargan desde disco.
            for (int i = 0; i < nights.Length; i++)
                nights[i] = AssetDatabase.LoadAssetAtPath<NightConfig>($"{NightsFolder}/Noche{i + 1}.asset");
            GameSceneBuilder.Build(nights);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MenuSceneBuilder.ScenePath, true),
                new EditorBuildSettingsScene(GameSceneBuilder.ScenePath, true)
            };
            AssetDatabase.SaveAssets();
            Debug.Log("[Alfredo] Listo: escenas Menú y Juego creadas y añadidas a la compilación.");
        }

        /// <summary>Configuración de las noches (1-4 como night_settings en la rama aaron; la 5 repite la 4 y suma a Fausto).</summary>
        static NightConfig[] CreateNights()
        {
            Directory.CreateDirectory(NightsFolder);
            // Hora de activación en el reloj del juego (70 s = 1 hora): M(h, min) = segundos desde las 12:00 AM.
            const float H = 70f;
            float M(int h, int min) => h * H + min * H / 60f;
            var data = new[]
            {
                // ai: Alfredo, Matilda, Bongo, Rufus | espera (s): Alfredo, Matilda, Bongo, Rufus | Fausto (hora)
                // | persecuciones | fusibles: intervalo, %, rotos al inicio, aparición
                // Noche 1: Alfredo y Rufus no se activan.
                new { n = 1, ai = new[] { 0, 5, 5, 0 },     boot = new[] { 0f, M(2, 30), M(2, 0), M(2, 0) },     fausto = 1f,   chases = 2, burn = 110f, chance = 30f, broken = 0, spawn = 35f },
                new { n = 2, ai = new[] { 10, 10, 10, 10 }, boot = new[] { M(2, 0), M(1, 30), M(1, 20), M(2, 0) }, fausto = 1f,   chases = 3, burn = 95f, chance = 35f, broken = 0, spawn = 30f },
                new { n = 3, ai = new[] { 15, 15, 15, 15 }, boot = new[] { M(1, 0), M(0, 15), M(0, 20), M(1, 0) }, fausto = 1f,  chases = 4, burn = 85f, chance = 40f, broken = 1, spawn = 25f },
                new { n = 4, ai = new[] { 20, 20, 20, 20 }, boot = new[] { M(0, 30), M(0, 10), M(0, 5), M(0, 30) }, fausto = 1f, chases = 4, burn = 75f, chance = 45f, broken = 2, spawn = 20f },
                // Noche 5: como la 4 (IA, fusibles, zonas). Lo nuevo: Fausto (1:00 AM) y 5 repuestos a la vez.
                new { n = 5, ai = new[] { 20, 20, 20, 20 }, boot = new[] { M(0, 15), M(0, 10), M(0, 5), M(0, 10) }, fausto = 1f, chases = 4, burn = 75f, chance = 45f, broken = 2, spawn = 20f },
                // Noche 6: idéntica a la 5 salvo las horas de activación y que empieza con un solo fusible en el panel.
                new { n = 6, ai = new[] { 20, 20, 20, 20 }, boot = new[] { M(0, 10), M(0, 10), M(0, 5), M(0, 5) },  fausto = 0.5f, chases = 4, burn = 75f, chance = 45f, broken = 3, spawn = 20f },
            };
            var result = new NightConfig[data.Length];
            for (int i = 0; i < data.Length; i++)
            {
                var d = data[i];
                string path = $"{NightsFolder}/Noche{d.n}.asset";
                var cfg = AssetDatabase.LoadAssetAtPath<NightConfig>(path);
                if (cfg == null)
                {
                    cfg = ScriptableObject.CreateInstance<NightConfig>();
                    AssetDatabase.CreateAsset(cfg, path);
                }
                cfg.night = d.n;
                cfg.secondsPerHour = 70f;
                cfg.hours = 6;
                cfg.aiAlfredo = d.ai[0]; cfg.aiMatilda = d.ai[1]; cfg.aiBongo = d.ai[2]; cfg.aiRufus = d.ai[3];
                cfg.bootAlfredo = d.boot[0]; cfg.bootMatilda = d.boot[1]; cfg.bootBongo = d.boot[2]; cfg.bootRufus = d.boot[3];
                cfg.maxChases = d.chases;
                cfg.fuseBurnInterval = d.burn;
                cfg.fuseBurnChance = d.chance;
                cfg.startBrokenFuses = d.broken;
                cfg.fuseSpawnSeconds = d.spawn;
                // Fausto: solo desde la noche 5; sale de la Sala clausurada a la hora indicada (noche 6: 12:30 AM).
                cfg.aiFausto = d.n >= 5 ? 20 : 0;
                cfg.faustoFromHour = d.fausto;
                cfg.maxFusesOnMap = d.n >= 5 ? 5 : 4;
                // En ninguna noche aparecen repuestos en la Sala clausurada (guarida de Springtrap) ni en las zonas más
                // peligrosas (Escenario y Cuarto secreto: los animatrónicos y Shadow Alfredo).
                cfg.fuseExcludedZones = new[] { "Escenario", "Cuarto secreto", "Sala clausurada" };
                EditorUtility.SetDirty(cfg);
                result[i] = cfg;
            }
            AssetDatabase.SaveAssets();
            return result;
        }

        [MenuItem("Alfredo/2. Configurar Android", priority = 20)]
        public static void ConfigureAndroid()
        {
            PlayerSettings.companyName = "UNIVALLE";
            // Nombre que se ve bajo el ícono al instalar. El identificador del paquete no cambia: se instala
            // como actualización y conserva el progreso guardado.
            PlayerSettings.productName = AppName;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.univalle.cinconochesalfredo");
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel26;
            ConfigureIcons();
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            // Solo ARM64: es lo que usan los teléfonos reales. x86-64 (emulador) duplicaba las librerías nativas.
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            // Peso del APK: código C# y del motor que no se usa fuera, IL2CPP generando código más compacto
            // y sin símbolos de depuración. No se quita contenido del juego.
            PlayerSettings.SetManagedStrippingLevel(UnityEditor.Build.NamedBuildTarget.Android, ManagedStrippingLevel.Medium);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetIl2CppCodeGeneration(UnityEditor.Build.NamedBuildTarget.Android, UnityEditor.Build.Il2CppCodeGeneration.OptimizeSize);
            EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Disabled;
            // R8 en la versión final: quita del classes.dex las clases de androidx/Kotlin que el juego no usa
            // (Unity añade sus propias reglas para conservar lo que necesita). Solo código Java; el contenido no cambia.
            PlayerSettings.Android.minifyRelease = true;
            PlayerSettings.runInBackground = false;
            EditorUserBuildSettings.buildAppBundle = false;
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            Debug.Log("[Alfredo] Android configurado: horizontal, Android 8 o superior, IL2CPP, ARM64, optimizado para peso.");
        }

        /// <summary>
        /// Ícono de la app: el normal (cuadrado), el redondo y el adaptativo de Android 8+ (fondo liso + la cara
        /// reducida al centro, para que la máscara circular o redondeada del lanzador no corte ojos ni boca).
        /// </summary>
        static void ConfigureIcons()
        {
            var legacy = IconTexture("icono");
            var round = IconTexture("icono_redondo");
            var back = IconTexture("icono_fondo");
            var front = IconTexture("icono_frente");
            if (legacy == null || back == null || front == null)
            {
                Debug.LogWarning("[Alfredo] Faltan las imágenes del ícono en " + IconFolder);
                return;
            }
            var target = UnityEditor.Build.NamedBuildTarget.Android;
            PlayerSettings.SetIcons(UnityEditor.Build.NamedBuildTarget.Unknown, new[] { legacy }, IconKind.Any);
            SetIcons(target, UnityEditor.Android.AndroidPlatformIconKind.Legacy, legacy);
            SetIcons(target, UnityEditor.Android.AndroidPlatformIconKind.Round, round != null ? round : legacy);
            SetIcons(target, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, back, front);
        }

        static void SetIcons(UnityEditor.Build.NamedBuildTarget target, PlatformIconKind kind, params Texture2D[] layers)
        {
            var icons = PlayerSettings.GetPlatformIcons(target, kind);
            foreach (var icon in icons) icon.SetTextures(layers);
            PlayerSettings.SetPlatformIcons(target, kind, icons);
        }

        static Texture2D IconTexture(string name)
        {
            string path = $"{IconFolder}/{name}.png";
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return null;
            bool dirty = importer.textureType != TextureImporterType.Default || importer.mipmapEnabled
                || importer.textureCompression != TextureImporterCompression.Uncompressed || importer.npotScale != TextureImporterNPOTScale.None;
            if (dirty)
            {
                importer.textureType = TextureImporterType.Default;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.npotScale = TextureImporterNPOTScale.None;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>
        /// Android no admite "Both" como manejo de entrada. El juego usa la entrada clásica (Input) y el
        /// EventSystem estándar, así que se fija en "Input Manager (Old)" y se reinicia el editor.
        /// </summary>
        [MenuItem("Alfredo/5. Usar entrada clásica (reinicia Unity)", priority = 50)]
        public static void UseLegacyInput()
        {
            var settings = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0];
            var so = new SerializedObject(settings);
            var prop = so.FindProperty("activeInputHandler");
            if (prop == null) { Debug.LogError("[Alfredo] No se encontró activeInputHandler."); return; }
            if (prop.intValue == 0) { Debug.Log("[Alfredo] La entrada clásica ya está activa."); return; }
            prop.intValue = 0;
            so.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            EditorApplication.OpenProject(Directory.GetCurrentDirectory());
        }

        [MenuItem("Alfredo/3. Compilar APK", priority = 30)]
        public static void BuildApk() => Build(false);

        [MenuItem("Alfredo/4. Compilar e instalar en dispositivo", priority = 31)]
        public static void BuildAndRun() => Build(true);

        static void Build(bool run)
        {
            ConfigureAndroid();
            Directory.CreateDirectory("Builds");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { MenuSceneBuilder.ScenePath, GameSceneBuilder.ScenePath },
                locationPathName = ApkPath,
                target = BuildTarget.Android,
                options = BuildOptions.CompressWithLz4HC | (run ? BuildOptions.AutoRunPlayer : BuildOptions.None)
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result == BuildResult.Succeeded)
                Debug.Log($"[Alfredo] APK generado: {Path.GetFullPath(ApkPath)} ({report.summary.totalSize / (1024 * 1024)} MB)");
            else
                Debug.LogError("[Alfredo] La compilación falló: " + report.summary.result);
        }
    }
}
