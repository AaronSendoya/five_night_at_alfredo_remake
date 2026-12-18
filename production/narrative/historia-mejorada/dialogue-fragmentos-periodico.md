# Fragmentos F11-F25 como recortes de periódico

**Estado:** PROPUESTA del writer para aprobación del director creativo. No se ha modificado ningún archivo del juego.
**Autor:** writer · **Fecha:** 2026-12-18
**Fuente:** `design/narrative/dialogue/fragmentos.md` (reglas §0, textos §1, átomos §5) y `production/narrative/historia-mejorada/brief.md` §6.
**Decisión del director:** los 15 fragmentos nuevos (F11-F25) pasan a ser recortes o páginas de periódicos viejos de la ciudad, pegados o clavados en las paredes de cada sala y camuflados. **F01-F10 (Entrada) no cambian.**
**Idioma:** español latinoamericano (es-419), sin «vosotros».

---

## 0. Reglas aplicadas (se conservan las de `fragmentos.md` §0)

- **Sistema:** `InspectableNote`, una línea por uso. El fragmento cuenta al mostrar su **última** línea (aprobado). F12 conserva la opción A: un solo objeto con tres líneas en orden fijo (guardia, administración y, al final, «Perdón»).
- **Longitud:** cada línea tiene 120 caracteres o menos (espacios, «», ¡! y signos incluidos). Los prompts tienen 22 o menos.
- **Voz:** el guardia observa en seco, en tercera persona y en presente, con frases cortas y sin adjetivos de terror. La única segunda persona sigue siendo F24 l2 (ya aprobada). Lo que inquieta es lo que falta: recortado, tachado, tapado, arrancado, sin fecha, sin nombre.
- **Restricciones:** sin nombres de niños ni de Fausto (se dice «el quinto», «el dorado»), sin edades ni números de mesa. El único año es «1987» (F11). **Las fechas de los periódicos no se ven:** están recortadas o fuera del recorte (ver descripciones visuales). Ningún texto dice ni equivale a «el niño quedó dentro del traje». No aparecen «Te encontré», «Perdón por tardar», «nadie lo va a notar» ni «Alguien lo notó».
- **Claves:** se mantienen `frag.fNN.lN` y `frag.fNN.prompt`. F12 pasa a `frag.f12.l1`-`l3` (antes `f12a`/`f12b`/`f12c`; mismo orden y mismo `fragmentId = 12`).
- **Tipos de recorte usados:** foto de prensa con pie, cupón de lectores, anuncio de juguetería, concurso infantil, cartelera, sección infantil, página de ofertas, aviso de la administración, sociales, reportaje con plano. Lo escrito a mano (margen, reverso, hoja grapada) solo aparece donde ya estaba el átomo correspondiente.

---

## 1. Textos

| ID | ★ | Sala | Átomos | Prompt (car.) | Línea 1 | Línea 2 | Línea 3 (solo F12) | Car. por línea | Descripción visual |
|---|---|---|---|---|---|---|---|---|---|
| F11 | ★ | Oficina | A, B | Mirar la foto (13) | Foto de prensa recortada: «ALFREDO 1987». Los cinco, el día de la inauguración. | En la puerta, el quinto le da la mano a un niño. El pie dice: «Así recibe a todos». | | 79 / 83 | Recorte amarillento con foto en blanco y negro de cinco personajes ante la puerta y titular «ALFREDO 1987»; una chincheta, borde superior cortado sin fecha. |
| F12 | ★ | Oficina | J, F, E | Leer los papeles (16) | Cupón «Escríbele a Alfredo». En el margen, letra apurada: «Si oyes golpes, no abras». Tachado: «Mañana reviso». | Grapada encima, una hoja con membrete de la administración: «No abrir la puerta del fondo. No hacer preguntas». | Debajo de la hoja, en el espacio del cupón, con letra de niño: «Perdón». No hay nombre. | 111 / 111 / 87 | Cupón de diario con borde punteado y tinta azul en el margen; hoja blanca grapada que tapa la mitad; clavado con una chincheta al corcho, entre otros papeles. |
| F13 | | Oficina | G | Leer el anuncio (15) | Anuncio de juguetería: el peluche de Alfredo. Debajo: «¡Alfredo cuenta hasta diez y sale a buscarte!». | | | 102 | Anuncio a color, descolorido, con el dibujo del peluche de Alfredo; recortado a tijera y pegado con cinta amarilla vieja. |
| F14 | ★ | Comedor | C | Mirar la página (15) | Concurso del diario «Dibuja tu fiesta»: un oso se tapa los ojos y los niños se agachan detrás de las mesas. | Está clavado entre guirnaldas de papel que nadie descolgó. | | 107 / 58 | Media página gris con un dibujo infantil impreso; esquina rota; clavada a la altura de las guirnaldas, casi del mismo color que la pared. |
| F15 | ★ | Escenario | A, F, C | Leer la cartelera (17) | Cartelera del diario: el programa de Alfredo. La primera canción, la de bienvenida, está tapada con cinta. | Las otras cuatro siguen a la vista. La última se llama «¡Cierren los ojos y cuenten!». | | 106 / 86 | Columna estrecha de cartelera con cinco renglones; el primero, tapado con cinta negra; dos chinchetas en el lateral del escenario. |
| F16 | | Escenario | A | Mirar la foto (13) | Foto de prensa del espectáculo. Del telón cuelgan estrellas; las doradas están recortadas con tijera. | | | 101 | Foto de prensa granulada del escenario con huecos en forma de estrella; cinta en las cuatro esquinas, junto al borde del telón. |
| F17 | | Arcade | G | Mirar el anuncio (16) | Anuncio del arcade: el premio es un peluche de Bongo. «¡Cuanto más fuerte toca Bongo, más cerca estás!». | | | 103 | Anuncio pequeño con Bongo y su guitarra dibujados en tinta; papel arrugado, pegado con cinta en el costado de una máquina. |
| F18 | | Arcade | D | Leer el recorte (15) | Sección infantil: «¡Récord en el arcade de Alfredo!». Es el mismo puntaje que sigue en el marcador parado. | Al pie, un cupón para reclamar el premio. Nadie lo recortó. | | 107 / 60 | Recorte con un número grande impreso y un cupón punteado intacto al pie; cinta transparente amarillenta, cerca del marcador. |
| F19 | | Almacén | A, F | Revisar el anuncio (18) | Página de ofertas: «¡Colecciona a los cinco amigos de Alfredo!». Hay cinco casillas para recortar. | La quinta ya está recortada, con cuidado. Las otras cuatro siguen enteras. | | 98 / 74 | Página de ofertas con cinco recuadros; el quinto es un hueco rectangular limpio; chincheta, detrás de las cajas de mercancía. |
| F20 | ★ | Cuarto secreto | F (unidad) | Leer el aviso (13) | Aviso de prensa: «Alfredo cierra por mantenimiento. ¡Volvemos pronto!». Tiene pegada una orden sin firma. | «Quinta unidad. No abrir. Dañaría los motores». Hay un sello: «REVISADO». Ni el aviso ni la orden tienen fecha. | | 105 / 111 | Aviso con recuadro negro y hoja mecanografiada pegada encima, con sello rojo «REVISADO»; borde de la fecha cortado; clavo oxidado. |
| F21 | ★ | Cuarto secreto | F, J (unidad) | Revisar la circular (19) | Foto de prensa con el dorado recortado. Grapada encima: «Retirar de afiches y fotos. No mencionarlo. Sellar la sala». | Firmada: «La administración». Está arrugada, y alguien volvió a alisarla. | | 117 / 74 | Foto de prensa con una silueta recortada y una circular mecanografiada grapada; papel muy arrugado y alisado otra vez; cinta en una sola esquina. |
| F22 | | Cocina | D, G | Mirar el recorte (16) | Anuncio de fiestas: «Cumpleaños en Alfredo. ¡La diversión sigue hasta que estén todos!». | Al reverso, a lápiz, los pedidos de una fiesta. Al final: «Falta uno». | | 89 / 70 | Recorte doblado y ensartado en el gancho de comandas, con la cara del anuncio hacia fuera y lápiz visible al trasluz; manchas de grasa. |
| F23 | ★ | Despensa | D (traje) | Leer el reportaje (17) | Reportaje del diario: «Así trabaja Alfredo por dentro». Un plano del local, con cada sala rotulada. | Una flecha sale de esta sala hacia otra: «Trajes de repuesto: sala del fondo». | | 98 / 78 | Página con un plano en líneas finas y una flecha impresa; mancha de humedad; clavada en la pared junto a un estante vacío. |
| F24 | | Sala clausurada | I | Mirar las sociales (18) | Foto de sociales: un cumpleaños en Alfredo. La pancarta dice «BIENVENIDOS A LA FIESTA DE...». El resto, arrancado. | Por un segundo, sabes qué nombre seguía. Luego ya no. | | 114 / 53 | Foto de sociales con niños borrosos bajo una pancarta cortada por el borde rasgado del papel; mancha de humedad; cinta despegada a medias. |
| F25 | ★ | Sala clausurada | B, C, E | Mirar la hoja (13) | Sobre una hoja de periódico, con crayones: una figura de orejas largas lleva a otra de la mano hacia una puerta. | Una tercera, más pequeña, se tapa la cara y mira entre los dedos. El trazo es el del conejo de la entrada. | | 112 / 107 | Hoja de periódico con trazos de crayón amarillo y negro sobre el texto impreso; pegada con cinta al muro, a baja altura, a la altura de un niño. |

**Recuento:** 15 fragmentos (F12 cuenta como uno), 8 ★ entre F11-F25: F11, F12, F14, F15, F20, F21, F23 y F25. Con F02, F03, F06 y F10 siguen siendo 12 ★.

**Camuflaje (para art-director y level-designer):** el papel de periódico es gris amarillento, cercano al tono de los muros. Que se distinga por el borde recortado, la chincheta o la cinta, no por color fuerte. Todos a una altura alcanzable y fuera de los pasillos de patrulla.

---

## 2. Qué cambia respecto a `fragmentos.md` §1

| ID | Antes (objeto) | Ahora (recorte) | Qué se conserva literal |
|---|---|---|---|
| F11 | Foto enmarcada | Foto de prensa con pie | «ALFREDO 1987», los cinco, el quinto da la mano a un niño en la puerta, «así recibe a todos». |
| F12 | Tres notas (amarilla, blanca, rosa) | Un cupón de lectores con nota a mano, hoja grapada y «Perdón» de niño en el espacio del cupón | «Si oyes golpes, no abras», «Mañana reviso» tachado, la hoja de la administración literal, «Perdón» con letra de niño. |
| F13 / F17 | Peluches con etiqueta | Anuncios del peluche | Los eslóganes, literales. |
| F14 | Dibujo infantil | Dibujo publicado en un concurso del diario | El oso que se tapa los ojos, los niños tras las mesas, las guirnaldas. |
| F15 | Lista de canciones | Cartelera del diario | Canción de bienvenida tapada con cinta; «¡Cierren los ojos y cuenten!». |
| F16 | Estrellas del telón | Foto de prensa del telón | Las doradas faltan. |
| F18 | Marcador y tickets | Récord en la sección infantil, ligado al marcador de la sala | La partida sin terminar; nadie vino a reclamar. |
| F19 | Cajas con cinco huecos | Página de ofertas con cinco casillas | El quinto hueco. |
| F20 | Orden de mantenimiento | Aviso de cierre en prensa con la orden pegada | «Quinta unidad. No abrir. Dañaría los motores», «REVISADO», sin fecha. |
| F21 | Circular interna | Foto de prensa sin el dorado, con la circular grapada | «Retirar de afiches y fotos. No mencionarlo. Sellar la sala», «La administración», arrugada y alisada. «Personaje dorado» pasa a la foto: el dorado es lo que falta en ella. |
| F22 | Comandas | Anuncio de fiestas con pedidos a lápiz al reverso | «Falta uno». |
| F23 | Etiqueta de inventario | Reportaje con plano del local | «Trajes de repuesto: sala del fondo». |
| F24 | Pancarta rota | Foto de sociales con la pancarta | «BIENVENIDOS A LA FIESTA DE...» y l2 literal. |
| F25 | Dibujo con crayones | El mismo dibujo, hecho sobre una hoja de periódico | Las dos líneas, casi literales. |

---

## 3. Comprobación

### 3.1 Átomos esenciales en 3 ★

| Átomo | ★ que lo llevan | Dónde va en F11-F25 |
|---|---|---|
| B (Fausto llevaba de la mano) | F03, **F11**, **F25** | F11 l2 «le da la mano a un niño» · F25 l1 «orejas largas lleva a otra de la mano» |
| C (juego de escondidas) | **F14**, **F15**, **F25** | F14 l1 oso con los ojos tapados y niños escondidos · F15 l2 «¡Cierren los ojos y cuenten!» · F25 l2 la pequeña se tapa la cara |
| E (alguien vio y calló) | F10, **F12**, **F25** | F12 l3 «Perdón» de niño · F25 l2 mira entre los dedos |
| Traje / unidad | **F20**, **F21**, **F23** | F20 l2 «Quinta unidad. No abrir» · F21 l1 el dorado retirado, «Sellar la sala» · F23 l2 «Trajes de repuesto: sala del fondo» |

Los demás átomos siguen en los mismos fragmentos: A (F11, F15, F16, F19), D (F18, F22, F23), F (F12, F15, F19, F20, F21), G (F13, F17, F22), I (F24), J (F12, F21). H sigue fuera de F11-F25 (F04, F09). No se añade ningún átomo a un fragmento que no lo tuviera.

### 3.2 Ningún texto lo revela todo

| ID | Qué afirma por sí solo | Qué deja sin cerrar |
|---|---|---|
| F11 / F15 / F16 / F19 | Que hubo un quinto, dorado, que recibía de la mano, y que alguien lo quitó de las fotos y de la venta. | Por qué lo quitaron. |
| F12 | Que alguien oyó golpes, que la administración prohíbe preguntar y que un niño pidió perdón sin firmar. | De qué pide perdón y quién es. |
| F13 / F17 / F22 l1 | Que los personajes «cuentan», «buscan» y siguen «hasta que estén todos» (eslóganes). | Que eso tenga que ver con la noche. |
| F14 | Que el juego de las fiestas era esconderse. | Qué pasó en una de esas fiestas. |
| F18 / F22 l2 | Que una partida y un premio quedaron sin terminar, y que en una fiesta «falta uno». | Quién faltó y si volvió. |
| F20 / F21 / F23 | Que hay una «quinta unidad» que no se abre, que se ordenó borrar al dorado y sellar una sala (y alguien leyó la orden), y que los trajes de repuesto están al fondo. | Qué hay dentro de la unidad y de la sala. |
| F24 / F25 | Que tú conoces esa fiesta, y que alguien, tapándose la cara, vio a una figura de orejas largas llevar a otra hacia una puerta. | Qué había tras la puerta y si alguien salió. |

**Frase prohibida:** ninguna línea une niño + traje/unidad + dentro. Las piezas más próximas (F20 «Quinta unidad. No abrir», F23 «Trajes de repuesto: sala del fondo», F25 «lleva a otra de la mano hacia una puerta») están en tres salas distintas y ninguna menciona a las otras.

**Frases reservadas:** ausentes. F12 l3 dice solo «Perdón» (igual que el texto aprobado), sin «por tardar». F18 «Nadie lo recortó» no equivale a «nadie lo va a notar».

**Años:** solo «1987» (F11). Las fechas de los demás recortes no se ven.

---

## 4. Notas para otros agentes

- **Programador:** F12 pasa a un único `lines[]` de tres claves `frag.f12.l1`-`l3` (opción A de `fragmentos.md` §3). F13 y F17 tenían sonido `nariz_peluche` / `nariz_peluche_b` ligado al peluche; como recortes no lo llevan, salvo que el director decida un clip de papel (los `periodico_papel` existentes podrían servir, a confirmar con audio).
- **Art-director:** son 15 sprites nuevos y pequeños (descripción en la tabla). F11 duplica en prensa la foto enmarcada de la oficina; la variante rayada de la noche 5 afecta solo a la foto enmarcada, no al recorte. En F21 y F25 deben leerse la silueta recortada y las orejas largas.
- **Level-designer:** cada recorte necesita posición en muro, accesible y camuflado. F18 debe quedar cerca del marcador, F22 en el gancho de comandas, F23 junto a un estante vacío, F25 a baja altura.
