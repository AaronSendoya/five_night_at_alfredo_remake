# Storyboard: jumpscare de Alfredo (prototipo de estilo)

**Estado:** PROPUESTA para G0 y G3. No se ha generado nada ni gastado créditos.
**Autor:** art-director · **Fecha:** 2026-12-17.
**Base:**
- la ficha de Alfredo en `av-direction` §3: «se destapa los ojos, como quien termina de contar»;
- el diseño aprobado en `character-differentiation`: gorra plana verde oscuro, silbato con cordón y pelaje miel, sin sombrero de copa ni pajarita.

**Formato:**
- 160×90, Point y RGBA32, escalado siempre por un entero (×8 a 720p, ×12 a 1080p, ×16 a 1440p);
- 2 capas: el cuerpo, y una capa de ojos aparte del mismo tamaño que solo contiene los píxeles encendidos;
- fondo negro; ≤24 colores; contorno casi negro.

---

## 1. Fotogramas

Antes de F1 hay 120 ms de golpe de cámara en el mundo (ver §2). Este storyboard sirve de plantilla para los otros cuatro.

| F | ms | Encuadre y pose | Capa de ojos | Cambio respecto al anterior |
|---|---|---|---|---|
| F1 | 170 | Plano medio y cerrado: cabeza y hombros ocupan el 70 % del alto, centrados. Las dos patas tapan los ojos, como quien cuenta. Se ven la gorra verde arriba y el silbato colgando sobre el pecho. Luz fría desde abajo a la izquierda. | Apagada | Entrada desde negro |
| F2 | 160 | La misma pose, pero el pecho sube 1 px (respira) y el silbato se balancea 1 px. Entre los dedos se filtra **un** píxel de brillo. | Solo 1 px, al 50 % | Micromovimiento: está terminando de contar |
| F3 | 120 | Las patas se separan hacia los lados y dejan un hueco de unos 6 px a la altura de los ojos. | **Encendida**, al 100 % | Ve los ojos **ya** encendidos: estaba mirando |
| F4 | 130 | Las patas abiertas a los lados de la cara. La cabeza se inclina 2 px hacia la cámara y la gorra baja 1 px. | Al 100 % | La amenaza se hace explícita |
| F5 | 100 | **Embestida:** la cabeza ocupa el 95 % del alto, con la mandíbula abierta. Solo cartón y fieltro: sin dientes humanos y sin sangre. El silbato sale despedido a la derecha. | Al 100 % y 1 px más grande | Salto de escala dibujado, no de escala de UI |
| F6 | 100 | La cabeza recula 1 px y se inclina 2 px a la izquierda. La mandíbula sigue abierta. | Al 100 % | Rebote del golpe |
| F7 | 1300 en bucle con F8 (unos 110 ms por fotograma) | **Espasmo A:** la cabeza ladeada a la derecha y la mandíbula abriéndose y cerrándose 1 px. | Parpadeo al 70-100 %, sin pasar por negro | — |
| F8 | (dentro del bucle) | **Espasmo B:** ladeada a la izquierda y la gorra torcida 1 px. | Igual | Alterna con F7 |

**Total:** 120 (cámara) + 170 + 160 + 120 + 130 + 100 + 100 + 1300 = **2200 ms**. Encaja en las fases actuales: impacto en F1, agachado en F2, embestida en F3-F5 y espasmo de al menos 0,44 s en F6-F8. Después entra la frase.

---

## 2. Cámara

Hoy no hay cámara: la sacudida mueve la imagen de UI (14 px, escala 1,35, 20°, glitch).

**Con TEC-05 aprobado (golpe de cámara del mundo):**

| Momento | Acción |
|---|---|
| 0-120 ms | La cámara se lanza hacia la posición de Alfredo en el mundo: tamaño ortográfico −30 %, salida suave. Al terminar, corte a F1. |
| F1-F2 | Imagen fija, sin sacudida. La quietud es parte del susto. |
| F3 | Sacudida de 1 texel (12 px a 1080p) durante 1 fotograma. |
| F5 | Sacudida de 3 texels, inclinación de 6° y amortiguación exponencial con semivida de 200 ms. |
| F6 | Arrastra la amortiguación de F5. |
| F7-F8 | Sacudida aleatoria de 1-2 texels que decae hasta 0 al final de los 1300 ms. |

Desplazamientos siempre en **texels enteros**, para que no tiemblen los píxeles. Se sustituye la escala de UI de 1,35, que no es entera, por el salto dibujado de F5. Los giros solo en F5 y F6.

**Si TEC-05 no se aprueba:** el golpe de mundo se cambia por 60 ms de negro y un corte a F1. Todo lo demás se resuelve con la sacudida de UI que ya existe, con estos ajustes: amplitud en texels enteros (los 14 px se redondean a 12) y la escala de 1,35 desactivada o fijada en ×1. El susto funciona igual, aunque pierde el vínculo con el lugar del mundo.

---

## 3. Sonido y subtítulo

| t (ms) | Fotograma | Sonido |
|---|---|---|
| 0 | Golpe de cámara | `susto_golpe.wav` |
| 120-450 | F1-F2 | Cola de la risa de Alfredo, si existe como clip (por confirmar); si no, silencio |
| 450 | F3 | `susto_chirrido.wav`, que coincide con los ojos encendidos |
| 450 (opcional) | F3 | **Silbato corto**, «se acabó la cuenta». **Sería audio nuevo:** necesita aprobación del audio-director y créditos, así que queda fuera del prototipo. |
| 700 | F5 | Grito `Audio/v2/susto_alfredo.wav` |
| 2200 | Fin de F8 | Frase de Alfredo **en inglés**, si suena |

El subtítulo es-419 aparece **en el mismo fotograma en que arranca la frase, nunca antes**, y dura lo que el clip más 0,35 s. Todos los inicios de sonido caen en su fotograma con un margen de ±1. Para que el primer fotograma no llegue tarde en Android, el `.ogg` se carga cuando el disparador se arma.

---

## 4. Accesibilidad

- Los ojos de F3 son un cambio local (menos del 5 % de la pantalla): no cuentan como destello general.
- Como máximo **un fotograma invertido** (el `_2` actual) y solo en F5, junto al grito.
- En el espasmo, como máximo 2 cortes de glitch por segundo y ninguno a pantalla completa en blanco.
- En total, **≤3 destellos por segundo** en cualquier ventana de 1 s.
- Si existe la opción de reducir destellos, se desactivan la inversión y los glitch.

---

## 5. Plan de producción del prototipo

**Se dibuja a mano siempre:**
- los 8 fotogramas definitivos y la capa de ojos;
- la limpieza de paleta y contorno;
- los intermedios F2, F6 y F8, que son variaciones de 1-2 px.

**Se puede bocetar con Pixel Engine:** solo las poses clave, y únicamente como referencia de composición. Nunca se usan como fotograma final, para evitar el aspecto de IA.

| Opción | Uso | Coste |
|---|---|---|
| **A (recomendada, cabe en el saldo de 22)** | 3 bocetos `generate_sprite` con pe_image_v1: F1 (ojos tapados), F3 (patas abiertas) y F5 (embestida). | 3 × 6 = **18 cr**; quedan 4 de reserva. No da para repetir si una toma sale mal: el fotograma que falle se dibuja a mano. |
| B (más presupuesto) | 2 bocetos con nb_pro (F1 y F5) más 1 `animate_sprite` v1.5 de F1 a F3 como guía de los intermedios. Con reintentos, se calcula ×1,5. | 2 × 36 + 26 = 98 cr; **unos 150 cr** con reintentos |
| C (sin créditos) | Todo a mano, a partir de la hoja de diseño aprobada. | 0 cr, con más horas de dibujo |

Borrador de prompt para A (no generar):
> 160x90 pixel art close-up, original honey-colored bear animatronic wearing a dark green flat cap and a whistle on a cord, [both paws covering its eyes | paws spread open revealing glowing eyes | lunging at camera with open felt jaw], pitch-black background, cold light from below-left, 24 colors, 1px near-black outline, no top hat, no bow tie, no teeth, no blood.

Los créditos solo se gastan con la aprobación explícita del director.

**Criterios de aceptación de G3:**
1. En una prueba a ciegas, al menos 4 de 5 personas reconocen a Alfredo y el gesto de «terminar de contar» sin que se lo expliquen.
2. Tiempos de §1 y sonidos de §3 con un margen de ±1 fotograma, a 30 y a 60 fps.
3. Ningún accesorio de la franquicia: la comparación lado a lado con `mural_heads.png` no muestra coincidencias.
4. ≤3 destellos por segundo.
5. Nitidez con escalado entero a 720p, 1080p y 1440p, sin píxeles de tamaño desigual.
6. Memoria de la secuencia ≤0,5 MB, cargada bajo demanda. El tiempo de fotograma, en el dispositivo de referencia, que **sigue pendiente**.
7. El director creativo lo aprueba como plantilla para Matilda, Bongo, Rufus y Fausto.
