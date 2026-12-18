APPROVE

# ND-CONSISTENCY, segunda pasada sobre los documentos finales (`design/narrative/`)

**Autor:** narrative-director · **Fecha:** 2026-12-17 · **Método:** Grep y lecturas por sección sobre los 13 finales. No acepté ningún "resuelto" sin leer el texto citado. No edité nada.
**Límite de cobertura:** no leí enteros `av-direction`, `cinematic-review`, `plan-produccion-unity`, `character-differentiation` ni `lore/pizzeria.md`. Verifiqué por búsqueda las cadenas críticas (llave, clic, tutorial, ★, Rufus, «Te encontré», cronología). Una incoherencia fuera de esas cadenas podría no haber salido.

**Veredicto: APPROVE.** Las 11 observaciones de la primera pasada están resueltas en los finales con evidencia textual. No hay CRÍTICOS. Quedan 8 hallazgos MENORES de redacción o referencias, y ninguno cambia lo que se implementa (la fuente que manda en cada caso está en la columna Corrección).

---

## 1. Observaciones ND-01 a ND-11

| ID | Estado | Evidencia en los finales |
|---|---|---|
| ND-01 (T2) | RESUELTA | `historia-mejorada-brief.md:43` («la llamada 3 se grabó antes del tercer turno del jugador (entre el amanecer de la noche 2 y el inicio de la 3)») y `:54`; `lore/pizzeria.md:138` («RESUELTA (opción A)») y `:169` (L08 `CANON INTERNO`). |
| ND-02 (llave) | RESUELTA | `dialogue/cinematicas.md:91` («una sola mitad»), `:101` (principal: la mano baja con la media llave), `:111` (alternativo: «las dos mitades... No se ve ninguna mano»), `:156`; `lore/pizzeria.md:149` (T13) y `:173` (L12); `historia-mejorada-visual-direction.md:143-145`; `dialogue/fragmentos.md:44` (F06 «La otra mitad no está»). |
| ND-03 (foto rayada) | RESUELTA | `canon-actual.md:89` («rayado desde la noche 5, según el código; corregido por ND-03»); `historia-mejorada-visual-direction.md:57` («Desde la noche 5... en la noche 4 se ve sin rayar»). |
| ND-04 (NightLore en level-integration) | RESUELTA | `historia-mejorada-level-integration.md:63` («Los NightLore son los de `dialogue-textos-noche.md` §1... los retoques (T) de N1, N4 y N5 son del writer»). Ya no dice «no se consultaron». |
| ND-05 (nota N4) | RESUELTA | `dialogue/textos-noche.md:29` («el corto de la noche 4, que empieza con «Tres noches... y sigo vivo» y termina con la silueta y el rótulo de las tablas»). |
| ND-06 («Gran Apertura») | RESUELTA | `dialogue/cinematicas.md:164`, `historia-mejorada-plan-produccion-unity.md:76` (ART-07: titular «SE BUSCA PERSONAL / turno de noche», sin «Gran Apertura»), `historia-mejorada-visual-direction.md:151`. |
| ND-07 (dibujo de tres figuras) | RESUELTA | `dialogue/cinematicas.md:165`; `lore/pizzeria.md:144` (T8); `historia-mejorada-brief.md` §4 (epílogo con tres figuras, editado en fase 5); `dialogue/fragmentos.md:72-73` (F25: figura de orejas largas, otra de la mano, una tercera pequeña que se tapa la cara). |
| ND-08 (átomos H y J) | RESUELTA | `dialogue/fragmentos.md:48` (F09 l2: «El dorado sigue en su lugar, esperando. Una silla mira a la pared.», que lleva H en el texto) y `:68` (F21 l2: «Está arrugada, y alguien volvió a alisarla.», que lleva J); `:53` (F12a «Mañana reviso»). |
| ND-09 (edades de voz) | RESUELTA | Búsqueda de «7-9 / 7 a 9 / N años»: solo queda `dialogue/voces.md:28` («Edad aparente 60 / 45 / 25 / 45», perfiles de los animatrónicos, permitido). La voz infantil ya no lleva rango. |
| ND-10 (excepción de gore) | RESUELTA | `historia-mejorada-brief.md:25` («Única excepción aprobada: el game over «Ahora eran cinco», sin sangre y con opción de ocultar la imagen»); también en `av-direction` y `plan`. |
| ND-11 (T1) | RESUELTA | `lore/pizzeria.md:137` («Él **no** tiene la llave del panel (llamada 3): quien lo abre es la mano del día (R8)... dos presencias diurnas distintas (ND-11)»). |

---

## 2. Revisión completa nueva

| Área | Resultado |
|---|---|
| Cronología | Coherente: llamada 3 entre el amanecer de la N2 y el inicio de la N3 (brief:43, lore:138/169); corto N4 = final de la N3 (rótulo «Al final de la tercera noche», `cinematicas.md:57`); Fausto libre en N5 (`textos-noche` `night.n5.lore`, `hud.n5.01`); foto rayada desde N5 (canon:89, visual:57). |
| 25 fragmentos y 12 ★ | Coinciden: `fragmentos.md:77` (F02, F03, F06, F10, F11, F12, F14, F15, F20, F21, F23, F25); 12 filas ★ en brief y en `level-integration`; `lore:96` (Entrada 4 ★) y `lore:87-97` por sala; `plan` NAR-01/NAR-02 («25 fragmentos (12 ★)», «≥8 de 12»). F12 es un solo objeto con tres notas y cuenta **un** ★ (`fragmentos.md:119`; `level-integration` opción A). Umbral ≥8 y «cuenta en la última línea» coinciden en `plan:17` y `level-integration:89`. |
| Finales | Principal: clic desde fuera, mano baja, una sola mitad sobre la caja (`cinematicas.md:98-101`). Alternativo: sin clic, mitades juntas sin mano visible, puerta se abre sola (`cinematicas.md:111`; `visual:130,145`). Epílogos: periódico «SE BUSCA PERSONAL» y dibujo de tres figuras con «Alguien lo notó.» (`cinematicas.md:123,130-131`). |
| Llamadas | Ningún texto final contradice el audio fijo. El epílogo reutiliza el bloque 1 de la llamada 1 (`cinematicas.md:133`, sujeto al permiso del actor). |
| Subtítulos y voces | `sub.rufus.02` = «Ahoy... ahí estás.» (`voces.md:91`, `plan:39`). «Te encontré» solo aparece como línea del final alternativo (`cinematicas.md:110`) y como reservada en `voces.md`/`plan`. Shadow: 5 frases en es-419 (`voces`, `plan` AUD-02). Jumpscares en inglés con subtítulo es-419 (`voces.md:56`). |
| Cinemáticas | `cine.n4.l1` «Tres noches... y sigo vivo.» (`cinematicas.md:58,143`, `plan:36`). Ya no queda «Cuatro noches» en texto de juego (solo en `canon-actual.md:63,101` y en `cinematicas.md:58`, como cita de lo que se sustituye). |
| Decisiones visuales | Rufus con farol y sin parche ni garfio en el susto (`av-direction.md:137`) y en la ficha (`lore:69`, `voces:6`); Fausto con guantes blancos (`visual:40`, `lore:69`). |
| Datos concretos | Sin nombres de niños, edades ni mesas; el único año es 1987. |

---

## 3. Hallazgos nuevos (todos MENORES)

| ID | Archivo:línea | Problema | Gravedad | Corrección |
|---|---|---|---|---|
| N2-01 | `dialogue/cinematicas.md:32` | «Orden real: periódico → corto de inicio → panel de la noche 1» omite el tutorial. La decisión es periódico → intro → tutorial → panel → juego. | MENOR | Insertar «→ tutorial» (el orden vigente está en `level-integration:61`, `cinematic-review:146` y `plan:115`). |
| N2-02 | `canon-actual.md:44` | Lista «Tutorial (primera vez), periódico, corto...». Describe el comportamiento actual del código (tutorial primero), no el propuesto. | MENOR | Añadir «(hoy; propuesto: tras la intro)» para no leerse como contradicción. |
| N2-03 | `historia-mejorada-character-differentiation.md:61-65` | Aparecen las opciones A y B de Rufus (y de otros) sin marca de «aprobado». Los demás finales ya aplican la A (farol, sin parche ni garfio). | MENOR | Marcar «Aprobado: opción A» en cada ficha. La implementación ya sigue la A según `av-direction:137`, `lore:69` y `visual:40`. |
| N2-04 | `historia-mejorada-cinematic-review.md:56` | Conserva «Hay que escalarlo al director creativo» sobre la diferenciación de personajes, que ya está aprobada. | MENOR | Sustituir por «Resuelto: ver `character-differentiation.md`». |
| N2-05 | `historia-mejorada-visual-direction.md:40` vs `dialogue/cinematicas.md:111` | La pose f0 de Fausto lleva la media llave en la palma; en el alternativo la palma debe verse **vacía**. Además, `visual:145` muestra las mitades unidas «al volverse el guardia» y `cinematicas:111` las muestra tras «Te encontré». | MENOR | Pedir a art-director una variante de f0 sin llave. Fijar el momento: tras «Te encontré» (`cinematicas.md` manda por tener el guion). |
| N2-06 | `historia-mejorada-brief.md` (tabla §6) | La tabla de fragmentos conserva los textos borrador: F06 «no está en el cajón», F09 con «las velas», F11. Los finales usan otros (`fragmentos.md:44,47-48`). | MENOR | El brief ya dice que son borradores de intención; añadir «La fuente de los textos es `dialogue/fragmentos.md`». |
| N2-07 | `dialogue/fragmentos.md:165`, `lore/pizzeria.md:144` | Los avisos todavía citan el brief antiguo («dos niños»). Es historial ya resuelto. | MENOR | Marcarlo como «resuelto» o dejarlo, sin efecto en implementación. |
| N2-08 | `dialogue/cinematicas.md` (2 menciones), `level-integration` (4), `plan-produccion-unity.md` (6) | Citan `dialogue-fragmentos.md`, `dialogue-textos-noche.md` y similares; los finales están en `dialogue/fragmentos.md`, etc. | MENOR | Actualizar las rutas. |

## 4. Decisiones que quedan en manos del director

Ninguna nueva. Siguen abiertas las ya registradas: permiso del actor para reutilizar el clip del guardia anterior en el epílogo alternativo, y la comprobación de las voces infantiles de ElevenLabs (`cinematicas.md` avisos).
