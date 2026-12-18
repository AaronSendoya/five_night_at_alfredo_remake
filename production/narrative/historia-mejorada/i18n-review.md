# Revisión de preparación para la localización (i18n) de la historia mejorada

**Estado:** REVISIÓN del localization-lead. No se ha modificado ningún borrador ni archivo del juego.
**Fecha:** 2026-12-17
**Archivos revisados (una lectura cada uno; otros writers pueden haberlos cambiado después):** `dialogue-fragmentos.md`, `dialogue-textos-noche.md`, `dialogue-cinematicas.md`, `dialogue-voces.md`. Además, una búsqueda en `Assets/_Game` para saber si existe un sistema de localización.
**Decisiones de partida:** idioma base es-419. Los jumpscares se oyen en inglés con subtítulos es-419. Claves `ámbito.contexto.id` en minúsculas y con puntos. Placeholders con nombre (`{night}`). Líneas de 120 caracteres o menos. Paneles de noche de 2 renglones como máximo, de 100 caracteres o menos cada uno.

**Veredicto:** **CONCERNS**. Nada bloquea el lanzamiento en es-419. Para añadir un segundo idioma hace falta resolver lo de la sección 7 antes del congelamiento de textos.

---

## 0. Estado actual: no hay sistema de localización

- La búsqueda en `Assets/_Game` no encontró `UnityEngine.Localization`, `LocalizedString`, `StringTable` ni ninguna capa propia de i18n. Los textos se escriben como literales en los builders del editor (`EntranceBuilder`, `GameSceneBuilder`, `ScreenPanels`…) y se guardan serializados en las escenas.
- Ya hay textos fuera del código: los subtítulos de los jumpscares (`Audio/frases_<who>.txt`, que lee `GameSceneBuilder.cs:1068`) y los de las llamadas (`Audio/llamada_nocheN.srt`/`.txt`, en `GameSceneBuilder.cs:865`). Conviene llevarlos a la misma tabla o, al menos, a archivos con sufijo por locale.
- **Consecuencia:** de momento las claves de los borradores son **solo documentación**. Nada en tiempo de ejecución las busca. Hasta que exista la tabla (sección 5), ninguna comprobación automática puede garantizar que no queden cadenas sin clave.

---

## 1. Claves: convención y duplicados

**Duplicados exactos:** ninguno. Analicé por script todas las claves entre comillas invertidas de las tablas de los cuatro archivos.

| # | Claves | Problema | Propuesta |
|---|---|---|---|
| K1 | `dawn.n1`…`dawn.n6`, `victory.night`, `victory.main`, `victory.alt` | Tienen 2 segmentos. La convención pide 3: `ámbito.contexto.id`. | `dawn.n1.flavor`…`dawn.n6.flavor`; `victory.detail.night`, `victory.detail.main`, `victory.detail.alt`. Bastaría con aceptarlas como excepción, pero eso hay que escribirlo en la convención. |
| K2 | `dawn.*`, `hud.*`, `dread.*`, `victory.*` | Son ámbitos nuevos que no están en la lista de ejemplos (`frag`, `night`, `cine`, `sub`, `vo`). No es un error, pero no hay un registro de ámbitos. | Fijar una lista cerrada en la convención: `frag`, `night`, `dawn`, `hud`, `dread`, `cine`, `sub`, `vo`, `victory`, `ui`. Así se evitan ámbitos sinónimos como `hud`/`ui` o `vo`/`sub`. |
| K3 | `dread.n5.01`…`dread.n5.06` | El nombre dice «noche 5», pero según el propio archivo suenan en las noches 5 y 6. Una clave que engaña confunde al traductor y al QA. | `dread.kids.01`…`06`, o dejarlas así con una nota de contexto que diga «noches 5-6». |
| K4 | `cine.intro.sfx.count`, `cine.final.sfx.lock`, `cine.final.sfx.sixam`, `cine.final.sfx.breath` | Son **identificadores de audio**: no tienen cadena visible. Mezclarlos en el espacio de claves de texto infla la tabla y genera filas sin traducir. | Pasarlos a un manifiesto de audio, como `audio.cine.intro.count`. En la tabla de textos solo debe entrar el subtítulo opcional `cine.intro.sfx.count.cc`. |
| K5 | `dread.n5.02` y `cine.intro.sfx.count` | Son el mismo clip con dos claves. Si se subtitula, habría dos cadenas que deberían decir lo mismo. | Una sola clave de subtítulo (`*.cc`) para el clip, a la que remitan las dos. |
| K6 | `frag.f12.prompt` frente a `frag.f12a.prompt`, `frag.f12b.prompt`, `frag.f12c.prompt` | Dependen de la opción A o B de F12. Hoy existen las dos variantes. | Cuando se elija la opción, borrar las claves de la otra. |
| K7 | Prompts de F01-F10 | Se dice que «R y T conservan su prompt actual», pero **esos prompts no tienen clave**. Son literales de `EntranceBuilder` que quedan sin extraer. | Asignar `frag.f01.prompt`…`frag.f10.prompt` con el texto actual. |
| K8 | Textos en pantalla de `NightDreadFx` («TE VEO», «NO ESTÁS SOLO», «SIGO AQUÍ», «DETRÁS DE TI», «QUÉDATE») y `"Escondite (" + zoneName + ")"` (`GameSceneBuilder.cs:265`) | Fuera del encargo, pero son cadenas visibles **sin clave**. | `dread.screen.01`…`05`; `hud.hide.label` = «Escondite ({zone})», con `{zone}` también tomado de la tabla. |
| K9 | Tabla de prompts de `dialogue-fragmentos.md` §1.1 | Pone dos pares clave/texto en cada fila. Un extractor que lee columnas los asigna mal: mi propio script lo hizo, y por ejemplo le dio a `frag.f11.prompt` el texto de `frag.f18.prompt`. | Una clave por fila en la versión que se entregue a extracción. |

**Incoherencia de texto fuente (no es de claves, pero bloquea la traducción de esa línea):** en `frag.f09.l2`, la tabla §1 dice «El dorado no está como lo dejaron» y la §2 y la cabecera dicen «El dorado sigue en su lugar, esperando». Antes de congelar, hay que dejar un solo texto.

---

## 2. Formato que no sobrevive a la traducción

| # | Dónde | Problema | Propuesta |
|---|---|---|---|
| F1 | `night.n1.lore`…`night.n6.lore` | Llevan un `\n` literal dentro de la cadena. En otros idiomas, el corte entre frases cae en otro sitio y el traductor puede borrarlo, duplicarlo o dejar `\\n` escapado. | Opción a (recomendada): dos claves por panel, `night.nN.lore.l1` y `.l2`, una por renglón. El límite de 100 caracteres se mide por clave y el corte deja de depender del traductor. Opción b: una cadena sin `\n` y que el panel ajuste solo, con el riesgo de pasar de 2 renglones. Opción c: dejar el `\n` como marcado permitido y que el QA de importación compruebe que cada traducción tiene exactamente 1. |
| F2 | `cine.epilogue.main.caption` «Lunes, 11:41 p. m.» | Lleva incrustados el día de la semana y una hora de 12 h con «p. m.». de y pt-BR usan 24 h («Montag, 23:41», «Segunda, 23h41»). | Es diegético y fijo: traducirlo **entero** como cadena, con la nota «hora local de 12 o 24 h según el idioma; debe ser casi medianoche». No hay que componerlo con `{time}`. |
| F3 | Reloj del HUD, `DawnView` («5:59 → 6:00») y las notas «1:00 AM» / «6:00» | Hoy el formato de la hora lo pone el código y no la tabla. Si muestra «AM», queda en inglés en todos los idiomas. Las propuestas narrativas no lo tocan, pero el final y `vo.shadow.05` se apoyan en «las seis». | El programador debe formatear la hora con un patrón tomado de la tabla, por ejemplo `ui.clock.format` = `{h}:{mm} AM`, con variante de 24 h. No hace falta para es-419. |
| F4 | Mayúsculas dentro del texto: «CANCELADO», «NO ME DEJES AQUÍ», «ALFREDO 1987», «REVISADO», «BIENVENIDOS A LA FIESTA DE...» | Están **en la cadena** y no las aplica el código, así que traducen bien. | Nota de contexto: «mayúsculas = rótulo o letra impresa; mantenerlas». Prohibir `ToUpper()` en el código para textos visibles: se equivoca con «ß» del alemán y con «i/İ» del turco. No pude comprobar si los textos de `NightDreadFx` se pasan a mayúsculas por código. |
| F5 | Comillas «» en `frag.*` (F02, F03, F10-F13, F15, F17, F20-F24) | Las comillas angulares son propias del es-419 editorial. en usa “ ”, de „ “ y pt-BR “ ”. Hay comillas anidadas con signos de apertura en F13 y F15: «¡…!». | Guía de estilo por idioma: el traductor sustituye las comillas, no las copia. Comprobar que la fuente tiene «», ¡, ¿ y „. |
| F6 | `victory.night`, `victory.main`, `victory.alt` con `{night}` | Está bien: placeholder con nombre y sin concatenar. `victory.alt` y `victory.night` tienen hoy el mismo texto. | Mantener las dos claves separadas, porque un idioma puede querer distinguirlas. `{night}` es un entero sin formato de número; no necesita plural. |
| F7 | Ordinales escritos («Primera noche», «Cuarta noche», «Sexta noche») y conteos («Uno... dos... tres...») | Están bien porque son frases completas y no se componen. | Ninguna. |
| F8 | Columna «Inglés (literal)» de `sub.*`, con mayúsculas de énfasis («OVER», «NEVER») | Es el guion del audio. Si se añade el locale `en`, el subtítulo en inglés sale de aquí. | Decidir si el subtítulo `en` conserva las mayúsculas de énfasis o las normaliza, y aplicarlo a los 20. |
| F9 | Puntos suspensivos «...» | Hay tres puntos sueltos en todos los textos. Es coherente. | Mantener «...» y no mezclarlo con «…», porque la longitud cambia. |

---

## 3. Margen de longitud (+30 %: en de vuelta, pt-BR, de)

Calculé la longitud estimada como la longitud es-419 × 1,3. El alemán puede pasar del 30 % en frases cortas y el inglés suele quedar por debajo.

### 3.1 Líneas que pasarían de 120 caracteres

| Clave | es-419 | Estimado | Propuesta |
|---|---|---|---|
| `frag.f03.l2` | 110 | ~143 | Partir en `l2`/`l3`: «…de la mano.» / «Alguien lo tapó con cinta negra, más nueva que el dibujo.» |
| `frag.f17.l1` | 105 | ~137 | Partir: la etiqueta, en una línea propia. |
| `frag.f25.l2` | 106 | ~138 | Partir después de «entre los dedos.». |
| `frag.f12b.l1` | 102 | ~133 | Partir: membrete / cita. |
| `frag.f18.l1` | 102 | ~133 | Partir después de «media partida.». |
| `dawn.n1` | 101 | ~131 | Recortar, o permitir 2 renglones en `DawnView`. |
| `frag.f06.l2` | 100 | ~130 | Partir: «La otra mitad no está.» queda como línea propia. |
| `frag.f21.l1` | 99 | ~129 | Partir: encabezado / cita. |
| `frag.f12a.l1` | 98 | ~127 | Partir: nota / tachado. |
| `frag.f06.l1` | 95 | ~124 | Vigilar. |
| `frag.f25.l1` | 93 | ~121 | Vigilar. |
| En el límite (~118-120): `frag.f14.l1` (92), `frag.f09.l2` (91), `frag.f15.l1` (91), `frag.f02.l2` (89), `frag.f13.l1` (87) | | | No hace falta tocarlas. Se comprueban con pseudolocalización. |

**Alternativa a partir líneas:** fijar el límite **por idioma** (es-419 ≤ 92, con lo que la traducción queda en ≤ 120) y no partir en el idioma base. Partir aumenta el número de toques en `InspectableNote` y cambia en qué momento cuenta la estrella (★), así que hay que hablarlo con narrative-director y game-designer antes de decidir.

### 3.2 Paneles de noche (2 renglones ≤ 100)

| Clave | Renglones es-419 | Estimado | Estado |
|---|---|---|---|
| `night.n1.lore` | 74 / **90** | 96 / **~117** | El renglón 2 se pasa. |
| `night.n4.lore` | **82** / 77 | **~107** / 100 | El renglón 1 se pasa y el 2 queda en el límite. |
| `night.n5.lore` | 53 / **78** | 69 / **~101** | El renglón 2 queda en el límite y se pasa. |
| `night.n6.lore` | 76 / 44 | 99 / 57 | En el límite. |
| `night.n2.lore`, `night.n3.lore` | ≤ 55 | ≤ 72 | Bien. |

**Tiempo de lectura:** el panel más largo (165 caracteres) necesita unos 11 s a 15 car./s. Con un 30 % más son unos 14 s, así que `introSeconds` tiene que ser configurable por idioma o depender de la longitud.

### 3.3 Otros
- `victory.main`: 75 caracteres mostrados, unos 98 estimados. En el «Detalle» de `DawnView` (1100 px), el Best Fit ya baja a unos 34 px en es-419; en alemán bajaría más. Hay que comprobarlo en el dispositivo.
- `vo.shadow.04` y `vo.shadow.05`: 75 y 70 caracteres, unos 98 estimados. Están dentro del límite, pero el subtítulo va con una imagen de 0,9 s: el **tiempo en pantalla** del texto lo tiene que marcar la longitud y no el clip.
- Los `sub.*` (19-46 caracteres) y los `hud.*` (32-49) no tienen riesgo.

---

## 4. Supuestos culturales

| Tema | Dónde | ¿Variante por región? | Nota para el traductor |
|---|---|---|---|
| Cumpleaños en una pizzería con animatrónicos, gorritos de cono, pastel con velas y huellas de manos | F04, F07, F09, `cine.intro.l3`, final F3 | **No.** Se entiende en América y en Europa. | «Gorrito» es el gorro de cono de cartón. Traducirlo por el objeto (en party hat, pt-BR chapéu de festa, de Partyhütchen) y no por la palabra. |
| Juego de escondidas: contar con la cara contra la pared, «¿Ya?», «Todavía no...», «No se vale espiar», «¡Ya voy!», contar hasta diez | `dread.n5.*`, `vo.shadow.02` y `.03`, F13-F15, F24, `cine.final.alt.l2` «Te encontré» | **No hay variante regional, pero sí adaptación.** Cada idioma tiene sus fórmulas fijas, que deben usarse en lugar de una traducción literal: en «Ready or not, here I come!», «No peeking!», «Found you»; pt-BR «Lá vou eu!», «Não vale espiar!», «Achei você»; de «Ich komme!», «Nicht gucken!», «Gefunden». | **Crítico para la trama:** «Te encontré» tiene que ser la fórmula de cierre del juego en cada idioma. Debe ir en el glosario y coincidir con F13 («cuenta hasta diez»), F15 y `vo.shadow.03`. |
| Conteo que se corta en «cinco» y en «nueve», sin llegar a «diez» | `dread.n5.01`, `.02`, `cine.intro.sfx.count` | No | Es un número sin rima. Si el idioma cuenta hasta otra cifra (veinte, cien), **se mantiene diez**: F13 lo fija y el corte en «nueve» es parte de la trama. |
| «Ahoy», «grumete» y el registro pirata de Rufus | `sub.rufus.01`, `.02` | No | «Ahoy» se mantiene (de «Ahoi»). Para «grumete» se usa el equivalente pirata (de «Landratte», pt-BR «grumete», en «matey»). |
| Onomatopeyas «Shhh» | `sub.alfredo.01`, `sub.bongo.02` | No | Usar la grafía local (de «Pssst», pt-BR «Shhh»). |
| «Los papás pasan por ustedes a las seis» | `vo.shadow.05` | No | Debe decir «las seis», con la hora en palabras, para que coincida con la regla de las 6:00. Usar el tratamiento plural infantil («ustedes») propio de cada idioma. |
| «No se vale» y léxico es-419 (pastel, crayones, ducto, afiches, tickets, fichas) | varios | Solo afecta a una posible variante es-ES, que no está prevista. | Si algún día se añade es-ES, hará falta una revisión léxica completa, no solo de fórmulas. |
| Nombres propios: Alfredo, Matilda, Bongo, Rufus, Fausto, Shadow Alfredo, «ALFREDO'S PIZZERÍA», «1987» | todo | No | **No se traducen.** El letrero va dibujado en el sprite y no hace falta localizarlo. Deben entrar en el glosario como «no traducir». |
| Idioma del audio | voz del guardia (es), Shadow (es), niños (es), jumpscares (en) | — | En un locale que no sea español, el audio seguirá en español. Hay que decidir si eso se acepta y se subtitula, o si hace falta doblaje. Los susurros `dread.*` hoy **no tienen subtítulo**: para quien no hable español no tendrían contenido. Ver sección 7. |

No encontré nada que exija una variante de contenido por región: ni gestos, ni símbolos religiosos, ni colores con otro significado. El tema de un niño desaparecido puede influir en la **clasificación de edad**, que depende de la tienda y no de la traducción.

---

## 5. Recomendación mínima de arquitectura (sin implementarla)

**Restricción del proyecto:** los builders del editor escriben el texto en campos serializados. Cualquier opción supone que el builder guarde **claves** y que el componente las resuelva en ejecución.

| Opción | Qué es | A favor | En contra |
|---|---|---|---|
| **A. Tabla propia, CSV o JSON en `Resources/`** (recomendada mientras solo haya es-419) | Un `TextAsset` por área (`frag`, `night`, `cine`, `sub`, `vo`, `ui`). Columnas: `key, context, max_chars, es-419, en, pt-BR, de`. Un servicio estático `Loc.Get(key, args)` con la cadena de respaldo `locale → es-419` y placeholders con nombre (`{night}`). | No añade dependencias. Es poco código para `ui-programmer` o `tools-programmer`. En Android se lee con `Resources.Load<TextAsset>`, sin los problemas de leer de `StreamingAssets`. Las columnas imitan la exportación CSV de Unity Localization, así que migrar después es sencillo. | Hay que escribir a mano el respaldo, la recarga en caliente y los plurales. Hoy ninguna cadena necesita plurales. |
| B. Paquete Unity Localization (`com.unity.localization`) | String Tables, Smart Strings, selector de locale, Asset Tables para audio por idioma e importación y exportación de CSV y XLIFF. | Es el estándar. Resuelve el audio por idioma (K4 y la sección 7) y los plurales de CLDR. | Es una dependencia más, aumenta algo el tamaño del build, obliga a rehacer los builders para que creen `LocalizeStringEvent` y tiene una curva de aprendizaje. Para un solo idioma es más de lo necesario. |
| C. Seguir con literales y clave solo en los documentos | El estado actual. | No cuesta nada. | Cada idioma nuevo obliga a tocar el código. No se puede automatizar la búsqueda de cadenas sin clave. |

**Recomiendo A ahora y pasar a B cuando producer confirme un segundo idioma con doblaje.** En cualquier caso:

- **Nunca mostrar la clave en pantalla.** Si falta una traducción, se muestra la cadena es-419 y se registra un aviso en el log.
- Llevar `frases_*.txt` y `.srt` a la tabla, o a archivos con sufijo de locale (`frases_rufus.es-419.txt`).
- Hacer una pasada de **pseudolocalización** (+35 % y caracteres acentuados) sobre paneles, notas y `DawnView` antes del congelamiento.
- Comprobar en el build de Android que la fuente cubre «», ¡, ¿, ñ, acentos, „ “ y ß, y en su caso ã, õ y ç.

Lo implementan `tools-programmer` y `ui-programmer`. Yo no escribo código.

---

## 6. Tabla de problemas

| ID | Clave(s) | Gravedad | Propuesta | Responsable |
|---|---|---|---|---|
| P1 | todas | **Alta** | No hay sistema de localización: las claves no se usan en ejecución. Adoptar la opción A de la sección 5. | producer (decide), tools-programmer y ui-programmer |
| P2 | `frag.f09.l2` | **Alta** | El texto fuente no coincide entre §1 y §2 de `dialogue-fragmentos.md`. Hay que dejar uno solo antes de congelar. | writer y narrative-director |
| P3 | `frag.f01.prompt`…`frag.f10.prompt`, textos de `NightDreadFx`, `hud.hide.label` | **Alta** | Son cadenas visibles sin clave. Hay que asignarles clave. | writer y tools-programmer |
| P4 | `night.n1.lore`, `night.n4.lore`, `night.n5.lore` | Media | Con un 30 % más pasan de 100 caracteres por renglón. Partirlos en claves `.l1`/`.l2` (F1a) y fijar un tope es-419 de ~77 por renglón. Revisar `introSeconds`. | writer y ui-programmer |
| P5 | `frag.f03.l2`, `f06.l1`, `f06.l2`, `f12a.l1`, `f12b.l1`, `f17.l1`, `f18.l1`, `f21.l1`, `f25.l1`, `f25.l2`, `dawn.n1` | Media | Con un 30 % más pasan de 120 caracteres. Partir las líneas o fijar el tope es-419 en ≤ 92. | narrative-director y game-designer (por la ★), writer |
| P6 | `\n` en `night.*` | Media | Separador frágil. Usar claves por renglón o una comprobación automática al importar. | tools-programmer |
| P7 | `cine.epilogue.main.caption` y reloj del HUD y de `DawnView` | Media | Hora y AM/PM incrustadas. Traducir la cadena entera y sacar el formato del reloj a la tabla. | ui-programmer |
| P8 | `dread.n5.*`, `cine.intro.sfx.count` | Media | Las voces infantiles en español no tienen subtítulo. En otro idioma, su contenido se pierde. | producer (política de audio), writer |
| P9 | `cine.final.alt.l2`, `dread.n5.03`…`06`, `vo.shadow.02` y `.03`, F13 | Media | Fórmulas del juego de escondidas: deben adaptarse a cada idioma y no traducirse literalmente. Añadirlas al glosario. | localization-lead |
| P10 | `dawn.*`, `victory.*` | Baja | Tienen 2 segmentos y no 3. Renombrarlas o documentar la excepción. | writer |
| P11 | `dread.n5.*` | Baja | El nombre engaña: suenan en las noches 5 y 6. Renombrar o añadir una nota de contexto. | writer |
| P12 | `cine.*.sfx.*` | Baja | Son identificadores de audio dentro de las claves de texto. Pasarlos a `audio.*`. | tools-programmer |
| P13 | `dread.n5.02` / `cine.intro.sfx.count` | Baja | Un solo clip con dos claves. Usar una única clave `.cc`. | writer |
| P14 | `frag.f12.prompt` / `frag.f12a`-`c.prompt` | Baja | Al elegir la opción A o B, borrar las claves de la otra. | level-designer y writer |
| P15 | Tabla de prompts §1.1 | Baja | Dos claves por fila rompen la extracción. Poner una clave por fila. | writer |
| P16 | Comillas «» y «...» | Baja | Guía de estilo por idioma y comprobación de glifos en la fuente. | localization-lead y ui-programmer |
| P17 | `sub.*`, columna en inglés | Baja | Decidir si el subtítulo `en` conserva las mayúsculas de énfasis. | localization-lead |

**Fuera de i18n, para quien corresponda:** `GameSceneBuilder.cs:487` carga solo `voz_shadow_1`…`4` (`i < 4`), y `vo.shadow.05` es un clip nuevo. El programador tendrá que ampliar el bucle.

---

## 7. Preguntas que solo puede responder el usuario o producer

1. ¿Qué idiomas además de es-419 están previstos, y cuándo? Mientras no haya respuesta, P4-P9 pueden esperar al congelamiento.
2. Política de audio en idiomas que no sean el español: ¿voz en español con subtítulos (y entonces `dread.*` necesitan subtítulo), o doblaje (y entonces la opción B de la sección 5)?
3. Longitud: ¿se parten las líneas largas de `frag.*` (más toques por objeto) o se fija un tope menor en es-419?
