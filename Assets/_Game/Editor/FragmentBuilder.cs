using UnityEditor;
using UnityEngine;

namespace Alfredo.EditorTools
{
    /// <summary>
    /// Fragmentos F11-F25 de la historia: recortes de periódico viejos pegados en las paredes de cada sala
    /// (textos en production/narrative/historia-mejorada/dialogue-fragmentos-periodico.md). Son pequeños y de tono
    /// apagado para camuflarse entre carteles y manchas; usan el material iluminado, así que a oscuras solo se
    /// distinguen con la linterna. Todos están en la parte baja de la pared, al alcance desde el suelo
    /// (comprobado contra las paredes y muebles de map.json). Al leer su última línea cuentan como vistos
    /// (SaveSystem.MarkFragment); F01-F10 son los objetos de la Entrada (EntranceBuilder).
    /// </summary>
    static class FragmentBuilder
    {
        const int Order = -29978;        // sobre el fondo y los decorados pegados, bajo muebles y personajes
        const float Scale = 3f;          // mismo tamaño de píxel que las notas y dibujos de AmbienceBuilder
        const float Radius = 3f;

        struct Clip
        {
            public int id, variant; public string zone, prompt; public float px, py, angle; public string[] lines;
        }

        // Variantes del sprite: 0 noticia a dos columnas, 1 foto de prensa, 2 anuncio con recuadro, 3 recorte anotado a mano.
        static Clip C(int id, string zone, float px, float py, int variant, float angle, string prompt, params string[] lines) =>
            new Clip { id = id, zone = zone, px = px, py = py, variant = variant, angle = angle, prompt = prompt, lines = lines };

        static readonly Clip[] Clips =
        {
            // ---------- Oficina ----------
            C(11, "Oficina", 750, 455, 1, -3, "Mirar la foto",
                "Foto de prensa recortada: «ALFREDO 1987». Los cinco, el día de la inauguración.",
                "En la puerta, el quinto le da la mano a un niño. El pie dice: «Así recibe a todos»."),
            C(12, "Oficina", 1175, 455, 3, 4, "Leer los papeles",
                "Cupón «Escríbele a Alfredo». En el margen, letra apurada: «Si oyes golpes, no abras». Tachado: «Mañana reviso».",
                "Grapada encima, una hoja con membrete de la administración: «No abrir la puerta del fondo. No hacer preguntas».",
                "Debajo de la hoja, en el espacio del cupón, con letra de niño: «Perdón». No hay nombre."),
            C(13, "Oficina", 2150, 455, 2, -2, "Leer el anuncio",
                "Anuncio de juguetería: el peluche de Alfredo. Debajo: «¡Alfredo cuenta hasta diez y sale a buscarte!»."),
            // ---------- Comedor ----------
            C(14, "Comedor", 990, 300, 0, 2, "Mirar la página",
                "Concurso del diario «Dibuja tu fiesta»: un oso se tapa los ojos y los niños se agachan detrás de las mesas.",
                "Está clavado entre guirnaldas de papel que nadie descolgó."),
            // ---------- Escenario (en el frente de la tarima) ----------
            C(15, "Escenario", 2060, 760, 3, -4, "Leer la cartelera",
                "Cartelera del diario: el programa de Alfredo. La primera canción, la de bienvenida, está tapada con cinta.",
                "Las otras cuatro siguen a la vista. La última se llama «¡Cierren los ojos y cuenten!»."),
            C(16, "Escenario", 720, 760, 1, 3, "Mirar la foto",
                "Foto de prensa del espectáculo. Del telón cuelgan estrellas; las doradas están recortadas con tijera."),
            // ---------- Arcade ----------
            C(17, "Arcade", 2010, 505, 2, -3, "Mirar el anuncio",
                "Anuncio del arcade: el premio es un peluche de Bongo. «¡Cuanto más fuerte toca Bongo, más cerca estás!»."),
            C(18, "Arcade", 610, 650, 0, 5, "Leer el recorte",
                "Sección infantil: «¡Récord en el arcade de Alfredo!». Es el mismo puntaje que sigue en el marcador parado.",
                "Al pie, un cupón para reclamar el premio. Nadie lo recortó."),
            // ---------- Almacén ----------
            C(19, "Almacen", 900, 505, 2, 2, "Revisar el anuncio",
                "Página de ofertas: «¡Colecciona a los cinco amigos de Alfredo!». Hay cinco casillas para recortar.",
                "La quinta ya está recortada, con cuidado. Las otras cuatro siguen enteras."),
            // ---------- Cuarto secreto (extremos opuestos, lejos de la puerta) ----------
            C(20, "Cuarto secreto", 2350, 440, 3, -4, "Leer el aviso",
                "Aviso de prensa: «Alfredo cierra por mantenimiento. ¡Volvemos pronto!». Tiene pegada una orden sin firma.",
                "«Quinta unidad. No abrir. Dañaría los motores». Hay un sello: «REVISADO». Ni el aviso ni la orden tienen fecha."),
            C(21, "Cuarto secreto", 560, 440, 1, 6, "Revisar la circular",
                "Foto de prensa con el dorado recortado. Grapada encima: «Retirar de afiches y fotos. No mencionarlo. Sellar la sala».",
                "Firmada: «La administración». Está arrugada, y alguien volvió a alisarla."),
            // ---------- Cocina (costado del refrigerador) ----------
            C(22, "Cocina", 236, 880, 2, -3, "Mirar el recorte",
                "Anuncio de fiestas: «Cumpleaños en Alfredo. ¡La diversión sigue hasta que estén todos!».",
                "Al reverso, a lápiz, los pedidos de una fiesta. Al final: «Falta uno»."),
            // ---------- Despensa (mitad oeste, lejos del muro de la Sala clausurada) ----------
            C(23, "Despensa", 1000, 515, 0, 3, "Leer el reportaje",
                "Reportaje del diario: «Así trabaja Alfredo por dentro». Un plano del local, con cada sala rotulada.",
                "Una flecha sale de esta sala hacia otra: «Trajes de repuesto: sala del fondo»."),
            // ---------- Sala clausurada ----------
            C(24, "Sala clausurada", 1150, 660, 1, -2, "Mirar las sociales",
                "Foto de sociales: un cumpleaños en Alfredo. La pancarta dice «BIENVENIDOS A LA FIESTA DE...». El resto, arrancado.",
                "Por un segundo, sabes qué nombre seguía. Luego ya no."),
            C(25, "Sala clausurada", 430, 660, 3, 4, "Mirar la hoja",
                "Sobre una hoja de periódico, con crayones: una figura de orejas largas lleva a otra de la mano hacia una puerta.",
                "Una tercera, más pequeña, se tapa la cara y mira entre los dedos. El trazo es el del conejo de la entrada."),
        };

        public static void Build(Transform props, MapData map)
        {
            var frames = BuilderUtil.Frames("sp_recorte_periodico");
            if (frames.Length == 0) return;
            var paper = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Resources/periodico_papel.wav");
            var root = BuilderUtil.Child("Fragmentos (recortes de periodico)", props).transform;
            int n = 0;
            foreach (var c in Clips)
            {
                var z = map.zones.Find(q => q.name == c.zone);
                if (z == null) { Debug.LogWarning("[Alfredo] Fragmentos: no existe la zona " + c.zone); continue; }
                var go = BuilderUtil.Child($"F{c.id:00} recorte ({c.zone})", root);
                go.transform.position = GameUnits.FromGm(z.x + c.px * z.sx, z.y + c.py * z.sy);
                go.isStatic = true;
                var art = BuilderUtil.Child("Papel", go.transform);
                art.transform.localScale = new Vector3(z.sx * Scale, z.sy * Scale, 1f);
                art.transform.localRotation = Quaternion.Euler(0f, 0f, c.angle);
                var sr = BuilderUtil.AddSprite(art, frames[Mathf.Clamp(c.variant, 0, frames.Length - 1)]);
                sr.sortingOrder = Order;
                var note = go.AddComponent<InspectableNote>();
                note.Setup(c.prompt, c.lines, Radius, paper, 0.45f, InteractIcon.Inspect, c.id);
                n++;
            }
            Debug.Log($"[Alfredo] Fragmentos: {n} recortes de periódico (F11-F25)");
        }
    }
}
