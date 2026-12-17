using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>
    /// Susto al ser atrapado, por impacto y no por temblor:
    /// 1) Cuadro de impacto: destello blanco y negro absoluto (limpia la retina).
    /// 2) Aparece encorvado y en penumbra, muy cerca, con la cabeza ladeada 20°.
    /// 3) Se abalanza: la escala salta a 1,35 de golpe con el cuadro iluminado.
    /// 4) Mantiene el primer plano con un espasmo vertical rapidísimo, alternando cada 2 cuadros con la
    ///    versión invertida de alto contraste; estática de TV encima; aberración cromática y ojo de pez
    ///    que decaen en 0,4 s.
    /// 5) Encima, efectos que sí afectan a la UI (el post-procesado solo toca la cámara, no esta imagen):
    ///    cortes de glitch horizontales teñidos de rojo o cian, parpadeo de luz como
    ///    de foco que falla, pulso rojo en el destello, segunda embestida al final y vibración del teléfono.
    /// Los cuadros vienen del arte del juego (sp_susto_*: penumbra, iluminado, invertido). Si un
    /// animatrónico no los tiene, se usa su sprite de siempre con el mismo movimiento.
    /// </summary>
    public class JumpscareFx : MonoBehaviour
    {
        [SerializeField] GameObject panel;
        [SerializeField] Image face;
        [SerializeField] Image flash;
        [SerializeField] RawImage staticNoise;
        [SerializeField] Text subtitle;

        [Header("Tiempos (s)")]
        [SerializeField] float impactFrame = 0.03f;
        [SerializeField] float crouch = 0.08f;
        [SerializeField] float lunge = 0.08f;
        [SerializeField] float spasm = 0.44f;
        [Header("Cámara")]
        [SerializeField] float lungeScale = 1.35f;
        [SerializeField] float tiltDegrees = 20f;
        [SerializeField] float shakePixels = 14f;
        [SerializeField, Range(0f, 1f)] float staticAlpha = 0.18f;
        [Header("Terror extra")]
        [Tooltip("Salto horizontal de un corte de glitch (px)")]
        [SerializeField] float glitchPixels = 60f;
        [Tooltip("Probabilidad por cuadro de un corte de glitch (salto horizontal brusco)")]
        [SerializeField, Range(0f, 1f)] float glitchChance = 0.12f;
        [SerializeField] bool vibrate = true;

        Texture2D noiseTex;
        Color32[] noisePx;
        VolumeProfile profile;
        Volume volume;
        ChromaticAberration chroma;
        LensDistortion lens;
        Camera cam;
        bool hadPostFx;

        void Awake()
        {
            if (panel != null) panel.SetActive(false);
            if (subtitle != null) subtitle.text = "";
        }

        /// <summary>Muestra el susto durante 'seconds'. 'frames': penumbra, iluminado, invertido (1 a 3 cuadros).</summary>
        public void Show(Sprite[] frames, Sprite fallback, float seconds, string line = null)
        {
            // El panel es este mismo objeto y está oculto entre sustos: hay que activarlo antes de la corrutina.
            if (panel != null) panel.SetActive(true);
            if (!gameObject.activeInHierarchy) return;
            StopAllCoroutines();
            StartCoroutine(Routine(frames, fallback, seconds, line));
        }

        IEnumerator Routine(Sprite[] frames, Sprite fallback, float seconds, string line)
        {
            Sprite dim = Pick(frames, 0, fallback), lit = Pick(frames, 1, fallback), inv = Pick(frames, 2, lit);
            panel.SetActive(true);
            face.preserveAspect = true;
            face.sprite = dim;
            face.color = Color.white;
            var rt = face.rectTransform;
            Vector2 basePos = rt.anchoredPosition;
            if (subtitle != null) subtitle.text = "";
            EnsureNoise();
            SetupPostFx();

            float t = 0f;
            // 1) Cuadro de impacto: blanco invertido un instante, luego negro absoluto (la cara aún no se ve).
            face.enabled = false;
            while (t < impactFrame)
            {
                flash.color = t < impactFrame * 0.5f ? Color.white : Color.black;
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            flash.color = new Color(0f, 0f, 0f, 0f);
            face.enabled = true;

            // 2) Encorvado y en penumbra, ladeado.
            t = 0f;
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.Euler(0f, 0f, Random.value < 0.5f ? tiltDegrees : -tiltDegrees);
            rt.anchoredPosition = basePos + Vector2.down * 30f;
            SetPostFx(0f, 0f);
            while (t < crouch) { t += Time.unscaledDeltaTime; yield return null; }

            // 3) Se abalanza: escala de golpe, mandíbula abierta (cuadro iluminado), distorsión al máximo.
            float lungeStart = Time.unscaledTime;
            face.sprite = lit;
            rt.localScale = Vector3.one * lungeScale;
            rt.localRotation = Quaternion.identity;
            rt.anchoredPosition = basePos;
            SetPostFx(1f, -0.35f);
            flash.color = new Color(0.55f, 0f, 0f, 0.35f);   // pulso rojo que se apaga
#if UNITY_ANDROID || UNITY_IOS
            if (vibrate) Handheld.Vibrate();
#endif
            if (staticNoise != null) staticNoise.color = new Color(1f, 1f, 1f, staticAlpha);
            t = 0f;
            while (t < lunge)
            {
                t += Time.unscaledDeltaTime; UpdateNoise(); Decay(Time.unscaledTime - lungeStart);
                yield return null;
            }

            // 4) Espasmo: vibración vertical rapidísima + alternancia con la versión invertida cada 2 cuadros.
            t = 0f;
            int frame = 0;
            float total = Mathf.Max(seconds - impactFrame - crouch - lunge, spasm);
            while (t < total)
            {
                bool inSpasm = t < spasm;
                int blink = (frame / 2) % 2;
                face.sprite = inSpasm && blink == 1 ? inv : lit;
                float amp = inSpasm ? shakePixels : shakePixels * 0.35f;
                float y = (frame % 2 == 0 ? 1f : -1f) * amp * Random.Range(0.6f, 1f);
                float x = Random.Range(-amp, amp) * 0.25f;
                // Corte de glitch: un salto horizontal brusco de un cuadro, teñido de rojo o cian (señal rota).
                bool glitch = Random.value < glitchChance;
                if (glitch) x += Random.Range(-1f, 1f) * glitchPixels;
                rt.anchoredPosition = basePos + new Vector2(x, y);
                float pulse = inSpasm ? Random.Range(0f, 0.05f) : 0f;
                // Segunda embestida en el último tramo: vuelve a acercarse de golpe.
                float late = Mathf.Clamp01((t - (total - 0.35f)) / 0.12f);
                rt.localScale = Vector3.one * (lungeScale + pulse + late * 0.18f);
                // Luz que falla: la cara parpadea entre iluminada y casi a oscuras.
                float lamp = inSpasm ? 1f : (Random.value < 0.07f ? 0.25f : 1f);
                face.color = glitch ? (Random.value < 0.5f ? new Color(1f, 0.35f, 0.35f) : new Color(0.45f, 1f, 1f)) * lamp
                                    : new Color(lamp, lamp, lamp, 1f);
                face.color = new Color(face.color.r, face.color.g, face.color.b, 1f);
                float red = Mathf.Max(0f, 0.35f - (Time.unscaledTime - lungeStart) * 0.8f) + late * 0.25f;
                flash.color = new Color(0.55f, 0f, 0f, red);
                if (staticNoise != null) staticNoise.color = new Color(1f, 1f, 1f, inSpasm ? staticAlpha : staticAlpha * 0.3f);
                UpdateNoise();
                Decay(Time.unscaledTime - lungeStart);
                if (subtitle != null && !string.IsNullOrEmpty(line) && t > spasm) subtitle.text = "\"" + line + "\"";
                frame++;
                t += Time.unscaledDeltaTime;
                yield return null;
            }

            rt.anchoredPosition = basePos;
            rt.localScale = Vector3.one;
            rt.localRotation = Quaternion.identity;
            face.color = Color.white;
            flash.color = new Color(0f, 0f, 0f, 0f);
            if (staticNoise != null) staticNoise.color = new Color(1f, 1f, 1f, 0f);
            if (subtitle != null) subtitle.text = "";
            TeardownPostFx();
            panel.SetActive(false);
        }

        static Sprite Pick(Sprite[] frames, int i, Sprite fallback) => frames != null && frames.Length > i && frames[i] != null ? frames[i] : fallback;

        // ---- Estática analógica ----
        void EnsureNoise()
        {
            if (staticNoise == null) return;
            if (noiseTex == null)
            {
                noiseTex = new Texture2D(160, 90, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Repeat };
                noisePx = new Color32[160 * 90];
                staticNoise.texture = noiseTex;
            }
            UpdateNoise();
        }

        void UpdateNoise()
        {
            if (noiseTex == null) return;
            for (int i = 0; i < noisePx.Length; i++)
            {
                byte v = (byte)Random.Range(0, 256);
                noisePx[i] = new Color32(v, v, v, (byte)(v > 110 ? 255 : 0));
            }
            noiseTex.SetPixels32(noisePx);
            noiseTex.Apply(false, false);
            // Desplaza las "líneas" para que no parezca una textura quieta.
            staticNoise.uvRect = new Rect(Random.value, Random.value, 1f, 1f);
        }

        // ---- Post-procesado (URP): aberración cromática y ojo de pez ----
        void SetupPostFx()
        {
            cam = Camera.main;
            if (cam == null) return;
            if (volume == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                chroma = profile.Add<ChromaticAberration>(true);
                lens = profile.Add<LensDistortion>(true);
                var go = new GameObject("Susto (post-procesado)");
                go.transform.SetParent(transform, false);
                go.layer = cam.gameObject.layer;
                volume = go.AddComponent<Volume>();
                volume.isGlobal = true;
                volume.priority = 100f;
                volume.sharedProfile = profile;
            }
            var data = cam.GetUniversalAdditionalCameraData();
            hadPostFx = data.renderPostProcessing;
            data.renderPostProcessing = true;
            volume.weight = 1f;
            SetPostFx(0f, 0f);
        }

        void SetPostFx(float chromaticAmount, float distortion)
        {
            if (chroma == null) return;
            chroma.intensity.Override(chromaticAmount);
            lens.intensity.Override(distortion);
            lens.scale.Override(1f);
        }

        /// <summary>Decae de 1,0 / -0,35 a 0 en 0,4 s desde el abalanzamiento.</summary>
        void Decay(float sinceLunge)
        {
            float k = 1f - Mathf.Clamp01(sinceLunge / 0.4f);
            SetPostFx(k, -0.35f * k);
        }

        void TeardownPostFx()
        {
            if (volume != null) volume.weight = 0f;
            if (cam != null) cam.GetUniversalAdditionalCameraData().renderPostProcessing = hadPostFx;
        }

        void OnDestroy()
        {
            if (profile != null) Destroy(profile);
            if (noiseTex != null) Destroy(noiseTex);
        }
    }
}
