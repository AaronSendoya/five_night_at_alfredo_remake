using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>
    /// Corto final, al terminar la noche 6 después del cheque (design/narrative/dialogue/cinematicas.md §3-4).
    /// Tramo común: a las 6:00 entra la luz de la mañana en la oficina; el guardia cruza el escenario (los cuatro,
    /// quietos, parecen solo trajes), pasa junto a la mesa de cumpleaños y llega a la puerta WELCOME. Sobre la caja
    /// registradora hay una sola mitad de la llave partida. Fausto ya está junto a la puerta, quieto, con un brillo
    /// de latón en la mano: la otra mitad.
    /// - Principal «Seis noches»: no se vuelve. Alguien abre desde fuera (clic de cerradura), «Solo fueron seis
    ///   noches...», sale al sol y la mano de Fausto baja con su media llave. Después, el periódico otra vez
    ///   (el ciclo empieza de nuevo) y «Lunes, 11:41 p. m.».
    /// - Alternativo «Te encontré» (8 de los 12 fragmentos ★): se vuelve, «Perdón por tardar...», da un paso,
    ///   «Te encontré.». Las dos mitades aparecen juntas sobre la caja, la puerta se abre sola, los ojos de Fausto se
    ///   apagan despacio y el zumbido del neón se corta. Epílogo: el dibujo de la entrada sin la cinta, «Alguien lo
    ///   notó.», y el teléfono que suena en la oficina vacía.
    /// Se puede saltar; saltar lleva al mismo estado final.
    /// </summary>
    public class EndingCinematic : CinematicBase
    {
        [SerializeField] Transform fausto;

        [Header("Sonido")]
        [SerializeField] AudioClip dawnAmbience;
        [SerializeField] AudioClip neonHum;
        [SerializeField] AudioClip musicBox;
        [SerializeField] AudioClip lockClick;
        [SerializeField] AudioClip doorClose;
        [SerializeField] AudioClip doorOpen;
        [SerializeField] AudioClip breath;
        [Tooltip("Llamada del guardia anterior: se usa solo su saludo («¿Hola? ¿Hola? Eh, hola otra vez.»)")]
        [SerializeField] AudioClip phoneCall;
        [SerializeField] Vector2 phoneCallWindow = new Vector2(0.95f, 3.95f);
        [SerializeField] string phoneCallText = "¿Hola? ¿Hola? Eh, hola otra vez.";

        [Header("Arte")]
        [Tooltip("0 = mitad con el ojo de la llave, 1 = mitad con los dientes")]
        [SerializeField] Sprite[] keyHalves;
        [SerializeField] Sprite epilogueDrawing;

        /// <summary>Rama alternativa «Te encontré». La decide GameManager antes de Play().</summary>
        public bool Alternate { get; set; }

        // Recorrido (px del mapa). Entrada: x -64 + px·1,0698, y 8416 + py.
        static readonly Vector2 OfficeDesk = new Vector2(656f, 1376f);
        static readonly Vector2 OfficeExit = new Vector2(944f, 470f);
        static readonly Vector2 StageLeft = new Vector2(302f, 4149f);
        static readonly Vector2 StageMid = new Vector2(1408f, 4149f);
        static readonly Vector2 StageRight = new Vector2(2480f, 4149f);
        static readonly Vector2 EntranceSide = new Vector2(2620f, 9630f);
        static readonly Vector2 EntranceTable = new Vector2(1690f, 9612f);
        static readonly Vector2 DoorFront = new Vector2(482f, 9196f);
        static readonly Vector2 DoorInside = new Vector2(482f, 9060f);
        static readonly Vector2 FaustoSpot = new Vector2(842f, 9180f);
        static readonly Vector2 Register = new Vector2(352f, 9368f);
        static readonly Color Morning = new Color(1f, 0.84f, 0.62f);
        static readonly Color NightBlue = new Color(0.5f, 0.58f, 0.85f);

        protected override string OverlayName => "Corto final";

        readonly List<GameObject> props = new List<GameObject>();
        readonly List<EyeGlow> glows = new List<EyeGlow>();
        Vector3 faustoHome;
        Quaternion faustoRot;
        Light2D faustoEyes;
        EyeGlow faustoGlow;
        bool faustoEyesWere;
        AudioSource boxSrc;
        Image picture, backdrop;

        protected override void OnBegin()
        {
            // Los cinco vuelven a su sitio: el escenario a la luz del día, Fausto en su sala hasta que aparece.
            var director = FindFirstObjectByType<AnimatronicDirector>();
            if (director != null) director.ResetAll(0f);
            glows.Clear();
            foreach (var g in FindObjectsByType<EyeGlow>(FindObjectsSortMode.None)) { glows.Add(g); g.Master = 0f; g.Flash = 0f; }
            if (fausto != null)
            {
                faustoHome = fausto.position; faustoRot = fausto.rotation;
                var eyes = fausto.Find("Ojos");
                faustoEyes = eyes != null ? eyes.GetComponent<Light2D>() : null;
                faustoEyesWere = faustoEyes != null && faustoEyes.enabled;
                if (faustoEyes != null) faustoEyes.enabled = false;
                faustoGlow = fausto.GetComponentInChildren<EyeGlow>(true);
            }
            boxSrc = gameObject.AddComponent<AudioSource>();
            backdrop = Stretch("Fondo del dibujo", screenFx).gameObject.AddComponent<Image>();
            backdrop.color = new Color(0.02f, 0.02f, 0.02f, 0f);
            backdrop.raycastTarget = false;
            var pic = Stretch("Dibujo del epilogo", screenFx);
            picture = pic.gameObject.AddComponent<Image>();
            picture.preserveAspect = true;
            picture.raycastTarget = false;
            picture.color = new Color(1f, 1f, 1f, 0f);
            pic.anchorMin = new Vector2(0.14f, 0.16f); pic.anchorMax = new Vector2(0.86f, 0.9f);
            pic.offsetMin = pic.offsetMax = Vector2.zero;
        }

        protected override void OnEnd()
        {
            foreach (var p in props) if (p != null) Destroy(p);
            props.Clear();
            foreach (var g in glows) if (g != null) { g.Master = 1f; g.Flash = 0f; }
            if (fausto != null) { fausto.position = faustoHome; fausto.rotation = faustoRot; }
            if (faustoEyes != null) faustoEyes.enabled = faustoEyesWere;
            if (boxSrc != null) Destroy(boxSrc);
            if (lamp != null) lamp.enabled = false;
        }

        protected override IEnumerator Scene()
        {
            // ---------- F1 · Las 6:00: la oficina se abre y entra la luz ----------
            globalLight.intensity = 0.28f; globalLight.color = NightBlue;
            Place(Gm(OfficeDesk.x, OfficeDesk.y), Facing.Up);
            Frame(new Vector2(0f, 1.4f), orthoSize - 0.5f, snap: true);
            SetFlashlight(true);
            AudioManager.PlaySfx(Sfx.SixAM);
            yield return FadeTo(0f, 1.6f);
            foreach (var d in OfficeDoor.All) if (d != null && d.IsClosed) d.SetClosed(false, true);
            if (dawnAmbience != null) { ambSrc.clip = dawnAmbience; ambSrc.Play(); StartCoroutine(Volume(ambSrc, 0.5f, 4f)); }
            yield return Daylight(0.9f, 4f);
            if (breath != null) fxSrc.PlayOneShot(breath, 0.7f);
            yield return Look(Facing.Down, 1.2f);
            AudioManager.PlaySfx(Sfx.FlashlightOn, 0.6f);
            SetFlashlight(false);
            yield return Wait(0.6f);
            Frame(new Vector2(0f, 2f), orthoSize);
            yield return WalkTo(Gm(OfficeExit.x, OfficeExit.y));
            if (skip) yield break;
            yield return FadeTo(1f, 0.6f);

            // ---------- F2 · Escenario: cuatro trajes quietos con la luz de la mañana ----------
            Place(Gm(StageLeft.x, StageLeft.y), Facing.Right);
            Frame(new Vector2(0f, 3.2f), orthoSize + 0.5f, snap: true);
            yield return FadeTo(0f, 0.7f);
            yield return WalkTo(Gm(StageMid.x, StageMid.y), 0.9f);
            if (skip) yield break;
            yield return Look(Facing.Up, 1.6f);         // se detiene un momento frente al escenario
            yield return WalkTo(Gm(StageRight.x, StageRight.y), 0.9f);
            if (skip) yield break;
            yield return FadeTo(1f, 0.6f);

            // ---------- F3 · Entrada: la mesa de cumpleaños ----------
            Place(Gm(EntranceSide.x, EntranceSide.y), Facing.Left);
            Frame(new Vector2(0f, 2.4f), orthoSize, snap: true);
            yield return FadeTo(0f, 0.7f);
            yield return WalkTo(Gm(EntranceTable.x, EntranceTable.y), 0.9f);
            if (skip) yield break;
            yield return WalkTo(Gm(EntranceTable.x - 260f, EntranceTable.y - 120f), 0.6f);   // afloja el paso junto a la mesa
            if (skip) yield break;

            // ---------- F4 · La puerta WELCOME y media llave sobre la caja ----------
            if (neonHum != null) { ambSrc.clip = neonHum; ambSrc.volume = 0f; ambSrc.loop = true; ambSrc.Play(); StartCoroutine(Volume(ambSrc, 0.22f, 2f)); }
            yield return WalkTo(Gm(DoorFront.x, DoorFront.y), 0.9f);
            if (skip) yield break;
            Face(Facing.Up);
            yield return Wait(0.8f);
            var keyA = KeyHalf(0, Gm(Register.x, Register.y));
            var keyB = KeyHalf(1, Gm(Register.x, Register.y) + new Vector2(0.75f, -0.02f));
            keyB.gameObject.SetActive(false);
            Hold(Gm(Register.x + 40f, Register.y - 30f), 3.2f);
            yield return Wait(2.6f);
            Frame(new Vector2(0.9f, 1.8f), orthoSize - 2.2f, snap: true);

            // ---------- F5 · El anfitrión: Fausto ya está ahí ----------
            SpriteRenderer glint = null;
            if (fausto != null)
            {
                fausto.position = Gm(FaustoSpot.x, FaustoSpot.y);
                var brain = fausto.GetComponent<FaustoBrain>();
                if (brain != null) brain.Motor.Face(Facing.Down);
                if (faustoGlow != null) { faustoGlow.Master = 0.55f; faustoGlow.Flash = 0f; }
                if (faustoEyes != null) faustoEyes.enabled = true;
                // En la palma, a la altura de un niño, brilla un instante algo de latón: la otra mitad.
                glint = KeyHalf(1, (Vector2)fausto.position + new Vector2(-0.95f, 1.25f));
            }
            yield return Look(Facing.Up, 0.6f);
            yield return Look(Facing.Right, 0.4f);
            if (musicBox != null) { boxSrc.clip = musicBox; boxSrc.volume = 0.45f * SaveSystem.SfxVolume; boxSrc.Play(); StartCoroutine(CutBox(1.3f)); }
            if (glint != null) StartCoroutine(Glint((Vector2)glint.transform.position));
            yield return Wait(1.4f);
            yield return Look(Facing.Up, 0.2f);
            if (skip) yield break;

            if (Alternate) yield return AlternateBranch(keyA, keyB, glint);
            else yield return MainBranch(glint);
        }

        // ---------- Rama principal «Seis noches» ----------
        IEnumerator MainBranch(SpriteRenderer glint)
        {
            yield return Wait(3f);                      // la mano sigue tendida a su lado: ¿se va a girar?
            if (lockClick != null) fxSrc.PlayOneShot(lockClick, 0.9f);
            yield return Wait(0.7f);
            StartCoroutine(SunStrip(0f, 1.6f, 1.2f));   // la puerta se entreabre: una franja de sol en el suelo
            yield return Wait(0.6f);
            yield return Say(0);                        // Solo fueron seis noches...
            yield return WalkTo(Gm(DoorInside.x, DoorInside.y), 0.8f);
            yield return FadeGuard(0f, 1f);
            if (doorClose != null) fxSrc.PlayOneShot(doorClose, 0.8f);
            StartCoroutine(SunStrip(1.6f, 0f, 2.5f));
            // La cámara se queda dentro, con Fausto: su mano baja despacio con la media llave todavía en la palma.
            if (fausto != null) Hold((Vector2)fausto.position + new Vector2(-0.4f, 1.4f), orthoSize - 2.6f);
            if (glint != null) yield return Lower(glint.transform, 0.45f, 2.5f);
            yield return Wait(2.2f);
            yield return FadeTo(1f, 2f);
            StartCoroutine(Volume(ambSrc, 0f, 1f));
            yield return Wait(1f);
            if (skip) yield break;

            // Epílogo: el mismo anuncio de siempre. El ciclo empieza otra vez.
            follow = false;
            // El periódico va en su propio lienzo, por debajo del de los cortos: el corto se aparta mientras dura.
            overlayRoot.SetActive(false);
            yield return NewspaperIntro.Play();
            overlayRoot.SetActive(true);
            yield return Typed("Lunes, 11:41 p. m.", 2.2f);
        }

        // ---------- Rama alternativa «Te encontré» ----------
        IEnumerator AlternateBranch(SpriteRenderer keyA, SpriteRenderer keyB, SpriteRenderer glint)
        {
            yield return Wait(2f);
            yield return Look(Facing.Right, 2f);        // se vuelve; se miran
            yield return Say(1);                        // Perdón por tardar...
            yield return Wait(1f);
            yield return WalkTo(GuardPos + new Vector2(0.9f, 0f), 0.5f);
            yield return Lean(4f, 0.9f);                // la cabeza de Fausto se inclina apenas, como quien escucha
            yield return Wait(0.6f);
            yield return Say(2);                        // Te encontré.
            yield return Wait(1.2f);
            if (skip) yield break;

            // La palma vacía; sobre la caja, las dos mitades juntas. Nadie las puso a la vista.
            if (glint != null) glint.gameObject.SetActive(false);
            if (fausto != null) Hold((Vector2)fausto.position + new Vector2(-0.4f, 1.4f), orthoSize - 2.6f);
            yield return Wait(1.6f);
            if (keyB != null) keyB.gameObject.SetActive(true);
            Hold(Gm(Register.x + 40f, Register.y - 30f), 3.2f);
            yield return Wait(2.6f);

            // La puerta se abre sola y entra el sol; los ojos de Fausto se apagan despacio; el neón se calla.
            Frame(new Vector2(0.9f, 1.8f), orthoSize - 1.6f, snap: true);
            if (doorOpen != null) fxSrc.PlayOneShot(doorOpen, 0.8f);
            StartCoroutine(SunStrip(0f, 2.4f, 2.5f));
            StartCoroutine(Volume(ambSrc, 0f, 1.2f));
            StartCoroutine(EyesOut(4f));
            yield return Wait(1.6f);
            yield return Look(Facing.Up, 0.6f);
            yield return WalkTo(Gm(DoorInside.x, DoorInside.y), 0.7f);
            yield return FadeGuard(0f, 1.2f);
            yield return Wait(3f);
            yield return FadeTo(1f, 1.6f);
            if (skip) yield break;

            // Epílogo: el dibujo de la entrada, sin la cinta.
            follow = false;
            if (dawnAmbience != null) { ambSrc.clip = dawnAmbience; ambSrc.loop = true; ambSrc.Play(); StartCoroutine(Volume(ambSrc, 0.18f, 2f)); }
            yield return Drawing();
            if (skip) yield break;

            // La oficina vacía, de día: el teléfono suena y salta el saludo del guardia anterior. Nadie contesta.
            if (guard != null) guard.SetActive(false);
            globalLight.intensity = 0.9f; globalLight.color = Morning;
            Hold(Gm(1100f, 900f), orthoSize);
            yield return FadeTo(0f, 1f);
            AudioManager.PlaySfx(Sfx.PhoneRing);
            yield return Wait(2.4f);
            AudioManager.PlaySfx(Sfx.PhoneRing);
            yield return Wait(2.6f);
            if (phoneCall != null && !skip)
            {
                voiceSrc.clip = phoneCall;
                voiceSrc.volume = SaveSystem.SfxVolume;
                voiceSrc.time = Mathf.Clamp(phoneCallWindow.x, 0f, phoneCall.length - 0.1f);
                voiceSrc.Play();
                float len = Mathf.Max(0.5f, phoneCallWindow.y - phoneCallWindow.x);
                StartCoroutine(StopVoiceAfter(len));
                yield return Caption(phoneCallText, len + 0.4f, false);
            }
            yield return Wait(3f);
            yield return FadeTo(1f, 1.4f);
        }

        // ---------- Piezas ----------
        SpriteRenderer KeyHalf(int i, Vector2 at)
        {
            var s = keyHalves != null && i < keyHalves.Length ? keyHalves[i] : null;
            var sr = WorldSprite(i == 0 ? "Media llave (ojo)" : "Media llave (dientes)", s != null ? s : Pixel(), at, 32000);
            sr.transform.localScale = new Vector3(3f, 3f, 1f);
            props.Add(sr.gameObject);
            return sr;
        }

        IEnumerator Daylight(float target, float seconds)
        {
            float i0 = globalLight.intensity; Color c0 = globalLight.color;
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                globalLight.intensity = Mathf.Lerp(i0, target, k);
                globalLight.color = Color.Lerp(c0, Morning, k);
                yield return null;
            }
            globalLight.intensity = target; globalLight.color = Morning;
        }

        /// <summary>Franja de sol que entra por la puerta WELCOME y cruza el suelo.</summary>
        IEnumerator SunStrip(float from, float to, float seconds)
        {
            if (lamp == null) yield break;
            lamp.lightType = Light2D.LightType.Point;
            lamp.color = new Color(1f, 0.9f, 0.7f);
            lamp.transform.SetPositionAndRotation(Gm(DoorFront.x, 9020f), Quaternion.Euler(0f, 0f, 180f));
            lamp.pointLightOuterRadius = 11f; lamp.pointLightInnerRadius = 1f;
            lamp.pointLightOuterAngle = 46f; lamp.pointLightInnerAngle = 18f;
            lamp.enabled = true;
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime) { lamp.intensity = Mathf.Lerp(from, to, t / seconds); yield return null; }
            lamp.intensity = to;
            if (to <= 0f) lamp.enabled = false;
        }

        IEnumerator Glint(Vector2 at)
        {
            var sr = WorldSprite("Brillo", SoftDot(), at, 32001);
            sr.color = new Color(1f, 0.85f, 0.45f, 0f);
            sr.transform.localScale = new Vector3(0.9f, 0.9f, 1f);
            props.Add(sr.gameObject);
            for (float t = 0f; t < 0.9f && !skip; t += Time.deltaTime)
            {
                sr.color = new Color(1f, 0.85f, 0.45f, Mathf.Sin(t / 0.9f * Mathf.PI) * 0.8f);
                yield return null;
            }
            sr.color = Color.clear;
        }

        IEnumerator CutBox(float after)
        {
            yield return new WaitForSeconds(after);
            for (float t = 0f; t < 0.4f && boxSrc != null; t += Time.deltaTime) { boxSrc.volume *= 0.85f; yield return null; }
            if (boxSrc != null) boxSrc.Stop();
        }

        IEnumerator FadeGuard(float alpha, float seconds)
        {
            var srs = guard != null ? guard.GetComponentsInChildren<SpriteRenderer>() : new SpriteRenderer[0];
            float a0 = srs.Length > 0 ? srs[0].color.a : 1f;
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime)
            {
                float a = Mathf.Lerp(a0, alpha, t / seconds);
                foreach (var s in srs) { var c = s.color; c.a = a; s.color = c; }
                yield return null;
            }
            foreach (var s in srs) { var c = s.color; c.a = alpha; s.color = c; }
        }

        IEnumerator Lower(Transform t, float distance, float seconds)
        {
            Vector3 a = t.position, b = a + Vector3.down * distance;
            for (float k = 0f; k < seconds && !skip; k += Time.deltaTime) { t.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, k / seconds)); yield return null; }
            t.position = b;
        }

        IEnumerator Lean(float degrees, float seconds)
        {
            if (fausto == null) yield break;
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime)
            {
                fausto.rotation = faustoRot * Quaternion.Euler(0f, 0f, degrees * Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
        }

        IEnumerator EyesOut(float seconds)
        {
            float l0 = faustoEyes != null ? faustoEyes.intensity : 0f;
            float g0 = faustoGlow != null ? faustoGlow.Master : 0f;
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime)
            {
                float k = 1f - t / seconds;
                if (faustoEyes != null) faustoEyes.intensity = l0 * k;
                if (faustoGlow != null) faustoGlow.Master = g0 * k;
                yield return null;
            }
            if (faustoEyes != null) { faustoEyes.enabled = false; faustoEyes.intensity = l0; }
            if (faustoGlow != null) faustoGlow.Master = 0f;
        }

        /// <summary>El dibujo con crayones de la entrada, ya sin la cinta: acercamiento muy lento y «Alguien lo notó.».</summary>
        IEnumerator Drawing()
        {
            if (picture == null || epilogueDrawing == null) yield break;
            picture.sprite = epilogueDrawing;
            fade.color = Color.black;
            backdrop.color = new Color(0.02f, 0.02f, 0.02f, 1f);
            var rt = picture.rectTransform;
            StartCoroutine(PictureIn(1.6f));
            StartCoroutine(Zoom(rt, 1f, 1.08f, 13f));
            yield return Wait(4f);
            yield return Caption("Alguien lo notó.", 5f, false);
            yield return Wait(4f);
            for (float t = 0f; t < 1.4f && !skip; t += Time.deltaTime) { picture.color = new Color(1f, 1f, 1f, 1f - t / 1.4f); yield return null; }
            picture.color = new Color(1f, 1f, 1f, 0f);
            fade.color = Color.black;
            backdrop.color = new Color(0.02f, 0.02f, 0.02f, 0f);
        }

        IEnumerator PictureIn(float seconds)
        {
            // El fundido negro queda por encima: el dibujo aparece desde el negro bajando el fundido.
            picture.color = Color.white;
            yield return FadeTo(0f, seconds);
        }

        IEnumerator Zoom(RectTransform rt, float from, float to, float seconds)
        {
            for (float t = 0f; t < seconds && !skip && rt != null; t += Time.deltaTime)
            {
                float s = Mathf.Lerp(from, to, t / seconds);
                rt.localScale = new Vector3(s, s, 1f);
                yield return null;
            }
        }

        IEnumerator StopVoiceAfter(float seconds)
        {
            yield return Wait(seconds);
            if (voiceSrc != null) voiceSrc.Stop();
        }

        /// <summary>Rótulo a máquina sobre negro (como el de la intro), con el clic de la tecla.</summary>
        IEnumerator Typed(string text, float hold)
        {
            fade.color = Color.black;
            caption.fontStyle = FontStyle.Normal;
            caption.color = new Color(0.92f, 0.86f, 0.78f, 1f);
            caption.text = "";
            for (int i = 1; i <= text.Length && !skip; i++)
            {
                caption.text = text.Substring(0, i);
                if (text[i - 1] != ' ') AudioManager.PlaySfx(Sfx.UiClick, 0.35f);
                yield return Wait(0.075f);
            }
            yield return Wait(hold);
            for (float t = 0f; t < 0.8f && !skip; t += Time.deltaTime) { caption.color = new Color(0.92f, 0.86f, 0.78f, 1f - t / 0.8f); yield return null; }
            caption.text = "";
        }
    }
}
