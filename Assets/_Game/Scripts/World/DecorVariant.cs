using System;
using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// Detalle decorativo que cambia sutilmente según la noche (easter egg): posición, giro, volteo, cuadro o
    /// visibilidad. Es determinista (solo depende de GameSession.SelectedNight) y no toca colisiones, rutas ni
    /// objetos interactivos: los decorados no tienen colisionador.
    /// </summary>
    public class DecorVariant : MonoBehaviour
    {
        [Serializable]
        public struct Pose
        {
            public Vector2 offset;   // unidades del mundo, sumadas a la posición base
            public float angle;      // grados
            public bool flipX;
            public int sprite;       // índice en 'sprites' (-1 = no cambia)
            public bool hidden;
        }

        [SerializeField] SpriteRenderer sr;
        [SerializeField] Sprite[] sprites;
        [Tooltip("Una entrada por noche (1, 2, 3...). Si hay menos que noches, se usa la última")]
        [SerializeField] Pose[] byNight;

        void Awake()
        {
            if (byNight == null || byNight.Length == 0) return;
            int i = Mathf.Clamp(GameSession.SelectedNight - 1, 0, byNight.Length - 1);
            var p = byNight[i];
            transform.localPosition += (Vector3)p.offset;
            transform.localRotation = Quaternion.Euler(0f, 0f, p.angle);
            if (sr == null) return;
            sr.flipX = p.flipX;
            if (sprites != null && p.sprite >= 0 && p.sprite < sprites.Length && sprites[p.sprite] != null) sr.sprite = sprites[p.sprite];
            sr.enabled = !p.hidden;
        }
    }
}
