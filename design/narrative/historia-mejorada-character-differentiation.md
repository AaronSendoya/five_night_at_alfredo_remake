# Diferenciación mínima de personajes

**Estado:** PROPUESTA. No se ha generado arte ni tocado archivos del juego.
**Autor:** art-director · **Fecha:** 2026-12-17.
**Decisión de partida (aprobada):** cada animatrónico recibe **un cambio mínimo de accesorio o de color**, sin rediseño. Se conservan la silueta general, la especie, el papel y la personalidad. El objetivo es que ninguno coincida ya con los personajes de la franquicia original ni con `mural_heads.png`.
**Fuera de alcance:**
- el **texto del letrero**, que se mantiene exactamente como en el sprite actual (`sp_corto_letrero`);
- los nombres internos de archivo (`sp_freddy`, etc.), que son una tarea opcional y no se renombran.

---

## Fichas

### Alfredo (oso; cuenta y busca; su risa)
- **Coincide con la franquicia:** sombrero de copa, pajarita y pelaje marrón oscuro.
- **Opción A (recomendada):** cambiar el sombrero de copa por una **gorra plana verde oscuro**, que mantiene la altura aproximada de la cabeza, y la pajarita por un **silbato con cordón**. El pelaje pasa a **miel o caramelo**, como cambio de paleta.
- **Opción B:** conservar un sombrero alto, pero en rojo con cinta crema, cambiar la pajarita por un pañuelo al cuello y dejar el pelaje como está.
- **Coherencia:** el silbato es el del que dirige el juego y cuenta. Encaja con «el que contaba» (F13) y con el susto de los ojos tapados.
- **Recursos y tipo de trabajo:**

| Recurso | Trabajo |
|---|---|
| Caminar, 12 fotogramas | Repintar cabeza y cuello; pelaje por cambio de paleta |
| `sp_peluche_alfredo` | Repintar |
| Foto `sp_deco_foto_grupal` _0 y _1 | Repintar 1 retrato de cada una |
| Retrato, dibujos y foto grande pintados en `sp_fondo_entrada` | Repintar regiones del fondo |
| `sp_susto_alfredo` | Cambio de paleta y repintar el sombrero |
| `sp_menu_pixel` y `sp_fondo_menu_principal` | Por confirmar |

### Matilda (gallina; el panel de fusibles)
- **Coincide con la franquicia:** plumaje amarillo y babero con letras.
- **Opción A (recomendada):** plumaje **blanco crema** de gallina de corral con **cresta roja**, y el babero cambiado por un **delantal de herramientas** con el icono de un fusible, sin letras.
- **Opción B:** conservar el amarillo pero en tono mostaza apagado y cambiar el babero por un cinturón de herramientas.
- **Coherencia:** el delantal de mantenimiento la ata al panel (F12 y las llamadas). El blanco crema contrasta bien con las chispas de su susto.
- **Recursos y tipo de trabajo:**

| Recurso | Trabajo |
|---|---|
| Caminar, 12 fotogramas | Plumaje por cambio de paleta; repintar el torso con el delantal |
| `sp_peluche_matilda` | Repintar |
| Foto `sp_deco_foto_grupal` | Repintar el retrato |
| Dibujos y foto pintados en el fondo de la Entrada | Repintar regiones |
| `sp_susto_matilda` | Cambio de paleta y repintar el delantal |

### Bongo (conejo; frío y caliente con la guitarra)
- **Coincide con la franquicia:** pelaje violeta, guitarra eléctrica roja y pajarita roja. Su cabeza en `sp_corto_caras` es casi idéntica a la de la referencia.
- **Opción A (recomendada):** pelaje **verde salvia** con la barriga crema, una **guitarra acústica de madera** con boca redonda que ocupa el mismo hueco que la actual, y un **pañuelo mostaza** en lugar de la pajarita.
- **Opción B:** pelaje gris azulado y guitarra eléctrica azul, conservando la pajarita en otro color.
- **Coherencia:** la guitarra se queda, porque es su señal en el juego. Que sea acústica no cambia su papel ni su audio.
- **Recursos y tipo de trabajo:**

| Recurso | Trabajo |
|---|---|
| `sp_bonnie_*_guitarra`, 12 fotogramas | Pelaje por cambio de paleta; repintar la guitarra |
| `sp_peluche_bongo` y `sp_deco_peluche_bongo` | Repintar |
| Foto y dibujos de la Entrada | Repintar regiones |
| `sp_corto_caras` | La sustituye el panel LET-02 |
| `sp_susto_bongo` | Cambio de paleta y repintar la guitarra |

### Rufus (zorro pirata; apagones; huye de la luz)
- **Coincide con la franquicia:** parche en el ojo, garfio y pelaje rojo.
- **Opción A (recomendada; APROBADA por el director creativo, 2026-12-17):** quitar el parche y poner un **pañuelo pirata en la cabeza** (o un tricornio pequeño). Cambiar el garfio por un **farol de barco apagado**, sin luz y nunca encendido. El pelaje pasa a **naranja óxido desaturado**.
- **Opción B:** conservar el garfio, sustituir el parche por un catalejo colgado y oscurecer el pelaje a cobre.
- **Coherencia:** el farol apagado es el del apagón. Sigue siendo un pirata.
- **Efecto en otros documentos:** en el susto de `av-direction.md`, «el garfio por delante» pasa a ser «el farol por delante».
- **Recursos y tipo de trabajo:**

| Recurso | Trabajo |
|---|---|
| Caminar, 12 fotogramas | Repintar cabeza y mano; pelaje por cambio de paleta |
| `sp_peluche_rufus` | Repintar |
| Retrato y foto de la Entrada | Repintar regiones |
| `sp_susto_rufus` | Repintar |

### Fausto (conejo dorado; el anfitrión)
- **Coincide con la franquicia:** un conejo amarillo dorado, como el conejo dorado de la franquicia. El traje podrido o verdoso nunca debe aparecer.
- **Opción A (recomendada):** el oro se queda, porque es el motivo de la ausencia, pero en tono **latón apagado**. Se le añaden **guantes blancos** y un **chaleco de botones burdeos** de portero o recepcionista.
- **Opción B:** pelaje champán y una banda cruzada de anfitrión.
- **Coherencia:** los guantes blancos ponen el foco en la mano del anfitrión, en el final y en el susto. El chaleco de botones es el del que recibe en la puerta.
- **Efecto en otros documentos:** en `visual-direction.md`, la mano de la pose extendida ya no es un tono más clara, sino el guante blanco.
- **Recursos y tipo de trabajo:**

| Recurso | Trabajo |
|---|---|
| `sp_springbonnie_*`, 12 fotogramas | **Repintar**: antes hay que reducir su paleta (PA-011, 146 colores) |
| `sp_susto_fausto` | Repintar |
| Retrato dorado de `sp_deco_foto_grupal` | Repintar |
| `sp_fausto_ojos` | Por confirmar si cambia la cabeza |

### Shadow Alfredo (la grabación de la fiesta)
- **Coincide con la franquicia:** una silueta de oso violeta oscuro, desplomada, con ojos claros, como la sombra de la franquicia.
- **Opción A (recomendada):** la silueta hereda la **gorra plana y el silbato** del nuevo Alfredo. El color pasa a **gris azulado**, con **líneas de barrido**: 1 fila transparente de cada 3, como una cinta de vídeo. Se quita el halo violeta de `screamer_shadow`.
- **Opción B:** solo las líneas de barrido, conservando el color.
- **Coherencia:** las líneas refuerzan que es una grabación, no un cuerpo.
- **Recursos y tipo de trabajo:**

| Recurso | Trabajo |
|---|---|
| `sp_shadow_*`, 12 fotogramas de 32×32 | Repintar a 1-2 colores; muy barato |
| `screamer_shadow_*` (512×512) | Repintar o reprocesar |

---

## Resumen de trabajo

| Tipo | Alcance |
|---|---|
| Solo cambio de paleta | Pelajes de Alfredo, Matilda, Bongo y Rufus, y los sustos actuales como solución provisional |
| Repintar sprites | Accesorios de los 5 animatrónicos en sus fotogramas al caminar y en los peluches; foto de la oficina (2 variantes); Shadow |
| Repintar regiones de fondo (alto coste) | Foto grande, retratos y dibujos infantiles pintados en `sp_fondo_entrada` (2816 px de ancho) |
| Por confirmar | `sp_menu_pixel` y `sp_fondo_menu_principal` (el menú muestra a los animatrónicos) |

---

## Orden de producción

Este cambio va **antes** de los sprites en 360°, de los normal maps, de los sustos animados y del panel del letrero (LET-06).

1. **Hojas de diseño:** 1 vista frontal de 48×48 por personaje con el cambio aplicado. Las aprueba el director creativo.
2. **Comparación lado a lado** (criterio más abajo).
3. **Primera tanda de 360°** (direcciones cardinales): se redibujan ya con los cambios. Así **no se repintan dos veces** los 12 fotogramas actuales.
4. **Provisional, solo si la tanda 1 se retrasa:** cambio de paleta de los sprites y sustos actuales.
5. Repintar peluches, la foto de la oficina, las regiones del fondo de la Entrada y el menú.
6. Diagonales, normal maps, sustos animados y panel del letrero, todos sobre el diseño nuevo.

---

## Criterios de aceptación

Comparación lado a lado de cada hoja con `mural_heads.png` y con capturas de los personajes de la franquicia:

1. Ningún accesorio coincide en forma y posición. Quedan descartados el sombrero de copa, la pajarita, el babero con letras, el parche, el garfio y la guitarra eléctrica roja.
2. El color principal del pelaje se distingue con claridad del de su par de la franquicia (ΔE > 20, muestreado).
3. En una prueba a ciegas con 5 personas, nadie identifica a ningún personaje como uno de la franquicia, y todos reconocen especie y papel: el que cuenta, la del panel, el de la guitarra, el pirata y el anfitrión.
4. La silueta en negro mantiene al menos el 80 % del contorno actual: no es un rediseño.
5. El texto del letrero es idéntico píxel a píxel al del sprite actual.
6. El director creativo firma la comparación.
