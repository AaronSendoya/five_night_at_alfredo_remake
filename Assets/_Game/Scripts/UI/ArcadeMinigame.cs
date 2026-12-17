using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>
    /// Minijuego de la máquina del arcade (rm_minijuego_pizza del original): atrapa las pizzas que caen.
    /// Cada pizza suma 10 puntos y con 100 se gana un fusible. Se juega arrastrando el dedo (o con
    /// A/D y las flechas en el editor). Si se escapan 3 pizzas, se pierde la partida.
    /// Mientras se juega, los animatrónicos no ven ni pueden atrapar al jugador, pero el reloj sigue.
    /// </summary>
    public class ArcadeMinigame : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] RectTransform playArea;
        [SerializeField] RectTransform catcher;
        [SerializeField] Image catcherImage;
        [SerializeField] Sprite[] idleFrames;
        [SerializeField] Sprite[] leftFrames;
        [SerializeField] Sprite[] rightFrames;
        [SerializeField] Sprite pizzaSprite;
        [SerializeField] Text scoreText;
        [SerializeField] Text livesText;
        [SerializeField] Text centerText;

        [SerializeField] int pointsPerPizza = 10;
        [SerializeField] int pointsToWin = 100;
        [SerializeField] int allowedMisses = 3;
        [SerializeField] float catcherSpeed = 1500f;
        [SerializeField] Vector2 pizzaSize = new Vector2(110f, 60f);
        [Tooltip("Segundos de instrucciones con cuenta atrás antes de que caiga la primera pizza")]
        [SerializeField] float introSeconds = 3f;

        [Header("Sonido de arcade de los 80")]
        [SerializeField] AudioClip startClip;
        [SerializeField] AudioClip pickupClip;
        [SerializeField] AudioClip missClip;
        [SerializeField] AudioClip winClip;
        [SerializeField] AudioClip loseClip;
        [SerializeField] AudioClip musicClip;
        [SerializeField, Range(0f, 1f)] float sfxVolume = 0.55f;
        [SerializeField, Range(0f, 1f)] float musicVolume = 0.45f;
        AudioSource sfxSource, musicSource;

        readonly List<RectTransform> pizzas = new List<RectTransform>();
        readonly List<float> pizzaSpeeds = new List<float>();
        readonly Stack<RectTransform> pool = new Stack<RectTransform>();

        PlayerController player;
        ArcadeMachine machine;
        int score;
        int misses;
        float spawnTimer;
        float endTimer;
        bool finished;
        bool won;
        float animTimer;
        int animFrame;
        float introTimer;   // > 0: se muestran las instrucciones y el juego aún no empieza
        float goTimer;      // "¡YA!" visible un instante al empezar
        int lastCount;

        public bool IsOpen => player != null;

        // El panel empieza desactivado desde el constructor de la escena (sin Awake: se ejecutaría al abrirlo).

        public void Open(PlayerController p, ArcadeMachine m)
        {
            player = p;
            machine = m;
            player.Lock(this);
            player.SetInArcade(true);
            panel.SetActive(true);
            score = 0; misses = 0; spawnTimer = 0.8f; finished = false; won = false; endTimer = 0f;
            foreach (var pz in pizzas) Recycle(pz);
            pizzas.Clear(); pizzaSpeeds.Clear();
            catcher.anchoredPosition = new Vector2(0f, catcher.anchoredPosition.y);
            introTimer = introSeconds; goTimer = 0f; lastCount = -1;
            RefreshTexts();
            EnsureAudio();
            musicSource.Stop();
            AudioManager.PlaySfx(Sfx.UiClick);
            if (introTimer > 0f) ShowIntro(); else StartPlaying();
        }

        /// <summary>Instrucciones con cuenta atrás: no cae ninguna pizza ni se mueve el jugador hasta que termina.</summary>
        void ShowIntro()
        {
            int count = Mathf.CeilToInt(introTimer);
            if (count == lastCount) return;
            if (lastCount > 0) PlayArcade(pickupClip, 0.7f, 0.6f);   // tic de la cuenta atrás
            lastCount = count;
            centerText.text = "<size=38>Arrastra el dedo a izquierda o derecha\npara moverte y atrapar las pizzas.\n"
                            + $"Junta {pointsToWin} puntos. Si se te escapan {allowedMisses}, pierdes.</size>\n{count}";
        }

        void StartPlaying()
        {
            introTimer = 0f;
            goTimer = 0.7f;
            centerText.text = "¡YA!";
            if (startClip != null) PlayArcade(startClip, 1f); else AudioManager.PlaySfx(Sfx.UiClick);
            if (musicClip != null)
            {
                musicSource.clip = musicClip;
                musicSource.volume = musicVolume * SaveSystem.MusicVolume;
                musicSource.time = 0f;
                musicSource.PlayDelayed(startClip != null ? startClip.length * 0.8f : 0f);
            }
        }

        /// <summary>Las fuentes de sonido van fuera del panel: así la fanfarria de victoria no se corta al cerrarse.</summary>
        void EnsureAudio()
        {
            if (sfxSource != null) return;
            var go = new GameObject("Sonido del minijuego");
            sfxSource = go.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            musicSource = go.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
        }

        void PlayArcade(AudioClip clip, float pitch, float volume = 1f)
        {
            if (clip == null || sfxSource == null) return;
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, sfxVolume * volume * SaveSystem.SfxVolume);
        }

        void OnDestroy()
        {
            if (sfxSource != null) Destroy(sfxSource.gameObject);
        }

        /// <summary>Botón Salir (o fin de la partida).</summary>
        public void Close()
        {
            if (!IsOpen) return;
            foreach (var pz in pizzas) Recycle(pz);
            pizzas.Clear(); pizzaSpeeds.Clear();
            panel.SetActive(false);
            if (musicSource != null) musicSource.Stop();
            var p = player;
            player = null;
            p.SetInArcade(false);
            p.Unlock(this);
            if (machine != null) machine.Finished(won, p);
            machine = null;
        }

        void Update()
        {
            if (!IsOpen) return;
            var gm = GameManager.Instance;
            if (gm == null || gm.State != GameState.Playing) { Close(); return; }
            if (gm.IsPaused) return;
            if (!PowerSystem.Instance.HasLight)
            {
                HudMessages.Show("Se cortó la luz: la máquina se apagó");
                Close();
                return;
            }
            float dt = Time.deltaTime;

            if (finished)
            {
                endTimer -= dt;
                if (endTimer <= 0f) Close();
                return;
            }

            if (introTimer > 0f)
            {
                introTimer -= dt;
                if (introTimer > 0f) { ShowIntro(); return; }
                StartPlaying();
            }
            if (goTimer > 0f) { goTimer -= dt; if (goTimer <= 0f && !finished) centerText.text = ""; }

            float half = playArea.rect.width * 0.5f - catcher.rect.width * 0.5f;
            float dir = MoveInput(out float targetX, out bool hasTarget);
            Vector2 cp = catcher.anchoredPosition;
            float before = cp.x;
            if (hasTarget) cp.x = Mathf.MoveTowards(cp.x, targetX, catcherSpeed * dt);
            else cp.x += dir * catcherSpeed * dt;
            cp.x = Mathf.Clamp(cp.x, -half, half);
            catcher.anchoredPosition = cp;
            Animate(cp.x - before, dt);

            spawnTimer -= dt;
            if (spawnTimer <= 0f)
            {
                float progress = score / (float)pointsToWin;
                spawnTimer = Random.Range(0.55f, 1.25f) * Mathf.Lerp(1f, 0.6f, progress);
                Spawn(Mathf.Lerp(330f, 560f, progress) * Random.Range(0.9f, 1.15f));
            }

            Rect catchRect = RectIn(catcher);
            catchRect.yMin = catchRect.yMax - catchRect.height * 0.55f; // cabeza, brazos y torso
            catchRect.xMin += catchRect.width * 0.12f; catchRect.xMax -= catchRect.width * 0.12f; // sin el margen transparente
            for (int i = pizzas.Count - 1; i >= 0; i--)
            {
                var pz = pizzas[i];
                var pos = pz.anchoredPosition;
                float step = pizzaSpeeds[i] * dt;
                pos.y -= step;
                pz.anchoredPosition = pos;
                Rect pr = RectIn(pz);
                pr.yMax += step; // barrido del fotograma: no se cuela entre dos cuadros si el móvil va lento
                if (pr.Overlaps(catchRect))
                {
                    score += pointsPerPizza;
                    // La moneda sube de tono mientras te acercas a ganar.
                    if (pickupClip != null) PlayArcade(pickupClip, 1f + 0.5f * Mathf.Clamp01(score / (float)pointsToWin));
                    else AudioManager.PlaySfx(Sfx.Pickup);
                    Remove(i);
                    RefreshTexts();
                    if (score >= pointsToWin) Finish(true);
                }
                else if (pos.y < -playArea.rect.height * 0.5f - pizzaSize.y)
                {
                    misses++;
                    if (missClip != null) PlayArcade(missClip, 1f); else AudioManager.PlaySfx(Sfx.Denied);
                    Remove(i);
                    RefreshTexts();
                    if (misses >= allowedMisses) Finish(false);
                }
                if (finished) break;
            }
        }

        float MoveInput(out float targetX, out bool hasTarget)
        {
            targetX = 0f;
            hasTarget = false;
            Vector2 screen = Vector2.zero;
            bool pressed = false;
            if (Input.touchCount > 0) { screen = Input.GetTouch(0).position; pressed = true; }
            else if (Input.GetMouseButton(0)) { screen = Input.mousePosition; pressed = true; }
            if (pressed && RectTransformUtility.ScreenPointToLocalPointInRectangle(playArea, screen, null, out Vector2 local)
                && local.y < playArea.rect.height * 0.5f)
            {
                targetX = local.x;
                hasTarget = true;
                return 0f;
            }
            float k = 0f;
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) k -= 1f;
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) k += 1f;
            return k;
        }

        void Animate(float dx, float dt)
        {
            var frames = Mathf.Abs(dx) < 0.5f ? idleFrames : dx < 0f ? leftFrames : rightFrames;
            if (frames == null || frames.Length == 0) return;
            animTimer -= dt;
            if (animTimer <= 0f) { animTimer = 0.1f; animFrame++; }
            catcherImage.sprite = frames == idleFrames ? frames[0] : frames[animFrame % frames.Length];
        }

        void Spawn(float speed)
        {
            RectTransform pz;
            if (pool.Count > 0) { pz = pool.Pop(); pz.gameObject.SetActive(true); }
            else
            {
                var go = new GameObject("Pizza", typeof(RectTransform), typeof(Image));
                pz = (RectTransform)go.transform;
                pz.SetParent(playArea, false);
                pz.sizeDelta = pizzaSize;
                var img = go.GetComponent<Image>();
                img.sprite = pizzaSprite;
                img.preserveAspect = true;
                img.raycastTarget = false;
            }
            float half = playArea.rect.width * 0.5f - pizzaSize.x * 0.5f;
            pz.anchoredPosition = new Vector2(Random.Range(-half, half), playArea.rect.height * 0.5f + pizzaSize.y);
            pizzas.Add(pz);
            pizzaSpeeds.Add(speed);
        }

        void Remove(int i)
        {
            Recycle(pizzas[i]);
            pizzas.RemoveAt(i);
            pizzaSpeeds.RemoveAt(i);
        }

        void Recycle(RectTransform pz)
        {
            pz.gameObject.SetActive(false);
            pool.Push(pz);
        }

        void Finish(bool victory)
        {
            finished = true;
            won = victory;
            endTimer = 1.8f;
            centerText.text = victory ? "¡GANASTE!\nPremio: un fusible" : "FIN DEL JUEGO\nSe te escaparon 3 pizzas";
            if (musicSource != null) musicSource.Stop();
            var end = victory ? winClip : loseClip;
            if (end != null) PlayArcade(end, 1f, 1.2f);
            else AudioManager.PlaySfx(victory ? Sfx.PowerOn : Sfx.Denied);
        }

        void RefreshTexts()
        {
            scoreText.text = $"PUNTOS: {score} / {pointsToWin}";
            livesText.text = "FALLOS: " + new string('X', misses) + new string('-', Mathf.Max(0, allowedMisses - misses));
        }

        /// <summary>
        /// Rectángulo en el espacio local del área de juego. Se usa localPosition (no anchoredPosition) porque el
        /// jugador está anclado abajo y las pizzas al centro: con anchoredPosition la zona de captura quedaba
        /// media pantalla más arriba que el dibujo y las pizzas "se atrapaban" en el aire o atravesaban al jugador.
        /// </summary>
        Rect RectIn(RectTransform rt)
        {
            var r = rt.rect;
            Vector2 p = rt.localPosition;
            return new Rect(p + r.position, r.size);
        }
    }
}
