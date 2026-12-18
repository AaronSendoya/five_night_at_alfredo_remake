using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Alfredo.EditorTools
{
    /// <summary>
    /// Sala de entrada (zona "Entrada", fondo sp_fondo_entrada): la puerta de vidrio WELCOME, cerrada hasta terminar el
    /// turno, los easter eggs (solo se miran: muestran un texto) y la luz de luna que entra por el vidrio.
    /// Paredes, muebles, el escondite bajo el mostrador y la puerta lateral al Escenario están en Data/map.json
    /// (Herramientas/sala_entrada/agregar_entrada.py). Posiciones en píxeles del fondo (2752x1536, origen arriba a la izquierda).
    /// </summary>
    static class EntranceBuilder
    {
        const string Zone = "Entrada";

        struct Note
        {
            public string name, prompt, sound;
            public float px, py, radius;
            public string[] lines;
            public InteractIcon icon;
        }

        static Note N(string name, float px, float py, float radius, string prompt, string sound, params string[] lines) =>
            new Note { name = name, px = px, py = py, radius = radius, prompt = prompt, sound = sound, lines = lines, icon = InteractIcon.Inspect };

        static readonly Note[] Notes =
        {
            // La salida del local: cerrada. Más adelante se usará (por eso es un objeto aparte).
            new Note { name = "Puerta de entrada (WELCOME)", px = 510, py = 700, radius = 3.4f, prompt = "Abrir la puerta",
                       sound = "entrada_puerta_cerrada", icon = InteractIcon.Exit,
                       lines = new[] { "Está cerrada con llave. No puedes salir hasta terminar tu turno." } },
            N("Foto del grupo", 1480, 770, 3.4f, "Mirar la foto", null,
              "«Alfredo y sus amigos». Alfredo, Matilda, Bongo y Rufus sonríen en el escenario.",
              "Detrás del telón se ve una silueta de orejas largas. En la foto de la oficina eran cinco."),
            N("Dibujos de los niños", 1050, 700, 3.2f, "Mirar los dibujos", null,
              "Dibujos con crayones: «Mi mejor amigo es Bongo», «Te quiero, Matilda».",
              "En uno, un conejo dorado lleva a un niño de la mano. Alguien lo tapó con cinta negra, más nueva que el dibujo."),
            N("Huellas de manos", 2200, 700, 3.2f, "Mirar las huellas", null,
              "Huellas de manos pintadas en los cumpleaños. Cada una tiene un nombre y una fecha.",
              "Hay una huella más grande que las demás, de cuatro dedos. No tiene nombre."),
            N("Maquina de chicles", 1760, 790, 2.8f, "Girar la perilla", "entrada_chicles",
              "Cae una bola de chicle dura como piedra. Tiene marcas de dientes.",
              "Ya no sale nada. Solo se oye algo que rueda allá adentro."),
            N("Caja registradora", 380, 945, 3.0f, "Revisar la caja", "entrada_caja",
              "La caja está abierta. Quedan unas monedas y el ticket de una fiesta de cumpleaños: «CANCELADO».",
              "Al fondo del cajón hay una llave de la puerta de entrada, partida a la mitad. La otra mitad no está."),
            N("Globo desinflado", 1945, 715, 2.4f, "Mirar el globo", null,
              "Un globo desinflado. Todavía dice «Feliz cumpleaños» con letra de niño."),
            N("Retratos", 2540, 700, 3.0f, "Mirar los retratos", null,
              "Retratos de Alfredo y Rufus. Alguien les rayó los ojos."),
            N("Mesa de cumpleaños", 1635, 1300, 3.0f, "Mirar la mesa", null,
              "Una mesa de cumpleaños servida. El pastel lleva años aquí; las velas nunca se encendieron.",
              "Hay cinco gorritos de fiesta. El dorado sigue en su lugar, esperando. Una silla mira a la pared."),
            N("Juego de monedas", 2175, 1300, 2.8f, "Echar una moneda", null,
              "El cohete no se mueve. La ranura está atascada con fichas de la pizzería.",
              "En el asiento, con letra de niño, alguien rayó: «NO ME DEJES AQUÍ»."),
        };

        public static void Build(Transform props, Transform lights, MapData map)
        {
            var z = map.zones.Find(q => q.name == Zone);
            if (z == null) { Debug.LogWarning("[Alfredo] No existe la zona Entrada en map.json"); return; }
            var root = BuilderUtil.Child("Sala de entrada", props).transform;
            // Los diez objetos de la entrada son los fragmentos F01-F10, en el orden de la lista.
            for (int i = 0; i < Notes.Length; i++)
            {
                var n = Notes[i];
                var go = BuilderUtil.Child(n.name, root);
                go.transform.position = (Vector3)GameUnits.FromGm(z.x + n.px * z.sx, z.y + n.py * z.sy);
                var note = go.AddComponent<InspectableNote>();
                var clip = string.IsNullOrEmpty(n.sound) ? null : AudioBuilder.Find(n.sound);
                note.Setup(n.prompt, n.lines, n.radius, clip, 0.8f, n.icon, i + 1);
            }

            // Luz de luna por la puerta de vidrio: no depende de la electricidad (sigue en los apagones).
            var moon = GameSceneBuilder.NewLight("Luz de luna (puerta de vidrio)", lights, Light2D.LightType.Point, 0.55f, new Color(0.55f, 0.66f, 1f));
            moon.transform.position = (Vector3)GameUnits.FromGm(z.x + 510 * z.sx, z.y + 720 * z.sy);
            moon.pointLightOuterRadius = 13f;
            moon.pointLightInnerRadius = 1.5f;
            moon.falloffIntensity = 0.7f;
        }
    }
}
