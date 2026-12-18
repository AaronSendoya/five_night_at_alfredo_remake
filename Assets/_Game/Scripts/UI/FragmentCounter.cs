using UnityEngine;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>
    /// Contador temporal de fragmentos en el HUD («Fragmentos 7/25 · Clave 3/12»). Aparece unos segundos cada vez que se
    /// recoge uno y al empezar cada noche, y luego se desvanece.
    /// </summary>
    [RequireComponent(typeof(Text))]
    public class FragmentCounter : MonoBehaviour
    {
        [SerializeField] float showSeconds = 5f;
        [SerializeField] float startSeconds = 4f;
        [SerializeField] float fadeSeconds = 0.8f;

        Text text;
        Color baseColor;
        float timer;
        GameManager gm;

        void Awake()
        {
            text = GetComponent<Text>();
            baseColor = text.color;
            SetAlpha(0f);
        }

        void OnEnable() => SaveSystem.FragmentFound += OnFound;

        void OnDisable()
        {
            SaveSystem.FragmentFound -= OnFound;
            if (gm != null) gm.StateChanged -= OnState;
        }

        void Start()
        {
            gm = GameManager.Instance;
            if (gm != null) gm.StateChanged += OnState;
        }

        bool startShown;
        void OnState(GameState s) { if (s == GameState.Playing && !startShown) { startShown = true; Show(startSeconds); } }

        void OnFound(int id) => Show(showSeconds);

        void Show(float seconds)
        {
            text.text = $"Fragmentos {SaveSystem.FoundCount}/{SaveSystem.FragmentCount}  ·  Clave {SaveSystem.CoreCount}/{SaveSystem.CoreTotal}";
            timer = seconds;
        }

        void Update()
        {
            if (timer <= 0f) return;
            timer -= Time.deltaTime;
            SetAlpha(Mathf.Clamp01(timer / fadeSeconds));
        }

        void SetAlpha(float a) { var c = baseColor; c.a *= a; text.color = c; }
    }
}
