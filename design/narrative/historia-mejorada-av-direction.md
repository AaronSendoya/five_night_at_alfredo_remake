# Dirección visual: entregables audiovisuales

**Estado:** PROPUESTA. No se ha generado arte, no se han gastado créditos y no se ha tocado ningún archivo del juego.
**Autor:** art-director · **Fecha:** 2026-12-17.
**Base:** los hechos técnicos verificados que dio el coordinador, `visual-direction.md` y la auditoría de pixel art. Lo que no está verificado va marcado «por confirmar».
**Reglas que se mantienen:** las decisiones narrativas y de localización aprobadas. Las frases de los sustos siguen en inglés con subtítulo en español latinoamericano. No se toca la lógica de iluminación, fusibles, apagones, linterna, IA, rutas, velocidad ni vidas.

---

## 1. Iluminación

**Objetivo visual:** a oscuras casi no se distingue nada. Cuando la linterna alcanza a un animatrónico, este gana volumen, un brillo en ojos, metal y plástico, y una sombra que se proyecta hacia el lado contrario al jugador.

### 1a. Valores sin corriente

| Sala | «off» actual | Propuesta (puntos) | Alternativa (relativa) |
|---|---|---|---|
| Cuarto secreto | 0,21 | **0,19** | 0,206 |
| Mantenimiento | 0,185 | **0,175** | 0,183 |
| Las demás | sin cambios | sin cambios | sin cambios |

Recomiendo bajar **puntos**. Un 2 % relativo (0,206) no se distingue a simple vista, mientras que 0,19 oscurece la sala en pantalla alrededor de un 10 %. Por confirmar con el director creativo.

### 1b. Respuesta a la linterna

| Opción | Qué es | Coste | Android |
|---|---|---|---|
| A | **Normal maps** (textura secundaria `_NormalMap`) en todos los fotogramas de los animatrónicos, solo en la luz del **haz**, en calidad *Fast*. **Brillos pintados**: 1 o 2 px casi blancos en ojos, metal y plástico, que solo destacan con luz porque la luz los multiplica. **Sombra de contacto**: una elipse oscura con iluminación. | 1 normal map por fotograma y 1 sprite de elipse | Medio-bajo |
| **B (recomendada)** | A más un `ShadowCaster2D` en cada animatrónico, con una forma simple de 6 a 8 vértices a la altura de los pies, sin autosombra y con sombra solo desde el haz. | A más 5 componentes | Medio |
| C | B más un estilo de mezcla de luz (*Light Blend Style*) para brillos, con `_MaskTex` y una cuarta luz aditiva pequeña en la linterna. | B más 1 máscara por fotograma | Alto: queda descartada por ahora |

- **Cómo se hacen los normal maps:** semiautomáticos (Laigter o SpriteIlluminator, por confirmar) desde el sprite base y limpiados a mano, del mismo tamaño y con importación Point. Pixel Engine no los genera (por confirmar).
- **Orden:** se hacen **después** de los sprites definitivos del entregable 2, para no repetirlos.
- **Nuevo:** `sp_sombra_contacto_0` (32×10, 1 fotograma), compartido por los cinco.
- **Riesgos:**
  - el haz (radio 34) cubre gran parte de la pantalla, así que el coste de los normal maps crece con la superficie iluminada;
  - mitigación: normal maps solo en el haz (no en el centro ni en el halo) y la escala de la textura de luz (*Light Render Texture Scale*) a 0,5;
  - el sprite atlas incluye las texturas secundarias, con un atlas por personaje para limitar las llamadas de dibujo.
- **Criterios de aceptación:**
  - Sin corriente y sin linterna, ninguna silueta de animatrónico se distingue a más de unas 4 unidades, salvo los ojos con `EyeGlow`.
  - Con el haz encima, el lado iluminado se ve al menos el doble de claro que el opuesto. Los brillos solo aparecen dentro del haz.
  - A 6 unidades, la sombra cae hacia el lado contrario al jugador y mide al menos lo que mide el cuerpo.
  - En el dispositivo de referencia (por confirmar), con 5 animatrónicos dentro del haz, el fotograma no tarda más de 1,5 ms extra.

---

## 2. Animatrónicos en 360°

**Objetivo visual:** que se muevan de forma natural en cualquier ángulo y que cada uno tenga un modo de andar propio, sin rediseñarlos.

| Opción | Direcciones | Fotogramas por personaje | Total para 5 |
|---|---|---|---|
| A | 4, mejoradas: 4 de caminar y 2 de reposo, como el jugador | 24 | 120 |
| **B (recomendada)** | **8**, en dos tandas: primero las 4 cardinales (A) y después las 4 diagonales | 48 | 240 |
| C | 16 | 96 | 480 |

- **Por qué 8:** con 4 direcciones, una ruta en diagonal salta entre dos sprites cerca de los 45° y parpadea. Con 16, a 48 px no se distingue un giro de 22,5° y el coste se duplica. La opción A es la primera tanda de la B, así que no se tira trabajo.
- **Ciclos:**
  - caminar con 4 fotogramas (contacto, paso, contacto, paso; ciclo `{0,1,2,3}`) a los fps del jugador (por confirmar);
  - reposo con 2 fotogramas a 2-3 fps: 1 px de cabeza o servo y un parpadeo del brillo de los ojos.
- **Giro:** sin fotogramas propios. Al cambiar de dirección se pasa por la intermedia durante 1 fotograma (≥0,06 s), con una histéresis de unos 10° para que no tiemble cerca del umbral.
- **Espejo:** **no en tiempo de ejecución**. La izquierda y la derecha ya son distintas por detalles asimétricos (la guitarra de Bongo y el parche y el garfio de Rufus). Se permite reflejar como **base de trabajo** para luego corregir los detalles, lo que ahorra un 30 % de dibujo con archivos separados.
- **Lienzo:** 48×48 (Fausto, 48×49), con el mismo pivote en los pies, la misma escala y la misma paleta de cada personaje (el de Fausto, reducido según PA-011).
- **Personalidad al andar** (sin tocar la velocidad):

| Personaje | Cómo anda |
|---|---|
| Alfredo | Pesado, mantiene el contacto 1 fotograma más |
| Matilda | Contoneo lateral de 1 px |
| Bongo | El mástil de la guitarra se balancea 1 px |
| Rufus | Inclinado hacia delante, zancada larga |
| Fausto | Erguido, casi sin rebote, demasiado suave: inquietante |

- **Código (no es IA):** las 8 direcciones exigen que `SpriteFrameAnimator` elija entre 8 sectores en lugar del `Facing` de 4. Es un cambio de presentación que tiene que aprobar el programador. Opcional: ajustar los fps a la velocidad real para que los pies no patinen.
- **Prompt (borrador):** *«Pixel art 48x48, top-down 3/4 view, [personaje] animatronic walking, facing [down-right], 4-frame walk cycle, same design, palette and 1px near-black outline as the reference sprite, transparent background.»* Referencia: el fotograma `_0` de esa dirección. Se generan solo bocetos y la limpieza es manual.
- **Riesgos para Android:** 240 fotogramas de 48×48 en RGBA ocupan unos 2,2 MB, más otro tanto de normal maps. Un atlas por personaje (512×512 con normales) basta.
- **Criterios de aceptación:**
  - En una ruta a 45° no hay parpadeo de sprite.
  - Los pies no patinan más de 1 px por ciclo.
  - Cada personaje se reconoce por cómo anda en una silueta negra.
  - El juego se ve igual en todo lo demás: mismas rutas y mismos tiempos.

---

## 3. Jumpscares

**Objetivo visual:** un ataque propio de cada personaje que se reconozca en menos de 1 s y que nazca de su papel en el juego.

| Opción | Formato | Coste | Memoria |
|---|---|---|---|
| **A (recomendada)** | **160×90**, fotograma a fotograma. Se escala siempre por un entero: ×8 a 720p, ×12 a 1080p y ×16 a 1440p. | 7-8 fotogramas por personaje | unos 58 KB por fotograma |
| B | 320×180, más cerca de la densidad del mundo | ×4 de dibujo | unos 230 KB por fotograma |
| C | 64×36 actual con más fotogramas | Bajo | Mínima, pero sigue siendo tosco |

- **Capas:** fondo negro, el fotograma del cuerpo y una capa de ojos aparte para el parpadeo. Se reutilizan la sacudida, el glitch, el posprocesado y las fases de `JumpscareFx`.
- **Cámara del mundo (nuevo, solo presentación):** en los primeros 0,12 s, la cámara del mundo se lanza hacia el animatrónico (tamaño ortográfico −30 %) y luego entra la secuencia. Así el susto sale del sitio donde estaba el personaje. Lo implementa el programador de UI.
- **Sustitución progresiva:** si un personaje no tiene secuencia, `JumpscareFx` sigue usando sus 3 imágenes actuales.
- **Sonido:** se usan los clips existentes (`golpe`, `chirrido`, `grito`) y cada inicio cae en un fotograma exacto. La frase en inglés, con subtítulo, entra al acabar el espasmo.
- **Fotosensibilidad:** ≤3 destellos por segundo. Ningún destello cubre más del 25 % de la pantalla. Hay que revisar también los fotogramas invertidos (`_2`).

### Alfredo, «el que cuenta» (8 fotogramas)

| Plano | t (s) | Imagen | Sonido |
|---|---|---|---|
| 1 | 0,00-0,12 | La cámara del mundo se lanza hacia él | `golpe` en 0,00 |
| 2 | 0,12-0,45 | f0-f1: primer plano con las patas tapándole los ojos, como quien cuenta; respira 1 px | Final de su risa |
| 3 | 0,45-0,70 | f2-f3: abre las patas y los ojos **ya** están encendidos | `chirrido` en 0,45 |
| 4 | 0,70-0,90 | f4-f5: baja la cabeza hacia la cámara y abre la mandíbula | `grito` en 0,70 |
| 5 | 0,90-2,20 | f6-f7: espasmo en bucle con glitch | Frase en 2,20 |

### Matilda, «el panel» (7 fotogramas)

| Plano | t (s) | Imagen | Sonido |
|---|---|---|---|
| 1 | 0,00-0,10 | Negro instantáneo (es solo la imagen, no un apagón de verdad) | `golpe` = clac de fusible |
| 2 | 0,10-0,90 | 3 chispas en 0,15, 0,50 y 0,85: en cada una, Matilda está más cerca (f0, f1, f2), iluminada desde abajo y con negro entre chispa y chispa | `chirrido` en cada chispa |
| 3 | 0,90-1,10 | f3-f4: la chispa queda fija y abre el pico | `grito` en 0,90 |
| 4 | 1,10-2,30 | f5-f6: espasmo | Frase |

### Bongo, «frío, caliente» (8 fotogramas)

| Plano | t (s) | Imagen | Sonido |
|---|---|---|---|
| 1 | 0,00-0,12 | La cámara se lanza hacia él | `golpe` sobre un acorde fuerte |
| 2 | 0,12-0,40 | f0-f2: el mástil barre la pantalla en diagonal como una cortina y deja ver a Bongo | `chirrido` = cuerda arrastrada |
| 3 | 0,40-0,65 | f3: alza la guitarra por encima de la cabeza | 0,1 s de silencio |
| 4 | 0,65-0,85 | f4-f5: golpe con la guitarra hacia la cámara; las cuerdas se rompen | `grito` en 0,65 |
| 5 | 0,85-2,20 | f6-f7: espasmo; las cuerdas sueltas vibran 1 px | Frase |

### Rufus, «el apagón» (7 fotogramas)

| Plano | t (s) | Imagen | Sonido |
|---|---|---|---|
| 1 | 0,00-0,10 | El haz de la linterna parpadea 2 veces (solo en la imagen) | — |
| 2 | 0,10-0,35 | f0-f1: en el negro, una mancha de arrastre lo cruza de izquierda a derecha | `chirrido` = pasos rápidos |
| 3 | 0,35-0,55 | f2: negro con solo los ojos en el borde derecho | Silencio |
| 4 | 0,55-0,75 | f3-f4: entra bajo y en diagonal desde abajo a la derecha, con el **farol de barco apagado** por delante (cambio aprobado: sin parche ni garfio) | `golpe` + `grito` en 0,55 |
| 5 | 0,75-2,20 | f5-f6: espasmo | Frase |

Lo distintivo de Rufus es la entrada lateral a ras de suelo. No es una carrera por un pasillo, para no evocar otra obra.

### Fausto, «el anfitrión» (7 fotogramas)

| Plano | t (s) | Imagen | Sonido |
|---|---|---|---|
| 1 | 0,00-0,15 | La cámara **no** se lanza: funde a negro | Silencio total |
| 2 | 0,15-0,75 | f0: una mano con **guante blanco** y la palma arriba entra desde abajo y se queda quieta (puño latón del traje) | Silencio |
| 3 | 0,75-0,90 | f1-f2: la mano del guardia entra desde la izquierda y la de Fausto se cierra sobre su muñeca | `golpe` en 0,75 |
| 4 | 0,90-1,10 | f3: tirón; el cuadro salta hacia arriba y aparece su cara, quieta y sonriente, con los ojos encendidos | `chirrido` en 0,90 |
| 5 | 1,10-2,40 | f4-f5: la cara se acerca en dos saltos de píxel entero | `grito` en 1,10; frase |

*Opcional:* una nota de caja de música en el plano 2. Sería audio nuevo y lo decide el audio-director.

- **Prompt (plantilla):** *«Pixel art 160x90 close-up of [personaje], [pose del plano], pitch-black background, single light from [fuente], 16-24 colors, 1px near-black outline, same design as reference sprite, original composition, no blood.»* Se generan bocetos por fotograma clave y se intercalan a mano.
- **Coste:** unos 37 fotogramas de 160×90 más 5 capas de ojos.
- **Riesgo para Android:** bajo si cada secuencia se carga solo para el personaje que ataca (unos 0,5 MB).
- **Criterios de aceptación:**
  - En una prueba a ciegas con 5 personas, cada susto se asocia a su personaje sin ver el nombre.
  - Los sonidos coinciden con su fotograma con ±1 fotograma de margen.
  - Ninguno supera los 2,6 s antes de la frase.
  - Cumple la regla de destellos.

---

## 4. Game over

**Objetivo visual:** con 0 vidas, una escena corta y perturbadora: el guardia, metido en un traje, ha pasado a ser el quinto. Es la excepción aprobada a «nunca gore»: estilizada y breve. Remite a «Trajes de repuesto: sala del fondo» (F23) y a que «meter en un traje» es volver a esconder.

| Opción | Concepto | Coste |
|---|---|---|
| **A (recomendada)**, «Ahora eran cinco» | Imagen de la cámara de seguridad del escenario, cenital: los cuatro y, sobre la **marca vacía**, un **traje de repuesto sin pintar**, desplomado. Corte a un primer plano cenital de esa cabeza. | 3 fotogramas de 160×90 |
| B, «Perchero» | Una fila de trajes colgados en la sala del fondo; uno se mueve. | 3 fotogramas más un fondo nuevo |
| C, imagen fija | Solo el primer plano, dentro del panel | 1 fotograma |

**Secuencia A:**

| Fotograma | Duración | Contenido |
|---|---|---|
| G0 | 1,2 s | Plano cenital del escenario en escala de grises de 8 tonos, como la visión nocturna que ya existe, con grano |
| — | — | Corte con glitch |
| G1-G2 | Bucle a 4 fps durante 2 s | Primer plano de la cabeza (ver abajo) |
| — | Hasta salir | G1 se queda al 35 % de brillo detrás del texto de «FIN DEL TURNO». Los botones se activan a los 1,0 s, para que el bucle no retrase el reintento. |

- **Primer plano (G1-G2):**
  - Vista **desde arriba**, desde la cámara de seguridad. La cabeza del traje está echada hacia atrás y mira hacia la cámara, es decir, al jugador.
  - La máscara es de tela sin pintar, con costuras, orejas caídas y una sonrisa **pintada y cerrada, sin dientes**.
  - Los agujeros de los ojos son pequeños y los ojos humanos sobresalen de ellos: esclerótica gris blanquecina, cada uno mirando a un lado y 2 o 3 venas rojas de 1 px.
  - En G2 los ojos tiemblan 1 px. Puede que siga vivo y eso nunca se aclara.
  - Por la costura del cuello asoma el **cuello azul del uniforme** del guardia, que sirve para identificarlo.
  - Opcional: el **gorrito dorado** torcido sobre la cabeza: ahora el escondido es él.
  - Nada de sangre, carne, dientes ni nervios colgando.
- **Paleta:** G0 en escala de grises. G1-G2 desaturados: el único color es el rojo de las venas y, si se usa, el oro del gorrito. Que el color entre en el primer plano es parte del golpe.
- **Originalidad frente al game over del primer FNaF:** cambian el ángulo (cenital, no frontal), el lugar (el hueco del escenario, no una trastienda), el traje (un repuesto anónimo, no la cabeza de un personaje), la boca (cerrada y pintada, sin dientes) y el montaje (cámara de seguridad y luego primer plano).
- **Lógica:** se muestra solo dentro del panel con 0 vidas. Las 3 vidas, el texto «<asesino> te atrapó...» y los botones no cambian.
- **Prompt (borrador):** *«Pixel art 160x90, top-down view from a ceiling security camera, close-up of an unpainted plain fabric mascot costume head tilted back facing up, stitched seams, floppy ears, closed painted smile with no teeth, human eyes bulging out of the small eye holes looking in different directions, thin red veins, blue uniform collar visible at the neck seam, desaturated palette 16 colors, no blood, original composition.»*
- **Riesgo para Android:** nulo (unos 175 KB, cargados con el panel).
- **Criterios de aceptación:**
  - En un teléfono de 6", los ojos se reconocen como humanos en menos de 0,5 s (cada ojo mide al menos 6 px).
  - No dura más de 3,5 s antes de que el texto del panel se lea con claridad.
  - Supera la lista de diferencias de originalidad.
  - Sugerencia para el ux-designer: un ajuste para ocultar la imagen.

---

## 5. Dependencias y orden recomendado

| Orden | Entregable | Depende de | Desbloquea |
|---|---|---|---|
| 1 | 1a: valores sin corriente | Confirmar puntos o porcentaje | — |
| 2 | Prototipo de 1b: normal map y sombra con Alfredo de frente; medición en Android | Dispositivo de referencia | Decidir entre A y B |
| 3 | 2, tanda 1: cardinales (4 de caminar y 2 de reposo) | — | 1b definitivo y la paleta de Fausto |
| 4 | 3: Alfredo como prueba de estilo y formato | Elegir 160×90; la cámara del mundo en `JumpscareFx` | Los otros 4 sustos y el estilo de 4 |
| 5 | 4: game over | Estilo de 3; marca vacía de `visual-direction.md` | — |
| 6 | 2, tanda 2: diagonales y selector de 8 sectores | Tanda 1; aprobación del cambio de código | 1b definitivo |
| 7 | 1b: normal maps de todos los fotogramas definitivos | Tandas 1 y 2 | — |
| 8 | 3: Matilda, Bongo, Rufus y Fausto | Paso 4 | — |

**Volumen total estimado:**
- 240 fotogramas de 48×48 y otros 240 normal maps;
- unos 40 fotogramas de 160×90 para los sustos;
- 3 fotogramas de 160×90 para el game over;
- 1 sombra de contacto.
