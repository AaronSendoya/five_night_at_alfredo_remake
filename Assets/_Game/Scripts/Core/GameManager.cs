using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Alfredo
{
    public enum GameState { Tutorial, Intro, Playing, Caught, Victory, GameOver, Cinematic }

    /// <summary>
    /// Estado de la partida. Corrige el sistema de vidas del original (no se mostraban, reiniciaban la
    /// noche y al llegar a 0 volvían a 3): ahora al perder una vida se reaparece en la oficina con el
    /// reloj intacto y al llegar a 0 aparece la pantalla de derrota.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] NightConfig[] nights;
        [SerializeField] NightClock clock;
        [SerializeField] PlayerController player;
        [SerializeField] AnimatronicDirector director;
        [SerializeField] PowerSystem power;
        [SerializeField] FuseSpawner fuseSpawner;
        [SerializeField] ScreenPanels screens;
        [SerializeField] ZoneCamera zoneCamera;
        [SerializeField] Transform playerSpawn;
        [Tooltip("Corto que se ve la primera vez que se entra a la noche 5")]
        [SerializeField] Night5Cinematic night5Cinematic;
        [Tooltip("Corto de inicio: el guardia llega a la pizzería (noche 1, después del periódico)")]
        [SerializeField] IntroCinematic introCinematic;
        [Tooltip("Cheque de pago al terminar la noche 6")]
        [SerializeField] PaycheckScreen paycheck;
        [Tooltip("Corto final tras el cheque: rama principal o alternativa según los fragmentos ★ encontrados")]
        [SerializeField] EndingCinematic endingCinematic;

        [SerializeField] int startingLives = 3;
        [SerializeField] float introSeconds = 4.5f;
        [SerializeField] float jumpscareSeconds = 2.2f;
        [Tooltip("Segundos tras el grito en que el animatrónico dice su frase")]
        [SerializeField] float lineDelay = 0.9f;
        [SerializeField] float respawnGraceSeconds = 6f;

        [Header("Sonido del susto (capas)")]
        [Tooltip("Silencio total antes del estruendo: multiplica el sobresalto")]
        [SerializeField] float preSilence = 0.1f;
        [Tooltip("Golpe físico grave y seco en el milisegundo 0")]
        [SerializeField] AudioClip impactClip;
        [Tooltip("Chillido mecánico: estática distorsionada + metal oxidado")]
        [SerializeField] AudioClip screechClip;
        [SerializeField, Range(0f, 1f)] float impactVolume = 1f;
        [SerializeField, Range(0f, 1f)] float screechVolume = 0.9f;
        [Tooltip("Volumen del grito propio del animatrónico encima de las capas")]
        [SerializeField, Range(0f, 1f)] float screamVolume = 1f;   // antes 0,7: en el teléfono el susto se oía flojo

        public GameState State { get; private set; } = GameState.Intro;
        public NightConfig Night { get; private set; }
        public NightClock Clock => clock;
        public int Lives { get; private set; }
        public bool IsPaused { get; private set; }
        public bool IsPlaying => State == GameState.Playing && !IsPaused;
        /// <summary>Quién atrapó al jugador la última vez (para el consejo de la pantalla de derrota).</summary>
        public AnimatronicId LastKiller { get; private set; }
        /// <summary>Consejo para la última muerte (depende de quién y cómo te atrapó).</summary>
        public string LastDeathTip { get; private set; } = "";

        public event Action<GameState> StateChanged;
        public event Action<bool> PauseChanged;

        void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;
            AudioListener.pause = false;
            TouchInput.ResetAll();
            int n = Mathf.Clamp(GameSession.SelectedNight, 1, nights.Length);
            Night = nights[n - 1];
            Lives = startingLives;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            SaveSystem.MarkNightStarted(Night.night);
            HudTips.ResetGap();
            clock.Setup(Night);
            power.Setup(Night);
            director.Setup(Night, player);
            fuseSpawner.Setup(Night, player);
            clock.SixAM += OnSixAM;
            NavGrid.Instance.IsWalkable(Vector2.zero); // construye la cuadrícula de rutas al cargar, no en mitad de la partida
            player.Teleport(playerSpawn.position, Facing.Down);
            PlayerPatterns.MarkSpawn();   // el aprendizaje de Fausto no cuenta la aparición en la Oficina
            zoneCamera.Snap();
            ControlLayout.ApplySaved();   // botones de acción como los dejó el jugador

            bool retry = GameSession.Retry;
            GameSession.Retry = false;
            if (Night.night == 1) StartCoroutine(NightOneOpening(retry));
            else StartCoroutine(IntroRoutine());
        }

        /// <summary>
        /// Noche 1 (matriz aprobada en G0): periódico → corto de llegada (se puede saltar) → tutorial (solo si no se
        /// ha visto) → panel de la noche → juego. Al reintentar tras un game over se va directo al panel.
        /// </summary>
        IEnumerator NightOneOpening(bool retry)
        {
            if (!retry)
            {
                yield return NewspaperIntro.Play();
                if (introCinematic != null)
                {
                    SetState(GameState.Cinematic);
                    yield return introCinematic.Play();
                }
            }
            if (!SaveSystem.TutorialSeen) { SetState(GameState.Tutorial); yield break; }   // FinishTutorial sigue al panel
            yield return IntroRoutine();
        }

        public void FinishTutorial()
        {
            if (State != GameState.Tutorial) return;
            SaveSystem.TutorialSeen = true;
            StartCoroutine(IntroRoutine());
        }

        /// <summary>Noche que empieza con el cortometraje del guardia: la 5, la noche en que Fausto sale («Cuatro noches... y sigo vivo»).</summary>
        const int CinematicNight = 5;

        IEnumerator IntroRoutine()
        {
            // Noche 5: siempre empieza con el corto, tanto al llegar desde la noche 4 como al elegirla en el menú
            // (se puede saltar con su botón).
            if (Night.night == CinematicNight && night5Cinematic != null)
            {
                SetState(GameState.Cinematic);
                yield return night5Cinematic.Play();
                SaveSystem.MarkCinematicSeen(CinematicNight);
            }
            SetState(GameState.Intro);
            AudioManager.PlaySfx(Sfx.NightStart);
            // El texto de la noche se queda lo suficiente para leerlo (unas 24 letras por segundo).
            yield return new WaitForSeconds(Mathf.Max(introSeconds, ScreenPanels.LoreFor(Night.night).Length / 24f));
            SetState(GameState.Playing);
            AudioManager.SetAmbience(true);
        }

        void SetState(GameState s)
        {
            State = s;
            StateChanged?.Invoke(s);
        }

        void OnSixAM()
        {
            if (State != GameState.Playing) return;
            SaveSystem.CompleteNight(Night.night);
            AudioManager.StopAllLoops();
            AudioManager.StopCreatureSources();   // la risa de Alfredo o la canción de Rufus no siguen sonando al amanecer
            AudioManager.SetAmbience(false);
            // Noche 6: primero llega el cheque de pago (con su propia música) y después la pantalla de victoria.
            if (Night.night == 6 && paycheck != null) { StartCoroutine(PaycheckRoutine()); return; }
            SetState(GameState.Victory);
            AudioManager.PlaySfx(Sfx.SixAM);
        }

        IEnumerator PaycheckRoutine()
        {
            SetState(GameState.Cinematic);
            AudioManager.SetTension(0f);
            yield return paycheck.Play();
            // Final: «Te encontré» si se reunieron 8 de los 12 fragmentos ★; si no, «Seis noches».
            if (endingCinematic != null)
            {
                endingCinematic.Alternate = SaveSystem.AlternateEnding;
                yield return endingCinematic.Play();
            }
            SetState(GameState.Victory);
        }

        public void PlayerCaught(AnimatronicBrain who)
        {
            if (State != GameState.Playing) return;
            StartCoroutine(CaughtRoutine(who));
        }

        IEnumerator CaughtRoutine(AnimatronicBrain who)
        {
            LastKiller = who.Id;
            LastDeathTip = DeathTips.For(who);
            SetState(GameState.Caught);
            // Micro-silencio: se cortan de golpe la música de tensión, el ambiente, los pasos y todo bucle.
            AudioManager.StopAllLoops();
            AudioManager.SetAmbience(false);
            AudioManager.SetTension(0f);
            AudioManager.CutEverything();
            if (preSilence > 0f) yield return new WaitForSecondsRealtime(preSilence);
            // Estruendo en capas: golpe grave + chillido mecánico + el grito propio del que te atrapó.
            AudioManager.PlayClip(impactClip, impactVolume);
            AudioManager.PlayClip(screechClip, screechVolume * (who.Id == AnimatronicId.Fausto ? 1f : 0.85f), who.Id == AnimatronicId.Fausto ? 0.8f : 1f);
            if (who.Scream != null) AudioManager.PlayClip(who.Scream, screamVolume);
            else if (impactClip == null && screechClip == null) AudioManager.PlaySfx(Sfx.Jumpscare);
            var line = who.NextDeathLine();
            // La frase entra cuando termina el grito (como mucho a los 3 s, para gritos largos).
            float screamLen = who.Scream != null ? who.Scream.length : (screechClip != null ? screechClip.length : 0f);
            float delay = Mathf.Clamp(screamLen, lineDelay, 3f);
            float total = line != null ? Mathf.Max(jumpscareSeconds, delay + line.length + 0.2f) : Mathf.Max(jumpscareSeconds, Mathf.Min(screamLen, 3.5f));
            screens.ShowJumpscare(who.JumpscareFrames, who.JumpscareSprite, total, who.LastDeathLineText);
            if (line != null)
            {
                yield return new WaitForSeconds(delay);
                AudioManager.PlayClip(line, 1f);
                yield return new WaitForSeconds(total - delay);
            }
            else yield return new WaitForSeconds(total);

            Lives--;
            if (Lives <= 0)
            {
                SetState(GameState.GameOver);
                yield break;
            }

            var fader = ScreenFader.Instance;
            if (fader != null) yield return fader.FadeOut(0.3f);
            player.ResetAfterCatch();
            player.Teleport(playerSpawn.position, Facing.Down);
            PlayerPatterns.MarkSpawn();
            director.ResetAll(respawnGraceSeconds);
            zoneCamera.ClearOverride();
            HudMessages.Show(Lives == 1 ? "Te queda 1 vida" : $"Te quedan {Lives} vidas");
            HudTips.Show(LastDeathTip, true);
            if (fader != null) yield return fader.FadeIn(0.5f);
            SetState(GameState.Playing);
            AudioManager.SetAmbience(true);
        }

        public void SetPaused(bool paused)
        {
            if (State != GameState.Playing && paused) return;
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            PauseChanged?.Invoke(paused);
        }

        public void Pause() => SetPaused(true);
        public void Resume() => SetPaused(false);

        void OnApplicationPause(bool paused)
        {
            if (paused) PlayerPrefs.Save();
            if (paused && State == GameState.Playing) SetPaused(true);
        }

        /// <summary>Reintentar tras un game over: en la noche 1 se salta el periódico y el corto (directo al panel).</summary>
        public void RetryNight() { GameSession.Retry = true; LoadNight(Night.night); }
        public void NextNight() => LoadNight(Mathf.Min(Night.night + 1, nights.Length));

        void LoadNight(int night)
        {
            GameSession.SelectedNight = night;
            LoadScene("Game");
        }

        public void GoToMenu() => LoadScene("Menu");

        void LoadScene(string sceneName)
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            AudioManager.StopAllLoops();
            SceneManager.LoadScene(sceneName);
        }
    }
}
