# Textos de cada noche: Five Nights at Alfredo's (historia mejorada)

**Estado:** PROPUESTA de la fase 2. No se ha tocado ningún archivo del juego ni se ha generado audio.
**Autor:** writer · **Fecha:** 2026-12-17 · **Responde a:** narrative-director
**Basado en:** `production/narrative/historia-mejorada/brief.md`; `ScreenPanels.cs` (NightLore y victoria), `DawnView.cs` (amaneceres), `HudMessages.cs` y `HudView.cs`, `NightDreadFx.cs`, `GameManager.cs`, `FaustoBrain.cs`, `NightConfig.cs`, `PlayerPatterns.cs` y los componentes Text de `Scenes/Game.unity`.

---

## 0. Convenciones y límites deducidos del código

- **Marcas:** (R) se conserva literal · (T) retocado · (N) nuevo. **Claves:** `ámbito.contexto.id`. **Car.:** caracteres con espacios y signos; "..." cuenta 3 y `\n` cuenta 1. Placeholders con nombre: `{night}`.
- **Panel de inicio de noche** (`ScreenPanels.NightLore` → Text «Historia» de `Game.unity`): Handjet 34 px, cursiva, con ajuste de línea, caja de 1500×100 px y desbordamiento vertical permitido. Caben unos 95-105 caracteres por renglón visual (estimación; por confirmar en dispositivo) y la caja aloja 2 renglones. **Regla aplicada: como máximo 2 renglones separados con `\n`, ≤100 car. cada uno y ≤200 en total.** Es más estricta que el tope de 240/120.
- **Amanecer** (`DawnView.Flavor` → Text «Frase»): 34 px, cursiva, 1400×100. Misma regla de 2 renglones; los actuales llegan a 101 caracteres.
- **Victoria:** `victoryDetail` (Text «Detalle», 44 px, 1500×70) y el detalle de `DawnView` (otro «Detalle», 46 px con Best Fit de 28 a 46, 1100×70). **Regla: ≤80 car. con el número ya puesto.**
- **HUD** (`HudView.ShowMessage`): cada mensaje dura `clamp(car. × 0,065; 3; 7)` s, así que con ≤46 car. se ve 3 s. **Regla: ≤50 car.**
- **Susurros de `NightDreadFx`:** son audio sin subtítulo, como los demás sonidos de ese componente.

---

## 1. NightLore: panel de inicio de cada noche

`\n` es un salto de línea dentro de la cadena. Si se prefiere no usarlo, el panel parte la línea solo, pero así cada frase queda en su renglón.

| Clave | Marca | Texto (cadena exacta) | Car. por renglón | Total | Notas |
|---|---|---|---|---|---|
| `night.n1.lore` | (T) | Primera noche. Todo huele como en los cumpleaños a los que venías de niño.\nEl teléfono de la oficina va a sonar: contesta, el guardia anterior te dejó instrucciones. | 74 / 90 | 165 | El renglón 2 es el texto actual, literal. Planta «tú estuviste aquí» aunque se salte el corto de inicio. Me aparto del brief («igual que en tus cumpleaños de niño») por dos razones: no afirma que las fiestas fueran del jugador y no repite «igual que cuando era niño», que el corto acaba de decir segundos antes. Mantengo «de la oficina», que el brief quitaba, porque dice dónde está el teléfono. |
| `night.n2.lore` | (R) | Anoche se movieron más de lo que dice el manual.\nCuida los fusibles: a oscuras, la pizzería es de ellos. | 48 / 55 | 104 | Texto literal; solo se añade el `\n`, que es opcional. |
| `night.n3.lore` | (R) | Alguien abrió el panel eléctrico durante el día.\nTú no tienes la llave... y nadie más trabaja aquí. | 48 / 50 | 99 | Texto literal; solo se añade el `\n`, que es opcional. |
| `night.n4.lore` | (T) | Cuarta noche. Alguien volvió a clavar las tablas del fondo y nadie dice quién fue.\nLos golpes no son tuberías: algo en el cuarto secreto ya sabe que estás aquí. | 82 / 77 | 160 | Sale justo después del corto de la noche 4, que empieza con «Tres noches... y sigo vivo» y termina con la silueta y el rótulo de las tablas. Cambio «Tres noches.» por **«Cuarta noche.»** para que quede claro que empieza una noche nueva, como en N1 y N6. Quito «amanecieron otra vez en su sitio» porque repetiría el rótulo de cierre segundos después. «Nadie dice quién fue» responde a «nadie más trabaja aquí» (N3). El renglón 2 conserva el texto actual sin «detrás del escenario», que ya dicen la línea 2 del corto y la llamada 3. |
| `night.n5.lore` | (T) | Fausto, el quinto animatrónico, ya no está encerrado.\nNo te persigue a ciegas: te observa y aprende tus rutas. No repitas tus pasos. | 53 / 78 | 132 | Es la propuesta del brief. Mecánicamente es cierto: `PlayerPatterns` aprende posiciones y rutas en todas las noches y Fausto lo usa para predecir. No menciono la hora de salida porque es configurable por noche (`faustoFromHour`); la avisa el HUD. |
| `night.n6.lore` | (R) | Sexta noche. El panel amaneció con un solo fusible y nadie vino a cambiarlo.\nSi esta noche no sales, nadie lo va a notar. | 76 / 44 | 121 | Texto literal. En una sola línea mide 121 car. y pasa del tope de 120, así que solo se parte en dos renglones (el espacio se cambia por `\n`). La segunda frase es el ancla de «Alguien lo notó.» y no se toca. |

**Tiempo de lectura:** el texto más largo (165 car.) pide unos 11 s a 15 car./s. Hay que comprobar que `introSeconds` del `GameManager` alcance para leerlo; ver avisos.

---

## 2. Amaneceres (`DawnView.Flavor`)

En la noche 6, `DawnView` sale **después** del final y del epílogo, y con la misma frase para las dos ramas: el código tiene una frase por noche y no distingue finales. La nueva frase funciona en ambas. En la principal, «alguien» puede ser el jugador o el siguiente guardia, y empuja a volver a jugar. En la alternativa, retoma el «Alguien lo notó.» del epílogo.

| Clave | Marca | Texto | Car. |
|---|---|---|---|
| `dawn.n1` | (R) | El sol entra por las persianas. Los animatrónicos vuelven a su escenario como si nada hubiera pasado. | 101 |
| `dawn.n2` | (R) | Huele a café frío y a pizza de ayer. Por hoy, ya terminó. | 57 |
| `dawn.n3` | (R) | Nadie contestó cuando volviste a llamar. Al menos hoy puedes respirar. | 70 |
| `dawn.n4` | (R) | Los golpes detrás del escenario se callaron al amanecer. Por ahora. | 67 |
| `dawn.n5` | (R) | Fausto vuelve a la oscuridad. Te vio salir... y lo va a recordar. | 65 |
| `dawn.n6` | (T) | Te ganaste el cheque. Alguien tiene que decidir qué hacer con lo que viste. | 75 |

`dawn.n6` sustituye a «Te ganaste el cheque. Y unas cuantas horas de sueño sin pesadillas.» y es literal del brief.

---

## 3. HUD: 4 mensajes nuevos (noches 4 y 5)

Usan `HudMessages.Show(...)` en eventos que ya existen. No hay disparadores nuevos, solo una comprobación de noche y de «una vez por noche».

**Ojo:** `GameManager` vuelve a pasar a `Playing` después de cada vida perdida (`CaughtRoutine`). Los mensajes «al empezar la noche» deben mostrarse **una sola vez por noche**, con el primer `SetState(Playing)` de `IntroRoutine`.

| Clave | Marca | Texto | Car. | Cuándo sale (evento existente) | Por qué |
|---|---|---|---|---|---|
| `hud.n4.01` | (N) | Esta noche el teléfono no suena. | 32 | Noche 4, al pasar a `Playing` por primera vez, unos 2 s después | Terror por ausencia: el aliado ya no llama. Es cierto: solo hay llamadas para las noches 1-3 (`Audio/Llamadas`). |
| `hud.n4.02` | (N) | Al otro lado de las tablas, algo se queda quieto. | 49 | Noche 4, la primera vez que el jugador entra en «Cuarto secreto» (`PlayerController.Warped` con esa zona; por confirmar que ese evento salta al cruzar puertas entre salas) | El escondido contiene el aliento cuando el buscador se acerca. No da información de juego: en la noche 4 Fausto no está activo. |
| `hud.n5.01` | (N) | Esta vez nadie volvió a clavar las tablas. | 42 | Noche 5, al pasar a `Playing` por primera vez, unos 2 s después | Contrasta con la noche 4: la mano del día no vino. Es cierto: desde la noche 5 la puerta del fondo está abierta (`NightGate`). |
| `hud.n5.02` | (N) | La sala del fondo se quedó vacía. | 33 | Noche 5, `NightClock.HourChanged` cuando la hora es igual a `NightConfig.faustoFromHour` (1:00 AM por defecto, la hora a la que Fausto sale de la Sala clausurada) | Aviso de juego que no revela nada: Fausto anda suelto. Usa «sala del fondo», igual que el fragmento F23. |

---

## 4. Susurros de `NightDreadFx`: 6 clips, noches 5 y 6

**Cómo entran:** se añaden al arreglo `sounds[]` que ya existe, junto a los `pavor_*.wav` actuales. `NightDreadFx` está activo desde la noche 5 (`fromNight = 5`) y en la 6 suena algo más seguido. Es el mismo arreglo para las dos noches, así que sin código no se pueden separar los de la 5 y los de la 6: las claves usan `dread.n5.*` por convención, pero suenan en ambas. Con un suceso cada 10-22 s, la mitad de ellos sonidos, y 12 clips en total, se oye una voz infantil más o menos una vez por minuto y cada clip unas 1-2 veces por noche. La variación de tono del componente (0,92-1,04) ayuda a que las voces no se identifiquen.

**Voces:** NIÑO A, «el que cuenta», es la misma voz del conteo de la intro. NIÑO B, «el que se esconde», es otra voz. Cada papel tiene **una voz fija**, sin voces al azar entre frases. Las dos son voces infantiles (sin edad fijada), de género ambiguo, sin acento regional y sin nombres, y suenan **lejos y no identificables**: filtro paso bajo, reverb de sala vacía, a −12/−18 dB respecto a la voz del guardia, y nunca en primer plano.

| Clave | Marca | Voz | Texto (guion) | Car. | Dur. est. | Nota de interpretación | Audio |
|---|---|---|---|---|---|---|---|
| `dread.n5.01` | (N) | NIÑO A | Uno... dos... tres... cuatro... cinco... | 40 | ~3,0 s | Contando con la cara contra la pared: algo apagado y rebotado. Ritmo de juego, sin prisa. **Se detiene en «cinco»**, como si lo interrumpieran, y siguen 0,8 s de sala vacía. Eco escondido de «eran cinco». | **NUEVO** |
| `dread.n5.02` | (R) | NIÑO A | ...siete... ocho... nueve... | 28 | ≤2,0 s | Es el **mismo clip** que `cine.intro.sfx.count`. Nunca llega a «diez». | **Reutilizado** (`corto_inicio_conteo.ogg`) |
| `dread.n5.03` | (N) | NIÑO A | ¿Ya? | 4 | ~0,6 s y 1,5 s de cola | Agudo y juguetón, desde lejos, con eco. La pregunta del que cuenta. **Nadie responde:** la cola de silencio forma parte del clip. | **NUEVO** |
| `dread.n5.04` | (N) | NIÑO B | Todavía no... | 13 | ~1,2 s | Susurrado, conteniendo el aliento y sin risita. Muy apagado, como desde dentro de algo cerrado: un armario o un hueco, con una resonancia leve y sorda. No se aclara de dónde viene. | **NUEVO** |
| `dread.n5.05` | (N) | NIÑO B | No se vale espiar. | 18 | ~1,3 s | Reproche de juego, medio en broma, lejano y dicho hacia el que cuenta. Tiene doble sentido con las cámaras, sin subrayarlo. «No se vale» es una fórmula infantil muy extendida en Latinoamérica. | **NUEVO** |
| `dread.n5.06` | (N) | NIÑO A | ¡Ya voy! | 8 | ~0,8 s y 2 s de cola | Alegre, el grito con que se termina de contar. **Después no hay pasos:** 2 s de sala vacía dentro del clip. La ausencia es el susto. Si narrative-director lo ve demasiado cerca de la verdad, la alternativa es «¡Listos o no, ahí voy!» (22 car.). | **NUEVO** |

Los textos en pantalla de `NightDreadFx` («TE VEO», «NO ESTÁS SOLO», «SIGO AQUÍ», «DETRÁS DE TI», «QUÉDATE») se mantienen (R) y no son parte de este encargo. Ya encajan con el juego de escondidas.

---

## 5. Pantalla de victoria (`ScreenPanels`, también el detalle de `DawnView`)

| Clave | Marca | Texto | Car. (con `{night}` / mostrado) | Cuándo |
|---|---|---|---|---|
| `victory.night` | (R) | Sobreviviste a la noche {night}. | 32 / 26 | Noches 1-5, como ahora |
| `victory.main` | (T) | Sobreviviste a la noche {night}. Pero en la pizzería quedan cosas que no miraste. | 81 / 75 | Última noche y final principal. Sustituye a «Sobreviviste a la noche {night}. Continuará...». Invita a volver a jugar y a buscar fragmentos; siempre es cierto, porque el final principal implica que faltan al menos 5 de los 12 ★. |
| `victory.alt` | (T) | Sobreviviste a la noche {night}. | 32 / 26 | Última noche y final alternativo. Sustituye a «...Continuará...». |

Mostrado (75 car.) entra en una línea del «Detalle» de victoria (44 px, 1500 px). En el de `DawnView` (1100 px), el Best Fit lo reduce a unos 34 px; está por confirmar en dispositivo.

---

## 6. Avisos

- **`introSeconds`:** está por confirmar que dé tiempo a leer los NightLore de 132-165 caracteres (unos 11 s el más largo). Si no alcanza, prefiero subir el tiempo del panel a recortar el texto.
- **Reloj del amanecer en la noche 6:** `DawnView` pasa de 5:59 a 6:00 *después* de que el corto final ya mostró las 6:00 y la salida. El programador puede arrancar en 6:00 en la noche 6, o se acepta como pantalla de resumen.
- **«¡Ya voy!» (`dread.n5.06`):** es una elección deliberada que roza la verdad oculta sin explicarla. Decide narrative-director.
- **Voces infantiles con ElevenLabs:** está por confirmar que sus condiciones lo permitan. Si no, se puede usar una voz adulta aniñada con ajuste de tono o una grabación propia.
