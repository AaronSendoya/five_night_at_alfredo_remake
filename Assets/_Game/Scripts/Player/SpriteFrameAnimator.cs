using UnityEngine;

namespace Alfredo
{
    /// <summary>Reproduce los cuadros de un sprite del original sin necesidad de un Animator.</summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteFrameAnimator : MonoBehaviour
    {
        public float fps = 8f;
        [Tooltip("Con 3 cuadros (parado, paso izq., paso der.) usa 0-1-0-2: un ciclo de caminata natural en vez de 0-1-2")]
        public bool walkCycleForThree = true;

        static readonly int[] ThreeCycle = { 0, 1, 0, 2 };

        SpriteRenderer sr;
        Sprite[] frames;
        int index;
        int step;          // posición en el ciclo (0..3 en una caminata de 4 tiempos); impar = pierna adelantada
        float time;
        bool playing;

        /// <summary>Cambió la dirección del personaje (no se avisa al pasar de caminar a correr).</summary>
        public event System.Action FramesChanged;
        /// <summary>Avanzó un cuadro; el parámetro es la posición en el ciclo (impar = pisada).</summary>
        public event System.Action<int> StepAdvanced;

        public SpriteRenderer Renderer => sr != null ? sr : sr = GetComponent<SpriteRenderer>();
        public bool IsPlaying => playing && frames != null && frames.Length > 1;
        /// <summary>Posición continua en el ciclo de caminata (0..CycleLength): sirve para sincronizar el rebote con las piernas.</summary>
        public float CyclePosition => step + Mathf.Clamp01(time);
        public int CycleLength => frames == null ? 1 : (walkCycleForThree && frames.Length == 3 ? ThreeCycle.Length : frames.Length);

        public void SetFrames(Sprite[] newFrames) => SetFrames(newFrames, true);

        /// <param name="isTurn">true si cambió la dirección (dispara el pequeño "giro" de SpriteMotion).</param>
        public void SetFrames(Sprite[] newFrames, bool isTurn)
        {
            if (newFrames == null || newFrames.Length == 0 || newFrames == frames) return;
            bool had = frames != null;
            frames = newFrames;
            if (had && isTurn) FramesChanged?.Invoke();
            step %= CycleLength;
            index = FrameFor(step);
            Renderer.sprite = frames[index];
        }

        /// <summary>Al empezar a caminar arranca casi en el primer paso: el personaje responde en cuanto se mueve.</summary>
        public void Play(bool play) => Play(play, 0.6f);

        /// <param name="startPhase">0 = muestra el primer cuadro completo (animaciones de un solo uso, como agacharse).</param>
        public void Play(bool play, float startPhase)
        {
            if (play == playing) return;
            playing = play;
            if (play)
            {
                time = Mathf.Clamp01(startPhase);
            }
            else
            {
                index = 0;
                step = 0;
                time = 0f;
                if (frames != null && frames.Length > 0) Renderer.sprite = frames[0];
            }
        }

        int FrameFor(int s)
        {
            if (frames == null || frames.Length == 0) return 0;
            if (walkCycleForThree && frames.Length == 3) return ThreeCycle[s % ThreeCycle.Length];
            return s % frames.Length;
        }

        void Update()
        {
            if (!playing || frames == null || frames.Length < 2) return;
            time += Time.deltaTime * fps;
            while (time >= 1f)
            {
                time -= 1f;
                step = (step + 1) % CycleLength;
                index = FrameFor(step);
                Renderer.sprite = frames[index];
                StepAdvanced?.Invoke(step);
            }
        }
    }
}
