using UnityEngine;

namespace Alfredo
{
    /// <summary>Progreso y opciones guardados en el dispositivo (funciona sin conexión).</summary>
    public static class SaveSystem
    {
        public const int MaxNight = 6;

        const string KeyUnlocked = "alfredo.unlocked_night";
        const string KeyCompleted = "alfredo.all_completed";
        const string KeyTutorial = "alfredo.tutorial_seen";
        const string KeyMusic = "alfredo.vol_music";
        const string KeyAmbience = "alfredo.vol_ambience";
        const string KeySfx = "alfredo.vol_sfx";

        const string KeyVersion = "alfredo.save_version";

        public static int UnlockedNight { get { Migrate(); return Mathf.Clamp(PlayerPrefs.GetInt(KeyUnlocked, 1), 1, MaxNight); } }
        public static bool AllNightsCompleted { get { Migrate(); return PlayerPrefs.GetInt(KeyCompleted, 0) == 1; } }

        /// <summary>
        /// Partidas guardadas con 4 noches: quien ya las había completado tiene la noche 5 desbloqueada
        /// (y aún no la completó). Se hace una sola vez.
        /// </summary>
        static void Migrate()
        {
            int v = PlayerPrefs.GetInt(KeyVersion, 1);
            if (v >= 3) return;
            if (v < 2 && PlayerPrefs.GetInt(KeyCompleted, 0) == 1)
            {
                PlayerPrefs.SetInt(KeyUnlocked, Mathf.Max(PlayerPrefs.GetInt(KeyUnlocked, 1), 5));
                PlayerPrefs.SetInt(KeyCompleted, 0);
            }
            // Partidas con 5 noches: quien completó la 5 tiene la noche 6 desbloqueada.
            if (PlayerPrefs.GetInt(KeyCompleted, 0) == 1)
            {
                PlayerPrefs.SetInt(KeyUnlocked, Mathf.Max(PlayerPrefs.GetInt(KeyUnlocked, 1), 6));
                PlayerPrefs.SetInt(KeyCompleted, 0);
            }
            PlayerPrefs.SetInt(KeyVersion, 3);
            PlayerPrefs.Save();
        }

        public static bool TutorialSeen
        {
            get => PlayerPrefs.GetInt(KeyTutorial, 0) == 1;
            set { PlayerPrefs.SetInt(KeyTutorial, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static float MusicVolume { get => PlayerPrefs.GetFloat(KeyMusic, 0.8f); set { PlayerPrefs.SetFloat(KeyMusic, value); PlayerPrefs.Save(); } }
        public static float AmbienceVolume { get => PlayerPrefs.GetFloat(KeyAmbience, 0.8f); set { PlayerPrefs.SetFloat(KeyAmbience, value); PlayerPrefs.Save(); } }
        public static float SfxVolume { get => PlayerPrefs.GetFloat(KeySfx, 1f); set { PlayerPrefs.SetFloat(KeySfx, value); PlayerPrefs.Save(); } }

        /// <summary>Al empezar una noche: queda guardada para que Continuar vuelva al inicio de esa noche.</summary>
        public static void MarkNightStarted(int night)
        {
            night = Mathf.Clamp(night, 1, MaxNight);
            if (night > UnlockedNight) PlayerPrefs.SetInt(KeyUnlocked, night);
            PlayerPrefs.Save();
        }

        public static void CompleteNight(int night)
        {
            if (night >= MaxNight) PlayerPrefs.SetInt(KeyCompleted, 1);
            int next = Mathf.Min(night + 1, MaxNight);
            if (next > UnlockedNight) PlayerPrefs.SetInt(KeyUnlocked, next);
            PlayerPrefs.Save();
        }

        /// <summary>Cortos ya vistos (se muestran una sola vez; Nueva partida los vuelve a mostrar).</summary>
        public static bool CinematicSeen(int night) => PlayerPrefs.GetInt("alfredo.cine_" + night, 0) == 1;
        public static void MarkCinematicSeen(int night) { PlayerPrefs.SetInt("alfredo.cine_" + night, 1); PlayerPrefs.Save(); }

        public static void ResetProgress()
        {
            PlayerPrefs.SetInt("alfredo.cine_5", 0);
            PlayerPatterns.ResetLearning();   // Fausto olvida tus costumbres
            PlayerPrefs.SetInt(KeyUnlocked, 1);
            PlayerPrefs.SetInt(KeyCompleted, 0);
            PlayerPrefs.SetInt(KeyTutorial, 0);
            PlayerPrefs.Save();
        }

        public static void SaveOptions() => PlayerPrefs.Save();
    }

    /// <summary>Datos que pasan del menú a la escena de juego.</summary>
    public static class GameSession
    {
        public static int SelectedNight = 1;
    }
}
