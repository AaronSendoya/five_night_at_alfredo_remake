# Canon actual — Five Nights at Alfredo's

Documento de entrada para `/team-narrative`. Resume **lo que ya está en el juego**, con su archivo de origen, para que el equipo narrativo parta del canon real y no invente uno nuevo. No es una propuesta: no cambia nada del proyecto.

## Restricciones obligatorias (del encargo)

- No cambiar el estilo visual: pixel art 2D, vista cenital.
- No modificar las mecánicas principales ni la estructura de 6 noches.
- No alterar la iluminación, la electricidad, los fusibles, las cámaras ni las puertas.
- No reemplazar habitaciones ni rediseñar el mapa.
- No revelar la historia de forma explícita en un solo texto.
- Evitar datos concretos: nombres de niños, edades, números de mesa.
- Mantener la compatibilidad con Android y el rendimiento.
- Primero proponer; no implementar sin aprobación del director creativo (el usuario).

## Premisa (menú > Historia, `Assets/_Game/Editor/MenuSceneBuilder.cs`, `HistoryText`)

- Alfredo's Pizza fue durante años la pizzería de los cumpleaños del barrio.
- Tenía cinco animatrónicos: Alfredo, Matilda, Bongo, Rufus y Fausto. Fausto es el conejo dorado que recibía a los invitados en la puerta.
- En plena fiesta desapareció un niño. No hubo respuestas.
- Los dueños retiraron a Fausto, lo borraron de afiches y fotos y tapiaron una sala del fondo.
- Llegaron rumores y renuncias. Las salas se cerraron una tras otra y solo quedó un guardia nocturno.
- Los animatrónicos no pueden apagarse sin dañar sus motores. De noche pasean; a quien ven sin traje lo confunden con un endoesqueleto e intentan meterlo en uno.
- El guardia anterior dejó mensajes en el teléfono.
- El jugador celebró sus cumpleaños ahí de niño. Las puertas se cierran con llave hasta las 6:00 AM.

## Personajes

| Personaje | Papel en el juego | Cómo se reconoce |
|---|---|---|
| Alfredo (oso) | Cazador. Desde la noche 2 te busca donde estés. | Risa = viene por ti; escóndete. |
| Matilda (gallina) | Saboteadora del panel de fusibles (Mantenimiento). | Si está en Mantenimiento, espera. |
| Bongo (conejo, guitarra) | El mejor oído. | Su guitarra suena más fuerte cuanto más cerca está. |
| Rufus (zorro pirata) | Sale en los apagones; el más rápido. | Huye de la linterna. Su canción lo acelera. |
| Fausto (conejo dorado) | El quinto, encerrado. Libre desde la noche 5. Ductos, aprende tus rutas. | Solo la oficina con las puertas cerradas te salva. |
| Shadow Alfredo | En el cuarto secreto. Nunca atrapa. Con 2 fusibles o menos lanza sustos e imágenes. | Frases en inglés (ver incoherencias). |
| Guardia anterior ("el del teléfono") | Llamadas de las noches 1 a 3. Desaparece al final de la 3. | Voz: actor Bruno Marcó Vaca. |
| El jugador | Guardia nuevo. Fue cliente de niño. | Voz en los cortos (ElevenLabs). |

## Entrega narrativa por noche (estado actual)

| Noche | Texto de inicio (`Scripts/UI/ScreenPanels.cs`, `NightLore`) | Otros elementos |
|---|---|---|
| 1 | Contesta el teléfono: el guardia anterior dejó instrucciones. | Orden actual del código: tutorial (primera vez), periódico, corto de llegada (`IntroCinematic`), llamada 1. (Orden aprobado para implementar: periódico → corto → tutorial → panel; ver el plan de producción, TEC-07.) |
| 2 | Se movieron más de lo que dice el manual. Cuida los fusibles. | Llamada 2: risa de Alfredo, guitarra de Bongo, Matilda y el panel. |
| 3 | Alguien abrió el panel eléctrico de día; nadie más tiene la llave. | Llamada 3: Rufus y la luz; "en las fotos viejas hay cinco"; golpes tras el escenario; el guardia es atacado. |
| 4 | Los golpes detrás del escenario no son tuberías. Algo en el cuarto secreto sabe que estás aquí. | Corto de la puerta tapiada (`Night5Cinematic`): estalla la puerta y aparece Fausto. La puerta sigue cerrada durante la noche 4. |
| 5 | Fausto ya no está encerrado. Te observa y aprende tus rutas. | Fausto activo. |
| 6 | El panel amaneció con un solo fusible. "Si esta noche no sales, nadie lo va a notar." | Fausto más agresivo. No hay final ni epílogo. |

**Amanecer** (`Scripts/UI/DawnView.cs`): frases breves al ganar cada noche.

## Diálogos existentes

- **Llamadas** (`Assets/_Game/Audio/Llamadas/llamada_noche{1,2,3}.srt`): audio grabado por un actor. Su contenido no se puede cambiar sin volver a grabar.
- **Corto de inicio** (`Assets/_Game/Audio/v2/corto_inicio_guardia.txt`):
  1. «Turno de noche en una pizzería cerrada... ¿Qué tan difícil puede ser?»
  2. «Alfredo's Pizzería... Sigue igual que cuando era niño.»
  3. «Mírenlos... todos juntos, como en las fiestas de cumpleaños.»
  4. «¿Me... estaban mirando?»
  5. «Bueno... solo son seis horas.»
- **Corto de la noche 4** (`Assets/_Game/Audio/v2/cine_guardia.txt`):
  1. «Cuatro noches... y sigo vivo.»
  2. «¿Otra vez ese golpe? Viene de atrás del escenario.»
  3. «Siguen quietos... por ahora.»
  4. «En las fotos viejas eran cinco. Aquí solo hay cuatro.»
  5. «¿Y tú qué eres? Nunca te vi en las cámaras.»
  6. «¿Eso es... un animatrónico? ¿O es solo un traje?»
  7. «No, no, no, no...»

## Easter eggs y objetos con historia

**Sala de entrada** (`Assets/_Game/Editor/EntranceBuilder.cs`; objetos para inspeccionar, con ícono de ojo):

- Puerta WELCOME: cerrada; «No puedes salir hasta terminar tu turno». Reservada para uso futuro.
- Foto del grupo: cuatro animatrónicos; detrás del telón, una silueta de orejas largas. «En la foto de la oficina eran cinco.»
- Dibujos de niños: uno muestra un conejo dorado que lleva a un niño de la mano, tapado con cinta negra.
- Huellas de manos: hay una más grande, de cuatro dedos, sin nombre.
- Máquina de chicles: un chicle duro con marcas de dientes; algo rueda adentro.
- Caja registradora: el ticket de un cumpleaños «CANCELADO» y la llave de la entrada partida a la mitad.
- Globo desinflado: «Feliz cumpleaños» con letra de niño.
- Retratos de Alfredo y Rufus con los ojos rayados.
- Mesa de cumpleaños: el pastel con las velas sin encender y cinco gorritos; el dorado, aplastado.
- Juego de monedas (cohete): atascado con fichas. En el asiento: «NO ME DEJES AQUÍ».
- Escondite bajo el mostrador de la caja.

**Decoración sin texto** (`Assets/_Game/Editor/AmbienceBuilder.cs`), por sala:

- **Oficina:** foto grupal «ALFREDO 1987» con los cinco (Fausto rayado desde la noche 5, según el código; corregido por ND-03), notas amarilla, blanca y rosa, peluche de Alfredo.
- **Comedor:** guirnaldas, globos, dibujos infantiles, peluche de Rufus.
- **Escenario:** lista de canciones, estrellas del telón.
- **Arcade:** peluche de Bongo, tira de tickets, marcador de puntuaciones.
- **Almacén:** «Solo personal», caja de merchandising.
- **Cuarto secreto:** dos documentos en el suelo.
- **Cocina:** comandas antiguas, peluche de Matilda.
- **Despensa:** etiqueta de inventario.
- **Sala clausurada:** pancarta de cumpleaños rota, dibujo infantil olvidado.

## Incoherencias conocidas que la propuesta debe resolver

- La primera frase del corto de la noche 4 («Cuatro noches...») suena al empezar la noche 4, cuando el guardia solo lleva tres.
- En el corto la puerta tapiada estalla, pero durante la noche 4 sigue cerrada; el pasaje recién se abre en la noche 5.
- Shadow Alfredo habla con frases en inglés; el resto del texto está en español.
- No hay un final ni un epílogo tras la noche 6.
- La foto de la oficina dice «1987»; la de la entrada no tiene año (a propósito, para evitar datos concretos).
- La decoración del cuarto secreto (documentos) y de la sala clausurada (dibujo olvidado) se ve, pero no se puede inspeccionar.

## Sistemas disponibles para contar historia (sin mecánicas nuevas)

- `InspectableNote` (`Assets/_Game/Scripts/World/InspectableNote.cs`): un objeto con 1 a 2 líneas de texto, un sonido opcional y el ícono de inspeccionar.
- `DecorVariant`: decoración que cambia según la noche.
- `HudMessages`: mensajes breves en pantalla.
- `NightDreadFx`: susurros y fogonazos desde la noche 5.
- Cortos con `CinematicBase` (voz del guardia, rótulos y cámara).
- Voces y efectos generados con ElevenLabs; arte pixel con Pixel Engine.
