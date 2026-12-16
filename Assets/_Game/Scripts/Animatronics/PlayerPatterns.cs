using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Alfredo
{
    /// <summary>
    /// Aprendizaje de los hábitos del jugador (lo usa Fausto). Es un modelo estadístico que se entrena en línea
    /// mientras juegas, en todas las noches:
    /// - Frecuencia de posiciones: el mapa se divide en celdas de 6 × 6 unidades y cada segundo suma una visita
    ///   a la celda donde estás (los escondites y ductos cuentan aparte, en su propia celda).
    /// - Rutas: cada vez que cambias de sala se anota la transición (de qué sala a cuál), una cadena de Markov.
    /// - Olvido gradual: los datos viejos pesan menos que los recientes, así se adapta si cambias de costumbres.
    /// Con eso predice a qué sala irás desde la última donde te vio y, dentro de ella, el punto donde más te
    /// detienes (elegido al azar según la frecuencia). Lo de las noches 5 y 6 pesa el doble y el rato recién
    /// aparecido en la Oficina no cuenta. Se guarda entre partidas (PlayerPrefs) y se borra con "Nueva partida".
    /// </summary>
    public class PlayerPatterns : MonoBehaviour
    {
        const string PrefKey = "alfredo.fausto_patrones";
        const float Cell = 6f;              // tamaño de celda (unidades del mundo)
        const float SampleEvery = 1f;       // una muestra por segundo
        const float Decay = 0.9993f;        // por muestra: la mitad del peso en ~16 minutos de juego
        const int MinSamples = 25;          // antes de esto no "sabe" nada todavía
        const float FaustoNightsWeight = 2f; // noches 5 y 6 (donde está Fausto): lo aprendido ahí pesa el doble
        const float SpawnGraceSeconds = 15f; // tras aparecer en la Oficina, ese rato ahí no cuenta como costumbre
        const string SpawnZone = "Oficina";

        // Reaparición: al empezar la noche o tras una captura el jugador aparece en la Oficina por obligación, no por
        // costumbre. Esas muestras no se anotan hasta que sale de la Oficina o pasan unos segundos.
        static float spawnGrace;
        public static void MarkSpawn() => spawnGrace = SpawnGraceSeconds;

        [System.Serializable] class CellData { public string zone; public int cx, cy; public float w; }
        [System.Serializable] class Edge { public string from, to; public float w; }
        [System.Serializable] class Model { public List<CellData> cells = new List<CellData>(); public List<Edge> edges = new List<Edge>(); public int samples; }

        static PlayerPatterns instance;
        public static PlayerPatterns Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("Patrones del jugador (aprendizaje)");
                    DontDestroyOnLoad(go);
                    instance = go.AddComponent<PlayerPatterns>();
                }
                return instance;
            }
        }

        Model model = new Model();
        readonly Dictionary<string, CellData> cellIndex = new Dictionary<string, CellData>();
        readonly Dictionary<string, Edge> edgeIndex = new Dictionary<string, Edge>();
        PlayerController player;
        string lastZone;
        float timer;
        int unsaved;

        public int Samples => model.samples;

        /// <summary>Se crea solo al cargar cualquier escena con jugador: aprende desde la noche 1.</summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            SceneManager.sceneLoaded += (s, m) => { if (Object.FindFirstObjectByType<PlayerController>() != null) _ = Instance; };
            if (Object.FindFirstObjectByType<PlayerController>() != null) _ = Instance;
        }

        /// <summary>"Nueva partida": olvida todo lo aprendido.</summary>
        public static void ResetLearning()
        {
            PlayerPrefs.DeleteKey(PrefKey);
            if (instance != null) { instance.model = new Model(); instance.Reindex(); }
        }

        void Awake()
        {
            Load();
            SceneManager.sceneLoaded += OnScene;
        }

        void OnDestroy() { SceneManager.sceneLoaded -= OnScene; Save(); }
        void OnApplicationPause(bool pause) { if (pause) Save(); }
        void OnApplicationQuit() => Save();

        void OnScene(Scene s, LoadSceneMode m) { player = null; lastZone = null; Save(); }

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null || !gm.IsPlaying) return;
            if (player == null) { player = FindFirstObjectByType<PlayerController>(); if (player == null) return; }
            var zones = MapZones.Instance;
            if (zones == null) return;

            // Rutas: cada cambio de sala es una transición.
            var z = zones.ZoneAt(player.Position);
            string zn = z != null ? z.name : null;
            if (zn != null && zn != lastZone)
            {
                if (lastZone != null) AddEdge(lastZone, zn, NightWeight());
                lastZone = zn;
            }
            if (spawnGrace > 0f)
            {
                spawnGrace -= Time.deltaTime;
                if (zn != SpawnZone) spawnGrace = 0f;   // ya salió de la Oficina: desde aquí todo cuenta
            }

            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = SampleEvery;
            if (zn == null) return;
            // Dentro de un ducto no se registra la posición (no "está" en la sala).
            if (player.IsHidden && player.CurrentHidingSpot != null && player.CurrentHidingSpot.IsVent) return;
            if (spawnGrace > 0f && zn == SpawnZone) return;   // recién aparecido en la Oficina
            AddVisit(zn, player.Position, NightWeight());
            if (++unsaved >= 30) Save(false);
        }

        static float NightWeight()
        {
            var gm = GameManager.Instance;
            return gm != null && gm.Night != null && gm.Night.night >= 5 ? FaustoNightsWeight : 1f;
        }

        void AddVisit(string zone, Vector2 p, float weight)
        {
            foreach (var c in model.cells) c.w *= Decay;
            foreach (var e in model.edges) e.w *= Decay;
            int cx = Mathf.FloorToInt(p.x / Cell), cy = Mathf.FloorToInt(p.y / Cell);
            string key = zone + "|" + cx + "|" + cy;
            if (!cellIndex.TryGetValue(key, out var cell))
            {
                cell = new CellData { zone = zone, cx = cx, cy = cy };
                model.cells.Add(cell);
                cellIndex[key] = cell;
            }
            cell.w += weight;
            model.samples++;
            // Limpieza: celdas que ya casi no pesan.
            if (model.samples % 120 == 0)
            {
                model.cells.RemoveAll(c => c.w < 0.05f);
                model.edges.RemoveAll(e => e.w < 0.05f);
                Reindex();
            }
        }

        void AddEdge(string from, string to, float weight)
        {
            string key = from + ">" + to;
            if (!edgeIndex.TryGetValue(key, out var e))
            {
                e = new Edge { from = from, to = to };
                model.edges.Add(e);
                edgeIndex[key] = e;
            }
            e.w += weight;
        }

        /// <summary>
        /// Predice dónde estará el jugador. Si se sabe en qué sala estuvo hace poco (fromZone), usa las rutas que
        /// suele tomar desde ahí (o quedarse); si no, la sala donde pasa más tiempo. Devuelve el punto más
        /// frecuentado de esa sala. False si todavía no hay datos suficientes.
        /// </summary>
        public bool TryPredict(string fromZone, out Vector2 point, out string zone)
        {
            point = Vector2.zero; zone = null;
            if (model.samples < MinSamples || model.cells.Count == 0) return false;

            var zoneWeight = new Dictionary<string, float>();
            foreach (var c in model.cells) zoneWeight[c.zone] = (zoneWeight.TryGetValue(c.zone, out var w) ? w : 0f) + c.w;

            if (!string.IsNullOrEmpty(fromZone))
            {
                // Siguiente sala más probable desde la última conocida (quedarse cuenta por lo que pasa ahí).
                float best = zoneWeight.TryGetValue(fromZone, out var stay) ? stay * 0.15f : 0f;
                zone = best > 0f ? fromZone : null;
                foreach (var e in model.edges)
                    if (e.from == fromZone && e.w > best) { best = e.w; zone = e.to; }
            }
            if (zone == null)
            {
                float best = 0f;
                foreach (var kv in zoneWeight) if (kv.Value > best) { best = kv.Value; zone = kv.Key; }
            }
            if (zone == null) return false;

            // Dentro de la sala, un punto al azar según cuánto lo frecuentas (no siempre el más visitado): los sitios
            // donde más paras salen más a menudo, pero no repite siempre el mismo.
            float total = 0f;
            foreach (var c in model.cells) if (c.zone == zone) total += c.w;
            if (total <= 0f) return false;
            float r = Random.value * total;
            CellData top = null;
            foreach (var c in model.cells)
            {
                if (c.zone != zone) continue;
                top = c;
                r -= c.w;
                if (r <= 0f) break;
            }
            if (top == null) return false;
            point = new Vector2((top.cx + 0.5f) * Cell, (top.cy + 0.5f) * Cell);
            return true;
        }

        void Reindex()
        {
            cellIndex.Clear(); edgeIndex.Clear();
            foreach (var c in model.cells) cellIndex[c.zone + "|" + c.cx + "|" + c.cy] = c;
            foreach (var e in model.edges) edgeIndex[e.from + ">" + e.to] = e;
        }

        void Load()
        {
            try
            {
                string json = PlayerPrefs.GetString(PrefKey, "");
                if (!string.IsNullOrEmpty(json)) model = JsonUtility.FromJson<Model>(json) ?? new Model();
            }
            catch { model = new Model(); }
            Reindex();
        }

        /// <summary>
        /// Guarda lo aprendido. El guardado periódico solo lo deja en memoria (PlayerPrefs.Save escribe en disco en el
        /// hilo principal y en Android traba un fotograma); se escribe al disco al pausar, salir o cambiar de escena.
        /// </summary>
        void Save(bool toDisk = true)
        {
            unsaved = 0;
            PlayerPrefs.SetString(PrefKey, JsonUtility.ToJson(model));
            if (toDisk) PlayerPrefs.Save();
        }
    }
}
