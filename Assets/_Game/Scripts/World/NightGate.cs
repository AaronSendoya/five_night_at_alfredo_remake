using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Activa objetos solo desde cierta noche (y apaga otros). Lo usa la puerta de arriba del Cuarto secreto:
    /// hasta la noche 4 está tapiada (tablas en X del fondo, sin paso); desde la 5 se ve abierta y el par de pasos
    /// Cuarto secreto ↔ Sala clausurada funciona para el jugador y para los animatrónicos.
    /// Los objetos controlados se guardan desactivados en la escena: así ninguna ruta los cuenta antes de tiempo.
    /// </summary>
    public class NightGate : MonoBehaviour
    {
        [SerializeField] int fromNight = 5;
        [SerializeField] GameObject[] enableFromNight;
        [SerializeField] GameObject[] disableFromNight;

        public static bool IsOpen(int fromNight) => GameSession.SelectedNight >= fromNight;

        void Awake()
        {
            bool open = IsOpen(fromNight);
            if (enableFromNight != null)
                foreach (var go in enableFromNight) if (go != null) go.SetActive(open);
            if (disableFromNight != null)
                foreach (var go in disableFromNight) if (go != null) go.SetActive(!open);
        }
    }
}
