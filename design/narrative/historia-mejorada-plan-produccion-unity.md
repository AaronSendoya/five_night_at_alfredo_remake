# Plan de producción para Unity: historia mejorada

**Estado:** PLAN. No se ha tocado ninguna escena, script, prefab, sprite, animación ni mecánica, ni se ha generado ningún asset ni consumido ningún crédito. **Fecha:** 2026-12-17.
**Escala:** esfuerzo S (hasta 1 día), M (2-4 días), L (más de 4 días), de una persona. Riesgo B/M/A. «Por confirmar» = no verificado en el código.
**Regla de oro:** el contenido de la escena sale de los builders (menú «Alfredo/1. Construir escenas»: `GameSceneBuilder.Build` reescribe `Game.unity` y llama a `EntranceBuilder`, `AmbienceBuilder` y `GameUiBuilder`). Un cambio solo en la escena se pierde; todo va al builder. `AmbienceBuilder` tiene el menú 6 para aplicar decoración a la escena abierta.
**Intocable:** la lógica de luz independiente, fusibles, apagones y linterna; la IA, rutas y velocidades; las 3 vidas.
**Decisiones del director creativo (2026-12-17):** iluminación en puntos (Cuarto secreto off 0,21 → 0,19; Mantenimiento 0,185 → 0,175); el letrero conserva el texto exacto del sprite actual; para la originalidad, cada animatrónico recibe un cambio mínimo de accesorio o color, sin rediseño, que se aprueba antes de producir los sprites 360° y los jumpscares (ver `character-differentiation.md`).
**Dependencias externas:** `level-integration.md` (colocación de fragmentos por sala; ya escrito, NAR-02 lo usa). La referencia está en `design/reference/mural_heads.png` (copia fuera de `Assets/`, nunca un recurso del juego; el original sigue en la carpeta temporal de origen). Su uso, solo como concepto y con criterios de originalidad, está definido en `cinematic-review.md` §1 «Referencia conceptual». LET-02, LET-06 y ART-05 **no están bloqueados**.

---

## A. Narrativa

**NAR-01 · Bandera persistente de fragmentos.** Máscara de bits en PlayerPrefs (25 bits caben en un entero; clave nueva, p. ej. `alfredo.fragments`), con `MarkFragment`, `HasFragment` y un contador de ★. Campo opcional `fragmentId` en `InspectableNote` (por defecto, ninguno). Se marca al mostrar la **última** línea de `lines[]`. Persiste al morir y al repetir noche; `ResetProgress` la borra.
- Archivos: `SaveSystem.cs` (junto a :72-83), `InspectableNote.cs` (ruta por confirmar), `GameSceneBuilder.cs` (asignar ids).
- Dep.: ids de `dialogue/fragmentos.md`. Recursos: ninguno.
- Aceptación: prueba de editor: la primera línea no marca, la última sí; morir y reintentar conserva; Nueva partida deja 0; ≥8 de 12 ★ activa la rama alternativa.
- Riesgo B · S-M.

**NAR-02 · Los 25 fragmentos (12 ★) y sus textos.** Textos de `dialogue/fragmentos.md` con los 5 retoques aprobados (cada pieza esencial en tres fragmentos clave) y F20 «quinta unidad». La colocación por sala se toma de `level-integration.md`; aquí no se duplica.
- Archivos: `GameSceneBuilder.cs` / `AmbienceBuilder.cs` (las rutas exactas las fija el level-designer).
- Dep.: NAR-01, `level-integration.md`. Recursos: iconos (`InspectableNote.icon`) y clips opcionales.
- Aceptación: tras Build existen 25 `InspectableNote` con `fragmentId` únicos; los 12 ★ son alcanzables antes de la noche 6 (lo confirma el level-designer).
- Riesgo B · M-L.

**NAR-03 · Textos nuevos con claves es-419.** NightLore, amanecer N6, HUD, susurros y fragmentos (`dialogue/textos-noche.md`). **Por confirmar** si el proyecto tiene un sistema de localización: no está verificado. Si no existe, la alternativa mínima es una tabla de cadenas por clave (decisión técnica, no narrativa).
- Archivos: por confirmar. Recursos: ninguno.
- Aceptación: ningún texto nuevo queda incrustado en un script sin clave; sin «vosotros».
- Riesgo M · M.

**NAR-04 · Final y epílogo.** Ramas «Seis noches» (principal) y «Te encontré» (≥8 ★), tras `PaycheckRoutine` (`GameManager.cs:160`) y antes de Victory. La pantalla de victoria pierde «Continuará...» (`ScreenPanels.cs:75`). Nueva clase sobre `CinematicBase` (Say, Caption, WalkTo, Look, FadeTo, Skip), montada por el builder como `introCinematic` y `night5Cinematic`.
- Dep.: NAR-01, CIN-02 (arte del final), AUD-02, `dialogue/cinematicas.md` §3-4.
- Aceptación: ambas ramas alcanzables con un atajo de depuración; omitibles; saltar deja el mismo estado final; ningún fotograma intermedio.
- Riesgo M · L.

**NAR-05 · Corto de la noche 4.** Regrabar `cine.n4.l1` («Tres noches... y sigo vivo.», `guardLines[0]`) y 2 rótulos de apertura y cierre (N4-01). Textos asignados en `GameSceneBuilder.cs:795`.
- Dep.: AUD-02. Aceptación: el subtítulo dura el clip más 0,35 s. Riesgo B · S.

**NAR-06 · Rufus y Shadow, textos.** Subtítulo de Rufus a «Ahoy... ahí estás.»; «Te encontré» reservada al final alternativo. Las 5 frases de Shadow (`vo.shadow.01-05`) ya están redactadas. **Por confirmar** qué dice el audio inglés de Rufus: solo cambia el subtítulo.
- Aceptación: ningún subtítulo de susto contiene «Te encontré». Riesgo B · S.

---

## B. Arte y audio

**ART-01 · Iluminación 1b: respuesta a la linterna (opción B recomendada).** Normal maps de todos los fotogramas, brillos pintados de 1-2 px en ojos, metal y plástico, y `sp_sombra_contacto_0` (32×10, compartido). Los normal maps se hacen **después** de los sprites definitivos.
- Recursos: 240 normal maps de 48×48 (Laigter o SpriteIlluminator, por confirmar; Pixel Engine no los genera, por confirmar), 1 sombra, 0 créditos.
- Dep.: ART-02 tandas 1 y 2.
- Aceptación: los criterios de `av-direction.md` §1b (lado iluminado ≥2× más claro; sombra hacia el lado opuesto al jugador).
- Riesgo M · L.

**ART-02 · Animatrónicos en 8 direcciones.** 5 personajes × 8 direcciones × (4 de caminar + 2 de reposo) = **240 fotogramas de 48×48** (Fausto 48×49), PPU 32, pivote en los pies, sin espejo en ejecución. Tanda 1: 4 cardinales (120); tanda 2: 4 diagonales (120). Cada personaje con su andar (Alfredo pesado, Matilda contoneo, Bongo mástil, Rufus inclinado, Fausto liso). Sin rediseñar.
- Carpetas: `sp_freddy`, `sp_chica`, `sp_bonnie_*_guitarra`, `sp_foxy`, `sp_springbonnie`.
- Recursos: Pixel Engine para bocetos y limpieza manual. Créditos: **por confirmar** (`check_balance` no consultado); orden de magnitud, unas 40 generaciones de ciclo más reintentos.
- Aceptación: sin parpadeo en una ruta a 45°; pies sin patinar más de 1 px por ciclo; reconocible por silueta.
- Riesgo M · L.

**ART-03 · Cinco jumpscares animados (160×90).** Alfredo 8, Matilda 7, Bongo 8, Rufus 7 y Fausto 7: **37 fotogramas** (unos 58 KB c/u, ≈2,1 MB), con capa de ojos aparte y acción característica por personaje (`av-direction.md` §3). Se mantienen las 3 imágenes de 64×36 como respaldo.
- Recursos: Pixel Engine (bocetos) y limpieza manual; créditos por confirmar.
- Dep.: puerta G3 (Alfredo como prueba de estilo).
- Aceptación: cada personaje se reconoce en <1 s; ≤3 destellos por segundo y ninguno >25 % de pantalla; fotogramas invertidos revisados.
- Riesgo M · L.

**ART-04 · Game over «Ahora eran cinco».** 3 fotogramas de 160×90 (≈175 KB): G0 cenital en grises de 8 tonos; G1-G2 primer plano del traje de repuesto sin pintar, ojos humanos sobresaliendo, sin sangre, cuello azul del uniforme. Usa la marca vacía `sp_deco_marca_vacia_0` (INT-12). Además, recolorear la sangre pintada de la Sala clausurada como suciedad (sprite exacto por confirmar en `AmbienceBuilder`).
- Aceptación: cada ojo ≥6 px y reconocible en <0,5 s en un móvil de 6"; supera la lista de originalidad.
- Riesgo M · M.

**ART-05 · Letrero de Alfredo's Pizza.** `sp_corto_letrero_panel_0` más 4 capas `_luz_0..3` (≈1200×350, por confirmar), cuatro ilustraciones caricaturescas propias (Alfredo, Matilda, Bongo, Rufus) que tocan el marco; **Fausto ausente** (solo la pintura nueva con 4 tornillos, LET-03); las letras `signLetters` no cambian; no se pegan los sprites normales. Goteo y reflejo de neón (LET-05).
- Dep.: referencia (`design/reference/mural_heads.png`) y boceto aprobado (G1).
- Aceptación: LET-01 a LET-06 de `cinematic-review.md` §1.
- Riesgo M · M-L.

**ART-06 · Coche y revisión de planos.** Carrocería separada, 4 ruedas nítidas y 3 borrosas (11×11), sombra, 3 salpicaduras, gotas y reflejo (AUT-01 a AUT-06). Intro: marca vacía, cristal con lluvia (3), ruido de pantalla (3), `sp_epilogo_dibujo_0`, exterior del final. Recursos reutilizados: `Motes()` de la noche 4.
- Aceptación: lista de calidad de `cinematic-review.md` §5. Riesgo B · M.

**ART-07 · Originalidad: retirada de referencias.** Redibujar la imagen del periódico sin teléfono ni nombre comercial, con el titular «SE BUSCA PERSONAL / turno de noche» y sin «¡Gran Apertura!» (ND-06; intro y epílogo principal usan el mismo archivo), la caja de merchandising (`AmbienceBuilder.cs:109`, texto exacto por confirmar) y revisar gráficos. Sustituir la risa `snd_freddy_laugh.mp3` y descartar los `ignited-*-jumpscare*.mp3`.
- Recursos: 1 imagen y 1 clip de risa propio (si se genera, créditos por confirmar y con aprobación).
- Riesgo B · M.

**AUD-01 · Voces de los jumpscares (inglés, subtítulos es-419).** Verificar por escucha (`dialogue/voces.md` §2.1) que cada animatrónico mantiene una voz fija; regrabar solo lo que falle. No mezclar `Audio/` y `Audio/v2/` en un personaje. Créditos: **no se estiman hasta la escucha**.
- Riesgo B · S.

**AUD-02 · Audio nuevo aprobable (no generar).** 5 frases de Shadow (327 caracteres, con 0,4 s de silencio inicial; `voz_shadow_1..5`), `cine_guardia_1_v2` (27 car.), 3 líneas del guardia del final, `corto_inicio_conteo` y `cine_final_cerradura`. Estimación: ≈ caracteres en créditos de voz (**por confirmar** con `account_get_usage`, no consultado); los efectos, aparte. Primera muestra: `vo.shadow.03` (51 car.).
- Cadena `voice_fx.py` «grabación de fiesta»: por confirmar por escucha.
- Riesgo B · M.

---

## C. Técnica

**TEC-01 · Iluminación 1a: valores.** Cuarto secreto off 0,21 → 0,19 y Mantenimiento 0,185 → 0,175 (puntos; pendiente de confirmar). `LightingController.cs:66-67` (`DefaultRooms()`, línea 52) y los mismos valores serializados en `Game.unity` (por confirmar si el Build los toma del valor por defecto o hay que sincronizarlos). Global off 0,065 y las demás salas, sin cambios.
- Aceptación: lectura en ejecución de ambos valores; diferencia de las demás salas = 0.
- Riesgo B · S.

**TEC-02 · Iluminación 1b: prototipo y medición Android.** Alfredo con normal map y `ShadowCaster2D` (6-8 vértices, sin autosombra) en un solo animatrónico; calidad *Fast* en el haz; escala de la textura de luz 0,5 (afecta a todo el juego: medir regresión). Sin tocar fusibles ni la lógica de linterna; los ajustes de propiedades del haz van en `Flashlight.cs`/builder (lugar de creación por confirmar). Un `ShadowCaster2D` móvil puede costar CPU: **por medir**.
- Dep.: dispositivo de referencia.
- Aceptación: ≤1,5 ms extra con 5 animatrónicos en el haz; mismo comportamiento de luz.
- Riesgo A · M.

**TEC-03 · Iluminación 1b: aplicación.** Texturas secundarias `_NormalMap` por atlas de personaje (512×512) y 5 `ShadowCaster2D` en el builder.
- Dep.: ART-01, TEC-02 aprobado (G2). Riesgo M · M.

**TEC-04 · Selector de 8 sectores.** Hoy `Facing` tiene 4 valores (`Facing.cs:6`), `FromVector` usa el eje dominante (:22-31) y `DirectionalSprites` 4 arrays (:48-53); el jugador lo comparte. Propuesta: tipo nuevo para animatrónicos con histéresis de ~10° y 8 arrays, sin tocar el del jugador; en `AnimatronicMotor.cs:133` cambia solo la elección de sprite. **Por confirmar** que el motor no usa `Facing` para visión o IA. Si faltan diagonales, caer al cardinal más cercano (se puede publicar tras la tanda 1).
- Aceptación: sin parpadeo a 45°; comparando 5 min con la misma semilla, las posiciones por tick son idénticas antes y después.
- Dep.: aprobación del cambio (G6). Riesgo M · M.

**TEC-05 · Secuencias de jumpscare.** `JumpscareFx.Show(frames, fallback, seconds, line)` (:64), llamado desde `ScreenPanels.cs:96-98` ← `GameManager.CaughtRoutine` (:174-223). Añadir: fotogramas con tiempos y eventos (impacto, audio), asignación por personaje en `GameSceneBuilder.cs:1039` con respaldo a las imágenes actuales, embestida de cámara del mundo (−30 % ortográfico en 0,12 s; dueño de la cámara por confirmar), subtítulo en el instante del `PlayClip`, cola +0,5 s, sin alterar vidas ni duración ≥2,2 s. Audio por `FindScream` (:630-647).
- Dep.: ART-03, AUD-01. Aceptación: sin secuencia se ve lo de hoy; el audio arranca en su fotograma ±1; el subtítulo no precede al audio.
- Riesgo M · L.

**TEC-06 · Game over en el panel actual.** Imagen y secuencia dentro del panel «FIN DEL TURNO» (`GameUiBuilder.cs:302-311`, texto en `ScreenPanels.cs:83-88`), solo con 0 vidas (`GameManager.cs:205-209`): G0, corte, G1-G2 a 4 fps y G1 al 35 % tras el texto; botones activos a 1,0 s. Ajuste «Ocultar imagen» en PlayerPrefs (ubicación en la interfaz de ajustes por confirmar).
- Aceptación: la lógica de las 3 vidas no cambia; con el ajuste activo se ve el panel actual; el texto se lee en ≤3,5 s.
- Dep.: ART-04. Riesgo B · S-M.

**TEC-07 · Orden de la noche 1.** Hoy el tutorial va **antes**: `GameManager.cs:99` (noche 1 y `!TutorialSeen` → estado Tutorial) → `FinishTutorial` (:103) → `IntroRoutine` (:113: `NewspaperIntro.Play` y `introCinematic.Play`). Pasa a: periódico → intro (completa o saltada) → negro de 0,3 s → tutorial (solo si no se vio) → panel de noche → Playing. Saltar el corto lleva al mismo estado que terminarlo (INT-14). Reintentar la noche 1 tras un game over no repite periódico ni intro si `cine_1` está marcado (comportamiento actual por confirmar) ni el tutorial si `TutorialSeen`; Nueva partida lo reinicia todo.
- Archivos: `GameManager.cs:99-113`, `SaveSystem.cs:72-83`, `NewspaperIntro.cs`, `CinematicBase.Skip`.
- Aceptación: matriz de 6 casos (primera vez, saltar periódico, saltar intro, reintento, tutorial ya visto, Nueva partida) sin fotograma intermedio.
- Riesgo M · M.

**TEC-08 · Coche, letrero y planos en código.** Ruedas hijas con θ = x/r, `floor(θ/22,5°) mod 4` y rueda borrosa con histéresis (20/24 rad/s); balanceo solo en la carrocería a píxel entero; luz del letrero por secciones; destellos del relámpago ≥0,34 s (INT-04); poste por charco (INT-01). Archivos: `IntroCinematic.cs`, `Night5Cinematic.cs` y el builder.
- Dep.: ART-05, ART-06. Aceptación: AUT-01 a AUT-03 y LET-04; sin rueda hacia atrás a 30 y 60 fps.
- Riesgo M · M-L.

**TEC-09 · Shadow a 5 voces.** Sustituir las 4 cadenas en inglés del array `lines` de `ShadowFreddy` en `GameSceneBuilder.cs` (instancia en :482) y ampliar la carga `i < 4` a 5 con `voz_shadow_5`.
- Dep.: AUD-02. Aceptación: 5 frases es-419 con voz y subtítulo; sin repetir la anterior. Riesgo B · S.

**TEC-10 · Originalidad en código.** `NewspaperIntro.cs:14` (`ImageName = "imagen de inicio"`; basta reemplazar el archivo de `Assets/Resources/` con el mismo nombre), `AudioBuilder.cs:15` (`snd_freddy_laugh.mp3`), retirar el respaldo `ignited-` de `GameSceneBuilder.cs:627-647`, `AmbienceBuilder.cs:109` (merch) y `MenuSceneBuilder.cs:164` (contiene «Freddy»; por confirmar si se ve). Renombrar archivos internos: **opcional**.
- Aceptación: búsqueda de cadenas de la franquicia (nombre comercial, teléfono, `ignited`, `freddy_laugh`, «MERCH») sin resultados visibles; revisión visual y auditiva firmada por el director.
- Dep.: ART-07. Riesgo B · S-M.

**TEC-11 · Presupuesto Android.** Medición de partida antes de tocar nada (ms por fotograma, memoria, tamaño del APK) y repetición en cada hito. Peso añadido: 240 fotogramas ≈2,2 MB más otro tanto de normales, 37 de susto ≈2,1 MB (cargar bajo demanda, por confirmar), atlas por personaje de 512×512.
- Aceptación: sin regresión >1,5 ms ni fallos de memoria en el dispositivo de referencia. Riesgo M · M.

---

## 1. Grafo de dependencias

```mermaid
graph TD
  G0[G0 decisiones y dispositivo] --> TEC01[TEC-01 valores luz]
  G0 --> TEC11[TEC-11 medición base]
  TEC11 --> TEC02[TEC-02 prototipo luz]
  TEC02 --> G2{G2}
  ART02a[ART-02 tanda 1] --> TEC02
  G2 --> ART01[ART-01 normales]
  ART02a --> ART02b[ART-02 tanda 2]
  ART02b --> TEC04[TEC-04 8 sectores]
  ART02b --> ART01
  ART01 --> TEC03[TEC-03 aplicar luz]
  G3{G3 estilo susto Alfredo} --> ART03[ART-03]
  ART03 --> TEC05[TEC-05 jumpscares]
  AUD01[AUD-01] --> TEC05
  ART03 --> ART04[ART-04 game over]
  ART04 --> TEC06[TEC-06]
  NAR01[NAR-01 bandera] --> NAR02[NAR-02 fragmentos]
  LI[level-integration.md] --> NAR02
  NAR01 --> NAR04[NAR-04 final]
  ART06[ART-06] --> NAR04
  AUD02[AUD-02] --> NAR04
  AUD02 --> TEC09[TEC-09]
  REF[mural_heads.png] --> ART05[ART-05 letrero]
  ART05 --> TEC08[TEC-08]
  TEC07[TEC-07 orden noche 1]
  ART07[ART-07] --> TEC10[TEC-10]
```

## 2. Escaleta por hitos

1. **H0 · Sin código ni créditos.** Cerrar G0: puntos o porcentaje, dispositivo de referencia, ruta de `mural_heads.png`, sistema de localización.
2. **H1 · Bajo riesgo.** TEC-01, NAR-01, NAR-06, NAR-05 (texto), TEC-07 y el bug de `ResetProgress`; INT-04 (destellos). Medición base TEC-11 antes de empezar.
3. **H2 · Pruebas de rendimiento Android.** TEC-02 con un animatrónico, tanda 1 de Alfredo. Resultado: G2 (opción A o B).
4. **H3 · Originalidad.** ART-07 y TEC-10 (bajo riesgo, requisito obligatorio, sin dependencias).
5. **H4 · Cinemática.** AUT-01/02/03 (poco arte), INT-01, INT-12, ART-05 al llegar la referencia, TEC-08.
6. **H5 · Susto de prueba y game over.** ART-03 solo Alfredo (G3), TEC-05 con Alfredo, ART-04 y TEC-06.
7. **H6 · Voces.** Tras G4: AUD-01, AUD-02, TEC-09.
8. **H7 · Animatrónicos.** Tanda 1 completa, TEC-04 con respaldo, tanda 2, normales (ART-01) y TEC-03.
9. **H8 · Resto de sustos.** Matilda, Bongo, Rufus y Fausto.
10. **H9 · Narrativa en el mundo.** NAR-02, NAR-03, NAR-04 con `level-integration.md`.
11. **H10 · Cierre.** Prueba de regresión, auditoría de originalidad, medición Android final.

## 3. Puertas de aprobación del director

| Puerta | Qué debe ver o aprobar | Libera |
|---|---|---|
| G0 | Puntos (0,19 / 0,175) o porcentaje (0,206 / 0,183); dispositivo; ruta de la referencia | TEC-01, TEC-02, ART-05 |
| G1 | Boceto del letrero frente a la referencia, sin Fausto | Arte final del letrero |
| G2 | Captura y medición del prototipo de luz (≤1,5 ms) | 240 normal maps, TEC-03 |
| G3 | Un susto de Alfredo (160×90) en el juego | Los otros 4 y el game over |
| G4 | Una muestra de voz (`vo.shadow.03`) y la línea del guardia; presupuesto de créditos aprobado | Resto del audio |
| G5 | G1 del game over en un móvil de 6" y el ajuste «Ocultar imagen» | Integración |
| G6 | Cambio de código a 8 sectores | TEC-04 |
| G7 | Matriz de casos de la noche 1 | Integración final |
| G8 | Firma de la auditoría de originalidad | Cierre |

**Estado de G0 (2026-12-17):** luz en **puntos** (aprobado); referencia en `design/reference/mural_heads.png`, ignorada por Git (hecho); matriz de la noche 1 **aprobada** (G7 adelantado: intro omitible, tutorial tras la intro, «Reintentar» tras game over va directo al panel, Nueva partida reinicia todo y corrige `cine_5`/`cine_4`); muestras de voz aprobadas para preparar (`vo.shadow.03`, `cine.n4.l1`), sin generar; susto de Alfredo aprobado como prototipo, sin generar; prueba de Unity Localization aprobada en rama aislada. **PENDIENTE: dispositivo Android físico de referencia** (modelo sin confirmar). TEC-11 y G2 no se ejecutan hasta tenerlo; no se hacen benchmarks en dispositivos arbitrarios.

**Aprobado el 2026-12-18:** presupuesto (ElevenLabs hasta 1.000 créditos para el audio narrativo; Pixel Engine 18 créditos para los bocetos del susto de Alfredo; el resto del arte, a decidir entre renovación, compra o mano); TEC-05 con golpe de cámara, según el storyboard (`production/narrative/historia-mejorada/jumpscare-alfredo-storyboard.md`). Hecho: muestras G4 generadas (`Herramientas/audio_elevenlabs/muestras/`, 42 créditos) y 3 bocetos de composición del susto (`production/narrative/historia-mejorada/bocetos-susto-alfredo/`, 18 créditos). Emulador de Android Studio (x86_64, API 36) autorizado solo para pruebas rápidas de funcionamiento; no sustituye al dispositivo de referencia para medir rendimiento. Unity Localization: pendiente de decisión (prueba aislada superada en `five_nights_loc_spike`).

## 4. Bugs preexistentes (opcionales)

- **`ResetProgress` pone `cine_5` a 0** (`SaveSystem.cs:77`), pero la clave usada es `cine_4` (`MarkCinematicSeen(4)`); `DebugTools.cs:53` repite `cine_5`. Debería reiniciar `cine_1` y `cine_4`.
- **Noche 4:** `night5Cinematic.Play` no consulta `CinematicSeen` y se repite siempre; decidir si es intencionado.
- **Sincronía de susto** (`dialogue/voces.md` §5): el subtítulo llega hasta 2,4 s antes de la voz y la segunda embestida pisa la última sílaba. Se corrige dentro de TEC-05.
- **Shadow:** la carga `i < 4` deja la quinta frase sin voz; se corrige dentro de TEC-09.
- **`AudioManager.CutEverything`:** por confirmar si corta sonidos sueltos (prioridad de voces).
- **`MenuSceneBuilder.cs:164`:** contiene «Freddy»; revisar si es texto visible.
