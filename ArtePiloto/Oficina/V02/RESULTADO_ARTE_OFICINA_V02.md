# Resultado del arte: Oficina V02 (transformación conservadora)

21-11-2026 · Fuente única: `sp_fondo_camaras_0.png` original · La V01 no se usó como base · No está integrada en Unity

## Entregables (en `ArtePiloto/Oficina/V02/`)

| Entregable | Ruta |
|---|---|
| PNG final a resolución original | `03_export/sp_fondo_oficina_px_v02.png` |
| Maestro editable | `02_master/oficina_v02.ora`, con 3 capas: `00_original_referencia` (oculta), `01_base_rejilla_2x2` y `02_correcciones_selectivas`. Las capas también están como PNG en `02_master/capas/` |
| Proceso reproducible | `02_master/v02_pipeline.py`, `generar_v02.py` y `correcciones_v02.py` |
| Comparación obligatoria | `04_comparativas/comparacion_original_vs_v02.png` (5672 × 8856) |
| Pruebas de intensidad | `01_pruebas/` (2 rondas: 8 variantes × 3 recortes, láminas `lamina_r1_*` y `lamina_r2_*`, estadísticas en JSON) |
| Copia del original y su hash | `00_original/` |
| Métricas | `04_comparativas/metricas_v02.json` |

## Verificación

| Criterio | Resultado |
|---|---|
| Resolución | **2816 × 1536** ✔ |
| Opacidad | PNG RGB (tipo de color 2), **sin canal alfa** ✔ |
| SHA-256 del original (en `Assets/` y en la copia) | `c7b2922d9d465e20c906ed8874de7716037f13eb8909d683b588f646e0a42fdc` (sin cambios) ✔ |
| SHA-256 de la V02 | `d3879d2606ae142cde18f18c703cca3eee06a3188759f289eef47b8009e2fdea` |
| Rejilla | **100 %** de los bloques de 2×2 son uniformes; píxel lógico = 2×2 px ✔ |
| Composición y posición | Mismo lienzo y mismo rectángulo; ningún elemento desplazado. Cada píxel lógico sale de su propio bloque del original ✔ |
| Fidelidad | Diferencia media por píxel: 1,97 / 255. Solo el 0,61 % de los píxeles cambia más de 40 niveles (bordes que se ajustan a la rejilla) |
| Luminancia media | 41,8 → 40,3: la atmósfera oscura se conserva |
| Colores | 61 417 → **2048**. Se unifican tonos casi idénticos: ruido cromático, no materiales distintos |
| Racha media horizontal | 1,76 → 3,11 px: los píxeles forman bloques definidos |
| Objetos independientes | No se añadió nada: ni teléfono, linterna, ventilador, cortinas, placas o pantallas apagadas ✔ |

## Método elegido y por qué

**Pruebas sobre 3 recortes** (escritorio y monitores, pared y taquillas, suelo):

| Variante | Resultado |
|---|---|
| A: 2×2 adaptativa (conserva los bloques con mucho detalle) | Casi igual al original; la rejilla no se nota |
| B: 2×2 completa + limpieza de antialiasing | **Bordes dentados y punteados** en juntas y contornos |
| C: B + paleta de 512 | Igual que B y con más dentado |
| D: 3×3 + paleta de 256 | Pierde detalle (texto de los carteles, teclas) y conserva el dentado |
| **E: 2×2 + desempate oscuro, sin limpieza de antialiasing** | **Líneas continuas y detalle íntegro** |
| F: E + limpieza de antialiasing | Vuelve el dentado |
| **G: E + paleta de 1024** | Igual que E y con menos ruido cromático → **elegida** (en la imagen completa, 2048) |

**Proceso final:**
1. Por cada bloque de 2×2 se elige el **medoide**: un píxel real del bloque, sin promediar, así que no aparecen tonos nuevos ni bordes emborronados.
2. Cuando un borde parte el bloque en dos, el **desempate va siempre hacia el tono oscuro**. Así las juntas y contornos de 1 px quedan como líneas continuas de 1 píxel lógico.
3. Se limpian 33 píxeles sueltos.
4. La paleta se agrupa en 2048 colores. El representante de cada grupo es un color real del original.

**Corrección selectiva** (capa propia, 8580 px):
- Las cabeceras rojas "WARNING" de los carteles izquierdo y derecho se reprocesan con el desempate hacia el tono claro, porque el oscuro afinaba sus letras claras.
- El cartel de radiación **no** se corrige: tiene letras oscuras sobre naranja y el desempate oscuro ya acierta. Se probó y empeoraba.

## Conservado

**Prácticamente todo**, porque cada píxel lógico procede de su propio bloque del original:
- perspectiva y distribución;
- paneles, remaches y zócalo de la pared;
- baldosas con sus pernos, variaciones y manchas;
- escritorio en L con cajones y desgaste;
- los 6 CRT con su estática, icono, gráfica, barras y texto;
- teclados, ratones, lámpara, torre y CRT de perfil;
- silla con base y sombra;
- literas, taquillas, carteles (con su texto y pictogramas), cables, papeles, taza, nota;
- huecos y marcos de las puertas;
- la luz cálida pintada de la lámpara y la sombra diagonal de las taquillas.

## Simplificado o cambiado

- **Detalles de 1 px aislados:** se fusionan con su bloque. Las líneas oscuras de 1 px pasan a 2 px; algunas claras de 1 px se adelgazan o desaparecen, por ejemplo brillos sueltos del metal.
- **Contornos:** algo más gruesos y regulares por el desempate oscuro.
- **Texto pequeño de los carteles:** sigue siendo un patrón de rayas, igual que en el original.

## Evaluación honesta

1. **La mejora es sutil a escala de habitación.** Se ve claramente de cerca (recortes ×3): bloques limpios, líneas continuas, menos ruido. A tamaño completo la V02 y el original son casi indistinguibles, que es lo que pide la dirección conservadora.
2. **En el juego, la V02 apenas cambia la percepción.** A 1080p el fondo se muestra a 0,76–0,81 px de pantalla por píxel de imagen, así que un bloque de 2×2 ocupa unos 1,5–1,6 px de pantalla.
   - **Gana:** al reducir con el filtro Point, bloques de ≥ 1,5 px parpadean menos que los píxeles sueltos del original (PA-016).
   - **No resuelve:** la diferencia de densidad con los personajes (PA-001). Los personajes se ven a 3–3,5 px por texel y el fondo pasa a ~1,6.
3. **Para que se lea más "pixel art" en el juego** haría falta una rejilla más gruesa: 3×3 da ~2,4 px y 4×4 ~3,2 px por texel. La prueba D (3×3) muestra que, con este método, el detalle fino empieza a perderse. Una rejilla mayor exigiría retoque manual por zonas.
4. **Android:** el override actual reduce la imagen a 2048 px (factor 0,727, no entero) y rompe la rejilla de 2×2. Para conservarla en el móvil habría que revisar ese ajuste de importación en una fase posterior (PA-004).

## Limitaciones de la herramienta

- Todo es procesamiento automatizado guiado y revisado por zonas (medoides, desempate, paleta), más una corrección selectiva. No hay retoque a mano con tableta.
- El `.ora` se abre en Krita o GIMP para retocar sobre la capa de correcciones. Aseprite no importa `.ora`, pero sí las capas PNG de `02_master/capas/`.
- `v02_final_2816x1536.npy` es un intermedio regenerable: lo crea `correcciones_v02.py` y lo usa `generar_comparacion.py`, así que hay que ejecutar ese script antes de regenerar la comparación.

## Estado del proyecto

- Nada modificado en `Assets/` (el SHA-256 del original no cambia), `.meta`, scripts, escenas, prefabs, `map.json`, `sprites.json` ni `ProjectSettings`.
- No se ejecutaron builders ni se entró en Play Mode.
- La V01 y su carpeta siguen intactas.
- `ProjectSettings.asset` ya figuraba como modificado antes de estas tareas.
