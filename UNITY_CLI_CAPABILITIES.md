# Unity CLI: capacidades verificadas

Proyecto: `D:\Principal\RealidadVirtual\five_nights_at_Alfredo` · Unity 6000.0.85f2 · Unity CLI 1.0.1 · Pipeline en el puerto 7500.
Verificado el 21-11-2026 con la ayuda real del Editor conectado (`unity command <grupo|comando> --help`). Todos los comandos aceptan `--result-only`, `--format json` y `--project-path <ruta>`. Los parámetros propios del Editor se escriben después de `--` cuando hay más de uno.

Estado en el momento de la verificación:

| Comprobación | Resultado |
|---|---|
| `editor status` | `ready`, `compiling: false`, `playMode: stopped`, `runInBackground: false` |
| `scene list_open` | `Assets/_Game/Scenes/Game.unity`: activa, cargada, sin cambios sin guardar (`isDirty: false`), 12 raíces |
| `console status` | 0 errores, 0 advertencias, `compilationFailed: false`, cursor 2 |
| `script recompile_status` | `idle`, `failed: false` |

## 1. Comandos disponibles (sintaxis confirmada)

**L** = solo lectura · **M** = modifica el estado del Editor o del juego · **P** = modifica el proyecto o archivos

### editor
| Comando | Parámetros | Tipo |
|---|---|---|
| `editor status` | ninguno | L |
| `editor search` | consulta de Unity Search | L |
| `editor focus` | ninguno | M (trae la ventana al frente) |
| `editor set_auto_tick` | `enabled`, `interval-ms`, `persist` | M (sesión del Editor) |
| `editor invoke_menu` | ruta del menú; sin ruta, lista los menús | L sin ruta · **M/P con ruta** |
| `editor save_all` | ninguno | **P** |
| `editor quit` | `--save` / `--discard` | **M/P** |

### editor.playmode
| Comando | Parámetros | Tipo |
|---|---|---|
| `editor.playmode list_instances` | ninguno | L |
| `editor.playmode start` | `--run-in-background <bool>` (por defecto true) | M |
| `editor.playmode stop` | ninguno | M |
| `editor.playmode pause` | ninguno (alterna pausa/reanudar) | M |
| `editor.playmode set_run_in_background` | `--enabled <bool>` | M (no se guarda en el proyecto ni en las builds) |

### capture
| Comando | Parámetros clave | Tipo |
|---|---|---|
| `capture game_view` | `--source screen\|camera`, `--width`, `--height`, `--output-path`, `--include-inline-image`, `--max-resolution`, `--camera`, `--overlay` | L (con `--output-path` escribe un PNG) |
| `capture scene_view` | igual, con `source=camera` por defecto | L |
| `capture editor_window` | ventana del Editor | L (cambia momentáneamente la pestaña visible) |

### scene
| Comando | Parámetros | Tipo |
|---|---|---|
| `scene list_open` | ninguno | L |
| `scene get_hierarchy` | `--path <escena>` (si se omite, usa la activa) | L |
| `scene open` / `scene set_active` | ruta | M |
| `scene save`, `scene create`, `scene add_to_build`, `scene remove_from_build` | ruta | **P** |

### console
| Comando | Parámetros | Tipo |
|---|---|---|
| `console status` | ninguno (recuentos, `compilationFailed` y cursor) | L |
| `console get` | `--tail <n>` (100), `--level log\|warn\|error`, `--since <cursor>`, `--since-session <id>` | L |
| `console write` | mensaje | M (añade una entrada) |
| `console clear` | ninguno | **No usar**: borra también las entradas del usuario |

### asset
| Comando | Tipo |
|---|---|
| `asset find`, `asset read_text`, `asset get_import_settings` | L |
| `asset create`, `create_folder`, `copy`, `move`, `rename`, `import`, `write_text`, `set_import_settings`, `delete` (requiere `confirm=true`) | **P** |

### diagnostics
| Comando | Tipo |
|---|---|
| `get_performance`, `audit_status`, `profiler_targets`, `profiler_*_status`, `recent_analytics`, `report_evals` | L |
| `profiler_record`, `profiler_record_stop`, `memory_snapshot`, `run_audit` | escriben archivos de captura o informes |
| `profiler_connect`, `record_analytics` | M (cambian el destino del Profiler o la grabación de analíticas) |
| `profiler_session` | M (reemplaza lo que hay cargado en el Profiler; requiere `confirm=true`) |
| `profiler_frame`, `profiler_summary`, `profiler_markers`, `profiler_counters`, `profiler_sample`, `profiler_close` | L sobre una sesión abierta |

### Compilación (fuera de los grupos pedidos)
| Comando | Tipo |
|---|---|
| `unity command script recompile_status` | L |
| `unity command script recompile` / `unity recompile` | M (fuerza una recarga de dominio) |
| `unity status --format json` | L (también informa de Safe Mode y de sus errores de compilación) |

## 2. Inspección (solo lectura)

```bash
unity command editor status --result-only --caller plugin --skill unity-cli
unity command scene list_open --result-only --caller plugin --skill unity-cli
unity command scene get_hierarchy -- --path Assets/_Game/Scenes/Game.unity
unity command console status --result-only --caller plugin --skill unity-cli
unity command console get -- --since <cursor> --level warn --tail 50
unity command script recompile_status --result-only --caller plugin --skill unity-cli
unity command diagnostics get_performance --result-only --caller plugin --skill unity-cli
```

Errores de compilación: `console status` → `groundTruth.compilationFailed`, más `script recompile_status` → `errors`. Si el Editor entra en Safe Mode, `unity status --format json` → `safeMode.compileErrors`.

## 3. Ejecución y captura

```bash
unity command editor set_auto_tick                       # evita que el juego se quede congelado en el fotograma 1 con el Editor sin foco
unity command editor.playmode start                      # activa Run In Background solo durante la sesión
unity status --until-ready --project-path "D:\Principal\RealidadVirtual\five_nights_at_Alfredo"
unity command job wait -- --condition '{"member":"UnityEngine.Time.frameCount","op":"changed"}' --timeout 10   # comprueba que los fotogramas avanzan
unity command capture game_view -- --source screen --output-path Screenshots/playtest.png   # solo la Game View, sin pantalla completa
unity command capture game_view -- --max-resolution 512  # imagen inline reducida, sin archivo
unity command editor.playmode stop
```

`capture game_view` captura únicamente el render target de la Game View, con el HUD (Screen Space Overlay). No usa capturas del escritorio ni Computer Use.

## 4. Riesgos y efectos secundarios

**PlayerPrefs.** En el Editor de Windows se guardan en `HKCU\Software\Unity\UnityEditor\UNIVALLE\Five Nights at Alfredo's`. Están separados de los del APK o el móvil, así que una prueba en el Editor no toca el progreso del dispositivo. Al jugar en el Editor se escriben estas claves:

| Clave | Cuándo se escribe |
|---|---|
| `alfredo.unlocked_night` | `GameManager` llama a `SaveSystem.MarkNightStarted` al empezar una noche, y `CompleteNight` al terminarla (solo sube, nunca baja) |
| `alfredo.all_completed`, `alfredo.save_version` | al completar la noche 6, y en la migración que se hace una sola vez al leer el progreso |
| `alfredo.cine_<n>` | al ver una cinemática |
| `alfredo.tutorial_seen` | al ver el tutorial |
| `alfredo.fausto_patrones` | `PlayerPatterns` lo guarda cada 30 visitas, al cambiar de escena, al pausar, al salir y en `OnDestroy`: **Fausto "aprende" de la sesión de prueba** |
| `alfredo.vol_*`, posiciones de controles | solo si se cambian en las opciones o en el editor de controles |
| `DebugTools` (Shift + tecla) | reinicia `alfredo.cine_5` |

**Otros efectos:**
- `editor.playmode start` recarga el dominio (en `EditorSettings`, Enter Play Mode Options está activado con valor 0, así que recarga el dominio y la escena). El servidor Pipeline se corta unos segundos; hay que esperar con `unity status --until-ready`.
- `Run In Background` del proyecto vale `false`. `editor.playmode start` lo activa solo durante la sesión y lo restaura al salir, sin tocar los ajustes guardados.
- `set_auto_tick` con `persist=true` se mantiene durante toda la sesión del Editor. Hay que desactivarlo al terminar (`-- --enabled false`).
- Los cambios hechos con `script eval` o en el Inspector durante Play Mode se pierden al salir. Los que se hacen sobre ScriptableObjects (p. ej. `NightConfig`) **sí persisten**.
- `--output-path` crea un PNG. Hay que usar una ruta fuera de `Assets/` (p. ej. `Screenshots/`) para que no se genere un `.meta` ni se importe al proyecto.
- No hay que usar nunca `console clear`, `asset delete`, `scene save`, `editor save_all` ni `editor invoke_menu <ruta>` en una verificación.

## 5. Procedimiento recomendado (mínimo consumo)

1. **Respaldo opcional de PlayerPrefs:** `reg export "HKCU\Software\Unity\UnityEditor\UNIVALLE\Five Nights at Alfredo's" prefs_backup.reg`. Para restaurarlo: `reg import`.
2. `console status` → guardar el `cursor` y la `session`.
3. `editor status` → seguir solo si `playMode: stopped` (si no, la sesión es del usuario y no se toca).
4. `editor set_auto_tick` → `editor.playmode start` → `unity status --until-ready`.
5. `job wait` sobre `Time.frameCount` (`op: changed`) para comprobar que el juego avanza.
6. Leer el estado con `script eval` (p. ej. hora, noche, posiciones o velocidades) en lugar de hacer capturas. Hacer **una** captura de `game_view` con `--max-resolution 512` solo si hace falta verla.
7. `console get -- --since <cursor> --since-session <session> --level warn` → solo las entradas nuevas.
8. `editor.playmode stop` → `editor set_auto_tick -- --enabled false` → `console status` (0 errores).
9. Si hace falta, restaurar los PlayerPrefs con el `.reg` del paso 1.
