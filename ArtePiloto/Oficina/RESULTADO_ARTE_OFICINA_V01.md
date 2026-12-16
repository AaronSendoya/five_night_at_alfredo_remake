# Resultado del arte: Oficina v01

Piloto de unificación del pixel art · 21-11-2026 · No integrado en Unity

## Entregables

| # | Entregable | Ruta (relativa a `ArtePiloto/Oficina/`) |
|---|---|---|
| 1 | Fondo v01 | `04_export/sp_fondo_oficina_px_v01.png` |
| 2 | Maestro editable por capas | `03_master/oficina_px_v01.ora` (OpenRaster: Krita y GIMP), `03_master/capas/*.png` y la fuente `03_master/oficina_px_master.py` |
| 3 | Plantilla de registro | `01_registro/registro_oficina_704x407.png`, `_x2.png` y `registro_oficina.json` (generada desde `map.json` y los builders con `generar_registro.py`) |
| 4 | Comparación con el original | `05_comparativas/comparacion_original_vs_v01.png` y `comparacion_escala_juego_1080p.png` |
| 5 | Recorte ampliado del escritorio y los 6 CRT | `05_comparativas/recorte_escritorio_monitores_x6.png` (izquierda original, derecha v01) |
| — | Superposición con el registro | `05_comparativas/superposicion_registro_v01_x2.png` |
| — | Vistas a escala lógica y ampliada | `05_comparativas/v01_resolucion_logica_x1.png` y `v01_ampliada_x3_vecino.png` |
| — | Paleta | `03_master/paleta_oficina_v01.gpl` |
| — | Copia del original | `00_original/sp_fondo_camaras_0.png`, más `.sha256.txt` |
| — | Referencia de calco | `02_referencia_reducida/ref_reducida_704x407.png`. Solo se usó para medir posiciones; **no** es fuente de píxeles |

## Datos técnicos (medidos)

| Propiedad | Valor |
|---|---|
| Resolución | 704 × 407 |
| Formato | PNG RGB de 8 bits (tipo de color 2: **sin canal alfa**, totalmente opaco) |
| Colores únicos | **45** = 37 principales (límite 48) + 8 acentos (límite 8); 0 fuera de paleta |
| Píxeles huérfanos (sin vecino igual) | 3,34 % (criterio ≤ 10 %). Casi todos están en la estática de los CRT |
| Racha media horizontal | 6,34 px (el original medía 1,76 px a 2816 px de ancho) |
| Antialiasing y degradados suaves | Ninguno. La paleta es cerrada y no hay alfa |
| SHA-256 del original | `c7b2922d9d465e20c906ed8874de7716037f13eb8909d683b588f646e0a42fdc`. Coincide en `Assets/` y en la copia; el original sigue intacto |
| SHA-256 de la v01 | `87b85d79f907181403b28f571bc3c04f1819d77eff4501e58124b1f1622289c1` |

**Paleta por material:**

| Material | Tonos |
|---|---|
| Pared | 6 |
| Baldosa | 5 + 2 de suciedad |
| Metal de muebles | 5 |
| Plástico CRT | 3 |
| Cristal | 5 |
| Papel | 3 |
| Manta | 4 |
| Marrón | 2 |
| Vacío | 2 |

Acentos: rojo de los carteles, amarillo de peligro, cian, verde, magenta y azul de las pantallas, verde del LED y cálido de la bombilla.

## Cómo se produjo

- Cada elemento está dibujado con primitivas de píxel (rectángulos, líneas de Bresenham, polígonos y patrones carácter a carácter) colocadas a mano sobre las coordenadas de registro, con una paleta cerrada.
- **Ningún píxel procede de reducir, cuantizar ni filtrar el original.** El original solo sirvió para medir posiciones: juntas de baldosa, divisiones de pared y bordes de los muebles.
- Capas: `01` paredes y estructura → `02` suelo → `03` escritorio y mobiliario → `04` CRT y dispositivos → `05` carteles, cables y decoración → `06` sombras.
- La capa 06 es una máscara que baja un tono la rampa de cada material. En el `.ora` se guarda ya aplicada, como píxeles opacos, para que la composición normal dé el resultado exacto.

## Elementos conservados

- **Estructura:** coronación perimetral de los muros; muro norte con 9 paneles biselados, remaches y zócalo; vetas de óxido.
- **Suelo:** 18 × 6 baldosas con las juntas medidas del original (cada ~35,2 × 37,4 px) y pernos en los cruces.
- **Puertas:** los 2 marcos con su hueco negro.
- **Escritorio en L:** tablero, cajonera de 2 cajones, hueco de piernas y armario bajo del tramo derecho.
- **Silla:** respaldo, reposabrazos, asiento, columna y base de 5 ruedas.
- **Monitores CRT, los seis:**
  - estática (dos de ellos);
  - icono de documento;
  - gráfica cian;
  - barras de color;
  - el monitor girado, con texto azul.
- **Dispositivos:** torre del PC, CRT de perfil sobre su base, 2 teclados, 2 ratones con cable, lámpara articulada con bombilla.
- **Literas y taquillas:** 2 literas (cabecero, piecero, almohada, sábana y manta) y 2 taquillas (rejillas, tiradores y placa).
- **Carteles:** 2 carteles "WARNING" con silueta de animatrónico, 1 cartel de radiación y 2 señales de peligro triangulares.
- **Pared:** caja de interruptores con LED.
- **Cables:** 2 cables a la caja y un mazo de 6 cables hacia los monitores, con su canaleta.
- **Sobre el escritorio:** papeles del tramo izquierdo, taza con café, nota adhesiva, hoja y pila de papeles del tramo derecho.

## Elementos simplificados

- **Texto de los carteles:** fuente de 3×5 / 5×5. El cartel de radiación (25 px de ancho) lleva una franja de aviso en lugar de "WARNING", porque el texto no cabe legible.
- **Pictogramas:** siluetas de 12–15 px.
- **Teclas:** patrón de bloques de 2×2.
- **Papeles:** 2–3 hojas con líneas.
- **Suciedad:** 10 manchas y 5 grietas por bloques, en lugar de ruido fino.
- **Iluminación:** **no** se pinta el haz cálido de la lámpara sobre el escritorio que tenía el original. Lo produce la Light2D `Lampara de escritorio`, y pintarlo competiría con ella.

## Superposición con la plantilla

Se comprobó visualmente en `superposicion_registro_v01_x2.png` y con las coordenadas de construcción. Tolerancia: ±1 texel.

| Elemento | Registro | Dibujo | Resultado |
|---|---|---|---|
| Hueco puerta Arcade | 218,6–273,8 × 60,6–148 | 219–275 × 61–149 | ✔ |
| Hueco puerta Comedor | 570,3–625,5 × 60,6–148 | 570–626 × 61–149 | ✔ |
| 5 pantallas rectangulares | Rectángulos de `sp_pantallas_apagadas` | Idénticos | ✔ |
| Pantalla girada | Paralelogramo (475,128)–(491,156) | Idéntico | ✔ |
| 6 luces de pantalla | Dentro de cada pantalla | ✔ | ✔ |
| Lámpara (470, 159) | Sobre la pantalla de la lámpara | ✔ | ✔ |
| LED (294, 93) | Sobre el LED de la caja | ✔ | ✔ |
| Placa de la puerta Arcade | 287–302 × 89–114 | Caja de interruptores 288–301 × 90–113 | ✔ |
| Escritorio (colisión `Fix_Oficina` 333,9–469,8 × 175–218) | Borde izquierdo 334 y frente 217 | ✔ | ✔ |
| Silla (`Colision_v9` 404,8–443,9 × 216–250,7) | Base 405–443 × 236–251 | ✔ | ✔ |
| Literas (colisiones x 44–89) | 41–91 × 135–242 y 254–369 | ✔ | ✔ (igual que el original) |
| Taquillas (colisión 110,6–169,5) | 108–176 | ⚠ +6 px a la derecha | ⚠ Así está también en el original; el colisionador ya era más estrecho que el dibujo |
| Tramo derecho del escritorio (colisión hasta y 285) | Armario hasta 295 | ⚠ +10 px | ⚠ Igual en el original |
| Ventilador, teléfono y linterna | Zonas libres o papeles debajo, como en el original | ✔ | ✔ No se dibujan |
| Escondite (475, 237, r 25) | Tramo derecho y su armario | ✔ | ✔ |

## Problemas visuales pendientes

1. **Sin validar bajo Light2D.** El PNG es más claro y plano que el original iluminado. Hay que verlo en Play Mode con la iluminación real y en apagón antes de ajustar la paleta.
2. **Densidad mixta mientras no se rehagan los overlays:**
   - la capa `sp_pantallas_apagadas` y el ventilador siguen a la densidad antigua;
   - las cortinas, las placas y el teléfono son de otra técnica.
   Se verán más finos que el fondo hasta su etapa.
3. **CRT de perfil del tramo derecho:** se lee como un aparato genérico, menos claro que en el original.
4. **Silla:** el asiento casi no se ve detrás del respaldo.
5. **Pared:** demasiado uniforme. Falta variación de tono entre paneles y desgaste en los remaches.
6. **Literas:** la manta tiene pocos pliegues.
7. **Suelo:** las manchas son de forma parecida. Conviene variar más su silueta y añadir desgaste en el centro del cuarto.
8. **Viñeteado del suelo:** solo dos anillos de tono. Puede bastar con la iluminación del juego.
9. **Cartel de radiación:** sin texto.

## Limitaciones de la herramienta

- No hay ningún editor interactivo de pixel art (Aseprite, Krita) en esta sesión. El dibujo se hizo con un script de primitivas, píxel a píxel. Es deliberado y editable, pero no tiene el trazo orgánico de un artista con tableta.
- El `.ora` se abre en Krita o GIMP para retocar a mano. Aseprite no importa `.ora`, pero sí las capas PNG de `03_master/capas/`.
- **Recomendación:** una pasada de retoque manual de un artista sobre las capas para los puntos 3–7 antes de la v02.

## Estado del proyecto

- No se modificó nada dentro de `Assets/` (el SHA-256 del original sigue igual).
- No se tocaron `.meta`, scripts, escenas, prefabs, `map.json`, `sprites.json` ni `ProjectSettings`.
- No se ejecutaron builders ni se entró en Play Mode.
- Todo el trabajo está en `ArtePiloto/` (fuera de `Assets/`; Unity no lo importa).
- `ProjectSettings.asset` ya figuraba como modificado antes de esta tarea.
