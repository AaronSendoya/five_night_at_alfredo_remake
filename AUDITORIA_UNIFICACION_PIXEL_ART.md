# Auditoría de unificación del pixel art

Proyecto: Five Nights at Alfredo's (`D:\Principal\RealidadVirtual\five_nights_at_Alfredo`)
Fecha: 20/11/2026. Tipo: diagnóstico de solo lectura. No se modificó ningún archivo del proyecto; este informe es el único archivo creado.

Convenciones:
- **[C]** comprobado: viene de un archivo, de un valor o de una medición.
- **[I]** inferido: se deduce de datos comprobados.
- **[NV]** no verificado.
- **px/texel**: cuántos píxeles de pantalla ocupa un píxel del dibujo. Si vale 1, es nítido 1:1. Si vale menos de 1, el dibujo se reduce y se pierden píxeles. Si vale entre 1 y 2 o no es entero, los píxeles salen de tamaños desiguales.

---

## 1. Resumen ejecutivo

El juego no tiene hoy un solo lenguaje de pixel art. Tiene tres capas, y cada una funciona a una densidad y con una técnica distintas:

1. **Fondos de sala.** Son ilustraciones de alta resolución que imitan pixel art, pero no están dibujadas sobre una rejilla. Tienen entre 20 000 y 195 000 colores distintos por imagen, degradados suaves y casi ningún píxel repetido en bloque. En pantalla se ven a unos 0,7–1 px/texel.
2. **Personajes y animatrónicos.** Son pixel art real: de 11 a 40 colores por cuadro, contorno oscuro y bloques limpios. En pantalla se ven a unos 3–4,5 px/texel, es decir, con píxeles entre 4 y 5 veces más grandes que los del fondo.
3. **Objetos y UI.** Mezclan ambas cosas. Unos objetos son pixel art limpio y otros son imágenes suavizadas o reducidas. En la UI conviven un kit pixel art coherente ("Industrial") con íconos vectoriales suavizados, un minimapa de líneas finas, un cheque ilustrado y un periódico en JPEG.

Esa diferencia de densidad, sumada a que los fondos no son pixel art en rejilla, es la causa principal de que el juego se vea como una mezcla de recursos de origen distinto. Ningún ajuste de importación lo corrige por sí solo. Hay que decidir una densidad objetivo y adaptar los fondos o los personajes a ella (ver sección 9).

Hallazgos: **22**. Por severidad: **2 críticos, 6 altos, 9 medios, 5 bajos**.

Las tres decisiones que bloquean todo lo demás están en la sección 12:
- qué densidad de píxel adoptar;
- qué hacer con los 10 fondos;
- si la UI se lleva completa al kit Industrial.

---

## 2. Alcance y método de auditoría

**Qué se revisó [C]:**
- `Packages/manifest.json`, `packages-lock.json` y `ProjectSettings` (ProjectVersion, Quality, Player, EditorBuildSettings).
- Los `.meta` de las 372 texturas de `Assets/_Game/Art` y `Assets/_Game/UI`, más `Assets/Resources/imagen de inicio.jpeg`.
- El código que fija la importación y la escala:
  - `Editor/ArtImportSettings.cs`, `Editor/BuilderUtil.cs`, `Editor/UiSkin.cs`, `Editor/PaycheckBuilder.cs`, `Editor/SpringtrapBuilder.cs`, `Editor/AlfredoBuildMenu.cs`;
  - `Editor/GameSceneBuilder.cs`, `Editor/GameUiBuilder.cs`, `Editor/PostFxBuilder.cs`;
  - `Scripts/World/ZoneCamera.cs`, `Scripts/Player/SpriteMotion.cs`.
- Las escenas `Game.unity` y `Menu.unity`: cámara y CanvasScaler.
- `Data/map.json` (zonas y escalas) y `DefaultVolumeProfile.asset`.
- **Medición de imágenes** con un script Python de solo lectura: tamaño, número de colores únicos, proporción de alfa semitransparente, saturación media, luminancia y repetición de píxeles idénticos contiguos (sirve para detectar si hay rejilla de pixel art).
- **Inspección visual** de 43 archivos copiados fuera del proyecto: fondos, sprites, objetos, UI y capturas.

**Capturas:**
- 4 capturas antiguas de `Capturas/` (9/11/2026, con el HUD anterior).
- 6 vistas nuevas tomadas hoy en modo Play del editor: menú, periódico, Oficina, Escenario con los 4 animatrónicos, mapa de ventilaciones y Comedor. Se tomaron en la vista Game con "Free Aspect" y no se guardaron como archivos.

**Qué no se hizo:**
- No se reimportó nada ni se ejecutaron "Construir escenas" o "Compilar APK".
- No se probó en un teléfono.
- El modo Play guarda datos de juego en PlayerPrefs (registro de Windows), no en el proyecto. Se jugó la noche 1, lo que no baja el progreso desbloqueado. El aprendizaje de Fausto pudo registrar algunas muestras.

**Cálculo de px/texel [I]:** usa la lógica real de `ZoneCamera.Apply`, `orthographicSize = min(24, alto_sala/2, ancho_sala/2/aspecto)`, con salas de unas 92 × 48 unidades (`map.json`).

| Pantalla | Tamaño de cámara | Píxeles por unidad |
|---|---|---|
| 1920×1080 (16:9) | 24 | 22,5 |
| 2400×1080 (20:9) | ≈20,7 | ≈26,1 |

---

## 3. Estado general de coherencia visual

### 3.1 Densidad en pantalla por familia

| Familia | Texel en unidades | px/texel a 1080p 16:9 | px/texel a 2400×1080 | Fuente |
|---|---|---|---|---|
| Fondos de sala (editor/PC) | 1/32 × escala 1,0–1,15 ≈ 0,031–0,036 | 0,70–0,81 | 0,82–0,94 | `map.json` sx/sy, PPU 32 [C] |
| Fondos de sala (Android, reducidos a 2048) | ≈0,045 | ≈1,0 | ≈1,17 | override Android 2048 [C] |
| Jugador (escala 4,3) | 0,134 | 3,02 | 3,51 | `PlayerScale` [C] |
| Alfredo, Matilda, Bongo, Rufus (escala 4,9) | 0,153 | 3,45 | 4,00 | `AnimatronicScale` [C] |
| Fausto (4,9 × 1,12) | 0,172 | 3,86 | 4,48 | `GameSceneBuilder:449` [C] |
| Shadow Alfredo (7,6) | 0,238 | 5,34 | 6,20 | `ShadowScale` [C] |
| Teléfono (676 px, escala 0,716) | 0,022 | 0,50 | 0,58 | `map.json` [C] |
| Panel (200 px) y rejilla de ventilación (120 px), escala 1 | 0,031 | 0,70 | 0,82 | [C] |
| Fusible en el panel (30×80 px, escala 0,8) | 0,025 | 0,56 | 0,65 | [C] |
| UI Industrial (`UiSkin.Px` = 4, referencia 1920×1080, ajuste por alto) | — | 4,0 | 4,0 | [C]; a 720p baja a 2,67 [I] |

**Lectura.** En una misma sala conviven píxeles de pantalla de unos 0,5, 0,7, 3,0, 3,5, 3,9 y 5,3 px. En el pixel art coherente lo normal es una sola densidad, o como mucho dos con intención clara (por ejemplo, UI más grande). Ningún valor es entero, salvo la UI a 1080p.

### 3.2 Valoración por categoría

| Categoría | Coherencia interna | Encaje con el resto |
|---|---|---|
| Animatrónicos originales (4) | Alta | Baja respecto a los fondos |
| Jugador | Media (estilo de rostro y proporciones distintos) | Media |
| Fausto | Media (más colores y saturación) | Media |
| Fondos de sala (10) | Media-baja (el Comedor y la Sala clausurada se desvían) | Baja |
| Objetos | Baja (dos técnicas mezcladas) | Baja |
| UI Industrial | Alta | Alta entre sí |
| UI heredada (íconos 128 px, minimapa, cheque, periódico, tutorial) | Baja | Baja |

---

## 4. Hallazgos visuales

### 4.1 Escala y densidad de píxel

**PA-001. Densidad mezclada entre fondos y personajes**
- **Severidad:** crítica. **Confianza:** alta.
- **Categoría:** escala.
- **Elemento afectado:** todos los fondos de sala frente a todos los personajes.
- **Ubicación:** `GameSceneBuilder.cs:19-24` (`PlayerScale 4.3`, `AnimatronicScale 4.9`, `ShadowScale 7.6`), `ArtImportSettings.cs` (PPU 32) y `map.json`.
- **Observación:** el píxel de un personaje mide entre 4,3 y 7,6 veces el píxel del fondo.
- **Evidencia:**
  - la tabla 3.1 [C];
  - la captura del Escenario de hoy: los animatrónicos se ven en bloques gruesos sobre un telón y una tarima de detalle fino.
- **Impacto:** es la causa principal de que personajes y salas parezcan de juegos distintos.
- **Recomendación preliminar:** fijar una densidad objetivo y llevar los fondos o los personajes a ella (sección 9).

**PA-003. Los personajes no comparten escala entre sí**
- **Severidad:** alta. **Confianza:** alta.
- **Categoría:** escala.
- **Elemento afectado:** jugador (4,3), animatrónicos (4,9), Fausto (5,49) y Shadow (7,6).
- **Ubicación:** `GameSceneBuilder.cs:19,23,24,449`.
- **Observación:** el píxel del jugador es un 14 % más chico que el de los animatrónicos, y el de Fausto un 28 % más grande que el del jugador. Las escalas no son múltiplos entre sí.
- **Evidencia:** las constantes [C]. Las imágenes miden 32×52 (jugador), 48×47 aprox. (animatrónicos) y 32×32 (Shadow) [C].
- **Impacto:** cuando el jugador y un animatrónico están juntos, sus píxeles tienen tamaños distintos. Se nota en la persecución.
- **Recomendación preliminar:** si hay que ajustar tamaños, hacerlo en el dibujo, con más o menos píxeles, y mantener una escala común. No ajustarlo con la escala del Transform.

**PA-010. Fondos estirados de forma no uniforme**
- **Severidad:** media. **Confianza:** alta.
- **Categoría:** escala.
- **Elemento afectado:**
  - Oficina: 1,087 × 1,152;
  - Comedor: 1,068 × 1,0625;
  - Mantenimiento: 1,091 × 1,0625;
  - Escenario: 1,045 × 1,042;
  - el resto: 1,045 × 1.
- **Ubicación:** `map.json`, campos sx/sy de cada zona; se aplican en `GameSceneBuilder.cs:83`.
- **Observación:** la imagen se estira más en un eje que en el otro, así que los píxeles no son cuadrados.
- **Evidencia:** los valores [C].
- **Impacto:** suaviza o deforma el patrón de baldosas y repite filas o columnas al azar. Se percibe poco, por la iluminación.
- **Recomendación preliminar:** que la imagen del fondo mida lo mismo que la sala, para que la escala sea 1 × 1.

### 4.2 Píxeles y contornos

**PA-002. Los fondos no son pixel art en rejilla**
- **Severidad:** crítica. **Confianza:** alta en la medición y media en la percepción.
- **Categoría:** píxeles y nivel de detalle.
- **Elemento afectado:** los 10 fondos de sala.
- **Ubicación:** `Art/Backgrounds/*`.
- **Observación:** son imágenes de 2816 × 1536 (Cuarto secreto: 2816 × 1504) con muchísimos colores y sin bloques. Imitan la estética pixel con ruido y bordes duros, pero no tienen una rejilla.
- **Evidencia [C]:**

  | Fondo | Colores únicos | Racha mediana de píxeles iguales |
  |---|---|---|
  | Escenario | 54 601 | 1 |
  | Almacén | 79 718 | 1 |
  | Arcade | 195 333 | 1 |
  | Cocina | 188 130 | 1 |
  | Despensa | 92 905 | 1 |
  | Sala clausurada | 79 956 | 1 (solo 33 % de píxeles vecinos casi iguales) |
  | Mantenimiento (`deposito`) | 93 307 | 1 |
  | Oficina (`camaras`) | 61 417 | 1 |
  | Comedor | 113 926 | 1 |
  | Cuarto secreto | 20 891 | 1 |

  Como referencia, los personajes tienen de 11 a 40 colores, y el fondo del menú pixel art, 64 colores con racha mediana de 3. En un recorte a 2× se ven degradados suaves (Comedor), escalones difuminados (Escenario) y pinceladas sin rejilla (Sala clausurada).
- **Impacto:** es justo la estética "genérica" que el prompt quiere evitar: ilustración que parece pixel art de lejos y deja de parecerlo de cerca. No afirmo cómo se produjeron las imágenes; solo describo síntomas medibles.
- **Recomendación preliminar:** reprocesar los fondos a una rejilla real y una paleta acotada, con limpieza manual (sección 9).

**PA-013. El movimiento deforma el pixel art**
- **Severidad:** media. **Confianza:** alta en el código y media en lo visual.
- **Categoría:** píxeles y renderizado.
- **Elemento afectado:** jugador y animatrónicos en juego.
- **Ubicación:** `SpriteMotion.cs:20-25`.
- **Observación:**
  - inclinación de 3° (`leanDegrees`);
  - aplastamiento de 0,12 al girar (`turnSquash`);
  - balanceo de 1 px;
  - posiciones continuas, sin ajuste a la rejilla.
- **Evidencia [C]:**
  - el propio comentario del código dice "rotar pixel art lo deforma";
  - `ConfigurePixelPerfect()` (que anula la inclinación y el aplastamiento) solo se usa en el corto de la noche 5 (`Night5Cinematic.cs:540`).
- **Impacto:** las filas de píxeles se dentan al inclinarse, las columnas cambian de ancho al aplastarse y los bordes "reptan" al desplazarse en fracciones.
- **Recomendación preliminar:** evaluar el modo de `ConfigurePixelPerfect` en el juego, y ajustar la posición visual al texel del personaje.

**PA-018. Píxeles sueltos en sprites de animatrónicos**
- **Severidad:** baja. **Confianza:** media.
- **Categoría:** píxeles.
- **Elemento afectado:**
  - `sp_foxy_caminar_frente`: mancha gris clara junto al pie izquierdo;
  - `sp_bonnie_caminar_frente_guitarra`: mancha roja junto a la pierna;
  - `sp_freddy_caminar_derecha/izquierda`: 1,8 % de alfa semitransparente.
- **Evidencia:**
  - hoja de sprites ampliada 6× [C];
  - alfa semitransparente de 0,7–1,8 % en varios cuadros de Bonnie, Chica, Foxy y Freddy [C].
- **Impacto:** poco visible a la distancia normal. El alfa a medias rompe el borde duro.
- **Recomendación preliminar:** confirmar si la mancha roja es sangre a propósito y limpiar el resto.

### 4.3 Paleta y color

**PA-011. Fausto se sale de la paleta de los animatrónicos**
- **Severidad:** media. **Confianza:** alta.
- **Categoría:** paleta.
- **Elemento afectado:** `sp_springbonnie_caminar_*`.
- **Observación:** usa de 106 a 146 colores por cuadro y tiene una saturación media de 0,81–0,86. Los demás animatrónicos usan de 11 a 40 colores con saturación de 0,23–0,78. Su contorno es marrón anaranjado, no casi negro.
- **Evidencia:** la medición [C] y la hoja de sprites.
- **Impacto:** se lee como dibujado por otra mano o reducido desde un original más grande.
- **Recomendación preliminar:** reducir su paleta a la de la familia, sin cambiar el diseño.

**PA-009. El Comedor y la Oficina tienen otra temperatura y otra técnica**
- **Severidad:** media. **Confianza:** alta.
- **Categoría:** paleta y estilo.
- **Elemento afectado:** `sp_pizzeria_comedor` y `sp_fondo_camaras`.
- **Observación:**
  - El Comedor tiene manteles celestes, un ajedrezado azul y degradados suaves. Es el fondo más saturado (0,40) y el más plano: el 87 % de los píxeles vecinos son casi iguales.
  - La Oficina también es más plana que el resto.
  - Las demás salas son pardas y verdosas, con suciedad y ruido.
- **Evidencia:**
  - la medición [C];
  - la captura del Comedor de hoy;
  - en `_backup_arte` hay un `sp_pizzeria_comedor_0.orig.png`, señal de que el fondo fue editado [C].
- **Impacto:** al cruzar al Comedor parece otro juego.
- **Recomendación preliminar:** igualar paleta y textura con el resto; no cambiar la distribución.

**PA-019. El menú usa versiones propias de los animatrónicos**
- **Severidad:** media. **Confianza:** alta.
- **Categoría:** paleta y detalle.
- **Elemento afectado:** `sp_menu_pixel` (1920×1080, 64 colores), que es una sola imagen con escenario y personajes.
- **Observación:** los animatrónicos del menú tienen otro dibujo y bloques de unos 16 px de pantalla. El escenario detrás es la misma ilustración fina, cuantizada.
- **Evidencia:** la captura del menú de hoy y la medición [C].
- **Impacto:** es la primera imagen del juego y ya mezcla dos densidades.
- **Recomendación preliminar:** decidir si el menú usa los sprites del juego ampliados a escala entera o si conserva un arte propio con densidad única.

**Nota sobre el postprocesado [C].** `PostFxBuilder` aplica a todo un viñeteado de 0,3, contraste +10, saturación −12 y un filtro levemente frío. Eso ya unifica un poco la temperatura. `DefaultVolumeProfile` tiene Bloom, aberración cromática, distorsión y grano en intensidad 0, así que no afectan.

### 4.4 Sombras e iluminación dibujada

**PA-014. Sombreado incompatible entre familias**
- **Severidad:** media. **Confianza:** media.
- **Categoría:** sombreado.
- **Elemento afectado:**
  - personajes: sombras por bloques de 2–3 tonos;
  - fondos: degradados suaves, sombras pintadas y suciedad difusa;
  - objetos suavizados (`sp_fusible_1` con brillo cian difuso, `sp_panel` con biselados suaves).
- **Evidencia:** las hojas de sprites y objetos, y el recorte a 2× de los fondos [C].
- **Impacto:** el volumen se lee con dos lógicas distintas.
- **Recomendación preliminar:** definir una regla: sombreado por bloques con 2–4 tonos por material y tramado (dithering) solo en superficies grandes.

Por diseño, la iluminación 2D deja casi todo muy oscuro. En las capturas de juego eso impide juzgar la paleta. Este informe evaluó los colores sobre los PNG originales, no sobre la imagen iluminada.

### 4.5 Nivel de detalle y acabado

**PA-005. Los objetos usan dos técnicas y densidades**
- **Severidad:** alta. **Confianza:** alta.
- **Categoría:** detalle y escala.
- **Elemento afectado:**

  | Grupo | Objetos | Características |
  |---|---|---|
  | Pixel art limpio | `sp_puerta_oficina`, `sp_puerta_lateral`, `sp_ventilador_escritorio`, `spr_linterna_item`, `sp_linterna_mano`, `sp_emergencia_luz` | De 3 a 14 colores |
  | Suavizados o reducidos | `sp_telefono` (4377 colores, 21 % de alfa a medias), `sp_fusible_0/1` (1550–1785 colores, 33–54 % de alfa a medias), `sp_interruptor` y `sp_interruptor_puerta` (2600–2900 colores), `sp_ventilation` (1385 colores), `spr_icon_vent`, `spr_bateria_ui` (72 % de alfa a medias) | Bordes y sombreado suaves |

- **Ubicación:** `Art/Props/*`.
- **Evidencia:** la medición y la hoja de objetos [C].
- **Impacto:** el teléfono, el panel y el fusible se ven más suaves y finos que la puerta o el ventilador de la misma Oficina.
- **Recomendación preliminar:** redibujar o reprocesar el grupo suavizado a la densidad objetivo.

**PA-017. Shadow Alfredo con dos tratamientos**
- **Severidad:** baja. **Confianza:** alta.
- **Categoría:** detalle.
- **Elemento afectado:**
  - sprite del mapa: `sp_shadow_*` de 32×32, 1–2 colores y escala 7,6, con los píxeles más grandes del juego;
  - susto: `UI/screamer_shadow_*` de 512×512, filtrado bilineal y halo morado.
- **Impacto:** es una silueta, así que se tolera, pero su escala no sigue ninguna regla.
- **Recomendación preliminar:** alinearlo con la escala común de personajes.

### 4.6 Consistencia entre categorías (incluida la UI)

**PA-006. Dos familias de íconos y un minimapa vectorial en la UI**
- **Severidad:** alta. **Confianza:** alta.
- **Categoría:** UI.
- **Elemento afectado:**
  - `UI/icon_*.png`: 13 íconos de 128 px con filtrado bilineal y forma suave, usados en el botón de acción del tutorial (`GameUiBuilder.cs:419-426`);
  - `UI/Industrial/icon_*.png`: 13 íconos de 17 px pixel art con filtro Point, usados en el HUD de juego;
  - `UI/minimapa.png`: 596×484, bilineal, de líneas finas y aspecto vectorial, usado en el monitor de cámaras y en el mapa de ventilaciones (`GameUiBuilder.cs:574,626`). Va dentro de un marco Industrial pixel art.
- **Evidencia:**
  - la comparación de la mano y el fusible en ambas versiones [C];
  - la captura del mapa de ventilaciones: marco y botones pixel, salas con líneas finas suaves.
- **Impacto:** la UI se ve armada con dos kits.
- **Recomendación preliminar:** llevar el tutorial a los íconos Industrial y redibujar el minimapa con la rejilla del kit (múltiplos de `Px`).

**PA-007. Pantallas completas fuera del lenguaje pixel**
- **Severidad:** media. **Confianza:** alta.
- **Categoría:** UI.
- **Elemento afectado:**
  - `UI/Cheque/cheque_pago.png`: 1448×737, bilineal, ilustración con letra manuscrita y textura de papel;
  - `Assets/Resources/imagen de inicio.jpeg`: periódico de 1600×900 en JPEG, bilineal y comprimido, con tipografías serif y animatrónicos pixel incrustados.
- **Evidencia:** los archivos y sus `.meta` [C], y la captura del periódico de hoy.
- **Impacto:** puede ser intencional, porque imitan un documento físico. Aun así el JPEG añade artefactos sobre el pixel art incrustado, y los textos usan tipografías distintas de Handjet.
- **Recomendación preliminar:** decidirlo (sección 12). Como mínimo, pasar el periódico a PNG sin pérdida.

**PA-008. Las imágenes del tutorial muestran la interfaz anterior**
- **Severidad:** media. **Confianza:** alta.
- **Categoría:** UI.
- **Elemento afectado:** `UI/Tutorial/tutorial_01…14.png` (960×504, bilineal, comprimidas y con 1024 como tamaño máximo por `BuilderUtil.TutorialSprite`).
- **Evidencia:** `tutorial_03` muestra el HUD antiguo: "Vidas: 3" en texto y botones redondos [C].
- **Impacto:** enseña una interfaz que ya no existe y con otro estilo.
- **Recomendación preliminar:** volver a capturarlas cuando la UI esté cerrada.

**PA-015. El tamaño de píxel de la UI solo es entero a 1080 px de alto**
- **Severidad:** media. **Confianza:** alta en el cálculo y media en lo visual.
- **Categoría:** UI y renderizado.
- **Elemento afectado:** kit Industrial (`UiSkin.Px` = 4) con CanvasScaler 1920×1080 y ajuste por alto (`Game.unity:74516-74521`).
- **Observación:**
  - a 720 px de alto, cada píxel del kit ocupa 2,67 px de pantalla; a 1440 px, 5,33;
  - el ícono del botón "grande" usa escala 5 mientras su carcasa usa 4 (`GameUiBuilder.cs:492`), así que hay dos tamaños de píxel en un mismo botón.
- **Impacto:** bordes de 2 y 3 px alternados en teléfonos que no son de 1080 px, y un ícono de píxel distinto a su marco.
- **Recomendación preliminar:** escala de UI entera por pantalla y misma escala en ícono y carcasa.

**PA-012. El jugador tiene otro estilo de rostro**
- **Severidad:** baja. **Confianza:** media.
- **Categoría:** detalle.
- **Elemento afectado:** `sp_player_*`.
- **Observación:** ojos grandes estilo anime, contorno parcialmente de color y proporción 32×52. Los animatrónicos usan contorno casi negro y caras de bloques.
- **Impacto:** es una diferencia de diseño que se puede justificar (humano frente a máquina). Hay que conservar el diseño; solo convendría igualar el tratamiento del contorno.

---

## 5. Hallazgos técnicos de Unity

### 5.1 Importación de texturas

**Antecedentes verificados [C]:**

| Antecedente | Estado actual |
|---|---|
| Unity 6000.0.85f2 | Se mantiene (`ProjectVersion.txt`) |
| URP 17.0.4 | Se mantiene (`manifest.json`) |
| Filtro Point y sin mipmaps | Cierto para `Art/` y `UI/Industrial`. **No** para `UI/icon_*`, el minimapa, `screamer_*`, el tutorial, el cheque, el periódico ni `Springtrap/`, que usan Bilinear |
| Cámara ortográfica y sin Pixel Perfect Camera | Se mantiene: `Game.unity` con tamaño 24, sin `PixelPerfectCamera` en ninguna escena |
| Fondos de 2816×1536 | Casi siempre. Excepciones: Cuarto secreto 2816×1504, `sp_fondo_menu_principal` 2400×1200, `sp_menu_pixel` 1920×1080, `sp_fondo_minijuego` 640×480 |
| Android puede reducir los fondos | Confirmado y empeorado: ver PA-004 |

**Tabla por familia [C]:**

| Familia | Nº | PPU | Filtro | Mipmaps | Compresión por defecto | Android |
|---|---|---|---|---|---|---|
| Art/Backgrounds | 18 | 32 | Point | No | Sin compresión, máx. 4096 | **Override: máx. 2048, ASTC 6×6, calidad 100** |
| Art/Characters | 160 | 32 | Point | No | Sin compresión | Sin override |
| Art/Props | 111 | 32 | Point | No | Sin compresión | Sin override |
| UI/Industrial | 50 | 100 | Point | No | Sin compresión | Sin override |
| UI/icon_*, minimapa, screamer_* | 17 | 100 | **Bilinear** | No | Sin compresión | Sin override |
| UI/Tutorial | 14 | 100 | **Bilinear** | No | Comprimida, máx. 1024 | Sin override |
| UI/Cheque | 2 | 100 | **Bilinear** | No | Comprimida | Override ASTC 4×4 en `cheque_pago` |
| Resources/imagen de inicio.jpeg | 1 | — | **Bilinear** | No | Comprimida | — |

**PA-021. Seis rutas de código distintas fijan la importación, y se reaplican solas**
- **Severidad:** media. **Confianza:** alta.
- **Categoría:** importación.
- **Ubicación:**
  - `ArtImportSettings` (AssetPostprocessor de `Art/`);
  - `BuilderUtil.UiSprite` (fuerza Bilinear) y `BuilderUtil.TutorialSprite`;
  - `UiSkin` (fuerza Point);
  - `PaycheckBuilder` (Bilinear);
  - `SpringtrapImportSettings` (Bilinear, 512);
  - `AlfredoBuildMenu.cs:168` (Bilinear).
- **Impacto:** cualquier cambio manual en el Inspector se pierde al reimportar o al reconstruir escenas. La unificación tiene que hacerse en estos scripts, no a mano.
- **Recomendación preliminar:** una sola fuente de verdad para la importación por familia.

**PA-022. Sprite Atlas**
- **Severidad:** baja (informativo).
- **Observación:** no hay ningún `.spriteatlas` [C]. No afecta a la nitidez. Si se añade más adelante, debe heredar Point, sin compresión y con relleno (padding) de 2 px o más.

### 5.2 Cámara y renderizado

**PA-016. Filtro Point con reducción**
- **Severidad:** media. **Confianza:** alta en el cálculo y media en lo visual.
- **Categoría:** renderizado.
- **Observación:** Point solo es nítido cuando el texel ocupa 1 px de pantalla o más. Aquí los fondos (0,70–0,94 en el editor), el teléfono (0,50), el fusible (0,56) y el panel y la rejilla (0,70) se ven reducidos con Point.
- **Ubicación:** tabla 3.1; `ZoneCamera.cs:89` (el tamaño de cámara cambia con el aspecto); `followSharpness` 8 (la cámara se desplaza en fracciones).
- **Impacto:** se pierden píxeles de forma irregular, y aparece parpadeo o "nieve" cuando la cámara se mueve o hace el paneo del monitor.
- **Recomendación preliminar:** resolver con la densidad objetivo (PA-001). No resolver con Bilinear, porque emborrona.

**Otros datos de renderizado [C]:**

| Dato | Valor |
|---|---|
| URP | MSAA 1 (desactivado), escala de render 1, sin filtro de reescalado |
| Calidad por defecto en Android | Nivel 2 ("Medium"), antialiasing 0 |
| Resolución de referencia | `defaultScreenWidth` 1920, `targetPixelDensity` 30, `resolutionScalingMode` 0 (desactivado) |

Ninguno de estos datos añade desenfoque por sí mismo.

### 5.3 Android y plataformas

**PA-004. En Android los fondos se reducen al 72,7 % y se comprimen con ASTC 6×6**
- **Severidad:** alta. **Confianza:** alta en la configuración; sin verificar en el dispositivo.
- **Categoría:** Android e importación.
- **Ubicación:** `ArtImportSettings.cs`, bucle de plataformas (`maxTextureSize = 2048`, `ASTC_6x6`), y el `.meta` de cada fondo (`buildTarget: Android`, `overridden: 1`).
- **Observación:**
  - 2816 → 2048 es una reducción no entera. Unity la hace con su filtro de reescalado al importar, no con Point, así que mezcla píxeles vecinos.
  - Después, ASTC 6×6 comprime en bloques de 6×6 con pérdida.
  - El editor muestra la textura completa sin comprimir, así que lo que se ve en el editor no es lo que se ve en el teléfono.
- **Impacto:** en el teléfono los fondos quedan más blandos, con posibles bloques de compresión en zonas oscuras y degradados. Es la familia que ya es menos "pixel".
- **Recomendación preliminar:** si los fondos pasan a una rejilla de menor resolución (alternativa A), caben sin reducción y sin compresión con pérdida. Si no, comparar ASTC 4×4 o RGBA32 con ese mismo tamaño.

### 5.4 Sprite Atlas y organización de recursos

**PA-020. Recursos sin uso o duplicados**
- **Severidad:** baja. **Confianza:** media.
- **Categoría:** organización.
- **Elemento afectado:**
  - `sp_fondo_menu_principal_0…4`: 5 imágenes de 2400×1200 con un render realista de Freddy. No aparecen en ningún builder, escena ni script [C por búsqueda].
  - `Assets/_Game/Springtrap/`: hojas Bilinear y una escena fuera de la compilación (`EditorBuildSettings` solo tiene Menu y Game) [C].
  - Íconos duplicados en `UI/` y en `UI/Industrial/`.
  - `_backup_arte/` en la raíz.
- **Impacto:** no se ven en el juego, salvo los íconos del tutorial, pero confunden la futura unificación.
- **Recomendación preliminar:** inventario de recursos activos antes de tocar el arte.

---

## 6. Análisis de capturas

| Captura | Qué muestra | Se ve coherente | Rompe la consistencia | Limitación |
|---|---|---|---|---|
| Menú (hoy) | `sp_menu_pixel` y el panel Industrial | El panel y la tipografía Handjet | Animatrónicos de bloque grueso sobre un escenario fino; diseños distintos de los sprites del juego (PA-019) | Free Aspect |
| Periódico (hoy) | `imagen de inicio.jpeg` | Tono sepia uniforme | JPEG, tipografías serif, pixel art incrustado a otra escala (PA-007) | — |
| Oficina (hoy) | Fondo Oficina, jugador, linterna y HUD Industrial | El HUD entre sí | Jugador a unos 3 px/texel frente a escritorio y monitores de detalle fino; teléfono más fino aún (PA-001, PA-005) | La iluminación oscurece casi todo |
| Escenario (hoy) | Los 4 animatrónicos y el telón | Los 4 animatrónicos entre sí | Bloques de unos 3,5 px frente a una tarima de detalle fino (PA-001) | Debug F5 y F8; Free Aspect |
| Mapa de ventilaciones (hoy) | Marco Industrial y minimapa | Marco, botones y barra de aire | Salas con líneas finas suaves (PA-006); el texto "ESTÁS AQUÍ" es diminuto | — |
| Comedor (hoy) | Fondo Comedor, jugador y botón de ventilación | Los botones Industrial | Paleta azul-celeste más saturada y plana (PA-009) | — |
| Capturas antiguas (`Capturas/captura_031908`, `033125`, `033300`, `033423`, del 9/11) | Arcade, Oficina, Oficina en apagón, Cuarto secreto | — | HUD y botones antiguos, ya reemplazados. Sirven para ver los fondos, no la UI actual | Desactualizadas |

**Discrepancia registrada.** El editor muestra los fondos a resolución completa y sin comprimir; el APK, reducidos y en ASTC 6×6 (PA-004). Ninguna captura de este informe representa el teléfono.

**Captura pendiente:** el monitor de cámaras. No se capturó; queda pendiente.

---

## 7. Inventario de inconsistencias por recurso o familia

| Familia o recurso | Hallazgos |
|---|---|
| 10 fondos de sala | PA-001, PA-002, PA-004, PA-010, PA-016; el Comedor y la Oficina además PA-009 |
| Jugador | PA-001, PA-003, PA-012, PA-013 |
| Alfredo, Matilda, Bongo, Rufus | PA-001, PA-003, PA-013, PA-018 |
| Fausto | PA-003, PA-011 |
| Shadow Alfredo | PA-003, PA-017 |
| Teléfono, fusibles, panel, interruptores, rejilla, ícono de ventilación, batería | PA-005, PA-016 |
| Puertas, ventilador, linterna | Coherentes entre sí; revisar solo su escala final |
| UI Industrial | PA-015 |
| Íconos de 128 px y minimapa | PA-006 |
| Cheque y periódico | PA-007 |
| Tutorial | PA-008 |
| Menú (`sp_menu_pixel`) | PA-019 |
| Importación (6 rutas) | PA-021 |
| Recursos sin uso o duplicados | PA-020, PA-022 |

---

## 8. Priorización de problemas

| ID | Severidad | Tipo | Resumen |
|---|---|---|---|
| PA-001 | Crítica | Global | Densidad 0,7 px/texel (fondos) frente a 3–4,5 (personajes) |
| PA-002 | Crítica | Global | Fondos sin rejilla: 20 000–195 000 colores, degradados |
| PA-003 | Alta | Familia | Escalas de personajes 4,3 / 4,9 / 5,49 / 7,6 |
| PA-004 | Alta | Riesgo Android | Fondos 2816 → 2048 + ASTC 6×6 |
| PA-005 | Alta | Familia | Objetos en dos técnicas y densidades |
| PA-006 | Alta | Familia (UI) | Dos kits de íconos y minimapa vectorial |
| PA-008 | Media | Específico (UI) | Tutorial con la interfaz antigua |
| PA-007 | Media | Específico (UI) | Cheque ilustrado y periódico JPEG |
| PA-009 | Media | Específico | Comedor y Oficina: otra paleta y técnica |
| PA-010 | Media | Familia | Fondos con escala no uniforme |
| PA-011 | Media | Específico | Paleta de Fausto |
| PA-013 | Media | Global | Inclinación, aplastamiento y subpíxel en movimiento |
| PA-014 | Media | Global | Sombreado incompatible |
| PA-015 | Media | Familia (UI) | Píxel de UI no entero fuera de 1080p; ícono grande a 5 frente a 4 |
| PA-016 | Media | Global | Point con reducción: parpadeo al moverse |
| PA-019 | Media | Específico | Menú con otra versión de los personajes |
| PA-021 | Media | Técnico | Importación repartida en 6 rutas |
| PA-012 | Baja | Específico | Estilo de rostro del jugador |
| PA-017 | Baja | Específico | Doble tratamiento de Shadow Alfredo |
| PA-018 | Baja | Específico | Píxeles sueltos y alfa a medias |
| PA-020 | Baja | Organización | Recursos sin uso o duplicados |
| PA-022 | Baja | Informativo | Sin Sprite Atlas |

PA-006 y PA-008 suben de prioridad si la UI es el foco de la siguiente fase, como indicaste.

**Por alcance:**
1. **Globales:** PA-001, PA-002, PA-013, PA-014, PA-016.
2. **Por familia:** PA-003, PA-005, PA-006, PA-010, PA-015.
3. **Específicos:** PA-007, PA-008, PA-009, PA-011, PA-012, PA-017, PA-018, PA-019.
4. **A verificar en Android:** PA-004, PA-015 (en un teléfono que no sea de 1080 px), PA-016.

---

## 9. Propuesta de dirección visual unificada

No se impone un valor. Estas son las alternativas viables a partir de lo medido.

**Alternativa A: densidad única "de personaje" (unos 3–4 px de pantalla por texel)**
- **Qué cambia:** los fondos se rehacen a una rejilla unas 4 veces menor, alrededor de 700 × 384 px por sala, con paleta acotada y limpieza a mano. Los objetos suavizados se redibujan a esa densidad. Los personajes casi no cambian; solo se fija una escala común.
- **Ventajas:**
  - es la única opción que da pixel art real y homogéneo, que es el objetivo declarado;
  - los fondos pasan a pesar muy poco;
  - se elimina el problema de Android (PA-004) y el parpadeo de Point (PA-016).
- **Desventajas:**
  - es el mayor trabajo artístico: 10 fondos y unos 10 objetos;
  - una reducción automática sin limpieza da resultados "de filtro". Requiere retoque manual sala por sala;
  - se pierde detalle fino de los fondos (suciedad, objetos pequeños) que hay que reinterpretar.
- **Recursos afectados:** los 10 fondos, `sp_telefono`, `sp_fusible_0/1`, `sp_panel`, `sp_interruptor*`, `sp_ventilation`, `spr_icon_vent` y `spr_bateria_ui`.

**Alternativa B: densidad intermedia (unos 1,5–2 px por texel)**
- **Qué cambia:** los fondos se reducen a la mitad (unos 1408 × 768) y los personajes y objetos se redibujan al doble de resolución (unos 64–96 px).
- **Ventajas:** conserva más detalle de los fondos.
- **Desventajas:**
  - obliga a redibujar unos 160 cuadros de personajes. Choca con "conservar los diseños actuales" en volumen de trabajo, aunque no en diseño;
  - los fondos siguen necesitando limpieza.
- **Recursos afectados:** todo.

**Alternativa C: dos capas declaradas (pragmática)**
- **Qué cambia:** se aceptan los fondos como capa "de escenario" fina, pero se limpian:
  - paleta común por sala;
  - sin degradados suaves;
  - Comedor y Oficina igualados al resto.

  Los personajes y objetos se unifican entre sí (escala común, objetos a pixel art limpio) y la UI se cierra al kit Industrial.
- **Ventajas:** el menor trabajo, y conserva los fondos actuales.
- **Desventajas:** no resuelve PA-001. La sensación de mezcla baja pero no desaparece, que es justo lo que el prompt quiere evitar.
- **Recursos afectados:** fondos (solo retoque), objetos, Fausto y UI.

**En las tres alternativas:**
- escala única de personajes, ajustada en el dibujo y no en el Transform;
- objetos en pixel art limpio;
- UI completa en el kit Industrial con escala entera;
- tutorial recapturado;
- importación centralizada.

**Mi criterio.** A es la única que cumple el objetivo tal como está escrito en el prompt. C conviene solo si el tiempo manda; en ese caso hay que aceptar explícitamente que la mezcla seguirá viéndose.

---

## 10. Plan de trabajo recomendado por etapas

Ordenado por dependencias. No incluye instrucciones de ejecución.

| Etapa | Contenido | Tipo | Depende de |
|---|---|---|---|
| 0 | Aprobar la alternativa (A, B o C), la densidad objetivo y qué pasa con el cheque y el periódico | Decisión | — |
| 1 | Inventario de recursos activos; apartar lo que no se usa (PA-020) | Organización | 0 |
| 2 | Centralizar la importación y la escala por familia en un solo lugar (PA-021) y reglas de compresión para Android (PA-004) | Global, código | 0 |
| 3 | Escala común de personajes y fondos sin estirar (PA-003, PA-010) | Global, código y datos | 2 |
| 4 | Movimiento sin deformación y con ajuste a la rejilla (PA-013, PA-016) | Global, código | 3 |
| 5 | Fondos según la alternativa elegida (PA-002, PA-009) | Manual, por sala | 0 y 3 |
| 6 | Objetos suavizados a pixel art limpio (PA-005) y paleta de Fausto (PA-011) | Manual, por recurso | 3 |
| 7 | UI: íconos del tutorial al kit Industrial, minimapa redibujado, escala entera e ícono grande (PA-006, PA-015) | Manual y código | 2 |
| 8 | Menú, cheque y periódico (PA-019, PA-007) | Manual | 0 y 7 |
| 9 | Recapturar el tutorial (PA-008) | Manual | 7 |
| 10 | Verificación en Android (sección 11) | Prueba | Todas |

Las etapas 2 a 4 son cambios globales de configuración y código. Las etapas 5, 6, 8 y 9 son trabajo manual por recurso. La etapa 7 es mixta.

---

## 11. Verificaciones pendientes y limitaciones

1. **Teléfono Android.** Nada de este informe se vio en el dispositivo. Hay que comparar un mismo fondo en el editor y en el APK para confirmar PA-004 y el parpadeo de PA-016. Bastan capturas del teléfono; no hace falta cambiar nada.
2. **Pantallas que no son de 1080 px.** Hay que verificar PA-015 en un teléfono de 720 o 1440 px de alto. También se puede ver en la vista Game cambiando la resolución, pero ese ajuste se guarda en la configuración del editor y no se tocó.
3. **Monitor de cámaras.** No se capturó.
4. **Origen de las imágenes.** No se afirma cómo se produjeron los fondos. Solo se describen síntomas medibles.
5. **Iluminación.** La paleta se evaluó sobre los PNG, no sobre la imagen iluminada. En juego, la mayoría de los colores quedan muy oscuros.
6. **Muestra visual.** Se revisaron visualmente unos 40 recursos. El resto se evaluó solo por métricas. Los cuadros de animación (unos 160) se midieron todos, pero solo se vio el primer cuadro de cada familia.
7. **`sp_fondo_menu_principal` sin uso.** Lo comprobé buscando en scripts y escenas. Si se carga por un nombre construido en tiempo de ejecución, la búsqueda no lo detecta.
8. **Capturas de hoy.** Se tomaron en la vista Game con Free Aspect y reducidas por la herramienta de captura. Sirven para comparar entre sí, no para medir píxeles exactos.

---

## 12. Conclusión y decisiones que requieren aprobación

El kit de UI Industrial y los cuatro animatrónicos originales son la referencia más sólida del proyecto: densidad fija, paleta corta, contorno consistente y filtro Point. El problema está en los fondos, que no son pixel art en rejilla y están a otra densidad, en la mitad de los objetos, y en las piezas de UI que quedaron fuera del kit. La configuración técnica agrava la diferencia en Android (reducción y ASTC 6×6) y con el movimiento (inclinación y posiciones subpíxel), pero no la causa.

**Decisiones que necesito antes de implementar nada:**

1. **Alternativa de dirección:** A (densidad única, rehacer fondos), B (densidad intermedia, rehacer personajes) o C (dos capas, retoque).
2. **Fondos:** si se aceptan cambios grandes de acabado en los 10 fondos, conservando la distribución de cada sala.
3. **UI:**
   - confirmar que todo pasa al kit Industrial, incluidos el tutorial y el minimapa;
   - decidir si el cheque y el periódico se mantienen como documentos ilustrados o se pasan a pixel art.
4. **Menú:** sprites del juego ampliados a escala entera o arte propio con densidad única.
5. **Movimiento:** si se quita la inclinación y el aplastamiento en el juego (PA-013). Cambia la sensación de animación.
6. **Recursos sin uso:** si se apartan (sin borrar) `sp_fondo_menu_principal`, `Springtrap/` y los íconos duplicados.
