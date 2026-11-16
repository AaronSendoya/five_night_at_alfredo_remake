using System.Collections.Generic;
using UnityEngine;

namespace Alfredo
{
    /// <summary>
    /// La linterna que el guardia lleva en la mano, dibujada aparte del cuerpo para que gire 360°.
    /// El cuerpo usa los cuadros sin linterna; este objeto (hijo del sprite del cuerpo) se coloca en el puño de cada
    /// cuadro (tabla medida sobre el dibujo) y muestra uno de los 64 cuadros de la linterna ya girados en pixel art,
    /// así sus píxeles quedan alineados con los del personaje. De espaldas va detrás del cuerpo.
    /// La luz del juego nace en la lente (LensWorld) y apunta en el mismo ángulo.
    /// </summary>
    [DefaultExecutionOrder(200)]   // después de YSort y SpriteMotion: el orden de dibujo se ajusta al final
    public class HeldFlashlight : MonoBehaviour
    {
        [SerializeField] SpriteRenderer body;
        [SerializeField] SpriteRenderer held;
        [Tooltip("Cuadros de la linterna girada: 0 = hacia arriba, en sentido antihorario")]
        [SerializeField] Sprite[] angles;
        [Tooltip("Nombre de cada cuadro del cuerpo que lleva la linterna")]
        [SerializeField] string[] handSprites;
        [Tooltip("Puño de ese cuadro, en píxeles desde la esquina superior izquierda (esquina de píxel)")]
        [SerializeField] Vector2[] handPixels;
        [Tooltip("Del puño a la lente, en píxeles del dibujo")]
        [SerializeField] float lensPixels = 6f;
        const float PixelsPerUnit = 32f;

        readonly Dictionary<string, Vector2> hands = new Dictionary<string, Vector2>();
        Sprite lastSprite;
        bool lastHas;
        Vector2 lastLocal;

        /// <summary>Hacia dónde apunta (grados, 0 = arriba, antihorario), igual que la rotación Z de Unity.</summary>
        public float Angle { get; set; } = 180f;
        /// <summary>Se dibuja detrás del cuerpo (de espaldas).</summary>
        public bool Behind { get; set; }
        /// <summary>Lleva la linterna (antes de recogerla no se dibuja).</summary>
        public bool Visible { get; set; } = true;
        public bool HasHand => lastHas;

        void Awake() => BuildTable();

        void BuildTable()
        {
            hands.Clear();
            if (handSprites == null || handPixels == null) return;
            for (int i = 0; i < handSprites.Length && i < handPixels.Length; i++) hands[handSprites[i]] = handPixels[i];
        }

        /// <summary>Copia la configuración de otra linterna (la del jugador) sobre un cuerpo nuevo (el guardia del corto).</summary>
        public static HeldFlashlight CloneOnto(HeldFlashlight template, SpriteRenderer newBody)
        {
            var go = new GameObject("Linterna en la mano");
            go.transform.SetParent(newBody.transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sharedMaterial = template.held != null ? template.held.sharedMaterial : newBody.sharedMaterial;
            var h = newBody.gameObject.AddComponent<HeldFlashlight>();
            h.body = newBody; h.held = sr;
            h.angles = template.angles; h.handSprites = template.handSprites; h.handPixels = template.handPixels;
            h.lensPixels = template.lensPixels;
            h.BuildTable();
            return h;
        }

        /// <summary>Puño del cuadro actual en coordenadas locales del sprite del cuerpo.</summary>
        bool HandLocal(out Vector2 local)
        {
            local = Vector2.zero;
            var s = body != null ? body.sprite : null;
            if (s == null) return false;
            if (s == lastSprite) { local = lastLocal; return lastHas; }
            lastSprite = s;
            lastHas = hands.TryGetValue(s.name, out var px);
            if (lastHas)
            {
                // Pivote del cuerpo: abajo al centro. 32 píxeles por unidad.
                Rect r = s.rect;
                lastLocal = new Vector2((px.x - r.width * 0.5f) / PixelsPerUnit, (r.height - px.y) / PixelsPerUnit);
            }
            local = lastLocal;
            return lastHas;
        }

        static Vector2 Dir(float angle)
        {
            float a = angle * Mathf.Deg2Rad;
            return new Vector2(-Mathf.Sin(a), Mathf.Cos(a));
        }

        /// <summary>Puño en el mundo (si el cuadro actual no lo tiene, el centro del cuerpo).</summary>
        public Vector2 HandWorld
        {
            get
            {
                if (body == null) return transform.position;
                if (!HandLocal(out var local)) local = new Vector2(0f, 26f / PixelsPerUnit);
                return body.transform.TransformPoint(local);
            }
        }

        /// <summary>Lente en el mundo: de aquí sale la luz.</summary>
        public Vector2 LensWorld
        {
            get
            {
                float px = body != null ? body.transform.lossyScale.y / PixelsPerUnit : 0.134f;
                return HandWorld + Dir(Angle) * lensPixels * px;
            }
        }

        void LateUpdate()
        {
            if (held == null || body == null) return;
            bool hasHand = HandLocal(out var local);
            bool show = Visible && body.enabled && angles != null && angles.Length > 0 && hasHand;
            held.enabled = show;
            if (!show) return;
            held.transform.localPosition = local;
            held.transform.localRotation = Quaternion.identity;
            held.transform.localScale = Vector3.one;
            int n = angles.Length;
            int k = Mathf.RoundToInt(Mathf.Repeat(Angle, 360f) / (360f / n)) % n;
            held.sprite = angles[k];
            held.sortingLayerID = body.sortingLayerID;
            held.sortingOrder = body.sortingOrder + (Behind ? -1 : 1);
            held.color = body.color;
        }
    }
}
