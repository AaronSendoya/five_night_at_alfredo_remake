using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// En Android Unity limita el juego a 30 FPS si no se indica otra cosa. A 60 FPS los controles táctiles
    /// responden antes y el movimiento se ve más fluido. No cambia ninguna lógica: el juego ya usa deltaTime.
    /// </summary>
    static class FrameRateSetup
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Apply()
        {
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;
        }
    }
}
