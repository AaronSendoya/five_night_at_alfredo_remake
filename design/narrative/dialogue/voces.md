# Voces de los animatrónicos: guiones, subtítulos e interpretación

**Estado:** PROPUESTA del writer. **No se ha generado audio ni gastado créditos de ElevenLabs.** Nada se graba hasta que el director creativo apruebe las muestras.
**Autor:** writer · **Fecha:** 2026-12-17
**Correcciones aprobadas (2026-12-17):** «Te encontré» queda reservado para el final alternativo. El subtítulo `sub.rufus.02` cambia de «Ahoy... te encontré.» a «Ahoy... ahí estás.»; la clave y el audio inglés no cambian. Se actualiza la nota N1.
**Fase 5:** los cambios mínimos de diseño aprobados (Rufus con pañuelo pirata y farol apagado, sin parche ni garfio; Alfredo con gorra verde y silbato; resto de paletas) **no afectan a las voces**. Ninguna ficha ni nota de interpretación cita accesorios: Rufus conserva el acento pirata, que es voz y no vestuario. Las edades aparentes de las fichas son de los animatrónicos (ND-09 las permite); no hay ninguna edad infantil. Autorrevisión: todas las líneas tienen clave, 120 caracteres o menos y están en es-419; no hay placeholders.
**Decisiones del director que se aplican:** (1) las frases actuales de jumpscare y caza siguen en inglés, con subtítulos es-419; (2) Shadow Alfredo tendrá hasta 5 frases nuevas en es-419, con estilo de animador de fiestas antiguo; (3) una identidad vocal fija por personaje; (4) audio, subtítulos y animación deben ir sincronizados; (5) no se genera audio sin aprobar antes las muestras.

---

## 0. Qué existe hoy (base de la propuesta)

- **Voces guardadas:** cada personaje ya tiene **una voz guardada** en ElevenLabs: `Herramientas/audio_elevenlabs/state.json` → `voices.<personaje>` (Alfredo, Bongo, Matilda, Rufus, Fausto y el guardia). Se generan con el modelo `eleven_v4` (`lines_manifest.json`) y con la cadena de efectos propia de cada personaje en `voice_fx.json`.
- **Shadow Alfredo** usa hoy la **voz de Alfredo** con la cadena `shadow` (-12 semitonos, mucho cuerpo grave, sala 0,35). Sus 4 frases están en inglés y en el código: `GameSceneBuilder.cs`, en el array `lines` de `ShadowFreddy`, que carga `voz_shadow_1..4`.
- **Subtítulos:** los de las frases de muerte salen de `Audio/frases_<personaje>.txt`, una línea por clip y en el mismo orden que `frase_<personaje>_N`. Ya están en español.
- **Prioridad de archivos:** el juego usa `Audio/v2/` si el archivo existe (`AudioBuilder.UseV2 = true`). Si alguno falta, recurre en silencio al original de `Audio/`, que tiene **otra voz**. Hoy están los 20 `frase_*`, los 5 `caza_*`, los 5 `susto_*` y los 4 `voz_shadow_*` en v2.

**Regla de consistencia propuesta:** cada personaje tiene una sola voz guardada, el modelo `eleven_v4`, la misma cadena de `voice_fx.json` en todas sus frases (y una sola variante fija para los gritos), y siempre las mismas etiquetas de timbre (§1). No hay ajustes por línea ni voces de muestra sin guardar.

---

## 1. Fichas de identidad vocal

| | Alfredo | Matilda | Bongo | Rufus | Fausto | Shadow Alfredo |
|---|---|---|---|---|---|---|
| **Timbre** | Barítono aterciopelado y redondo | Mujer de voz brillante y cantarina | Hombre joven de voz suave y aireada | Voz grave de grava, garganta curtida | Viejo, seco y gastado, con vocal fry | El de Alfredo, pero más delgado y lejano |
| **Registro** | Grave | Medio-agudo; sube a chillido en el pico | Medio, pegado al susurro | Grave-medio | El más grave del reparto | Medio-grave (menos grave que Alfredo vivo) |
| **Edad aparente** | 60 años | 45 | 25 | 45 | Anciano, sin edad clara | El Alfredo de hace años |
| **Ritmo** | Lento, solemne, de maestro de ceremonias | Ráfagas rápidas que se cortan de golpe | Arrastrado, con pausas soñadoras | Mordido y rápido, con consonantes que gruñen | Lentísimo, con pausas largas | Ritmo de animador, con arrastres de cinta |
| **Procesado (fijo)** | `voice_fx.alfredo`: -7 st, cuerpo saturado, flutter de servo 6 Hz | `voice_fx.matilda`: -4 st, flutter rápido 14 Hz (cacareo mecánico) | `voice_fx.bongo`: -5 st, vibrato lento y ancho, sin flutter | `voice_fx.rufus`: -6 st, saturación alta (14 dB) | `voice_fx.fausto`: -9 st, la más saturada y opaca, vibrato muy lento y profundo | **Cadena nueva «grabación de fiesta»** (§3.3): cinta lenta, altavoz de salón y reverberación de sala vacía |
| **Color emocional** | Paternal por fuera, amenaza paciente por dentro | Hospitalidad maníaca y hambrienta | Ternura obsesiva e inestable | Burla depredadora | Calma de quien lleva años esperando | Alegría de fiesta que no se da cuenta de que no hay nadie |
| **Lo que lo distingue** | Es el único que **presenta**: alarga las vocales finales | Es la **única voz femenina**; risas «oh-oh-oh» | El único que **susurra al oído** y se ríe bajito | El **acento pirata** («ye», erres arrastradas) | El **silencio entre palabras**: nunca tiene prisa | Habla en **plural, a un público ausente** («ustedes»), con textura de cinta |
| **Idioma** | Inglés (fijo) | Inglés (fijo) | Inglés (fijo) | Inglés (fijo) | Inglés (fijo) | **Español es-419** |
| **Etiquetas de timbre fijas** | Ninguna: la voz ya es grave. Prohibido `[deep voice]` en las frases. | `[menacing]`/`[laughs]` sí; `[high voice]` solo en el grito | `[whispers]` como base y `[shouting]` solo en la última palabra | `[raspy]` en **todas** | `[raspy]` en **todas** | `[cheerful]` como base |

**Rasgo prohibido de Fausto:** nada infantil en su voz (ni tono agudo, ni risita, ni capa de niño). Delataría la verdad oculta.

### 1.1 Descripciones para diseño de voz en ElevenLabs (solo texto)

Los cinco animatrónicos vivos **no se rediseñan**: se mantiene la voz guardada. Esta es, como referencia, la descripción con la que se creó cada una (`manifest.json`):

- **Alfredo:** *«Older American man in his sixties, a rich velvety baritone of a vintage pizza-parlor showman and bandleader. Warm and fatherly on the surface with a cold, patient menace underneath. Slow, grand, deliberate cadence, a faint rasp of age…»*
- **Bongo:** *«Young adult American man, soft-spoken and breathy, a quiet laid-back guitarist's voice that whispers right into your ear. Gentle and dreamy with an unstable, obsessive edge and a slight tremble…»*
- **Matilda:** *«Middle-aged American woman, an overly cheerful diner cook and hostess. Bright sing-song hospitality with a manic, too-wide smile, quick bursts of excitement that snap into hungry, shrill intensity…»*
- **Rufus:** *«Middle-aged man with a rough, gravelly West Country English pirate accent, a hoarse salt-worn throat and a sly predatory grin in the voice…»*
- **Fausto:** *«Old man with a dry, decayed, breathy voice: a slow cold whisper with crackling vocal fry and a faint wet rasp. Every word deliberate and patient… like someone who has waited decades in the dark.»*

**Shadow Alfredo:** **no se diseña una voz nueva.** Se usa la misma voz guardada de Alfredo con `language_code: "es"` (ya se hizo así con las líneas en español del guardia) y la cadena «grabación de fiesta». Así se reconoce el timbre de Alfredo, y la cinta lo distingue del Alfredo vivo.
*Plan B, solo si en la muestra el acento no suena latinoamericano neutro* (requiere aprobación, porque cambia el timbre): *«Older Latin American man in his sixties, neutral Latin American Spanish accent, velvety baritone of a 1980s children's party host and bandleader. Big cheerful showman smile, slow grand delivery, faint rasp of age. Close microphone, clean studio recording.»*

---

## 2. Frases actuales en inglés y subtítulos es-419

**Cuándo suenan las frases de muerte (`frase_<personaje>_N`)**, según `GameManager.CaughtRoutine`: al atraparte se corta todo el audio. Tras 0,1 s de silencio suenan el golpe, el chirrido y el grito propio (`susto_<personaje>`). Cuando termina el grito, entre 0,9 y 3 s después, entra **una frase al azar**, que nunca repite la anterior. El subtítulo sale de `frases_<personaje>.txt`.

**Subtítulos:** los 20 actuales ya cumplen es-419 (sin «vosotros» ni léxico de España) y se **mantienen literales**, salvo `sub.rufus.02` (corrección aprobada). En los demás solo cambia la clave. Hay que actualizar también la línea 2 de `Audio/frases_rufus.txt`. Abajo, la versión en inglés va sin etiquetas, y las etiquetas usadas aparecen en *Interpretación*.

### Alfredo

| Clave | Archivo | Inglés (literal) | Subtítulo es-419 | Car. | Interpretación |
|---|---|---|---|---|---|
| `sub.alfredo.01` | `v2/frase_alfredo_1.wav` | Hush now... the show is OVER! | Shhh... el show ya terminó. | 27 | `[growls]`→`[shouting]`. Empieza como un «shhh» de padre y estalla en «OVER». |
| `sub.alfredo.02` | `v2/frase_alfredo_2.wav` | You were NEVER supposed to leave! | Nunca debiste irte. | 19 | `[angry][shouting]`. Es reproche, no furia ciega. Encaja con que el jugador se fue y volvió. |
| `sub.alfredo.03` | `v2/frase_alfredo_3.wav` | SMILE for me! FOREVER! | Sonríe para mí. Para siempre. | 29 | `[menacing][shouting]`. Tono de fotógrafo de fiesta; la pausa antes de «FOREVER» es obligatoria. |
| `sub.alfredo.04` | `v2/frase_alfredo_4.wav` | Every guard ends up on MY stage! | Todos los guardias terminan en mi escenario. | 44 | `[angry][shouting]`. Habla el dueño del espectáculo. |

### Matilda

| Clave | Archivo | Inglés (literal) | Subtítulo es-419 | Car. | Interpretación |
|---|---|---|---|---|---|
| `sub.matilda.01` | `v2/frase_matilda_1.wav` | You look... DELICIOUS! | Te ves... ¡delicioso! | 21 | `[menacing][shouting]`. La pausa es de anfitriona que mira la mesa. |
| `sub.matilda.02` | `v2/frase_matilda_2.wav` | Dinner is served! And YOU are dinner! | ¡La cena está servida! ¡Y tú eres la cena! | 42 | `[shouting]` y `[laughs]` en medio. Cantarina hasta el giro. |
| `sub.matilda.03` | `v2/frase_matilda_3.wav` | Stay! The kitchen never closes! | ¡Quédate! ¡La cocina nunca cierra! | 34 | `[shouting]`. Hospitalidad que no deja irse. |
| `sub.matilda.04` | `v2/frase_matilda_4.wav` | I saved you a seat... at MY table! | Te guardé un lugar... ¡en mi mesa! | 34 | `[menacing][shouting]`. Sonrisa demasiado ancha. |

### Bongo

| Clave | Archivo | Inglés (literal) | Subtítulo es-419 | Car. | Interpretación |
|---|---|---|---|---|---|
| `sub.bongo.01` | `v2/frase_bongo_1.wav` | I heard EVERY step you took! | Escuché cada paso que diste. | 28 | Hoy lleva `[angry][shouting]`. Su identidad es el susurro: debería sonar susurrada y romperse solo en «EVERY». |
| `sub.bongo.02` | `v2/frase_bongo_2.wav` | Shhh... the music starts NOW! | Shhh... ahora empieza la música. | 32 | `[growls]`→`[shouting]`. El «shhh» al oído es su firma. |
| `sub.bongo.03` | `v2/frase_bongo_3.wav` | No more running! PLAY with me! | Se acabó correr. Juega conmigo. | 31 | `[shouting]`→`[menacing]`. «Play» como un niño que suplica. |
| `sub.bongo.04` | `v2/frase_bongo_4.wav` | Your heartbeat was so... LOUD! | Tu corazón latía tan... fuerte. | 31 | `[angry][shouting]`. Es el «caliente» del juego frío/caliente. |

### Rufus

| Clave | Archivo | Inglés (literal) | Subtítulo es-419 | Car. | Interpretación |
|---|---|---|---|---|---|
| `sub.rufus.01` | `v2/frase_rufus_1.wav` | Ye can't hide in the DARK! | No puedes esconderte en la oscuridad, grumete. | 46 | `[raspy][shouting]`. «Grumete» solo está en el subtítulo: es caracterización y se conserva. |
| `sub.rufus.02` | `v2/frase_rufus_2.wav` | AHOY... I FOUND ye! | Ahoy... ahí estás. | 18 | `[shouting]`→`[raspy]`. El subtítulo cambia por la corrección aprobada (N1); el audio no se regraba. |
| `sub.rufus.03` | `v2/frase_rufus_3.wav` | Down into the DEEP with ye! | Al fondo del mar contigo. | 25 | `[angry][shouting]`. **Es la única de Rufus sin `[raspy]`.** |
| `sub.rufus.04` | `v2/frase_rufus_4.wav` | Yer light can't save ye NOW! | Tu luz ya no puede salvarte. | 28 | `[raspy][laughs][shouting]`. Remite a su mecánica (la linterna lo espanta). |

### Fausto

| Clave | Archivo | Inglés (literal) | Subtítulo es-419 | Car. | Interpretación |
|---|---|---|---|---|---|
| `sub.fausto.01` | `v2/frase_fausto_1.wav` | I waited so long... for YOU! | Te esperé tanto tiempo... a ti. | 31 | `[angry][shouting]`. Debería ser espera más que ira: pausa larga y estallido solo en «YOU». Átomo H. |
| `sub.fausto.02` | `v2/frase_fausto_2.wav` | Every vent... leads back... to ME! | Cada ducto... te trae... de vuelta a mí. | 40 | `[menacing][shouting]`. Las pausas entre fragmentos son su firma. |
| `sub.fausto.03` | `v2/frase_fausto_3.wav` | Hiding only makes me PATIENT! | Esconderte solo me vuelve más paciente. | 39 | `[raspy][shouting]`. Es el escondido que estudia al buscador. |
| `sub.fausto.04` | `v2/frase_fausto_4.wav` | Nobody leaves this place! NOT YOU! | Nadie sale de este lugar. Tú tampoco. | 37 | `[angry][shouting]`. Es la regla de las 6:00. Rima con `vo.shadow.05`. |

### Clips no verbales (sin subtítulo)

| Archivo | Cuándo suena | Nota |
|---|---|---|
| `v2/caza_<personaje>.wav` (5) | Cuando empieza a perseguirte (`AnimatronicVoice`), con 7 s de espera entre usos. El volumen depende de la distancia por recorrido y el sonido se reparte entre izquierda y derecha. Fausto no suena dentro del ducto. | Gruñido o risita propios. Alfredo usa hoy `[deep voice]`. |
| `v2/susto_<personaje>.wav` (5) | Al atraparte, antes de la frase. | El grito usa una variante fija de efectos (`fx_override`). Matilda usa `[high voice]`. |
| `snd_freddy_laugh.mp3` (risa de Alfredo) | Es la señal de «escóndete» (llamada 2). | **No sale de la voz guardada** (el manifiesto la excluye a propósito). Verificar por escucha que suene al mismo Alfredo, y confirmar su origen (ver preocupaciones). |
| `rufus_cancion`, `matilda_sabotaje` | Mecánicas de Rufus y Matilda. | Por confirmar si llevan voz. Si la llevan, verificar que sea la voz guardada. |

### 2.1 Clips que hay que verificar por escucha

No puedo escuchar los clips. Según `lines_manifest.json`, los 20 `frase_*` de v2 se generaron con la voz guardada de cada personaje, así que **en principio no hay que regenerar ninguno**. Todos quedan **«verificar por escucha»**, con esta prioridad:

| Prioridad | Clip | Por qué |
|---|---|---|
| P1 | `frase_bongo_1..4` | Todas llevan `[shouting]`/`[angry]` y su identidad es el susurro. Riesgo: que griten igual que Alfredo o Rufus. Si se confunden, regenerar con `[whispers]` como base y `[shouting]` solo en la palabra en mayúsculas. |
| P1 | `frase_fausto_1, 2, 4` | No llevan `[raspy]` (solo la 3 lo lleva). Riesgo: que pierdan el vocal fry y se parezcan a Alfredo. Si pasa, regenerar con `[raspy]` en las cuatro. |
| P1 | `frase_rufus_3` | Es la única de Rufus sin `[raspy]`. Si suena distinta a las otras tres, regenerar con `[raspy]`. |
| P2 | `caza_alfredo`, `susto_alfredo` | Usan `[deep voice]`, que puede desplazar el timbre respecto a sus frases. |
| P2 | Las 20 `frase_*` | En `Herramientas/audio_elevenlabs/raw/` unas frases tienen archivo `_fx` intermedio y otras no, lo que sugiere dos pasadas de procesado distintas. Comprobar que todas las de un mismo personaje lleven la misma cadena. |
| P3 | `snd_freddy_laugh.mp3` | No viene de la voz guardada de Alfredo. |

---

## 3. Shadow Alfredo: 5 frases nuevas en es-419

**Concepto:** Shadow es el registro de la fiesta. No le habla al guardia: **le habla a un público de niños que no está**, en plural («ustedes»), con alegría de animador de los años ochenta. El miedo viene de esa distancia: la cinta sigue animando una fiesta vacía. No explica nada, y evita las frases reservadas para el final y los fragmentos («Te encontré», «Perdón», «nadie lo va a notar»).

**Cuándo suenan** (igual que hoy, en `ShadowFreddy`): solo con **2 fusibles o menos, o sin luz**. La primera vez a los 10 s y después cada 14-30 s, elegidas al azar sin repetir la anterior. Cada frase va con `screamer_shadow`, una imagen de 0,9 s y el texto en violeta. Shadow nunca atrapa.

| Clave | Texto (audio y subtítulo) | Car. | Sustituye a | Archivo | Interpretación (etiquetas `eleven_v4`, que no van en el subtítulo) |
|---|---|---|---|---|---|
| `vo.shadow.01` | ¡Bienvenidos, amiguitos! Pasen, pasen... ¡la fiesta está por empezar! | 69 | «You will not be spared. You will not be saved.» | `voz_shadow_1` | `[cheerful][excited]`. Invitación desde la puerta, con la sonrisa audible. El segundo «pasen» sale un poco más lento, como si la cinta se arrastrara. |
| `vo.shadow.02` | ¡Todos cierren los ojos! Y nadie los abre hasta que yo diga... | 62 | «I am your wickedness made flesh.» | `voz_shadow_2` | `[cheerful]` en la primera frase y `[whispers]` desde «hasta que yo diga». El paso de animador a confidente es el susto. |
| `vo.shadow.03` | Uno... dos... tres... ¡Escóndanse bien, que ya voy! | 51 | «I am here to claim what is left of you.» | `voz_shadow_3` | `[slowly]` en el conteo, cantado y con cada número más largo que el anterior. `[cheerful]` en el remate. Es la frase del que cuenta, sin decir quién contaba. |
| `vo.shadow.04` | ¿Y dónde se metió nuestro amiguito? ¡Un aplauso bien fuerte para que salga! | 75 | «I will vomit you back to relive your horror.» | `voz_shadow_4` | `[playful]` con falsa preocupación y `[excited]` en el aplauso. El aplauso no se oye: el silencio que sigue es intencionado. |
| `vo.shadow.05` | ¡Nadie se va antes de la hora! Los papás pasan por ustedes a las seis. | 70 | (nueva, sin equivalente) | `voz_shadow_5` (nuevo) | `[cheerful]` de anuncio por altavoz. Termina plano y cansado en «a las seis», como una regla repetida mil veces. Remite a las 6:00 sin explicarlas. |

**Revisión de las restricciones:** las cinco frases dicen «ustedes» y nunca «vosotros». No usan léxico de España, no nombran a ningún niño, no dan edades ni años y ninguna explica la verdad. La 03 y la 04 juegan a las escondidas, que es el átomo C, ya público en F14. La 05 insinúa la regla de las 6:00 sin decir por qué.

### 3.1 Aplicación (para el programador; el writer no toca código)

- El texto en pantalla de Shadow está en el código (`GameSceneBuilder.cs`, array `lines` de `ShadowFreddy`): hay que sustituir las 4 cadenas inglesas por `vo.shadow.01-05`.
- La carga de voces recorre `i < 4`. Para la 05 hay que cambiarla a 5 y añadir `voz_shadow_5`. Si no, la línea 5 se mostraría sin voz durante 4 s.
- Si se prefiere no cambiar el recorrido, se usan solo `vo.shadow.01-04`, que ya son un reemplazo 1:1.

### 3.2 Muestras propuestas (no generar hasta aprobarlas)

Una sola toma por línea, con la voz guardada de Alfredo, `eleven_v4`, `language_code: "es"` y la semilla fija del manifiesto. Primero `vo.shadow.03` como muestra de acento y de cadena de efectos. Si el director la aprueba, se generan las otras cuatro.

### 3.3 Cadena «grabación de fiesta» (propuesta para quien mantiene `voice_fx.py`)

Hoy `shadow` = -12 st, cuerpo 1,0, voz limpia 0,45 y sala 0,35. Suena a demonio, no a grabación. La propuesta, **por confirmar por escucha**:
- **Tono:** -2 st, como una cinta algo lenta.
- **Mezcla:** cuerpo grave 0,35 (un resto de amenaza) y voz limpia 0,85 (inteligible).
- **Altavoz de salón:** banda de unos 300-3400 Hz.
- **Cinta:** «wow» lento de 0,5 Hz con poca profundidad, flutter de cinta de unos 7 Hz suave y un siseo de cinta muy bajo.
- **Sala:** reverberación de salón vacío, alrededor de 0,45.

El esquema actual quizá no admita la banda ni el siseo; si es así, hay que añadirlos en `voice_fx.py`.
La diferencia con el Alfredo vivo está en la **textura** (cinta y altavoz frente a altavoz roto dentro del traje), no en la tonalidad.

---

## 4. Línea regrabada del guardia (corto de la noche 4)

Solo se deja aquí la referencia: **`cine.n4.l1`** («Tres noches... y sigo vivo.»). El texto, el subtítulo y la interpretación los escribe el otro writer, y esta línea no se duplica aquí.

---

## 5. Pautas de sincronía audio-subtítulo-animación

1. **Jumpscare, entrada:** el subtítulo debe aparecer **cuando empieza la frase**, con una tolerancia de hasta 0,3 s antes y nunca después. Hoy aparece al acabar el espasmo (unos 0,63 s), y la frase entra entre 0,9 y 3 s, así que **el texto puede verse hasta 2,4 s antes de oírse**. Recomiendo mostrarlo en el mismo instante del `PlayClip` de la frase (programador).
2. **Jumpscare, salida:** el subtítulo se va cuando acaba el clip más 0,3 s, nunca antes del final del audio.
3. **Lectura mínima:** el subtítulo se ve durante el clip más 0,3 s, o 1,5 s más 1 s por cada 15 caracteres, lo que sea mayor. Como el español es más largo que el inglés, el susto debe durar al menos ese tiempo.
4. **Segunda embestida:** `JumpscareFx` repite la embestida 0,35 s antes del final, y hoy el final es clip + 0,2 s, así que **pisa la última sílaba**. Recomiendo una cola de +0,5 s, para que la embestida llegue después de la frase como golpe final.
5. **Shadow:** el grito `screamer_shadow` y la voz arrancan juntos, y el grito puede tapar la primera palabra. Propongo **0,4 s de silencio al principio de cada `voz_shadow_N`**, metidos en el propio archivo, sin tocar código. El texto puede adelantarse esos 0,4 s.
6. **Prioridad si coinciden voces:** jumpscare > cinemática > llamada telefónica > Shadow > caza y movimiento. Si te atrapan mientras habla Shadow, su voz y su texto se cortan en ese momento. Shadow no debe empezar durante una llamada; se aplaza al siguiente intervalo. Por confirmar si `AudioManager.CutEverything` ya corta los sonidos sueltos de efectos.
7. **Una voz por personaje:** nunca se mezclan clips de `Audio/` y `Audio/v2/` del mismo personaje. Si falta un archivo v2, el juego toma el original sin avisar y cambia la voz.
8. **Formato:** el código ya pone las comillas alrededor del subtítulo, así que los textos de este documento van sin comillas externas. Las etiquetas de interpretación nunca aparecen en pantalla.

---

## 6. Notas para el narrative-director

- **N1 (resuelto, 2026-12-17):** «Te encontré» queda reservado para el final alternativo, así que `sub.rufus.02` = «Ahoy... ahí estás.» (18 car.). El audio en inglés («I FOUND ye») se mantiene. El subtítulo es una adaptación, no una traducción literal, y lo asume la decisión del director.
- **N2:** Shadow habla en español y el Alfredo vivo en inglés. Dentro del mundo se justifica (la cinta es otra época), pero el jugador lo notará. La decisión es del director y aquí no se cambia.
