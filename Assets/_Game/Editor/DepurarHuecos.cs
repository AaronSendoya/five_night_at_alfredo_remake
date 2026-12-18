// ============================================================================================
// SOLO DEPURACIÓN (temporal). Menú «Alfredo/Depurar huecos (borrar)» para revisar los huecos de puerta en
// Play sin teclado: lleva al jugador delante de cada hueco, enciende la linterna, quema/repara fusibles,
// cierra las puertas de la oficina y guarda capturas en Capturas/. No forma parte del juego ni de la build
// (carpeta Editor). Se puede borrar este archivo sin afectar a nada.
// ============================================================================================
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace Alfredo.EditorTools
{
    static class DepurarHuecos
    {
        const string Root = "Alfredo/Depurar huecos (borrar)/";
        const BindingFlags F = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static string lastLabel = "juego";

        static DoorPortals.Portal[] Portals()
        {
            var dp = Object.FindFirstObjectByType<DoorPortals>();
            return dp == null ? null : typeof(DoorPortals).GetField("portals", F).GetValue(dp) as DoorPortals.Portal[];
        }

        static void Go(int i)
        {
            if (!EditorApplication.isPlaying) { Debug.LogWarning("[Depurar] Solo en Play"); return; }
            var ps = Portals(); var player = Object.FindFirstObjectByType<PlayerController>();
            if (ps == null || player == null || i >= ps.Length) return;
            var p = ps[i];
            Vector2 far = p.farDir; Facing f; Vector2 pos;
            float back = 3.2f;
            if (Mathf.Abs(far.x) > Mathf.Abs(far.y))
            {
                f = far.x > 0 ? Facing.Right : Facing.Left;
                pos = new Vector2(far.x > 0 ? p.hole.xMin - back : p.hole.xMax + back, p.hole.center.y - 1.2f);
            }
            else if (far.y > 0) { f = Facing.Up; pos = new Vector2(p.hole.center.x, p.hole.yMin - back); }
            else { f = Facing.Down; pos = new Vector2(p.hole.center.x, p.hole.yMax + back); }
            player.Teleport(pos, f);
            lastLabel = $"hueco{i + 1:00}";
            Debug.Log($"[Depurar] Hueco {i + 1}: {p.name}  jugador en {pos}");
        }

        [MenuItem(Root + "Hueco 01 Oficina-Arcade")] static void H1() => Go(0);
        [MenuItem(Root + "Hueco 02 Oficina-Comedor")] static void H2() => Go(1);
        [MenuItem(Root + "Hueco 03 Comedor-Mantenimiento")] static void H3() => Go(2);
        [MenuItem(Root + "Hueco 04 Escenario-Cocina")] static void H4() => Go(3);
        [MenuItem(Root + "Hueco 05 Escenario-Almacen")] static void H5() => Go(4);
        [MenuItem(Root + "Hueco 06 Telon-Cuarto secreto")] static void H6() => Go(5);
        [MenuItem(Root + "Hueco 07 Arcade-Escenario")] static void H7() => Go(6);
        [MenuItem(Root + "Hueco 08 Cocina-Despensa")] static void H8() => Go(7);
        [MenuItem(Root + "Hueco 09 Cuarto secreto-Sala clausurada")] static void H9() => Go(8);
        [MenuItem(Root + "Hueco 10 Entrada-Escenario")] static void H10() => Go(9);
        [MenuItem(Root + "Hueco 11 Escenario-Entrada")] static void H11() => Go(10);
        [MenuItem(Root + "Hueco 12 Comedor-Escenario")] static void H12() => Go(11);
        [MenuItem(Root + "Hueco 13 Escenario-Comedor")] static void H13() => Go(12);
        [MenuItem(Root + "Hueco 14 Cuarto secreto-Telon")] static void H14() => Go(13);
        [MenuItem(Root + "Hueco 15 Sala clausurada-Cuarto secreto")] static void H15() => Go(14);

        [MenuItem(Root + "Linterna encender-apagar")]
        static void Torch()
        {
            var fl = Object.FindFirstObjectByType<Flashlight>();
            if (fl == null) return;
            bool on = !fl.IsOn;
            if (on) fl.Give();   // batería llena para las pruebas
            typeof(Flashlight).GetProperty("IsOn", F).SetValue(fl, on);
            Debug.Log("[Depurar] Linterna " + (fl.IsOn ? "encendida" : "apagada"));
        }

        [MenuItem(Root + "Quemar fusible")] static void Burn() => PowerSystem.Instance?.BurnRandomFuse();
        [MenuItem(Root + "Reparar fusibles")] static void Repair() { if (PowerSystem.Instance != null) for (int i = 0; i < 4; i++) PowerSystem.Instance.RepairOne(); }
        [MenuItem(Root + "Congelar animatronicos")] static void Freeze() { AnimatronicBrain.DebugFreeze = !AnimatronicBrain.DebugFreeze; Debug.Log("[Depurar] Congelados=" + AnimatronicBrain.DebugFreeze); }

        static void Door(int n)
        {
            var doors = Object.FindObjectsByType<OfficeDoor>(FindObjectsSortMode.None);
            foreach (var d in doors)
                if ((n == 1 && d.DoorName.ToLower().Contains("arcade")) || (n == 2 && d.DoorName.ToLower().Contains("comedor"))) d.Toggle();
        }
        [MenuItem(Root + "Puerta al arcade abrir-cerrar")] static void D1() => Door(1);
        [MenuItem(Root + "Puerta al comedor abrir-cerrar")] static void D2() => Door(2);

        [MenuItem(Root + "Saltar corto (boton Saltar del juego)")]
        static void SkipCine()
        {
            foreach (var c in Object.FindObjectsByType<CinematicBase>(FindObjectsSortMode.None))
                if (typeof(CinematicBase).GetField("skipButton", F).GetValue(c) is Button b && b != null && b.gameObject.activeInHierarchy) b.onClick.Invoke();
        }

        [MenuItem(Root + "Captura")]
        static void Shot()
        {
            System.IO.Directory.CreateDirectory("Capturas");
            var fl = Object.FindFirstObjectByType<Flashlight>();
            string luz = fl != null && fl.IsOn ? "linterna" : "sinlinterna";
            string pw = PowerSystem.Instance != null && !PowerSystem.Instance.HasLight ? "_apagon" : "";
            string file = $"Capturas/{lastLabel}_{luz}{pw}_{System.DateTime.Now:HHmmss}.png";
            ScreenCapture.CaptureScreenshot(file);
            Debug.Log("[Depurar] Captura: " + file);
        }
            // ---- Recorrido automático: cada hueco con la linterna apagada y encendida (y opcionalmente en apagón) ----
        static readonly System.Collections.Generic.List<(float wait, System.Action act)> steps = new System.Collections.Generic.List<(float, System.Action)>();
        static double nextAt;

        static void SetTorch(bool on)
        {
            var fl = Object.FindFirstObjectByType<Flashlight>();
            if (fl == null) return;
            if (on) fl.Give();
            typeof(Flashlight).GetProperty("IsOn", F).SetValue(fl, on);
        }

        static void Tour(bool blackout)
        {
            if (!EditorApplication.isPlaying) return;
            steps.Clear();
            AnimatronicBrain.DebugFreeze = true;
            if (blackout) steps.Add((0.1f, () => { for (int k = 0; k < 12 && PowerSystem.Instance.HasLight; k++) PowerSystem.Instance.BurnRandomFuse(); }));
            var ps = Portals();
            for (int i = 0; i < ps.Length; i++)
            {
                int n = i;
                steps.Add((0.2f, () => { Go(n); SetTorch(false); }));
                steps.Add((1.2f, Shot));
                steps.Add((0.3f, () => SetTorch(true)));
                steps.Add((0.8f, Shot));
            }
            steps.Add((0.5f, () => { SetTorch(false); Debug.Log("[Depurar] Recorrido terminado"); }));
            nextAt = EditorApplication.timeSinceStartup + steps[0].wait;
            EditorApplication.update -= Tick;
            EditorApplication.update += Tick;
        }

        static void Tick()
        {
            if (!EditorApplication.isPlaying || steps.Count == 0) { EditorApplication.update -= Tick; steps.Clear(); return; }
            if (EditorApplication.isPaused || EditorApplication.timeSinceStartup < nextAt) return;
            var s = steps[0]; steps.RemoveAt(0);
            try { s.act(); } catch (System.Exception e) { Debug.LogException(e); }
            if (steps.Count > 0) nextAt = EditorApplication.timeSinceStartup + steps[0].wait;
        }

        // Las pruebas pueden terminar una noche sola (el reloj sigue corriendo) y desbloquear la siguiente.
        [MenuItem(Root + "Restaurar progreso (noche 1 desbloqueada)")]
        static void RestoreProgress()
        {
            PlayerPrefs.SetInt("alfredo.unlocked_night", 1);
            PlayerPrefs.Save();
            Debug.Log("[Depurar] Progreso restaurado: noches desbloqueadas = 1");
        }

        [MenuItem(Root + "Recorrido con luz")] static void TourLight() => Tour(false);
        [MenuItem(Root + "Recorrido en apagon")] static void TourDark() => Tour(true);
    }
}
