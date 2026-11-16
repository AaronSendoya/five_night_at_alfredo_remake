using UnityEngine;
using UnityEngine.UI;

namespace Alfredo
{
    /// <summary>
    /// Tipografía única del juego: Pixelify Sans (licencia SIL OFL 1.1, apta para videojuegos), en Resources/Fonts.
    /// Pixel, técnica y algo retro; trae acentos, ñ, ¿ ¡ y « ». Toda interfaz (la que arman los constructores y la
    /// que se crea en tiempo de juego) toma la fuente de aquí: para cambiarla basta con cambiar este archivo.
    /// La negrita es la versión Bold real de la familia (no la negrita sintética que Unity dibuja encima).
    /// </summary>
    public static class GameFonts
    {
        static Font regular, medium, semiBold, bold;

        public static Font Regular => regular != null ? regular : regular = Load("PixelifySans-Regular");
        public static Font Medium => medium != null ? medium : medium = Load("PixelifySans-Medium");
        public static Font SemiBold => semiBold != null ? semiBold : semiBold = Load("PixelifySans-SemiBold");
        public static Font Bold => bold != null ? bold : bold = Load("PixelifySans-Bold");

        static Font Load(string name)
        {
            var f = Resources.Load<Font>("Fonts/" + name);
            return f != null ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        /// <summary>Fuente según el estilo: la negrita usa el peso Bold de la familia.</summary>
        public static Font For(FontStyle style) => style == FontStyle.Bold || style == FontStyle.BoldAndItalic ? Bold : Regular;

        /// <summary>Aplica la fuente del juego a un texto conservando su estilo visual.</summary>
        public static void Apply(Text t)
        {
            if (t == null) return;
            bool b = t.fontStyle == FontStyle.Bold || t.fontStyle == FontStyle.BoldAndItalic;
            t.font = b ? Bold : Regular;
            if (b) t.fontStyle = t.fontStyle == FontStyle.BoldAndItalic ? FontStyle.Italic : FontStyle.Normal;
        }
    }
}
