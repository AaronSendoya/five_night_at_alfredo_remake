using UnityEngine;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>Interfaz durante el juego: reloj, vidas, resistencia, batería, fusibles, botón Usar y avisos.</summary>
    public class HudView : MonoBehaviour
    {
        [Header("Referencias de juego")]
        [SerializeField] NightClock clock;
        [SerializeField] PlayerController player;
        [SerializeField] PlayerInteractor interactor;
        [SerializeField] Flashlight flashlight;
        [SerializeField] AnimatronicDirector director;
        [SerializeField] CameraMonitor monitor;

        [Header("Textos")]
        [SerializeField] Text clockText;
        [SerializeField] Text nightText;
        [SerializeField] Text livesText;
        [Header("Vidas en corazones (si está, reemplaza al texto)")]
        [SerializeField] RectTransform livesHearts;
        [SerializeField] Sprite heartSprite;
        [SerializeField] Vector2 heartSize = new Vector2(39f, 36f);
        [SerializeField] float heartGap = 8f;
        [SerializeField] Text fusesText;
        [SerializeField] Text powerText;
        [SerializeField] Text messageText;
        [SerializeField] Text zoneText;

        [Header("Barras")]
        [SerializeField] Image staminaFill;
        [SerializeField] Text staminaLabel;
        [SerializeField] Image noiseFill;
        [SerializeField] Text noiseLabel;
        [SerializeField] NoiseMeter noise;
        [SerializeField] Image batteryFill;
        [SerializeField] GameObject batteryGroup;
        [SerializeField] Image airFill;
        [Tooltip("Contador de espera: escondites bloqueados o el escondite/ventilación agotado")]
        [SerializeField] Text lockText;
        [SerializeField] GameObject airGroup;

        [Header("Controles")]
        [SerializeField] GameObject controlsRoot;
        [SerializeField] GameObject interactButton;
        [SerializeField] Text interactLabel;
        [SerializeField] Image interactProgress;
        [SerializeField] Image interactBackground;
        [SerializeField] GameObject flashlightButton;
        [SerializeField] GameObject crankButton;

        [Header("Íconos")]
        [SerializeField] Image interactIcon;
        [SerializeField] GameObject interactHint;
        [SerializeField] Sprite[] interactIcons;
        [SerializeField] Image flashlightIcon;
        [SerializeField] Sprite flashTurnOnIcon;
        [SerializeField] Sprite flashTurnOffIcon;
        [SerializeField] Image runBackground;
        [SerializeField] Image runIcon;
        [SerializeField] Image crankIcon;
        [SerializeField] Image crankBackground;
        [Header("Luces de estado de los botones (solo visual)")]
        [SerializeField] Image flashLed;
        [SerializeField] Image runLed;
        [SerializeField] Image crankLed;
        [SerializeField] Image useLed;
        [SerializeField] Sprite ledOff;
        [SerializeField] Sprite ledAmber;
        [SerializeField] Sprite ledGreen;
        [SerializeField] Sprite ledRed;

        // Tintes de la tapa de los botones físicos (la tapa es gris claro: el tinte la vuelve acero, rojo, etc.).
        static readonly Color Usable = new Color(0.56f, 0.57f, 0.58f, 0.95f);
        static readonly Color NotUsable = new Color(0.28f, 0.28f, 0.29f, 0.85f);
        static readonly Color StaminaOk = new Color(0.85f, 0.85f, 0.85f);
        static readonly Color UiFactory_Muted = new Color(0.75f, 0.75f, 0.75f);
        static readonly Color StaminaOut = new Color(0.8f, 0.2f, 0.2f);
        static readonly Color Active = new Color(0.95f, 0.34f, 0.26f, 0.98f);
        static readonly Color Idle = new Color(0.44f, 0.45f, 0.46f, 0.92f);

        float messageTimer;
        float clockRefresh;
        int shownNight = -1;

        void OnEnable()
        {
            HudMessages.Shown += ShowMessage;
            HidingSpot.Message += ShowMessage;
        }

        void OnDisable()
        {
            HudMessages.Shown -= ShowMessage;
            HidingSpot.Message -= ShowMessage;
        }

        void Start()
        {
            if (flashlight != null) flashlight.BatteryEmpty += () => ShowMessage("Batería agotada: mantén Manivela");
            PowerSystem.Instance.FuseBurned += () => ShowMessage("¡Se quemó un fusible!");
            if (messageText != null) messageText.text = "";
        }

        public void ShowMessage(string text)
        {
            if (messageText == null) return;
            messageText.text = text;
            // Los avisos cortos duran 3 s; los textos largos (easter eggs) lo justo para leerlos.
            messageTimer = Mathf.Clamp(text.Length * 0.065f, 3f, 7f);
        }

        readonly System.Collections.Generic.List<Image> hearts = new System.Collections.Generic.List<Image>();
        int shownLives = -1;

        /// <summary>Un corazón por vida, en fila desde la izquierda.</summary>
        void ShowHearts(int lives)
        {
            if (lives == shownLives) return;
            shownLives = lives;
            while (hearts.Count < lives)
            {
                var go = new GameObject("Corazon", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(livesHearts, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0f, 0.5f);
                rt.sizeDelta = heartSize;
                rt.anchoredPosition = new Vector2(hearts.Count * (heartSize.x + heartGap), 0f);
                var img = go.GetComponent<Image>();
                img.sprite = heartSprite;
                img.raycastTarget = false;
                hearts.Add(img);
            }
            for (int i = 0; i < hearts.Count; i++) hearts[i].gameObject.SetActive(i < lives);
        }

        int shownLivesText = int.MinValue;
        int shownFusesKey = int.MinValue;

        void Update()
        {
            var gm = GameManager.Instance;
            if (gm == null) return;
            bool playing = gm.State == GameState.Playing;
            bool showControls = playing && !(monitor != null && monitor.IsOpen);
            if (controlsRoot != null && controlsRoot.activeSelf != showControls) controlsRoot.SetActive(showControls);

            // Reloj y noche: solo se reescriben si cambian (antes se creaban dos textos nuevos en cada fotograma).
            clockRefresh -= Time.unscaledDeltaTime;
            if (clockRefresh <= 0f)
            {
                clockRefresh = 0.2f;
                string t = clock.DisplayTime;
                if (t != clockText.text) clockText.text = t;
            }
            if (shownNight != gm.Night.night) { shownNight = gm.Night.night; nightText.text = "Noche " + shownNight; }
            if (livesHearts != null) ShowHearts(gm.Lives);
            else if (livesText != null && shownLivesText != gm.Lives) { shownLivesText = gm.Lives; livesText.text = "Vidas: " + shownLivesText; }

            if (PowerSystem.Instance == null) return;
            int active = PowerSystem.Instance.ActiveFuses;
            // Solo se reescribe si cambia algún número (antes se creaba un texto nuevo en cada fotograma).
            int fusesKey = (player.Inventory.Fuses * 100 + player.Inventory.MaxFuses) * 100 + active;
            if (fusesKey != shownFusesKey)
            {
                shownFusesKey = fusesKey;
                fusesText.text = $"Fusibles: {player.Inventory.Fuses}/{player.Inventory.MaxFuses}   Panel: {active}/{PowerSystem.FuseCount}";
            }
            switch (PowerSystem.Instance.State)
            {
                case PowerState.On: powerText.text = "Luz: normal"; powerText.color = new Color(0.75f, 0.75f, 0.75f); break;
                case PowerState.Flickering: powerText.text = "Luz: fallando"; powerText.color = new Color(0.95f, 0.75f, 0.2f); break;
                default: powerText.text = PowerSystem.Instance.SwitchOn ? "Luz: APAGÓN" : "Luz: interruptor apagado"; powerText.color = new Color(0.9f, 0.25f, 0.25f); break;
            }
            if (zoneText != null) { var z = player.CurrentZone; zoneText.text = z != null ? z.name : ""; }

            staminaFill.fillAmount = player.Stamina01;
            staminaFill.color = player.IsExhausted ? StaminaOut : StaminaOk;
            if (staminaLabel != null) staminaLabel.text = player.IsExhausted ? "AGOTADO" : "RESISTENCIA";
            if (noise != null && noiseFill != null)
            {
                float n = noise.Noise01;
                noiseFill.fillAmount = Mathf.Max(0.02f, n);
                // verde -> amarillo -> rojo
                noiseFill.color = n < 0.55f ? Color.Lerp(new Color(0.3f, 0.85f, 0.35f), new Color(0.95f, 0.8f, 0.2f), n / 0.55f)
                                            : Color.Lerp(new Color(0.95f, 0.8f, 0.2f), new Color(0.92f, 0.15f, 0.12f), (n - 0.55f) / 0.45f);
                if (noiseLabel != null)
                {
                    noiseLabel.text = noise.IsLoud ? "¡RUIDO!" : "RUIDO";
                    noiseLabel.color = noise.IsLoud && Mathf.Repeat(Time.time, 0.5f) < 0.25f ? new Color(0.95f, 0.25f, 0.2f) : UiFactory_Muted;
                }
            }

            bool hasLight = flashlight != null && flashlight.HasFlashlight;
            if (batteryGroup != null) batteryGroup.SetActive(hasLight);
            if (hasLight) batteryFill.fillAmount = flashlight.Battery01;
            if (flashlightButton != null) flashlightButton.SetActive(hasLight && !player.IsHidden);
            if (crankButton != null) crankButton.SetActive(hasLight && !player.IsHidden);

            var spot = player.CurrentHidingSpot;
            UpdateLockCountdown();
            if (airGroup != null) airGroup.SetActive(spot != null);
            if (spot != null) airFill.fillAmount = spot.Air01;

            var target = interactor.Target;
            interactButton.SetActive(playing && target != null);
            if (interactHint != null) interactHint.SetActive(playing && target != null);
            if (ControlsEditor.Editing)
            {
                // Editando los controles: se ven los 4 botones para poder colocarlos.
                interactButton.SetActive(true);
                if (flashlightButton != null) flashlightButton.SetActive(true);
                if (crankButton != null) crankButton.SetActive(true);
                if (interactHint != null) interactHint.SetActive(false);
                return;
            }
            if (target != null)
            {
                bool usable = interactor.TargetUsable;
                interactLabel.text = interactor.Prompt;
                interactBackground.color = usable ? Usable : NotUsable;
                interactProgress.fillAmount = interactor.HoldProgress01;
                int icon = (int)target.Icon;
                if (interactIcons != null && icon < interactIcons.Length) interactIcon.sprite = interactIcons[icon];
                interactIcon.color = new Color(1f, 1f, 1f, usable ? 1f : 0.35f);
                SetLed(useLed, usable ? ledGreen : ledOff);
            }
            UpdateActionButtons();

            if (messageTimer > 0f)
            {
                messageTimer -= Time.deltaTime;
                if (messageTimer <= 0f) messageText.text = "";
            }

            UpdateTension(gm);
        }

        /// <summary>Muestra cuánto falta para volver a esconderse (bloqueo por abuso o escondite sin aire).</summary>
        void UpdateLockCountdown()
        {
            if (lockText == null) return;
            string txt = "";
            if (HidingSpot.Banned)
                txt = $"ESCONDITES BLOQUEADOS: {Mathf.CeilToInt(HidingSpot.BanLeft)} s";
            else
            {
                var last = HidingSpot.LastExhausted;
                if (last != null && last.CooldownLeft > 0f)
                    txt = $"RECUPERANDO AIRE: {Mathf.CeilToInt(last.CooldownLeft)} s";
            }
            if (lockText.text != txt) lockText.text = txt;
            lockText.enabled = txt.Length > 0;
        }

        void SetLed(Image led, Sprite s)
        {
            if (led != null && s != null && led.sprite != s) led.sprite = s;
        }

        /// <summary>Parpadeo de las luces (encendida la mitad del tiempo).</summary>
        static bool Blink(float hz) => Mathf.Repeat(Time.unscaledTime * hz, 1f) < 0.5f;

        void UpdateActionButtons()
        {
            // Luces de estado: linterna encendida (ámbar), corriendo (verde) o agotado (rojo parpadeando),
            // manivela cargando (ámbar parpadeando).
            if (flashlight != null) SetLed(flashLed, flashlight.IsOn ? ledAmber : ledOff);
            if (player != null) SetLed(runLed, player.IsExhausted ? (Blink(2.5f) ? ledRed : ledOff) : player.IsRunning ? ledGreen : ledOff);
            if (flashlight != null) SetLed(crankLed, flashlight.IsCranking ? (Blink(4f) ? ledAmber : ledOff) : ledOff);
            if (flashlight != null && flashlightIcon != null)
                flashlightIcon.sprite = flashlight.IsOn ? flashTurnOffIcon : flashTurnOnIcon;
            if (runBackground != null)
            {
                runBackground.color = player.IsRunning ? Active : Idle;
                runIcon.color = new Color(1f, 1f, 1f, player.IsExhausted ? 0.3f : 1f);
            }
            if (crankIcon != null && flashlight != null)
            {
                crankBackground.color = flashlight.IsCranking ? Active : Idle;
                if (flashlight.IsCranking) crankIcon.rectTransform.Rotate(0f, 0f, -300f * Time.deltaTime);
                else crankIcon.rectTransform.localRotation = Quaternion.identity;
            }
        }

        void UpdateTension(GameManager gm)
        {
            float t;
            if (gm.State != GameState.Playing) t = 0f;
            else if (player.IsHidden) t = 0.05f;
            else if (director.ActiveChases > 0) t = 1f;
            else
            {
                float d = director.NearestActiveDistance(player.Position);
                t = d < 25f ? Mathf.Lerp(0.6f, 0.15f, d / 25f) : 0.12f;
            }
            AudioManager.SetTension(t);
            // El latido solo aparece con un animatrónico cerca o persiguiéndote; escondido se calma.
            AudioManager.SetHeartbeat(player.IsHidden ? 0f : t);
        }
    }
}
