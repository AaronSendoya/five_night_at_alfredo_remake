using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>
    /// Cortometraje antes de la noche 5, con la misma vista cenital del juego y sobre el mapa real.
    /// El guardia termina la cuarta noche y oye golpes detrás del escenario; cruza el arcade y el escenario (en las
    /// fotos viejas eran cinco animatrónicos, ahí solo hay cuatro) y entra al cuarto secreto a ver de cerca a Shadow
    /// Alfredo. De pronto la puerta tapiada estalla en mil pedazos: al fondo de la sala clausurada, apenas
    /// iluminado, hay un traje amarillo inmóvil: ¿animatrónico o solo un traje? Sus ojos se encienden un instante.
    /// El guardia huye corriendo hasta la oficina, el lugar más seguro. Cierre: la silueta del nuevo animatrónico,
    /// sin una palabra. La linterna es la misma del juego (haz, centro y halo, desde la mano).
    /// Se reproduce siempre antes de la noche 5 y se puede saltar con el botón Saltar.
    /// </summary>
    public class Night5Cinematic : MonoBehaviour
    {
        [SerializeField] Camera cam;
        [SerializeField] ZoneCamera zoneCamera;
        [SerializeField] LightingController lighting;
        [SerializeField] Light2D globalLight;
        [Tooltip("Haz de la linterna (igual que el del juego)")]
        [SerializeField] Light2D flashlight;
        [Tooltip("Centro del haz (igual que el del juego)")]
        [SerializeField] Light2D core;
        [SerializeField] Light2D halo;
        [SerializeField] Light2D lamp;
        [SerializeField] GameObject doorPatch;
        [SerializeField] Transform fausto;
        [SerializeField] PlayerController player;

        [Header("Guardia")]
        [SerializeField] DirectionalSprites guardSprites;
        [SerializeField] DirectionalSprites guardRunSprites;
        [SerializeField] float guardScale = 4.3f;
        [SerializeField] float guardSpeedScale = 0.55f;   // camina más despacio que en el juego: inseguro, alerta

        [Header("Sonido")]
        [SerializeField] AudioClip ambience;
        [SerializeField] AudioClip boards;
        [SerializeField] AudioClip presence;
        [SerializeField] AudioClip eyesSting;
        [SerializeField] AudioClip scream;
        [SerializeField] AudioClip panting;
        [SerializeField] AudioClip reveal;

        [Header("Fausto")]
        [SerializeField] Sprite faustoSprite;
        [Tooltip("Capa de los ojos encendidos, del mismo tamaño que faustoSprite (solo píxeles de los ojos)")]
        [SerializeField] Sprite faustoEyesSprite;
        [Tooltip("Al fondo de la sala clausurada (píxeles del original)")]
        [SerializeField] Vector2 faustoDeepGm = new Vector2(4384f, 7230f);
        [Tooltip("Voz del guardia, en orden de la historia")]
        [SerializeField] AudioClip[] guardLines;
        [SerializeField] string[] guardTexts;

        [Header("Cámara")]
        [SerializeField] float orthoSize = 9f;
        [SerializeField] float followSmooth = 0.45f;

        AudioSource ambSrc, fxSrc, voiceSrc, pantSrc;
        bool running;
        readonly List<GameObject> debris = new List<GameObject>();
        Sprite pixel;
        Button skipButton;
        Image fade;
        Text caption, skipHint;
        RawImage grain;
        Texture2D grainTex;
        Color32[] grainPx;
        bool skip;

        // Guardia del corto
        GameObject guard;
        SpriteFrameAnimator guardAnim;
        HeldFlashlight guardHeld;
        float guardAim = 0f;
        Vector2 lastGuardPos;
        Facing guardFacing = Facing.Up;

        // Cámara
        bool follow;
        Vector2 camFocus, camVel, camOffset;
        float camSize, camSizeTarget, camSizeVel;
        float shakeAmount;

        static Vector2 Gm(float x, float y) => GameUnits.FromGm(x, y);
        Vector2 GuardPos => guard != null ? (Vector2)guard.transform.position : Vector2.zero;
        float GuardBody => 52f / 32f * guardScale * 0.5f;   // centro del cuerpo sobre los pies

        public IEnumerator Play()
        {
            // Todo lo demás de la interfaz se oculta; el juego aún no está en marcha (nada se mueve).
            var canvases = FindObjectsByType<Canvas>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            foreach (var c in canvases) if (c.isRootCanvas) c.enabled = false;
            BuildOverlay();
            ambSrc = gameObject.AddComponent<AudioSource>();
            fxSrc = gameObject.AddComponent<AudioSource>();
            voiceSrc = gameObject.AddComponent<AudioSource>();
            pantSrc = gameObject.AddComponent<AudioSource>();
            pantSrc.loop = true; pantSrc.clip = panting; pantSrc.volume = 0f;
            ambSrc.loop = true; ambSrc.clip = ambience; ambSrc.volume = 0f; ambSrc.Play();

            bool zc = zoneCamera.enabled, lc = lighting.enabled;
            float prevSize = cam.orthographicSize;
            float prevGlobal = globalLight.intensity;
            Color prevColor = globalLight.color;
            zoneCamera.enabled = false;
            lighting.enabled = false;
            globalLight.intensity = 0.3f;    // penumbra azulada: se reconocen las salas, la linterna marca el camino
            globalLight.color = new Color(0.5f, 0.58f, 0.85f);
            camSize = camSizeTarget = orthoSize;
            cam.orthographicSize = orthoSize;
            lamp.enabled = false;
            if (doorPatch != null) doorPatch.SetActive(false);   // al principio la puerta sigue tapiada
            SetPlayerVisible(false);
            // La linterna real del jugador se apaga durante el corto (el guardia lleva la suya).
            var playerLight = FindFirstObjectByType<Flashlight>();
            bool playerLightActive = playerLight != null && playerLight.gameObject.activeSelf;
            if (playerLightActive) playerLight.gameObject.SetActive(false);
            CreateGuard();
            // Fausto se guarda donde estaba (se coloca al fondo de la sala durante el corto).
            Vector3 faustoHome = fausto != null ? fausto.position : Vector3.zero;
            var eyes = fausto != null ? fausto.Find("Ojos") : null;
            var eyesLight = eyes != null ? eyes.GetComponent<Light2D>() : null;
            bool eyesWereOn = eyesLight != null && eyesLight.enabled;
            var eyeGlow = fausto != null ? fausto.GetComponentInChildren<EyeGlow>(true) : null;
            var doorsBefore = new List<bool>();
            foreach (var d in OfficeDoor.All) doorsBefore.Add(d != null && d.IsClosed);

            StartCoroutine(Grain());
            StartCoroutine(SkipWatcher());

            if (!skip) yield return Scene();

            // Fin: restaura todo como estaba y deja la puerta abierta (noche 5).
            follow = false;
            fade.color = Color.black;
            ambSrc.Stop(); fxSrc.Stop(); voiceSrc.Stop(); pantSrc.Stop();
            if (fausto != null) fausto.position = faustoHome;
            if (eyesLight != null) eyesLight.enabled = eyesWereOn;
            if (eyeGlow != null) { eyeGlow.Master = 1f; eyeGlow.Flash = 0f; }
            for (int i = 0; i < OfficeDoor.All.Count && i < doorsBefore.Count; i++)
                if (OfficeDoor.All[i] != null) OfficeDoor.All[i].SetClosed(doorsBefore[i], false);
            foreach (var d in debris) if (d != null) Destroy(d);
            debris.Clear();
            AudioManager.StopLoop(Sfx.Heartbeat);
            if (doorPatch != null) doorPatch.SetActive(true);
            SetFlashlight(false); lamp.enabled = false;
            globalLight.intensity = prevGlobal; globalLight.color = prevColor;
            cam.orthographicSize = prevSize;
            cam.transform.rotation = Quaternion.identity;
            if (guard != null) Destroy(guard);
            SetPlayerVisible(true);
            if (playerLightActive && playerLight != null) playerLight.gameObject.SetActive(true);
            zoneCamera.enabled = zc; lighting.enabled = lc;
            zoneCamera.Snap();
            foreach (var c in canvases) if (c != null) c.enabled = true;
            StopAllCoroutines();
            if (grainTex != null) Destroy(grainTex);
            if (glowTex != null) Destroy(glowTex);
            if (vignetteTex != null) Destroy(vignetteTex);
            Destroy(overlayRoot);
        }

        IEnumerator Scene()
        {
            // 1. Oficina: termina la cuarta noche; un golpe lejano detrás del escenario.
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
            yield return Wait(1.1f);

            // La puerta tapiada estalla en mil pedazos.
            Vector2 door = Gm(4400f, 5330f);
            fxSrc.PlayOneShot(boards, 1f);
            StartCoroutine(Volume(ambSrc, 0.15f, 0.2f));
            shakeAmount = 0.9f;
            if (doorPatch != null) doorPatch.SetActive(true);
            SpawnDebris(door);
            StartCoroutine(DoorFlash(door));
            Face(Facing.Up);
            yield return Recoil(0.9f, 0.16f);
            follow = false;
            yield return PanCamera(door + new Vector2(0f, -1.5f), orthoSize - 0.5f, 1.4f);
            yield return Wait(0.8f);
            yield return FadeTo(1f, 0.35f);

            // 5. Al fondo de la sala clausurada: un traje inmóvil, apenas iluminado. Sin palabras de él.
            if (skip) yield break;
            Vector2 deep = Gm(faustoDeepGm.x, faustoDeepGm.y);
            if (fausto != null) fausto.position = deep;
            var eyes = fausto != null ? fausto.Find("Ojos") : null;
            var eyesLight = eyes != null ? eyes.GetComponent<Light2D>() : null;
            if (eyesLight != null) eyesLight.enabled = false;       // apagado: parece solo un traje
            var glow = fausto != null ? fausto.GetComponentInChildren<EyeGlow>(true) : null;
            if (glow != null) { glow.Master = 0f; glow.Flash = 0f; }
            float bodyH = 49f / 32f * 4.9f * 1.12f;   // sprite de Fausto: 49 px de alto
            globalLight.intensity = 0.03f;
            // Luz de la lámpara de lado y desde arriba: deja ver la mitad de su cuerpo, el resto en sombra.
            lamp.enabled = true;
            lamp.lightType = Light2D.LightType.Point;
            lamp.transform.SetPositionAndRotation(deep + new Vector2(-4.5f, bodyH * 1.05f), Quaternion.Euler(0f, 0f, 225f));   // apunta abajo a la derecha, hacia él
            lamp.pointLightOuterRadius = 11f; lamp.pointLightInnerRadius = 1f;
            lamp.pointLightOuterAngle = 70f; lamp.pointLightInnerAngle = 25f;
            lamp.intensity = 0.55f;
            camFocus = deep + new Vector2(0.5f, bodyH * 0.55f);
            camSize = camSizeTarget = orthoSize;
            StartCoroutine(Volume(ambSrc, 0.08f, 0.5f));
            if (presence != null) fxSrc.PlayOneShot(presence, 1f);
            StartCoroutine(SlowPush(camFocus + new Vector2(0f, 0.6f), orthoSize - 2f, 7f));
            StartCoroutine(LampWaver(7f));
            yield return FadeTo(0f, 1.4f);
            yield return Wait(2.2f);
            yield return Say(5);                       // ¿Eso es... un animatrónico? ¿O es solo un traje?
            yield return Wait(0.6f);
            // Sus ojos se encienden un instante.
            if (eyesSting != null) fxSrc.PlayOneShot(eyesSting, 1f);
            yield return Wait(0.95f);
            // Sus ojos (los del dibujo) se encienden un instante.
            if (glow != null) { glow.Master = 1f; glow.Flash = 1f; }
            if (eyesLight != null) eyesLight.enabled = true;
            shakeAmount = 0.35f;
            yield return Wait(0.45f);
            if (glow != null) { glow.Master = 0f; glow.Flash = 0f; }
            if (eyesLight != null) eyesLight.enabled = false;
            lamp.enabled = false;
            if (scream != null) voiceSrc.PlayOneShot(scream, 0.55f * SaveSystem.SfxVolume);
            yield return Wait(0.5f);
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

        IEnumerator PanCamera(Vector2 to, float size, float seconds)
        {
            Vector2 a = camFocus; float s0 = camSize;
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                camFocus = Vector2.Lerp(a, to, k);
                camSize = camSizeTarget = Mathf.Lerp(s0, size, k);
                yield return null;
            }
        }

        IEnumerator SlowPush(Vector2 to, float size, float seconds)
        {
            Vector2 a = camFocus; float s0 = camSize;
            for (float t = 0f; t < seconds && !skip && !follow; t += Time.deltaTime)
            {
                float k = t / seconds;
                camFocus = Vector2.Lerp(a, to, k);
                camSize = camSizeTarget = Mathf.Lerp(s0, size, k);
                yield return null;
            }
        }

        /// <summary>La lámpara vieja vibra un poco, sin parpadear del todo.</summary>
        IEnumerator LampWaver(float seconds)
        {
            float baseI = lamp.intensity;
            for (float t = 0f; t < seconds && !skip && lamp.enabled; t += Time.deltaTime)
            {
                float n = Mathf.PerlinNoise(t * 6f, 0.4f);
                lamp.intensity = baseI * (n < 0.18f ? 0.45f : 0.85f + 0.3f * n);
                yield return null;
            }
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
            lamp.pointLightOuterRadius = 10f; lamp.pointLightInnerRadius = 1f;
            lamp.enabled = true;
            for (float t = 0f; t < 1.6f && !skip; t += Time.deltaTime)
            {
                float k = t / 1.6f;
                lamp.intensity = Mathf.Lerp(2.6f, 0.45f, Mathf.Sqrt(k)) * (0.9f + 0.2f * Mathf.PerlinNoise(t * 20f, 1.3f));
                yield return null;
            }
            lamp.intensity = 0.45f;
        }

        Sprite softDot;

        /// <summary>Astillas y polvo que salen despedidos de la puerta.</summary>
        void SpawnDebris(Vector2 at)
        {
            if (pixel == null)
            {
                var tex = new Texture2D(2, 2) { filterMode = FilterMode.Point };
                tex.SetPixels(new[] { Color.white, Color.white, Color.white, Color.white }); tex.Apply();
                pixel = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
            }
            if (softDot == null)
            {
                var g = (Texture2D)GlowTexture();
                softDot = Sprite.Create(g, new Rect(0, 0, g.width, g.height), new Vector2(0.5f, 0.5f), g.width);
            }
            var reference = guard.GetComponentInChildren<SpriteRenderer>();
            for (int i = 0; i < 85; i++)
            {
                bool dust = i >= 60;
                var go = new GameObject(dust ? "Polvo" : "Astilla");
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = dust ? softDot : pixel;
                if (reference != null) { sr.sharedMaterial = reference.sharedMaterial; sr.sortingLayerID = reference.sortingLayerID; }
                float shade = Random.Range(0.55f, 1f);
                sr.color = dust ? new Color(0.55f, 0.52f, 0.48f, 0.55f) : new Color(0.42f * shade, 0.28f * shade, 0.16f * shade, 1f);
                go.transform.position = at + new Vector2(Random.Range(-1.8f, 1.8f), Random.Range(-0.4f, 0.6f));
                go.transform.localScale = dust ? Vector3.one * Random.Range(1.6f, 3.2f) : new Vector3(Random.Range(0.25f, 0.9f), Random.Range(0.1f, 0.24f), 1f);
                go.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
                debris.Add(go);
                float ang = Random.Range(-160f, -20f) * Mathf.Deg2Rad;     // hacia abajo y a los lados
                Vector2 vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * (dust ? Random.Range(2f, 5f) : Random.Range(6f, 18f));
                StartCoroutine(FlyDebris(go.transform, sr, vel, dust));
            }
        }

        IEnumerator FlyDebris(Transform t, SpriteRenderer sr, Vector2 vel, bool dust)
        {
            float spin = Random.Range(-720f, 720f);
            float life = dust ? Random.Range(1.2f, 2.2f) : Random.Range(0.4f, 0.9f);
            for (float a = 0f; a < life && t != null; a += Time.deltaTime)
            {
                float k = 1f - a / life;
                t.position += (Vector3)(vel * k * Time.deltaTime);
                t.Rotate(0f, 0f, spin * k * Time.deltaTime);
                sr.sortingOrder = Mathf.RoundToInt(-t.position.y * 10f) + 5;
                if (dust) { var c = sr.color; c.a = 0.55f * k; sr.color = c; t.localScale *= 1f + 0.6f * Time.deltaTime; }
                yield return null;
            }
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

        Texture2D glowTex;
        Texture GlowTexture()
        {
            if (glowTex != null) return glowTex;
            const int N = 64;
            glowTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(N / 2f, N / 2f)) / (N / 2f);
                    float a = Mathf.Clamp01(1f - d); a = a * a;
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            glowTex.SetPixels32(px); glowTex.Apply(false);
            return glowTex;
        }

        // ---------- Voz del guardia ----------
        IEnumerator Say(int i, float tail = 0.35f)
        {
            if (skip || guardTexts == null || i >= guardTexts.Length) yield break;
            var clip = guardLines != null && i < guardLines.Length ? guardLines[i] : null;
            if (clip != null) voiceSrc.PlayOneShot(clip, SaveSystem.SfxVolume);
            yield return Caption(guardTexts[i], clip != null ? clip.length + tail : 2.4f, true);
        }

        IEnumerator SayAfter(int i, float delay)
        {
            yield return Wait(delay);
            yield return Say(i);
        }

        // ---------- Guardia ----------
        void CreateGuard()
        {
            SpriteRenderer reference = player != null ? player.GetComponentInChildren<SpriteRenderer>(true) : null;
            guard = new GameObject("Guardia (corto)");
            var visual = new GameObject("Visual");
            visual.transform.SetParent(guard.transform, false);
            visual.transform.localScale = new Vector3(guardScale, guardScale, 1f);
            var sr = visual.AddComponent<SpriteRenderer>();
            if (reference != null) { sr.sharedMaterial = reference.sharedMaterial; sr.sortingLayerID = reference.sortingLayerID; }
            guardAnim = visual.AddComponent<SpriteFrameAnimator>();
            guardAnim.SetFrames(guardSprites.Get(guardFacing), false);
            guardAnim.StepAdvanced += s => { if ((s & 1) == 1 && !skip) AudioManager.PlayStep(running ? 1f : 0.5f); };
            visual.AddComponent<SpriteMotion>().ConfigurePixelPerfect();
            // La misma linterna en la mano que el jugador (gira 360° y la luz sale de su lente).
            var template = player != null ? player.GetComponentInChildren<HeldFlashlight>(true) : null;
            if (template != null) guardHeld = HeldFlashlight.CloneOnto(template, sr);
            guard.AddComponent<YSort>();
        }

        void SetPlayerVisible(bool visible)
        {
            if (player == null) return;
            foreach (var r in player.GetComponentsInChildren<SpriteRenderer>(true)) r.enabled = visible;
        }

        void Place(Vector2 p, Facing f)
        {
            guard.transform.position = p;
            lastGuardPos = p;
            Face(f);
            guardAim = f.ToAngle();
            guardAnim.Play(false);
        }

        void Face(Facing f)
        {
            guardFacing = f;
            guardAnim.SetFrames((running ? guardRunSprites : guardSprites).Get(f), true);
        }

        IEnumerator Look(Facing f, float hold)
        {
            Face(f);
            yield return Wait(hold);
        }

        /// <summary>Camina por el mapa (ruta A* de la NavGrid: rodea muebles y paredes).</summary>
        IEnumerator WalkTo(Vector2 target, float speedScale = 1f, bool run = false)
        {
            running = run;
            Face(guardFacing);
            var path = new List<Vector2>();
            if (NavGrid.Instance == null || !NavGrid.Instance.FindPath(GuardPos, target, path) || path.Count == 0)
            {
                path.Clear();
                path.Add(target);
            }
            float speed = run ? GameUnits.Speed(6f) * 1.55f * speedScale : GameUnits.Speed(6f) * guardSpeedScale * speedScale;
            guardAnim.fps = run ? 13f : 8f * guardSpeedScale * speedScale;
            guardAnim.Play(true);
            foreach (var wp in path)
            {
                while (!skip)
                {
                    Vector2 p = GuardPos;
                    Vector2 d = wp - p;
                    float step = speed * Time.deltaTime;
                    if (d.magnitude <= step) { guard.transform.position = wp; break; }
                    Vector2 dir = d.normalized;
                    var f = FacingUtil.FromVector(dir, guardFacing);
                    if (f != guardFacing) Face(f);
                    guard.transform.position = p + dir * step;
                    yield return null;
                }
                if (skip) break;
            }
            guardAnim.Play(false);
            if (running) { running = false; Face(guardFacing); }
        }

        /// <summary>Retrocede de golpe mirando al frente (susto).</summary>
        IEnumerator Recoil(float distance, float seconds)
        {
            Vector2 a = GuardPos, b = a + Vector2.down * distance;
            guardAnim.fps = 14f;
            guardAnim.Play(true);
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime)
            {
                guard.transform.position = Vector2.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t / seconds));
                yield return null;
            }
            guard.transform.position = b;
            guardAnim.Play(false);
        }

        /// <summary>Mismos valores que la linterna del juego a oscuras: haz 2,3, centro 1,6 y halo 0,45.</summary>
        void SetFlashlight(bool on)
        {
            if (flashlight != null) { flashlight.enabled = on; flashlight.intensity = 2.3f; }
            if (core != null) { core.enabled = on; core.intensity = 1.6f; }
            if (halo != null) { halo.enabled = on; halo.intensity = 0.45f; }
        }

        /// <summary>Mano que sostiene la linterna, en píxeles del sprite (32x52, origen en los pies). Igual que Flashlight.</summary>
        static Vector2 HandOffset(Facing f)
        {
            switch (f)
            {
                case Facing.Down: return new Vector2(5f, 12f);
                case Facing.Up: return new Vector2(-5f, 16f);
                case Facing.Right: return new Vector2(9f, 13.5f);
                default: return new Vector2(-9f, 13.5f);
            }
        }

        // ---------- Cámara ----------
        /// <summary>Encuadre de la toma: desplazamiento respecto a los pies del guardia y tamaño.</summary>
        void Frame(Vector2 offset, float size, bool snap = false)
        {
            camOffset = offset;
            camSizeTarget = size;
            follow = true;
            if (snap)
            {
                camFocus = GuardPos + offset;
                camVel = Vector2.zero;
                camSize = size;
                camSizeVel = 0f;
            }
        }

        void LateUpdate()
        {
            if (guard == null) return;
            float dt = Time.deltaTime;

            // Linterna: igual que en el juego (nace en la mano y apunta a donde mira).
            // Apunta hacia donde camina (360°), girando como una mano y sin salirse del lado del cuerpo.
            Vector2 gp = GuardPos, mv = gp - lastGuardPos;
            lastGuardPos = gp;
            float aimTarget = guardAnim.IsPlaying && mv.sqrMagnitude > 1e-6f && mv.sqrMagnitude < 1f ? Mathf.Atan2(-mv.x, mv.y) * Mathf.Rad2Deg : guardFacing.ToAngle();
            guardAim = Mathf.MoveTowardsAngle(guardAim, aimTarget, 600f * dt);
            float faceAng = guardFacing.ToAngle();
            guardAim = Mathf.Repeat(faceAng + Mathf.Clamp(Mathf.DeltaAngle(faceAng, guardAim), -70f, 70f), 360f);
            Vector2 lens;
            if (guardHeld != null)
            {
                guardHeld.Visible = true;
                guardHeld.Angle = guardAim;
                guardHeld.Behind = guardFacing == Facing.Up;
                lens = guardHeld.LensWorld;
            }
            else lens = GuardPos + HandOffset(guardFacing) * (guardScale / 32f);
            if (flashlight != null) flashlight.transform.parent.SetPositionAndRotation(lens, Quaternion.Euler(0f, 0f, guardAim));
            // Misma variación mínima de bombilla que la linterna del juego.
            if (flashlight != null && flashlight.enabled)
            {
                float k = 1f + (Mathf.PerlinNoise(Time.time * 7f, 0.3f) - 0.5f) * 0.06f;
                flashlight.intensity = 2.3f * k;
                if (core != null) core.intensity = 1.6f * k;
                if (halo != null) halo.intensity = 0.45f * k;
            }

            if (follow)
            {
                Vector2 lead = guardAnim.IsPlaying ? guardFacing.ToVector() * 1.2f : Vector2.zero;
                camFocus = Vector2.SmoothDamp(camFocus, GuardPos + camOffset + lead, ref camVel, followSmooth);
                camSize = Mathf.SmoothDamp(camSize, camSizeTarget, ref camSizeVel, 0.9f);
            }
            // Cámara en mano muy leve: casi imperceptible, pero quita la rigidez.
            float tt = Time.time;
            Vector2 drift = new Vector2(Mathf.PerlinNoise(tt * 0.35f, 3.1f) - 0.5f, Mathf.PerlinNoise(7.7f, tt * 0.3f) - 0.5f) * 0.25f;
            shakeAmount = Mathf.MoveTowards(shakeAmount, 0f, dt * 1.2f);
            Vector2 shake = shakeAmount > 0f ? Random.insideUnitCircle * shakeAmount : Vector2.zero;
            Vector2 p = ClampToZone(camFocus, camSize) + drift + shake;
            cam.orthographicSize = camSize;
            cam.transform.position = new Vector3(p.x, p.y, -10f);
        }

        /// <summary>Que el encuadre no muestre el vacío fuera de la sala.</summary>
        Vector2 ClampToZone(Vector2 c, float size)
        {
            var zones = MapZones.Instance;
            var z = zones != null ? zones.ZoneAt(follow ? GuardPos : camFocus) : null;
            if (z == null) return c;
            float hh = size, hw = size * cam.aspect;
            Rect r = z.rect;
            c.x = r.width > hw * 2f ? Mathf.Clamp(c.x, r.xMin + hw, r.xMax - hw) : r.center.x;
            c.y = r.height > hh * 2f ? Mathf.Clamp(c.y, r.yMin + hh, r.yMax - hh) : r.center.y;
            return c;
        }

        IEnumerator Wait(float s) { for (float t = 0f; t < s && !skip; t += Time.deltaTime) yield return null; }

        IEnumerator FadeTo(float alpha, float seconds)
        {
            float a0 = fade.color.a;
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime)
            {
                fade.color = new Color(0f, 0f, 0f, Mathf.Lerp(a0, alpha, t / seconds));
                yield return null;
            }
            fade.color = new Color(0f, 0f, 0f, alpha);
        }

        IEnumerator Volume(AudioSource s, float target, float seconds)
        {
            float v0 = s.volume;
            target *= SaveSystem.AmbienceVolume;
            for (float t = 0f; t < seconds; t += Time.deltaTime) { s.volume = Mathf.Lerp(v0, target, t / seconds); yield return null; }
            s.volume = target;
        }

        /// <param name="guard">true = habla el guardia (blanco, normal); false = Fausto o un rótulo (cálido, en cursiva).</param>
        IEnumerator Caption(string text, float seconds, bool guard = false)
        {
            caption.text = text;
            caption.fontStyle = guard ? FontStyle.Normal : FontStyle.Italic;
            Color baseColor = guard ? new Color(0.95f, 0.95f, 0.95f) : new Color(0.92f, 0.86f, 0.78f);
            for (float t = 0f; t < seconds && !skip; t += Time.deltaTime)
            {
                float a = Mathf.Min(1f, t / 0.25f) * Mathf.Min(1f, (seconds - t) / 0.35f);
                caption.color = new Color(baseColor.r, baseColor.g, baseColor.b, a);
                yield return null;
            }
            if (caption.text == text) caption.text = "";
        }

        /// <summary>El botón Saltar aparece al segundo; el botón Atrás de Android (Escape) también salta.</summary>
        IEnumerator SkipWatcher()
        {
            yield return new WaitForSeconds(1f);
            if (skipButton != null) skipButton.gameObject.SetActive(true);
            while (!skip)
            {
                if (Input.GetKeyDown(KeyCode.Escape)) Skip();
                yield return null;
            }
        }

        void Skip()
        {
            if (skip) return;
            skip = true;
            if (voiceSrc != null) voiceSrc.Stop();
            AudioManager.PlaySfx(Sfx.UiClick);
            if (skipButton != null) skipButton.interactable = false;
        }

        // ---------- Capa visual: barras de cine, viñeta, grano y fundidos ----------
        GameObject overlayRoot;

        void BuildOverlay()
        {
            overlayRoot = new GameObject("Corto noche 5", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = overlayRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 950;
            var scaler = overlayRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            var v = Stretch("Viñeta").gameObject.AddComponent<RawImage>();
            v.texture = VignetteTexture();
            v.color = new Color(0f, 0f, 0f, 0.85f);
            v.raycastTarget = false;
            grain = Stretch("Grano").gameObject.AddComponent<RawImage>();
            grain.color = new Color(1f, 1f, 1f, 0.025f);   // grano sutil: la escena es oscura y el ruido no debe taparla
            grain.raycastTarget = false;
            Bar("Barra arriba", 1f);
            Bar("Barra abajo", 0f);
            fade = Stretch("Fundido").gameObject.AddComponent<Image>();
            fade.color = Color.black;
            fade.raycastTarget = false;
            caption = Label("Texto", new Vector2(0.5f, 0f), new Vector2(0f, 150f), 40, FontStyle.Italic);
            skipHint = Label("Saltar (texto)", new Vector2(1f, 0f), new Vector2(-180f, 50f), 24, FontStyle.Normal);
            skipHint.text = "";
            BuildSkipButton();
        }

        /// <summary>Botón Saltar abajo a la derecha, sobre la barra de cine: opcional, no se salta por accidente.</summary>
        void BuildSkipButton()
        {
            var go = new GameObject("Boton saltar", typeof(RectTransform), typeof(Image), typeof(Button), typeof(Outline));
            go.transform.SetParent(overlayRoot.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
            rt.pivot = new Vector2(1f, 0f);
            rt.anchoredPosition = new Vector2(-40f, 22f);
            rt.sizeDelta = new Vector2(250f, 78f);
            var img = go.GetComponent<Image>();
            img.color = new Color(0f, 0f, 0f, 0.55f);
            go.GetComponent<Outline>().effectColor = new Color(1f, 1f, 1f, 0.45f);
            skipButton = go.GetComponent<Button>();
            skipButton.onClick.AddListener(Skip);
            var label = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(go.transform, false);
            var lrt = (RectTransform)label.transform;
            lrt.anchorMin = Vector2.zero; lrt.anchorMax = Vector2.one; lrt.offsetMin = lrt.offsetMax = Vector2.zero;
            var t = label.GetComponent<Text>();
            t.font = GameFonts.Bold;
            t.text = "SALTAR  \u25BA";
            t.fontSize = 32;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = new Color(1f, 1f, 1f, 0.9f);
            t.raycastTarget = false;
            go.SetActive(false);
        }

        Texture2D vignetteTex;
        Texture2D VignetteTexture()
        {
            const int W = 128, H = 72;
            vignetteTex = new Texture2D(W, H, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[W * H];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float dx = (x + 0.5f) / W * 2f - 1f, dy = (y + 0.5f) / H * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx * 0.8f + dy * dy * 1.1f);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.55f, 1.25f, d));
                    px[y * W + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            vignetteTex.SetPixels32(px);
            vignetteTex.Apply(false);
            return vignetteTex;
        }

        RectTransform Stretch(string n)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(overlayRoot.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        RectTransform Bar(string n, float y)
        {
            var rt = Stretch(n);
            rt.anchorMin = new Vector2(0f, y); rt.anchorMax = new Vector2(1f, y);
            rt.pivot = new Vector2(0.5f, y);
            rt.sizeDelta = new Vector2(0f, 120f);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Color.black; img.raycastTarget = false;
            return rt;
        }

        Text Label(string n, Vector2 anchor, Vector2 pos, int size, FontStyle style)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(overlayRoot.transform, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(1600f, 90f);
            var t = go.AddComponent<Text>();
            t.fontSize = size; t.fontStyle = style; t.alignment = TextAnchor.MiddleCenter;
            GameFonts.Apply(t);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.raycastTarget = false; t.text = "";
            go.AddComponent<Shadow>().effectColor = Color.black;
            return t;
        }

        IEnumerator Grain()
        {
            grainTex = new Texture2D(240, 135, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            grainPx = new Color32[240 * 135];
            grain.texture = grainTex;
            while (true)
            {
                for (int i = 0; i < grainPx.Length; i++) { byte b = (byte)Random.Range(40, 150); grainPx[i] = new Color32(b, b, b, 255); }
                grainTex.SetPixels32(grainPx);
                grainTex.Apply(false);
                yield return new WaitForSeconds(0.05f);
            }
        }

        void OnDestroy()
        {
            if (vignetteTex != null) Destroy(vignetteTex);
        }
    }
}
