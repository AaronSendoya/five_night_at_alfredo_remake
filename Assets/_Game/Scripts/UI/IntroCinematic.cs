using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>
    /// Cortometraje de inicio (noche 1, después del recorte de periódico). Va sincronizado con su propia música
    /// (corto_inicio_musica, ~96 s):
    ///   0-13 s   Negro y lluvia; a máquina: la hora y "Primer turno".
    ///   13-40 s  Carretera de noche bajo la lluvia, vista de lado: el auto del guardia con los faros encendidos,
    ///            parallax de casas y postes, charcos de luz de las farolas que le pasan por encima y un relámpago.
    ///   40-58 s  La pizzería desde el estacionamiento. El auto entra y se detiene; el guardia baja y camina hasta la
    ///            puerta. Un relámpago: por un instante hay una silueta tras el cristal de la puerta (nadie la ve). El letrero
    ///            "ALFREDO'S PIZZERÍA" chisporrotea y se enciende letra a letra y el panel pintado
    ///            sección a sección (Bongo, Alfredo, Matilda y Rufus); la de Rufus falla. La cámara se acerca despacio al letrero.
    ///   58-80 s  Dentro, con la vista del juego: la sala de entrada (la foto de los cuatro), el escenario (los ojos de
    ///            Alfredo brillan un instante cuando el guardia les da la espalda), el arcade y la oficina.
    ///   80-93 s  Título sobre el golpe final de la música.
    /// Si el recorrido de dentro dura más que la música, el tramo tranquilo se repite con un fundido cruzado y
    /// el título siempre cae en el golpe. Se puede saltar con el botón Saltar (o Atrás).
    /// </summary>
    public class IntroCinematic : CinematicBase
    {
        [Header("Imágenes")]
        [SerializeField] Sprite exterior;
        [SerializeField] Sprite[] signLetters;
        [SerializeField] Sprite[] signFaces;
        [SerializeField] Sprite windowFigure;
        [SerializeField] Sprite sky;
        [SerializeField] Sprite houses;
        [SerializeField] Sprite street;
        [SerializeField] Sprite pole;
        [SerializeField] Sprite car;
        [Tooltip("Rueda del auto girando (4 fotogramas: 18° cada uno, 5 radios)")]
        [SerializeField] Sprite[] wheelFrames;

        [Header("Luces del corto")]
        [SerializeField] Light2D headlight;
        [SerializeField] Light2D tailLight;
        [SerializeField] Light2D neonGlow;
        [SerializeField] Light2D streetLampA;
        [SerializeField] Light2D streetLampB;

        [Header("Sonido")]
        [SerializeField] AudioClip music;
        [SerializeField] AudioClip rain;
        [SerializeField] AudioClip thunder;
        [SerializeField] AudioClip engine;
        [SerializeField] AudioClip brake;
        [SerializeField] AudioClip carDoor;
        [SerializeField] AudioClip neon;
        [SerializeField] AudioClip entranceDoor;
        [SerializeField] AudioClip eyesSting;

        // Lugares del corto, lejos del mapa (la luz 2D de uno no llega al otro).
        static readonly Vector2 ExteriorCenter = new Vector2(-430f, 60f);
        static readonly Vector2 DriveCenter = new Vector2(-430f, -40f);
        const float ExtW = 2752f, ExtH = 1536f;

        // Tiempos de la música (s).
        const float MusicStart = 4f;   // la intro de la música empieza ya avanzada: el corto dura menos
        const float DriveAt = 12.9f, ArriveAt = 40.3f, HoldFrom = 52f, HoldUntil = 76.5f, FinaleAt = 79.85f;

        GameObject world;
        AudioSource musicSrc, musicSrc2, engineSrc;
        float startTime;
        bool holdMusic;
        Image flash;
        RectTransform rainRoot;
        readonly List<RectTransform> drops = new List<RectTransform>();
        bool raining;
        SpriteRenderer windowSr;
        EyeGlow alfredoEyes;

        protected override string OverlayName => "Corto de inicio";

        float MusicTime => musicSrc != null && musicSrc.clip != null && musicSrc.isPlaying ? musicSrc.time : Time.time - startTime;

        // Ruedas del auto: centro en px del sprite (128x48, centro en 64,24) y radio de la goma.
        static readonly Vector2[] WheelPx = { new Vector2(-36f, -14f), new Vector2(35f, -14f) };
        const float WheelRadiusPx = 9.7f;
        float wheelPhase;

        static Vector2 Ext(float px, float py) => ExteriorCenter + new Vector2((px - ExtW * 0.5f) / 32f, (ExtH * 0.5f - py) / 32f);

        protected override void OnBegin()
        {
            world = new GameObject("Corto de inicio (decorado)");
            musicSrc = gameObject.AddComponent<AudioSource>();
            musicSrc2 = gameObject.AddComponent<AudioSource>();
            engineSrc = gameObject.AddComponent<AudioSource>();
            musicSrc.clip = musicSrc2.clip = music;
            engineSrc.clip = engine; engineSrc.loop = true; engineSrc.volume = 0f;
            ambSrc.clip = rain;
            flashlightInHand = false;
            freeCamera = true;
            flash = Stretch("Relampago", screenFx).gameObject.AddComponent<Image>();
            flash.color = Color.clear; flash.raycastTarget = false;
            BuildRain();
            // Los ojos de Alfredo, en el escenario (el más cercano a su sitio de siempre).
            float best = float.MaxValue;
            Vector2 home = Gm(1568f, 3930f);
            foreach (var g in FindObjectsByType<EyeGlow>(FindObjectsSortMode.None))
            {
                float d = ((Vector2)g.transform.position - home).sqrMagnitude;
                if (d < best) { best = d; alfredoEyes = g; }
            }
            foreach (var l in new[] { headlight, tailLight, neonGlow, streetLampA, streetLampB }) if (l != null) l.enabled = false;
        }

        protected override void OnEnd()
        {
            holdMusic = false;
            musicSrc.Stop(); musicSrc2.Stop(); engineSrc.Stop();
            Destroy(musicSrc); Destroy(musicSrc2); Destroy(engineSrc);
            foreach (var l in new[] { headlight, tailLight, neonGlow, streetLampA, streetLampB }) if (l != null) l.enabled = false;
            if (alfredoEyes != null) alfredoEyes.Flash = 0f;
            if (world != null) Destroy(world);
            if (guard != null) guard.transform.localScale = Vector3.one;
        }

        protected override void Skip()
        {
            base.Skip();
            holdMusic = false;
            if (musicSrc != null) musicSrc.Stop();
            if (musicSrc2 != null) musicSrc2.Stop();
            if (engineSrc != null) engineSrc.Stop();
        }

        protected override IEnumerator Scene()
        {
            startTime = Time.time;
            if (music != null) { musicSrc.time = MusicStart; musicSrc.volume = MusicVol(1f); musicSrc.Play(); }
            ambSrc.Play();
            StartCoroutine(Volume(ambSrc, 0.55f, 4f));
            yield return Opening();
            if (skip) yield break;
            yield return Drive();
            if (skip) yield break;
            yield return Arrival();
            if (skip) yield break;
            yield return Inside();
            if (skip) yield break;
            yield return Finale();
        }

        static float MusicVol(float k) => 0.9f * k * SaveSystem.MusicVolume;

        IEnumerator WaitMusic(float t)
        {
            while (!skip && MusicTime < t) yield return null;
        }

        // ---------- 0. Negro, lluvia y la hora a máquina ----------
        IEnumerator Opening()
        {
            var l1 = Label("Hora", new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), 58, FontStyle.Normal);
            var l2 = Label("Turno", new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), 40, FontStyle.Italic);
            l1.color = new Color(0.93f, 0.9f, 0.82f); l2.color = new Color(0.75f, 0.72f, 0.66f);
            yield return Wait(0.6f);
            yield return Typewriter(l1, "Lunes, 11:41 p. m.", 0.075f);
            yield return Wait(0.5f);
            yield return Typewriter(l2, "Primer turno de vigilancia nocturna.", 0.05f);
            if (thunder != null) fxSrc.PlayOneShot(thunder, 0.35f);          // trueno lejano
            yield return WaitMusic(DriveAt - 1.2f);
            for (float t = 0f; t < 1f && !skip; t += Time.deltaTime)
            {
                float a = 1f - t;
                l1.color = new Color(l1.color.r, l1.color.g, l1.color.b, a);
                l2.color = new Color(l2.color.r, l2.color.g, l2.color.b, a);
                yield return null;
            }
            Destroy(l1.gameObject); Destroy(l2.gameObject);
        }

        IEnumerator Typewriter(Text t, string s, float perChar)
        {
            for (int i = 1; i <= s.Length && !skip; i++)
            {
                t.text = s.Substring(0, i);
                if (s[i - 1] != ' ') AudioManager.PlaySfx(Sfx.UiClick, 0.12f);
                yield return Wait(perChar * (s[i - 1] == ',' || s[i - 1] == '.' ? 4f : 1f));
            }
        }

        // ---------- 1. La carretera ----------
        IEnumerator Drive()
        {
            var root = new GameObject("Carretera").transform;
            root.SetParent(world.transform, false);
            WorldSprite("Cielo", sky, DriveCenter, -1000, root);
            float W = houses != null ? houses.bounds.size.x : 99f;
            var houseTiles = Tiles("Casas", houses, DriveCenter.y + (672f - 660f) / 32f, -990, root);
            var streetTiles = Tiles("Calle", street, DriveCenter.y + (672f - 1172f) / 32f, -980, root);
            Vector2 carHome = DriveCenter + new Vector2(-8f, -13.4f);
            var carSr = WorldSprite("Auto", car, carHome, -900, root);
            carSr.transform.localScale = Vector3.one * 5f;
            var wheels = AddWheels(carSr);
            var poles = new List<SpriteRenderer>();
            for (int i = 0; i < 2; i++)
            {
                var p = WorldSprite("Poste", pole, DriveCenter + new Vector2(200f, 1.8f), -800, root);
                p.transform.localScale = Vector3.one * 2.6f;
                poles.Add(p);
            }
            globalLight.intensity = 0.95f;
            globalLight.color = new Color(0.82f, 0.88f, 1f);
            Hold(DriveCenter, FitSize(21f, W));
            if (headlight != null)
            {
                headlight.enabled = true;
                headlight.transform.SetPositionAndRotation(carHome + new Vector2(9.3f, -1.1f), Quaternion.Euler(0f, 0f, -90f));
            }
            if (tailLight != null) { tailLight.enabled = true; tailLight.transform.position = carHome + new Vector2(-9.6f, -0.5f); }
            if (streetLampA != null) streetLampA.enabled = true;
            if (streetLampB != null) streetLampB.enabled = true;
            raining = true;
            if (engine != null) { engineSrc.Play(); StartCoroutine(Volume(engineSrc, 0.6f, 1.5f)); }
            yield return WaitMusic(DriveAt);
            StartCoroutine(FadeTo(0f, 0.35f));

            float road = 0f, roadSpeed = 30f;
            float nextPole = 1.2f, nextLamp = 0.4f;
            int poleI = 0;
            bool lightning = false, line = false, push = false;
            float t0 = MusicTime;
            float lampAx = 999f, lampBx = 999f;
            while (!skip && MusicTime < ArriveAt - 1.3f)
            {
                float dt = Time.deltaTime, mt = MusicTime, el = mt - t0;
                road += roadSpeed * dt;
                PlaceTiles(houseTiles, DriveCenter.x, road * 0.42f, W);
                PlaceTiles(streetTiles, DriveCenter.x, road, W);
                // El auto: traqueteo del motor y baches de la calle.
                float bob = Mathf.Sin(el * 17f) * 0.05f + (Mathf.PerlinNoise(el * 2.3f, 0.7f) > 0.78f ? 0.12f : 0f);
                carSr.transform.position = carHome + new Vector2(Mathf.Sin(el * 0.4f) * 0.8f, bob);
                SpinWheels(wheels, carSr, roadSpeed, dt);
                Vector2 cp = carSr.transform.position;
                if (headlight != null) headlight.transform.position = cp + new Vector2(9.3f, -1.1f);
                if (tailLight != null) tailLight.transform.position = cp + new Vector2(-9.6f, -0.5f);
                // Postes enormes en primer plano que pasan como un latigazo.
                if (el > nextPole)
                {
                    nextPole = el + Random.Range(2.2f, 3.4f);
                    poles[poleI].transform.position = new Vector2(DriveCenter.x + 60f, DriveCenter.y + 1.8f);
                    poleI = (poleI + 1) % poles.Count;
                }
                foreach (var p in poles) p.transform.position += Vector3.left * roadSpeed * 1.9f * dt;
                // Charcos de luz de las farolas: pasan por encima del auto.
                if (el > nextLamp) { nextLamp = el + 3.1f; if (lampAx < lampBx) lampBx = 55f; else lampAx = 55f; }
                lampAx -= roadSpeed * dt; lampBx -= roadSpeed * dt;
                if (streetLampA != null) streetLampA.transform.position = DriveCenter + new Vector2(lampAx, -11f);
                if (streetLampB != null) streetLampB.transform.position = DriveCenter + new Vector2(lampBx, -11f);
                shakeAmount = Mathf.Max(shakeAmount, 0.05f);
                if (!line && mt > 19f) { line = true; StartCoroutine(Say(0)); }
                if (!lightning && mt > 28.5f) { lightning = true; StartCoroutine(Lightning(0.5f, 1f)); }
                // Al final la cámara se acerca al auto: ya casi llega.
                if (!push && mt > 34f) { push = true; StartCoroutine(PanCamera(carHome + new Vector2(4f, 3f), FitSize(15f, W), 4.5f)); }
                yield return null;
            }
            yield return FadeTo(1f, 1.1f);
            StartCoroutine(Volume(engineSrc, 0.35f, 0.6f));
            Destroy(root.gameObject);
            if (headlight != null) headlight.enabled = false;
            if (tailLight != null) tailLight.enabled = false;
            if (streetLampA != null) streetLampA.enabled = false;
            if (streetLampB != null) streetLampB.enabled = false;
        }

        /// <summary>Dos ruedas encima de las pintadas en el sprite del auto (mismo material y capa, una por delante).</summary>
        SpriteRenderer[] AddWheels(SpriteRenderer carSr)
        {
            if (wheelFrames == null || wheelFrames.Length == 0) return new SpriteRenderer[0];
            var list = new SpriteRenderer[WheelPx.Length];
            for (int i = 0; i < list.Length; i++)
            {
                var go = new GameObject("Rueda");
                go.transform.SetParent(carSr.transform, false);
                go.transform.localPosition = WheelPx[i] / 32f;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = wheelFrames[0];
                sr.sharedMaterial = carSr.sharedMaterial;
                sr.sortingLayerID = carSr.sortingLayerID;
                sr.sortingOrder = carSr.sortingOrder + 1;
                list[i] = sr;
            }
            return list;
        }

        /// <summary>
        /// Gira las ruedas según la velocidad (unidades por segundo, hacia la derecha). Como mucho 14 fotogramas por
        /// segundo: a la velocidad real los radios irían más rápido que la pantalla y parecerían quietos o hacia atrás.
        /// </summary>
        void SpinWheels(SpriteRenderer[] wheels, SpriteRenderer carSr, float speed, float dt)
        {
            if (wheels.Length == 0) return;
            float radius = WheelRadiusPx / 32f * carSr.transform.lossyScale.x;
            float stepsPerSecond = speed / (2f * Mathf.PI * radius) * (360f / 18f);
            wheelPhase += Mathf.Clamp(stepsPerSecond, -14f, 14f) * dt;
            int f = (int)Mathf.Repeat(Mathf.Floor(wheelPhase), wheelFrames.Length);
            foreach (var w in wheels) w.sprite = wheelFrames[f];
        }

        /// <summary>Inclina la cámara (grados) de forma suave; al acabar el corto se endereza sola.</summary>
        IEnumerator Roll(float degrees, float seconds)
        {
            float a0 = Mathf.DeltaAngle(0f, cam.transform.eulerAngles.z);
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime)
            {
                cam.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(a0, degrees, Mathf.SmoothStep(0f, 1f, t / seconds)));
                yield return null;
            }
            cam.transform.rotation = Quaternion.Euler(0f, 0f, skip ? 0f : degrees);
        }

        /// <summary>Lo que ocupan los animatrónicos que están en el escenario (sus sprites), en el mundo.</summary>
        Bounds StageBand()
        {
            var zones = MapZones.Instance;
            bool found = false; var b = new Bounds();
            foreach (var g in FindObjectsByType<EyeGlow>(FindObjectsSortMode.None))
            {
                Vector2 p = g.transform.position;
                var z = zones != null ? zones.ZoneAt(p) : null;
                if (z == null || z.name != "Escenario" || p.y < Gm(0f, 4100f).y) continue;   // solo los de la tarima
                var bb = g.BodyBounds;
                if (!found) { b = bb; found = true; } else b.Encapsulate(bb);
            }
            if (!found) b = new Bounds(Gm(1400f, 3860f), new Vector3(34f, 6f, 0f));
            return b;
        }

        /// <summary>Tamaño ortográfico para que quepa la caja entera (con margen, en unidades) en esta pantalla.</summary>
        float Fit(Bounds b, float margin) =>
            Mathf.Max(b.extents.y + margin, (b.extents.x + margin) / Mathf.Max(0.5f, cam.aspect));

        float FitSize(float wanted, float imageWidth) => Mathf.Min(wanted, imageWidth * 0.5f / Mathf.Max(0.5f, cam.aspect) - 0.2f);

        List<SpriteRenderer> Tiles(string n, Sprite s, float y, int order, Transform parent)
        {
            var list = new List<SpriteRenderer>();
            for (int i = 0; i < 4; i++)
            {
                var sr = WorldSprite(n, s, new Vector2(DriveCenter.x, y), order, parent);
                sr.flipX = (i & 1) == 1;     // A, A espejo, A, A espejo: sin costura al repetirse
                list.Add(sr);
            }
            return list;
        }

        static void PlaceTiles(List<SpriteRenderer> tiles, float cx, float offset, float w)
        {
            float span = w * tiles.Count;
            for (int i = 0; i < tiles.Count; i++)
            {
                float x = Mathf.Repeat(i * w - offset + span * 0.5f, span) - span * 0.5f;
                var p = tiles[i].transform.position;
                tiles[i].transform.position = new Vector3(cx + x, p.y, p.z);
            }
        }

        // ---------- 2. Llegada a la pizzería ----------
        IEnumerator Arrival()
        {
            var root = new GameObject("Pizzeria (exterior)").transform;
            root.SetParent(world.transform, false);
            WorldSprite("Fachada", exterior, ExteriorCenter, -1000, root);
            Vector2 signPos = Ext(1770f, 296f);
            var letters = WorldSprite("Letrero", null, signPos, -995, root);
            var signBloom = WorldSprite("Reflejo de neón", SoftDot(), signPos + new Vector2(0f, -3.25f), -998, root);
            signBloom.transform.localScale = new Vector3(23f, 3.4f, 1f);
            signBloom.color = new Color(1f, 0.18f, 0.46f, 0.18f);
            signBloom.enabled = false;
            var faces = new SpriteRenderer[signFaces != null ? signFaces.Length : 0];
            var faceShadows = new SpriteRenderer[faces.Length];
            for (int i = 0; i < faces.Length; i++)
            {
                faceShadows[i] = WorldSprite("Sombra de relieve", signFaces[i], signPos + new Vector2(0.08f, -0.09f), -997, root);
                faceShadows[i].color = new Color(0.12f, 0.08f, 0.08f, 0.58f);
                faceShadows[i].enabled = false;
                faces[i] = WorldSprite("Cara", signFaces[i], signPos, -996, root);
                faces[i].enabled = false;
            }
            // Tras el cristal de arriba de la hoja derecha de la puerta (la fachada no tiene ventanas).
            windowSr = WorldSprite("Silueta", windowFigure, Ext(1870f, 791f), -997, root);
            windowSr.enabled = false;
            Vector2 parked = Ext(900f, 1330f);
            var carSr = WorldSprite("Auto", car, Ext(-520f, 1330f), -500, root);
            carSr.transform.localScale = Vector3.one * 7f;
            var wheels = AddWheels(carSr);
            globalLight.intensity = 1f;
            globalLight.color = new Color(0.8f, 0.86f, 1f);
            Hold(Ext(1376f, 790f), FitSize(22f, ExtW / 32f));
            if (headlight != null) { headlight.enabled = true; headlight.transform.rotation = Quaternion.Euler(0f, 0f, -90f); }
            if (tailLight != null) tailLight.enabled = true;
            guard.SetActive(false);

            yield return WaitMusic(ArriveAt);
            StartCoroutine(FadeTo(0f, 1.4f));
            // Entra el auto y frena delante de la puerta.
            Vector2 from = carSr.transform.position;
            const float drive = 3.6f;
            bool braked = false;
            for (float t = 0f; t < drive && !skip; t += Time.deltaTime)
            {
                float k = 1f - Mathf.Pow(1f - t / drive, 3f);
                Vector2 before = carSr.transform.position;
                carSr.transform.position = Vector2.LerpUnclamped(from, parked, k) + new Vector2(0f, Mathf.Sin(t * 15f) * 0.04f * (1f - k));
                // Las ruedas giran con lo que avanza el auto: rápido al entrar, cada vez más lento al frenar.
                float dx = ((Vector2)carSr.transform.position - before).x;
                SpinWheels(wheels, carSr, Time.deltaTime > 0f ? dx / Time.deltaTime : 0f, Time.deltaTime);
                Vector2 cp = carSr.transform.position;
                if (headlight != null) headlight.transform.position = cp + new Vector2(13f, -1.6f);
                if (tailLight != null) tailLight.transform.position = cp + new Vector2(-13.4f, -0.8f);
                if (!braked && t > drive - 2.6f) { braked = true; if (brake != null) fxSrc.PlayOneShot(brake, 0.9f); StartCoroutine(Volume(engineSrc, 0f, 2.2f)); }
                yield return null;
            }
            carSr.transform.position = parked;
            yield return Wait(0.9f);
            // Apaga los faros y baja.
            if (headlight != null) headlight.enabled = false;
            if (tailLight != null) tailLight.enabled = false;
            AudioManager.PlaySfx(Sfx.UiClick, 0.3f);
            yield return Wait(0.4f);
            if (carDoor != null) fxSrc.PlayOneShot(carDoor, 0.9f);
            yield return Wait(0.5f);
            guard.SetActive(true);
            float vis = guardScale > 0f ? guardScale : 4.3f;
            guard.transform.localScale = Vector3.one * (7.4f / vis);
            Place(Ext(1420f, 1470f), Facing.Up);
            yield return Wait(0.3f);
            // Camina hasta la puerta, alejándose (se hace un poco más pequeño).
            yield return WalkStraight(Ext(1760f, 1196f), 2.7f, 7.4f / vis, 6.3f / vis);
            if (skip) yield break;
            yield return Wait(0.3f);

            // Relámpago: por un instante, una silueta tras el cristal de la puerta.
            yield return Lightning(0.3f, 1f);
            yield return Wait(0.7f);

            // El letrero vuelve a la vida: chisporrotea y se enciende letra a letra, y luego las caras.
            if (neon != null) fxSrc.PlayOneShot(neon, 1f);
            StartCoroutine(SlowPush(signPos + new Vector2(0f, -3.5f), FitSize(12.5f, ExtW / 32f), 9f));
            if (neonGlow != null) { neonGlow.enabled = true; neonGlow.intensity = 0f; neonGlow.transform.position = signPos + new Vector2(0f, -1f); }
            int n = signLetters != null ? signLetters.Length : 0;
            for (int i = 0; i < n && !skip; i++)
            {
                letters.sprite = signLetters[i];
                signBloom.enabled = true;
                if (neonGlow != null) neonGlow.intensity = 0.15f + 0.6f * (i + 1) / n;
                // Fallo de tubo de vez en cuando.
                if (Random.value < 0.25f) { letters.enabled = false; signBloom.enabled = false; yield return Wait(0.05f); letters.enabled = true; signBloom.enabled = true; }
                yield return Wait(0.07f);
            }
            yield return Flicker(letters, 3, signBloom);
            // Las secciones de la caja de luz se encienden una a una, como tubos: uno o dos parpadeos y se quedan.
            for (int i = 0; i < faces.Length && !skip; i++)
            {
                yield return Wait(0.32f);
                AudioManager.PlaySfx(Sfx.UiClick, 0.25f);
                faceShadows[i].enabled = true;
                faces[i].enabled = true;
            }
            StartCoroutine(Say(1));                 // Alfredo's Pizzería... sigue igual que cuando era niño.
            yield return Wait(1.2f);
            // La cara de Rufus falla y se apaga... y vuelve.
            if (faces.Length > 3) { yield return Flicker(faces[3], 4, faceShadows[3]); faces[3].enabled = false; faceShadows[3].enabled = false; yield return Wait(0.6f); faceShadows[3].enabled = true; faces[3].enabled = true; }
            yield return WaitMusic(53f);
            if (skip) yield break;
            // Empuja la puerta.
            if (entranceDoor != null) fxSrc.PlayOneShot(entranceDoor, 1f);
            yield return Wait(0.5f);
            StartCoroutine(Volume(ambSrc, 0.15f, 1.4f));
            yield return FadeTo(1f, 0.9f);
            if (neonGlow != null) neonGlow.enabled = false;
            raining = false;
            guard.transform.localScale = Vector3.one;
            Destroy(root.gameObject);
        }

        IEnumerator Flicker(SpriteRenderer sr, int times, SpriteRenderer companion = null)
        {
            for (int i = 0; i < times && !skip; i++)
            {
                sr.enabled = false;
                if (companion != null) companion.enabled = false;
                yield return Wait(Random.Range(0.03f, 0.09f));
                sr.enabled = true;
                if (companion != null) companion.enabled = true;
                yield return Wait(Random.Range(0.04f, 0.16f));
            }
        }

        /// <summary>Camina en línea recta (fuera del mapa no hay rejilla) mirando hacia arriba, cambiando de tamaño.</summary>
        IEnumerator WalkStraight(Vector2 to, float seconds, float scaleFrom, float scaleTo)
        {
            Vector2 from = GuardPos;
            guardAnim.fps = 7f;
            guardAnim.Play(true);
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime)
            {
                float k = t / seconds;
                guard.transform.position = Vector2.Lerp(from, to, k);
                guard.transform.localScale = Vector3.one * Mathf.Lerp(scaleFrom, scaleTo, k);
                yield return null;
            }
            guard.transform.position = to;
            guardAnim.Play(false);
        }

        /// <summary>Relámpago: dos o tres fogonazos irregulares y el trueno un poco después.</summary>
        IEnumerator Lightning(float thunderDelay, float thunderVol)
        {
            float g0 = globalLight.intensity;
            float[] on = { 0.07f, 0.05f, 0.11f };
            float[] off = { 0.06f, 0.09f, 0f };
            for (int i = 0; i < on.Length && !skip; i++)
            {
                globalLight.intensity = g0 * 2.6f;
                flash.color = new Color(0.85f, 0.9f, 1f, 0.32f);
                if (windowSr != null) windowSr.enabled = true;
                yield return Wait(on[i]);
                globalLight.intensity = g0;
                flash.color = Color.clear;
                if (windowSr != null) windowSr.enabled = false;
                if (off[i] > 0f) yield return Wait(off[i]);
            }
            if (windowSr != null) { Destroy(windowSr.gameObject); windowSr = null; }   // la siguiente vez ya no está
            shakeAmount = 0.25f;
            yield return Wait(thunderDelay);
            if (thunder != null && !skip) fxSrc.PlayOneShot(thunder, thunderVol);
        }

        // ---------- 3. Dentro ----------
        IEnumerator Inside()
        {
            freeCamera = false;
            flashlightInHand = true;
            globalLight.intensity = 0.32f;
            globalLight.color = new Color(0.55f, 0.62f, 0.88f);
            holdMusic = true;
            StartCoroutine(HoldUnderscore());
            StartCoroutine(Volume(ambSrc, 0.07f, 2f));   // la lluvia se oye amortiguada, afuera

            // Sala de entrada: entra por la puerta del WELCOME y se queda mirando la foto de los cuatro.
            Place(Gm(482f, 9175f), Facing.Down);
            Frame(new Vector2(0f, 1f), orthoSize, snap: true);
            SetFlashlight(true);
            AudioManager.PlaySfx(Sfx.FlashlightOn, 0.7f);
            yield return FadeTo(0f, 0.9f);
            yield return WalkTo(Gm(1519f, 9235f), 1.25f);
            if (skip) yield break;
            Face(Facing.Up);
            yield return Wait(0.3f);
            // La cámara deja al guardia y sube hasta la foto de los cuatro en la pared, centrándola...
            Vector2 mural = Gm(1511f, 8786f);
            follow = false;
            yield return PanCamera(mural + new Vector2(0f, -0.8f), 6.2f, 2.1f);
            // ...y se sigue acercando despacio mientras él habla, hasta que el cuadro casi llena la pantalla.
            var push = StartCoroutine(SlowPush(mural, 5.1f, 4.2f));
            yield return Say(2);                   // Mírenlos... todos juntos, como en las fiestas de cumpleaños.
            yield return Wait(0.35f);
            if (push != null) StopCoroutine(push);
            // Se aleja otra vez hasta el guardia, que sigue su camino.
            yield return PanCamera(GuardPos + new Vector2(1.5f, 1.5f), orthoSize, 1.5f);
            Frame(new Vector2(1.5f, 1.5f), orthoSize);
            yield return WalkAndFade(Gm(2400f, 9620f), 1.3f, 1.6f);

            // Escenario: entra por la puerta del lado y se detiene frente a los cuatro.
            // Encuadres calculados con los cuatro de verdad (sus sprites en el escenario) y la marca del guardia, para
            // que en cualquier pantalla salgan enteros: abre cerca de ellos y se aleja despacio hasta que caben los
            // cuatro arriba y el guardia abajo.
            Place(Gm(150f, 4472f), Facing.Right);
            Vector2 mark = Gm(1180f, 4300f);
            Bounds band = StageBand();
            Bounds all = band; all.Encapsulate(new Vector3(mark.x, mark.y - 0.4f, 0f)); all.Encapsulate(new Vector3(mark.x, mark.y + 3.6f, 0f));
            float wideSize = Fit(all, 1.0f);
            float bandSize = Fit(band, 0.6f);
            Vector2 wide = all.center, bandFocus = band.center;
            Hold(bandFocus, Mathf.Min(bandSize, wideSize) * 0.78f);   // de cerca: los del centro llenan el plano
            AudioManager.PlayLoop(Sfx.Heartbeat);
            yield return FadeTo(0f, 0.9f);
            yield return Wait(0.8f);
            var pull = StartCoroutine(SlowPush(wide, wideSize, 6.5f));
            yield return WalkTo(mark, 1.2f);
            if (skip) yield break;
            Face(Facing.Up);
            yield return Wait(0.6f);
            yield return Look(Facing.Left, 0.7f);
            yield return Look(Facing.Right, 0.7f);
            yield return Look(Facing.Down, 0.5f);     // les da la espalda...
            if (pull != null) StopCoroutine(pull);
            // ...y los ojos de Alfredo brillan: golpe de zoom a su cara, la cámara se tuerce y tiembla.
            Vector2 face = alfredoEyes != null ? (Vector2)alfredoEyes.EyeCenter : Gm(1568f, 3850f);
            if (eyesSting != null) fxSrc.PlayOneShot(eyesSting, 0.8f);
            if (alfredoEyes != null) alfredoEyes.Flash = 1f;
            StartCoroutine(Roll(-3.5f, 0.18f));
            yield return PanCamera(face, 2.6f, 0.2f);
            shakeAmount = 0.3f;
            yield return Wait(0.4f);
            if (alfredoEyes != null) alfredoEyes.Flash = 0f;
            // Vuelve atrás de golpe: cuando él se gira, ya no hay nada.
            StartCoroutine(Roll(0f, 0.45f));
            yield return PanCamera(wide, wideSize, 0.5f);
            yield return Look(Facing.Up, 0.4f);       // se gira: siguen quietos
            shakeAmount = 0.1f;
            // Mientras lo dice, la cámara se acerca despacio a los cuatro (siguen enteros en el plano).
            var close = StartCoroutine(SlowPush(Vector2.Lerp(wide, bandFocus, 0.6f), Mathf.Lerp(wideSize, bandSize, 0.6f), 3.2f));
            yield return Say(3);                      // ¿Me... estaban mirando?
            if (close != null) StopCoroutine(close);
            // No se va enseguida: duda, se convence de que no es nada y entonces sale (frases 6 a 8, voz en
            // Audio/v2/corto_inicio_guardia_6..8).
            yield return Wait(0.9f);
            yield return Say(5);                      // Debe ser el cansancio...
            yield return Look(Facing.Right, 0.55f);   // repasa el escenario con la linterna, de Alfredo a Rufus
            yield return Look(Facing.Up, 0.45f);
            yield return Say(6);                      // Son solo trajes viejos. Nada más.
            yield return Wait(0.6f);
            yield return Say(7);                      // Mejor me voy a la oficina.
            AudioManager.StopLoop(Sfx.Heartbeat);
            Frame(new Vector2(0f, -1.5f), orthoSize);
            yield return WalkAndFade(Gm(1407f, 4760f), 1.35f, 1.5f);

            // Arcade, de paso.
            Place(Gm(1407f, 2170f), Facing.Down);
            Frame(new Vector2(0f, -1.5f), orthoSize, snap: true);
            yield return FadeTo(0f, 0.5f);
            yield return WalkAndFade(Gm(1420f, 3080f), 1.4f, 1.7f);

            // Oficina: se planta frente a las cámaras. Empieza el turno.
            Place(Gm(940f, 760f), Facing.Down);
            Frame(new Vector2(0f, -0.5f), orthoSize - 0.5f, snap: true);
            yield return FadeTo(0f, 0.5f);
            yield return WalkTo(Gm(656f, 1330f), 1.2f);
            if (skip) yield break;
            Face(Facing.Up);
            Frame(new Vector2(0f, 1.6f), orthoSize - 2f);
            yield return Wait(0.4f);
            yield return Say(4);                      // Bueno... solo son seis horas.
            yield return Wait(0.4f);
        }

        /// <summary>Camina hacia la salida y, sin llegar, funde a negro (corte de montaje).</summary>
        IEnumerator WalkAndFade(Vector2 target, float speed, float fadeAfter)
        {
            var walk = StartCoroutine(WalkTo(target, speed));
            yield return Wait(fadeAfter);
            yield return FadeTo(1f, 0.45f);
            if (walk != null) StopCoroutine(walk);
            guardAnim.Play(false);
        }

        /// <summary>
        /// Mientras el guardia recorre la pizzería suena el tramo tranquilo de la música; si dura más, ese tramo se
        /// repite con un fundido cruzado para que el golpe final no llegue antes del título.
        /// </summary>
        IEnumerator HoldUnderscore()
        {
            if (music == null) yield break;
            var a = musicSrc; var b = musicSrc2;
            while (holdMusic && !skip)
            {
                if (a.isPlaying && a.time > HoldUntil)
                {
                    b.time = HoldFrom; b.volume = 0f; b.Play();
                    for (float t = 0f; t < 1.5f && holdMusic; t += Time.deltaTime)
                    {
                        a.volume = MusicVol(1f - t / 1.5f); b.volume = MusicVol(t / 1.5f);
                        yield return null;
                    }
                    a.Stop(); b.volume = MusicVol(1f);
                    var tmp = a; a = b; b = tmp;
                    musicSrc = a; musicSrc2 = b;
                }
                yield return null;
            }
        }

        // ---------- 4. Título ----------
        IEnumerator Finale()
        {
            holdMusic = false;
            // Fundido a negro mientras la música baja; el golpe final cae con el título.
            var src = musicSrc;
            float v0 = src.volume;
            for (float t = 0f; t < 0.9f && !skip; t += Time.deltaTime)
            {
                fade.color = new Color(0f, 0f, 0f, t / 0.9f);
                src.volume = Mathf.Lerp(v0, 0f, t / 0.9f);
                yield return null;
            }
            fade.color = Color.black;
            musicSrc2.Stop();
            if (music != null)
            {
                // Siempre al mismo punto, justo antes del golpe (la pantalla está en negro: el salto no se nota).
                src.time = FinaleAt - 0.15f;
                if (!src.isPlaying) src.Play();
                src.volume = MusicVol(1f);
            }
            StartCoroutine(Volume(ambSrc, 0f, 2f));
            var title = Label("Titulo", new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), 112, FontStyle.Normal);
            title.font = GameFonts.Bold;
            title.verticalOverflow = VerticalWrapMode.Overflow;
            title.text = "FIVE NIGHTS AT ALFREDO'S";
            var outline = title.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.6f, 0f, 0f, 0.9f); outline.effectDistance = new Vector2(4f, -4f);
            var sub = Label("Noche", new Vector2(0.5f, 0.5f), new Vector2(0f, -80f), 46, FontStyle.Italic);
            sub.text = "Primera noche";
            yield return WaitMusic(FinaleAt);
            // Se enciende con fallos, como el letrero.
            float[] steps = { 1f, 0f, 1f, 0.2f, 1f };
            float[] times = { 0.07f, 0.06f, 0.1f, 0.05f, 0f };
            for (int i = 0; i < steps.Length && !skip; i++)
            {
                title.color = new Color(0.92f, 0.12f, 0.1f, steps[i]);
                if (times[i] > 0f) yield return Wait(times[i]);
            }
            shakeAmount = 0.4f;
            for (float t = 0f; t < 1.2f && !skip; t += Time.deltaTime) { sub.color = new Color(0.85f, 0.82f, 0.76f, t / 1.2f); yield return null; }
            for (float t = 0f; t < 8.5f && !skip; t += Time.deltaTime)
            {
                title.rectTransform.localScale = Vector3.one * (1f + 0.006f * t);
                if (Random.value < 0.012f) title.color = new Color(0.92f, 0.12f, 0.1f, 0.35f);
                else title.color = new Color(0.92f, 0.12f, 0.1f, 1f);
                yield return null;
            }
            for (float t = 0f; t < 1.8f && !skip; t += Time.deltaTime)
            {
                float a = 1f - t / 1.8f;
                title.color = new Color(0.92f, 0.12f, 0.1f, a);
                sub.color = new Color(0.85f, 0.82f, 0.76f, a);
                src.volume = MusicVol(a);
                yield return null;
            }
        }

        // ---------- Lluvia en pantalla ----------
        void BuildRain()
        {
            rainRoot = Stretch("Lluvia", screenFx);
            for (int i = 0; i < 120; i++)
            {
                var go = new GameObject("Gota", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(rainRoot, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0f, 0f);
                rt.sizeDelta = new Vector2(Random.Range(2f, 3.5f), Random.Range(38f, 90f));
                rt.localRotation = Quaternion.Euler(0f, 0f, -14f);
                rt.anchoredPosition = new Vector2(Random.Range(0f, 2400f), Random.Range(0f, 1200f));
                var img = go.GetComponent<Image>();
                img.color = new Color(0.78f, 0.84f, 0.95f, Random.Range(0.08f, 0.22f));
                img.raycastTarget = false;
                drops.Add(rt);
            }
            rainRoot.gameObject.SetActive(false);
        }

        void Update()
        {
            if (rainRoot == null) return;
            if (rainRoot.gameObject.activeSelf != raining) rainRoot.gameObject.SetActive(raining);
            if (!raining) return;
            float dt = Time.deltaTime;
            var size = ((RectTransform)overlayRoot.transform).rect.size;
            foreach (var d in drops)
            {
                var p = d.anchoredPosition + new Vector2(0.25f, -1f) * (2100f * dt * (d.sizeDelta.y / 64f));
                if (p.y < -100f) p = new Vector2(Random.Range(-200f, size.x + 100f), size.y + Random.Range(0f, 200f));
                d.anchoredPosition = p;
            }
        }
    }
}
