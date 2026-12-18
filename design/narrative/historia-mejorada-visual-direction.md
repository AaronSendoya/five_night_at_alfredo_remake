# Dirección visual: historia mejorada

**Estado:** PROPUESTA (fase 2). No se ha generado arte ni modificado ningún archivo del juego.
**Autor:** art-director · **Fecha:** 2026-12-17 · **Base:** `brief.md` aprobado con cambios.
**Fuentes revisadas:** sprites de `Art/Characters` y `Art/Props/sp_deco_*`, fondos de Entrada, Escenario, Oficina, Comedor, Cuarto secreto y Sala clausurada, `IntroCinematic.cs`, `Night5Cinematic.cs`, `CinematicBase.cs`, `LightingController.cs`, `DecorVariant.cs` y `AUDITORIA_UNIFICACION_PIXEL_ART.md`.
Lo marcado como «por confirmar» no se pudo verificar en esta pasada.

---

## 1. Guía de estilo aplicable

1. **Densidad:** todo activo nuevo de mundo se dibuja como pixel art real, a la densidad de personajes y `sp_deco_*`, no a la de los fondos. Importación PPU 32, Point, sin mipmaps, RGBA32 sin compresión, como el resto de `Art/Props`. Usa la misma escala de Transform que los `sp_deco_*` vecinos (por confirmar en `map.json`). No se crea ningún valor de escala nuevo. Así el activo sirve con la alternativa A o C de la auditoría (PA-001).
2. **Escalas de referencia:** el jugador mide 32×52 (×4,3), los animatrónicos unos 48×49 (×4,9; Fausto, 48×49) y Shadow 32×32 (×7,6). Un fotograma nuevo de un personaje conserva el alto del lienzo de su familia y el mismo pivote (abajo al centro).
3. **Paleta:** de 2 a 4 tonos por material, sombreado por bloques y tramado solo en superficies grandes. Máximo 16 colores por objeto y 32 por personaje. Los colores se muestrean del sprite o fondo vecino y no se inventan tonos. La saturación no supera la de la familia.
4. **Contorno:** 1 px casi negro (no negro puro, unos `#1B1820`), líneas interiores selectivas, sin antialias y con alfa 0 o 255. Los sprites con alfa a medias rompen el borde duro (PA-010).
5. **Luz:** los sprites los ilumina la luz 2D de URP. No se pinta brillo ni se usan materiales unlit o emisivos en objetos inspeccionables, porque brillarían durante un apagón. Se leen por contraste de valor: el elemento focal debe ser al menos un 30 % más claro que el suelo o la pared, para que la linterna lo revele.
6. **El oro es el color de la ausencia:** fuera de lo relacionado con Fausto no entra ningún oro nuevo. Las únicas cosas doradas son el retrato rayado, el gorrito, el conejo del dibujo y Fausto mismo, de modo que el oro siempre señala al quinto.
7. **Texto dentro del sprite:** como máximo una palabra en mayúsculas de bloque, con la convención del mundo (WELCOME, WARNING, PIZZA). Todo lo que haya que leer va en el texto de inspección, que se puede localizar. No se dibujan números, nombres ni años, salvo «1987» en la foto.
8. **Posprocesado:** se usa solo el que ya existe (viñeteado 0,3, contraste +10, saturación −12, filtro frío) y el grano de las cinemáticas (alfa 0,025). No se añaden Volume, bloom ni destellos difuminados. Los ojos son una capa de píxeles más el Light2D que ya existe.
9. **Originalidad:** nada de endoesqueletos que asomen por un traje, mecanismos de resorte, traje dorado podrido o verdoso, pintadas tipo «HELP» o «IT'S ME», ni sangre. El miedo viene de lo que falta.
10. **Animación:** 3 fotogramas como máximo por gesto nuevo, con poses mantenidas en vez de interpolación. Ningún tween de escala ni de giro sobre pixel art, salvo el `Twitch` que ya existe. En los planos cercanos, nada de posiciones subpíxel.

**Nombres:** se sigue la convención real del proyecto (`sp_<familia>_<nombre>_<n>.png`), no la genérica.

---

## 2. Personajes en las cinemáticas

| Personaje | Activo | Tratamiento |
|---|---|---|
| **Fausto** | `sp_springbonnie_caminar_frente_0` + `sp_fausto_ojos` + **2 fotogramas nuevos** | Silueta de anfitrión: erguido, orejas altas y simétricas, un brazo extendido en horizontal con la palma hacia arriba. Es un arquetipo de recepcionista y portero, no de depredador: nunca se encorva ni muestra garras. |
| Ojos de Fausto | `sp_fausto_ojos` y el `EyeGlow`/Light2D `Ojos` que ya existen | Se apagan sin fotograma nuevo: `EyeGlow.Master` pasa de 1 a 0,55 (0,6 s), sube a 0,7 (0,3 s) y baja a 0 (1,5 s con salida suave). Sin `Flash`, sin `ScreenFlash` y sin sacudida. |
| Alfredo, Matilda, Bongo, Rufus | `sp_freddy/chica/bonnie_*_guitarra/foxy_caminar_frente_0` | Figuras quietas en un solo fotograma, con `EyeGlow` a 0 y las posiciones iniciales del escenario. *Opcional, solo en el final principal y desactivado por defecto:* tras la salida del guardia, un plano de 1,5 s con Alfredo en `caminar_izquierda_0`, mirando hacia la salida: el juego sigue. |
| Guardia | `sp_player_caminar_atras_sinlinterna` (4 f), `reposo_atras/derecha/izquierda/frente` (2 f) | Volverse no necesita fotograma nuevo: la puerta está en la pared de arriba y Fausto a un lado, así que volverse es `Look(Facing.Right)` (o `Left`), de `reposo_atras` a `reposo_derecha`. Por confirmar si los `reposo_*` dibujan la linterna; si la dibujan, apagar la luz y conservar el sprite. |
| Shadow Alfredo | `sp_shadow_*` (32×32) y `screamer_shadow_*` | Sin arte nuevo. Solo sale en el corto de la noche 4. **Nunca aparece de día ni en el final**: es una grabación que necesita oscuridad. |

### Fotogramas nuevos de Fausto: `sp_fausto_anfitrion_0..1`

- **Lienzo:** 72×49 px, con el cuerpo **idéntico píxel a píxel** a `caminar_frente_0` de cuello hacia arriba y centrado (12 px de margen a cada lado). Con el pivote abajo al centro, `sp_fausto_ojos` (48×49) encaja sin tocarlo.
- **f0:** brazo extendido hacia el guardia, unos 15° por debajo de la horizontal, palma arriba y **guante blanco**, según el cambio aprobado en `character-differentiation.md` (latón apagado, guantes blancos y chaleco de botones burdeos). En la palma, **la otra mitad de la llave**: 2-3 px claros.
- **f1:** brazo a 45°. La bajada termina en el `caminar_frente_0` existente, con el brazo caído.
- **Orientación:** de frente. Para el otro lado se usa `flipX`, por confirmar que el diseño sea simétrico.
- **Paleta:** la reducida de PA-011 (≤32 colores, contorno casi negro).

**Borrador de prompt para Pixel Engine (no generar):**
> Pixel art, top-down 3/4 view, 72x49 canvas, transparent background. Muted brass-gold rabbit party-host costume with white gloves and a burgundy bellhop vest, holding half of a small key in the open gloved palm, front-facing, standing upright and still. One arm extended sideways slightly below shoulder height, open palm up, offering a hand like a host greeting a guest; other arm relaxed. Worn, faded gold, clean and intact (no tears, no wires, no endoskeleton, no blood). Eyes drawn neutral (glow is a separate layer). 1px near-black outline, 3-tone block shading, max 32 colors. Head and torso must match the reference sprite exactly. Original design, not resembling any existing franchise character. Frame 2: same, arm lowered to 45 degrees.
> Referencia: `sp_springbonnie_caminar_frente_0`.

---

## 3. Narrativa ambiental por sala

Iluminación de juego (encendida / apagada), solo como dato: no se modifica. Ningún objeto añade luz.

| ID | Sala (luz) | Ancla existente | Cómo se lee | Retoque mínimo |
|---|---|---|---|---|
| F11 | Oficina (0,32 / 0,07) | `sp_deco_foto_grupal` _0 y _1 | Cinco retratos en fila; el 4.º, dorado, rompe el ritmo. Desde la **noche 5** aparece rayado (_1), como hace el código; en la noche 4 se ve sin rayar (ND-03). | Ninguno. |
| F12 | Oficina | `sp_deco_nota` (4 variantes) | Tres notas en columna junto al escritorio. La amarilla, con letra irregular; la blanca, con líneas rectas de máquina; la rosa, más pequeña, con un pliegue en cruz (1 px más oscuro). | Si no hay variante rosa, cambio de paleta (sin redibujar). Por confirmar. |
| F13 | Oficina | `sp_peluche_alfredo` | Sentado en la esquina de la litera, girado 8°, abandonado. | Ninguno. |
| F14 | Comedor (0,15 / 0,06) | `sp_deco_guirnalda` + `sp_deco_dibujo` | La guirnalda va entre los afiches de pizza y un dibujo debajo: un bulto marrón con dos barras claras en los ojos y tres cabezas detrás de una raya-mesa. | Si ninguna variante muestra al oso tapándose los ojos, retocar una (≤20 px). Papel crema, no blanco azulado (PA-009). |
| F15 | Escenario (0,51 / 0,19) | `sp_deco_setlist` | Pegada al suelo, junto a un pie de micrófono. | La primera línea se tapa con una tira negra de 2 px, el mismo motivo que la cinta de F03. |
| F16 | Escenario | `sp_deco_estrella` | En el telón: estrellas **plateadas** y, en 2 o 3 huecos, solo el hilo. | La estrella actual es dorada: hace falta otra paleta (plata) y un hilo de 1×8 px. Choca con el oro como color de la ausencia. |
| F17 | Arcade (0,17 / 0,06) | `sp_deco_peluche_bongo` | Primera fila de premios, el más cercano al jugador. | Ninguno. |
| F18 | Arcade | `sp_deco_marcador` + `sp_deco_tickets` | Tira de tickets por el suelo desde la máquina hacia la salida, cortada en seco. | Si el marcador muestra cifras que parezcan año o edad, cambiarlas por «– –». Por confirmar. |
| F19 | Almacén (0,36 / 0,134) | `sp_deco_caja_merch` | 2 o 3 cajas apiladas; el texto hace el resto. | **Borrar «87»** de «MERCH 87»: es un segundo año visible. |
| F20 | Cuarto secreto (0,56 / 0,21) | `sp_deco_nota` blanca | En el suelo, al pie de la puerta tapiada: el documento sobre el traje, junto a la sala del traje. | Ninguno. |
| F21 | Cuarto secreto | `sp_deco_nota` blanca girada | Bajo la mesa de trabajo. | Ninguno. |
| F22 | Cocina (0,16 / 0,06) | `sp_deco_comandas` | Varias en el riel y una sola apartada en el pase: sin entregar. | Ninguno. |
| F23 | Despensa (0,14 / 0,06) | `sp_deco_cartel_inventario` | En el frente del estante, a la altura que barre la linterna, no en un rincón. | Ninguno. |
| F24 | Sala clausurada (0,04 / 0,035) | `sp_deco_banner_roto` _1 | Pared del fondo, bajo el tubo fluorescente pintado: el único foco visual de la sala. | El sprite dice «HAPPY BIRTH(DAY)», no «BIENVENIDOS»: que el writer cite lo que se ve. |
| F25 | Sala clausurada | variante de `sp_deco_dibujo` | En el suelo, junto a las taquillas y **lejos de las manchas de sangre del fondo**. Misma composición que el epílogo, en miniatura. | Derivarlo a mano del epílogo (sección 5). |

En la Sala clausurada, F24 y F25 solo se ven con la linterna. Por eso necesitan el valor más claro de su paleta (papel crema y tela clara).

### Marca vacía del escenario: `sp_deco_marca_vacia_0`

- 36×12 px, 1 fotograma.
- Un rectángulo de madera menos gastada, donde algo pesado estuvo de pie durante años, con 4 agujeros de pernos en las esquinas, dos esquineros de cinta vieja y un leve contorno de polvo.
- Variación de valor de **+15 a 20 %** respecto al suelo: se nota si se mira, pero no salta a la vista.
- **Colocación:** en la fila de los cuatro, con el mismo espaciado, en el hueco que la completa. Por continuidad (Gestalt), el ojo cuenta 1-2-3-4 y el vacío. La posición exacta la fija el level-designer.
- Prompt: *«Top-down pixel art floor decal 36x12, stage wooden planks, a cleaner less-faded rectangle where a heavy object stood for years, four dark bolt holes at corners, two strips of old dark tape as corner marks, faint dust outline, no text, palette sampled from the floor, transparent outside the decal.»*

### Usos de `DecorVariant` (≤2 sprites nuevos)

| Uso | Sprite | Poses |
|---|---|---|
| Foto de la oficina | Ya existe | _0 en las noches 1 a 4 y _1 desde la 5 (ND-03). |
| Gorrito dorado | `sp_deco_gorrito_dorado_0..1` (12×12, 2 f): f0 aplastado y arrugado; f1 de pie, algo abollado | Índice 0 en las noches 1 a 4 y 1 en la 5 y la 6. Va sobre el mantel, en un hueco donde no haya un gorrito pintado. |
| Cinta del dibujo | `sp_deco_cinta_0` (16×4, 1 f, negro mate en 2 tonos), con **el pivote en el extremo izquierdo** | En las noches 1 a 5 tapa al conejo. En la noche 6: `angle −65°` y un pequeño `offset`, de modo que queda colgando del extremo que sigue pegado. |

Si la cinta está pintada dentro de `sp_deco_dibujo` (por confirmar), hay que retocar ese sprite para quitarla y que debajo se vea el conejo.

El fondo de la Entrada muestra unos dos gorritos pintados, no cinco. O el writer ajusta F09, o el gorrito nuevo se dibuja como grupo.

---

## 4. Paleta de tono y dirección de cada cinemática

**Paleta de luz** (los valores fríos son los de los cortos actuales):

| Clave | Valor | Uso |
|---|---|---|
| Noche fría | `(0,55, 0,62, 0,88)` · 0,30 | El interior antes del amanecer, como en el intro y la noche 4. |
| Amanecer interior | `(0,95, 0,86, 0,75)` · 0,50 | El final, a medida que avanza. |
| Sol (lámpara) | `(1,0, 0,80, 0,55)` · 0,9–1,3 | `lamp` como Point, fuera de las puertas de cristal. |
| Neón | Rosa de `sp_corto_letrero` | Encendido o apagado según el final. |
| Ojos de Fausto | El color de `sp_fausto_ojos` al 60 %, sin el destello rojo de la noche 4 | El final no es un susto. |

### Intro (retoque mínimo)
- Sin cambios de luz ni de cámara.
- La marca vacía queda dentro del encuadre `Frame((0, 3,4), orthoSize − 0,5)`, a 3 o 4 unidades delante del guardia, para que el cono de la linterna pase por encima en los `Look(Left/Right)`.
- *Opcional:* mantener la linterna 0,8 s sobre la marca antes de «¿Me... estaban mirando?».

### Noche 4 (`Night5Cinematic`)
- **Apertura:** `Caption("Al final de la tercera noche", 2,5 s, false)` sobre negro, antes del primer `FadeTo(0)`.
- **Cierre:** después del negro de `RevealCard`, «Por la mañana, las tablas estaban otra vez en su sitio» durante 3 s.
- *Opcional (+2,5 s, recomendado si el presupuesto lo permite):* debajo del rótulo de cierre, un plano fijo de la puerta tapiada (`closedDoorSprite`) con luz `(1,0, 0,9, 0,78)` · 0,45 y las motas que ya existen. Muestra la «mano del día» sin arte nuevo.

### Final (70-90 s; el alternativo, +20 s)

| Beat | Duración | Encuadre y cámara | Luz y acción | Transición |
|---|---|---|---|---|
| 1. Oficina, 6:00 | 9 s | `Frame` fijo sobre el guardia; `PanCamera` lento hacia la puerta | Noche fría 0,30. Se abre `OfficeDoor` y la lámpara cálida en el vano pasa de 0 a 0,6, con radio de 6 a 14, en 3 s. El guardia **apaga la linterna** (se reutiliza el sonido) y sale. | Fundido a negro de 0,5 s |
| 2. Escenario | 15 s | Plano abierto (`orthoSize + 1`); el guardia cruza de izquierda a derecha por delante y la cámara lo sigue | Luz global 0,40, mezcla de frío y cálido. Cuatro figuras quietas y la marca. Se detiene 0,6 s junto a la marca (`Look(Up)`). | Fundido 0,5 s |
| 3. Mesa de cumpleaños | 9 s | `Frame` con la mesa en el tercio inferior; 1 s quieto | El gorrito dorado está **de pie** (`DecorVariant`, noche 6). | Corte en movimiento |
| 4. WELCOME y caja | 9 s | Encuadre a dos: el mostrador con la caja y la puerta arriba | La lámpara solar, fuera del cristal, dibuja un cono hacia abajo que cubre al guardia. | — |
| 5. Fausto | 10 s | `SlowPush` hacia un plano a dos: el guardia de espaldas, abajo al centro, y Fausto a un lado de la puerta, de frente | Fausto ya está desde el principio del plano, en la **bolsa de sombra fría** junto a la pared, fuera del cono. Sus ojos se encienden fijos, sin parpadeo, y su brazo (f0) lleva la mirada hasta el guardia. 3 s de silencio. | — |
| 6P. Principal | 14 s | Cámara fija | «Solo fueron seis noches...». El guardia sale por el cono. Al cruzar el umbral, Fausto pasa a f1 (0,4 s) y a `frente_0`. Los ojos siguen encendidos; el último personaje en el cuadro es Fausto, en frío. | Corte al exterior |
| 7P. Exterior | 8 s | Se reutiliza la calle y el letrero del intro, **sin cielo** (por confirmar si `sp_corto_cielo` admite amanecer) | Luz global cálida 1,0. El neón **sigue encendido**, pálido contra la mañana, y parpadea una vez. | Fundido a negro y `NewspaperIntro` |
| 6A. Alternativo | 22 s | `Look(Right)`: se vuelve hacia Fausto | «Perdón por tardar...» (pausa) «Te encontré.». Sin clic de cerradura: la puerta se abre sola, el cono solar **se ensancha** (ángulo exterior de 70° a 160°, intensidad a 1,3) hasta alcanzar a Fausto y la sombra desaparece. 0,3 s después de «encontré», los ojos se apagan como se describe en la sección 2. La mano **queda extendida**: ya es solo un traje, iluminado por primera vez. | Corte al exterior |
| 7A. Exterior | 10 s | Igual que 7P | Los fotogramas de `sp_corto_letrero` en orden inverso, a unos 8 fps con dos tropiezos, hasta quedar apagado. Si no hay fotograma apagado, `SpriteRenderer.color` gris oscuro. Capa `tint` cálida con alfa 0,2. | Fundido a **crema del papel**, que enlaza por color con el epílogo |

**Diferencia visual entre finales:**

| | Principal | Alternativo |
|---|---|---|
| Temperatura | Partida en dos: el guardia en cálido, Fausto en frío | Cálido en todo el cuadro |
| Ojos | Encendidos | Apagados despacio |
| Mano | Baja | Se queda extendida |
| Neón | Encendido | Apagado |
| Salida | A negro | A crema |

**Llave partida (decidido):** una mitad está sobre la caja registradora y **la otra la tiene Fausto**, en la palma enguantada de la pose f0.
- **Principal:** las mitades **nunca se juntan**; Fausto baja la mano con su mitad.
- **Alternativo:** solo aquí se juntan, como en `dialogue/cinematicas.md` F7-A: tras «Te encontré», un plano de Fausto muestra su **palma vacía** y un plano detalle de 1 s de la caja registradora muestra las dos mitades unidas (`sp_deco_llave_1`), sin ninguna mano visible, en silencio: no hay clic de cerradura (decisión del director creativo, 2026-12-17; el clic solo suena en el final principal, desde afuera).
- **Sprite:** `sp_deco_llave_0..1` (12×6, 2 fotogramas: separada y unida).

### Epílogos
- **Principal:** `NewspaperIntro` idéntico. Que sea igual es el mensaje. La imagen del periódico se **redibuja dentro de la tarea de originalidad** (ART-07, ND-06):
  - titular «SE BUSCA PERSONAL», con el subtítulo «turno de noche», coherente con una pizzería cerrada;
  - sin el nombre comercial de la franquicia, sin «¡Gran Apertura!» y sin teléfono.
  Como la intro y el epílogo usan el mismo archivo, los dos quedan coherentes.
- **Alternativo:** imagen fija (sección 5) durante 20-25 s: 2 s de entrada desde el crema, el rótulo «Alguien lo notó.» a los 3 s, sin zoom (el `SlowPush` sobre pixel art en la UI hace temblar los píxeles, PA-016) y fundido final a negro de 2 s.

---

## 5. Imagen del epílogo alternativo: `sp_epilogo_dibujo_0`

- **Resolución:** 320×180, escalada siempre por un entero: ×4 a 720p, ×6 a 1080p y ×8 a 1440p. En pantallas de 2400×1080 se rellenan los laterales con el azul oscuro de la pared (`#1F2740`).
- **Fondo:** la pared azul de la Entrada (unos `#2E3A5C`, muestreado del fondo) con suciedad tramada y un trozo del banderín en el borde superior, que ancla la imagen a esa sala.
- **Hoja:** unos 200×140 px, recta (inclinarla en pixel art crea dientes), en crema `#E6D8B8`, con dos esquinas de cinta transparente más clara y la esquina inferior derecha curvada en 3 tonos.
- **Dibujo:** trazo de crayón de 2 px, irregular, con huecos y relleno de rayas diagonales, nunca plano.
  - A la izquierda y al centro, el **conejo dorado** grande (unos 70 px): orejas largas, sonrisa en U sin dientes, ojos de dos puntos negros que no brillan.
  - El conejo lleva **de la mano a un niño** (unos 40 px): son las «dos figuras de la mano» de F25.
  - A la derecha, una **puerta** marrón entreabierta (unos 30×60) con una **figura pequeña** (unos 20 px) con **las manos en la cara, mirando entre los dedos**, la misma pose que en F25. Es quien contaba.
  - Arriba, dos globos. No hay sol ni texto.
- **Cinta despegada:** una tira negra mate (`#17161C` y `#34333B`) que antes cruzaba en horizontal la cara y el torso del conejo.
  - Sigue pegada por el extremo izquierdo, a la altura de la oreja. El resto cuelga curvado y enseña el revés adhesivo, gris beige con motas de pelusa.
  - En el papel queda una **banda fantasma** más limpia (1 tono más clara y sin manchas amarillas) donde estuvo la cinta. Es la prueba visual de F03: «la cinta es más nueva que el dibujo».
- **Paleta:** ≤24 colores, con una leve dominante cálida de luz de mañana para enlazar con el fundido crema.
- **Rótulo:** es texto de UI que se puede localizar, no está dentro de la imagen. Se reserva libre la franja y = 160-180.
- **Coherencia:** el dibujo de la entrada (F03) y el de F25 deben tener **la misma composición** en miniatura (conejo a la izquierda, puerta a la derecha, banda de la cinta). Primero se dibuja el epílogo y luego se reducen a mano, no con un filtro automático, las variantes de `sp_deco_dibujo`.
- **Figuras (decidido, ND-07 y T8):** **tres figuras**: el conejo dorado, un niño de su mano y la figura pequeña en la puerta con las manos en la cara. F03, F25 y el epílogo comparten esta composición.
- Prompt: *«320x180 pixel art still: a child's crayon drawing pinned on a dark blue wall of an old family restaurant. On cream paper: a big golden rabbit holding hands with a small child; on the right a half-open brown door with a tiny figure peeking. A strip of black tape, peeled from one end, hangs curled; a cleaner band on the paper shows where it was. Crayon strokes, limited palette 24 colors, no text, no gore, original design.»* Pixel Engine trabaja mejor a menos resolución: la composición saldría de ahí y la limpieza se haría a mano.

---

## 6. Sincronía entre animación, audio y subtítulo

- **Mismo fotograma:** el primer fotograma de un susto (`sp_susto_*`) y el inicio del audio se disparan en la misma actualización. El subtítulo aparece con el audio (±1 fotograma) y, en las líneas de susto, sin fundido de entrada de más de 0,1 s.
- **Duración:** subtítulo = `clip.length + 0,35 s`, como `CinematicBase.Say`, con un mínimo de 1,2 s, 2 líneas como máximo y unos 42 caracteres por línea. Las frases en inglés de los sustos llevan subtítulo en español latinoamericano.
- **Shadow:** primero la imagen y, 0,1 s después, la voz (la grabación «arranca»). El subtítulo va entre «», en gris violáceo y cursiva, para distinguir la grabación del guardia. La imagen dura al menos hasta que acaba el clip. Shadow **nunca** sacude la cámara, porque nunca ataca.
- **Sin sincronía labial:** los sprites no tienen fotogramas de boca. El tirón o el `Punch` coincide con el primer pico de la voz, y los 3 fotogramas de `sp_susto_*` avanzan a unos 12 fps desde ese pico.
- **Carga en Android:** cargar el `.ogg` cuando el disparador se arma, no al dispararse, para que el primer fotograma no llegue tarde. El objetivo es ≤50 ms de desfase, medido en un dispositivo real.
- **Saltar e identidad:** al saltar se cortan juntos el audio y el subtítulo. Cada animatrónico podría llevar una marca de color fija en el subtítulo (Alfredo marrón, Matilda amarillo, Bongo violeta, Rufus rojo, Fausto oro, Shadow gris violáceo). Lo decide el ux-designer.

---

## 7. Lista de activos

| P | Activo | Tamaño | Frames | Coste | Riesgo en Android |
|---|---|---|---|---|---|
| 1 | `sp_fausto_anfitrion_0..1` | 72×49 | 2 | 2 fotogramas, ajuste de paleta incluido | Bajo (~28 KB) |
| 1 | `sp_deco_marca_vacia_0` | 36×12 | 1 | 1 | Nulo |
| 1 | `sp_epilogo_dibujo_0` | 320×180 | 1 | 1 imagen y limpieza a mano (lo más caro) | Bajo (~225 KB RGBA32). Fuera de atlas y cargado solo en el epílogo |
| 2 | `sp_deco_gorrito_dorado_0..1` | 12×12 | 2 | 2 | Nulo |
| 2 | `sp_deco_cinta_0` | 16×4 | 1 | 1 | Nulo |
| 2 | Retoques: `setlist` (cinta), `caja_merch` (sin «87»), `estrella` (plata e hilo), `dibujo` (variantes de F03/F25, cinta) | — | 4 o 5 ediciones | Pequeño | Nulo |
| 3 | `sp_deco_llave_0..1` (**necesita aprobación**) | 12×6 | 2 | 2 | Nulo |
| — | Reutilizados: `sp_corto_letrero`, `sp_fausto_ojos`, sprites del guardia y de los cuatro, `closedDoorSprite`, `NewspaperIntro` | — | 0 | 0 | — |

**Total nuevo:** 7 fotogramas de mundo y 1 imagen fija, más 2 de la llave si se aprueba.
Se recomienda un atlas pequeño (`atlas_historia`) para los sprites de prioridad 1 a 3 que no sean el epílogo: Point, sin compresión y con 2 px de relleno, como pide la auditoría.

---

## Decisiones que necesitan al director creativo

1. **Originalidad:** el reparto actual (nombres de archivo freddy, bonnie, chica, foxy, springbonnie; la foto del grupo; un traje de conejo dorado con un niño dentro) se parece mucho a la franquicia. Los activos nuevos evitan sus tópicos, pero no corrigen la base.
2. **Sangre en la Sala clausurada:** el fondo tiene salpicaduras y manos de sangre, en contra de «nunca gore». Hay que decidir entre volver a colorearlas como mugre o aceptarlas. F24 y F25 están en esa sala.
3. **Densidad de píxel (PA-001) y paleta de Fausto (PA-011):** siguen pendientes. Si no se aplica PA-011, la pose nueva se verá algo distinta de su sprite al caminar.
