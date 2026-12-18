# Intro noche 1: frases nuevas del guardia en el Escenario

**Alcance:** solo el momento posterior a `cine.intro.l4` («¿Me... estaban mirando?»). El resto del corto (letrero,
líneas l1-l3, la oficina y el cierre «Bueno... solo son seis horas.») no cambia.
**Idioma:** es-419. **Formato:** solo subtítulo (sin voz por ahora). **Límite:** 60 caracteres por frase.

## Frases (en orden, después de `cine.intro.l4`)

| ID | Hablante | Texto exacto | Caracteres | Intención | Acotación |
|---|---|---|---|---|---|
| `cine.intro.l4b` | GUARDIA | Debe ser el cansancio... | 24 | Primera explicación racional. Duda, todavía no se la cree del todo. | Se frota los ojos con la mano libre. Vuelve a apuntar la linterna al escenario, despacio, de Alfredo a Rufus. |
| `cine.intro.l4c` | GUARDIA | Son solo trajes viejos. Nada más. | 33 | Se autoconvence en voz alta; el «Nada más» suena a orden que se da a sí mismo. | Baja la linterna. El haz queda en el suelo, a los pies del escenario. Los cuatro siguen quietos. |
| `cine.intro.l4d` | GUARDIA | Mejor me voy a la oficina. | 26 | Salida. Dice que no pasa nada, pero se va igual. | Retrocede dos pasos sin quitarles la vista de encima. Después se da vuelta y sale hacia el arcade. |

## Ritmo sugerido (orientativo, para quien monte la escena)

- Después de «¿Me... estaban mirando?»: ~1,0 s de silencio antes de l4b.
- Cada subtítulo en pantalla durante unos 2,0-2,5 s, con ~0,8-1,0 s de pausa entre frases.
- Después de l4d: el guardia sale caminando (~1 s) y se hace el corte al arcade y la oficina como hasta ahora.
- Se suman unos 7-9 s en total. Es solo una recomendación de ritmo: la duración final la decide quien implementa la escena.

## Notas de coherencia

- **Voz:** frases cortas, pausas con «...», tono contenido y se autoconvence. Sigue la misma línea que l2, l3, l4 y l5.
- **Lore:** no revela nada (ni víctimas, ni el quinto animatrónico, ni el pasado). «Trajes viejos» coincide con el
  epílogo, donde, a la luz de la mañana, «parecen solo trajes» (dialogue-cinematicas.md, F2 del final).
- **Cierre:** no repite ni adelanta «solo son seis horas». l4d solo justifica que se vaya a la oficina.
- **SFX de conteo (`cine.intro.sfx.count`):** dialogue-cinematicas.md lo pone justo después de `Say(3)`. Si suena,
  l4b sirve también como reacción («Debe ser el cansancio...» = cree que lo imaginó). En ese caso, conviene que l4b
  entre cuando el conteo termine en «nueve» y haya ~1 s de silencio. Si no suena, las frases funcionan igual.
- **Escena:** durante estas frases los ojos de Alfredo NO vuelven a brillar. El susto ya pasó en l4, y repetirlo le
  quitaría fuerza.
- **Alternativa para l4c**, si se quiere más inquietud: «Son solo trajes viejos... ¿verdad?» (34). Se la pregunta a
  ellos y deja la duda abierta. Recomiendo la versión de la tabla porque así su retirada en l4d genera más tensión
  (dice que no pasa nada, pero se va).
