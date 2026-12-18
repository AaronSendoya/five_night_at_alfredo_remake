# Guiones de las cuatro cinemáticas: Five Nights at Alfredo's (historia mejorada)

**Estado:** PROPUESTA de la fase 2. No se ha generado audio ni se ha tocado ningún archivo del juego.
**Autor:** writer · **Fecha:** 2026-12-17 · **Responde a:** narrative-director
**Basado en:** `production/narrative/historia-mejorada/brief.md` (aprobado con cambios); `Assets/_Game/Audio/v2/corto_inicio_guardia.txt`; `Assets/_Game/Audio/v2/cine_guardia.txt` y `Assets/_Game/Audio/cine_guardia.txt` (idénticos); `guardTexts` de `Scenes/Game.unity` (coinciden con los .txt); `IntroCinematic.cs`, `Night5Cinematic.cs`, `CinematicBase.cs`, `GameManager.cs` (orden de los cortos), `NewspaperIntro.cs`, `Assets/Resources/imagen de inicio.jpeg`, `Audio/Llamadas/llamada_noche1.srt` y `Audio/Llamadas/LEEME.txt`.

---

## 0. Convenciones

- **Marcas:** (R) se conserva literal · (T) retocado · (N) nuevo.
- **Claves:** `ámbito.contexto.id`. **Car.** = caracteres contados con espacios y signos; "..." cuenta 3.
- **Subtítulo es-419:** todas las voces están en español, así que el subtítulo es idéntico al texto («= texto»).
- **Límite real del subtítulo de los cortos** (deducido de `CinematicBase.Caption` y `Label`): una sola línea sin ajuste (`HorizontalWrapMode.Overflow`), 40 px, caja de 1600 px sobre 1920×1080. **Regla: ≤70 caracteres por subtítulo o rótulo.** Todo este documento la cumple; el máximo es 69, `cine.intro.l1`, que ya existe.
- **Estilo:** el guardia usa `Caption(..., true)` (blanco, normal). Los rótulos, las voces fuera de cuadro y el teléfono usan `Caption(..., false)` (cálido, cursiva).
- **Duraciones:** estimadas; se confirman con cada clip. `Say()` ya ajusta el subtítulo a `clip.length + 0,35 s`, así que una toma más corta o más larga no desincroniza nada.
- **Audio nuevo:** .ogg mono, carga bajo demanda (brief, §8.7). **Nada se genera hasta que el director apruebe las muestras.**

### Fichas de voz

| Voz | Quién | Fuente | Regla de interpretación |
|---|---|---|---|
| GUARDIA | El jugador | ElevenLabs, la **misma voz** de `corto_inicio_guardia_1-5.wav` y `cine_guardia_1-7.wav` (voice_id y ajustes: por confirmar) | Español latinoamericano neutro, como las grabaciones actuales: el idioma está confirmado por los .txt y por `guardTexts`. Cansado, nunca heroico. Habla para sí, a volumen de cuarto, sin proyectar. |
| NIÑO A | «El que cuenta» | Voz nueva (ElevenLabs, por confirmar) | Voz infantil (sin edad fijada), de género ambiguo y sin acento regional marcado. Siempre lejos: filtro paso bajo, reverb de sala vacía y entre −12 y −18 dB respecto al guardia. **Una sola voz** para todas sus frases: el conteo de la intro y sus susurros de las noches 5-6. |
| NIÑO B | «El que se esconde» | Voz nueva, distinta de A | Solo aparece en `dialogue/textos-noche.md`. |
| GUARDIA ANTERIOR | Llamadas N1-N3 | Grabación existente del actor. **No se regraba** | Solo se reutiliza un fragmento en el epílogo alternativo (opcional). |

---

## 1. Intro (`IntroCinematic`): retoque mínimo

**Orden aprobado:** periódico → corto de inicio (completo o saltado) → tutorial (solo si no se ha visto) → panel de la noche 1 → juego. Se conservan las 5 líneas, sus clips y los tiempos de la música. Lo nuevo cae en el tramo interior, que ya cubre `HoldUnderscore`: esa rutina repite el tramo tranquilo con fundido, así que 2 s más no adelantan ni retrasan el golpe del título.

| Clave | Tipo | Hablante | Texto | Subt. es-419 | Car. | Dur. est. | Beat (código) | Audio | Nota de interpretación |
|---|---|---|---|---|---|---|---|---|---|
| `cine.intro.l1` (R) | Voz | GUARDIA | Turno de noche en una pizzería cerrada... ¿Qué tan difícil puede ser? | = texto | 69 | ~4,0 s | Carretera, `Say(0)` (19 s de música) | Reutilizado `corto_inicio_guardia_1.wav` | Sin cambios. |
| `cine.intro.l2` (R) | Voz | GUARDIA | Alfredo's Pizzería... Sigue igual que cuando era niño. | = texto | 54 | ~3,5 s | Letrero encendido, `Say(1)` | Reutilizado `corto_inicio_guardia_2.wav` | Sin cambios. |
| `cine.intro.l3` (R) | Voz | GUARDIA | Mírenlos... todos juntos, como en las fiestas de cumpleaños. | = texto | 60 | ~3,8 s | Entrada, foto de los cuatro, `Say(2)` | Reutilizado `corto_inicio_guardia_3.wav` | Sin cambios. |
| `cine.intro.l4` (R) | Voz | GUARDIA | ¿Me... estaban mirando? | = texto | 23 | ~2,0 s | Escenario, tras el brillo de los ojos de Alfredo, `Say(3)` | Reutilizado `corto_inicio_guardia_4.wav` | Sin cambios. |
| `cine.intro.sfx.count` (N) | SFX de voz | NIÑO A | ...siete... ocho... nueve... | Sin subtítulo (ver A1) | 28 | ≤2,0 s | Justo después de `Say(3)`, cuando para el latido | **NUEVO** (ElevenLabs) | Lejano, como desde detrás del escenario, contando con la cara contra la pared. Ritmo de juego, sin prisa. **Se corta en «nueve»: nunca dice «diez»**, y la sala queda en silencio. Volumen 0,25-0,35 por `fxSrc`. Que no se entienda del todo a la primera. |
| `cine.intro.l5` (R) | Voz | GUARDIA | Bueno... solo son seis horas. | = texto | 29 | ~2,2 s | Oficina, `Say(4)` | Reutilizado `corto_inicio_guardia_5.wav` | Sin cambios. |

**Acotaciones nuevas**

- **A1 · El conteo (tras `Say(3)`).** Para el latido. Siguen 0,4 s de silencio y suena el conteo. El guardia sigue de cara al escenario, inmóvil, mientras dura (`Wait` de ~1,8 s). No se gira ni dice nada: no sabemos si lo oyó. Después sigue el plano actual (`Frame` y `WalkAndFade`). No hace falta API nueva: basta con `fxSrc.PlayOneShot` y `Wait`.
  - *Subtítulo:* recomiendo no ponerlo, igual que en los demás efectos de los cortos (el golpe lejano, los ojos), para no fijar las palabras. Si se quiere un aviso de accesibilidad: `cine.intro.sfx.count.cc` (N) «(A lo lejos, alguien cuenta.)», 29 car., `Caption(..., false)`, 2 s. Opcional.
- **A2 · Marca vacía en el escenario.** Es decorado permanente del mapa (art-director). Va en el suelo del escenario, junto a los cuatro y dentro del encuadre `Frame(0, 3.4)` del beat del escenario. Es un rectángulo de tablas más claras y sin polvo, del tamaño de un animatrónico, con cuatro agujeros de tornillo y una cinta de marcar en el piso con la etiqueta arrancada. Propongo ponerla en el extremo más cercano a la bajada del escenario, el lugar del anfitrión (por confirmar con art-director y level-designer). No lleva colisión ni tiene efecto de juego. La misma marca se ve en el corto de la noche 4 y en el final. El guardia no la comenta; basta con que el `Look` izquierda/derecha que ya existe pase por encima de ella.

---

## 2. Noche 4 (`Night5Cinematic`): retoque pequeño

**Orden real** (`GameManager.IntroRoutine`): este corto se ve **siempre** al empezar la noche 4, también si se elige desde el menú. Justo después sale el panel de la noche 4 (NightLore). Cambios: `guardTexts[0]` y su clip, y dos `Caption(..., false)` nuevos. Añaden unos 6,2 s en total.

| Clave | Tipo | Hablante | Texto | Subt. es-419 | Car. | Dur. est. | Beat (código) | Audio | Nota de interpretación |
|---|---|---|---|---|---|---|---|---|---|
| `cine.n4.caption.open` (N) | Rótulo | — | Al final de la tercera noche. | = texto | 29 | 3,0 s | (0) Con la pantalla en negro, antes del primer `FadeTo(0f, 1.8f)` | Sin audio nuevo (entra el ambiente de siempre) | Rótulo cálido en cursiva sobre negro. El fundido de entrada empieza cuando se apaga el rótulo. |
| `cine.n4.l1` (T) | Voz | GUARDIA | Tres noches... y sigo vivo. | = texto | 27 | ~2,2 s | (1) Oficina, `Say(0)`, antes del golpe lejano (`Sfx.Amb3`) | **NUEVO: regrabar** `cine_guardia_1.wav`; mientras no se apruebe la muestra, como `cine_guardia_1_v2.ogg` | En español, con la misma voz, el mismo micrófono y la misma distancia que `cine_guardia_2-7`: no debe sonar a otra sesión. Agotado, con un medio resoplido de alivio, casi una risa que no llega. Pausa real de ~0,5 s en los puntos suspensivos; «y sigo vivo» más bajo, para sí. Sustituye a «Cuatro noches... y sigo vivo.». |
| `cine.n4.l2` (R) | Voz | GUARDIA | ¿Otra vez ese golpe? Viene de atrás del escenario. | = texto | 50 | ~3,0 s | (1) Oficina, tras el golpe, `Say(1)` | Reutilizado `cine_guardia_2.wav` | Sin cambios. |
| `cine.n4.l3` (R) | Voz | GUARDIA | Siguen quietos... por ahora. | = texto | 28 | ~2,3 s | (3) Escenario, `Say(2)` | Reutilizado `cine_guardia_3.wav` | Sin cambios. |
| `cine.n4.l4` (R) | Voz | GUARDIA | En las fotos viejas eran cinco. Aquí solo hay cuatro. | = texto | 53 | ~3,5 s | (3) Escenario, `Say(3)`; la marca vacía (A2) dentro del encuadre | Reutilizado `cine_guardia_4.wav` | Sin cambios. |
| `cine.n4.l5` (R) | Voz | GUARDIA | ¿Y tú qué eres? Nunca te vi en las cámaras. | = texto | 43 | ~3,0 s | (4) Cuarto secreto, ante Shadow Alfredo, `Say(4)` | Reutilizado `cine_guardia_5.wav` | Sin cambios. |
| `cine.n4.l6` (R) | Voz | GUARDIA | ¿Eso es... un animatrónico? ¿O es solo un traje? | = texto | 48 | ~3,5 s | (6) Traje dorado bajo la bombilla, `Say(5)`, antes de que se le sacuda la cabeza | Reutilizado `cine_guardia_6.wav` | Sin cambios. |
| `cine.n4.l7` (R) | Voz | GUARDIA | No, no, no, no... | = texto | 17 | ~1,8 s | (7) Huida, primer `RunShot`, `Say(6, 0.1f)` | Reutilizado `cine_guardia_7.wav` | Sin cambios. |
| `cine.n4.caption.close` (T) | Rótulo | — | Por la mañana, las tablas estaban otra vez en su lugar. | = texto | 55 | 3,2 s | (8) Tras `RevealCard()` (la silueta), sobre negro; es el último plano | Sin audio nuevo | Retoque sobre el brief: «en su lugar» en vez de «en su sitio», que suena más natural en es-419. Es lo último que se ve antes del panel de la noche 4, así que ese panel **no** repite la frase (ver `dialogue/textos-noche.md`). |

Los beats (2), el arcade en silencio, y (5), la puerta tapiada que estalla, no llevan voz y se conservan como están.

**Notas**

- El comentario de `Night5Cinematic.cs` cita «¿Y tú qué cosa eres?», pero el texto real (`guardTexts` de la escena y `cine_guardia.txt`) es «¿Y tú qué eres?...». Manda el de la escena. Cuando el programador cambie `guardTexts[0]`, conviene actualizar también el comentario de `Say(0)` y las dos copias de `cine_guardia.txt`.
- Si el otro writer asigna una frase de Shadow Alfredo a este corto, su sitio natural es el beat (4), entre `cine.n4.l5` y el primer golpe. Yo no la escribo.

---

## 3. Final (nuevo): al terminar la noche 6, tras tocar el cheque

**Orden propuesto** (brief, §8.3): `OnSixAM` → `PaycheckRoutine`: cheque → **corto final** → **epílogo** → `Victory` (panel y `DawnView`). Es una subclase nueva de `CinematicBase` sobre el mapa real. La ruta exacta la decide el level-designer; estas posiciones de referencia salen de los cortos actuales y están por confirmar: escritorio de la oficina `Gm(656, 1376)`, salida de la oficina `Gm(944, 470)`, escenario `Gm(1400, 4150)`, entrada por WELCOME `Gm(482, 9175)`. Entre salas hay cortes a negro, como en los cortos que ya existen.

**Bifurcación:** con `Fragments.CoreCount() >= 8` se ve el alternativo, «Te encontré»; si no, el principal, «Seis noches».
**Duración:** tramo común ~54 s · principal ~80 s en total · alternativo ~96 s en total.
**Voz del jugador:** 1 línea en la rama principal y 2 en la alternativa. No hay rótulos: el final se cuenta con la imagen.

### 3.1 Tramo común

| Beat | Tiempo | Imagen (acotación) | Sonido | Clave / audio |
|---|---|---|---|---|
| F1 · Las 6:00 | 0:00-0:10 | Negro. Funde a la oficina: el guardia está de pie frente a las cámaras, con la linterna encendida, mirando hacia arriba como en el corto de la noche 4. Las puertas de la oficina que estuvieran cerradas se abren solas. En ~4 s la luz global pasa del azul de noche al tono cálido de `DawnView`: entra luz. El guardia baja la vista, resopla, apaga la linterna y se vuelve hacia la salida. | Campana de las 6:00 · puertas · resoplido · clic de linterna · ambiente de amanecer | `cine.final.sfx.sixam`: reutiliza `Sfx.SixAM` (en la noche 6 todavía no ha sonado) · puertas: el sonido actual de `OfficeDoor` · `cine.final.sfx.breath`: reutiliza `respiracion_cansada.wav` (por confirmar que es la respiración del jugador) · `Sfx.FlashlightOn` · `amanecer_ambiente.wav` |
| F2 · Escenario | 0:10-0:24 | Corte. Cruza el escenario. Las cuatro figuras están quietas y de cara al público, como al terminar un show; con la luz de la mañana parecen solo trajes. Se detiene ~1,5 s frente a la marca vacía (A2), mirándola, y sigue. Los ojos no brillan, al revés que en la intro. | Solo pasos y ambiente. Sin latido. | — |
| F3 · Mesa de cumpleaños | 0:24-0:36 | Corte a la entrada. Pasa junto a la mesa de cumpleaños: las velas sin encender (F09) y el gorrito dorado enderezado (`DecorVariant` desde la noche 5). Afloja el paso, pero no se detiene del todo. | Pasos | — |
| F4 · Puerta WELCOME | 0:36-0:46 | Llega a la puerta WELCOME, que está cerrada. Plano de detalle de la caja registradora: encima hay **una sola mitad** de la llave partida (la otra no está; F06). Él la mira y no la toca. | Silencio de sala; a través de la puerta se oye el zumbido del neón | `corto_neon.wav` (reutilizado, en bucle y bajo) |
| F5 · El anfitrión | 0:46-0:54 | Sin corte ni susto: cuando el guardia vuelve a mirar al frente, Fausto ya está junto a la puerta, a un lado, de pie en la franja de luz. Es una pose nueva (art): la mano extendida como un anfitrión que recibe a un invitado, pero baja, **a la altura de un niño**. En la palma abierta brilla un instante algo de latón: la otra mitad de la llave (decisión del director; sin plano de detalle, que se note solo si se mira). Los ojos están encendidos, suaves. No se mueve. No se ve nada del interior del traje. | Una nota de caja de música, muy baja, que se corta | `pavor_caja_musica.wav` (reutilizado, solo un fragmento) |

### 3.2 Rama principal «Seis noches»: no se vuelve

| Clave / beat | Tipo | Hablante | Texto | Subt. es-419 | Car. | Dur. est. | Beat / tiempo | Audio | Nota de interpretación o acotación |
|---|---|---|---|---|---|---|---|---|---|
| F6-P | Acotación | — | — | — | — | ~6 s | 0:54-1:00 | — | Sigue de cara a la puerta. La mano de Fausto continúa extendida a su lado durante 3 s de espera (¿se va a girar?). Se oye un clic de cerradura **desde afuera**: alguien abre por fuera y no se ve a nadie. La puerta se entreabre y una franja de sol cruza el suelo. |
| `cine.final.sfx.lock` (N) | SFX | — | — | — | — | ~0,6 s | 0:57 | **NUEVO** (de biblioteca o efectos de ElevenLabs) | Llave que gira en una cerradura vieja, al otro lado de la puerta. Seco, sin eco. |
| `cine.final.main.l1` (N) | Voz | GUARDIA | Solo fueron seis noches... | = texto | 26 | ~2,4 s | 1:00, en la franja de sol, antes de salir | **NUEVO** (ElevenLabs) | Eco de «Bueno... solo son seis horas.»: le quita importancia igual que entonces, pero ahora le cuesta. Cansado, bajo y un poco rápido, como quien no quiere oírse. Lo dice mirando la puerta, no a Fausto. Termina en el aire, sin cerrar la frase. |
| F7-P · Cierre | Acotación | — | — | — | — | ~16 s | 1:04-1:20 | Puerta que se cierra: `entrada_puerta_cerrada.wav` (reutilizado; por confirmar que es un cierre) · zumbido del neón hasta el negro | Sale al sol y su figura se funde con la luz del vano. La puerta se cierra. La cámara se queda dentro, con Fausto: la franja de sol se estrecha hasta desaparecer y la mano de Fausto **baja** despacio (~2,5 s), con la media llave todavía en la palma. Sobre la caja sigue habiendo una sola mitad. Los ojos siguen encendidos y el neón sigue zumbando. Fundido a negro. |

### 3.3 Rama alternativa «Te encontré» (≥8 de 12 fragmentos ★): se vuelve

| Clave / beat | Tipo | Hablante | Texto | Subt. es-419 | Car. | Dur. est. | Beat / tiempo | Audio | Nota de interpretación o acotación |
|---|---|---|---|---|---|---|---|---|---|
| F6-A | Acotación | — | — | — | — | ~5 s | 0:54-0:59 | Silencio; el neón, bajo | Se queda de cara a la puerta 2 s. Luego **se vuelve** hacia Fausto y se miran durante 2 s. |
| `cine.final.alt.l1` (N) | Voz | GUARDIA | Perdón por tardar... | = texto | 20 | ~2,4 s | 0:59, frente a Fausto | **NUEVO** (ElevenLabs) | Muy bajo; la voz se le quiebra sin llegar al llanto. Es un adulto pidiendo perdón a un niño. Lento: los puntos suspensivos son 1 s de silencio antes de dar un paso. |
| (acción) | Acotación | — | — | — | — | ~2 s | 1:02 | — | Da un paso hacia Fausto. La cabeza de Fausto se inclina apenas, como quien escucha: es un `Twitch` mínimo y lento. |
| `cine.final.alt.l2` (N) | Voz | GUARDIA | Te encontré. | = texto | 12 | ~1,4 s | 1:04, a un paso de la mano extendida; **no** la toma | **NUEVO** (ElevenLabs) | Casi un susurro, cálido. Son las palabras con que termina un juego de escondidas, dichas sin triunfo. Un respiro antes y, al final, algo que casi es una sonrisa. |
| F7-A · Cierre | Acotación | — | — | — | — | ~30 s | 1:06-1:36 | Puerta que se abre despacio: `corto_puerta_entrada.wav` (reutilizado, ralentizado) · el zumbido del neón se corta: `corto_neon.wav` (reutilizado, editado) · `amanecer_ambiente.wav` | Plano de Fausto: su palma está vacía. Plano de detalle de la caja registradora: **las dos mitades de la llave están juntas**. No se ve ninguna mano: Fausto la entregó o se juntaron solas, y no se aclara. La puerta WELCOME **se abre sola**, sin clic, y el sol entra a raudales. Los ojos de Fausto **se apagan despacio** (~4 s, sin fogonazo ni destello). Su mano queda extendida, quieta. El guardia sale al sol. Corte al exterior, con la fachada y el letrero de la intro de día (los sprites de `IntroCinematic` con luz de mañana; por confirmar con art-director): el neón de «ALFREDO'S PIZZERÍA» y las caras se apagan de una vez, con un fundido suave, sin chisporrotear. 3 s de quietud. Negro. |

**Contraste deliberado entre ramas:** en la principal abre una mano de fuera (el clic: la «mano del día», nunca vista) y la de Fausto baja. En la alternativa nadie abre: la casa lo deja ir, los ojos se apagan y la mano se queda tendida, en reposo. Ninguna rama muestra qué hay dentro del traje.

---

## 4. Epílogo (20-30 s), justo antes de la pantalla de victoria

### 4.1 Principal: el ciclo empieza otra vez

| Clave / paso | Tiempo | Contenido | Audio |
|---|---|---|---|
| E1-P | 0:00-0:15 | `NewspaperIntro.Play()` tal cual: el mismo anuncio «SE BUSCA PERSONAL», que entra girando, cae y muestra «Toca para continuar» (o sigue solo a los 12 s). **Sin rótulo encima:** que el anuncio sea idéntico es el remate. | Reutilizado: `periodico_musica`, `periodico_papel`, `periodico_golpe` |
| `cine.epilogue.main.caption` (R, opcional y recomendado) | 0:15-0:21 | Negro. A máquina aparece el mismo rótulo con que empieza el corto de inicio: **«Lunes, 11:41 p. m.»** (18 car., literal de `IntroCinematic`). Se queda 2 s y funde. Deja claro que empieza otro primer turno, el de otra persona, sin decirlo. Si se descarta, el negro final dura 2 s más. | Tecleo con `Sfx.UiClick`, como en la intro (el programador replica la máquina de escribir en la subclase) |

### 4.2 Alternativo: «Alguien lo notó.»

| Clave / paso | Tipo | Hablante | Texto | Subt. es-419 | Car. | Dur. est. | Tiempo | Audio | Nota |
|---|---|---|---|---|---|---|---|---|---|
| E1-A | Imagen fija (nueva, art-director) | — | — | — | — | ~14 s | 0:00-0:14 | Silencio, o el ambiente de amanecer muy bajo | Pixel art del dibujo con crayones de la entrada, **con la cinta negra despegada** y colgando de una esquina, de modo que se ve entero: **tres figuras**: el conejo dorado lleva a un niño de la mano hacia una puerta y, en el borde, desde otra puerta, una figura más pequeña mira **con las manos en la cara, entre los dedos** (la misma pose que F25). Trazo infantil y colores de crayón; ninguna cara detallada, ningún nombre ni número. Acercamiento muy lento. (Lo que tapaba la cinta queda por confirmar con art-director y world-builder; propongo que sea la figura pequeña.) |
| `cine.epilogue.alt.caption` (N) | Rótulo | — | Alguien lo notó. | = texto | 16 | 5,0 s | Entra a los 0:04 | — | `Caption(..., false)`. Eco de «Si esta noche no sales, nadie lo va a notar.» (panel de la noche 6). |
| E2-A (opcional aprobado) | Acotación | — | — | — | — | ~14 s | 0:14-0:28 | Timbre del teléfono: reutiliza el de `PhoneCall` (nombre del archivo por confirmar) | Corte a la oficina vacía, de día, sin guardia. El teléfono suena dos veces y salta solo la contestadora: se oye al guardia anterior. Nadie contesta. 3 s de silencio. Negro. |
| `cine.epilogue.alt.phone` (R, reutilizado) | Voz por teléfono | GUARDIA ANTERIOR | ¿Hola? ¿Hola? Bueno, espero que se me escuche. | = texto (cursiva, `Caption(..., false)`) | 46 | 4,1 s | 0:19 | **Reutilizado:** bloque 1 de `llamada_noche1.srt`, **00:00:00,900 → 00:00:05,000** | Según `LEEME.txt`, la noche 1 suena con `Audio/snd_phone_guy_hello.mp3`, porque no hay `llamada_noche1.wav`. El recorte va de ~00:00:00,800 a ~00:00:05,400: el bloque 2, «Bien, tu primera noche...», empieza en 00:00:06,000 y no debe colarse. Sin procesado nuevo. Lo elijo porque «espero que se me escuche», justo después de «Alguien lo notó.», deja abierta su suerte sin afirmar nada. Condición del brief: solo si el contrato del actor lo permite. |

---

## 5. Resumen de audio

**Nuevo** (pendiente de aprobar las muestras; no se ha generado nada):

| Clave | Voz | Archivo sugerido |
|---|---|---|
| `cine.n4.l1` | GUARDIA | `cine_guardia_1_v2.ogg` (sustituye a `cine_guardia_1.wav` cuando se apruebe) |
| `cine.final.main.l1` | GUARDIA | `cine_final_guardia_main_1.ogg` |
| `cine.final.alt.l1` | GUARDIA | `cine_final_guardia_alt_1.ogg` |
| `cine.final.alt.l2` | GUARDIA | `cine_final_guardia_alt_2.ogg` |
| `cine.intro.sfx.count` | NIÑO A | `corto_inicio_conteo.ogg` (se reutiliza también como susurro `dread.n5.02`) |
| `cine.final.sfx.lock` | SFX | `cine_final_cerradura.ogg` |

**Reutilizado:** `corto_inicio_guardia_1-5.wav`, `cine_guardia_2-7.wav`, `Sfx.SixAM`, `Sfx.FlashlightOn`, `Sfx.UiClick`, `respiracion_cansada.wav`, `amanecer_ambiente.wav`, `corto_neon.wav`, `corto_puerta_entrada.wav`, `entrada_puerta_cerrada.wav`, `pavor_caja_musica.wav`, el audio de `NewspaperIntro`, el timbre de `PhoneCall` y el bloque 1 de la llamada 1.

---

## 6. Decisiones de puesta en escena que debe confirmar narrative-director

1. **La llave (resuelto por el director, ND-02):** sobre la caja hay una sola mitad; la otra la tiene Fausto en la palma. En la principal, su mano baja con ella. En la alternativa, las dos mitades aparecen juntas en la caja, sin mano visible.
2. **El clic de cerradura desde afuera** solo en la rama principal: es la mano del día, que nunca se muestra.
3. **La mano de Fausto a la altura de un niño:** pide una pose nueva de art.
4. **El conteo se corta en «nueve»** y no llega a «diez»: el juego nunca terminó.
5. **El tecleo «Lunes, 11:41 p. m.»** del epílogo principal es opcional.

## 7. Avisos

- **Periódico (ND-06, ART-07):** la imagen actual muestra «1-555-ALF-FAZBEAR» (nombre de la franquicia) y «¡Gran Apertura!». Al redibujarla, se titula «SE BUSCA PERSONAL / turno de noche», sin «Gran Apertura» ni el teléfono. Intro y epílogo usan el mismo archivo, así que el epílogo principal sigue siendo «el mismo anuncio».
- **El dibujo del epílogo (ND-07):** quedan tres figuras (conejo, un niño, figura pequeña con las manos en la cara), como el texto del juego y F25, no los «dos niños» del brief.
- **Voces infantiles:** está por confirmar que las condiciones de ElevenLabs permitan diseñar voces infantiles. Si no, se puede usar una voz adulta aniñada con ajuste de tono o una grabación propia.
