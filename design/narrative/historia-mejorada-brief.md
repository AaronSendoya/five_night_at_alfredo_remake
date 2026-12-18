# Brief narrativo: historia mejorada de Five Nights at Alfredo's

**Estado:** PROPUESTA para aprobación del director creativo. Nada se implementa hasta que se apruebe.
**Autor:** narrative-director · **Fecha:** 2026-12-17
**Destinatarios:** world-builder, writer, art-director, level-designer, localization-lead.
**Decisiones posteriores aprobadas:** personajes con cambio mínimo de accesorio o color (ver `character-differentiation.md`); iluminación en puntos (Cuarto secreto 0,19; Mantenimiento 0,175); el letrero conserva su texto actual; el tutorial va después de la intro de la noche 1; la foto de la oficina se raya desde la noche 5.
**Idioma:** todo el texto de juego, en español. Los textos entre «» son borradores de intención: el writer los pule.

---

## 1. Resumen ejecutivo y pilares

- La pizzería no está poseída por un monstruo: está **atrapada en una fiesta que no terminó**. La última fiesta era un juego de escondidas.
- Un niño se escondió y nadie lo encontró. Fausto, el anfitrión de la puerta, lo llevó de la mano. Los dueños taparon todo en lugar de abrir el traje.
- El jugador estuvo allí: era quien contaba, espió por la rendija (hizo trampa) y calló.
- Las mecánicas actuales ya son ese juego: Alfredo cuenta (risa), Bongo marca "caliente/frío" (guitarra), Matilda y Rufus apagan la luz, la oficina con puertas cerradas es la base, Fausto es el escondido que estudia al buscador. **No se cambia ninguna mecánica.**
- La verdad vive en 25 objetos inspeccionables; ninguno la dice completa.
- Dos finales: **Principal «Seis noches»** (el jugador se va sin volverse; el ciclo sigue) y **Alternativo «Te encontré»** (si recordó lo bastante, se vuelve y cierra el juego).
- Cuatro cortos: 2 existentes retocados y 2 nuevos (uno reutiliza `NewspaperIntro`).
- Único requisito técnico nuevo: una bandera de fragmentos (1 `int`). **Se aprueba por separado.**

| # | Pilar | Efecto en diseño |
|---|---|---|
| 1 | La fiesta que no terminó | Todo lo que hacen los animatrónicos es un papel del mismo juego. |
| 2 | Notar es el acto | El verbo "Inspeccionar" es el verbo narrativo. El mal es el silencio: «nadie lo va a notar». |
| 3 | Culpa pequeña, pérdida grande | Sin villano con rostro ni gore: da miedo lo que falta (cinta, tablas, el gorrito aplastado). Única excepción aprobada: el game over «Ahora eran cinco», sin sangre y con opción de ocultar la imagen. |
| 4 | Verdad por fragmentos | Ningún texto contesta «¿qué pasó?». |

**Tono:** calidez de cumpleaños, frío administrativo, ternura herida. Terror por ausencia y sugerencia.

---

## 2. La verdad oculta (documento interno, NO texto de juego)

### 2.1 Hechos fijos del audio grabado (no se regraba)

| Llamada | Hechos que afirma |
|---|---|
| N1 | Primera noche; ya leíste el manual. La IA de los animatrónicos los hace bailar de día y "estirar las piernas" de noche; casi siempre no hacen nada raro. No te acerques: pueden confundirte con un endoesqueleto sin traje y meterte en uno con su "fuerza de robot". La pizzería es vieja y falla; a oscuras ellos ven mal y tú también: cambia los fusibles. |
| N2 | "Hoy más activos, es normal... creo". Las cámaras ayudan pero gastan luz. Si ríe Alfredo, escóndete. Guitarra de Bongo fuerte = cerca. A Matilda le gusta el panel: si está en Mantenimiento, espera. Promete llamar mañana. |
| N3 | "Yo no duré tanto en tu puesto". Esta mañana el panel estaba abierto; no tiene la llave y "nadie la tiene". Con la luz apagada, alumbra a Rufus: huye. En las fotos viejas hay cinco animatrónicos, aquí cuatro; "nadie me ha sabido explicar eso". Lleva días oyendo golpes tras el escenario; se queda a revisar, una puerta "estaba cerrada" y la llamada se corta en «¡Agh—». |

**Restricciones que impone el audio:** (1) el guardia preguntó por los cinco y nadie respondió (los dueños callan); (2) alguien con llave entra de día; (3) la llamada 3 se grabó antes del tercer turno del jugador (entre el amanecer de la noche 2 y el inicio de la 3) y la puerta que "estaba cerrada" es una que él había dejado cerrada y encontró abierta, sin precisar cuál; (4) él no es parte de la historia del niño: es solo el primero en notar; (5) el actor no recibe texto nuevo.

### 2.2 Respuestas verdaderas

| Misterio | Respuesta verdadera (interna) |
|---|---|
| El niño desaparecido | En la última fiesta se jugaba a las escondidas. El niño se escondió en la sala del fondo, donde se guardaban los trajes. Fausto, hecho para llevar de la mano a los invitados y que confunde con endoesqueleto a quien no lleva traje de fiesta, lo llevó adentro y el niño quedó dentro del traje dorado. Si sigue vivo, **nunca se dice**. |
| Fausto | El traje dorado que guarda al niño y el anfitrión que lo llevó. No es malvado: es el escondido que lleva años esperando que alguien lo encuentre. Por eso "aprende tus rutas": estudia al buscador. |
| Shadow Alfredo | El **registro de la fiesta** que la IA compartida reproduce cuando falta energía (2 fusibles o menos). Nunca atrapa porque es una repetición, no un cuerpo. Sus "imágenes" son lo que la casa recuerda de esa noche. |
| Alfredo, Matilda, Bongo, Rufus | Comparten esa IA y repiten el juego. Alfredo cuenta y busca; Bongo marca frío/caliente; Matilda y Rufus apagan la luz; "meter en un traje" es **volver a esconder** a quien encuentran, así que el juego no acaba solo. |
| Los dueños | Callaron. Vieron el traje y no lo abrieron ("dañaría los motores" fue la excusa). Borraron a Fausto y tapiaron la sala. Uno sigue viniendo **de día** (abre el panel, vuelve a clavar las tablas, paga el cheque). Nunca se muestra. |
| Guardia anterior | Fue el primero en años en **notar**. Antes del tercer turno del jugador se quedó a revisar, encontró abierta una puerta que "estaba cerrada" y lo "encontró" Alfredo. Dónde ocurrió y quién la abrió quedan ambiguos a propósito; su suerte queda abierta. |
| El jugador | Era quien contaba. Espió, vio a Fausto llevarse al niño de la mano, dijo "ya voy" y no fue. Calló para no confesar la trampa. Volvió al ver el anuncio, sin saber del todo por qué. La casa lo reconoce. |
| 6:00 AM y las puertas | Es la hora de la recogida, la regla más vieja de la fiesta: la casa no deja salir a los invitados antes. |

**Nunca se responde:** si el niño vive, quiénes son los dueños, cuándo ocurrió, qué le pasó al guardia anterior, por qué volvió el jugador.

**Comprobación de coherencia:** respeta las tres llamadas, el corto de inicio y el de la noche 4; los animatrónicos y Shadow conservan sus reglas de juego; no hay nombres, edades ni números de mesa; el único año es el de la foto de la oficina (ver (e)).

---

## 3. Escaleta de las 6 noches

Las mecánicas de cada noche no cambian. NightLore: «R» = texto actual; «T» = retocado.

| Noche | Función dramática / qué aprende | NightLore propuesto | Hecho nuevo (solo el fragmento justo) | Hook y audio |
|---|---|---|---|---|
| **1** | Bienvenida cálida e inquietante. Aprende a **mirar**: el sitio es igual que de niño, pero falta algo. | T: «Primera noche. Todo huele igual que en tus cumpleaños de niño. El teléfono va a sonar: contesta, el guardia anterior te dejó instrucciones.» | Hubo cinco; tú estuviste aquí (Entrada, Oficina). | «Te llamo mañana». **Audio fijo** (llamada 1). |
| **2** | Se normaliza el peligro. Cada uno tiene una señal (risa, guitarra, panel): sin nombrarlo, es un juego. | R | La casa jugaba a algo (Comedor, Arcade, Cocina). | El panel. **Audio fijo** (llamada 2). |
| **3** | Pérdida: cae el aliado. Aprende que alguien entra de día y que hay un quinto. | R | Alguien notó antes que tú (notas de la Oficina) y el quinto ya es una pregunta (Escenario). | Los golpes tras el escenario. **Audio fijo** (llamada 3). |
| **4** | Primer vistazo al quinto. Los golpes no son tuberías. Miedo contenido. | T: «Tres noches. Las tablas del fondo amanecieron otra vez en su sitio y nadie dijo quién las clavó. Los golpes no son tuberías: algo en el cuarto secreto sabe que estás aquí.» | La administración tapó (documentos del Cuarto secreto, etiqueta de la Despensa). | La silueta dorada. **Admite voz nueva.** |
| **5** | El anfitrión sale: el miedo pasa de ruido a presencia. Fausto no embiste a ciegas: te estudia. | T: «Fausto, el quinto animatrónico, ya no está encerrado. No te persigue a ciegas: te observa y aprende tus rutas. No repitas tus pasos.» | Hubo un testigo (Sala clausurada). Susurros de conteo con `NightDreadFx`. | Un solo fusible. **Admite voz nueva.** |
| **6** | Clímax: ¿sales o recuerdas? Soledad y cuenta atrás. | R: «Sexta noche. El panel amaneció con un solo fusible y nadie vino a cambiarlo. Si esta noche no sales, nadie lo va a notar.» | Ninguno nuevo: todo converge en el final. | 6:00, cheque, final. **Admite voz nueva.** |

**Amaneceres (`DawnView`):** se mantienen. Solo cambia el de la noche 6: «Te ganaste el cheque. Alguien tiene que decidir qué hacer con lo que viste.» (el final ocupa el lugar de «sueño sin pesadillas»).

---

## 4. Las cuatro cinemáticas

| | Intro | Noche 4 | Final (noche 6) | Epílogo |
|---|---|---|---|---|
| **Estado** | Existente (`IntroCinematic`), retoque mínimo | Existente (`Night5Cinematic`), retoque pequeño | **Nueva** (subclase de `CinematicBase`, mapa real) | **Nueva**, ligera |
| **Cuándo** | Tras el periódico de la noche 1 | Al empezar la noche 4 | Al terminar la noche 6, tras tocar el cheque | Justo después del final, antes de la pantalla de victoria |
| **Propósito** | Plantar nostalgia y ausencia | Primer vistazo al quinto | Cerrar el juego de las escondidas | Mostrar qué queda |
| **Voz** | Jugador (grabada, sin cambios) | Jugador (solo se regraba la línea 0) | Jugador: 1 línea (principal) o 2 (alternativo) | Sin voz, o audio ya existente |
| **Duración** | La actual | La actual (+6 s de rótulos) | 70-90 s (+20 s en el alternativo) | 20-30 s |

- **Intro (5 beats, los existentes):** (1) llegada de noche; (2) el letrero, «Sigue igual que cuando era niño»; (3) «Mírenlos... todos juntos»; (4) «¿Me... estaban mirando?»; (5) «Solo son seis horas» y la puerta WELCOME se cierra con llave. *Retoque:* un conteo infantil lejano (≤2 s) tras el beat 4 y una **marca vacía** en el suelo del escenario. *Revela:* nada.
- **Noche 4 (los beats existentes + 2 rótulos):** (0) rótulo «Al final de la tercera noche»; (1) oficina y golpe lejano; (2) arcade en silencio; (3) escenario, «En las fotos viejas eran cinco»; (4) cuarto secreto y Shadow; (5) la puerta tapiada estalla; (6) traje dorado inmóvil, ojos; (7) huida, «No, no, no, no...»; (8) silueta final y rótulo «Por la mañana, las tablas estaban otra vez en su sitio». *Revela:* existe un quinto y se asoma. *Calla:* qué es.
- **Final (7 beats; la ruta la decide el level-designer):** (1) 6:00, la oficina se abre y entra luz; (2) cruza el escenario: cuatro figuras quietas y una marca vacía; (3) en la entrada pasa junto a la mesa de cumpleaños; (4) llega a la puerta WELCOME, con una sola mitad de la llave sobre la caja registradora (la otra la tiene Fausto); (5) Fausto aparece junto a la puerta, con la mano extendida como anfitrión; (6) **bifurcación por bandera**; (7) cierre.
  - *Principal:* el guardia no se vuelve, dice «Solo fueron seis noches...» (eco de «solo son seis horas»), sale al sol y la mano de Fausto baja.
  - *Alternativo:* se vuelve y dice «Perdón por tardar... Te encontré.» Solo aquí las dos mitades de la llave quedan juntas sobre la caja (sin mano visible), la puerta se abre sola, los ojos de Fausto se apagan despacio (sin fogonazo) y el neón del letrero se apaga.
  - *Revela:* la mano extendida (es un anfitrión). *Calla:* qué hay dentro.
- **Epílogo:** *Principal:* se reutiliza `NewspaperIntro` (el mismo anuncio de personal): el ciclo empieza otra vez. *Alternativo:* una imagen fija en pixel art, el dibujo de la entrada **con la cinta despegada** (tres figuras: el conejo dorado, un niño de la mano y una figura pequeña que se tapa la cara y mira desde otra puerta, como en F25) y el rótulo «Alguien lo notó.» (eco de «nadie lo va a notar»). Opcional (pregunta 4): el teléfono suena en la oficina vacía con un clip ya grabado del guardia anterior.

---

## 5. Finales

| | Principal «Seis noches» | Alternativo «Te encontré» |
|---|---|---|
| **Disparador** | Completar la noche 6 (siempre disponible). | Completar la noche 6 **con ≥8 de los 12 fragmentos ★ inspeccionados** (bandera persistente). |
| **Qué muestra** | El guardia sale sin volverse. | El guardia se vuelve, termina el juego y se oye «Te encontré». |
| **Qué deja abierto** | Todo: el niño, los dueños, el próximo guardia. | El destino del guardia anterior y de los dueños. |
| **Epílogo** | Anuncio de personal otra vez. | Dibujo sin cinta y «Alguien lo notó.» |
| **Pantalla de victoria** | «Sobreviviste a la noche 6. Pero en la pizzería quedan cosas que no miraste.» (sustituye «Continuará...» y anima a rejugar). | «Sobreviviste a la noche 6.» |

**Requisito técnico mínimo, a aprobar por separado:** la bandera persistente de fragmentos (sección 8, punto 1). Sin ella no hay final alternativo.

---

## 6. Estrategia de fragmentos (25 en total, 12 de ellos ★)

> **Vigencia:** la columna de texto y los átomos de esta tabla son el borrador de la fase 1. Los textos, claves y átomos **vigentes** para implementar están en `dialogue/fragmentos.md` (incluye las correcciones aprobadas: F09, F11, F15, F21 y F25 retocados, F20 «quinta unidad», F12 como un solo objeto con un ★). Si hay diferencia, manda `dialogue/fragmentos.md`.

**Tipos:** R = existente, texto actual; T = existente, texto retocado; N = nuevo (decoración ya existente que pasa a ser inspeccionable). **Átomos de la verdad:** A eran cinco · B Fausto llevaba de la mano · C era un juego de escondidas · D un niño no salió · E alguien vio y calló · F los dueños taparon · G los animatrónicos repiten el juego · H Fausto espera · I tú estuviste aquí · J el guardia casi llegó.

| ID | Sala | Objeto | Tipo | Átomo | ★ | Texto (borrador de intención) |
|---|---|---|---|---|---|---|
| F01 | Entrada | Puerta WELCOME | R | ambiente | | Texto actual. Se reutiliza en el final. |
| F02 | Entrada | Foto del grupo (cuatro + silueta) | R | A | ★ | Texto actual. |
| F03 | Entrada | Dibujos de niños (conejo dorado, cinta) | T | B, F | ★ | + «La cinta es más nueva que el dibujo.» |
| F04 | Entrada | Huellas de manos | R | H | | Texto actual. |
| F05 | Entrada | Máquina de chicles | R | D | | Texto actual (ambigüedad deliberada). |
| F06 | Entrada | Caja registradora | T | I, F | ★ | + «La otra mitad de la llave no está en el cajón.» |
| F07 | Entrada | Globo desinflado | R | I | | Texto actual. |
| F08 | Entrada | Retratos de ojos rayados | R | F | | Texto actual. |
| F09 | Entrada | Mesa de cumpleaños | T | C | | + «Las velas nunca se encendieron: la fiesta no llegó a esa parte.» |
| F10 | Entrada | Juego de monedas cohete | R | D, E | ★ | Texto actual («NO ME DEJES AQUÍ»). |
| F11 | Oficina | Foto «ALFREDO 1987» | N | A | ★ | «Los cinco, en la inauguración. El año es lo único que nadie ha rayado.» |
| F12 | Oficina | Tres notas (3 líneas) | N | F, J, E | ★ | Amarilla (guardia): «Si oyes golpes, no abras.» Blanca (dueños): «No abrir la puerta del fondo. No hacer preguntas.» Rosa: «"Perdón", con letra de niño, doblado muchas veces.» |
| F13 | Oficina | Peluche de Alfredo | N | G | | «En las fiestas siempre fue el que contaba.» |
| F14 | Comedor | Dibujos infantiles y guirnaldas | N | C | ★ | «Un oso con los ojos tapados y niños detrás de las mesas.» |
| F15 | Escenario | Lista de canciones | N | A, F | ★ | «La primera canción, la de bienvenida, está tapada con cinta.» |
| F16 | Escenario | Estrellas del telón | N | A | | «Faltan las estrellas doradas; quedan los hilos.» |
| F17 | Arcade | Peluche de Bongo | N | G | | «Cuanto más cerca del premio estabas, más fuerte tocaba.» |
| F18 | Arcade | Marcador y tira de tickets | N | D | | «El marcador se quedó parado. Alguien se fue antes de acabar.» |
| F19 | Almacén | Caja de merchandising | N | A, F | | «Cajas de cinco peluches; el quinto hueco, vacío en todas.» |
| F20 | Cuarto secreto | Documento 1 | N | F | ★ | «Quinta unidad. No abrir: dañaría los motores.» (corrección aprobada) |
| F21 | Cuarto secreto | Documento 2 | N | F | ★ | «Retirar de afiches y fotos. No mencionar. Sellar la sala.» |
| F22 | Cocina | Comandas antiguas | N | D, G | | «El último pedido de la fiesta quedó sin entregar.» |
| F23 | Despensa | Etiqueta de inventario | N | D | ★ | «Trajes de repuesto: sala del fondo.» |
| F24 | Sala clausurada | Pancarta rota | N | I | | «BIENVENIDOS A LA FIESTA DE...» El resto, rasgado. |
| F25 | Sala clausurada | Dibujo infantil olvidado | N | E | ★ | «Dos figuras de la mano. Una tercera, pequeña, mira desde una puerta. El mismo trazo del dibujo de la entrada.» |

**Recuento:** 7 R, 3 T, 15 N. ★ por sala: Entrada 4, Oficina 2, Comedor 1, Escenario 1, Cuarto secreto 2, Despensa 1, Sala clausurada 1. Arcade, Almacén y Cocina dan color sin condicionar el final.

**Orden recomendado (lo guía NightLore, sin tocar mecánicas):** noche 1 Entrada y Oficina (A, I); noches 2-3 Comedor, Escenario, Arcade y Cocina (el juego: C, G); noches 3-4 Almacén, Despensa y Cuarto secreto (los dueños: F); noches 5-6 Sala clausurada (el testigo: E). La sala clausurada solo es accesible desde la noche 5, con Fausto suelto: por eso solo tiene un ★.

**Cómo ningún texto lo revela todo:** la frase "el niño quedó dentro del traje dorado" **no existe en ningún objeto**. Solo se infiere uniendo F03 (de la mano) + F23 (trajes en el fondo) + F20 (no abrir) + F10 (no me dejes) + F25 (alguien vio). Cada una deja por separado al menos dos átomos sin cerrar.

**Ambiguo a propósito:** si el niño vive, quiénes son los dueños, la fecha, el destino del guardia anterior, quién dibujó (solo el final alternativo lo sugiere) y por qué volvió el jugador.

---

## 7. Resolución de incoherencias

| | Decisión | Justificación |
|---|---|---|
| **(a)** «Cuatro noches...» | **Regrabar la línea 0 como «Tres noches... y sigo vivo.»** (ElevenLabs, voz del jugador) y añadir el rótulo de apertura «Al final de la tercera noche». | El corto ya está escrito como el final de la noche 3; solo falla la cifra. Cuesta una línea y un subtítulo. |
| **(b)** Puerta estalla / puerta cerrada | **Se mantiene el estallido**, reencuadrado como "Fausto se asoma al final de la noche 3 y vuelve a su sala". Las tablas vuelven por la **mano del día** (los dueños): rótulo de cierre, NightLore de la noche 4 y nota blanca (F12). | Cero cambios en puertas, mapa o `NightGate`. Refuerza que alguien con llave entra de día (llamada 3). Fausto no sale hasta la noche 5. |
| **(c)** Shadow en inglés | **Todo en español**: ≤5 clips con frases de **anfitrión de fiesta** (cuenta, invitación, «cierren los ojos»), distorsionadas, sin explicar nada. Se regraban con ElevenLabs. | El resto del juego está en español y Shadow es el registro de la fiesta: debe sonar a espectáculo. |
| **(d)** Sin final ni epílogo | Final principal + alternativo + epílogo (secciones 4-5). Se sustituye «Continuará...». | Cierra el juego de las escondidas sin cerrar la verdad. |
| **(e)** «1987» | **Se mantiene como único ancla**, definido como el año de la **inauguración** (foto original de los cinco), nunca del incidente. La foto de la entrada sigue sin año. **Ningún otro año o fecha** en tickets, documentos ni cheque. | Fija que hubo cinco desde el principio sin permitir deducir la edad del niño ni cuándo ocurrió. |
| **(f)** Cuarto secreto y sala clausurada | Se vuelven inspeccionables: **F20, F21** (documentos) y **F24, F25** (pancarta y dibujo). | Son los dos cuartos que más importan y hoy no dicen nada. |

---

## 8. Requisitos técnicos y límites para el plan Unity (sin mecánicas nuevas)

1. **Bandera de fragmentos (aprobar por separado):** una clave `PlayerPrefs` entera (máscara de 25 bits) con `Fragments.Mark(id)` y `Fragments.CoreCount()`. `InspectableNote` gana un campo opcional `fragmentId` (0 = ninguno), marcado en `Interact`. `SaveSystem.ResetProgress` debe borrarla.
2. **`InspectableNote`:** el texto sigue en `lines[]` con el ciclo actual. No se pide texto por noche. Las 15 notas nuevas usan el mismo icono y `HudMessages`; no se añade UI.
3. **Final:** `GameManager.PaycheckRoutine` encadena el corto final y el epílogo antes de `Victory`. `ScreenPanels` sustituye «Continuará...» por el texto del final. Una sola subclase nueva de `CinematicBase`; sin escenas nuevas.
4. **`CinematicBase`:** sin API nueva. En el corto de la noche 4 se cambian `guardTexts[0]` y su clip, y se añaden dos `Caption(..., false)` (rótulos de apertura y cierre).
5. **`DecorVariant`:** como máximo 3 usos opcionales: foto de la oficina (ya existe), gorrito dorado de la mesa (se endereza desde la noche 5) y cinta del dibujo (se despega en la noche 6). Sin tocar colisiones.
6. **`HudMessages` y `NightDreadFx`:** ≤4 mensajes nuevos (noches 4-5) y ≤6 clips de susurro de conteo infantil (noches 5-6). Sin disparadores nuevos.
7. **Audio nuevo (ElevenLabs):** 1 línea del jugador regrabada, 2-3 del jugador para el final, ≤5 clips de Shadow, ≤6 susurros, 1 conteo infantil, 1 click de cerradura. Mono, .ogg, carga bajo demanda (no precargar) por Android.
8. **Arte (Pixel Engine / art-director):** 1 imagen fija de epílogo, 1 marca vacía en el escenario, 1 pose de Fausto con la mano extendida y ≤2 sprites por `DecorVariant`. Ninguna sala nueva.
9. **Localización:** claves por ID (F01-F25, NightLore, rótulos, líneas de voz) en un único archivo.
10. **Límites duros:** no tocar luces, fusibles, cámaras, puertas, mapa, `NightGate` ni la IA de los animatrónicos.

---

## 9. Preguntas abiertas para el director creativo

1. **¿Cuántos ★ hacen falta para el final alternativo?** Recomiendo **8 de 12**: permite saltarse hasta 4 (incluida la sala clausurada, peligrosa). Alternativas: 12 de 12 (frustra) o 25 de 25 (castiga el color).
2. **¿Los fragmentos persisten entre partidas?** Recomiendo que **persistan al reintentar o repetir noches** y que "Nueva partida" los borre. Morir no resta progreso narrativo.
3. **¿Se aprueba regrabar 1 línea del jugador (noche 4) y dar a Shadow una voz nueva en español?** Recomiendo **sí**: es barato y corrige dos incoherencias a la vez.
4. **¿Reutilizar un clip ya grabado del guardia anterior (p. ej. «¿Hola? ¿Hola?» de la llamada 1) en el epílogo alternativo?** Recomiendo **sí, si el contrato del actor lo permite**: deja abierta su suerte sin regrabar.
5. **¿Aceptas que el final principal sea amargo (el ciclo continúa)?** Recomiendo **sí**: da sentido a rejugar y a mirar todo, y el aviso de la pantalla de victoria lo comunica sin UI nueva.
