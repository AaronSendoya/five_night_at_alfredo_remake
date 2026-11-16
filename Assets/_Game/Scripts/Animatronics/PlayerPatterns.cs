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
    /// detienes. Se guarda entre partidas (PlayerPrefs) y se borra con "Nueva partida".
    /// </summary>
    public class PlayerPatterns : MonoBehaviour
    {
        const string PrefKey = "alfredo.fausto_patrones";
        const float Cell = 6f;              // tamaño de celda (unidades del mundo)
        const float SampleEvery = 1f;       // una muestra por segundo
        const float Decay = 0.9993f;        // por muestra: la mitad del peso en ~16 minutos de juego
        const int MinSamples = 25;          // antes de esto no "sabe" nada todavía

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
                if (lastZone != null) AddEdge(lastZone, zn);
                lastZone = zn;
            }

            timer -= Time.deltaTime;
            if (timer > 0f) return;
            timer = SampleEvery;
            if (zn == null) return;
            // Dentro de un ducto no se registra la posición (no "está" en la sala).
            if (player.IsHidden && player.CurrentHidingSpot != null && player.CurrentHidingSpot.IsVent) return;
            AddVisit(zn, player.Position);
            if (++unsaved >= 30) Save();
        }

        void AddVisit(string zone, Vector2 p)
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
            cell.w += 1f;
            model.samples++;
            // Limpieza: celdas que ya casi no pesan.
            if (model.samples % 120 == 0)
            {
                model.cells.RemoveAll(c => c.w < 0.05f);
                model.edges.RemoveAll(e => e.w < 0.05f);
                Reindex();
            }
        }

        void AddEdge(string from, string to)
        {
            string key = from + ">" + to;
            if (!edgeIndex.TryGetValue(key, out var e))
            {
                e = new Edge { from = from, to = to };
                model.edges.Add(e);
                edgeIndex[key] = e;
            }
            e.w += 1f;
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

            CellData top = null;
            foreach (var c in model.cells) if (c.zone == zone && (top == null || c.w > top.w)) top = c;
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

        void Save()
        {
            unsaved = 0;
            PlayerPrefs.SetString(PrefKey, JsonUtility.ToJson(model));
            PlayerPrefs.Save();
        }
    }
}
