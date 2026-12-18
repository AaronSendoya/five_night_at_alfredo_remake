# Revisión cinematográfica: intro, noche 4 y final

**Estado:** PROPUESTA. No se ha generado nada ni se ha tocado ningún archivo del juego.
**Autor:** art-director, como director cinematográfico · **Fecha:** 2026-12-17.
**Fuentes:** `IntroCinematic.cs` (completo hasta `Inside`), `Night5Cinematic.cs`, `sp_corto_auto_0`, `sp_corto_caras_0`, `sp_corto_letrero_0`, `visual-direction.md` y `av-direction.md`.
**Límites:** se conservan el nombre y la identidad de Alfredo's, la historia, las mecánicas y la progresión. No se reemplaza la cinemática: solo se retocan capas y tiempos.
**Prioridad:** P1 rompe la inmersión o es un requisito del director; P2 mejora clara; P3 pulido.

---

## 1. Letrero de Alfredo's (escena de llegada)

**Diagnóstico:**
- Hoy el letrero son dos capas: `signLetters` (17 fotogramas de neón rosa que se encienden letra a letra) y `signFaces`, cuatro cabezas sueltas en el mismo lienzo con un halo crema difuminado.
- Las cabezas tienen otra densidad de píxel (bloques más gruesos que las letras), otro contorno y un halo suave: parecen pegatinas.
- La cabeza de Bongo, además, se parece demasiado a un personaje ajeno.

| ID | Tarea | Criterio de aceptación | Recursos nuevos | Depende de | P |
|---|---|---|---|---|---|
| LET-01 | **Conservar las letras tal cual.** `signLetters` no se toca: mismo texto, tipografía, color y secuencia de encendido. | Comparadas píxel a píxel, las letras no cambian. | — | — | P1 |
| LET-02 | **Panel promocional integrado:** una caja de luz o tablero pintado detrás o debajo de las letras, de la misma época y materiales que el letrero (marco metálico, tornillos, pintura gastada). Los cuatro se dibujan como **caricaturas promocionales propias** que interactúan con el letrero: Se usan los diseños aprobados en `character-differentiation.md`: Alfredo, con gorra plana verde y silbato, se apoya en la primera letra y saluda; Matilda, crema y con delantal de fusible, lleva una pizza humeante sobre la palabra del final; Bongo, verde salvia, toca su guitarra acústica en un extremo; Rufus, con pañuelo pirata y farol apagado, asoma por detrás del marco con un guiño. Cada uno conserva sus rasgos, colores, accesorios y personalidad. | Ningún personaje flota: todos tocan el marco o una letra, o los tapa. Hay un único contorno y una única densidad, iguales a los de las letras. No hay halos difuminados. En una prueba a ciegas, se reconoce a los cuatro. | `sp_corto_letrero_panel_0` (base sin luz), con el mismo lienzo que `signLetters` (unos 1200×350, por confirmar) para conservar `signPos`. | Referencia del director (pendiente) | P1 |
| LET-03 | **La ausencia de Fausto:** en el extremo derecho del panel, un rectángulo de pintura algo más nueva (+8-10 % de valor), con 4 agujeros de tornillo, donde hubo una quinta figura. Es la misma idea que la marca vacía del escenario. De noche no se ve casi; al amanecer del final se nota más. | No se distingue en la intro salvo buscándolo. En el exterior del final, a la luz cálida, se ve. No tiene forma de conejo. | Va incluido en `panel_0`. | LET-02 | P2 |
| LET-04 | **Luz por secciones:** el beat «cara a cara» que ya existe pasa a ser «sección a sección». Cada personaje se ilumina como tubo de caja de luz, con 1 o 2 parpadeos, en lugar de aparecer de golpe. El fallo de Rufus se conserva: su sección parpadea y se apaga. | Se encienden en el orden y con los tiempos actuales (0,32 s entre secciones). No hay brillo pintado fuera del panel. | `sp_corto_letrero_panel_luz_0..3`: 4 capas del mismo lienzo con solo los píxeles encendidos de cada sección. | LET-02 | P1 |
| LET-05 | **Neón y lluvia integrados:** goteo sobre el panel en 2 fotogramas a 6 fps; unas 6 gotas en el espacio del mundo cerca del letrero, teñidas de rosa por el `neonGlow`; un reflejo del rosa en el charco de la acera. | La lluvia cerca del letrero toma el color del neón. El reflejo se mueve con la lluvia y no queda fijo. | `sp_corto_goteo_0..1` (24×16), `sp_corto_reflejo_neon_0` (unos 160×24, alfa 0,3) | LET-02 | P2 |
| LET-06 | **Diseño de los personajes del panel:** coherente con la foto de grupo de la entrada y los sprites del juego (paleta y accesorios), en clave caricaturesca: cabezas grandes y sonrisas comerciales. No se copia ningún dibujo de referencia ni de otra franquicia. Nada que parezca genérico o hecho por IA: limpieza a mano, sin degradados ni texturas de ruido. | La revisión del director creativo lo aprueba frente a su imagen de referencia. | (boceto de concepto) | Referencia pendiente | P1 |

**Prompt (borrador, no generar):**
> Pixel art promotional lightbox panel for a 1980s family pizzeria sign, matching existing neon letters' pixel grid and outline. Four original cartoon mascots physically interacting with the sign frame: a honey-colored bear in a dark green flat cap with a whistle waving, a cream hen with a red comb and a tool apron carrying a pizza, a sage-green rabbit playing a wooden acoustic guitar, a rust-orange fox with a pirate bandana and an unlit ship lantern peeking from behind the frame. Faded paint, screws, metal frame, limited palette, no gradients, no glow halos, transparent background.

### Referencia conceptual (sustituye lo «pendiente» de LET-02 y LET-06)

**Archivo:** `design/reference/mural_heads.png` (copia de referencia fuera de `Assets/`; el original sigue en la carpeta temporal de origen). Muestra a los cuatro personajes de Five Nights at Freddy's en fila, caricaturizados, delante de un telón.

**Qué se toma, solo como concepto:**
- una fila promocional de mascotas;
- cabezas grandes;
- expresiones amables y comerciales.

**Qué está prohibido tomar:**
- el sombrero de copa y la pajarita del oso;
- el babero con letras de la gallina;
- el parche y el garfio del zorro tal como aparecen ahí;
- el pecho y la pajarita roja del conejo;
- la paleta exacta;
- el telón de fondo;
- la fila frontal en el mismo orden (oso, gallina, conejo, zorro).

**Punto de partida:** nuestros cuatro salen de **nuestros** sprites (`sp_freddy`, `sp_chica`, `sp_bonnie_*_guitarra`, `sp_foxy`) y de su papel en el juego. El panel no es una fila de retratos: cada personaje está integrado en el letrero (LET-02). El orden de lectura es otro: Bongo, Alfredo, Matilda y Rufus, el mismo en que se encienden hoy. Fausto no aparece; solo queda la huella de LET-03.

**Riesgo de originalidad (alto):** al comparar, **nuestros propios sprites y la foto de grupo de la entrada ya coinciden con la referencia** en especie, color base y accesorios:
- oso marrón con sombrero;
- gallina amarilla con babero;
- conejo violeta con guitarra roja;
- zorro rojo con parche y garfio.

La cabeza de Bongo de `sp_corto_caras` es casi idéntica a la de la referencia. Como no se pueden rediseñar los personajes, esto choca con la decisión aprobada de eliminar las referencias visibles a la franquicia. El panel solo puede apartarse en dibujo, pose y paleta. **Resuelto:** el director creativo aprobó un cambio mínimo de accesorio o color por personaje, sin rediseño (ver `historia-mejorada-character-differentiation.md`).

**Criterios de aceptación de originalidad:** comparación lado a lado con `mural_heads.png`.
- Ninguna silueta superpuesta coincide en más del 50 % de su contorno.
- Ningún accesorio aparece con la misma forma ni en la misma posición (sombrero de copa, pajarita, babero con letras, parche sobre el ojo izquierdo).
- Ninguna paleta de personaje comparte más de 2 colores clave muestreados.
- No hay telón ni fila frontal de cabezas.
- El director creativo firma la comparación.

---

## 2. Automóvil bajo la lluvia (carretera y llegada)

**Diagnóstico:**
- `sp_corto_auto` es un solo sprite (un sedán de unos 64×26, por confirmar), con las ruedas pintadas.
- En la carretera, a ×5, todo el sprite oscila (`bob`), así que las ruedas despegan del suelo.
- En la llegada, a ×7, el coche se desliza con frenada suave, sin giro de ruedas ni cabeceo.

| ID | Tarea | Criterio de aceptación | Recursos nuevos | Depende de | P |
|---|---|---|---|---|---|
| AUT-01 | **Separar la carrocería de las ruedas:** la carrocería sin ruedas y 2 ruedas como sprites hijos con posición fija en píxeles. El balanceo se aplica **solo a la carrocería**. | Las ruedas no se separan nunca de la línea del suelo. | `sp_corto_auto_carroceria_0` (mismo tamaño que el actual) | — | P1 |
| AUT-02 | **Giro sincronizado:** el ángulo de la rueda sale del recorrido acumulado, θ = x / r. El índice de fotograma es `floor(θ / 22,5°) mod 4` (tapacubos de 4 tornillos, simetría de 90°). En la carretera, x = el avance de la calle (`roadSpeed` 30 u/s más la oscilación); en la llegada, x = el desplazamiento real del coche. | Sin saltos y sin efecto estroboscópico. Al frenar, la rueda se detiene en el mismo instante que el coche. | `sp_corto_rueda_0..3` (unos 11×11, 4 fotogramas, rotación de 22,5° cada uno) | AUT-01 | P1 |
| AUT-03 | **Cambio a rueda borrosa:** para no producir estroboscopio, el giro por fotograma debe ser menor que la mitad de la simetría (45°); a 30 fps, eso es ω < 23,6 rad/s. Con r de unos 5 px, en la carretera r ≈ 0,78 u y ω ≈ 38 rad/s, así que **toda la carretera va con rueda borrosa**. En la llegada, a ×7, r ≈ 1,09 u y la velocidad inicial es de unos 37 u/s (ω ≈ 34): empieza borrosa y pasa a nítida cerca de t = 0,84 s. El cambio usa histéresis: a nítida por debajo de 20 rad/s y a borrosa por encima de 24. | En una grabación a 30 y 60 fps no aparece la rueda girando hacia atrás. | `sp_corto_rueda_borrosa_0..2` (11×11, 3 fotogramas a 12-15 fps, con una mancha asimétrica) | AUT-02 | P1 |
| AUT-04 | **Suspensión:** el balanceo pasa a saltos de píxel entero de la textura (0,156 u a ×5 y 0,219 a ×7). En los baches que ya existen (Perlin > 0,78), la carrocería baja 1 texel y recupera en 0,15 s. Al frenar, cabecea hacia delante 1 texel y rebota 0,2 s al detenerse. | No hay movimiento subpíxel. El cabeceo coincide con el sonido `brake`. | `sp_corto_auto_carroceria_1` (morro hundido) | AUT-01 | P2 |
| AUT-05 | **Contacto con el suelo:** una franja de sombra bajo el coche y una salpicadura tras la rueda trasera mientras la rueda está borrosa. | La sombra acompaña a las ruedas, no a la carrocería. La salpicadura cesa al pasar a rueda nítida. | `sp_corto_sombra_auto_0` (40×4), `sp_corto_salpicadura_0..2` (8×5) | AUT-01 | P2 |
| AUT-06 | **Lluvia sobre el coche:** chispas de gotas en el techo (2 fotogramas, en 3 puntos al azar) y una franja de reflejo del faro sobre el asfalto mojado. Nada de bloom ni de partículas densas. | Como máximo 6 elementos simultáneos y ningún degradado suave. | `sp_corto_gota_techo_0..1` (3×2), `sp_corto_reflejo_faro_0` (24×2, alfa 0,3) | — | P3 |
| AUT-07 | **Coherencia del desplazamiento:** la dirección en pantalla (hacia la derecha) se mantiene entre la carretera y la llegada (ya se cumple). Los pies del guardia no patinan en `WalkStraight` con `fps = 7` (por confirmar). | Ni el coche ni el guardia invierten su dirección entre planos. | — | — | P3 |

---

## 3. Revisión de la intro plano a plano

| ID | Plano | Hallazgo | Tarea y criterio | Recursos | P |
|---|---|---|---|---|---|
| INT-01 | Carretera | Los charcos de luz de las farolas avanzan a velocidad de calle (×1), pero los postes visibles van a ×1,9, en primer plano: hay luz sin ninguna farola que la dé. | Añadir un poste con farola en el plano de la calle, sincronizado con cada charco. *Criterio:* todo charco de luz tiene una fuente visible. | Se reutiliza `sp_corto_poste` en otra escala (por confirmar si sirve) | P1 |
| INT-02 | Carretera | El cielo está fijo. | Nubes con parallax de ×0,05 o desplazamiento del propio cielo. | — | P3 |
| INT-03 | Carretera | Ventanas de las casas siempre iguales. | Una ventana que se apaga cada 6-8 s (capa de 2 fotogramas). | `sp_corto_ventana` ya existe (por confirmar su uso) | P3 |
| INT-04 | Carretera y llegada | **El relámpago son 3 fogonazos en unos 0,4 s a pantalla completa** (más de 3 destellos por segundo). | Espaciar los fogonazos al menos 0,34 s, o dejar 2 con menor salto de luz. *Criterio:* ≤3 destellos por segundo (WCAG 2.3.1). | — | P1 |
| INT-05 | Carretera y llegada | La lluvia es una capa de UI: no la iluminan los faros, el neón ni el relámpago. | Durante el relámpago, las gotas aclaran a la vez; en el cono de los faros, unas pocas gotas del mundo cruzan iluminadas. *Criterio:* la lluvia reacciona a las fuentes principales. | Reutilizar los puntos que ya existen | P2 |
| INT-06 | Llegada | El guardia aparece (`SetActive`) junto al coche, la puerta solo suena. | Que salga por detrás del coche (orden de dibujo) o un fotograma de puerta abierta. *Criterio:* ninguna aparición de golpe. | Opcional `sp_corto_auto_puerta_0` | P2 |
| INT-07 | Llegada | El guardia escala de 7,4 a 6,3 de forma continua: los píxeles tiemblan (PA-016). | Escalonar la escala en 3 pasos o aceptarlo de forma explícita. | — | P3 |
| INT-08 | Llegada | El `SlowPush` de 9 s sobre la fachada en pixel art produce temblor. | Acercamiento con menos recorrido o en 2 o 3 pasos. *Criterio:* sin temblor perceptible a 1080p. | — | P3 |
| INT-09 | Llegada | La puerta de entrada solo suena antes del fundido. | Un fotograma con la puerta entreabierta y una franja de luz interior. | `sp_corto_puerta_entrada_0` (por confirmar tamaño) | P3 |
| INT-10 | Entrada (dentro) | Fuera llovía, pero los cristales de la entrada están quietos. | Capa de gotas en el cristal de la puerta: 3 fotogramas a 4 fps. *Criterio:* hay continuidad con la lluvia de fuera. | `sp_lluvia_cristal_0..2` (unos 64×48) | P2 |
| INT-11 | Entrada | El letrero nuevo y la foto de grupo deben coincidir. | Mismas paletas y accesorios en LET-06 y en `sp_deco_foto_grupal`. | — | P2 |
| INT-12 | Escenario | La marca vacía, prevista en `visual-direction.md`, aún no existe. | Colocarla en el recorrido del cono de la linterna, añadir motas de polvo en el haz y reutilizar `Motes()` de la noche 4. *Criterio:* hay micromovimiento en el haz. | `sp_deco_marca_vacia_0` | P1 |
| INT-13 | Arcade y oficina | Pantallas y monitores con estática pintada e inmóvil. | Capa de ruido de 3 fotogramas a 8 fps en 2 o 3 pantallas. | `sp_ruido_pantalla_0..2` (16×12) | P3 |
| INT-14 | Salida y salto | Del final o del salto se pasa al tutorial. | Al terminar o saltar: negro de 0,3 s, tutorial y después la noche 1. Ningún fotograma del juego asoma entre medias. La lógica la implementa el programador. *Criterio:* en ambos caminos, ningún fotograma intermedio. | — | P1 |
| INT-15 | Flujo de la noche 1 | Hoy el orden es tutorial → periódico → corto (`GameManager.cs:99-125`). | **Orden nuevo:** periódico → corto de inicio (completo o saltado) → tutorial (solo si no se ha visto) → panel de noche → juego. Parte cinematográfica: la salida del corto, terminado o saltado, funde a negro (0,3-0,5 s) y el tutorial entra con un fundido desde negro (0,3 s); nunca hay un corte seco. La implementación la detalla el plan técnico. *Criterios:* el tutorial nunca aparece antes ni durante el corto; al saltar el corto, el tutorial aparece igual; ningún fotograma del juego asoma entre el corto y el tutorial. | — | P1 |

---

## 4. Noche 4, final y epílogo

| ID | Corto | Tarea | Criterio | Recursos | P |
|---|---|---|---|---|---|
| N4-01 | Noche 4 | Rótulos de apertura y cierre, y la línea 0 regrabada con su subtítulo sincronizado. | El subtítulo dura lo que el clip más 0,35 s. | — | P1 |
| N4-02 | Noche 4 | Shadow Alfredo está totalmente quieto en el plano 4. | Microparpadeo de «grabación» (alfa entre 0,9 y 1, 1 vez cada unos 2 s), sin arte nuevo. | — | P2 |
| N4-03 | Noche 4 | Plano fijo de la mañana con las tablas en su sitio (opcional). | Continuidad: la puerta tapiada es igual que en el plano 4. | — | P2 |
| N4-04 | Noche 4 | Hay que comprobar los destellos rojo (0,3) y blanco (0,55). | Cada uno es un único destello: cumple. | — | P3 |
| FIN-01 | Final | La luz del amanecer solo crece de un plano al siguiente (B1 a B5). | La intensidad global nunca baja entre planos. | — | P1 |
| FIN-02 | Final | Continuidad: la linterna se apaga en B1 y sigue apagada; el gorrito está de pie; Fausto está en el mismo punto en B5 y B6. | Lista de continuidad sin fallos. | — | P1 |
| FIN-03 | Final | Exterior después de la tormenta: no llueve, pero el suelo está mojado, el letrero gotea (reutiliza LET-05) y hay charcos. | Hay continuidad con la intro. | Reutilizados | P2 |
| FIN-04 | Final | Estado del letrero: en el principal, las letras siguen encendidas y la caja de luz se apaga por el día; en el alternativo, se apaga todo. A la luz cálida se nota la pintura nueva de LET-03. | Hay dos estados distintos y comprobables. | LET-02, LET-04 | P2 |
| FIN-05 | Final | Micromovimiento: motas de polvo en el cono de sol y el polvo de la entrada flotando. | Ningún plano de más de 3 s queda totalmente quieto. | Se reutiliza `Motes()` | P2 |
| EPI-01 | Epílogo | La imagen se escala por un entero, sin zoom, y el rótulo entra a los 3 s. | Sin temblor de píxeles. | `sp_epilogo_dibujo_0` | P1 |

---

## 5. Lista de calidad cinematográfica (reutilizable)

1. Todo plano de más de 3 s tiene al menos un micromovimiento ambiental: lluvia, polvo, parpadeo o respiración.
2. Toda luz tiene una fuente visible o que se pueda deducir.
3. Nada flota: cada objeto toca el suelo, un soporte o un marco, o está tapado por algo.
4. Una sola densidad de píxel y un solo contorno por plano, sin halos difuminados.
5. Las posiciones y los balanceos van en píxeles enteros de la textura. Nada de zoom continuo largo sobre pixel art.
6. Las ruedas, los pies y los ciclos están ligados al desplazamiento real: nada patina.
7. La dirección en pantalla y el estado de los objetos se mantienen entre planos (lista de continuidad por corto).
8. Cada inicio de sonido cae en un fotograma exacto, con ±1 de margen, y el subtítulo entra con la voz.
9. ≤3 destellos por segundo, ningún destello de más del 25 % de pantalla repetido.
10. Las transiciones están justificadas: corte con acción o fundido de al menos 0,3 s. Nada de cortes a negro sin motivo.
11. La lluvia y el clima reaccionan a las luces principales y se mantienen dentro y fuera.
12. Saltar lleva al mismo estado que terminar el corto, sin fotogramas intermedios.

---

## 6. Orden recomendado

| Orden | Tareas | Motivo |
|---|---|---|
| 1 | INT-15, INT-14, INT-04, N4-01 | Flujo de la noche 1 (periódico → corto → tutorial → panel → juego) y fotosensibilidad |
| 2 | AUT-01, AUT-02, AUT-03 | Requisito del director con poco arte |
| 3 | Decisión de diferenciación (riesgo de originalidad), LET-06 con la referencia conceptual `mural_heads.png`, LET-01, LET-02, LET-04 | Requisito del director; la comparación lado a lado es condición para aprobar |
| 4 | INT-01, INT-12, FIN-01, FIN-02 | Continuidad y luz |
| 5 | AUT-04, AUT-05, LET-03, LET-05, INT-05, INT-06, INT-10, INT-11, N4-02, N4-03, FIN-03, FIN-04, FIN-05, EPI-01 | Mejoras claras |
| 6 | AUT-06, AUT-07, INT-02, INT-03, INT-07, INT-08, INT-09, INT-13, N4-04 | Pulido |

**Recursos nuevos de este documento:**
- Letrero: 1 panel y 4 capas de luz (unos 1200×350, por confirmar).
- Coche: 2 carrocerías, 4 ruedas nítidas, 3 ruedas borrosas, 3 salpicaduras, 1 sombra, 2 gotas y 1 reflejo.
- Lluvia y pantallas: 2 goteos, 1 reflejo de neón, 3 de lluvia en el cristal y 3 de ruido de pantalla.
- Opcionales: 2 (puerta del coche y puerta de entrada).
- Todo es pequeño salvo el panel. Riesgo para Android: bajo.
