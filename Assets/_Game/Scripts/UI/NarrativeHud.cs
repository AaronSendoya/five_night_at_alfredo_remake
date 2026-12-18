using System.Collections;
using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Avisos breves de historia en el HUD (design/narrative/dialogue/hud-avisos.md), uno por momento y noche:
    /// - Noche 4: «Esta noche el teléfono no suena.» poco después de empezar, y la primera vez que entras al Cuarto
    ///   secreto «Al otro lado de las tablas, algo se queda quieto.».
    /// - Noche 5: «Esta vez nadie volvió a clavar las tablas.» al empezar, y cuando Fausto sale de su sala
    ///   «La sala del fondo se quedó vacía.».
    /// Solo muestra texto: no toca ninguna mecánica.
    /// </summary>
    public class NarrativeHud : MonoBehaviour
    {
        [SerializeField] PlayerController player;
        [SerializeField] float startDelay = 2.5f;

        GameManager gm;
        bool startShown, roomShown, faustoShown;

        void Start()
        {
            gm = GameManager.Instance;
            if (gm == null) { enabled = false; return; }
            gm.StateChanged += OnState;
            if (player != null) player.Warped += OnWarped;
            if (gm.Clock != null) gm.Clock.HourChanged += OnHour;
        }

        void OnDestroy()
        {
            if (gm != null)
            {
                gm.StateChanged -= OnState;
                if (gm.Clock != null) gm.Clock.HourChanged -= OnHour;
            }
            if (player != null) player.Warped -= OnWarped;
        }

        int NightNumber => gm != null && gm.Night != null ? gm.Night.night : 0;

        void OnState(GameState s)
        {
            if (s != GameState.Playing || startShown) return;
            startShown = true;
            if (NightNumber == 4) StartCoroutine(Later("Esta noche el teléfono no suena."));
            else if (NightNumber == 5) StartCoroutine(Later("Esta vez nadie volvió a clavar las tablas."));
        }

        void OnWarped(ZoneInfo zone)
        {
            if (roomShown || NightNumber != 4 || zone == null || zone.name != "Cuarto secreto") return;
            if (gm.State != GameState.Playing) return;
            roomShown = true;
            StartCoroutine(Later("Al otro lado de las tablas, algo se queda quieto.", 1.2f));
        }

        void OnHour(int hours)
        {
            if (faustoShown || NightNumber != 5 || gm.Night == null) return;
            if (hours < Mathf.CeilToInt(gm.Night.faustoFromHour)) return;
            faustoShown = true;
            StartCoroutine(Later("La sala del fondo se quedó vacía.", 0.5f));
        }

        IEnumerator Later(string text, float delay = -1f)
        {
            yield return new WaitForSeconds(delay < 0f ? startDelay : delay);
            if (gm != null && gm.State == GameState.Playing) HudMessages.Show(text);
        }
    }
}
