CONCERNS

# ND-CONSISTENCY: revisión de coherencia narrativa (fase 4)

**Autor:** narrative-director · **Fecha:** 2026-12-17 · **Alcance:** `brief.md`, `lore-pizzeria.md`, `dialogue-cinematicas.md`, `dialogue-textos-noche.md`, `dialogue-fragmentos.md`, `dialogue-voces.md`, `visual-direction.md`, `av-direction.md`, `cinematic-review.md`, `level-integration.md`, `plan-produccion-unity.md`, contra `design/narrative/canon-actual.md` y las tres llamadas grabadas.

**Método y límite:** revisé por Grep y lecturas parciales (tablas de tensiones, cronología, NightLore, ritmo por noche, epílogos, filas de F03/F10/F14/F15/F20/F23/F25). **No leí enteros** `av-direction.md`, `cinematic-review.md` ni `plan-produccion-unity.md`; de ellos solo comprobé decisiones y referencias cruzadas. Nada de lo que sigue es una reescritura: son correcciones propuestas para cada agente dueño.

**Veredicto: CONCERNS.** No hay contradicciones que rompan la base (no hay REJECT): las llamadas grabadas, el canon y las decisiones aprobadas se respetan. Hay 1 tensión central por resolver (T2), 2 contradicciones entre documentos de gravedad media y varias correcciones menores.

---

## 1. Hechos y decisiones comprobados (sin hallazgo)

| Comprobación | Resultado |
|---|---|
| Umbral 8 de 12 ★ | Coincide en `dialogue-cinematicas` (bifurcación `CoreCount() >= 8`), `level-integration`, `plan` NAR-01/NAR-04 y `lore`. |
| Persistencia, borrado con Nueva partida, cuenta al mostrar la última línea | `plan` NAR-01 y `level-integration` §3 (cuenta en la **última** línea; F12 en la 3.ª). Coherente. |
| F20 «Quinta unidad» y 3 ★ por átomo esencial | F20 = «Quinta unidad. No abrir. Dañaría los motores». B: F03, F11, F25; C: F14, F15, F25; E: F10, F12, F25; traje: F20, F21, F23. |
| «Te encontré» solo en el alternativo | Rufus = «Ahoy... ahí estás.» (`dialogue-voces` N1, `plan` NAR-06). Shadow evita la frase. |
| Jumpscares en inglés con subtítulos es-419; Shadow ≤5 frases en es-419 | `dialogue-voces`: 20 subtítulos literales, `vo.shadow.01-05` en «ustedes». |
| «Tres noches... y sigo vivo» | `cine.n4.l1` en `dialogue-cinematicas` y rótulos de apertura/cierre. |
| Game over «Ahora eran cinco», sin sangre, opción de ocultar; sangre clausurada a suciedad | `av-direction`, `plan` ART-04 y G5 («Ocultar imagen»). |
| Referencias de la franquicia | `plan` ART-07 y TEC-10 (periódico, risa, `ignited-*`, merch). |
| Tutorial tras la intro de la N1; luz en puntos; letrero conserva el texto | `cinematic-review` INT-14, `level-integration` §3, `plan` (0,19 y 0,175). |
| Ritmo por noche | `level-integration` §2 coincide con la escaleta del brief: Entrada y Oficina N1; Comedor, Escenario, Arcade N2; Cocina, Despensa, Almacén N3; Cuarto secreto N4; Clausurada N5-6. |
| (b) Toda "respuesta verdadera" documentada | `lore` §2-§6 (cronología, fichas R1-R12, matriz de átomos, registro L01-L16). Lo ambiguo está marcado `AMBIGUO DELIBERADO` (L13-L16, R12). Ver ND-09. |
| (c) Ningún texto revela la verdad entera | F20, F23, F03, F25 y las frases de Shadow dejan abierto el interior del traje. El máximo individual es F12 (3 átomos, tres notas) y F25 (B, C, E). Se necesita unir F03 + F20 + F23 + F25 para inferirla. |
| (e) Datos concretos | Sin nombres de niños, edades en texto de juego, mesas ni años distintos de 1987. «Lunes, 11:41 p. m.» es literal de la intro (permitido). |

---

## 2. Hallazgos

| ID | Documentos | Problema | Gravedad | Dueño | Corrección propuesta |
|---|---|---|---|---|---|
| ND-01 | `brief.md` §2.2 («Guardia anterior»), `lore` T2 y L08 | El brief dice que el guardia abrió la puerta del cuarto secreto «al final de la noche 3». La llamada 3 es audio grabado ("te dejo grabado esto") y suena al **empezar** la noche 3; el final de la noche 3 corresponde al jugador (corto de la noche 4). | Media | narrative-director (brief) | **Resolución de T2 abajo.** Sustituir en el brief 2.2 por el texto resuelto y cerrar L08 como `CANON INTERNO` (ya no "por confirmar"). |
| ND-02 | `dialogue-cinematicas` §6.1, `lore` L12 y T13, `dialogue-fragmentos` F06, `brief` §4 | `dialogue-cinematicas` dice que las dos mitades de la llave están sobre la caja **en ambas ramas**. Pero F06 dice «La otra mitad de la llave no está en el cajón» (todas las noches), `lore` L12 dice que la otra mitad está en la mano de Fausto y el brief la junta solo en el alternativo. | Media | writer (cinemáticas), world-builder | En el final solo se ve **una mitad** sobre la caja en la rama principal. En la alternativa la segunda aparece junto a la primera en el beat 6, sin mano visible. Mantener L12. |
| ND-03 | `visual-direction` F11, `canon-actual.md`, `lore` T5, `level-integration` F11 | `visual-direction` y `canon-actual` dicen que Fausto se raya en la foto de la oficina **desde la noche 4**. El código lo hace desde la **noche 5** (`lore` T5, `level-integration`). | Baja | art-director, world-builder | Corregir a «noche 5» en `visual-direction` (F11) y en `canon-actual.md`. La foto de la noche 4 se ve sin rayar. |
| ND-04 | `level-integration` §2 y `dialogue-textos-noche` §1 | `level-integration` dice que los NightLore de N1, N3 y N4 «no se consultaron» y que no se cambia ningún texto. `dialogue-textos-noche` ya retoca N1 y N4 (N4: «Cuarta noche. Alguien volvió a clavar las tablas...»). | Baja | level-designer | Actualizar el párrafo inicial de §2 con los NightLore reales de `dialogue-textos-noche`. El ritmo no cambia. |
| ND-05 | `dialogue-textos-noche` `night.n4.lore` (nota) | La nota dice que el corto «termina con «Tres noches... y sigo vivo»». Esa es la **primera** línea del corto; termina con la silueta y el rótulo de las tablas. | Baja | writer | Corregir la nota. El texto de juego es correcto y supera al del brief («Tres noches...»). |
| ND-06 | `dialogue-cinematicas` §7, `plan` ART-07, `visual-direction` | La imagen del periódico dice «¡Gran Apertura!», que contradice una pizzería cerrada y 1987 como inauguración. `ART-07` solo retira el teléfono y el nombre comercial. El epílogo principal reutiliza esa imagen «idéntica». | Media | art-director, writer | Al redibujar la imagen (ART-07), titular «SE BUSCA PERSONAL / turno de noche» y quitar «Gran Apertura». Intro y epílogo usan el mismo archivo, así que queda coherente. |
| ND-07 | `brief` §4 (epílogo), `dialogue-cinematicas` E1-A, `visual-direction`, `dialogue-fragmentos` F25 | El brief dice «dos niños de la mano»; el resto (T8) fija «conejo + un niño de la mano + una figura pequeña». En F25 la figura pequeña «se tapa la cara y mira entre los dedos»; el epílogo dice solo «mira desde otra puerta». | Baja | narrative-director (brief), art-director | Dejar vigente T8: **tres figuras** (conejo, un niño, figura pequeña). En el epílogo la figura pequeña mantiene la pose de F25 (manos en la cara). Actualizar el brief §4. |
| ND-08 | `lore` matriz de átomos (H y J), `level-integration` F09/F21 | La matriz marcaba fallo de H (solo F04) y J (solo F12). Las correcciones previstas son H → F09 (gorrito dorado enderezado desde la N5 por `DecorVariant`) y J → F21 (documento arrugado). H solo se ve, ya que `InspectableNote` no admite texto por noche. | Media | writer, world-builder | Comprobar que el texto de F09 (y no solo el sprite) carga H, válido en todas las noches; y que F21 dice que alguien ya lo leyó. No pude verificar estas dos filas. |
| ND-09 | `dialogue-cinematicas` (NIÑO A), `dialogue-textos-noche` (voces), `dialogue-voces` (edad aparente) | Las notas de reparto fijan «voz infantil de 7-9 años». Es nota de producción, no texto, pero fija por implicación la edad del niño, que debe quedar sin datos. | Baja | writer | Escribir «voz infantil» sin rango de años. Las edades de los animatrónicos en `dialogue-voces` (60, 45...) son internas y se permiten. |
| ND-10 | `brief` pilar 3, `av-direction` G1, `lore` T18 | El brief promete «sin gore». El game over aprobado («Ahora eran cinco», ojos humanos sobresaliendo) es una excepción aprobada por el director. | Baja | narrative-director | Añadir al pilar 3 del brief: «única excepción: el game over, sin sangre y con opción de ocultar». |
| ND-11 | `lore` T1, L07 y R8, `dialogue-textos-noche` `hud.n5.01` | T1 hace que el guardia anterior siga viniendo de día; R8 hace que la "mano del día" sea un dueño. Son dos presencias diurnas distintas y coherentes, pero el texto de T1 puede leerse como que el guardia abrió el panel. | Baja | world-builder | Aclarar en T1 que el guardia **no** tiene la llave (llamada 3) y que el panel lo abre la mano del día (R8). |

---

## 3. Resolución de T2 (narrative-director)

**Decisión:** se adopta la opción A del world-builder.

- La llamada 3 se grabó **antes del tercer turno del jugador**. El guardia dice «esta mañana encontré el panel abierto», «hoy me quedé a revisar» y «te dejo grabado esto». El incidente ocurre entre el amanecer de la noche 2 y el inicio de la noche 3.
- La puerta que «estaba cerrada» es una puerta que él había dejado cerrada y encontró abierta. **No se afirma** que fuera la del cuarto secreto. Dónde ocurrió y quién la abrió quedan `AMBIGUO DELIBERADO` (L15).
- Lo encontró Alfredo ("el que cuenta"): se conserva. Su destino sigue abierto.
- El corto de la noche 4 y su rótulo «Al final de la tercera noche» cuentan el turno **del jugador**, no el del guardia. No hay contradicción con los demás documentos.
- Cambios: brief §2.2 y §2.1 (restricción 3) se reescriben con esta redacción; L08 pasa a `CANON INTERNO` confirmado; `dawn.n3` («Nadie contestó cuando volviste a llamar») ya encaja.

**Por qué:** es la única lectura compatible con una llamada grabada (audio fijo) sin regrabar nada, y mantiene los átomos J («casi llegó») y F12a («Mañana reviso» tachado).

---

## 4. Nota sobre los límites de esta revisión

- Sin leer: `av-direction.md`, `cinematic-review.md` y `plan-produccion-unity.md` completos, y las filas no listadas de `dialogue-fragmentos.md`. Los hallazgos ND-08 y el estado de los textos de F09/F21 deben comprobarlos los dueños.
- No he abierto `character-differentiation.md` (citado por el plan): no sé si el cambio de accesorios afecta a F13/F17 ni al peluche de F22.
