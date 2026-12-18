# Integración en el nivel: fragmentos, ritmo, disparadores y ruta del final

**Estado:** PROPUESTA del level-designer (fase 3, planificación). No se ha modificado ningún archivo del juego.
**Fecha:** 2026-12-17
**Fuentes:** `dialogue/fragmentos.md` (§1, §3 y §6), `lore-pizzeria.md` (§4, fichas de sala), `dialogue/textos-noche.md` (§3 y §4, HUD y susurros), `dialogue/cinematicas.md` (§3.1, final), `Assets/_Game/Data/map.json` (zonas) y `Assets/_Game/Editor/EntranceBuilder.cs` (convención de posiciones).
**Fuera de alcance:** el mapa, las salas, las puertas, la iluminación, la IA y las mecánicas no cambian. Solo se proponen posiciones de `InspectableNote` y el uso de eventos que ya existen.

---

## 0. Convenciones

- **Posición (px, py):** se usa la misma convención que `EntranceBuilder`, es decir, coordenadas locales del sprite de la zona. Mundo = `GameUnits.FromGm(z.x + px·z.sx, z.y + py·z.sy)`. En la Entrada, py ≈ 700 corresponde a la pared superior y py ≈ 1300, al suelo. Las posiciones nuevas (F11-F25) son aproximadas y **hay que comprobarlas contra cada sprite** (art-director y gameplay-programmer).
- **Reglas de colocación:** a ≥3 u de cualquier puerta o escondite y nunca en una celda de paso obligado. Los objetos ★ van en paredes laterales, no en el centro de la sala. Los radios se mantienen entre 2,4 y 3,4, como en la Entrada.
- **Visibilidad:** L = con la luz de la sala · Li = con linterna · A = en apagón. Lo que no se pudo verificar en el código figura como *(p.c.)*, por confirmar.
- **Riesgo:** B = bajo · M = medio · A = alto. Indica si obliga a exponerse a un animatrónico.
- **Zonas (map.json):** la columna oeste es Oficina → Arcade → Escenario → Cocina → Despensa → Entrada. La columna este es Comedor → Mantenimiento → Almacén → Cuarto secreto → Sala clausurada. La Despensa y la Sala clausurada están en la misma fila, lo que coincide con «colinda» en el lore.

---

## 1. Colocación por sala

| ID | ★ | Sala | Objeto | px, py / radio | L / Li / A | Riesgo | Noche |
|---|---|---|---|---|---|---|---|
| F01 | | Entrada | Puerta WELCOME (existente) | 510, 700 / 3,4 | sí / sí / sí (luz de luna) | B | 1 |
| F02 | ★ | Entrada | Foto del grupo (existente) | 1480, 770 / 3,4 | sí / sí / Li | B | 1 |
| F03 | ★ | Entrada | Dibujos de los niños (existente) | 1050, 700 / 3,2 | sí / sí / Li | B | 1 |
| F04 | | Entrada | Huellas de manos (existente) | 2200, 700 / 3,2 | sí / sí / Li | B | 1 |
| F05 | | Entrada | Máquina de chicles (existente) | 1760, 790 / 2,8 | sí / sí / Li | B | 1 |
| F06 | ★ | Entrada | Caja registradora (existente) | 380, 945 / 3,0 | sí / sí / parcial (luna) | B | 1 |
| F07 | | Entrada | Globo desinflado (existente) | 1945, 715 / 2,4 | sí / sí / Li | B | 1-2 |
| F08 | | Entrada | Retratos (existente) | 2540, 700 / 3,0 | sí / sí / Li | B | 1-2 |
| F09 | | Entrada | Mesa de cumpleaños (existente) | 1635, 1300 / 3,0 | sí / sí / Li | B | 1 |
| F10 | ★ | Entrada | Juego de monedas (existente) | 2175, 1300 / 2,8 | sí / sí / Li | B | 1 |
| F11 | ★ | Oficina | Foto enmarcada de 1987 (la que el código raya desde la N5) | 1800, 650 / 3,2 *(p.c.)* | sí / sí / Li | B | 1 |
| F12 | ★ | Oficina | Tablero de notas, opción A (un objeto, 3 líneas) | 1100, 650 / 3,2 *(p.c.)* | sí / sí / Li | B | 1-3 |
| F13 | | Oficina | Peluche de Alfredo sobre el escritorio (sonido `nariz_peluche`) | 760, 1250 / 2,6 *(p.c.)* | sí / sí / Li | B | 1 (tutorial) |
| F14 | ★ | Comedor | Dibujo clavado en la pared, junto a las mesas | 1500, 700 / 3,0 | sí / sí / Li | M | 2 |
| F15 | ★ | Escenario | Lista de canciones en el lateral, fuera de la tarima | 2300, 1100 / 3,0 | sí / sí / Li | M | 2 |
| F16 | | Escenario | Estrellas del telón | 1400, 600 / 3,2 | sí / sí / Li | M | 2 |
| F17 | | Arcade | Peluche de Bongo en la vitrina de premios (`nariz_peluche_b`) | 600, 800 / 2,8 | sí / sí / Li | M | 2-3 |
| F18 | | Arcade | Marcador y tira de tickets | 1800, 750 / 3,0 | sí / sí / Li | M | 2-3 |
| F19 | | Almacén | Cajas de peluches | 1500, 900 / 3,0 | sí / sí / Li | M | 3 |
| F20 | ★ | Cuarto secreto | Orden de mantenimiento | 2000, 750 / 3,0 | oscuro / Li / Li | A | 4 |
| F21 | ★ | Cuarto secreto | Circular interna (arrugada) | 900, 750 / 3,0 | oscuro / Li / Li | A | 4 |
| F22 | | Cocina | Comandas en el gancho | 1400, 700 / 3,0 | sí / sí / Li | M | 3 |
| F23 | ★ | Despensa | Etiqueta en un estante vacío, en la **mitad oeste**, lejos del muro de la Sala clausurada | 1000, 750 / 3,0 | sí / sí / Li | M (A desde la N5) | 3 |
| F24 | | Sala clausurada | Pancarta arrancada | 1400, 650 / 3,2 | oscuro / Li / Li | A | 5 |
| F25 | ★ | Sala clausurada | Dibujo en el suelo, bajo la bombilla que se mece | 1400, 1150 / 3,0 | bombilla / sí / Li | A | 5-6 |

**Notas de colocación**
- **Entrada (10 objetos):** no se mueve nada. Los radios de Chicles (1760, 790), Globo (1945, 715) y Huellas (2200, 700) quedan cerca. En Android hay que comprobar que no se solapen al tocar *(p.c.: conversión de px a unidades)*.
- **F12, opción A (recomendada):** un solo objeto evita tres radios pegados en una pantalla táctil. El ★ cuenta al ver la 3.ª línea, el «Perdón».
- **F13:** es el objeto ideal para el tutorial de inspección. Está en la Oficina, no es ★, no es peligroso y tiene la línea `l1`, corta. Se oculta en la N6 (`DecorVariant`) y eso es aceptable.
- **Cuarto secreto:** F20 y F21 van en extremos opuestos, lejos de la posición de Shadow y de la puerta de entrada. Así, al cruzar la puerta, pasan ≥3 s antes de poder inspeccionar y el HUD `hud.n4.02` no se pisa con el texto del fragmento (ver R3).
- **Mantenimiento:** se queda sin fragmentos a propósito. Es la sala funcional de los fusibles y no debe competir con ellos.

---

## 2. Ritmo por noche

**Orden de la noche 1 (aprobado por el director creativo, 2026-12-17):** periódico → corto de inicio (`IntroCinematic`, omitible) → **tutorial** (en la Oficina, enseña a inspeccionar con F13; solo si no se ha visto) → panel NightLore N1 → juego. Si el jugador omite la intro, el tutorial sale igual.

Los NightLore son los de `dialogue/textos-noche.md` §1. Este documento no los modifica; los retoques (T) de N1, N4 y N5 son del writer.

| Noche | NightLore (resumen) | Marca | Salas hacia las que guía |
|---|---|---|---|
| 1 | «Todo huele como en los cumpleaños a los que venías de niño» y el teléfono de la oficina | T | Entrada (fiesta) y Oficina (teléfono, tablero F12) |
| 2 | «Cuida los fusibles: a oscuras, la pizzería es de ellos» | R | Mantenimiento (fusibles, sin fragmentos); exploración breve del Escenario, el Comedor y el Arcade |
| 3 | «Alguien abrió el panel eléctrico durante el día» | R | Mantenimiento; ventana para la Cocina, la Despensa y el Almacén |
| 4 | «Alguien volvió a clavar las tablas del fondo… algo en el cuarto secreto ya sabe que estás aquí» | T | Cuarto secreto (F20 y F21), reforzado por `hud.n4.02` |
| 5 | «Fausto… ya no está encerrado… No repitas tus pasos» | T | Sala clausurada, solo como riesgo opcional |
| 6 | «Un solo fusible… nadie lo va a notar» | R | Mantenimiento; ninguna exploración nueva |

La guía hacia las salas sale de estos textos, de los HUD, de los cortos y de la colocación. El ritmo no cambia.

| Noche | Amenaza principal | Salas que se sugieren | Fragmentos razonables | ★ acumulados (jugador curioso) |
|---|---|---|---|---|
| 1 | Baja *(p.c.: qué animatrónicos están activos)*. La intro termina en la Oficina y sigue el tutorial (F13). | Oficina y Entrada | 6-12 (la Entrada está concentrada a propósito) | 4-6 |
| 2 | Alfredo te busca donde estés; los fusibles importan | Escenario, Comedor y Arcade | 3-4 | 6-8 |
| 3 | La misma, más presión de recursos | Cocina, Despensa (F23 antes de que salga Fausto) y Almacén; la 3.ª línea de F12 | 3-4 | 8-9 |
| 4 | Sin teléfono; tablas recién clavadas | Cuarto secreto (lo sugieren `hud.n4.02` y el corto de inicio) | 2 | 9-10 |
| 5 | Fausto suelto desde `faustoFromHour`; aprende tus rutas | Sala clausurada (F24 y F25), solo si el jugador arriesga | 0-2 | 10-11 |
| 6 | Un solo fusible | Recuperar lo pendiente; no se espera nada nuevo | 0-1 | — |

**Principio:** la curva de descubrimiento baja mientras sube la amenaza. El 80 % de los ★ se consigue en las noches 1-3, cuando un desvío cuesta poco. Las noches 5 y 6 solo dan premios opcionales de alto riesgo. Como los fragmentos persisten al morir, explorar nunca castiga dos veces: el jugador pierde una vida, no el progreso narrativo.

---

## 3. Disparadores (todos con eventos existentes)

| Disparador | Evento existente | Noche | Frecuencia | Función de nivel |
|---|---|---|---|---|
| Corto de inicio (`IntroCinematic`) | Inicio de la N1 | 1 | Una vez, omitible | Deja al jugador en la Oficina, junto a F11, F12 y F13 |
| Tutorial | Tras la intro de la N1 y antes de su NightLore (también si se omite la intro) | 1 | Una vez | Enseña a inspeccionar con F13, en la Oficina |
| Corto de la noche 4 (`Night5Cinematic`) | Inicio de la N4 | 4 | Una vez, omitible | Señala el Cuarto secreto (Shadow) y la marca vacía del Escenario |
| `hud.n4.01` | Primer paso a `Playing`, +2 s | 4 | 1 por noche | Ambiente |
| `hud.n4.02` | `PlayerController.Warped` hacia «Cuarto secreto» *(p.c.: que se dispare al cruzar puertas)* | 4 | 1 por noche | Confirma al jugador que llegó a la sala de F20 y F21 |
| `hud.n5.01` | Primer paso a `Playing`, +2 s | 5 | 1 por noche | Abre la Sala clausurada en la cabeza del jugador |
| `hud.n5.02` | `NightClock.HourChanged` = `faustoFromHour` | 5 | 1 por noche | Aviso: a partir de aquí, F23, F24 y F25 son de riesgo alto |
| Susurros `dread.n5.*` y `n6.*` | Temporizador de `NightDreadFx` | 5-6 | Según el componente | Solo audio; no guían hacia ningún objeto |
| Corto final | `OnSixAM` → cheque → final | 6 | Una vez, omitible | Bifurca con `Fragments.CoreCount() >= 8` |
| Fragmento | `InspectableNote` (cuenta al mostrar la **última** línea) | todas | Por objeto | — |

No se añade ningún disparador de mecánica nuevo. Las únicas lógicas añadidas son las comprobaciones de noche y de «una vez por noche» que ya pide `dialogue/textos-noche.md`.

---

## 4. Ruta del corto final por el mapa real

Las coordenadas `Gm` salen de los cortos actuales, del cálculo de `EntranceBuilder` o son propuestas *(p.c.)*. Entre salas hay cortes a negro, así que no hace falta recorrer el Arcade, la Cocina ni la Despensa.

| Beat | Sala | Recorrido del guardia (Gm) | Punto de cámara | Nota |
|---|---|---|---|---|
| F1 | Oficina | Escritorio (656, 1376) → salida (944, 470) | Fija en el centro de la oficina y, al girarse el guardia, paneo corto hacia la salida | Las puertas que estén cerradas se abren y la luz pasa a la de `DawnView` |
| F2 | Escenario | Entra por el lateral → (1400, 4150) → sale por el lateral opuesto | Plano general de la tarima con los cuatro de frente; el guardia se para 1,5 s ante la marca vacía | Los animatrónicos se colocan por cinemática, no por la IA *(p.c.: posición de la marca A2)* |
| F3 | Entrada | Aparece en ≈(2400, 9650) → pasa junto a la mesa (≈1685, 9716) → (≈700, 9300) | Travelling lateral que sigue al guardia; la mesa y el gorrito quedan en primer término | Mesa: px 1635, py 1300 → Gm (-64 + 1635·1,0698, 8416 + 1300) |
| F4 | Entrada | Se detiene bajo la puerta, en ≈(482, 9175) | Detalle de la caja en ≈(342, 9361) y regreso al plano de la puerta | Puerta: px 510, py 700 → Gm ≈(482, 9116); la luz de luna, en (482, 9136) |
| F5 | Entrada | Quieto | Plano medio; Fausto, de pie en ≈(630, 9150), a la derecha de la puerta y dentro de la franja de luz | Lado derecho para no tapar la caja (que queda a la izquierda, px 380) |
| F6-F7 | Entrada | Rama principal: sale por la puerta · Rama alternativa: un paso hacia Fausto | La cámara se queda dentro de la sala | Se respeta el guion de `dialogue/cinematicas.md` §3.2 y §3.3 |

---

## 5. Accesibilidad de los 12 ★

| Grupo | ★ | Accesible desde | Exposición |
|---|---|---|---|
| Entrada | F02, F03, F06, F10 | N1 | Baja (2 toques cada uno, por la regla de la última línea) |
| Oficina | F11, F12 | N1 | Baja (F12 necesita 3 toques) |
| Comedor y Escenario | F14, F15 | N1-2 | Media |
| Despensa | F23 | N1 *(p.c.)*; mejor en N3 | Media; alta desde la N5 |
| Cuarto secreto | F20, F21 | N4 como mínimo *(p.c.: si es transitable antes)* | Alta (oscuridad y Shadow) |
| Sala clausurada | F25 | N5 | Muy alta (Fausto) |

- **Sin la Sala clausurada** hay 11 ★ disponibles. **Sin la Sala clausurada ni el Cuarto secreto** quedan 9 ★ (Entrada 4, Oficina 2, F14, F15, F23). El umbral de 8 se alcanza sin pisar las dos salas peligrosas y con margen de un fallo.
- **★ de mayor riesgo:** F25 (la guarida de Fausto y la bisagra de los átomos B, C y E), F20 y F21 (en la sala más oscura, con un 2 % menos de luz sin electricidad) y F23 a partir de la N5, por su cercanía a la Sala clausurada.
- **★ fáciles de perder sin riesgo:** F12 (al primer toque solo se ve la nota amarilla) y F02, F03, F06 y F10 (el átomo está en `l2`).

---

## 6. Riesgos

1. **R1 · Toques incompletos:** como el ★ cuenta en la última línea, un jugador puede creer que «ya vio» F12 o F02, F03, F06 y F10. Mitigación de nivel: separar los objetos ★ de la Entrada lo bastante para que el radio no se active con objetos vecinos. Si hace falta una señal visual de «hay más», la decide el game-designer.
2. **R2 · Saturación en la N1:** la intro, el tutorial y 10 objetos en la Entrada pueden distraer de la supervivencia. Se acepta si la amenaza de la N1 es baja *(p.c.)*.
3. **R3 · Choque en el HUD:** los fragmentos y los mensajes de evento comparten `HudMessages`. El caso crítico es `hud.n4.02` al entrar en el Cuarto secreto. Se mitiga con la distancia de F20 y F21 a la puerta (≥3 s de recorrido).
4. **R4 · Legibilidad en el Cuarto secreto:** con un 2 % menos de luz, F20 y F21 dependen de la linterna. Hay que comprobar que el icono de interacción se vea sin luz *(p.c. en `InspectableNote`)*.
5. **R5 · Solapamiento táctil** en la Entrada (Chicles, Globo y Huellas).
6. **R6 · Persistencia y muerte voluntaria:** como el progreso no se pierde, el jugador puede «morir a propósito» para conseguir F25. Es aceptable, porque cuesta una de las tres vidas.
7. **R7 · Variantes de decorado:** F13 y la estrella de F16 desaparecen en la N6, y el gorrito de F09 cambia en la N5 (C2). Ninguno es ★, pero el texto de F09 `l2` debe ser válido en los dos estados.
8. **R8 · Posiciones sin validar:** F11-F25 dependen de decorado del sprite que no se ha visto (C4 del writer). Si un objeto no existe en el sprite, hace falta un sprite de prop nuevo, que es una tarea de arte y no de este documento.

## 7. Preguntas abiertas

1. **¿Opción A o B para F12?** Recomiendo la A (un objeto con tres líneas).
2. **¿El Cuarto secreto se puede recorrer a pie antes de la N4,** o solo verlo por cámara? Esto decide si F20 y F21 se pueden conseguir antes.
3. **¿Qué animatrónicos están activos en la N1?** De eso depende si 6-12 fragmentos en la N1 es razonable o hay que bajar el objetivo a 4-6.
