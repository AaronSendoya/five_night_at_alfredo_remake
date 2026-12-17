# Fragmentos inspeccionables F01-F25: textos finales

**Estado:** PROPUESTA del writer para aprobación del director creativo. No se ha modificado ningún archivo del juego.
**Autor:** writer · **Fecha:** 2026-12-17
**Fuente:** `production/narrative/historia-mejorada/brief.md` (aprobado con cambios: 8 de 12 ★, bandera que se borra con «Nueva partida»).
**Idioma:** español latinoamericano (es-419). Sin «vosotros» ni léxico de España (se usan *pastel*, *crayones*, *ducto*, *afiches*, *apurada*).

---

## 0. Reglas aplicadas

- **Sistema:** `InspectableNote` muestra `lines[i]` con `HudMessages.Show` y en cada uso pasa a la línea siguiente (`next = (next + 1) % lines.Length`). **En el código no hay límite de líneas**: el máximo de 1-2 líneas es una convención del brief que aquí se respeta, salvo F12 (ver §3).
- **Longitud:** cada línea tiene 120 caracteres o menos (espacios, comillas «» y signos incluidos; el recuento va en la columna *Car.*).
- **R** = se copia literal de `Assets/_Game/Editor/EntranceBuilder.cs`. **T** = texto actual con un retoque mínimo (se indica qué cambia). **N** = texto nuevo.
- **Voz:** el guardia observa en seco, en tercera persona y en presente, con frases cortas. Solo usa la segunda persona cuando el objeto le habla a él (F01, F24). No explica nada ni usa adjetivos de terror: da miedo lo que falta (cinta, hilos, huecos, lo arrancado).
- **Restricciones:** no aparecen nombres de niños, edades, números de mesa ni más año que «1987» (F11). Ningún texto contiene «el niño quedó dentro del traje» ni nada equivalente (ver §5).
- **Atomo en la primera línea:** en los textos N, la pieza de la verdad va en `l1` siempre que se pudo, porque hoy la bandera se marca en `Interact` (primer uso). Ver la preocupación C1 en §6.

---

## 1. Textos finales

Clave = `frag.fNN.lN`. `fragmentId` = número del fragmento (F12a-c comparten el 12).

| ID | ★ | Tipo | Átomo | Clave | Texto final | Car. | Sonido sugerido |
|---|---|---|---|---|---|---|---|
| F01 | | R | ambiente | `frag.f01.l1` | Está cerrada con llave. No puedes salir hasta terminar tu turno. | 64 | `entrada_puerta_cerrada` (actual) |
| F02 | ★ | R | A | `frag.f02.l1` | «Alfredo y sus amigos». Alfredo, Matilda, Bongo y Rufus sonríen en el escenario. | 80 | ninguno (actual) |
| | | | | `frag.f02.l2` | Detrás del telón se ve una silueta de orejas largas. En la foto de la oficina eran cinco. | 89 | |
| F03 | ★ | T | B, F | `frag.f03.l1` | Dibujos con crayones: «Mi mejor amigo es Bongo», «Te quiero, Matilda». | 70 | ninguno (actual) |
| | | | | `frag.f03.l2` | En uno, un conejo dorado lleva a un niño de la mano. Alguien lo tapó con cinta negra, más nueva que el dibujo. | 110 | |
| F04 | | R | H | `frag.f04.l1` | Huellas de manos pintadas en los cumpleaños. Cada una tiene un nombre y una fecha. | 82 | ninguno (actual) |
| | | | | `frag.f04.l2` | Hay una huella más grande que las demás, de cuatro dedos. No tiene nombre. | 74 | |
| F05 | | R | D | `frag.f05.l1` | Cae una bola de chicle dura como piedra. Tiene marcas de dientes. | 65 | `entrada_chicles` (actual) |
| | | | | `frag.f05.l2` | Ya no sale nada. Solo se oye algo que rueda allá adentro. | 57 | |
| F06 | ★ | T | I, F | `frag.f06.l1` | La caja está abierta. Quedan unas monedas y el ticket de una fiesta de cumpleaños: «CANCELADO». | 95 | `entrada_caja` (actual) |
| | | | | `frag.f06.l2` | Al fondo del cajón hay una llave de la puerta de entrada, partida a la mitad. La otra mitad no está. | 100 | |
| F07 | | R | I | `frag.f07.l1` | Un globo desinflado. Todavía dice «Feliz cumpleaños» con letra de niño. | 71 | ninguno (actual) |
| F08 | | R | F | `frag.f08.l1` | Retratos de Alfredo y Rufus. Alguien les rayó los ojos. | 55 | ninguno (actual) |
| F09 | | T | C | `frag.f09.l1` | Una mesa de cumpleaños servida. El pastel lleva años aquí; la fiesta no llegó a las velas. | 90 | ninguno (actual) |
| | | | | `frag.f09.l2` | Hay cinco gorritos de fiesta. El dorado está aplastado. | 55 | |
| F10 | ★ | R | D, E | `frag.f10.l1` | El cohete no se mueve. La ranura está atascada con fichas de la pizzería. | 73 | ninguno (actual) |
| | | | | `frag.f10.l2` | En el asiento, con letra de niño, alguien rayó: «NO ME DEJES AQUÍ». | 67 | |
| F11 | ★ | N | A | `frag.f11.l1` | Una foto enmarcada: «ALFREDO 1987». Los cinco, el día de la inauguración. | 73 | ninguno |
| | | | | `frag.f11.l2` | El quinto, un conejo dorado, saluda desde la puerta. Nadie rayó esta foto. | 74 | |
| F12a | ★ | N | J | `frag.f12a.l1` | Una nota amarilla con letra apurada: «Si oyes golpes, no abras». Debajo, tachado: «Mañana reviso». | 98 | ninguno |
| F12b | ★ | N | F | `frag.f12b.l1` | Una hoja blanca con membrete de la administración: «No abrir la puerta del fondo. No hacer preguntas». | 102 | ninguno |
| F12c | ★ | N | E | `frag.f12c.l1` | Un papel rosa doblado muchas veces. Dice «Perdón», con letra de niño. | 69 | ninguno |
| F13 | | N | G | `frag.f13.l1` | Un peluche de Alfredo. En la etiqueta: «¡Alfredo cuenta hasta diez y sale a buscarte!». | 87 | `nariz_peluche` |
| F14 | ★ | N | C | `frag.f14.l1` | Un dibujo infantil: un oso se tapa los ojos y los niños están agachados detrás de las mesas. | 92 | ninguno |
| | | | | `frag.f14.l2` | Alrededor, guirnaldas de papel que nadie descolgó. | 50 | |
| F15 | ★ | N | A, F | `frag.f15.l1` | La lista de canciones del espectáculo. La primera, la de bienvenida, está tapada con cinta. | 91 | ninguno |
| | | | | `frag.f15.l2` | Las otras cuatro siguen a la vista: la de Alfredo, la de Matilda, la de Bongo y la de Rufus. | 92 | |
| F16 | | N | A | `frag.f16.l1` | Estrellas de cartón cuelgan del telón. De las doradas solo quedan los hilos. | 76 | ninguno |
| F17 | | N | G | `frag.f17.l1` | Un peluche de Bongo con su guitarra. La etiqueta dice: «¡Cuanto más fuerte toca Bongo, más cerca estás!». | 105 | `nariz_peluche_b` |
| F18 | | N | D | `frag.f18.l1` | El marcador se quedó a media partida. La tira de tickets cuelga hasta el suelo; nadie vino a cortarla. | 102 | ninguno |
| F19 | | N | A, F | `frag.f19.l1` | Cajas de peluches para vender. Cada una trae cinco huecos; el quinto está vacío en todas. | 89 | ninguno |
| F20 | ★ | N | F | `frag.f20.l1` | Orden de mantenimiento, sin firma: «Traje dorado. No abrir. Dañaría los motores». | 81 | ninguno |
| | | | | `frag.f20.l2` | Hay un sello: «REVISADO». No hay fecha. | 39 | |
| F21 | ★ | N | F | `frag.f21.l1` | Circular interna: «Retirar al personaje dorado de afiches y fotos. No mencionarlo. Sellar la sala». | 98 | ninguno |
| | | | | `frag.f21.l2` | Firmado: «La administración». | 29 | |
| F22 | | N | D, G | `frag.f22.l1` | Comandas viejas en el gancho. La última es de una fiesta y nunca la tacharon. | 77 | ninguno |
| | | | | `frag.f22.l2` | Al reverso, a lápiz: «Falta uno». | 33 | |
| F23 | ★ | N | D | `frag.f23.l1` | Una etiqueta de inventario en un estante vacío: «Trajes de repuesto: sala del fondo». | 85 | ninguno |
| F24 | | N | I | `frag.f24.l1` | Una pancarta: «BIENVENIDOS A LA FIESTA DE...». El resto está arrancado. | 71 | ninguno |
| | | | | `frag.f24.l2` | Por un segundo, sabes qué nombre seguía. Luego ya no. | 53 | |
| F25 | ★ | N | E | `frag.f25.l1` | Un dibujo con crayones: dos figuras de la mano cruzan una puerta. Una tercera, más pequeña, las mira. | 101 | ninguno |
| | | | | `frag.f25.l2` | El trazo es el mismo que el del conejo dorado de la entrada. | 60 | |

**Recuento:** 7 R, 3 T, 15 N (F12 cuenta como uno). Hay 12 ★: F02, F03, F06, F10, F11, F12, F14, F15, F20, F21, F23 y F25.

**Sonidos:** solo se proponen clips que ya existen. No hay sonido de papel. Si se quiere uno para notas y documentos, sería un clip nuevo (`inspeccion_papel`, opcional, **no generar** hasta aprobarlo). No recomiendo reutilizar `pavor_*`, porque son señales de `NightDreadFx` y el jugador las leería como amenaza.

### 1.1 Indicaciones de interacción (prompt)

Siguen el estilo de las actuales («Mirar los dibujos», «Revisar la caja»). R y T conservan su prompt actual.

| Clave | Texto | Clave | Texto |
|---|---|---|---|
| `frag.f11.prompt` | Mirar la foto | `frag.f18.prompt` | Mirar el marcador |
| `frag.f12.prompt` | Leer las notas | `frag.f19.prompt` | Revisar la caja |
| `frag.f13.prompt` | Mirar el peluche | `frag.f20.prompt` | Leer el documento |
| `frag.f14.prompt` | Mirar los dibujos | `frag.f21.prompt` | Leer la circular |
| `frag.f15.prompt` | Leer la lista | `frag.f22.prompt` | Mirar las comandas |
| `frag.f16.prompt` | Mirar el telón | `frag.f23.prompt` | Leer la etiqueta |
| `frag.f17.prompt` | Mirar el peluche | `frag.f24.prompt` | Mirar la pancarta |
| | | `frag.f25.prompt` | Mirar el dibujo |

Si F12 se divide en tres objetos (opción B de §3): `frag.f12a.prompt` «Leer la nota amarilla», `frag.f12b.prompt` «Leer la hoja blanca», `frag.f12c.prompt` «Leer el papel rosa».

---

## 2. Qué cambia en los textos T

| ID | Antes | Ahora | Motivo |
|---|---|---|---|
| F03 l2 | «…Alguien lo tapó con cinta negra.» | «…Alguien lo tapó con cinta negra, más nueva que el dibujo.» | Es el retoque del brief. Va en la misma línea porque en otra aparte haría falta una tercera (110 car.). |
| F06 l2 | «…partida a la mitad.» | «…partida a la mitad. La otra mitad no está.» | Es el retoque del brief, acortado: el cajón ya se nombra en la misma línea (100 car.). |
| F09 l1 | «…las velas nunca se encendieron.» | «…la fiesta no llegó a las velas.» | Añadir la frase del brief daba 122 car. Esta versión cumple la misma intención (la fiesta se cortó) en 90. |

---

## 3. F12, las tres notas: cómo repartirlas

El brief pedía «tres notas (3 líneas)». El código lo permite tal cual, porque `lines[]` no tiene límite.

| Opción | Cómo funciona | A favor | En contra |
|---|---|---|---|
| **A (recomendada)** | Un objeto, el «Tablero de notas», con `lines = [f12a, f12b, f12c]` en ese orden y `fragmentId = 12`. | No hay que crear posiciones nuevas. Un solo punto de interacción, que en Android es mejor: tres objetos pegados se pisan con el dedo. El orden es fijo (guardia, dueños y, al final, «Perdón»). | Es el único objeto con tres usos, y el «Perdón» solo se ve al tercer toque. |
| B | Tres objetos (F12a, F12b, F12c) con una línea cada uno y el mismo `fragmentId = 12`. | Cada nota se lee de un toque. | El level-designer tiene que colocar tres objetos juntos, y los radios de interacción se solapan. |

Las claves `frag.f12a.l1`, `frag.f12b.l1` y `frag.f12c.l1` valen para las dos opciones. En la A se cargan en orden en un único `lines[]`. Con cualquiera de las dos, el ★ de F12 cuenta una sola vez.

---

## 4. Desviaciones respecto a los borradores del brief (para aprobar)

1. **F11:** se sustituye «El año es lo único que nadie ha rayado» por «Nadie rayó esta foto». En esa foto no se había descrito nada rayado, y la frase original presuponía que sí. La nueva mantiene la idea (las demás imágenes sí se rayaron, como en F08 y F21) y añade al quinto «saludando desde la puerta», en coherencia con el anfitrión del final.
2. **F12a:** se añade «Debajo, tachado: «Mañana reviso»». Lleva el átomo J (el guardia casi llegó) y concuerda con la llamada 3, en la que se queda a revisar esa noche.
3. **F13 y F17:** la idea de «el que contaba» y «tocaba más fuerte» pasa a la **etiqueta del peluche**, como eslogan de producto. Es un recurso del propio mundo, repetido en los dos peluches, que expresa el papel de cada uno en el juego sin que lo diga el narrador.
4. **F20 y F21:** se añaden el sello «REVISADO», la falta de fecha y la firma «La administración». Refuerzan el frío administrativo y que los dueños nunca tengan nombre ni fecha.
5. **F22 l2** «Falta uno»: es nueva y tiene doble lectura (plato o persona). Es la más atrevida de las añadidas; si se considera demasiado directa, basta con quitar la línea, y F22 queda solo con `l1`.
6. **F24 l2:** es nueva y está en segunda persona («sabes qué nombre seguía»). Es el único momento en que un fragmento apunta a la memoria del jugador (átomo I), sin dar el nombre.
7. **F25:** se reordena para que la tercera figura (átomo E) quede en `l1`, y el vínculo con el trazo de la entrada pasa a `l2`. «Mira desde una puerta» se reescribe como «las mira», porque las dos figuras ya cruzan una puerta.

---

## 5. Comprobación de revelación

**Frase prohibida:** ninguna línea dice que el niño esté o quedara dentro del traje, ni nada equivalente. Las piezas más cercanas son F20 («Traje dorado. No abrir»), F23 («Trajes de repuesto: sala del fondo»), F10 («NO ME DEJES AQUÍ») y F03 («lleva a un niño de la mano»), y están en cuatro salas distintas.

| ID | Qué afirma por sí solo | Qué deja sin cerrar |
|---|---|---|
| F02 / F11 / F15 / F16 / F19 | Que hubo un quinto, que era dorado y que alguien lo quitó. | Por qué lo quitaron y qué pasó. |
| F03 | Que un conejo dorado llevaba a un niño de la mano y que alguien lo tapó después. | Adónde lo llevaba, quién lo tapó y por qué. |
| F06 | Que se canceló una fiesta y que falta media llave. | Quién tiene la otra mitad y de qué fiesta se trata. |
| F09 / F14 | Que había una fiesta con un juego de esconderse y que se cortó antes del pastel. | Por qué se cortó. |
| F10 / F18 / F22 | Que un niño pidió que no lo dejaran y que algo quedó sin terminar. | Quién era y si salió. |
| F12a-c | Que alguien oyó golpes, que la administración prohíbe preguntar y que un niño pidió perdón. | De qué pide perdón y quién lo escribió. |
| F20 / F21 / F23 | Que hay un traje dorado que no se debe abrir, que se ordenó borrarlo y que los trajes están al fondo. | Qué hay dentro. |
| F24 / F25 | Que tú conoces esta fiesta y que alguien miró cómo dos figuras cruzaban una puerta. | Quién miró y qué hizo después. |

No queda respondido en ningún fragmento: si el niño vive, quiénes son los dueños, cuándo ocurrió, qué fue del guardia anterior ni por qué volvió el jugador. El único año es «1987», presentado como inauguración (F11).

---

## 6. Notas y preocupaciones para otros agentes

- **C1, ★ marcado al primer uso (para programador y game-designer):** en F02, F03, F06 y F10 (textos R/T), la pieza ★ está en `l2`. Con «marcar en `Interact`», el ★ cuenta aunque el jugador nunca vea `l2`. Recomiendo **marcar `fragmentId` al mostrar la última línea del objeto**. En los textos N ya se dejó el átomo en `l1` para que funcione con cualquiera de las dos reglas.
- **C2, F09 y el `DecorVariant` del gorrito (para el narrative-director):** si el gorrito dorado «se endereza desde la noche 5», la `l2` literal («El dorado está aplastado.») contradice el sprite, y `InspectableNote` no tiene texto por noche. Si se aprueba el variant, propongo esta alternativa, válida en los dos estados: `frag.f09.l2` = «Hay cinco gorritos de fiesta. El dorado no está como lo dejaron.» (64 car.).
- **C3, epílogo alternativo (para el writer de cinemáticas y el art-director):** el brief describe el dibujo sin cinta como «conejo dorado, dos niños de la mano, una figura pequeña fuera de la puerta». F03 dice «un conejo dorado lleva a **un** niño», y F25 dice «dos figuras de la mano» más una tercera. Para que encajen, la imagen debe mostrar *conejo + un niño de la mano + una figura pequeña mirando*.
- **Arte, por confirmar:** F16 (hilos sin estrellas doradas), F17 (Bongo con guitarra), F19 (cajas con huecos) y F25 (dibujo en el suelo) describen decoración existente que no he visto. El art-director debe confirmar que lo descrito se ve o puede verse sin sprites nuevos.
- **Level-designer:** F11-F25 necesitan posición y radio. Para F12, ver la opción A o B de §3.
