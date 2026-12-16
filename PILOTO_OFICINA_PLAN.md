# Piloto de unificación de pixel art: Oficina (Fase 1, preparación técnica)

Fecha: 21-11-2026 · Unity 6000.0.85f2 · Unity CLI 1.0.1 / Pipeline 1.0.1
Alcance: solo la Oficina. No se modificó ningún recurso del proyecto (ver el final del informe).

**Leyenda:**
- **[C] Comprobado:** leído en un archivo, medido en el PNG o consultado en el Editor con Unity CLI.
- **[I] Inferencia:** deducido de datos comprobados, sin verificación directa.
- **[R] Recomendación.**

Unidades:
- **px GM:** píxeles del mapa original (32 px GM = 1 unidad de Unity).
- **px img:** píxeles de la imagen actual del fondo.
- **u:** unidades de mundo de Unity.

---

## 1. Resumen técnico del fondo original

| Dato | Valor | |
|---|---|---|
| Recurso | `sp_fondo_camaras` (un solo cuadro) | [C] |
| Ruta | `Assets/_Game/Art/Backgrounds/sp_fondo_camaras/sp_fondo_camaras_0.png` (2,77 MB) | [C] |
| GUID | `22656d2b2cbb46944a2bc879e357f07c` | [C] |
| Uso real en la Oficina | `map.json` → zona `"Oficina"`, `sprite: "sp_fondo_camaras"`. En el Editor, `/Mapa/Zonas/Zona Oficina` tiene un SpriteRenderer con ese GUID | [C] (`gameobject find` + `component get_properties`) |
| Resolución | 2816 × 1536 px (relación 1,833) | [C] |
| Formato | PNG, 32 bpp ARGB, totalmente opaco (0 % de píxeles transparentes o semitransparentes) | [C] |
| Colores únicos | 61 417 | [C] |
| Racha media horizontal de píxeles iguales | 1,76 px | [C] |
| Rejilla subyacente | **No existe.** Un análisis de periodicidad de bordes (k = 2…16, en escritorio, suelo y pared) da puntuaciones de 1,00–1,6 sin ningún pico estable. Visualmente hay "bloques" de unos 5–6 px img irregulares y difuminados | [C] |
| Composición | Una sola imagen: pared, suelo, escritorio, monitores, literas, taquillas, carteles, puertas (huecos), cables, silla y papeles están pintados en el fondo | [C] (inspección visual) |
| Escala en Unity | `localScale` (1,08700275; 1,15169263; 1), **no uniforme**: el píxel se estira un 6 % más en vertical | [C] |
| Posición | (−4,03125; 3,71875) u = (−129; −119) px GM; pivote arriba a la izquierda (0, 1) | [C] |
| Tamaño en el mundo | 3061 × 1769 px GM = **95,66 × 55,28 u** (= rectángulo de la zona) | [C] |
| Material | `Sprite-Lit-Default` (recibe las Light2D) · `sortingOrder` −30000 · Draw Mode Simple | [C] |

**Importación (`.meta` y `ArtImportSettings.cs`) [C]:**

| Ajuste | Valor |
|---|---|
| Sprite Mode | Single |
| PPU | 32 |
| Mesh | Full Rect |
| Pivote | Custom (0, 1), sale de `sprites.json` (`ox = oy = 0`) |
| Filter Mode | Point |
| Mipmaps | No |
| Wrap | Clamp |
| alphaIsTransparency | 1 |
| Plataforma por defecto | Máx. 4096, **sin compresión** (`textureCompression: 0`) |
| Android (override) | **Máx. 2048, ASTC 6×6, calidad 100** → en el móvil la imagen se reduce a 2048 × 1117 (72,7 %) y se comprime con pérdida |
| iOS (override) | Igual que Android |
| Standalone | Sin override |

`ArtImportSettings.OnPreprocessTexture` **vuelve a imponer** estos valores en cada importación de cualquier PNG que esté bajo `Assets/_Game/Art/`. Editar el `.meta` a mano no persiste. [C]

**Densidad actual en pantalla** (cámara principal ortográfica de tamaño 24, [C] en `Game.unity` y `GameSceneBuilder.cs:41` → 22,5 px de pantalla por unidad a 1080p):

| Elemento | Texel en u | px de pantalla por texel a 1080p |
|---|---|---|
| Fondo, eje X | 1,087 / 32 = 0,0340 | 0,76 |
| Fondo, eje Y | 1,152 / 32 = 0,0360 | 0,81 |
| Jugador (escala 4,3) | 0,1344 | 3,02 |
| Animatrónicos (escala 4,9) | 0,1531 | 3,45 |

[C] cálculo sobre valores comprobados.

---

## 2. Inventario de elementos

Abreviaturas: **F** = pintado en el fondo · **I** = GameObject o sprite independiente. Las posiciones se dan en px GM, salvo que se indique otra cosa.

| Elemento | Recurso / origen | F/I | Interacción | Colisión | Script | ¿Adaptar? |
|---|---|---|---|---|---|---|
| Paredes (fondo metálico con remaches) | `sp_fondo_camaras` | F | — | Sí: `obj_pared` (paredes superiores 0–480, laterales x 32 y 2784, inferior y 1504) | — | Sí (fondo) |
| Suelo de baldosas | `sp_fondo_camaras` | F | — | — | — | Sí: rejilla de baldosas en texels enteros |
| Escritorio en L | `sp_fondo_camaras` | F | — | Sí: `obj_pared_2` (1376,640 544×32; 1920,640 192×480; 1344,448 y 2112,448) + `Fix_Oficina` (1323,641 591×188) | — | Sí; **conservar el contorno** |
| Silla de oficina | `sp_fondo_camaras` | F | — | Sí: `Colision_v9` (1631,821 170×150) | — | Sí |
| 6 monitores CRT (encendidos, pintados) | `sp_fondo_camaras` | F | — | Parte del muro del escritorio | 6 `Light2D` "Pantalla 1–6" ([C] `RoomLightsBuilder.cs:49-54`, en px img × escala de la zona) | Sí; las pantallas deben coincidir con las luces |
| Capa "pantallas apagadas" | `Art/Props/sp_pantallas_apagadas` (488 × 258, 4 colores, 70 % transparente) | I | — | No | `OfficeScreens` (se activa al cortarse las cámaras) | **Sí**: debe encajar píxel a píxel con los monitores nuevos |
| Teclado, ratón, PC torre, lámpara | `sp_fondo_camaras` | F | Teclado = zona del `CameraMonitor` | — | `Monitor de camaras` (`obj_pc_trigger` 1688,602, radio 14 u); `Light2D` "Lámpara de escritorio" (1881,600 px img) | Sí |
| Papeles, taza, notas | `sp_fondo_camaras` | F | — | — | — | Sí (simplificar) |
| Ventilador de escritorio | `Art/Props/sp_ventilador_escritorio` (4 cuadros de 96 × 120, 12 colores) | I | — | No | `DeskFan` + `AudioSource` (`OfficeDeskBuilder`; posición en px img 1352,468) | **Sí**: redibujar a la nueva densidad |
| Teléfono | `Art/Props/sp_telefono` (676 × 369, 5954 ARGB distintos, 94 % transparente, 1,3 % semitransparente) | I | Sí (`PhoneCall`, radio 14) | No | `PhoneCall` (`obj_telefono` 1408,608, escala 0,716 × 0,740) | **Sí** (PA-005) |
| Linterna (recogible) | `Art/Props/spr_linterna_item` (64 × 88) | I | Sí (`FlashlightPickup`, radio 3,4) | No | `FlashlightPickup` (`obj_linterna_pickup` 1888,1248) | Sí (escala) |
| Puerta al Arcade / al Comedor: hueco y marco | `sp_fondo_camaras` | F | — | Sí (`obj_pared` 800,0 288×416 y 2336,0 256×416) | — | Sí; **conservar hueco y umbral** |
| Cortina metálica (×2) | `Art/Props/sp_puerta_oficina` (96 × 118, 8 colores) estirada a 240 × 380 px GM | I | Sí | Tope invisible al cerrar | `OfficeDoor` (constantes `ShutterTopGm` 144,7, `ShutterHeightGm` 380, centros x 941,7 / 2470,5) | Sí: hoy se estira de forma no uniforme (×2,5 × ×3,2) |
| Placa de la puerta (×2) | `Art/Props/sp_interruptor_puerta` (2 cuadros de 80 × 136, ~2900 colores) | I | Sí (`DoorPlate`, radio 4) | No | `DoorPlate`; alineada con la caja de interruptor pintada (`PlateCenterGm` 324) | **Sí** (PA-005) |
| Pasos de las puertas | `map.json` `obj_warp` (800,416 y 2336,416) | I (lógico) | Sí | Trigger | `Warp` | No (sin gráfico) |
| Literas / camas (×2) | `sp_fondo_camaras` | F | — | Sí: `obj_pared_2` en x 64 (480–1376) + `Fix_Oficina` + `Relleno_huecos` | — | Sí |
| Taquillas (×2) | `sp_fondo_camaras` | F | — | Sí (`obj_pared` 352,0 256×608) | — | Sí |
| Carteles WARNING (×3), señales de peligro (×2) | `sp_fondo_camaras` | F | — | — | — | Sí: el texto debe reinterpretarse (no es legible a la nueva densidad) |
| Caja de interruptor y LED de pared | `sp_fondo_camaras` | F | — | — | `Light2D` "LED de pared" (1177,352 px img) | Sí; mantener la posición |
| Cables del techo | `sp_fondo_camaras` | F | — | — | — | Sí |
| Escondite | Sin sprite (`obj_escondite` 1920,896, junto al escritorio en L) | I (lógico) | Sí (`HidingSpot`, radio 3,4) | — | `HidingSpot` | No; el dibujo debe seguir "sugiriendo" el escondite [I] |
| `obj_sistema_camaras` | `map.json` (2800,−24) | — | — | — | Ningún caso en `GameSceneBuilder`: se ignora | No [C] |
| Ventiladores de techo | **No existen** en la Oficina | — | — | — | — | — [C] |

Rutas de los props: `Assets/_Game/Art/Props/<nombre>/<nombre>_<n>.png`. Hay copias antiguas en `Assets/_Game/_backup_arte/antes_v8/Props/` (teléfono, linterna, puerta, placa). [C]

---

## 3. Mapa de recursos y dependencias

```
map.json ─ zona "Oficina" (sprite, x, y, w, h, sx, sy) ──► GameSceneBuilder (líneas 78-87)
   │                                                        └─ "Zona Oficina": posición = Gm(x + ox·sx, y + oy·sy), escala = (sx, sy)
   ├─ instances (Instancia_Camaras, Fix_Oficina, Colision_v9, Relleno_huecos) ─► paredes, obstáculos, pasos,
   │                                                        escondite, teléfono, monitor y linterna (en px GM)
sprites.json ─ w, h, ox, oy ──► ArtImportSettings (pivote) y GameSceneBuilder (offset)
OfficeDeskBuilder ─ px img × (sx, sy) de la zona ──► Pantallas del escritorio, Ventilador
RoomLightsBuilder ─ px img × (sx, sy) de la zona ──► 6 luces de pantalla, lámpara y LED
GameSceneBuilder.BuildOfficeDoor ─ px GM fijos ──► cortinas, placas, topes y umbral
GameUiBuilder:399 ─ BuilderUtil.First("sp_fondo_camaras") ──► TutorialView.bgOffice
TutorialView:271/350 ─ recortes normalizados sobre 2816 × 1536 ──► fondo de los pasos 1 y "puertas" del tutorial
```

**Referencias al GUID del fondo [C]:** solo `Assets/_Game/Scenes/Game.unity`, en 2 sitios: el SpriteRenderer de la zona (línea 17604) y `TutorialView.bgOffice` (línea 40105). Ningún prefab ni otra escena lo usa. `BuilderUtil.First` busca por **nombre de carpeta**: `Art/{Characters|Backgrounds|Props}/<nombre>/<nombre>_0.png`.

**Dependencias que se rompen al sustituir el fondo:**

| Dependencia | Qué se rompe | Gravedad |
|---|---|---|
| Colisionadores de `map.json` (px GM) | Si el nuevo dibujo mueve paredes, escritorio, literas, taquillas o silla, el jugador choca con cosas invisibles o atraviesa muebles | Alta [C] |
| Constantes de puerta (`ShutterTopGm`, `ShutterHeightGm`, centros, `PlateCenterGm`) | La cortina y la placa dejan de encajar con el hueco y la caja pintados | Alta [C] |
| `OfficeDeskBuilder` y `RoomLightsBuilder` (px img × escala de zona) | **Si cambia la resolución o la escala**, el ventilador, la capa de pantallas y las 8 luces se desplazan, y los overlays se agrandan, porque heredan la escala de la zona | Alta [C] |
| `sp_pantallas_apagadas` | Debe coincidir exactamente con las pantallas pintadas | Alta [C] |
| `TutorialView` (recorte normalizado) | Sigue funcionando si el nuevo fondo cubre el mismo rectángulo de la zona: las coordenadas normalizadas de cada elemento no cambian. El encuadre del paso "puertas" (`DoorX`, `DoorTop`…) debe revisarse visualmente | Media [I] |
| `GameUiBuilder:399` (por nombre) | Con un sprite de nombre nuevo, el tutorial seguirá mostrando el fondo viejo si no se actualiza | Media [C] |
| `ArtImportSettings` (Android: 2048 + ASTC 6×6) | Comprimiría con pérdida un fondo pixel art; los bloques de 6×6 no se alinean con la rejilla | Alta en Android [C/I] |
| Regenerar la escena con los builders | Todo cambio hecho a mano en `Game.unity` se pierde; la integración duradera tiene que pasar por `map.json`, `sprites.json` y los builders | Alta [C] |

---

## 4. Estado actual de importación y renderizado

- **Editor/PC [C]:** textura completa de 2816 × 1536, sin compresión (~17 MB en memoria RGBA32 [I]), Point y sin mipmaps. Se ve **reducida**: 0,76–0,81 px por texel. Con Point, al reducir se saltan píxeles de forma irregular y aparece parpadeo cuando la cámara se mueve (PA-016).
- **Android [C]:** override a 2048 (reescalado no entero al importar) + ASTC 6×6, que añade pérdida a lo anterior. Lo que se ve en el Editor no es lo que se ve en el móvil.
- **Iluminación [C]:** el fondo usa `Sprite-Lit-Default`. La oscuridad, la lámpara, las pantallas y la linterna son Light2D, no están pintadas, así que el fondo nuevo tiene que funcionar bajo esas luces. Hay además un postprocesado global (viñeteado, contraste +10, saturación −12).
- **Posición fraccionaria [C]:** `followSharpness` de la cámara y posiciones continuas; no hay Pixel Perfect Camera.

---

## 5. Especificación propuesta del nuevo pixel art [R]

### 5.1 Resolución lógica: **704 × 407 px, píxel cuadrado**

Cómo se obtienen las cifras:

1. **Rectángulo de la sala:** 95,66 × 55,28 u [C].
2. **Densidad de referencia, los personajes:** el texel del jugador mide 0,1344 u y el de los animatrónicos 0,1531 u [C]. La alternativa A de la auditoría propone "unos 3–4 px de pantalla por texel, ~700 × 384".
3. **Ancho:** 2816 / 4 = **704** texels. Un texel nuevo equivale a 4 px img actuales en horizontal, así que t = 95,66 / 704 = **0,13588 u** (= 4,348 px GM).
4. **Alto con píxel cuadrado:** 55,28 / 0,13588 = 406,8 → **407** texels. El rectángulo resultante mide 55,30 u, solo 0,02 u (0,15 texel) más que la zona.
5. **Densidad en pantalla:** 0,13588 u × 22,5 px/u = **3,06 px por texel a 1080p**. Es un **1,1 % más que el jugador (3,02)** y un 11 % menos que los animatrónicos (3,45). La escala común de los personajes queda pendiente (etapa 3 de la auditoría).
6. **Por qué 407 y no 384:** el fondo actual se muestra estirado un 6 % en vertical (sy/sx = 1,0595). Un lienzo de 704 × 407 con píxel cuadrado reproduce **exactamente las proporciones que el jugador ve hoy**, y elimina PA-010.

Alternativas descartadas:
- **704 × 384 con la escala no uniforme actual:** mantiene píxeles 6 % rectangulares.
- **Densidad de animatrónico (625 × 361):** se aleja del jugador, que es lo que más pantalla ocupa con el fondo.

### 5.2 Relación textura ↔ mundo y PPU

- **PPU se queda en 32.** `ArtImportSettings` lo fuerza para todo lo que esté en `Art/` [C].
- La densidad se obtiene con una **escala de zona uniforme** `sx = sy = 0,13588 × 32 = 4,348`. Ese valor va en `map.json`, y `sprites.json` pasa a `w = 704, h = 407`.
- Así no hay que tocar el importador para el PC. Un PPU de 7,36 con escala 1 sería equivalente, pero exigiría una excepción en `ArtImportSettings`.
- **Regla de píxel cuadrado:** `sx == sy` en la zona y en todos los overlays de la Oficina. Prohibido estirar sprites con escala no uniforme (hoy lo hacen la cortina y el fondo).

### 5.3 Overlays e independientes a la misma densidad (tamaño lógico objetivo)

| Recurso | Hoy | Objetivo (texels) | Fundamento |
|---|---|---|---|
| `sp_pantallas_apagadas` | 488 × 258 a escala de zona | **122 × 68** | 488 × 1,087 / 4,348 ; 258 × 1,152 / 4,348 |
| `sp_ventilador_escritorio` (4 cuadros) | 96 × 120 | **24 × 32** | mismo cálculo |
| `sp_puerta_oficina` (cortina) | 96 × 118 estirada a 240 × 380 px GM | **55 × 87** a escala uniforme | 240 / 4,348 ; 380 / 4,348 |
| `sp_interruptor_puerta` (2 cuadros) | 80 × 136 a 0,8 | **~15 × 25** | 80 × 0,8 × 1/32 / 0,13588 |
| `spr_linterna_item` | 64 × 88 a 1 | **~15 × 20** | 2,0 u / 0,13588 ; 2,75 u / 0,13588 |
| `sp_telefono` | 676 × 369 a 0,716 × 0,740 (94 % vacío) | Recortar al contenido y redibujar a texel 0,13588 | PA-005 |

Que esos objetos interactivos se redibujen ya en el piloto o se dejen para la etapa 6 es una decisión pendiente (ver §9).

### 5.4 Paleta

- **Paleta de sala de ≤ 48 colores**, más hasta 8 reservados para acentos (pantallas, señales, LED). Los personajes usan 11–40 colores y el menú pixel art 64 [C, auditoría].
- **Por material, de 3 a 4 tonos** (sombra, base, luz y, si hace falta, un brillo): metal de pared, baldosa, metal del escritorio, plástico de los CRT, tela de las literas, papel y madera de la puerta.
- **Temperatura:** corregir PA-009 (la Oficina es más plana y de otra temperatura). Gris verdoso desaturado y sucio, coherente con Mantenimiento y Almacén. No calentar la imagen a mano: la lámpara ya es una Light2D.
- **Sin negro puro de relleno.** El tono más oscuro es un gris verde muy oscuro; el negro solo se usa en los huecos de las puertas.

### 5.5 Contornos

- **Muebles e interactivos** (escritorio, CRT, literas, taquillas, marcos de puerta): contorno de 1 px con el tono más oscuro del material ("sel-out"). No negro uniforme, para que los personajes, con contorno casi negro [C, auditoría], destaquen sobre el fondo.
- **Suelo y pared:** sin contorno. Las juntas de baldosa son líneas de 1 px a dos tonos y las placas de pared llevan remaches de 1 px.
- **Sin antialiasing manual en los bordes** y sin alfa semitransparente: el fondo es opaco.

### 5.6 Sombreado y dithering

- Sombreado **por bloques, de 2 a 4 tonos**, con luz principal fija (arriba a la izquierda, coherente con la perspectiva 3/4) [I sobre el original].
- Las sombras de contacto (bajo el escritorio, las literas y la silla) van con 1 tono más oscuro, sin degradado.
- **Dithering solo en superficies grandes** (suciedad del suelo, manchas de pared, el viñeteado de los bordes de la sala), con patrón ordenado de 2×2 entre **dos tonos contiguos** de la paleta. Nunca en objetos pequeños, interactivos ni en las pantallas.
- **Sin degradados suaves.** La "estática" de los CRT se hace como un patrón de ruido de 1 texel con 2–3 tonos.

### 5.7 Nivel de detalle

**Se conserva** la distribución y la posición de cada elemento (±1 texel = ±4,35 px GM, ver §8): 2 puertas, 6 CRT, escritorio en L, silla, lámpara, torre, teclado, 2 literas, 2 taquillas, 5 carteles o señales, caja con LED, cables, papeles y taza.

**Se reinterpreta:**
- texto de los carteles: "WARNING" con una fuente de 3–5 px o solo el pictograma;
- teclas del teclado: un patrón;
- papeles: 2–3 hojas legibles en lugar de muchas;
- suciedad: manchas grandes en lugar de ruido fino.

**Se elimina:** el ruido de alta frecuencia y los microdegradados.

### 5.8 Android

- Con 704 × 407 **no hay reescalado** (es menor que 2048).
- Formato recomendado **RGBA32 sin compresión: 704 × 407 × 4 ≈ 1,15 MB**, frente a ≈1,0 MB del ASTC 6×6 actual a 2048 × 1117 [I]. Tiene el mismo coste y no pierde nada. Como alternativa, ASTC 4×4 se compararía con medición.
- Requiere una regla en `ArtImportSettings` para los fondos pixel art (cambio de código **posterior**, no en esta fase).
- La densidad a 20:9 (≈20,7 px/u según la auditoría) da ≈2,81 px por texel: escala no entera, como hoy.

---

## 6. Estrategia de transformación no destructiva [R]

1. **Espacio de trabajo fuera de `Assets/`**, para que Unity no lo importe: `ArtePiloto/Oficina/`
   - `00_original/`: copia de solo lectura de `sp_fondo_camaras_0.png`, con su hash SHA-256 anotado.
   - `01_registro/`: plantilla de 704 × 407 generada desde `map.json` y los builders. Lleva los rectángulos de colisión, los huecos de las puertas, el umbral, las placas, las 8 luces, el rectángulo de las pantallas, el ventilador, el teléfono, la linterna y el escondite, convertidos a texels.
   - `02_referencia_reducida/`: reducción automática a 704 × 407, **marcada como referencia de trabajo**, nunca como resultado.
   - `03_master/`: archivo por capas (pared, suelo, muebles, CRT, detalles, dithering).
   - `04_export/`: PNG final de 704 × 407, más los overlays a su tamaño.
   - `05_comparativas/`: antes y después.
2. **Comparación antes/después fuera de Unity:** las dos imágenes a la escala de pantalla real (original ×0,78 y nueva ×3 en vecino más cercano, recortes de 1920 × 1080), más el overlay de registro y un recorte ×6 del escritorio.
3. **Comparación dentro de Unity sin persistir nada:**
   - Importar el PNG nuevo con **otro nombre**: `Art/Backgrounds/sp_fondo_oficina_px/sp_fondo_oficina_px_0.png`. Recibe Point y PPU 32 automáticamente.
   - En Play Mode, cambiar con `script eval` el sprite y la escala de `/Mapa/Zonas/Zona Oficina` (se revierte al salir de Play Mode).
   - Capturar la Game View antes y después con `capture game_view` en la misma posición de cámara.
4. **Integración duradera (tras aprobación):**
   - `map.json`: `sprite`, `sx = sy = 4,348`.
   - Nueva entrada en `sprites.json`.
   - Pasar las constantes de `OfficeDeskBuilder` y de las 8 luces de la Oficina de px img a **px GM**, para que no dependan de la resolución del fondo.
   - Redibujar los overlays.
   - Actualizar `GameUiBuilder:399`.
   - Regla de Android en `ArtImportSettings`.
   - Regenerar la escena con el builder.
   - Todo en **un solo commit** en una rama `piloto/oficina-pixel`.
5. **Vuelta atrás:** el original y su GUID nunca se tocan. Volver es revertir ese commit y regenerar la escena; no cambia ninguna mecánica.
6. **Verificación de referencias y metadatos:**
   - el GUID original sigue existiendo y nada lo referencia por error;
   - el `.meta` nuevo tiene Point, PPU 32, sin mipmaps, con el override de Android correcto y sin reescalado;
   - `console status` sin errores y sin mensajes `[Alfredo] Falta…` del builder.
7. **Pruebas:**
   - **PC:** 1920 × 1080 y 1280 × 720.
   - **Android:** 2400 × 1080. Tamaño importado, memoria de textura, ausencia de artefactos, FPS y parpadeo al mover la cámara.

---

## 7. Riesgos técnicos

| Riesgo | Prob. | Impacto | Mitigación |
|---|---|---|---|
| Desalinear el dibujo y los colisionadores, puertas o luces | Alta | Alto | Plantilla de registro (§6.1) y criterio de ±1 texel |
| Los overlays heredan la escala de la zona y se agrandan ×4 | Segura si no se adaptan | Alto | Redibujar a la nueva densidad y pasar las constantes a px GM |
| `ArtImportSettings` impone ASTC 6×6 en Android | Segura | Medio-alto | Regla específica para fondos pixel art (código, fase posterior) |
| Parpadeo y "reptado" de píxeles con escala no entera (~3,06 px) y cámara fraccionaria | Alta | Medio | Aceptarlo en el piloto y evaluar Pixel Perfect Camera o ajuste a la rejilla en la etapa 4 global (PA-013/016) |
| Contraste con personajes todavía a escalas distintas (4,3 / 4,9) | Segura | Medio | Documentarlo; lo resuelve la etapa 3 |
| Resultado "de filtro" por partir de la reducción automática | Media | Alto | La reducción solo sirve de calco; se exige limpieza a mano (§8) |
| El tutorial muestra el fondo viejo o mal encuadrado | Media | Bajo | Actualizar `GameUiBuilder:399` y revisar los dos pasos del tutorial |
| Una regeneración de escena posterior borra cambios manuales | Media | Medio | Integrar solo por datos y builders |
| Bajo las Light2D, la paleta nueva se ve distinta que en el PNG | Media | Medio | Validar siempre en Game View con luz y en apagón |

---

## 8. Criterios objetivos de aprobación del piloto

Cada criterio se comprueba con una medición o una prueba concreta.

1. **Lienzo:** exactamente 704 × 407 px, opaco y con 0 % de alfa semitransparente.
2. **Paleta:** ≤ 48 colores en total, más ≤ 8 de acento, medidos por script.
3. **Rejilla real:** ≤ 10 % de píxeles "huérfanos" (sin ningún vecino de 4 con el mismo color) y ningún degradado de más de 3 escalones de un solo nivel seguidos.
4. **Registro:** cada colisionador, hueco de puerta, umbral, placa, luz, ventilador, teléfono, linterna y escondite queda a ±1 texel (±4,35 px GM) de su elemento dibujado. Se comprueba superponiendo la plantilla.
5. **Densidad:** escala de zona uniforme (`sx == sy`) y ≈3,0 px por texel a 1080p (±5 %).
6. **Overlays:** `sp_pantallas_apagadas` y el ventilador a la misma densidad y alineados sin costuras visibles al apagar las cámaras.
7. **Juego intacto:** las mismas colisiones (recorrer el perímetro y el escritorio), las puertas abren y cierran, el monitor, el teléfono, la linterna y el escondite responden en los mismos radios, y no hay errores ni advertencias en Console.
8. **Android:** textura importada a 704 × 407 sin reescalar, sin artefactos de compresión y con memoria de textura ≤ a la actual.
9. **Revisión visual:** en comparación ciega antes/después a 1080p, el equipo reconoce la misma habitación y la nueva se lee como pixel art a la escala de los personajes.
10. **Vuelta atrás probada:** revertir el commit y regenerar la escena devuelve el fondo original sin diferencias funcionales.

---

## 9. Secuencia recomendada de implementación

| Paso | Contenido | Tipo |
|---|---|---|
| 0 | **Decisiones:** aprobar 704 × 407 y texel 0,13588 u; decidir si los props interactivos (teléfono, placa, linterna) entran en el piloto o en la etapa 6; decidir el formato de Android (RGBA32 o ASTC 4×4) | Decisión |
| 1 | Crear `ArtePiloto/Oficina/` y la copia del original con su hash | Archivo |
| 2 | Generar la plantilla de registro de 704 × 407 desde los datos | Script fuera del proyecto |
| 3 | Reducción de referencia y bloqueo de la paleta de sala (≤ 48 colores) | Arte |
| 4 | Master a mano por capas: estructura (pared, suelo, huecos) → muebles → CRT y luces → detalles → dithering | Arte manual |
| 5 | Overlays: `sp_pantallas_apagadas` (122 × 68) y ventilador (24 × 32 × 4 cuadros) | Arte manual |
| 6 | Comparativas fuera de Unity y revisión del equipo, con los criterios 1–5 | Revisión |
| 7 | Importar con nombre nuevo y hacer el A/B en Play Mode con `script eval` y captura de la Game View (no persiste) | Prueba |
| 8 | Integración en rama: datos, constantes en px GM, regla de Android, tutorial y regeneración de escena | Código y datos |
| 9 | Pruebas en PC y Android y criterios 6–10 | Prueba |
| 10 | Aprobación del piloto; las reglas validadas se pasan a las otras 9 salas | Decisión |

---

**Recursos no modificados.** Esta fase no modificó ni creó recursos del proyecto: ni PNG, `.meta`, scripts, escenas, prefabs, `map.json` o `ProjectSettings`. Los únicos comandos de Unity CLI ejecutados fueron de solo lectura (`gameobject find`, `component get_properties` y las ayudas). No se entró en Play Mode ni se ejecutaron builders. Las vistas previas para la inspección visual se generaron fuera del proyecto, en la carpeta temporal de la sesión. `ProjectSettings/ProjectSettings.asset` ya aparecía modificado antes de esta tarea y sigue sin tocarse.
