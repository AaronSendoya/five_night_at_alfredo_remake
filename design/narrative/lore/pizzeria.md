# Biblia de lore: Alfredo's Pizza

**Estado:** PROPUESTA (fase 2). Documento interno de diseño, **no es texto de juego**. Las frases entre «» citan texto existente o son intenciones para el writer.
**Autor:** world-builder · **Fecha:** 2026-12-17 · **Responde a:** narrative-director.
**Fuentes revisadas:** `production/narrative/historia-mejorada/brief.md` (aprobado con cambios), `design/narrative/canon-actual.md`, `Audio/Llamadas/llamada_noche{1,2,3}.srt`, texto Historia del menú (`MenuSceneBuilder.cs`), `NightLore` (`ScreenPanels.cs`), `DawnView.cs`, `EntranceBuilder.cs`, `AmbienceBuilder.cs`, `ShadowFreddy.cs`, `FaustoBrain.cs`, `NightGate.cs`, `CameraMonitor.cs`.

**Niveles:** `CANON` = se muestra en juego · `CANON INTERNO` = verdad oculta, nunca en texto · `AMBIGUO DELIBERADO` = no se responde nunca · *(por confirmar)* = precisa o corrige el brief y necesita el visto bueno del narrative-director.

---

## 1. Reglas del mundo

| # | Regla | Nivel | Base |
|---|---|---|---|
| R1 | **IA compartida.** Alfredo, Matilda, Bongo y Rufus comparten una IA de espectáculo. De día ejecuta el show aunque no haya público; de noche repite el último juego que quedó abierto: las escondidas. | CANON (show de día, paseos de noche) / CANON INTERNO (que de noche es el juego) | Llamada 1 |
| R2 | **Papeles del juego.** Alfredo cuenta y busca: su risa es el «listos o no, allá voy». Bongo dice frío o caliente: la guitarra sube cuanto más cerca está. Matilda «cierra los ojos» de la casa: apaga la luz desde el panel, como cuando entraba el pastel. Rufus se esconde en lo oscuro y corre cuando la luz lo descubre. La oficina con las puertas cerradas es la **base**: ahí nadie te encuentra. | CANON (señales) / CANON INTERNO (papeles) | Llamadas 2 y 3 |
| R3 | **Traje y endoesqueleto.** Quien anda sin traje es, para ellos, un endoesqueleto fuera de lugar. Meterlo en un traje es volver a esconderlo; por eso el juego nunca termina solo. | CANON / CANON INTERNO | Llamada 1, menú |
| R4 | **Motores.** Ninguno puede apagarse ni abrirse sin dañar sus motores. Es una verdad técnica y, a la vez, la excusa de los dueños. | CANON / CANON INTERNO | Menú, F20 |
| R5 | **Fausto es otra máquina.** Tiene programa de anfitrión: recibe en la puerta, lleva de la mano y recuerda a cada invitado. Por eso aprende tus rutas y revisa escondites. Desde que lo sellaron no forma parte del show de los otros cuatro. **No hay alma, posesión ni conciencia humana.** El comentario «tiene conciencia» de `FaustoBrain.cs` se interpreta como "es el más listo". | CANON INTERNO | Brief 2.2 |
| R6 | **Shadow es un registro.** Cuando falta la energía (2 fusibles o menos, o el interruptor general bajado, como ya hace el código), la IA reproduce lo que guardó de la última fiesta. Es imagen, no cuerpo: nunca se mueve y nunca atrapa. Habla como un animador de fiestas. | CANON (conducta) / CANON INTERNO (qué es) | `ShadowFreddy.cs`, brief |
| R7 | **Las 6:00 son la hora de recogida.** Es la regla más vieja de la fiesta: nadie se va antes de que lo pasen a buscar. *(Por confirmar: la fiesta terminaba "a las seis" de la tarde y la casa no distingue tarde de madrugada.)* | CANON (cierre hasta las 6:00) / CANON INTERNO (motivo) | Menú, puerta WELCOME |
| R8 | **La mano del día.** Un dueño entra de día: abre el panel, vuelve a clavar las tablas, raya fotos y deja el cheque. Nunca aparece, nunca habla y nunca firma. | CANON (efectos) / AMBIGUO (quién es y por qué abre el panel) | Llamada 3, NightLore 3 y 6 |
| R9 | **Tapar, no abrir.** Los dueños tapan con cinta, tablas, rayones y «no mencionar»; nunca abren, limpian ni tiran nada. Por eso la mesa servida y los dibujos siguen ahí. | CANON INTERNO | F03, F08, F12, F21 |
| R10 | **La casa reconoce al jugador.** Se nota en los efectos (las miradas del corto de inicio, Fausto, Shadow); nunca se explica cómo. | CANON (efecto) / AMBIGUO (mecanismo) | Intro, brief |
| R11 | **Cosas que nunca pasan:** Shadow se mueve o atrapa · Fausto sale antes de la noche 5 (en el corto de la noche 4 solo se asoma) · un animatrónico se apaga o se abre · algo posee un traje · un dueño o el guardia anterior aparecen en pantalla · un adulto rescata a alguien. | Regla dura | — |
| R12 | **Lo que ningún texto hace:** decir o describir qué hay dentro del traje (ni resortes, cierres, restos, olor ni sangre) · confirmar si el niño vive · dar nombres, edades, números de mesa, fechas o un año distinto de 1987 · decir cuándo ocurrió, quiénes son los dueños, qué pasó con el guardia anterior o por qué volvió el jugador · escribir la frase «el niño quedó dentro del traje». | Regla dura | Brief 2.2 |

**Para game-designer:** ninguna regla pide mecánicas nuevas. R2, R5 y R6 solo dan motivo narrativo a conductas que ya están programadas.

---

## 2. Cronología relativa

| Etapa | Hechos | Visible | Nivel |
|---|---|---|---|
| **Antes** | 1987: inauguración con los cinco (foto de la oficina). Fausto recibe en la puerta. Años de cumpleaños del barrio, entre ellos los del jugador. Las escondidas con Alfredo son un juego habitual de las fiestas. | Sí (foto, menú, intro) / Descubrible (escondidas) | CANON / CANON INTERNO |
| **La última fiesta** (una tarde) | Juegan a las escondidas y el jugador cuenta, pero espía por la rendija. Un niño se esconde en la sala del fondo, donde se guardan los trajes, y Fausto lo lleva adentro de la mano. El jugador dice «ya voy» y no va. Las velas no se encienden y nadie ve salir al niño. | Descubrible | CANON INTERNO |
| **Días después** | La búsqueda no encuentra nada y el caso se cierra. Los dueños ven el traje y no lo abren. Retiran a Fausto, lo borran de afiches y fotos, tapian la sala, tapan el dibujo y cancelan la fiesta siguiente. El niño que contó escribe «Perdón» y no lo entrega. | Sí (menú) / Descubrible | CANON / CANON INTERNO |
| **Años después** (sin cifra) | Rumores, renuncias y salas que se cierran al público una tras otra. *(Por confirmar: hoy el local no abre al público y la IA baila de día para nadie.)* Hay golpes «detrás del escenario», que es como todos llaman a la zona del fondo, y Shadow aparece en los apagones. | Sí (menú) / Descubrible | CANON / CANON INTERNO |
| **Guardia anterior** | Tuvo el turno de noche y no llegó a tres noches. Dejó el puesto, pero siguió viniendo de día: fue el primero en notar. Escribió la nota amarilla, la clavó junto a la blanca y a la rosa que encontró, leyó y arrugó los documentos del cuarto secreto y grabó las llamadas. **Entre el amanecer de la noche 2 y el inicio de la 3** se quedó a revisar, encontró abierta una puerta que «estaba cerrada» y lo encontró Alfredo. | Sí (llamadas, amanecer 3) / Descubrible | CANON / CANON INTERNO / AMBIGUO (su destino, dónde lo encontraron, quién abrió la puerta) |
| **Llegada** | El jugador ve el anuncio de personal y vuelve sin saber del todo por qué. | Sí | CANON / AMBIGUO (por qué) |
| **Noche 1** | Aprende a mirar: hubo cinco y tú estuviste aquí. | Sí | CANON |
| **Noche 2** | El peligro se vuelve un juego: risa, guitarra, panel. | Sí | CANON |
| **Noche 3** | Cae el aliado, alguien entra de día y hay un quinto. Al terminar el turno se oyen golpes, la puerta tapiada estalla y Fausto se asoma y vuelve a su sala (corto de la noche 4). | Sí | CANON |
| **Día 3 a 4** | La mano del día vuelve a clavar las tablas. | Sí (rótulo, NightLore 4) | CANON |
| **Noche 4** | La puerta sigue tapiada. Descubre que los dueños taparon todo. | Sí | CANON |
| **Día 4 a 5** | La puerta queda abierta (`NightGate`) y la foto de la oficina amanece con Fausto rayado (el código lo hace desde la noche 5). | Sí | CANON / AMBIGUO (quién abrió el paso) |
| **Noche 5** | Fausto anda suelto: usa los ductos y aprende tus rutas. Hubo un testigo. | Sí | CANON |
| **Noche 6** | Un solo fusible y nadie vino a cambiarlo. ¿Sales o recuerdas? | Sí | CANON |
| **Final principal** | Sale sin volverse y aparece otra vez el anuncio: el ciclo sigue. | Sí | CANON |
| **Final alternativo** | Se vuelve: «Perdón por tardar... Te encontré.» Las mitades de la llave se juntan, la puerta se abre sola y los ojos de Fausto se apagan despacio. Epílogo: el dibujo sin cinta y «Alguien lo notó.» | Sí (8 de 12 ★ o más) | CANON |

---

## 3. Fichas de personaje

| Personaje | En la fiesta | En el juego nocturno | Qué se revela y dónde | Interno (nunca en texto) | Nivel |
|---|---|---|---|---|---|
| **Alfredo** (oso) | Cantante principal; el que contaba en las escondidas. | Cuenta y busca; la risa es su «allá voy»; desde la noche 2 te busca donde estés. | Que contaba: F13 y F14. La risa: llamada 2. | Que fue él quien encontró al guardia anterior. | CANON / CANON INTERNO |
| **Matilda** (gallina) | La "mamá" del show; apagaba las luces cuando entraba el pastel. | Sabotea el panel: «le gusta el panel». | Llamada 2 y su peluche en la cocina (no inspeccionable). | Que apaga la luz para un pastel que nunca llegó (F09). | CANON / CANON INTERNO |
| **Bongo** (conejo con guitarra) | Guitarrista; tocaba más fuerte cuando un niño se acercaba al premio. | Frío o caliente con la guitarra; es el de mejor oído. | F17, llamada 2. | — | CANON |
| **Rufus** (zorro pirata) | El pirata del tesoro escondido. | Sale a oscuras y huye de la linterna; su canción lo acelera. | Llamada 3, F08 (ojos rayados). | Que huye porque la luz lo "encuentra". | CANON / CANON INTERNO |
| **Fausto** (conejo dorado) | Anfitrión de la puerta: recibía a los invitados, los llevaba de la mano y la canción de bienvenida era la suya. | Encerrado hasta la noche 5. Después usa los ductos, aprende rutas, finge que se va y revisa escondites; solo la base lo detiene. Cuando atrapa, es el gesto del anfitrión: llevarte adentro. | Hubo cinco: F02, F11, F15, F16, F19. Llevaba de la mano: F03 y F25. Espera: F04 y F09. También el corto de la noche 4 y el final. | Que es el traje que guarda al niño y que lleva años esperando que alguien lo encuentre. La otra mitad de la llave la tiene él; las dos mitades solo se juntan en el final alternativo (CANON solo ahí; resuelto). | CANON / CANON INTERNO |
| **Shadow Alfredo** | No existía como figura: es la memoria de la fiesta. | Quieto en el cuarto secreto; con 2 fusibles o menos lanza sustos, imágenes y frases de animador. | Su conducta y el corto de la noche 4 («Nunca te vi en las cámaras»). | Que es un registro (R6). | CANON / CANON INTERNO |
| **Los dueños** | Organizaban las fiestas, la caja y los tickets. | La mano del día. | F03 (cinta), F08, nota blanca de F12, F20, F21, NightLore 3 y 6. | Que vieron el traje y no lo abrieron. | AMBIGUO (quiénes son, cuántos, por qué siguen pagando) |
| **Guardia anterior** | No estuvo en la fiesta. | La voz del teléfono en las noches 1 a 3. | Llamadas, nota amarilla de F12, amanecer 3 («Nadie contestó»). | Que siguió viniendo de día y juntó las tres notas. | CANON / AMBIGUO (su destino) |
| **El jugador** | Era el que contaba; espió y calló. | Guardia nuevo a quien la casa reconoce. | Que estuvo aquí: intro, F06, F07, F24. Que alguien vio: F10, nota rosa de F12, F25. | Que fue él y que escribió «Perdón». | CANON INTERNO / AMBIGUO (por qué volvió) |

**Apariencia (cambio mínimo aprobado por el director, CANON):** Alfredo, oso con gorra verde y silbato · Matilda, gallina color crema con delantal de fusible · Bongo, conejo color salvia con guitarra de madera · Rufus, zorro con farol, sin parche ni garfio · Fausto, conejo de latón con guantes blancos · Shadow, gris azulado. Ningún texto describe la apariencia anterior. Los fragmentos que dicen «dorado» (F03, F09, F16, F20 si conserva la palabra) deben revisarse para que digan «latón» o un término compatible (writer).

**Identidad vocal** (consecuencia de lore para audio; los jumpscares siguen en inglés con subtítulos es-419):
- **Alfredo:** grave, de presentador cálido, con una risa amplia.
- **Matilda:** media, maternal, con un cacareo contenido.
- **Bongo:** rítmico y juvenil.
- **Rufus:** ronco y rápido, de pirata.
- **Fausto:** suave y cortés, de recepcionista; nunca grita.
- **Shadow** (es-419): conviene que sea del mismo timbre que Alfredo, pero como grabación gastada (cinta, eco), para que se lea como un registro y no como un sexto personaje. La decisión es de audio.

**Notas para las frases de Shadow (writer):** puede invitar, contar, pedir «cierren los ojos» o preguntar quién falta (átomos A, C, D). Nunca amenaza con atrapar, nunca nombra a nadie y nunca menciona trajes, la sala, la mano ni a los dueños.

---

## 4. Fichas de sala

| Sala | En las fiestas | Qué "recuerda" | Fragmentos | Tono | Nota |
|---|---|---|---|---|---|
| **Oficina** | Oficina del personal y archivo. | La base del juego y el tablero de notas del guardia anterior. | F11★, F12★, F13 | Refugio frágil; papel y café frío. | El peluche de F13 se oculta en la noche 6 (`DecorVariant`) y esa noche no se puede inspeccionar. No es ★, así que se acepta. |
| **Cocina** | Pizzas y pasteles. | El último pedido sin entregar. | F22 | Acero frío, trabajo interrumpido. | — |
| **Despensa** | Inventario. | Dónde se guardaban los trajes. | F23★ | Frío administrativo. | Colinda con la Sala clausurada. |
| **Comedor** | Las mesas de la fiesta; los niños se escondían detrás. | El juego mismo. | F14★ | Guirnaldas y globos que van desapareciendo. | — |
| **Escenario** | El show. | La marca vacía del quinto. | F15★, F16 | Candilejas tibias, ausencia. | La estrella derecha de F16 desaparece en la noche 6. |
| **Arcade** | Premios. | El frío y caliente de Bongo. | F17, F18 | Neón muerto. | — |
| **Almacén** | Merchandising. | El quinto hueco. | F19 | Cajas, «Solo personal». | — |
| **Mantenimiento** | Cuarto técnico. | El panel con el que la casa "cierra los ojos". | **Ninguno** | Zumbido y presión. | **Recomiendo dejarla sin fragmentos.** Es zona de presión (Matilda, fusibles) y leer ahí castiga o distrae del panel. Su lore ya lo cargan las llamadas 2 y 3 y el NightLore 3. |
| **Cuarto secreto** | Antesala de la sala del fondo. | Shadow, la grabación. | F20★, F21★ | Penumbra, lo prohibido. | Aparece en las cámaras: ver T3. |
| **Entrada** | El puesto de Fausto, con la mesa, la caja y los juegos. | La llegada de los invitados y la fiesta detenida. | F01 a F10 (4 ★) | Calidez congelada. | Concentra 10 de los 25 fragmentos. Es aceptable porque es la sala de la noche 1. |
| **Sala clausurada** | La sala del fondo, donde se guardaban los trajes y donde se escondió el niño. | El momento exacto. | F24, F25★ | Silencio y una bombilla que se mece. | Solo es accesible desde la noche 5. El sprite se llama `sp_fondo_sala_springtrap` (nombre interno; ver T17). |

---

## 5. Matriz átomo → fragmentos

**Etiquetas del brief** (★ en negrita) y canales obligatorios que oye o ve todo jugador:

| Átomo | Fragmentos | Total | ★ | Refuerzo obligatorio fuera de los fragmentos | Estado |
|---|---|---|---|---|---|
| A eran cinco | **F02**, **F11**, **F15**, F16, F19 | 5 | 3 | Llamada 3, corto de la noche 4, menú | OK |
| B Fausto llevaba de la mano | **F03** | **1** | 1 | Menú («recibía en la puerta»), final (mano extendida) | **FALLA (menos de 2)** |
| C juego de escondidas | F09, **F14** | 2 | **1** | Frases de Shadow, susurros de conteo (noches 5 y 6), conteo de la intro | **RIESGO** |
| D un niño no salió | F05, **F10**, F18, F22, **F23** | 5 | 2 | Menú («un niño desapareció») | OK |
| E alguien vio y calló | **F10**, **F12**, **F25** | 3 | 3 | Línea del final alternativo | RIESGO (se pueden saltar los tres) |
| F los dueños taparon | **F03**, **F06**, F08, **F12**, **F15**, F19, **F20**, **F21** | 8 | 6 | Menú | OK (sobrerrepresentado) |
| G repiten el juego | F13, F17, F22 | 3 | 0 | Llamada 2 y las mecánicas | OK (no necesita ★) |
| H Fausto espera | F04 | **1** | 0 | NightLore 5, amanecer 5, final | **FALLA (menos de 2)** |
| I tú estuviste aquí | **F06**, F07, F24 | 3 | 1 | Intro, menú | OK por los canales obligatorios |
| J el guardia casi llegó | **F12** | **1** | 1 | Llamada 3, amanecer 3 | **FALLA en fragmentos** (cubierto por el audio) |

**Comprobación 1: ¿algún fragmento lo revela solo?** No. El máximo es 3 átomos (F12, repartidos en tres notas) y todos dejan 7 o más abiertos. **Riesgo concreto:** F20 («traje dorado. No abrir») sumado al texto Historia del menú, que todos leen antes de jugar (D: un niño desapareció; F: retiraron a Fausto y tapiaron una sala), hace la inferencia casi directa. **Corrección:** que F20 diga «quinta unidad» en lugar de «traje dorado», por ejemplo «Mantenimiento, quinta unidad: no abrir. Dañaría los motores.». La palabra "traje" llega entonces por F23 y por el corto de la noche 4.

**Comprobación 2: ¿cada átomo aparece en 2 fragmentos o más?** No: fallan B, H y J. Correcciones (intención para writer y art-director, sin objetos nuevos):
- **B → F11 y F25.** F11: «El quinto, en la puerta, da la mano a un niño: así recibía a todos» (es institucional e inocente). Art-director debe comprobar que el sprite de la foto lo permite. F25: una de las dos figuras tiene orejas largas.
- **C → F15 y F25.** F15: en la lista queda, sin tapar, una canción para contar. F25: la figura pequeña se tapa la cara y mira entre los dedos (cuenta y espía).
- **H → F09.** El gorrito dorado amanece enderezado desde la noche 5 (`DecorVariant`, ya previsto en el brief 8.5).
- **J → F21.** El documento está arrugado: alguien lo leyó antes.
- **F09:** su texto T repite «las velas nunca se encendieron» y no evoca las escondidas. Propongo cambiar la línea añadida por una imagen de C, por ejemplo una silla vuelta hacia la pared.

**Comprobación 3: ¿bastan 8 ★ cualesquiera?** **Con el brief tal como está, no.** Contraejemplo: si se omiten F03, F14, F25 y F10, las 8 restantes (F02, F06, F11, F12, F15, F20, F21, F23) no dan B ni C, y E solo llega por la nota rosa. El jugador sabe que hubo cinco, que taparon algo y que hay un traje que no se abre, pero no que fue un juego ni que Fausto llevó a alguien. Garantizarlo para las 495 combinaciones exigiría 5 ★ por átomo esencial, lo que es imposible con 12. **Con las correcciones** quedan B en 3 ★ (F03, F11, F25), C en 3 (F14, F15, F25), E en 3 (F10, F12, F25) y el traje en 3 (F20, F21, F23). Ninguna omisión aislada rompe la inferencia; para romperla hay que saltarse justo los tres portadores de un átomo, y F03 y F11 están en salas de la noche 1. El riesgo residual se acepta porque el final alternativo cierra E por sí mismo.

**Riesgo de bisagra:** F25 sostiene B, C y E y está en la sala más peligrosa (Fausto suelto). Por eso las correcciones duplican cada átomo fuera de F25.

---

## 6. Contradicciones y tensiones

| # | Tensión (lo establecido, en primer lugar) | Resolución propuesta | Decide |
|---|---|---|---|
| T1 | El NightLore 3 (R) dice «nadie más trabaja aquí», pero la llamada 3 (audio fijo) dice «esta mañana encontré el panel abierto» y la llamada 1, «los que ya trabajamos aquí». | El guardia anterior ya no tiene el puesto («no duré tanto en tu puesto»), pero sigue viniendo de día por su cuenta. Oficialmente nadie más trabaja ahí. Él **no** tiene la llave del panel (llamada 3): quien lo abre es la mano del día (R8), un dueño. Son dos presencias diurnas distintas (ND-11). No cambia ningún texto. | — |
| T2 | El brief dice que el guardia anterior «abrió la puerta del cuarto secreto al final de la noche 3». Lo establecido es el audio: la llamada 3 está grabada («te dejo grabado esto») y suena **al empezar** la noche 3, y el corte se produce mientras graba, al parecer junto al teléfono de la oficina. El final de la noche 3 corresponde al jugador (corto de la noche 4). | **RESUELTA (opción A).** La llamada 3 se grabó entre el amanecer de la noche 2 y el inicio de la 3; el incidente ocurre en ese intervalo y lo encontró Alfredo. Qué puerta era, quién la abrió y dónde ocurrió quedan AMBIGUOS. | Director (aprobado) |
| T3 | En el corto de la noche 4, a Shadow: «Nunca te vi en las cámaras». Pero el Cuarto secreto está en `cameraZones` y Shadow siempre está ahí. | Ver no es notar (pilar 2): con los ojos apagados es una sombra quieta en una sala oscura. Art-director debe comprobar que en cámara se lea como una masa oscura. No hay cambios. | art-director |
| T4 | «¿Eso es... un animatrónico? ¿O es solo un traje?» | Es compatible: es la ambigüedad deliberada (R12). Ningún texto la contesta. | — |
| T5 | «En las fotos viejas eran cinco» (llamada 3 y corto de la noche 4) encaja con F02 y F11. Pero el borrador de F11, «El año es lo único que nadie ha rayado», falla en las noches 1 a 4: el código raya a Fausto en la foto **desde la noche 5**, no desde la 4 como dice `canon-actual.md`. | F11 necesita un texto válido todas las noches (writer). Hay que corregir `canon-actual.md` a "noche 5". Quien raya es la mano del día después de la noche 4. | writer |
| T6 | Corto de inicio: «Sigue igual que cuando era niño», «Mírenlos... todos juntos», «¿Me... estaban mirando?», «Solo son seis horas». | Son compatibles. «Igual» se explica por R9 (no tiran nada); «todos juntos» es irónico porque falta uno; las miradas vienen de R10; las seis horas tienen eco en el final principal. | — |
| T7 | Mesa: «El pastel lleva años aquí», frente al menú: «las salas se cerraron al público una tras otra», es decir, hubo público después. | Tras la última fiesta no hubo más fiestas (ticket CANCELADO). La etapa con público fue breve y nadie tocó la mesa (R9). | — |
| T8 (RESUELTA; el brief ya dice tres figuras) | El epílogo del brief describía «conejo dorado, dos niños de la mano», pero F03 dice «lleva a un niño de la mano». | El dibujo sin cinta muestra al conejo, un niño de la mano y una figura pequeña en una puerta: la cinta tapaba al testigo. Así coincide con F25. | art-director |
| T9 | El brief dice que Shadow actúa con «2 fusibles o menos»; el código también lo activa con el interruptor general bajado. | La regla del mundo pasa a ser "cuando falta la energía" (R6). La mecánica no cambia. | — |
| T10 | Las frases actuales de Shadow, en inglés y amenazantes («I am here to claim what is left of you»), contradicen R6. | Ya está resuelto: cinco frases en es-419 de animador, con las reglas de la sección 3. | writer |
| T11 | Fausto atrapa (mecánica), pero en el lore "espera que lo encuentren". | Cuando atrapa hace el gesto del anfitrión: llevarte adentro de la mano (R3 y R5). Sigue siendo el mismo juego. | — |
| T12 | «Golpes detrás del escenario», pero en el mapa el Escenario no colinda con el Cuarto secreto. | "Detrás del escenario" es el nombre que todos dan a la zona del fondo; el corto de la noche 4 ya recorre el escenario hasta el cuarto secreto. | — |
| T13 | La llave de la entrada está partida, pero la puerta funciona cada mañana. | La puerta cierra hasta las 6:00 con la cerradura del dueño. La llave partida es la vieja llave del anfitrión. **RESUELTA.** La otra mitad la tiene Fausto; las dos mitades solo se juntan en el final alternativo. | Director (aprobado) |
| T14 | En los dos finales la puerta se abre a las 6:00. | Hay que leer la diferencia: en el principal la abre el guardia; en el alternativo se abre antes de que la toque. | level-designer |
| T15 | Huellas de manos (R): «Cada una tiene un nombre y una fecha». | Es compatible porque no muestra ninguno. Ningún texto futuro puede citarlos. | — |
| T16 | Nota rosa en la oficina: ¿cómo llegó ahí? | La encontró el guardia anterior y la clavó junto a su nota y a la de los dueños. Dónde la encontró queda AMBIGUO. | — |
| T17 | **Originalidad.** El niño dentro del traje de un conejo dorado y la regla del endoesqueleto (llamada 1, audio fijo) se acercan mucho a la franquicia de referencia. Hay nombres internos como `sp_fondo_sala_springtrap` y `ShadowFreddy.cs`. | Mitigación de lore: R5 (sin posesión), R12 (nunca el interior, ni cierres ni mecanismos ni muerte) y que el niño no sea un asesino ni una víctima mostrada. **Parte visual resuelta** con el cambio mínimo aprobado por personaje (sección 3). Siguen abiertos el «traje de conejo» del lore y renombrar los recursos internos (limpieza técnica). | narrative-director, tech |
| T18 | La nota nueva del director pide un game over «dentro de un traje, con los ojos salidos de sus cuencas». | Encaja con R3 (te meten en un traje), pero choca con el pilar 3 (sin gore) y repite la imagen del game over del referente. Opción: la cabeza del traje se cierra y solo se ven los ojos del traje con los del jugador detrás. | narrative-director, art-director |

---

## 7. Registro de entradas nuevas de esta biblia

| ID | Entrada | Nivel | Visible | Referencias cruzadas | Fuente | Contradicciones |
|---|---|---|---|---|---|---|
| L01 | La IA baila de día para nadie; el local está cerrado al público | CANON INTERNO *(por confirmar)* | Descubrible | R1, T7 | Llamada 1, menú | Ninguna |
| L02 | Papeles del juego: Matilda cierra los ojos de la casa, la luz descubre a Rufus, la oficina es la base | CANON INTERNO | Descubrible | R2 | Brief 2.2 | Ninguna |
| L03 | Fausto como programa de anfitrión, sin posesión | CANON INTERNO | No | R5, T11, T17 | Brief, `FaustoBrain.cs` | Aclara un comentario del código |
| L04 | Shadow despierta cuando falta la energía | CANON | Sí | R6, T9 | `ShadowFreddy.cs` | Precisa el brief |
| L05 | Seis de la tarde y seis de la mañana | CANON INTERNO *(por confirmar)* | No | R7 | Menú | Ninguna |
| L06 | Tapar, no abrir | CANON INTERNO | Descubrible | R9, T7 | F03, F08, F21 | Ninguna |
| L07 | El guardia anterior dejó el puesto y siguió viniendo de día | CANON INTERNO | Descubrible | T1 | Llamadas, NightLore 3 | Resuelve T1 |
| L08 | La llamada 3 y el incidente del guardia ocurren entre el amanecer de la noche 2 y el inicio de la 3 | CANON INTERNO | No | T2 | Llamada 3, decisión del director | Corrige el brief 2.2 (resuelto) |
| L09 | Tablero de notas del guardia (encontró la nota rosa) | CANON INTERNO | Descubrible | F12, T16 | Brief | Ninguna |
| L10 | Matilda apagaba las luces para el pastel | CANON INTERNO | No | R2, F09 | — | Ninguna |
| L11 | "Detrás del escenario" es la zona del fondo | CANON INTERNO | No | T12 | Corto de la noche 4 | Ninguna |
| L12 | La otra mitad de la llave la tiene Fausto | CANON (solo en el final alternativo) | En el final | T13 | Brief, sección 4 | Ninguna |
| L13 | Quién dibujó F03 y F25 (el testigo o el escondido) | AMBIGUO DELIBERADO | — | F03, F25, epílogo | Brief 6 | El arte debe admitir las dos lecturas |
| L14 | Quién escribió «NO ME DEJES AQUÍ» | AMBIGUO DELIBERADO | — | F10 | — | Ninguna |
| L15 | Quién abrió la puerta de la llamada 3 y quién abrió el paso de la noche 5 | AMBIGUO DELIBERADO | — | T2, cronología | — | Ninguna |
| L16 | Si el niño vive, quiénes son los dueños, cuándo ocurrió, el destino del guardia anterior y por qué volvió el jugador | AMBIGUO DELIBERADO | — | R12 | Brief 2.2 | Ninguna |
