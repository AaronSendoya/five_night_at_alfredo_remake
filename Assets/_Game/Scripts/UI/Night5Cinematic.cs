using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>
    /// Cortometraje al empezar la noche 5, con la misma vista cenital del juego y sobre el mapa real.
    /// El guardia lleva cuatro noches y oye golpes detrás del escenario; cruza el arcade y el escenario (en las
    /// fotos viejas eran cinco animatrónicos, ahí solo hay cuatro) y entra al cuarto secreto a ver de cerca a Shadow
    /// Alfredo. Algo golpea la puerta tapiada desde el otro lado, dos veces; a la tercera revienta: las tablas de la X
    /// y los tablones salen volando, rebotan y quedan en el suelo entre una nube de polvo. Al fondo de la sala
    /// clausurada, bajo una bombilla que se mece, hay un traje amarillo inmóvil: ¿animatrónico o solo un traje?
    /// La cabeza se le sacude y sus ojos se encienden un instante. El guardia huye corriendo hasta la oficina.
    /// Cierre: la silueta del nuevo animatrónico, sin una palabra.
    /// Se reproduce siempre al empezar la noche 5 (GameManager.CinematicNight) y se puede saltar con el botón Saltar.
    /// </summary>
    public class Night5Cinematic : CinematicBase
    {
        [SerializeField] GameObject doorPatch;
        [SerializeField] Transform fausto;

        [Header("Sonido")]
        [SerializeField] AudioClip ambience;
        [SerializeField] AudioClip boards;
        [Tooltip("Golpes contra la puerta tapiada antes de que reviente (dos impactos: al empezar y a los ~3,2 s)")]
        [SerializeField] AudioClip thuds;
        [SerializeField] AudioClip presence;
        [SerializeField] AudioClip eyesSting;
        [SerializeField] AudioClip scream;
        [SerializeField] AudioClip panting;
        [SerializeField] AudioClip reveal;

        [Header("Puerta")]
        [Tooltip("La puerta tapiada tal como está en el fondo (mismo rectángulo que la puerta abierta): tiembla con los golpes")]
        [SerializeField] Sprite closedDoorSprite;
        [Tooltip("0-1: tablas de la X; 2-7: tablones de la hoja; 8 en adelante: astillas")]
        [SerializeField] Sprite[] plankSprites;

        [Header("Fausto")]
        [SerializeField] Sprite faustoSprite;
        [Tooltip("Capa de los ojos encendidos, del mismo tamaño que faustoSprite (solo píxeles de los ojos)")]
        [SerializeField] Sprite faustoEyesSprite;
        [Tooltip("Al fondo de la sala clausurada (píxeles del original)")]
        [SerializeField] Vector2 faustoDeepGm = new Vector2(4384f, 7230f);

        AudioSource pantSrc;
        readonly List<GameObject> debris = new List<GameObject>();
        Image tint;

        // Estado que se restaura al terminar.
        bool doorWasOpen, eyesWereOn;
        Vector3 faustoHome;
        Quaternion faustoRot;
        Light2D eyesLight;
        EyeGlow eyeGlow;
        readonly List<bool> doorsBefore = new List<bool>();

        // Cuarto secreto (px del mapa): la puerta tapiada ocupa x 4292-4516, y 5128-5412 (pie de la puerta).
        const float DoorGroundGmY = 5418f;
        // Centro y ángulo (grados, y hacia arriba) de cada tabla de la X en el dibujo del fondo.
        static readonly Vector2 PlankA = new Vector2(2976f + 1428f, 5056f + 207f);
        static readonly Vector2 PlankB = new Vector2(2976f + 1426f, 5056f + 202f);
        const float PlankAAngle = -39.7f, PlankBAngle = 38.8f;

        protected override string OverlayName => "Corto noche 5";

        protected override void OnBegin()
        {
            pantSrc = gameObject.AddComponent<AudioSource>();
            pantSrc.loop = true; pantSrc.clip = panting; pantSrc.volume = 0f;
            ambSrc.clip = ambience; ambSrc.Play();
            globalLight.intensity = 0.3f;    // penumbra azulada: se reconocen las salas, la linterna marca el camino
            globalLight.color = new Color(0.5f, 0.58f, 0.85f);
            doorWasOpen = doorPatch != null && doorPatch.activeSelf;   // antes de la noche 5: tapiada; desde la noche 5: abierta
            if (doorPatch != null) doorPatch.SetActive(false);   // al principio la puerta sigue tapiada
            // Fausto se guarda donde estaba (se coloca al fondo de la sala durante el corto).
            faustoHome = fausto != null ? fausto.position : Vector3.zero;
            faustoRot = fausto != null ? fausto.rotation : Quaternion.identity;
            var eyes = fausto != null ? fausto.Find("Ojos") : null;
            eyesLight = eyes != null ? eyes.GetComponent<Light2D>() : null;
            eyesWereOn = eyesLight != null && eyesLight.enabled;
            eyeGlow = fausto != null ? fausto.GetComponentInChildren<EyeGlow>(true) : null;
            doorsBefore.Clear();
            foreach (var d in OfficeDoor.All) doorsBefore.Add(d != null && d.IsClosed);
            tint = Stretch("Tinte", screenFx).gameObject.AddComponent<Image>();
            tint.color = Color.clear; tint.raycastTarget = false;
        }

        protected override void OnEnd()
        {
            // La puerta queda como manda NightGate: desde la noche 5, abierta (la reventó Fausto en el corto).
            pantSrc.Stop();
            Destroy(pantSrc);
            if (fausto != null) { fausto.position = faustoHome; fausto.rotation = faustoRot; }
            if (eyesLight != null) eyesLight.enabled = eyesWereOn;
            if (eyeGlow != null) { eyeGlow.Master = 1f; eyeGlow.Flash = 0f; }
            for (int i = 0; i < OfficeDoor.All.Count && i < doorsBefore.Count; i++)
                if (OfficeDoor.All[i] != null) OfficeDoor.All[i].SetClosed(doorsBefore[i], false);
            foreach (var d in debris) if (d != null) Destroy(d);
            debris.Clear();
            if (doorPatch != null) doorPatch.SetActive(doorWasOpen);
        }

        protected override IEnumerator Scene()
        {
            // 1. Oficina: empieza la quinta noche; un golpe lejano detrás del escenario.
            Place(Gm(656f, 1376f), Facing.Up);
            Frame(new Vector2(0f, 1.2f), 6.2f, snap: true);
            SetFlashlight(true);
            AudioManager.PlaySfx(Sfx.FlashlightOn, 0.7f);
            yield return FadeTo(0f, 1.8f);
            StartCoroutine(Volume(ambSrc, 0.6f, 3f));
            yield return Look(Facing.Left, 0.7f);
            yield return Look(Facing.Up, 0.4f);
            yield return Say(0);                       // Cuatro noches... y sigo vivo.
            yield return Wait(0.6f);
            AudioManager.PlaySfx(Sfx.Amb3);            // golpe lejano
            shakeAmount = 0.2f;
            yield return Wait(0.7f);
            yield return Look(Facing.Right, 0.5f);
            yield return Look(Facing.Up, 0.2f);
            yield return Say(1);                       // ¿Otra vez ese golpe?...
            Frame(new Vector2(0f, 2.2f), orthoSize);
            yield return WalkTo(Gm(944f, 470f));
            if (skip) yield break;
            yield return FadeTo(1f, 0.5f);

            // 2. Arcade: de punta a punta, en silencio.
            Place(Gm(1420f, 2990f), Facing.Up);
            Frame(new Vector2(0f, 3f), orthoSize, snap: true);
            yield return FadeTo(0f, 0.6f);
            yield return WalkTo(Gm(1408f, 1910f));
            if (skip) yield break;
            yield return FadeTo(1f, 0.5f);

            // 3. Escenario: pasa junto a los animatrónicos quietos; mira a los lados.
            Place(Gm(1407f, 4670f), Facing.Up);
            Frame(new Vector2(0f, 4.5f), orthoSize + 1f, snap: true);
            AudioManager.PlayLoop(Sfx.Heartbeat);
            yield return FadeTo(0f, 0.6f);
            yield return WalkTo(Gm(1400f, 4150f), 0.85f);
            if (skip) yield break;
            Face(Facing.Up);
            Frame(new Vector2(0f, 3.2f), orthoSize - 0.5f);
            yield return Wait(0.6f);
            yield return Look(Facing.Left, 0.9f);
            yield return Look(Facing.Right, 0.9f);
            yield return Look(Facing.Up, 0.3f);
            yield return Say(2);                       // Siguen quietos... por ahora.
            yield return Wait(0.4f);
            yield return Say(3);                       // En las fotos viejas eran cinco...
            Frame(new Vector2(0f, 2.5f), orthoSize);
            yield return WalkTo(Gm(1408f, 3610f), 0.8f);
            if (skip) yield break;
            yield return FadeTo(1f, 0.5f);
            AudioManager.StopLoop(Sfx.Heartbeat);

            // 4. Cuarto secreto: se acerca a Shadow Alfredo para verlo de cerca.
            Place(Gm(4402f, 6386f), Facing.Up);
            Frame(new Vector2(0f, 3.5f), orthoSize, snap: true);
            yield return FadeTo(0f, 0.6f);
            yield return WalkTo(Gm(4980f, 6160f), 0.8f);
            if (skip) yield break;
            Face(Facing.Right);
            Frame(new Vector2(2.6f, 2.8f), orthoSize - 1.5f);
            yield return Wait(1.2f);
            yield return Say(4);                       // ¿Y tú qué cosa eres?...
            yield return Wait(0.8f);

            // Algo golpea la puerta tapiada desde el otro lado: dos golpes, y a la tercera revienta.
            yield return DoorBurst();
            if (skip) yield break;
            yield return FadeTo(1f, 0.6f);

            // 5. Al fondo de la sala clausurada: un traje inmóvil bajo una bombilla que se mece. Sin palabras de él.
            yield return FaustoShot();
            if (skip) yield break;

            // 6. Huye: cortes rápidos corriendo de vuelta a la oficina.
            globalLight.intensity = 0.24f;
            AudioManager.PlayLoop(Sfx.Heartbeat);
            pantSrc.Play();
            StartCoroutine(Volume(pantSrc, 0.55f, 0.4f));
            yield return RunShot(Gm(4400f, 5620f), Gm(4402f, 6370f), true);
            yield return RunShot(Gm(1408f, 3640f), Gm(1407f, 4640f), false);
            yield return RunShot(Gm(1408f, 1930f), Gm(1420f, 2960f), false);
            if (skip) yield break;
            // Oficina: entra corriendo y se queda ahí, donde está más seguro. Sin luz no hay puertas que cerrar.
            Place(Gm(944f, 520f), Facing.Down);
            Frame(new Vector2(0f, 1.5f), orthoSize - 1f, snap: true);
            yield return FadeTo(0f, 0.15f);
            yield return WalkTo(Gm(980f, 1120f), 1f, true);
            if (skip) yield break;
            yield return Look(Facing.Up, 0.2f);         // se da vuelta: mira la entrada por la que vino
            yield return Recoil(0.6f, 0.45f);           // retrocede despacio, sin quitarle la vista
            StartCoroutine(Volume(pantSrc, 0.3f, 2.5f));
            yield return Wait(2.6f);
            yield return FadeTo(1f, 0.8f);
            StartCoroutine(Volume(pantSrc, 0f, 1f));
            AudioManager.StopLoop(Sfx.Heartbeat);
            StartCoroutine(Volume(ambSrc, 0f, 1f));

            // 7. Cierre: la silueta del nuevo animatrónico, sin palabras.
            yield return RevealCard();
        }

        // ---------- La puerta tapiada ----------
        IEnumerator DoorBurst()
        {
            Vector2 door = Gm(4400f, 5330f);
            float groundY = Gm(0f, DoorGroundGmY).y;
            // La puerta del fondo, recortada: es la que tiembla con cada golpe (encima del fondo, bajo la puerta abierta).
            SpriteRenderer closed = null;
            if (closedDoorSprite != null && doorPatch != null)
            {
                closed = WorldSprite("Puerta tapiada (corto)", closedDoorSprite, doorPatch.transform.position, -29989);
                debris.Add(closed.gameObject);
            }
            Vector3 closedHome = closed != null ? closed.transform.position : Vector3.zero;

            // Primer golpe: se gira hacia la puerta; polvo que cae del marco.
            if (thuds != null) fxSrc.PlayOneShot(thuds, 1f);
            StartCoroutine(Volume(ambSrc, 0.3f, 0.3f));
            StartCoroutine(Jolt(closed, closedHome, 0.07f, 0.18f));
            DustFall(door, groundY, 8);
            shakeAmount = 0.22f;
            yield return Wait(0.35f);
            Face(Facing.Up);
            follow = false;
            Vector2 between = Vector2.Lerp(GuardPos + new Vector2(0f, 2f), door, 0.55f);
            StartCoroutine(PanCamera(between, orthoSize, 1.6f));
            yield return Wait(1.2f);
            AudioManager.PlayLoop(Sfx.Heartbeat);
            yield return Wait(1.65f);                   // segundo golpe, más fuerte (~3,2 s después del primero)
            if (skip) yield break;
            StartCoroutine(Jolt(closed, closedHome, 0.14f, 0.45f));
            DustFall(door, groundY, 16);
            shakeAmount = 0.5f;
            yield return Recoil(0.35f, 0.25f);
            yield return Wait(1.6f);                    // silencio: nada más se oye el corazón
            if (skip) yield break;

            // Revienta: un instante congelado y luego todo a la vez.
            if (closed != null) closed.transform.position = closedHome + new Vector3(0f, -0.12f, 0f);
            yield return Wait(0.07f);
            if (boards != null) fxSrc.PlayOneShot(boards, 1f);
            StartCoroutine(Volume(ambSrc, 0.12f, 0.2f));
            if (closed != null) closed.enabled = false;
            if (doorPatch != null) doorPatch.SetActive(true);
            StartCoroutine(ScreenFlash(new Color(1f, 0.96f, 0.88f), 0.55f, 0.28f));
            StartCoroutine(DoorFlash(door));
            StartCoroutine(Punch(0.9f, 0.6f));
            shakeAmount = 1.0f;
            SpawnPlanks(groundY);
            DustCloud(door, groundY);
            yield return Recoil(1.1f, 0.18f);
            yield return Wait(1.3f);                    // las tablas rebotan y se quedan en el suelo
            // La cámara se acerca despacio al hueco oscuro, entre el polvo que todavía flota.
            yield return PanCamera(door + new Vector2(0f, -1.2f), orthoSize - 1.2f, 2.6f);
            yield return Wait(0.7f);
        }

        /// <summary>La puerta salta un poco con el golpe y vuelve a su sitio.</summary>
        IEnumerator Jolt(SpriteRenderer sr, Vector3 home, float amount, float seconds)
        {
            if (sr == null) yield break;
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime)
            {
                float k = 1f - t / seconds;
                sr.transform.position = home + (Vector3)(Random.insideUnitCircle * amount * k) + new Vector3(0f, -amount * 0.6f * k, 0f);
                yield return null;
            }
            sr.transform.position = home;
        }

        /// <summary>Zum breve hacia dentro que vuelve solo (golpe de cámara).</summary>
        IEnumerator Punch(float amount, float seconds)
        {
            float s0 = camSize;
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime)
            {
                float k = t / seconds;
                camSize = camSizeTarget = s0 - amount * (1f - k) * (1f - k);
                yield return null;
            }
            camSize = camSizeTarget = s0;
        }

        IEnumerator ScreenFlash(Color c, float alpha, float seconds)
        {
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime)
            {
                float k = 1f - t / seconds;
                tint.color = new Color(c.r, c.g, c.b, alpha * k * k);
                yield return null;
            }
            tint.color = Color.clear;
        }

        /// <summary>
        /// Destello del derrumbe: la nube de polvo se ve un instante y queda una penumbra en el hueco
        /// (la sala de atrás está a oscuras; el guardia está lejos y su linterna no llega).
        /// </summary>
        IEnumerator DoorFlash(Vector2 at)
        {
            lamp.lightType = Light2D.LightType.Point;
            lamp.transform.SetPositionAndRotation(at + new Vector2(0f, 0.5f), Quaternion.identity);
            lamp.pointLightOuterAngle = 360f; lamp.pointLightInnerAngle = 360f;
            lamp.pointLightOuterRadius = 12f; lamp.pointLightInnerRadius = 1f;
            lamp.enabled = true;
            for (float t = 0f; t < 2.2f && !skip; t += Time.deltaTime)
            {
                float k = t / 2.2f;
                lamp.intensity = Mathf.Lerp(3f, 0.4f, Mathf.Sqrt(k)) * (0.9f + 0.2f * Mathf.PerlinNoise(t * 20f, 1.3f));
                yield return null;
            }
            lamp.intensity = 0.4f;
        }

        // ---------- Tablas, astillas y polvo ----------
        /// <summary>
        /// Las dos tablas de la X salen de su sitio exacto del dibujo; los tablones de la hoja, de todo el hueco.
        /// Vuelan con altura simulada (sombra en el suelo), rebotan dos veces y se quedan tiradas.
        /// </summary>
        void SpawnPlanks(float groundY)
        {
            if (plankSprites == null || plankSprites.Length == 0) return;
            float doorL = Gm(4300f, 0f).x, doorR = Gm(4508f, 0f).x;
            float doorTop = Gm(0f, 5150f).y;
            for (int i = 0; i < plankSprites.Length; i++)
            {
                if (plankSprites[i] == null) continue;
                int copies = i >= 8 ? 5 : 1;            // astillas: varias de cada una
                for (int c = 0; c < copies; c++)
                {
                    Vector2 start; float ang; float speed; float up;
                    if (i < 2)
                    {
                        start = Gm(i == 0 ? PlankA.x : PlankB.x, i == 0 ? PlankA.y : PlankB.y);
                        ang = i == 0 ? PlankAAngle : PlankBAngle;
                        speed = Random.Range(7f, 10f); up = Random.Range(5f, 8f);
                    }
                    else
                    {
                        start = new Vector2(Random.Range(doorL, doorR), Random.Range(groundY + 0.6f, doorTop));
                        ang = Random.Range(-18f, 18f);
                        speed = i >= 8 ? Random.Range(12f, 20f) : Random.Range(8f, 13f);
                        up = i >= 8 ? Random.Range(8f, 14f) : Random.Range(5f, 10f);
                    }
                    float dir = Random.Range(-125f, -55f) * Mathf.Deg2Rad;        // hacia la sala (abajo) y a los lados
                    Vector2 vel = new Vector2(Mathf.Cos(dir), Mathf.Sin(dir)) * speed;
                    var sr = WorldSprite(i < 2 ? "Tabla" : i < 8 ? "Tablon" : "Astilla", plankSprites[i], start, 0);
                    sr.transform.rotation = Quaternion.Euler(0f, 0f, ang);
                    var sh = WorldSprite("Sombra", SoftDot(), new Vector2(start.x, groundY), 0);
                    sh.color = new Color(0f, 0f, 0f, 0f);
                    float len = plankSprites[i].bounds.size.x;
                    sh.transform.localScale = new Vector3(len * 0.9f, Mathf.Max(0.25f, len * 0.12f), 1f);
                    debris.Add(sr.gameObject); debris.Add(sh.gameObject);
                    StartCoroutine(FlyPiece(sr, sh, new Vector2(start.x, groundY), start.y - groundY, vel, up, Random.Range(-540f, 540f) * (i < 2 ? 0.5f : 1f)));
                }
            }
        }

        IEnumerator FlyPiece(SpriteRenderer sr, SpriteRenderer shadow, Vector2 ground, float h, Vector2 vel, float vh, float spin)
        {
            const float G = 36f;
            int bounces = 0;
            var t = sr.transform;
            while (t != null)
            {
                float dt = Time.deltaTime;
                vh -= G * dt;
                h += vh * dt;
                ground += vel * dt;
                vel *= 1f - 0.5f * dt;                           // roce del aire
                t.Rotate(0f, 0f, spin * dt);
                if (h <= 0f)
                {
                    h = 0f;
                    if (bounces >= 2 || Mathf.Abs(vh) < 3f)
                    {
                        t.position = ground;
                        sr.sortingOrder = Mathf.RoundToInt(-ground.y * 10f) - 2;   // tirada en el suelo, bajo los pies
                        if (shadow != null) shadow.color = new Color(0f, 0f, 0f, 0.22f);
                        yield break;
                    }
                    vh = -vh * 0.32f; vel *= 0.45f; spin *= 0.35f;
                    bounces++;
                    if (bounces == 1) Puff(ground, 2);
                }
                t.position = ground + new Vector2(0f, h);
                sr.sortingOrder = Mathf.RoundToInt(-ground.y * 10f) + 5;
                if (shadow != null)
                {
                    shadow.transform.position = ground;
                    shadow.sortingOrder = sr.sortingOrder - 1;
                    shadow.color = new Color(0f, 0f, 0f, Mathf.Lerp(0.4f, 0.08f, Mathf.Clamp01(h / 6f)));
                }
                yield return null;
            }
        }

        /// <summary>Polvo que cae del marco con un golpe.</summary>
        void DustFall(Vector2 door, float groundY, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var p = new Vector2(door.x + Random.Range(-3.2f, 3.2f), Gm(0f, 5140f).y - Random.Range(0f, 0.6f));
                var sr = WorldSprite("Polvo", SoftDot(), p, Mathf.RoundToInt(-groundY * 10f) + 6);
                sr.color = new Color(0.62f, 0.6f, 0.55f, 0f);
                sr.transform.localScale = Vector3.one * Random.Range(0.35f, 0.9f);
                debris.Add(sr.gameObject);
                StartCoroutine(Drift(sr, new Vector2(Random.Range(-0.3f, 0.3f), -Random.Range(1.2f, 2.6f)), Random.Range(1.2f, 2.2f), 0.45f, 0.5f));
            }
        }

        /// <summary>Nube de polvo del derrumbe: sale del hueco, se abre despacio y tarda en asentarse.</summary>
        void DustCloud(Vector2 door, float groundY)
        {
            for (int i = 0; i < 34; i++)
            {
                var p = new Vector2(door.x + Random.Range(-3f, 3f), groundY + Random.Range(-0.5f, 3.5f));
                var sr = WorldSprite("Polvo", SoftDot(), p, Mathf.RoundToInt(-groundY * 10f) + 8);
                float g = Random.Range(0.42f, 0.6f);
                sr.color = new Color(g, g * 0.96f, g * 0.9f, 0f);
                sr.transform.localScale = Vector3.one * Random.Range(2f, 4.5f);
                debris.Add(sr.gameObject);
                float a = Random.Range(-150f, -30f) * Mathf.Deg2Rad;
                Vector2 v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(1.5f, 5f);
                StartCoroutine(Drift(sr, v, Random.Range(3f, 5.5f), Random.Range(0.35f, 0.6f), 0.45f));
            }
        }

        void Puff(Vector2 at, int n)
        {
            for (int i = 0; i < n; i++)
            {
                var sr = WorldSprite("Polvo", SoftDot(), at + Random.insideUnitCircle * 0.4f, Mathf.RoundToInt(-at.y * 10f) + 6);
                sr.color = new Color(0.55f, 0.53f, 0.5f, 0f);
                sr.transform.localScale = Vector3.one * Random.Range(1f, 1.8f);
                debris.Add(sr.gameObject);
                StartCoroutine(Drift(sr, Random.insideUnitCircle * 1.2f, Random.Range(1f, 1.6f), 0.4f, 0.6f));
            }
        }

        /// <summary>Una mota de polvo: aparece, se desplaza frenando, crece y se desvanece.</summary>
        IEnumerator Drift(SpriteRenderer sr, Vector2 vel, float life, float alpha, float grow)
        {
            var t = sr.transform;
            Color c = sr.color;
            Vector3 s0 = t.localScale;
            for (float a = 0f; a < life && t != null; a += Time.deltaTime)
            {
                float k = a / life;
                t.position += (Vector3)(vel * (1f - k) * Time.deltaTime);
                t.localScale = s0 * (1f + grow * k);
                c.a = alpha * Mathf.Min(1f, a / 0.15f) * (1f - k) * (1f - k * 0.3f);
                sr.color = c;
                yield return null;
            }
            if (t != null) sr.enabled = false;
        }

        // ---------- Fausto ----------
        IEnumerator FaustoShot()
        {
            if (skip) yield break;
            Vector2 deep = Gm(faustoDeepGm.x, faustoDeepGm.y);
            if (fausto != null) fausto.position = deep;
            if (eyesLight != null) eyesLight.enabled = false;       // apagado: parece solo un traje
            if (eyeGlow != null) { eyeGlow.Master = 0f; eyeGlow.Flash = 0f; }
            float bodyH = 49f / 32f * 4.9f * 1.12f;   // sprite de Fausto: 49 px de alto
            globalLight.intensity = 0.03f;
            // Bombilla colgada arriba a la izquierda, de lado: deja ver la mitad de su cuerpo, el resto en sombra.
            lamp.enabled = true;
            lamp.lightType = Light2D.LightType.Point;
            Vector2 bulb = deep + new Vector2(-4.2f, bodyH * 1.1f);
            lamp.transform.SetPositionAndRotation(bulb, Quaternion.Euler(0f, 0f, 225f));
            lamp.pointLightOuterRadius = 11f; lamp.pointLightInnerRadius = 1f;
            lamp.pointLightOuterAngle = 70f; lamp.pointLightInnerAngle = 25f;
            lamp.intensity = 0.55f;
            Hold(deep + new Vector2(0.5f, bodyH * 0.55f), orthoSize);
            StartCoroutine(Volume(ambSrc, 0.08f, 0.5f));
            if (presence != null) fxSrc.PlayOneShot(presence, 1f);
            StartCoroutine(SlowPush(camFocus + new Vector2(0f, 0.6f), orthoSize - 2f, 7.5f));
            StartCoroutine(SwingingBulb(bulb, 8f));
            Motes(deep + new Vector2(-1.5f, bodyH * 0.6f));
            yield return FadeTo(0f, 1.6f);
            yield return Wait(2.2f);
            yield return Say(5);                       // ¿Eso es... un animatrónico? ¿O es solo un traje?
            yield return Wait(0.7f);
            // La cabeza se le sacude dos veces, como un mecanismo que despierta.
            yield return Twitch(4f, 0.07f);
            yield return Wait(0.35f);
            yield return Twitch(-6f, 0.09f);
            if (eyesSting != null) fxSrc.PlayOneShot(eyesSting, 1f);
            yield return Wait(0.9f);
            // Sus ojos (los del dibujo) se encienden un instante: destello rojizo y la cámara se le echa encima.
            if (eyeGlow != null) { eyeGlow.Master = 1f; eyeGlow.Flash = 1f; }
            if (eyesLight != null) eyesLight.enabled = true;
            StartCoroutine(ScreenFlash(new Color(0.7f, 0.05f, 0.02f), 0.3f, 0.45f));
            StartCoroutine(PanCamera(deep + new Vector2(0f, bodyH * 0.8f), orthoSize - 3.6f, 0.14f));
            shakeAmount = 0.35f;
            yield return Wait(0.5f);
            if (eyeGlow != null) { eyeGlow.Master = 0f; eyeGlow.Flash = 0f; }
            if (eyesLight != null) eyesLight.enabled = false;
            lamp.enabled = false;
            if (scream != null) voiceSrc.PlayOneShot(scream, 0.55f * SaveSystem.SfxVolume);
            yield return Wait(0.5f);
            if (fausto != null) fausto.rotation = faustoRot;
        }

        IEnumerator Twitch(float degrees, float seconds)
        {
            if (fausto == null || skip) yield break;
            fausto.rotation = faustoRot * Quaternion.Euler(0f, 0f, degrees);
            yield return Wait(seconds);
            fausto.rotation = faustoRot;
        }

        /// <summary>La bombilla vieja se mece colgada del cable: la luz y las sombras van y vienen; a ratos baja.</summary>
        IEnumerator SwingingBulb(Vector2 bulb, float seconds)
        {
            float baseI = lamp.intensity;
            for (float t = 0f; t < seconds && !skip && lamp.enabled; t += Time.deltaTime)
            {
                float sw = Mathf.Sin(t * 1.35f);
                lamp.transform.position = bulb + new Vector2(sw * 0.8f, -Mathf.Abs(sw) * 0.12f);
                lamp.transform.rotation = Quaternion.Euler(0f, 0f, 225f + sw * 9f);
                float n = Mathf.PerlinNoise(t * 6f, 0.4f);
                lamp.intensity = baseI * (n < 0.18f ? 0.45f : 0.85f + 0.3f * n);
                yield return null;
            }
        }

        /// <summary>Motas de polvo flotando en la luz de la bombilla.</summary>
        void Motes(Vector2 around)
        {
            for (int i = 0; i < 26; i++)
            {
                var p = around + new Vector2(Random.Range(-4f, 3f), Random.Range(-3f, 4f));
                var sr = WorldSprite("Mota", SoftDot(), p, 32000);
                sr.color = new Color(0.85f, 0.85f, 0.75f, 0f);
                sr.transform.localScale = Vector3.one * Random.Range(0.12f, 0.25f);
                debris.Add(sr.gameObject);
                StartCoroutine(Drift(sr, new Vector2(Random.Range(-0.25f, 0.25f), Random.Range(-0.35f, 0.1f)), Random.Range(6f, 9f), Random.Range(0.25f, 0.5f), 0f));
            }
        }

        IEnumerator RunShot(Vector2 from, Vector2 to, bool sayNo)
        {
            if (skip) yield break;
            Place(from, Facing.Down);
            Frame(new Vector2(0f, -1.2f), orthoSize - 1.5f, snap: true);
            shakeAmount = 0.15f;
            yield return FadeTo(0f, 0.12f);
            if (sayNo) StartCoroutine(Say(6, 0.1f));    // No, no, no...
            yield return WalkTo(to, 1f, true);
            yield return FadeTo(1f, 0.12f);
        }

        /// <summary>Negro; aparece despacio la silueta de Fausto, casi a oscuras, y sus ojos se encienden. Sin palabras.</summary>
        IEnumerator RevealCard()
        {
            if (skip || faustoSprite == null) yield break;
            var holder = new GameObject("Revelacion", typeof(RectTransform));
            holder.transform.SetParent(overlayRoot.transform, false);
            holder.transform.SetSiblingIndex(fade.transform.GetSiblingIndex() + 1);   // sobre el negro, bajo el grano
            var hrt = (RectTransform)holder.transform;
            hrt.anchorMin = hrt.anchorMax = new Vector2(0.5f, 0.5f);
            hrt.sizeDelta = new Vector2(720f * 48f / 49f, 720f);   // misma proporción que el sprite (48 x 49): los ojos caen justo encima
            hrt.anchoredPosition = new Vector2(0f, 10f);
            var img = holder.AddComponent<Image>();
            img.sprite = faustoSprite; img.preserveAspect = true; img.raycastTarget = false;
            img.color = new Color(0f, 0f, 0f, 1f);
            // Ojos en pixel art: una capa del mismo tamaño que el sprite con solo los píxeles de los ojos encendidos
            // (y un borde de 1 píxel). Se alinea píxel a píxel con el dibujo; nada de brillos difuminados.
            Image eyes = null;
            if (faustoEyesSprite != null)
            {
                var ego = new GameObject("Ojos", typeof(RectTransform), typeof(Image));
                ego.transform.SetParent(hrt, false);
                var ert = (RectTransform)ego.transform;
                ert.anchorMin = Vector2.zero; ert.anchorMax = Vector2.one; ert.offsetMin = ert.offsetMax = Vector2.zero;
                eyes = ego.GetComponent<Image>();
                eyes.sprite = faustoEyesSprite; eyes.preserveAspect = true; eyes.raycastTarget = false;
                eyes.color = new Color(1f, 1f, 1f, 0f);
            }
            if (reveal != null) fxSrc.PlayOneShot(reveal, 1f);
            float dur = 3.2f;
            for (float t = 0f; t < dur && !skip; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / dur);
                img.color = new Color(0.30f * k, 0.25f * k, 0.15f * k, 1f);
                hrt.localScale = Vector3.one * Mathf.Lerp(0.96f, 1.02f, t / dur);
                yield return null;
            }
            // Se encienden de golpe con un par de fallos, como una bombilla vieja.
            float[] steps = { 1f, 0f, 0.6f, 0f, 1f };
            float[] times = { 0.06f, 0.08f, 0.05f, 0.12f, 0f };
            for (int i = 0; i < steps.Length && !skip; i++)
            {
                if (eyes != null) eyes.color = new Color(1f, 1f, 1f, steps[i]);
                if (times[i] > 0f) yield return Wait(times[i]);
            }
            for (float t = 0f; t < 2.2f && !skip; t += Time.deltaTime)
            {
                hrt.localScale = Vector3.one * (1.02f + 0.012f * t);
                yield return null;
            }
            if (eyes != null) eyes.color = new Color(1f, 1f, 1f, 0f);
            img.color = Color.black;
            yield return Wait(1.2f);
        }
    }
}
