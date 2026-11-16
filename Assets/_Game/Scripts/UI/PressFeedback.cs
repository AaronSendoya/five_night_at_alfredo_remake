using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>
    /// Solo visual: al apretar un botón físico la tapa se hunde (sprite presionado) y el ícono baja un píxel.
    /// No toca la entrada: el botón sigue funcionando con su propio script (TouchButton o Button).
    /// </summary>
    public class PressFeedback : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] Image cap;
        [SerializeField] Sprite normalSprite;
        [SerializeField] Sprite pressedSprite;
        [SerializeField] RectTransform icon;
        [Tooltip("Cuánto baja el ícono al hundirse (unidades de interfaz: 1 píxel del dibujo = 4)")]
        [SerializeField] float iconDrop = 4f;

        Vector2 iconBase;
        bool down;

        void Awake() { if (icon != null) iconBase = icon.anchoredPosition; }

        public void OnPointerDown(PointerEventData e) => Set(true);
        public void OnPointerUp(PointerEventData e) => Set(false);
        public void OnPointerExit(PointerEventData e) => Set(false);
        void OnDisable() => Set(false);

        void Set(bool pressed)
        {
            if (down == pressed) return;
            down = pressed;
            if (cap != null && normalSprite != null && pressedSprite != null) cap.sprite = pressed ? pressedSprite : normalSprite;
            if (icon != null) icon.anchoredPosition = iconBase + (pressed ? Vector2.down * iconDrop : Vector2.zero);
        }
    }
}
